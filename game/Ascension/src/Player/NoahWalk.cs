using Godot;

namespace Ascension;

/// <summary>
/// How he gets about: four recorded gaits run in step with each other, mixed by speed, and his feet. A foot that carries weight stays
/// exactly where it stands until it is lifted; the knees, the hips and the next step take up the difference. On the spot he turns by stepping.
/// </summary>
public partial class NoahBody
{
    sealed class FootState { public bool Down; public Vector3 At, Off, From; public float Yaw, OffYaw, FromYaw, Step = 1, Ground, Took; public Vector3 Up = Vector3.Up; public bool Known; }
    readonly FootState[] _foot = { new(), new() }; float _gait, _speed, _phase, _going, _idle, _heading, _air, _drop, _dropV, _sink, _fall, _still = 1; bool _backwards; Vector3 _was, _vel; bool _hasWas; float _rootYaw, _turnTo; bool _turning, _goes;
    static readonly string[] Gaits = { "slow", "walk", "brisk", "jog" };
    /// <summary>For tests without a player: where he stands, which way he looks (radians), and whether he is in the air.</summary>
    public (Vector3 At, float Yaw, bool Air)? Drive;
    /// <summary>A foot has just come down, for sounds and dust: which one, where, and how hard (0 to 1).</summary>
    public event Action<bool, Vector3, float>? Stepped;

    /// <summary>Where a foot stands, in the world, or null while it is on its way. For tests.</summary>
    public Vector3? FootAt(bool left) => _rig is { } r && _foot[left ? 0 : 1].Down ? _figAt * r.P[r.Foot[left ? 0 : 1]] : null;
    static float Ease(float t) => t * t * (3 - 2 * t);
    static float Near(float a, float b, float rate, float d) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * d));
    static Vector3 Flat(Vector3 v) => new(v.X, 0, v.Z);

    /// <summary>Work out speed and heading from where the root has gone, and the legs' share of the pose. root: the floor under him.</summary>
    void Stride(Vector3 root, float look, bool air, float d)
    {
        if (!_hasWas || root.DistanceTo(_was) > 0.8f) { _was = root; _vel = Vector3.Zero; _rootYaw = look; _hasWas = true; foreach (var f in _foot) { f.Down = false; f.Off = Vector3.Zero; f.OffYaw = 0; f.Known = false; f.Step = 1; } }
        var v = d > 1e-5f ? Flat(root - _was) / d : _vel; _was = root; _vel = _vel.Lerp(v, 1 - Mathf.Exp(-14 * d)); float s = _vel.Length(); _speed = Near(_speed, s, 12, d);
        // he faces where he looks: at once while he goes, by stepping round when he stands and the turn gets too much for his back
        float off = Mathf.AngleDifference(_rootYaw, look); bool going = s > 0.12f; _still = going ? 0 : _still + d;
        if (going) { _rootYaw += off * (1 - Mathf.Exp(-11 * d)); _turning = false; } else { if (Mathf.Abs(off) > 0.66f || _still > 1.4f && Mathf.Abs(off) > 0.30f) _turning = true; if (_turning) { float step = Mathf.Clamp(off * 7f, -3.6f, 3.6f) * d; _rootYaw += Mathf.Abs(step) > Mathf.Abs(off) ? off : step; if (Mathf.Abs(off) < 0.03f) _turning = false; } }
        _rootYaw = Mathf.Wrap(_rootYaw, -Mathf.Pi, Mathf.Pi);
        // forwards, sideways, or walking back: his hips turn towards the way he goes, and beyond a right angle the walk runs in reverse
        if (going) { float way = Mathf.AngleDifference(_rootYaw, Mathf.Atan2(-_vel.X, -_vel.Z)); if (_backwards ? Mathf.Abs(way) < 1.45f : Mathf.Abs(way) > 1.75f) _backwards = !_backwards; float h = _backwards ? Mathf.AngleDifference(Mathf.Pi, way) : way; _heading = Mathf.LerpAngle(_heading, h, 1 - Mathf.Exp(-10 * d)); } else _heading = Near(_heading, 0, 5, d);
        if (going && _gait < 0.25f && !_goes) { var f = v.LengthSquared() > 1e-4f ? v.Normalized() : _vel.Normalized(); float l = (_foot[0].At - root).Dot(f), rr = (_foot[1].At - root).Dot(f); bool left = l <= rr; if (_backwards) left = !left; _phase = left ? 0.60f : 0.10f; if (_backwards) _phase = left ? 0.98f : 0.48f; foreach (var x in _foot) if (x.Step < 1) { x.Step = 1; } } _goes = going;
        _gait = Near(_gait, going ? 1 : 0, going ? 13 : 7, d); _air = Near(_air, air ? 1 : 0, air ? 7 : 12, d);
        if (air) _fall = Mathf.Min(6, _fall + 9.8f * d); else if (_fall > 0.5f) { _dropV -= Mathf.Min(_fall * 0.34f, 1.7f); _fall = 0; } _dropV += (-_drop * 130 - _dropV * 17) * d; _drop = Mathf.Clamp(_drop + _dropV * d, -0.32f, 0.03f);
    }

    readonly Quaternion[] _a = new Quaternion[128], _b = new Quaternion[128]; float _conL, _conR;
    void Blend(NoahMoves.Clip c, float t, float k, NoahRig r, ref Vector3 hips) { c.At(t, _a, out var h); if (k >= 0.999f) { for (int i = 0; i < _map.Length; i++) if (_map[i] >= 0) r.Q[_map[i]] = _a[i]; hips = h; } else if (k > 0.001f) { for (int i = 0; i < _map.Length; i++) if (_map[i] >= 0) r.Q[_map[i]] = NoahRig.Mix(r.Q[_map[i]], _a[i], k); hips = hips.Lerp(h, k); } }

    /// <summary>The pose of a man standing or walking, before his feet have found the ground.</summary>
    void WalkPose(NoahRig r, float d)
    {
        var m = NoahMoves.Load(); var hips = r.RestAt[0]; _idle += d; if (m["idle"] is { } idle) { Blend(idle, _idle, 1, r, ref hips); _conL = _conR = 1; }
        if (_gait > 0.002f)
        {
            // the two gaits on either side of his speed
            float sp = Mathf.Max(_speed, 0.05f), stiff = 1 - 0.12f * _strain; int i = 0; while (i < Gaits.Length - 2 && m[Gaits[i + 1]] is { } n && sp > n.Speed) i++; if (m[Gaits[i]] is not { } a || m[Gaits[i + 1]] is not { } b) return;
            float k = Mathf.Clamp((sp - a.Speed) / Mathf.Max(0.01f, b.Speed - a.Speed), 0, 1), stride = Mathf.Lerp(a.Speed * a.Length, b.Speed * b.Length, k) * stiff, beat = sp / stride; if (sp < a.Speed) beat = Mathf.Lerp(0.55f / a.Length, beat, Mathf.Clamp(sp / a.Speed, 0, 1));
            _phase = Mathf.PosMod(_phase + (_backwards ? -beat : beat) * d * (1 - _air), 1); float full = Mathf.Clamp(sp / (a.Speed * 0.62f), 0.25f, 1) * _gait * (1 - _air * 0.7f); a.At(_phase * a.Length, _a, out var ha); b.At(_phase * b.Length, _b, out var hb);
            for (int j = 0; j < _map.Length; j++) if (_map[j] >= 0) r.Q[_map[j]] = NoahRig.Mix(r.Q[_map[j]], NoahRig.Mix(_a[j], _b[j], k), full); hips = hips.Lerp(ha.Lerp(hb, k), full);
            float cl = Mathf.Lerp(a.X(0, _phase * a.Length), b.X(0, _phase * b.Length), k), cr = Mathf.Lerp(a.X(1, _phase * a.Length), b.X(1, _phase * b.Length), k); _conL = Mathf.Lerp(1, cl, _gait); _conR = Mathf.Lerp(1, cr, _gait);
        }
        r.Hips = hips;
    }

    RayCast3D? _ray;
    /// <summary>What lies under this point? Asked for each foot in every frame, always with the same feeler: a question made anew each time leaves a dozen things a frame to be swept up.</summary>
    bool Floor(Vector3 at, float high, float low, out Vector3 hit, out Vector3 up)
    {
        hit = at; up = Vector3.Up; if (!IsInsideTree()) return false; if (_ray == null) AddChild(_ray = new RayCast3D { Name = "floor_feeler", Enabled = false, TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        _ray.GlobalTransform = new Transform3D(Basis.Identity, at + Vector3.Up * high); _ray.TargetPosition = new Vector3(0, -high - low, 0); _ray.CollisionMask = Footing; _ray.ForceRaycastUpdate(); if (!_ray.IsColliding()) { _ray.CollisionMask = 1; _ray.ForceRaycastUpdate(); if (!_ray.IsColliding()) return false; }
        hit = _ray.GetCollisionPoint(); up = _ray.GetCollisionNormal(); return up.Y > 0.5f;
    }

    /// <summary>The man of the recording stood with his feet a wide step apart and turned out. He stands at ease: a hand's width between the heels, the toes only a little outward.</summary>
    void Closer(ref Vector3 a, ref Quaternion g, ref Vector3 hinge)
    {
        float calm = 1 - Mathf.Min(1, _gait * 4); if (calm < 0.01f || !Walks(_stance)) return; var toe = g * Vector3.Up; var turn = new Quaternion(Vector3.Up, -Mathf.Atan2(-toe.X, -toe.Z) * 0.5f * calm);
        a.X *= 1 - 0.36f * calm; g = (turn * g).Normalized(); hinge = turn * hinge;
    }
    /// <summary>Set both feet on the ground, let the hips down as far as they must go, and bend the legs to fit.</summary>
    void Feet(NoahRig r, Transform3D fig, float d)
    {
        var inv = fig.AffineInverse(); var ankle = new Vector3[2]; var turn = new Quaternion[2]; var hinge = new Vector3[2]; float low = 0; bool idle = _gait < 0.06f && _air < 0.2f; var way = new Quaternion(Vector3.Up, _heading); float yaw = fig.Basis.GetEuler().Y;
        for (int s = 0; s < 2; s++)
        {
            var f = _foot[s]; float c = (s == 0 ? _conL : _conR) * (1 - Mathf.Min(1, _air * 2)); var a = way * r.P[r.Foot[s]]; var g = way * r.G[r.Foot[s]]; if (_gait < 1) { a = r.P[r.Foot[s]].Lerp(a, _gait); g = NoahRig.Mix(r.G[r.Foot[s]], g, _gait); } hinge[s] = way * (r.G[r.Shin1[s]] * Vector3.Right); Closer(ref a, ref g, ref hinge[s]); float lift = a.Y - r.FootHigh; var home = fig * new Vector3(a.X, 0, a.Z); var toe = fig.Basis.GetRotationQuaternion() * (g * Vector3.Up); float ty = Mathf.Atan2(-toe.X, -toe.Z);
            if (f.Step < 1)      // a step on the spot, to stand comfortably again
            {
                f.Step = Mathf.Min(1, f.Step + d / f.Took); float k = Ease(f.Step); var at = f.From.Lerp(home, k); f.Off = at - home; f.OffYaw = Mathf.AngleDifference(ty, Mathf.LerpAngle(f.FromYaw, ty, k)); lift += Mathf.Sin(k * Mathf.Pi) * 0.055f; c = 0; f.Down = false; if (!idle) f.Step = 1; if (f.Step >= 1) { f.Down = true; f.At = home; f.Yaw = ty; f.Known = false; Stepped?.Invoke(s == 0, home, 0.25f); }
            }
            else if (f.Down)
            {
                f.Off = f.At - home; f.Off.Y = 0; f.OffYaw = Mathf.AngleDifference(ty, f.Yaw); if (c < 0.42f || f.Off.Length() > (idle ? 0.55f : 0.24f)) f.Down = false;
                else if (idle && (f.Off.Length() > 0.085f || Mathf.Abs(f.OffYaw) > 0.42f) && _foot[1 - s].Step >= 1 && _foot[1 - s].Down && f.Off.Length() + Mathf.Abs(f.OffYaw) * 0.25f >= _foot[1 - s].Off.Length() + Mathf.Abs(_foot[1 - s].OffYaw) * 0.25f - 1e-3f) { f.Step = 0; f.Took = _turning ? 0.25f : 0.34f; f.From = home + f.Off; f.FromYaw = f.Yaw; f.Down = false; }
            }
            else
            {
                float k = Mathf.Exp(-13 * d); f.Off *= k; f.OffYaw *= k; if (c > 0.55f) { f.Down = true; f.At = home + f.Off; f.Yaw = ty + f.OffYaw; if (_gait > 0.15f) Stepped?.Invoke(s == 0, f.At, Mathf.Clamp(0.35f + _speed * 0.18f, 0, 1)); }
            }
            // the ground just there: a step, a slope, a stone
            var spot = home + Flat(f.Off); float gy = fig.Origin.Y; var up = Vector3.Up; if (_air < 0.5f && Floor(spot with { Y = fig.Origin.Y }, 0.55f, 0.62f, out var hit, out var nn)) { gy = hit.Y; up = nn; } f.Ground = f.Known ? Near(f.Ground, gy, f.Down ? 26 : 17, d) : gy; f.Up = f.Known ? f.Up.Lerp(up, 1 - Mathf.Exp(-14 * d)).Normalized() : up; f.Known = true;
            float tilt = Mathf.Clamp(c * 1.4f, 0, 1); var world = new Vector3(spot.X, f.Ground + r.FootHigh * Mathf.Lerp(1, f.Up.Y, tilt) + Mathf.Max(lift, -0.02f), spot.Z) + f.Up * 0; ankle[s] = inv * world; turn[s] = (fig.Basis.GetRotationQuaternion().Inverse() * NoahRig.Mix(Quaternion.Identity, NoahRig.Arc(Vector3.Up, f.Up), tilt) * new Quaternion(Vector3.Up, f.OffYaw) * fig.Basis.GetRotationQuaternion() * g).Normalized();
            low = Mathf.Min(low, f.Ground - fig.Origin.Y);
        }
        if (_air > 0.01f)      // nothing under him: the legs hang and trail a little, one behind the other
        {
            var drag = fig.Basis.Inverse() * _vel * 0.05f; for (int s = 0; s < 2; s++) { var a = r.Hips + new Vector3((s == 0 ? -1 : 1) * 0.11f, -0.87f + (s == 0 ? 0.05f : 0), s == 0 ? 0.02f : 0.17f) - Flat(drag); ankle[s] = ankle[s].Lerp(a, _air); turn[s] = NoahRig.Mix(turn[s], new Quaternion(Vector3.Right, -(s == 0 ? 0.35f : 0.75f)) * r.RestG[r.Foot[s]], _air); }
        }
        // hips: down to the lower foot, down in a landing, and never so high that a leg would have to stretch
        _sink = Near(_sink, Mathf.Clamp(low, -0.45f, 0) * 0.85f * (1 - _air), 9, d); var h = r.Hips; h.Y += _sink + _drop; float need = 0; var way2 = NoahRig.Mix(Quaternion.Identity, new Quaternion(Vector3.Up, _heading * 0.72f), _gait); r.Hips = h; if (Mathf.Abs(_heading) > 0.01f && _gait > 0.01f) { r.Nudge(r.Root, way2); var back = new Quaternion(Vector3.Up, -_heading * 0.72f * _gait / 3); r.Solve(); r.Nudge(r.Spine1, back); r.Nudge(r.Spine2, back); r.Nudge(r.Spine3, back); } r.Solve();
        for (int s = 0; s < 2; s++) { var j = r.P[r.Leg1[s]]; var v = ankle[s] - j; float reach = (r.Thigh + r.Shin) * 0.9965f, flat = new Vector2(v.X, v.Z).Length(); if (v.Length() > reach && flat < reach) need = Mathf.Max(need, j.Y - (ankle[s].Y + Mathf.Sqrt(reach * reach - flat * flat))); }
        if (need > 0) { r.Hips = r.Hips with { Y = r.Hips.Y - Mathf.Min(need, 0.4f) }; r.Solve(); }
        for (int s = 0; s < 2; s++) r.Leg(s, ankle[s], turn[s], hinge[s]); r.Solve();
    }
}
