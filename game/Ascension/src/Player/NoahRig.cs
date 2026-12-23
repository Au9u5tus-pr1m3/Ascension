using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// Noah's skeleton as plain numbers: a pose is one turn per bone, worked out here and handed to the engine once a frame.
/// Every bone's own Y runs along it and its X is the hinge: a positive turn about X bends a joint the way it bends.
/// </summary>
public sealed class NoahRig
{
    public readonly string[] Name; public readonly int[] Parent; public readonly Vector3[] RestAt; public readonly Quaternion[] RestTurn; public readonly Vector3[] RestP; public readonly Quaternion[] RestG; public readonly int Count;
    /// <summary>The pose: one turn per bone against its parent, and where the hips are.</summary>
    public readonly Quaternion[] Q; public Vector3 Hips;
    /// <summary>The same pose in his own space, filled in by <see cref="Solve"/>.</summary>
    public readonly Quaternion[] G; public readonly Vector3[] P;
    readonly Dictionary<string, int> _i = new();
    /// <summary>Bones that have a left and a right: index 0 left, 1 right.</summary>
    public readonly int[] Clav, Delt, Arm1, Arm2, Fore1, Fore2, Hand, Hip, Leg1, Leg2, Shin1, Shin2, Foot, Toe1, Toes, Eye, LidU, LidD; public readonly int Root, Spine1, Spine2, Spine3, Chest, Neck1, Neck2, Head, Jaw;
    /// <summary>Lengths of upper arm, forearm, thigh and shin, in metres. They never change.</summary>
    public readonly float UpperArm, ForeArm, Thigh, Shin, FootHigh;

    public NoahRig(Skeleton3D s)
    {
        Count = s.GetBoneCount(); Name = new string[Count]; Parent = new int[Count]; RestAt = new Vector3[Count]; RestTurn = new Quaternion[Count]; RestP = new Vector3[Count]; RestG = new Quaternion[Count]; Q = new Quaternion[Count]; G = new Quaternion[Count]; P = new Vector3[Count];
        for (int i = 0; i < Count; i++) { Name[i] = s.GetBoneName(i); _i[Name[i]] = i; Parent[i] = s.GetBoneParent(i); var t = s.GetBoneRest(i); RestAt[i] = t.Origin; RestTurn[i] = t.Basis.GetRotationQuaternion().Normalized(); RestG[i] = Parent[i] < 0 ? RestTurn[i] : (RestG[Parent[i]] * RestTurn[i]).Normalized(); RestP[i] = Parent[i] < 0 ? RestAt[i] : RestP[Parent[i]] + RestG[Parent[i]] * RestAt[i]; }
        int[] Two(string n) => new[] { this[n + "_L"], this[n + "_R"] };
        Clav = Two("clav"); Delt = Two("delt"); Arm1 = Two("arm1"); Arm2 = Two("arm2"); Fore1 = Two("fore1"); Fore2 = Two("fore2"); Hand = Two("hand"); Hip = Two("hip"); Leg1 = Two("leg1"); Leg2 = Two("leg2"); Shin1 = Two("shin1"); Shin2 = Two("shin2"); Foot = Two("foot"); Toe1 = Two("toe1"); Toes = Two("toes"); Eye = Two("eye"); LidU = Two("lidU"); LidD = Two("lidD");
        Root = this["hips"]; Spine1 = this["spine1"]; Spine2 = this["spine2"]; Spine3 = this["spine3"]; Chest = this["chest"]; Neck1 = this["neck1"]; Neck2 = this["neck2"]; Head = this["head"]; Jaw = this["jaw"];
        UpperArm = RestP[Fore1[1]].DistanceTo(RestP[Arm1[1]]); ForeArm = RestP[Hand[1]].DistanceTo(RestP[Fore1[1]]); Thigh = RestP[Shin1[1]].DistanceTo(RestP[Leg1[1]]); Shin = RestP[Foot[1]].DistanceTo(RestP[Shin1[1]]); FootHigh = RestP[Foot[1]].Y; Reset(); Solve();
    }
    public int this[string n] => _i.TryGetValue(n, out var i) ? i : throw new KeyNotFoundException("bone " + n);
    public bool Has(string n) => _i.ContainsKey(n);
    public void Reset() { Array.Copy(RestTurn, Q, Count); Hips = RestAt[0]; }
    /// <summary>Work out every bone from the one named onwards (children always come after their parents).</summary>
    public void Solve(int from = 0) { for (int i = from; i < Count; i++) { int p = Parent[i]; if (p < 0) { G[i] = Q[i]; P[i] = Hips; } else { G[i] = (G[p] * Q[i]).Normalized(); P[i] = P[p] + G[p] * RestAt[i]; } } }
    /// <summary>Give a bone a turn in his own space. Solve again afterwards.</summary>
    public void SetWorld(int i, Quaternion g) => Q[i] = (Parent[i] < 0 ? g : G[Parent[i]].Inverse() * g).Normalized();
    /// <summary>A bone that runs along d and bends about h.</summary>
    public static Quaternion Frame(Vector3 d, Vector3 h) { d = d.Normalized(); h -= d * h.Dot(d); if (h.LengthSquared() < 1e-8f) h = d.Cross(Mathf.Abs(d.Y) < 0.9f ? Vector3.Up : Vector3.Right); h = h.Normalized(); return new Basis(h, d, h.Cross(d)).GetRotationQuaternion().Normalized(); }
    static Quaternion About(float rad) => new(Vector3.Up, rad);
    static void Split(Quaternion q, out Quaternion swing, out float twist) { twist = TwistOf(q, Vector3.Up); swing = (q * About(-twist)).Normalized(); }
    static Quaternion Part(Quaternion q, float k) => Mix(Quaternion.Identity, q, k);
    /// <summary>Turn a bone, and all that hangs on it, by a turn given in his own space. Solve again afterwards.</summary>
    public void Nudge(int i, Quaternion d) { var p = Parent[i] < 0 ? Quaternion.Identity : G[Parent[i]]; Q[i] = (p.Inverse() * d * p * Q[i]).Normalized(); }
    /// <summary>Two bones of fixed length from one place to another: the joint between them, and the place itself, pulled in when it is out of reach.</summary>
    static Vector3 Bend(Vector3 from, ref Vector3 to, Vector3 h, float a, float b)
    {
        var v = to - from; float d = v.Length(); var u = d < 1e-4f ? Vector3.Down : v / d; float m = (a + b) * 0.9985f; if (d > m || d < 1e-4f) { d = Mathf.Clamp(d, 0.05f, m); to = from + u * d; }
        d = Mathf.Max(d, Mathf.Abs(a - b) + 0.03f); float c = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1); h -= u * h.Dot(u); h = h.LengthSquared() < 1e-8f ? u.Cross(Vector3.Right).Normalized() : h.Normalized(); return from + u * (a * c) + u.Cross(h) * (a * Mathf.Sqrt(Mathf.Max(0, 1 - c * c)));
    }
    /// <summary>Put an ankle somewhere. The knee bends about the hinge it is given; hip, thigh and shin share out the turning.</summary>
    public void Leg(int s, Vector3 ankle, Quaternion foot, Vector3 hinge)
    {
        int a = Leg1[s], b = Leg2[s], c = Shin1[s], d = Shin2[s], f = Foot[s]; var H = P[a]; var knee = Bend(H, ref ankle, hinge, Thigh, Shin); var u = (ankle - H).Normalized(); var h = hinge - u * hinge.Dot(u); if (h.LengthSquared() < 1e-8f) h = Vector3.Right; h = h.Normalized();
        var L = Frame(knee - H, -h); var S = Frame(ankle - knee, h); Split(RestTurn[a].Inverse() * G[Parent[a]].Inverse() * L, out var sw, out float tw); Q[a] = (RestTurn[a] * sw * About(tw * 0.5f)).Normalized(); Q[b] = RestTurn[b] * About(tw * 0.5f); Q[Hip[s]] = (Part(RestTurn[a] * sw * RestTurn[a].Inverse(), 0.5f) * RestTurn[Hip[s]]).Normalized();
        Q[c] = (L.Inverse() * S).Normalized(); var ff = S.Inverse() * foot; Split(ff * RestTurn[f].Inverse(), out _, out float t2); Q[d] = RestTurn[d] * About(t2 * 0.6f); Q[f] = (About(-t2 * 0.6f) * ff).Normalized();
    }
    /// <summary>Put a wrist somewhere, the elbow towards a side. Collar bone, shoulder and forearm share out the turning.</summary>
    public void Arm(int s, Vector3 wrist, Quaternion hand, Vector3 elbow)
    {
        int a = Arm1[s], b = Arm2[s], c = Fore1[s], d = Fore2[s], f = Hand[s]; var S = P[a]; var h = elbow.Cross(wrist - S); var el = Bend(S, ref wrist, h, UpperArm, ForeArm); var u = (wrist - S).Normalized(); h -= u * h.Dot(u); if (h.LengthSquared() < 1e-8f) h = Vector3.Left; h = h.Normalized();
        var A = Frame(el - S, h); var F = Frame(wrist - el, h); Split(RestTurn[a].Inverse() * G[Parent[a]].Inverse() * A, out var sw, out float tw); Q[a] = (RestTurn[a] * sw * About(tw * 0.45f)).Normalized(); Q[b] = RestTurn[b] * About(tw * 0.55f); Q[Delt[s]] = (Part(RestTurn[a] * sw * RestTurn[a].Inverse(), 0.5f) * RestTurn[Delt[s]]).Normalized();
        var ff = F.Inverse() * hand; Split(ff * RestTurn[f].Inverse(), out _, out float t2); Q[c] = (A.Inverse() * F * About(t2 * 0.25f)).Normalized(); Q[d] = RestTurn[d] * About(t2 * 0.6f); Q[f] = (About(-t2 * 0.85f) * ff).Normalized();
    }
    public void Push(Skeleton3D s) { s.SetBonePosePosition(0, Hips); for (int i = 0; i < Count; i++) s.SetBonePoseRotation(i, Q[i]); }
    /// <summary>How far a turn goes round an axis, in radians.</summary>
    public static float TwistOf(Quaternion q, Vector3 axis) { float d = q.X * axis.X + q.Y * axis.Y + q.Z * axis.Z; float a = 2 * Mathf.Atan2(d, q.W); return a > Mathf.Pi ? a - Mathf.Tau : a < -Mathf.Pi ? a + Mathf.Tau : a; }
    /// <summary>The shortest turn that takes one direction to another. Never throws, whatever it is given.</summary>
    public static Quaternion Arc(Vector3 a, Vector3 b)
    {
        a = a.Normalized(); b = b.Normalized(); float d = a.Dot(b); if (d > 0.999999f) return Quaternion.Identity; if (d < -0.99999f) { var x = a.Cross(Mathf.Abs(a.X) < 0.8f ? Vector3.Right : Vector3.Up).Normalized(); return new Quaternion(x, Mathf.Pi); }
        var c = a.Cross(b); return new Quaternion(c.X, c.Y, c.Z, 1 + d).Normalized();
    }
    /// <summary>A turn about an axis that may have drifted a little from length one, or have no length at all: then nothing turns.</summary>
    public static Quaternion About(Vector3 axis, float angle) { float l = axis.Length(); return l > 1e-5f && float.IsFinite(l) && float.IsFinite(angle) ? new Quaternion(axis / l, angle) : Quaternion.Identity; }
    public static Quaternion Mix(Quaternion a, Quaternion b, float k) { if (a.Dot(b) < 0) b = -b; var q = new Quaternion(Mathf.Lerp(a.X, b.X, k), Mathf.Lerp(a.Y, b.Y, k), Mathf.Lerp(a.Z, b.Z, k), Mathf.Lerp(a.W, b.W, k)); return q.LengthSquared() < 1e-8f ? a : q.Normalized(); }
    public static Quaternion Rx(float deg) => new(Vector3.Right, Mathf.DegToRad(deg)); public static Quaternion Ry(float deg) => new(Vector3.Up, Mathf.DegToRad(deg)); public static Quaternion Rz(float deg) => new(Vector3.Back, Mathf.DegToRad(deg));
}

/// <summary>His recorded movement: real people walking, sitting, lying down (CMU motion capture), fitted to his bones by art/noah_moves.py.</summary>
public sealed class NoahMoves
{
    public sealed class Clip
    {
        public string Name = ""; public int Frames; public float Fps = 30; public bool Loop; public short[] Turn = []; public float[] Root = []; public float[] Extra = []; public int Bones;
        /// <summary>Metres a second he covers in it, and seconds for one whole round.</summary>
        public float Speed; public float Length => Frames / Fps;
        public Dictionary<string, float> Tag = new();
        /// <summary>The pose at a time in seconds, into a list of turns, and where the hips are.</summary>
        public void At(float t, Quaternion[] q, out Vector3 hips)
        {
            float f = t * Fps; if (Loop) f = Mathf.PosMod(f, Frames); else f = Mathf.Clamp(f, 0, Frames - 1); int a = Mathf.Min((int)f, Frames - 1), b = Loop ? (a + 1) % Frames : Mathf.Min(a + 1, Frames - 1); float k = f - a; int A = a * Bones * 4, B = b * Bones * 4;
            for (int i = 0; i < Bones; i++) q[i] = NoahRig.Mix(new Quaternion(Turn[A + i * 4], Turn[A + i * 4 + 1], Turn[A + i * 4 + 2], Turn[A + i * 4 + 3]).Normalized(), new Quaternion(Turn[B + i * 4], Turn[B + i * 4 + 1], Turn[B + i * 4 + 2], Turn[B + i * 4 + 3]).Normalized(), k);
            hips = new Vector3(Root[a * 3], Root[a * 3 + 1], Root[a * 3 + 2]).Lerp(new Vector3(Root[b * 3], Root[b * 3 + 1], Root[b * 3 + 2]), k);
        }
        public float X(int channel, float t) { int n = Extra.Length / Frames; float f = t * Fps; f = Loop ? Mathf.PosMod(f, Frames) : Mathf.Clamp(f, 0, Frames - 1); int a = Mathf.Min((int)f, Frames - 1), b = Loop ? (a + 1) % Frames : Mathf.Min(a + 1, Frames - 1); return Mathf.Lerp(Extra[a * n + channel], Extra[b * n + channel], f - a); }
    }
    public readonly Dictionary<string, Clip> All = new(); public string[] Bones = [];
    static NoahMoves? _one;
    public static NoahMoves Load()
    {
        if (_one != null) return _one; var m = _one = new NoahMoves(); const string path = "res://assets/models/props/noah_moves.json"; if (!Godot.FileAccess.FileExists(path)) { GD.Print("[noah] no movement file yet"); return m; }
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path)); var r = doc.RootElement; m.Bones = r.GetProperty("bones").EnumerateArray().Select(x => x.GetString()!).ToArray();
        static short[] S(JsonElement e) { var b = Convert.FromBase64String(e.GetString()!); var s = new short[b.Length / 2]; Buffer.BlockCopy(b, 0, s, 0, b.Length); return s; }
        static float[] F(JsonElement e) { var b = Convert.FromBase64String(e.GetString()!); var s = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, s, 0, b.Length); return s; }
        foreach (var c in r.GetProperty("clips").EnumerateObject())
        {
            var v = c.Value; var k = new Clip { Name = c.Name, Frames = v.GetProperty("frames").GetInt32(), Fps = (float)v.GetProperty("fps").GetDouble(), Loop = v.GetProperty("loop").GetBoolean(), Bones = m.Bones.Length, Turn = S(v.GetProperty("turn")), Root = F(v.GetProperty("root")) };
            if (v.TryGetProperty("extra", out var x)) k.Extra = F(x); if (v.TryGetProperty("speed", out var sp)) k.Speed = (float)sp.GetDouble(); if (v.TryGetProperty("tag", out var tg)) foreach (var t in tg.EnumerateObject()) k.Tag[t.Name] = (float)t.Value.GetDouble(); m.All[c.Name] = k;
        }
        return m;
    }
    public Clip? this[string n] => All.TryGetValue(n, out var c) ? c : null;
}
