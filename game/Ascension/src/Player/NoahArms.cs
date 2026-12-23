using Godot;

namespace Ascension;

/// <summary>
/// His upper body: he breathes, turns his head to what he looks at, and puts his hands on things. His arms have the length they have:
/// what is a little too far he leans to, what is out of reach he leaves alone.
/// </summary>
public partial class NoahBody
{
    sealed class HandState
    {
        public Transform3D? Want; public Transform3D Last = Transform3D.Identity; public string Pose = "rest"; public float Reach, Time = 0.35f, Press; public bool Far, Shut; public readonly float[] Now = new float[21], From = new float[21], To = new float[21]; public float T = 1, Dur = 0.25f; public float[]? Curl; public Node3D? Thing; public string How = "raise"; public float Hold;
    }
    readonly HandState[] _h = { new(), new() }; float _lookYaw, _lookPitch, _breath, _blink = 2, _shut; double _clock;

    /// <summary>One way to hold a hand, in degrees. Fingers index to little: bend at the knuckle, spread, bend at the middle and end joints. Thumb: across, away, roll, two bends.</summary>
    static readonly Dictionary<string, float[]> Holds = new()
    {
        ["rest"]    = [16, 1, 26, 14, 22, 0, 31, 17, 28, -1, 34, 19, 33, -3, 34, 20, 4, 0, 0, 12, 16], ["rest_on"] = [6, 4, 13, 8, 7, 1, 14, 8, 9, -2, 15, 9, 12, -7, 16, 9, -4, 8, 0, 6, 10],
        ["point"]   = [2, 0, 7, 4, 58, 0, 76, 40, 66, -1, 80, 42, 70, -3, 78, 42, 26, -8, 6, 26, 32],   ["grip"]    = [50, 1, 66, 38, 54, 0, 68, 40, 58, -1, 68, 40, 62, -4, 66, 38, 34, 2, 14, 22, 34],
        ["pinch"]   = [44, -2, 44, 22, 34, 0, 40, 20, 28, -2, 36, 18, 24, -5, 32, 18, 27, 2, 12, 12, 20], ["flat"]  = [-3, 6, 2, 1, -3, 1, 2, 1, -2, -5, 2, 1, -1, -11, 3, 2, -14, 14, -6, 0, 0],
        ["wipe"]    = [-2, 3, 8, 5, -1, 0, 9, 6, 1, -2, 10, 6, 3, -6, 11, 7, -8, 6, -4, 5, 8],          ["lever"]   = [42, 2, 56, 28, 48, 0, 60, 32, 54, -1, 62, 34, 60, -3, 60, 34, 12, -12, 4, 10, 10],
        ["open"]    = [-3, 6, 7, 3, -3, 1, 8, 4, -2, -4, 9, 4, 0, -10, 10, 5, -8, 9, -2, 4, 8],       ["fist"]    = [78, 0, 92, 52, 82, 0, 94, 54, 84, 0, 94, 54, 84, -2, 90, 50, 44, -6, 14, 30, 46],
    };
    static string Known(string p) => p switch { "press" => "point", "touch" => "rest_on", "reach" => "open", _ => Holds.ContainsKey(p) ? p : "rest" };

    /// <summary>Put a hand somewhere in the world, or null to let it hang. The place is the wrist: -Z runs along the fingers, +Y comes out of the back of the hand.
    /// His arms never stretch: he leans and turns to get there, and leaves it alone when it is out of reach.</summary>
    public void HandTo(bool left, Transform3D? at, string pose = "rest_on", float seconds = 0.35f) { var h = _h[left ? 0 : 1]; h.Want = at; if (at is { } a) { h.Last = a.Orthonormalized(); HandPose(left, pose); } else if (h.Thing == null) HandPose(left, "rest"); h.Time = Mathf.Max(0.02f, seconds); }
    /// <summary>Change how the fingers are held, without moving the hand.</summary>
    public void HandPose(bool left, string pose, float seconds = 0.25f) { var h = _h[left ? 0 : 1]; pose = Known(pose); if (pose == h.Pose && h.T >= 1) return; if (pose == h.Pose) return; h.Pose = pose; h.Curl = null; Array.Copy(h.Now, h.From, 21); Array.Copy(Holds[pose], h.To, 21); h.T = 0; h.Dur = Mathf.Max(0.02f, seconds); }
    /// <summary>Each finger for itself, thumb first: 0 open, 1 closed. Holds until the hand is given another pose, or null.</summary>
    public void Curl(bool left, params float[]? five) => _h[left ? 0 : 1].Curl = five;
    /// <summary>A push or a squeeze on top of the pose, 0 to 1.</summary>
    public void HandPress(bool left, float k) => _h[left ? 0 : 1].Press = Mathf.Clamp(k, 0, 1);
    /// <summary>True when that hand has arrived.</summary>
    public bool HandThere(bool left) { var h = _h[left ? 0 : 1]; return h.Want != null && !h.Far && h.Reach > 0.98f; }
    /// <summary>True when what that hand was asked for is further than he can reach from here.</summary>
    public bool HandFar(bool left) { var h = _h[left ? 0 : 1]; return h.Want != null && (h.Far || h.Shut); }
    /// <summary>Carry something in a hand while he walks, or null to put it away. "raise": forearm up in front, so it is in his own picture. "low": hanging at his side.
    /// The thing's own -Z is where it aims.</summary>
    public void Hold(bool left, Node3D? thing, string how = "raise") { var h = _h[left ? 0 : 1]; h.Thing = thing; h.How = how; if (thing != null) { HandPose(left, "grip"); if (!thing.IsInsideTree()) AddChild(thing); } else HandPose(left, "rest"); }

    Quaternion ChestTurn(NoahRig r) => (r.G[r.Chest] * r.RestG[r.Chest].Inverse()).Normalized();
    /// <summary>From a marker (fingers along -Z, back of the hand +Y) to the way his hand bone lies.</summary>
    static Quaternion HandTurn(Basis m) => new Basis(-m.X, -m.Z, -m.Y).GetRotationQuaternion().Normalized();

    void Gaze(NoahRig r, Transform3D fig, float d)
    {
        // where he looks: at a point, or where the player looks
        float yaw = 0, pitch = 0; bool any = false; var eyes = fig * EyeMiddle(r); if (_look is { } p) { var v = fig.Basis.Inverse() * (p - eyes); if (v.LengthSquared() > 0.01f) { v = (HeadFree(r).Inverse() * v).Normalized(); yaw = Mathf.Atan2(-v.X, -v.Z); pitch = Mathf.Asin(Mathf.Clamp(v.Y, -1, 1)); any = true; } }
        else if (_stance is "" or "stand" && Noah.I is { } n && IsInstanceValid(n) && n.HasControl) { yaw = Mathf.AngleDifference(fig.Basis.GetEuler().Y, n.Look.X); pitch = n.Look.Y; any = true; }
        if (!any) { yaw = 0.05f * Mathf.Sin((float)_clock * 0.31f); pitch = 0.02f * Mathf.Sin((float)_clock * 0.23f); } _lookYaw = Near(_lookYaw, Mathf.Clamp(yaw, -1.25f, 1.25f), 9, d); _lookPitch = Near(_lookPitch, Mathf.Clamp(pitch, -0.9f, 0.7f), 9, d);
        bool lying = _stance is "lie"; var up = HeadFree(r) * Vector3.Up; var right = HeadFree(r) * Vector3.Right; void Turn(int b, float y, float x) { r.Nudge(b, NoahRig.About(up, _lookYaw * y) * NoahRig.About(right, _lookPitch * x)); r.Solve(); }
        if (!lying) { Turn(r.Spine3, 0.10f, 0.03f); Turn(r.Chest, 0.10f, 0.04f); } Turn(r.Neck1, 0.20f, 0.22f); Turn(r.Neck2, 0.22f, 0.24f); Turn(r.Head, 0.34f, 0.42f);
        // breath: slower when he rests
        float rate = lying ? 0.19f : 0.24f + 0.16f * Mathf.Clamp(_speed / 3.3f, 0, 1); _breath += rate * d; float w = Mathf.Sin(_breath * Mathf.Tau), deep = lying ? 1.5f : 1; r.Nudge(r.Spine3, NoahRig.About(right, 0.006f * w * deep)); r.Nudge(r.Chest, NoahRig.About(right, 0.008f * w * deep)); r.Solve(); r.Nudge(r.Neck1, NoahRig.About(right, -0.012f * w * deep)); for (int s = 0; s < 2; s++) r.Nudge(r.Clav[s], NoahRig.About(ChestTurn(r) * Vector3.Back, (s == 0 ? -1 : 1) * 0.010f * w * deep)); r.Solve();
        // lids
        _blink -= d; if (_blink < 0) _blink = (float)GD.RandRange(2.4, 6.5); float b = _blink < 0.16f ? Mathf.Sin(_blink / 0.16f * Mathf.Pi) : 0; _shut = Mathf.Max(1 - _eyes, b * (_eyes > 0.5f ? 1 : 0)); float down = Mathf.Clamp(-_lookPitch * 7, -3, 5);
        for (int s = 0; s < 2; s++) { r.Q[r.LidU[s]] = r.RestTurn[r.LidU[s]] * NoahRig.Rx(Mathf.Lerp(13.5f + down, 42.5f, _shut)); r.Q[r.LidD[s]] = r.RestTurn[r.LidD[s]] * NoahRig.Rx(Mathf.Lerp(-1, -3.5f, _shut)); }
    }

    Vector3 EyeMiddle(NoahRig r) => r.P[r.Head] + HeadFree(r) * ((_eyeAt[0] + _eyeAt[1]) * 0.5f - r.RestP[r.Head]);
    static Quaternion HeadFree(NoahRig r) => (r.G[r.Head] * r.RestG[r.Head].Inverse()).Normalized();

    void Hands(NoahRig r, Transform3D fig, float d)
    {
        var inv = fig.AffineInverse(); var fr = fig.Basis.GetRotationQuaternion(); float lean = 0; var free = new Vector3[2]; var freeG = new Quaternion[2]; var freeEl = new Vector3[2]; var goal = new Vector3[2]; var goalG = new Quaternion[2]; var w = new float[2];
        for (int s = 0; s < 2; s++)
        {
            var h = _h[s]; float side = s == 0 ? -1 : 1; Transform3D? want = h.Want;
            if (want == null && h.Thing is { } th && IsInstanceValid(th) && h.How != "low")      // a thing held up in front of him: in his own picture when he is seen from inside, before his chest when not
            {
                bool own = !_whole && Noah.I is { } n && n.HasControl; var e = own ? Noah.I.Eye.GlobalTransform : new Transform3D(fig.Basis * new Basis(ChestTurn(r) * new Quaternion(Vector3.Right, _lookPitch * 0.6f)), fig * EyeMiddle(r)); h.Last = e * new Transform3D(new Basis(Vector3.Back, side * -1.15f) * new Basis(Vector3.Right, 0.22f), new Vector3(side * (own ? 0.20f : 0.17f), own ? -0.255f : -0.30f, own ? -0.33f : -0.34f)); want = h.Last;
            }
            else if (want is { } a) h.Last = a.Orthonormalized();
            h.Reach = Mathf.MoveToward(h.Reach, want != null && !h.Far && !h.Shut ? 1 : 0, d / h.Time); w[s] = Ease(h.Reach); h.Hold = Mathf.MoveToward(h.Hold, h.Thing != null || h.Want != null && !h.Far ? 1 : 0, d * 4); goal[s] = inv * h.Last.Origin; goalG[s] = (fr.Inverse() * HandTurn(h.Last.Basis)).Normalized();
        }
        // lean: shoulder first, then the back, never more than a man would
        float full = (r.UpperArm + r.ForeArm) * 0.985f;
        for (int s = 0; s < 2; s++)
        {
            var h = _h[s]; bool asked = h.Want != null || h.Thing != null && h.How != "low"; if (!asked && w[s] < 0.001f) { h.Far = false; continue; }
            var S = r.P[r.Arm1[s]]; float over = S.DistanceTo(goal[s]) - full, most = _stance is "" or "stand" or "table" ? 0.42f : 0.30f; if (h.Far ? over < (most - 0.06f) * 0.42f : over < most * 0.52f) h.Far = false; else h.Far = true;
            if (w[s] < 0.001f || over <= 0) continue; var to = (goal[s] - S).Normalized(); var c = r.P[r.Clav[s]]; var ax = (S - c).Cross(to); if (ax.LengthSquared() > 1e-6f) { r.Nudge(r.Clav[s], NoahRig.About(ax, Mathf.Min(0.24f, over / 0.17f) * w[s])); r.Solve(); }
            for (int i = 0; i < 4; i++) { S = r.P[r.Arm1[s]]; over = S.DistanceTo(goal[s]) - full; if (over < 0.002f || lean > most) break; to = (goal[s] - S).Normalized(); var arm = S - r.P[r.Spine1]; ax = arm.Cross(to); float lv = ax.Length(); if (lv < 0.05f) break; float an = Mathf.Min(Mathf.Min(over / lv, 0.16f), most - lean); lean += an; an *= w[s]; ax /= lv; foreach (var b in new[] { r.Spine1, r.Spine2, r.Spine3, r.Chest }) { r.Nudge(b, NoahRig.About(ax, an * 0.25f)); r.Solve(); } r.Nudge(r.Neck1, NoahRig.About(ax, -an * 0.5f)); r.Solve(); }
        }
        for (int s = 0; s < 2; s++) { free[s] = r.P[r.Hand[s]]; freeG[s] = r.G[r.Hand[s]]; freeEl[s] = r.P[r.Fore1[s]]; }
        for (int s = 0; s < 2; s++)
        {
            if (w[s] < 0.001f) continue; var S = r.P[r.Arm1[s]]; float side = s == 0 ? -1 : 1; var at = free[s].Lerp(goal[s], w[s]); at += (ChestTurn(r) * new Vector3(side * 0.05f, 0, -0.03f)) * Mathf.Sin(w[s] * Mathf.Pi); var turn = freeG[s].Normalized().Slerp(goalG[s], w[s]).Normalized();
            // the elbow hangs down and out; for a hand turned palm up or reaching across it moves with the hand
            var back = turn * Vector3.Up; var pole = ChestTurn(r) * new Vector3(side * 0.62f, -1f, 0.22f) - back * 0.45f; var own = freeEl[s] - S; own -= (free[s] - S).Normalized() * own.Dot((free[s] - S).Normalized()); pole = (own.LengthSquared() > 1e-5f ? own.Normalized() : pole.Normalized()).Lerp(pole.Normalized(), w[s]); r.Arm(s, at, turn, pole);
        }
        r.Solve(); for (int s = 0; s < 2; s++) Fingers(r, s, d); if (_log && (_logT -= d) < 0) { _logT = 0.5f; Tell(r, fig); }
    }
    readonly bool _log = Shot.I?.Arg("handlog") is { Length: > 0 }; float _logT;
    // --handlog 1: what his hands are doing, twice a second
    void Tell(NoahRig r, Transform3D fig)
    {
        r.Solve(); for (int s = 0; s < 2; s++) if (_h[s].Want != null || _h[s].Reach > 0.01f) { var h = _h[s]; var cam = GetViewport()?.GetCamera3D()?.GlobalTransform ?? Transform3D.Identity; var c = cam.Basis.Inverse() * fig.Basis; Vector3 V(int b, Vector3 a) => c * (r.G[b] * a); var palm = V(r.Hand[s], Vector3.Back); string t = ""; for (int f = 0; f < 5; f++) t += $" {V(_fin[s, f, 2], Vector3.Up).Dot(palm):0.0}/{V(_fin[s, f, 2], Vector3.Up).Dot(V(r.Hand[s], Vector3.Up)):0.0}"; Shot.I!.Log($"[hand {(s == 0 ? "left" : "right")}] {h.Pose} reach {h.Reach:0.00} far {h.Far} shut {h.Shut} t {h.T:0.00}; along {V(r.Hand[s], Vector3.Up):0.00} palm {palm:0.00} thumb side {V(r.Hand[s], Vector3.Right) * (s == 0 ? -1 : 1):0.00}; tips palm/along, thumb first:{t}; now {string.Join(',', h.Now.Select(x => $"{x:0}"))}"); }
    }

    void Fingers(NoahRig r, int s, float d)
    {
        var h = _h[s]; if (h.T < 1) { h.T = Mathf.Min(1, h.T + d / h.Dur); for (int i = 0; i < 21; i++) { float late = i < 16 ? i / 4 * 0.07f : 0.04f; h.Now[i] = Mathf.Lerp(h.From[i], h.To[i], Ease(Mathf.Clamp((h.T - late) / 0.75f, 0, 1))); } }
        if (h.Curl is { Length: 5 } own) { var open = Holds["open"]; var shut = Holds["fist"]; for (int i = 0; i < 21; i++) h.Now[i] = Mathf.Lerp(open[i], shut[i], own[i < 16 ? i / 4 + 1 : 0]); }
        float w = Mathf.Max(Ease(h.Reach), h.Hold); if (w < 0.001f) return; float side = s == 0 ? 1 : -1; bool one = h.Pose is "point" or "pinch", all = h.Pose is "grip" or "lever" or "fist";
        for (int f = 0; f < 4; f++) { int o = f * 4; float sq = all ? h.Press * 5 : one && f == 0 ? h.Press * 5 : 0; void Set(int j, Quaternion q) { int b = _fin[s, f + 1, j]; r.Q[b] = NoahRig.Mix(r.Q[b], r.RestTurn[b] * q, w); } Set(0, NoahRig.Rz(h.Now[o + 1] * side) * NoahRig.Rx(h.Now[o] + sq)); Set(1, NoahRig.Rx(h.Now[o + 2] + sq)); Set(2, NoahRig.Rx(h.Now[o + 3] + sq)); }
        { void Set(int j, Quaternion q) { int b = _fin[s, 0, j]; r.Q[b] = NoahRig.Mix(r.Q[b], r.RestTurn[b] * q, w); } Set(0, NoahRig.Ry(h.Now[18] * -side) * NoahRig.Rz(h.Now[17] * 0.8f * side) * NoahRig.Rx(h.Now[16] * 0.8f)); Set(1, NoahRig.Rx(h.Now[19] + h.Press * 4)); Set(2, NoahRig.Rx(h.Now[20] + h.Press * 4)); }
    }
    readonly int[,,] _fin = new int[2, 5, 3];

    /// <summary>After everything else: what he carries goes along with the hand that holds it.</summary>
    void Carried(NoahRig r, Transform3D fig)
    {
        for (int s = 0; s < 2; s++) if (_h[s].Thing is { } t && IsInstanceValid(t) && t.IsInsideTree())
        {
            var g = r.G[r.Hand[s]]; var palm = r.P[r.Hand[s]] + g * new Vector3(0, 0.082f, 0.030f); var fr = fig.Basis.GetRotationQuaternion();
            if (_h[s].How == "low") { var fw = fr * (g * Vector3.Up); var up = fr * (g * new Vector3(s == 0 ? -1 : 1, 0, 0)); t.GlobalTransform = new Transform3D(Basis.LookingAt(fw, Mathf.Abs(up.Dot(fw)) > 0.98f ? Vector3.Up : up), fig * palm); }
            else { bool own = !_whole && Noah.I is { } n && n.HasControl; var b = own ? Noah.I.Eye.GlobalBasis : fig.Basis * new Basis(ChestTurn(r) * new Quaternion(Vector3.Right, _lookPitch * 0.6f)); t.GlobalTransform = new Transform3D(b.Orthonormalized(), fig * palm); }
        }
    }

    // a closing lid cuts the corner over the ball, so the ball gives way a little behind it
    void Eyeballs(NoahRig r, Transform3D fig)
    {
        var t = HeadFree(r); for (int s = 0; s < 2; s++) if (_eyeM[s] is { } e)
        {
            var o = r.P[r.Head] + t * (_eyeAt[s] - r.RestP[r.Head] + new Vector3(0, 0, 0.0017f * _shut)); float y, x; if (_look is { } lp) { var v = (t.Inverse() * (fig.AffineInverse() * lp - o)).Normalized(); y = Mathf.Atan2(-v.X, -v.Z); x = Mathf.Asin(Mathf.Clamp(v.Y, -1, 1)); }
            else { double k = _clock * 0.7; y = 0.05f * Mathf.Sign(Mathf.Sin((float)k * 1.7f)) * Mathf.Abs(Mathf.Sin((float)k * 0.61f)); x = 0.02f * Mathf.Sign(Mathf.Sin((float)k * 1.1f)); }
            e.Transform = new Transform3D(new Basis(t * new Quaternion(Vector3.Up, Mathf.Clamp(y, -0.6f, 0.6f)) * new Quaternion(Vector3.Right, Mathf.Clamp(x, -0.45f, 0.4f))), o);
        }
    }
}
