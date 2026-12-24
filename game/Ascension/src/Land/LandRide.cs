using Ascension.Core;
using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>A smooth way through space: places and turns at given seconds, joined without a corner.</summary>
public sealed class LandPath
{
    /// <summary>It does not slow down at the end.</summary>
    public bool Runs; readonly List<(float T, Vector3 P, Quaternion Q)> _k = new(); public float Length => _k.Count > 0 ? _k[^1].T : 0;
    public LandPath To(float t, Vector3 p, Basis b) { var q = b.Orthonormalized().GetRotationQuaternion().Normalized(); if (_k.Count > 0 && _k[^1].Q.Dot(q) < 0) q = new Quaternion(-q.X, -q.Y, -q.Z, -q.W); _k.Add((t, p, q)); return this; }
    public LandPath To(float t, Vector3 p, float pitch, float yaw, float roll = 0) => To(t, p, Basis.FromEuler(new Vector3(Mathf.DegToRad(pitch), Mathf.DegToRad(yaw), Mathf.DegToRad(roll))));
    public Transform3D At(float t)
    {
        if (_k.Count == 1 || t <= _k[0].T) return new Transform3D(new Basis(_k[0].Q), _k[0].P); if (t >= _k[^1].T) return new Transform3D(new Basis(_k[^1].Q), _k[^1].P); int i = _k.FindIndex(k => k.T > t) - 1; var a = _k[i]; var b = _k[i + 1]; var z = _k[Math.Max(i - 1, 0)]; var c = _k[Math.Min(i + 2, _k.Count - 1)]; float h = b.T - a.T, u = (t - a.T) / h;
        Vector3 va = i == 0 ? (b.P - a.P) / h * 0.4f : (b.P - z.P) / (b.T - z.T), vb = i + 2 >= _k.Count ? (b.P - a.P) / h * (Runs ? 1 : 0.25f) : (c.P - a.P) / (c.T - a.T); float u2 = u * u, u3 = u2 * u; var p = (2 * u3 - 3 * u2 + 1) * a.P + (u3 - 2 * u2 + u) * h * va + (-2 * u3 + 3 * u2) * b.P + (u3 - u2) * h * vb; var q = a.Q.SphericalCubicInterpolateInTime(b.Q, z.Q, c.Q, u, h, i == 0 ? 0 : z.T - a.T, i + 2 >= _k.Count ? h : c.T - a.T).Normalized(); return new Transform3D(new Basis(q), p);
    }
}

/// <summary>
/// The way down and the way back up, seen from his seat, in one piece: the launch bay, the ship from outside, the world growing, fire on the glass, cloud, the ground.
/// The ship's own space is swapped for the ground while the glass burns, and back again inside the cloud.
/// </summary>
public partial class LandRide : Node3D
{
    public LandCraft Craft = null!; public Landing Home = null!; float _t, _shake, _shakeTo, _fire, _fireTo, _cloud, _cloudTo, _bob; Vector3 _lean, _leanV, _was, _vWas; bool _seated, _skip, _canSkip; float _held; AudioStreamPlayer? _engine, _air; float _engineDb = -60, _airDb = -60, _engineTo = -60, _airTo = -60; GpuParticles3D? _dust; readonly FastNoiseLite _n = new() { Frequency = 1 }; Noah N => Noah.I; LandPanel _glass = null!; float _spd = -1, _high = -1; Vector3 _upNow = Vector3.Up; Vector3? _wayNow;
    /// <summary>Where his eyes would be over the world below while the craft itself stays near the ship. Null leaves the space outside as it is.</summary>
    Vector3? _far; Node _after = null!;
    public bool Skipped => _skip;

    public override void _Ready() { ProcessPriority = 30; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _after = new LandFar { Do = Far, ProcessPriority = 620 }; AddChild(_after); Craft.AddChild(_glass = new LandPanel { Name = "Glass" }); _engine = Sfx.I.Bed("land_engine", -60, "Fx"); _air = Sfx.I.Bed("land_rush", -60, "Fx"); }
    public override void _ExitTree() { foreach (var p in new[] { _engine, _air }) if (p != null && IsInstanceValid(p)) p.QueueFree(); }

    // ------------------------------------------------ in the seat
    /// <summary>He sits down and the belts close.</summary>
    public async Task Sit(float seconds = 1.3f)
    {
        var n = N; n.CanMove = n.CanUse = false; n.CanLook = true; var from = n.Eye.GlobalTransform; n.SetPhysicsProcess(false); n.Body.Take("sit", Craft.SeatAt, seconds); float yaw = Mathf.AngleDifference(Yaw(Craft.GlobalBasis), n.Look.X), pit = n.Look.Y; _seated = true; for (float u = 0; u < 1; u += D / seconds) { float k = Smooth(u); n.Look = new Vector2(Mathf.LerpAngle(yaw, 0, k), Mathf.Lerp(pit, -0.05f, k)); _from = from; _in = k; await Frame(); } _in = 1; Craft.Belt = true; Sfx.I.Play("land_belt", -6); _glass.Shown = 1; _grip = true; _turnWas = Craft.GlobalBasis.GetRotationQuaternion().Normalized();
    }
    /// <summary>He gets up and stands behind his seat.</summary>
    public async Task Stand(float seconds = 1.2f)
    {
        Craft.Belt = false; _glass.Shown = 0; Letgo(); Sfx.I.Play("land_belt", -8, 0.9f); await Wait(0.7f); var n = N; var at = Craft.GlobalTransform * new Vector3(0, LandCraft.Floor + 0.02f, -0.55f); float yaw = Yaw(Craft.GlobalBasis) + n.Look.X; n.Place(at, Mathf.RadToDeg(yaw), Mathf.RadToDeg(n.Look.Y)); n.Body.Free(seconds); _from = EyeNow; var look = n.Look; for (float u = 0; u < 1; u += D / seconds) { _in = -Smooth(u); await Frame(); } _seated = false; _in = 0; n.SetPhysicsProcess(true); n.CanMove = n.CanLook = n.CanUse = true;
    }
    bool _grip; Quaternion _turnWas = Quaternion.Identity; void Letgo() { _grip = false; Craft.Steer = Vector2.Zero; if (N is { } n && IsInstanceValid(n)) { n.Body.HandTo(true, null); n.Body.HandTo(false, null); } }
    static float Yaw(Basis b) { var f = -b.Z; return Mathf.Atan2(-f.X, -f.Z); }
    Transform3D _from; float _in; static float Smooth(float x) { x = Mathf.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    Transform3D EyeNow { get { var n = N; var l = n.Look; l = new Vector2(Mathf.Clamp(l.X, -2.7f, 2.7f), Mathf.Clamp(l.Y, -1.0f, 1.1f)); if (l != n.Look) n.Look = l; float s = _shake; var tr = new Vector3(_n.GetNoise2D(_t * 23, 0), _n.GetNoise2D(_t * 26, 50), _n.GetNoise2D(_t * 19, 90)) * s; var ro = new Vector3(_n.GetNoise2D(_t * 17, 10), _n.GetNoise2D(_t * 14, 60), _n.GetNoise2D(_t * 15, 30)) * s * 0.55f; return Craft.EyesAt * new Transform3D(Basis.FromEuler(new Vector3(l.Y, l.X, 0) + ro), tr + _lean); } }
    float D => LandTime.Of(this); SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    public async Task Wait(float s) { while (s > 0 && !_skip) { s -= D; await Frame(); } }
    async Task Run(float seconds, Action<float> f) { float t = 0; while (t < seconds && !_skip) { t = Mathf.Min(seconds, t + D); f(t); await Frame(); } }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.05f); _t += d; _shake = Mathf.Lerp(_shake, _shakeTo, 1 - Mathf.Exp(-d * 2.5f)); _fire = Mathf.MoveToward(_fire, _fireTo, d * 0.34f); _cloud = Mathf.MoveToward(_cloud, _cloudTo, d * 0.62f); Craft.Glass.SetShaderParameter(Nm.Of("fire"), _fire); Craft.Glass.SetShaderParameter(Nm.Of("cloud"), _cloud); Craft.Alarm = Mathf.Clamp(_fire * 1.4f - 0.3f, 0, 1) * 0.5f; Craft.Blaze = _fire * _fire;
        void Level(AudioStreamPlayer? p, ref float db, float to, float pitch) { db = Mathf.MoveToward(db, to, d * (to > db ? 26 : 18)); if (p == null || !IsInstanceValid(p)) return; p.VolumeDb = db; p.PitchScale = pitch; } Level(_engine, ref _engineDb, _engineTo, 0.75f + 0.45f * Craft.Thrust); Level(_air, ref _airDb, _airTo, 0.8f + 0.4f * _fire + 0.1f * _cloud);
        // his head lags a little behind every push
        var v = (Craft.GlobalPosition - _was) / Mathf.Max(d, 0.001f); _was = Craft.GlobalPosition; var push = Craft.GlobalBasis.Inverse() * (v - _vWas); _vWas = v; if (push.Length() < 60 * d * 10) { _leanV += (-push * 0.5f - _lean * 40 - _leanV * 9) * d; _lean = (_lean + _leanV * d).LimitLength(0.06f); }
        Read(v, d); if (!_seated || N == null) return; if (N.Body.Stance != "") N.Body.Carry(Craft.SeatAt); if (_grip) { N.Body.HandTo(true, Craft.Grip(true), "grip", 0.7f); N.Body.HandTo(false, Craft.Grip(false), "grip", 0.7f); }
        // the stick goes with the craft: into the bank, back as her nose comes up
        { var w = Craft.GlobalBasis.GetRotationQuaternion().Normalized(); var turn = (_turnWas.Inverse() * w).Normalized(); _turnWas = w; if (turn.W < 0) turn = -turn; var rate = new Vector2(-turn.Z - 0.5f * turn.Y, turn.X) * 2 / Mathf.Max(d, 0.004f); Craft.Steer = Craft.Steer.Lerp((rate * 2.2f).LimitLength(1), 1 - Mathf.Exp(-d * 3.5f)); } N.GlobalPosition = Craft.GlobalTransform * new Vector3(0, LandCraft.Floor, -1.6f); var e = EyeNow; if (_in < 1 && _in >= 0) e = _from.InterpolateWith(e, _in); else if (_in < 0) e = _from.InterpolateWith(N.EyeHome, -_in); if (!N.Behind || true) { N.Eye.GlobalTransform = e; N.Eye.Fov = Mathf.Lerp(N.Eye.Fov, 66, 1 - Mathf.Exp(-d * 4)); }
        if (_canSkip) { _held = LandKeys.Skip ? _held + d : 0; if (_held > 0.9f) { _skip = true; _canSkip = false; } }
        LandSign.Hint(_canSkip ? "Hold [confirm] to skip the ride" : "");
    }

    /// <summary>What the instruments show: the real thing near the ship and near the ground, and between them what the fall says.</summary>
    void Read(Vector3 v, float d)
    {
        if (_glass.Shown <= 0) return; var b = Craft.GlobalBasis; float real = v.Length() < 900 ? v.Length() : _glass.Speed, k = 1 - Mathf.Exp(-d * 5); _glass.Speed = Mathf.Lerp(_glass.Speed, _spd >= 0 ? _spd : real, k); if (_high >= 0) _glass.High = Mathf.Abs(_high - _glass.High) > _high * 0.5f + 50 ? _high : Mathf.Lerp(_glass.High, _high, k); _glass.Skin = Mathf.Lerp(_glass.Skin, 290 + 1650 * _fire * _fire, 1 - Mathf.Exp(-d * 0.9f));
        var w = b.Inverse() * (_wayNow ?? (v.Length() > 1.5f ? v : -b.Z)).Normalized(); _glass.Slip = _glass.Slip.Lerp(w.Z < -0.2f ? new Vector2(Mathf.RadToDeg(Mathf.Atan2(w.X, -w.Z)), Mathf.RadToDeg(Mathf.Atan2(w.Y, -w.Z))) : Vector2.Zero, k); var u = b.Inverse() * _upNow; _glass.Roll = Mathf.RadToDeg(Mathf.Atan2(u.X, u.Y)); _glass.Pitch = Mathf.RadToDeg(Mathf.Asin(Mathf.Clamp(-u.Z, -1, 1)));
    }
    void Say_(string word, float way, float high, float speed = -1, bool level = false) { _glass.Word = word; _glass.Way = way; _high = high; _spd = speed; _glass.Level = level; }
    /// <summary>A world as large as the Earth, so that heights read as they should.</summary>
    static float HighOver(SpaceView s, Vector3 eye) => Mathf.Max(0, (eye - s.WorldCentre).Length() / s.GlobeRadius - 1) * 6.4e6f;

    // ------------------------------------------------ the space outside
    Vector3 _farAt; void Far()
    {
        if (_far is not { } eye || SpaceView.I is not { } s || s.GetNodeOrNull<MeshInstance3D>("Sky")?.MaterialOverride is not ShaderMaterial m) return; m.SetShaderParameter(Nm.Of("world_at"), (s.WorldCentre - eye) / s.GlobeRadius);
    }
    public void NoFar() => _far = null;

    /// <summary>From the launch bay to the ground. bay is where the craft hangs now; up is the way out of the ground at the landing place, seen in the ship's space.</summary>
    public async Task Down(Transform3D bay, Vector3 up, bool seen, bool shipThere)
    {
        _canSkip = seen; Craft.Glass.SetShaderParameter(Nm.Of("whiteout"), Bare ? new Vector3(0.62f, 0.72f, 0.80f) : Home.World.Burning ? new Vector3(0.115f, 0.078f, 0.058f) : Vector3.Zero); var s = SpaceView.I; Craft.Thrust = 0; _shakeTo = 0; _glass.Up = false; float top = s != null ? HighOver(s, bay.Origin) : 2.9e6f; Say_(shipThere ? "BAY DOOR" : "", 0, top); Vector3 x = -bay.Basis.Z, o = bay.Origin; if (shipThere)
        {
            // the lamps over the door turn, its pins draw back, and the leaves run apart in front of him. Nothing moves before he can see the way out
            await Wait(0.7f); if (Hangar.I is { } h) h.Warn = true; LandTalk.Now("ld_clamps"); for (float t = 0; t < 1.5f && !_skip; t += D) { Craft.Lamps = Mathf.Lerp(1, 0.35f, Smooth(t / 1.5f)); await Frame(); } Craft.Lamps = 0.35f; if (Hangar.I is { } bd) bd.BayDoor = 1; Say_("BAY DOOR OPENING", 0, top);
            await Wait(Hangar.Opening - 3.7f); Sfx.I.Play("cradle_clear", 0); _shake = 0.03f; Craft.Thrust = 0.12f; _engineTo = -26; await Wait(0.7f);
        }
        // out through the door, round the stern in one long turn, and over the whole length of the ship with the world ahead
        bool cruise = false; if (shipThere) { var path = Round(bay, s?.StarDirection ?? Vector3.Left); cruise = true; Home.Hum(false, 5); await Run(path.Length, t => { Craft.GlobalTransform = path.At(t); Say_(t < 6.6f ? "BAY DOOR" : "CLEAR OF THE SHIP", 0.10f * t / path.Length, top); Craft.Thrust = t < 5.2f ? 0.12f + 0.05f * t : t < 11 ? 0.5f : t < 22 ? 0.3f : 0.42f; _engineTo = t < 5.4f ? -22 : t < 12 ? -10 : -16; _shakeTo = t < 1.2f ? 0.006f : t < 12 ? 0.0032f : 0.0012f; if (Hangar.I is { } h) { if (t > 8.2f) h.BayDoor = 0; if (t > 8.2f + Hangar.Opening) h.Warn = false; } if (t > 16.5f && ArkScene.I?.Ark is { } a && a.ProcessMode != ProcessModeEnum.Disabled) a.ProcessMode = ProcessModeEnum.Disabled; if (t > 19.5f) LandTalk.Now("ld_ship", 1.2); }); }
        // the long fall: the world comes to meet him
        if (s != null && !_skip)
        {
            var c = s.WorldCentre; float R = s.GlobeRadius; var e0 = Craft.EyesAt.Origin; var toMe = (e0 - c).Normalized(); up = up.Normalized(); float off = Mathf.Acos(Mathf.Clamp(up.Dot(toMe), -1, 1)); if (off > 0.95f) up = toMe.Slerp(up, 0.95f / off).Normalized(); var end = c + up * R * 1.011f; var along = (end - e0); along = (along - up * along.Dot(up)).Normalized(); if (along.LengthSquared() < 0.5f) along = up.Cross(Vector3.Right).Normalized(); var mid = c + up * R * 1.16f - along * R * 0.62f; var b0 = Craft.GlobalBasis.GetRotationQuaternion().Normalized(); var home = Craft.GlobalPosition; var on = -Craft.GlobalBasis.Z; bool lit = false; LandTalk.Now("ld_burn"); const float T = 19;
            await Run(T, t =>
            {
                float k = t / T, u = 1 - Mathf.Pow(1 - Smooth(k * 0.5f) * 2 * 0.5f, 1); u = Mathf.Pow(k, 2.1f) * (1 - k) + k * (1 - Mathf.Pow(1 - k, 1.6f)); var p = e0.Lerp(mid, u).Lerp(mid.Lerp(end, u), u); var q = e0.Lerp(mid, u + 0.01f).Lerp(mid.Lerp(end, u + 0.01f), u + 0.01f); _far = p; var way = (q - p).Normalized(); float low = Smooth((k - 0.52f) / 0.36f); var nose = (c + up * R - p).Normalized().Slerp((along + up * 0.02f).Normalized(), low).Normalized(); _upNow = (p - c).Normalized(); _wayNow = way; Say_(t > T - 8 ? Bare ? "PLUME" : "ENTRY" : "DESCENT BURN", 0.10f + 0.50f * k, HighOver(s, p), t > T - 7 ? Mathf.Lerp(7800, 5200, (t - T + 7) / 7) : Mathf.Lerp(34, 7800, Smooth(t / 7)), k > 0.55f); var top = Craft.GlobalBasis.Y.Lerp(up, 0.02f + 0.05f * low).Normalized(); var want = Basis.LookingAt(nose, top.Lerp(up, Smooth(k * 1.6f)).Normalized()).GetRotationQuaternion().Normalized(); Craft.GlobalTransform = new Transform3D(new Basis(b0.Slerp(want, Smooth(t / 5.5f))), home + (cruise ? on * (52 * (1 - Mathf.Exp(-t * 0.55f)) + 5 * t) : x * t * 6));
                Craft.Thrust = t < 9 ? Smooth(t / 1.5f) : Mathf.Lerp(1, 0.12f, Smooth((t - 9) / 3)); _engineTo = t < 10 ? -5 : -20; _shakeTo = t < 10 ? 0.005f : 0.0015f; if (t > 6 && Home.ShipSeen) { Home.ShipSeen = false; if (Fleet.I is { } f) f.Shown = false; } if (Bare) { if (t > T - 6) { if (!lit) { lit = true; LandTalk.Now("ld_plume", 0.5); } float w = (t - (T - 6)) / 6; _cloudTo = w > 0.45f ? 1 : 0.35f * w; _airTo = -26 + 14 * w; _shakeTo = 0.002f + 0.010f * w; } } else if (t > T - 9.5f) { _fireTo = Mathf.Clamp((t - (T - 9.5f)) / 8f, 0, 1); _airTo = -22 + 18 * _fireTo; _shakeTo = 0.003f + 0.020f * _fireTo; if (!lit) { lit = true; Sfx.I.Play("land_entry", -4); } if (t > T - 7) LandTalk.Now("ld_fire", 1); }
            });
        }
        if (_skip) await Hud.I.Fade(1, 0.35f); else if (Bare) { _cloudTo = 1; _shakeTo = 0.012f; _airTo = -10; while (_cloud < 0.99f) await Frame(); await Wait(1.0f); } else { _fireTo = 1; _shakeTo = 0.022f; _airTo = -2; while (_fire < 0.99f) await Frame(); await Wait(1.2f); }
        // behind the fire the ship's space goes out and the ground is put in its place
        _far = null; _wayNow = null; _upNow = Vector3.Up; await Home.ToGround(); var pad = Home.Pad; bool wasSkip = _skip; if (_skip) { _fire = _fireTo = _cloud = _cloudTo = 0; Craft.GlobalTransform = pad; Craft.Thrust = 0; _engineTo = _airTo = -60; _shake = _shakeTo = 0; await Settle(false); return; }
        var way = Approach(pad); _cloud = 1; _cloudTo = 1; Craft.GlobalTransform = way.At(0); _was = Craft.GlobalPosition; bool dusty = false; Craft.Thrust = 0.2f; _engineTo = -22; float g = pad.Origin.Y;
        await Run(way.Length, t =>
        {
            var p = way.At(t); Craft.GlobalTransform = p; float high = p.Origin.Y - g; Say_(high > 1080 ? Bare ? "PLAIN" : "CLOUD" : high > 160 ? "APPROACH" : "SURFACE", 0.60f + 0.40f * t / way.Length, high * (high > 900 ? 1 + 3.2f * Smooth((high - 900) / 1800) : 1), -1, true); if (Bare) { _fire = _fireTo = 0; _cloudTo = t < 1.4f ? 1 : t < 3.4f ? 0.45f : 0; _airTo = t < 3 ? -14 : -60; _shakeTo = t < 3 ? 0.007f : high > 200 ? 0.0012f : 0.0035f; if (t > 5) LandTalk.Now("ld_plain", 1); } else { _fireTo = t < 1.6f ? 0.8f : 0; if (t > 1.6f) _fire = Mathf.MoveToward(_fire, 0, D * 0.4f); _cloudTo = high > 1330 ? 1 : high > 1080 ? 0.72f + 0.2f * Mathf.Sin(t * 2.3f) : 0; _airTo = high > 1000 ? -10 : Mathf.Lerp(-32, -14, Mathf.Clamp(high / 600, 0, 1)); _shakeTo = high > 1000 ? 0.008f : high > 200 ? 0.0028f : 0.004f; if (t > 4) LandTalk.Now("ld_cloud", 1); } if (high < 800) LandTalk.Now("ld_ground", 3);
            Craft.Thrust = high > 300 ? 0.22f : high > 120 ? 0.42f : high > 1.5f ? 0.86f : 0.45f; _engineTo = high > 300 ? -20 : high > 120 ? -11 : -4; if (high < 24) { if (!dusty) { dusty = true; Blow(true); } if (_dust != null) _dust.AmountRatio = Mathf.Clamp(1.1f - high / 26, 0.05f, 1); Craft.Glass.SetShaderParameter(Nm.Of("dust"), Mathf.Clamp(0.62f - high / 24, 0, 0.55f)); }
        });
        if (_skip) { await Hud.I.Fade(1, 0.35f); _fire = _fireTo = _cloud = _cloudTo = 0; Craft.GlobalTransform = pad; }
        await Settle(true);
    }
    /// <summary>Out of the bay through the throat, then round the stern to the side the star shines on, then forward along the ship and past her bow. Places are in the ship's own frame: her stern is at 252, her bow at -53, she is 97 wide.</summary>
    static LandPath Round(Transform3D bay, Vector3 star)
    {
        var o = bay.Origin; var x = -bay.Basis.Z; float s = star.X > 0.2f ? 1 : -1; var l = new LandPath { Runs = true }.To(0, o, bay.Basis).To(1.0f, o + Vector3.Up * 0.16f, bay.Basis).To(2.8f, o + x * 2.4f + Vector3.Up * 0.20f, bay.Basis).To(4.9f, o + x * 8.6f + Vector3.Up * 0.22f, bay.Basis).To(6.7f, o + x * 17.5f + Vector3.Up * 0.26f, bay.Basis).To(8.3f, o + x * 28.5f + Vector3.Up * 0.8f, bay.Basis);
        void K(float t, float px, float py, float pz, float ax, float ay, float az, float roll) { t += 3.4f; var p = new Vector3(px, py, pz); var d = (new Vector3(ax, ay, az) - p).Normalized(); l.To(t, p, Mathf.RadToDeg(Mathf.Asin(d.Y)), Mathf.RadToDeg(Mathf.Atan2(-d.X, -d.Z)), roll); }
        K(6.6f, 82, 2.5f, 84, 120, 7, 130, -11); K(9.2f, 108, 15, 140, 100, 34, 262, -14); if (s > 0) { K(12.0f, 118, 36, 226, 70, 48, 340, -18); K(14.8f, 98, 50, 300, 0, 44, 330, -22); K(17.8f, 58, 57, 326, 8, 18, 120, -12); } else { K(12.0f, 102, 36, 222, 40, 50, 330, -20); K(14.8f, 66, 52, 292, -60, 42, 318, -23); K(17.8f, -2, 58, 318, -10, 20, 120, -13); }
        K(21.2f, 37 * s, 48, 262, 5 * s, 3, 40, -2 * s); K(24.6f, 43 * s, 38, 150, 12 * s, 6, -60, 2 * s); K(27.6f, 38 * s, 31, 36, 30 * s, 20, -220, 1 * s); K(30.4f, 32 * s, 29, -76, 28 * s, 18, -400, 0); return l;
    }
    /// <summary>The way home: from ahead of the bow on her bright side, over the glass of the bridge, along to the door that opens for him, through the throat and in over the rails.</summary>
    static LandPath Back(Transform3D bay, Vector3 star)
    {
        var o = bay.Origin; var x = -bay.Basis.Z; float s = star.X > 0.2f ? 1 : -1; var l = new LandPath(); void K(float t, float px, float py, float pz, float ax, float ay, float az, float roll) { var p = new Vector3(px, py, pz); var d = (new Vector3(ax, ay, az) - p).Normalized(); l.To(t, p, Mathf.RadToDeg(Mathf.Asin(d.Y)), Mathf.RadToDeg(Mathf.Atan2(-d.X, -d.Z)), roll); }
        K(0, 150 * s, 52, -330, 0, 0, 40, 0); K(4.6f, 84 * s, 46, -190, 0, 0, 60, -3 * s); if (s < 0) K(8.2f, 22, 44, -112, 24, 0, 60, -6); K(s < 0 ? 11.4f : 8.4f, 104, 26, -34, 44, 0, 74, -5); K(s < 0 ? 14.2f : 11.4f, 132, 8, 44, 46, 0, o.Z, -2); var face = new Basis(bay.Basis.X * -1, Vector3.Up, bay.Basis.Z * -1).Orthonormalized(); float b = s < 0 ? 14.2f : 11.4f; l.To(b + 3.4f, o + x * 58 + Vector3.Up * 3.6f, face); l.To(b + 6.4f, o + x * 30 + Vector3.Up * 1.0f, face); l.To(b + 8.8f, o + x * 15.5f + Vector3.Up * 0.32f, face); l.To(b + 11.0f, o + x * 6.6f + Vector3.Up * 0.24f, face); l.To(b + 13.4f, o + x * 2.8f + Vector3.Up * 0.20f, face); l.To(b + 14.6f, o + x * 2.4f, face); return l;
    }
    /// <summary>Out over the bay with the star on the water, round in a wide turn above the arch, and back to the shelf with the nose to the hills. The view waits behind him until the ramp goes down.</summary>
    static LandPath Approach(Transform3D pad)
    {
        var o = pad.Origin; var l = new LandPath(); void K(float t, float x, float y, float z, float pitch, float yaw, float roll) => l.To(t * 0.92f, o + new Vector3(x, y, z), pitch, yaw, roll);
        K(0, -340, 2700, -3700, -12, 182, 4); K(5, -300, 1950, -2700, -13, 182, 3); K(9, -262, 1380, -1950, -14, 182, -2); K(13, -214, 930, -1270, -15, 183, -4); K(17, -150, 590, -690, -14, 184, -3); K(21, -84, 372, -180, -12, 184, 4); K(24.5f, -40, 262, 210, -9, 190, 20); K(27.5f, 22, 208, 420, -6, 232, 34); K(30.5f, 150, 168, 500, -3, 288, 33); K(33.5f, 226, 132, 384, -2, 338, 24); K(36.5f, 186, 98, 232, 0, 372, 6); K(39.5f, 96, 64, 118, 3, 378, -4); K(42.5f, 30, 34, 42, 6, 366, -2); K(45.5f, 4, 13, 8, 4, 360, 0); K(48.5f, 0, 2.6f, 0.6f, 1, 360, 0); K(50.4f, 0, 0, 0, 0, 360, 0); return l;
    }

    async Task Settle(bool felt)
    {
        _shakeTo = 0; _engineTo = _airTo = -60; Craft.Thrust = 0; Craft.GlobalTransform = Home.Pad; Blow(false); _skip = false; _canSkip = false; if (felt) { _shake = 0.035f; Sfx.I.Play("land_touch", 0); } await Hud.I.Fade(0, 0.8f); Say_("DOWN", 1, 0, 0, true); for (float t = 0; t < 3.4f; t += D) { Craft.Glass.SetShaderParameter(Nm.Of("dust"), Mathf.Max(0, 0.55f - t * 0.17f) * (felt ? 1 : 0)); Craft.Lamps = Mathf.MoveToward(Craft.Lamps, 1, D * 0.4f); await Frame(); } Craft.Glass.SetShaderParameter(Nm.Of("dust"), 0f); Craft.Glass.SetShaderParameter(Nm.Of("fire"), 0f); Atlas("ld_touch"); await Wait(1.4f);
    }
    void Blow(bool on)
    {
        if (!on) { if (_dust is { } q) { q.Emitting = false; _dust = null; GetTree().CreateTimer(6, false).Timeout += () => { if (IsInstanceValid(q)) q.QueueFree(); }; } return; }
        if (Home.Fx is not { } fx) return; _dust = fx.Puffs(130, 2.6f, 1.6f, 7.5f, 7, 15, 86, Vector3.Up, 0.2f, 1.6f, Home.World.Kind switch { WorldKind.Ice => new Color(0.66f, 0.74f, 0.80f), WorldKind.Ember => new Color(0.12f, 0.10f, 0.09f), _ => new Color(0.27f, 0.235f, 0.19f) }, 0.55f, false, 1.4f, null, 1.2f, 2.6f); Home.AddChild(_dust); _dust.GlobalPosition = Home.Pad.Origin + new Vector3(0, 0.5f, 0);
    }

    /// <summary>From the ground back to the bay. Leaves the screen black.</summary>
    public async Task Up(Transform3D bay, Vector3 up, bool seen, bool shipThere)
    {
        _canSkip = seen; var pad = Home.Pad; var o = pad.Origin; _glass.Up = true; _upNow = Vector3.Up; _wayNow = null; Say_("RAMP", 0, 0, 0, true); LandTalk.Now("ld_up"); Craft.Ramp = 0; Sfx.I.Play("land_ramp", -4, 1.05f); float wait = 0; while (Craft.RampAt > 0.02f && wait < 6 && !_skip) { wait += D; await Frame(); } Craft.Solid = false; Craft.Thrust = 0.3f; _engineTo = -10; _shakeTo = 0.003f; await Wait(1.2f); Blow(true); if (_dust != null) _dust.AmountRatio = 1;
        var way = new LandPath().To(0, o, 0, 0).To(2.4f, o + new Vector3(0, 2.2f, 0), 1, 0).To(5.4f, o + new Vector3(0, 22, 4), 2, 26, -5).To(9, o + new Vector3(6, 84, 10), 5, 118, -14).To(12.6f, o + new Vector3(30, 236, 96), 14, 168, -9).To(16.2f, o + new Vector3(4, 620, 420), 26, 180, 0).To(19.4f, o + new Vector3(-50, 1320, 980), 34, 182, 0).To(22, o + new Vector3(-100, 2200, 1560), 40, 182, 0); bool air = false;
        await Run(way.Length, t => { var p = way.At(t); Craft.GlobalTransform = p; float high = p.Origin.Y - o.Y; Say_(high < 40 ? "SURFACE" : high < 1000 || Bare ? "CLIMB" : "CLOUD", 0.42f * t / way.Length, high * (high > 900 ? 1 + 3.2f * Smooth((high - 900) / 1800) : 1), -1, true); Craft.Thrust = high < 60 ? 0.9f : 1; _engineTo = -3; _airTo = Bare ? -60 : high < 100 ? -40 : -14; float rough = Home.World.Look.Storm; _shakeTo = 0.004f + 0.012f * rough * Smooth(high / 200) + (high > 900 ? 0.004f : 0); _cloudTo = high > (Bare ? 1700 : 1000 - 500 * rough) ? 1 : 0; Craft.Glass.SetShaderParameter(Nm.Of("dust"), Mathf.Clamp(0.5f - high / 40, 0, 0.5f)); if (high > 40) Blow(false); Craft.Glass.SetShaderParameter(Nm.Of("wet"), Home.World.Look.Rain * Smooth(1 - high / 1200)); });
        if (_skip) await Hud.I.Fade(1, 0.35f); else { _cloudTo = 1; while (_cloud < 0.99f) await Frame(); } Craft.Glass.SetShaderParameter(Nm.Of("wet"), 0f); Craft.Glass.SetShaderParameter(Nm.Of("dust"), 0f); await Home.ToShip(); if (_skip || SpaceView.I is not { } s) { await Hud.I.Fade(1, 0.4f); Quiet(); return; }
        // out of the top of the cloud: black sky over the bright edge of the world. Then the ship from ahead, with the star on her, over her bow, down her dark side, and the one lit door
        var c = s.WorldCentre; float R = s.GlobeRadius; var home = Back(bay, s.StarDirection); var near = home.At(0); var e1 = near.Origin; var toMe = (e1 - c).Normalized(); up = up.Normalized(); float off = Mathf.Acos(Mathf.Clamp(up.Dot(toMe), -1, 1)); if (off > 0.95f) up = toMe.Slerp(up, 0.95f / off).Normalized(); var from = c + up * R * 1.018f; var along = e1 - from; along = (along - up * along.Dot(up)).Normalized(); if (along.LengthSquared() < 0.5f) along = up.Cross(Vector3.Right).Normalized(); var mid = c + up * R * 1.22f + along * R * 0.30f; const float T = 11; _cloudTo = 0; Craft.Lamps = 0.35f; float top = HighOver(s, bay.Origin); var back = near.Basis.Z;
        await Run(T, t => { float k = t / T, u = Smooth(k); var p = from.Lerp(mid, u).Lerp(mid.Lerp(e1, u), u); var q = from.Lerp(mid, u + 0.01f).Lerp(mid.Lerp(e1, u + 0.01f), u + 0.01f); _far = p; var way = (q - p).Normalized(); _upNow = (p - c).Normalized(); _wayNow = way; float hi = HighOver(s, p); Say_("CLIMB", 0.42f + 0.28f * k, hi, Mathf.Lerp(5200, 260, Smooth(k)), k < 0.5f); var nose = (along - _upNow * Mathf.Lerp(0.10f, 0.42f, Smooth(k * 1.6f))).Normalized(); var w = Basis.LookingAt(nose, _upNow.Lerp(Vector3.Up, Smooth((k - 0.4f) / 0.5f)).Normalized()).GetRotationQuaternion().Normalized(); Craft.GlobalTransform = new Transform3D(new Basis(w.Slerp(near.Basis.GetRotationQuaternion().Normalized(), Smooth((k - 0.52f) / 0.48f))), near.Origin + back * 420 * Mathf.Pow(1 - k, 2)); Craft.Thrust = k < 0.5f ? 1 - k : 0.2f; _engineTo = k < 0.5f ? -8 : -20; _airTo = -60; _shakeTo = 0.002f * (1 - k); if (t > 1.2f) LandTalk.Now("ld_up_air", 1); if (k > 0.55f && !Home.ShipSeen) { Home.ShipSeen = true; if (Fleet.I is { } f) f.Shown = true; } });
        if (!_skip) { _far = null; _wayNow = null; Home.Hum(true, 18); float all = home.Length, door = all - 14.6f - 1.6f; bool set = false; await Run(all + 0.5f, t => { Craft.GlobalTransform = home.At(t); if (Hangar.I is { } h && t > door) { h.Warn = true; h.BayDoor = t > door + 1.0f ? 1 : 0; } Say_(t < door + 0.4f ? "THE SHIP" : t < door + 1 + Hangar.Opening ? "BAY DOOR OPENING" : "BAY DOOR", 0.70f + 0.30f * t / all, top); Craft.Thrust = t > all - 0.4f ? 0 : 0.18f; _engineTo = t > all - 0.6f ? -60 : -19; _shakeTo = t > all - 2 ? 0.0025f : 0.001f; if (t > door + 0.6f) LandTalk.Now("ld_up_dock", 2); if (t > all && !set) { set = true; _shake = 0.02f; Sfx.I.Play("cradle_seal", -3); if (Hangar.I is { } g) g.BayDoor = 0; } }); }
        await Hud.I.Fade(1, 0.6f); Quiet();
    }
    /// <summary>A world with no air: no fire on the glass, no cloud, no sound outside. A curtain of ice hides the change instead.</summary>
    bool Bare => Home.World is { Airless: true };
    void Quiet() { _far = null; _wayNow = null; _glass.Shown = 0; _skip = false; _canSkip = false; _fire = _fireTo = _cloud = _cloudTo = 0; _engineTo = _airTo = -60; _shake = _shakeTo = 0; Craft.Thrust = 0; LandSign.Hint(""); }
    static void Atlas(string id) => LandTalk.Once(id);
    /// <summary>Let go of him, wherever he is.</summary>
    public void Release() { if (_grip) Letgo(); _seated = false; _in = 0; if (N is { } n) { n.SetPhysicsProcess(true); n.Body.Free(0.01f); } LandSign.Hint(""); }
}

/// <summary>Does one thing late in every frame, after the space outside has been drawn up.</summary>
public partial class LandFar : Node { public Action? Do; public override void _Process(double delta) => Do?.Invoke(); }
