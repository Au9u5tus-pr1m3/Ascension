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
    public void Push(Skeleton3D s) { s.SetBonePosePosition(0, Hips); for (int i = 0; i < Count; i++) s.SetBonePoseRotation(i, Q[i]); }
    /// <summary>How far a turn goes round an axis, in radians.</summary>
    public static float TwistOf(Quaternion q, Vector3 axis) { float d = q.X * axis.X + q.Y * axis.Y + q.Z * axis.Z; float a = 2 * Mathf.Atan2(d, q.W); return a > Mathf.Pi ? a - Mathf.Tau : a < -Mathf.Pi ? a + Mathf.Tau : a; }
    /// <summary>The shortest turn that takes one direction to another. Never throws, whatever it is given.</summary>
    public static Quaternion Arc(Vector3 a, Vector3 b)
    {
        a = a.Normalized(); b = b.Normalized(); float d = a.Dot(b); if (d > 0.999999f) return Quaternion.Identity; if (d < -0.99999f) { var x = a.Cross(Mathf.Abs(a.X) < 0.8f ? Vector3.Right : Vector3.Up).Normalized(); return new Quaternion(x, Mathf.Pi); }
        var c = a.Cross(b); return new Quaternion(c.X, c.Y, c.Z, 1 + d).Normalized();
    }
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
