using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>A pose: how far each joint is turned from standing at ease, and where the hips are for a body whose hips are one metre up.</summary>
internal sealed class ProPose
{
    public readonly Quaternion[] Q = new Quaternion[ProPeople.N]; public Vector3 Root;
    public ProPose() => Array.Fill(Q, Quaternion.Identity);
    public ProPose Copy() { var p = new ProPose { Root = Root }; Array.Copy(Q, p.Q, Q.Length); return p; }
    /// <summary>Turns joints a little further, in degrees: "neck:6,0,0 head:10,-6,0".</summary>
    public ProPose With(string s, float k = 1)
    {
        var p = Copy();
        foreach (var part in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        { var kv = part.Split(':'); var v = kv[1].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); int i = ProPeople.Index[kv[0]]; p.Q[i] = (p.Q[i] * Quaternion.FromEuler(new Vector3(Mathf.DegToRad(v[0]), Mathf.DegToRad(v[1]), Mathf.DegToRad(v[2])) * k)).Normalized(); }
        return p;
    }
    public static ProPose Mix(ProPose a, ProPose b, float k) { var p = new ProPose { Root = a.Root.Lerp(b.Root, k) }; for (int i = 0; i < p.Q.Length; i++) p.Q[i] = a.Q[i].Slerp(b.Q[i], k); return p; }
}

/// <summary>One recorded movement (CMU motion capture), already fitted to the film's bodies.</summary>
internal sealed class ProMove
{
    public string Name = ""; public float Fps; public int N; public bool Loop; public Vector3 Stride; public Quaternion[] Q = null!; public Vector3[] R = null!; public int Start;
    public float Seconds => N / Fps;
    /// <summary>The pose at a moment. Clips that do not loop hold their ends.</summary>
    public ProPose At(double s)
    {
        double f = s * Fps; int a, b; float k; if (Loop) { f -= Math.Floor(f / N) * N; a = Math.Min((int)f, N - 1); b = (a + 1) % N; k = (float)(f - a); } else { f = Math.Clamp(f, 0, N - 1.001); a = (int)f; b = Math.Min(a + 1, N - 1); k = (float)(f - a); }
        var p = new ProPose { Root = R[a].Lerp(R[b], k) }; for (int i = 0; i < ProPeople.N; i++) p.Q[i] = Q[a * ProPeople.N + i].Slerp(Q[b * ProPeople.N + i], k); return p;
    }
    /// <summary>A stretch of a longer recording as one that comes back to its own beginning.</summary>
    public static Dictionary<string, ProMove> Read(string path)
    {
        var d = new Dictionary<string, ProMove>(); var text = Godot.FileAccess.GetFileAsString(path); if (text.Length == 0) { GD.PushWarning($"[prologue] missing {path}"); return d; }
        using var doc = JsonDocument.Parse(text); int at = 0;
        foreach (var c in doc.RootElement.GetProperty("clips").EnumerateObject())
        {
            var e = c.Value; var m = new ProMove { Name = c.Name, Fps = e.GetProperty("fps").GetSingle(), N = e.GetProperty("n").GetInt32(), Loop = e.GetProperty("loop").GetBoolean(), Start = at }; var st = e.GetProperty("stride"); m.Stride = new Vector3(st[0].GetSingle(), st[1].GetSingle(), st[2].GetSingle());
            var q = e.GetProperty("q").GetBytesFromBase64(); var r = e.GetProperty("r").GetBytesFromBase64(); m.Q = new Quaternion[m.N * ProPeople.N]; m.R = new Vector3[m.N];
            for (int i = 0; i < m.Q.Length; i++) { float S(int k) => BitConverter.ToInt16(q, i * 8 + k * 2) / 32767f; m.Q[i] = new Quaternion(S(0), S(1), S(2), S(3)).Normalized(); }
            for (int i = 0; i < m.N; i++) m.R[i] = new Vector3(BitConverter.ToSingle(r, i * 12), BitConverter.ToSingle(r, i * 12 + 4), BitConverter.ToSingle(r, i * 12 + 8));
            d[c.Name] = m; at += m.N;
        }
        return d;
    }
}

internal static class ProPeople
{
    /// <summary>armt and foret are the halves of upper arm and forearm that carry part of the twist.</summary>
    public static readonly string[] Names = { "hips", "spine", "chest", "neck", "head", "clav_L", "arm_L", "fore_L", "hand_L", "thigh_L", "shin_L", "foot_L", "toe_L", "clav_R", "arm_R", "fore_R", "hand_R", "thigh_R", "shin_R", "foot_R", "toe_R", "armt_L", "foret_L", "armt_R", "foret_R" };
    public static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 7, 0, 9, 10, 11, 2, 13, 14, 15, 0, 17, 18, 19, 5, 7, 13, 15 };
    public const int N = 25;
    public static readonly Dictionary<string, int> Index = Names.Select((n, i) => (n, i)).ToDictionary(x => x.n, x => x.i);
    static readonly Dictionary<string, ProFolk> All = new(); static Dictionary<string, ProMove>? _moves;
    public static Dictionary<string, ProMove> Moves => _moves ??= ProMove.Read("res://assets/models/prologue/moves.json");
    static readonly ProMove Nothing = new() { Fps = 1, N = 1, Loop = true, Q = Enumerable.Repeat(Quaternion.Identity, N).ToArray(), R = new Vector3[1] };
    public static ProMove Move(string n) => Moves.TryGetValue(n, out var m) ? m : Nothing;
    public static ProFolk Get(string name) { if (All.TryGetValue(name, out var f)) return f; f = new ProFolk(name); f.Bake(); return All[name] = f; }
    public static void Reset() { All.Clear(); _moves = null; }

    /// <summary>INSTANCE_CUSTOM for one person. pace: 1 is the speed it was recorded at.</summary>
    public static Color Custom(string clip, float phase, float pace) { var m = Move(clip); return new Color(m.Start, m.N, phase, pace / m.Seconds); }
    public static Transform3D[] Solve(Vector3[] j, ProPose p, float lift)
    {
        var g = new Basis[N]; var o = new Vector3[N]; var m = new Transform3D[N];
        for (int i = 0; i < N; i++) { int q = Parent[i]; if (q < 0) { g[i] = new Basis(p.Q[i]); o[i] = j[i] + p.Root * j[i].Y + new Vector3(0, lift, 0); } else { g[i] = g[q] * new Basis(p.Q[i]); o[i] = o[q] + g[q] * (j[i] - j[q]); } m[i] = new Transform3D(g[i], o[i] - g[i] * j[i]); }
        return m;
    }
    static Quaternion Turn(Vector3 a, Vector3 b) { a = a.Normalized(); b = b.Normalized(); return a.Dot(b) < -0.9999f ? new Quaternion(Mathf.Abs(a.Y) < 0.9f ? a.Cross(Vector3.Up).Normalized() : a.Cross(Vector3.Right).Normalized(), Mathf.Pi) : new Quaternion(a, b); }
    /// <summary>Bends one arm so that the wrist comes to a point. elbow: the side the elbow points to. fingers and back: where the fingers and the back of the hand look, or nothing to leave the hand as it is.</summary>
    public static ProPose Reach(Vector3[] j, ProPose p, float lift, string side, Vector3 wrist, Vector3 elbow, Vector3? fingers = null, Vector3? back = null)
    {
        p = p.Copy(); var m = Solve(j, p, lift); int c = Index["clav_" + side], a = Index["arm_" + side], f = Index["fore_" + side], h = Index["hand_" + side], at = Index["armt_" + side], ft = Index["foret_" + side]; Vector3 up = j[f] - j[a], lo = j[h] - j[f], s = m[a] * j[a]; float u = up.Length(), l = lo.Length();
        var d = wrist - s; float r = Mathf.Min(d.Length(), (u + l) * 0.985f); d = d.Normalized(); var side_ = (elbow - d * elbow.Dot(d)).Normalized(); float k = (u * u + r * r - l * l) / (2 * r), q = Mathf.Sqrt(Mathf.Max(0, u * u - k * k)); var e = s + d * k + side_ * q; var w = s + d * r;
        Quaternion G(int i) => m[i].Basis.GetRotationQuaternion(); Quaternion ga = Turn(G(a) * up, e - s) * G(a), gf = Turn(ga * (G(a).Inverse() * G(f)) * lo, w - e) * (ga * (G(a).Inverse() * G(f))), gh = gf * p.Q[h];
        if (fingers is { } fd && back is { } bk) { var y0 = lo.Normalized(); float sg = side == "L" ? 1 : -1; var b0 = new Vector3(sg * 0.906f, 0, 0.42f); b0 = (b0 - y0 * b0.Dot(y0)).Normalized(); var y1 = fd.Normalized(); var b1 = (bk - y1 * bk.Dot(y1)).Normalized(); gh = (new Basis(y1.Cross(b1), y1, b1) * new Basis(y0.Cross(b0), y0, b0).Transposed()).GetRotationQuaternion(); }
        p.Q[a] = (G(c).Inverse() * ga).Normalized(); p.Q[at] = p.Q[a]; p.Q[f] = (ga.Inverse() * gf).Normalized(); p.Q[h] = (gf.Inverse() * gh).Normalized(); var ax = lo.Normalized(); var rel = p.Q[h]; float tw = 2 * Mathf.Atan2(new Vector3(rel.X, rel.Y, rel.Z).Dot(ax), rel.W); tw = Mathf.Wrap(tw, -Mathf.Pi, Mathf.Pi); p.Q[ft] = new Quaternion(ax, tw * 0.5f); return p;
    }
    /// <summary>The lowest point of the feet in a pose, for soles that lie "sole" under the bare foot.</summary>
    static float Low(Vector3[] j, ProPose p)
    {
        var m = Solve(j, p, 0); float lo = 1e9f;
        foreach (int s in new[] { 0, 8 }) { lo = Mathf.Min(lo, (m[12 + s] * new Vector3(j[12 + s].X, 0, j[12 + s].Z + 0.085f)).Y); lo = Mathf.Min(lo, (m[11 + s] * new Vector3(j[11 + s].X, 0, j[11 + s].Z - 0.045f)).Y); lo = Mathf.Min(lo, (m[11 + s] * new Vector3(j[11 + s].X, 0, j[12 + s].Z)).Y); }
        return lo;
    }
    /// <summary>The middle of a closed hand, from the wrist: along the fingers and towards the palm.</summary>
    public static Vector3 Fist(Vector3[] j, string side) { float sg = side == "L" ? 1 : -1; return (j[Index["hand_" + side]] - j[Index["fore_" + side]]).Normalized() * 0.078f - new Vector3(sg * 0.906f, 0, 0.42f) * 0.028f; }
    /// <summary>How far to raise a body so that over a whole clip its soles just reach the floor. Flight stays flight.</summary>
    public static float Lift(Vector3[] j, float sole, ProMove m) { var l = new List<float>(); for (int f = 0; f < m.N; f += Math.Max(1, m.N / 40)) l.Add(Low(j, m.At(f / m.Fps))); l.Sort(); return sole - l[l.Count / 8]; }
}

/// <summary>One dressed body, ready to be drawn hundreds of times with its own movement each time.</summary>
internal sealed class ProFolk
{
    public readonly ArrayMesh Mesh = new(); public readonly Vector3[] J = new Vector3[ProPeople.N]; public ImageTexture? Bones; public readonly float Sole;
    public ProFolk(string name)
    {
        var ps = Keep.Load<PackedScene>($"res://assets/models/prologue/{name}.glb"); if (ps == null) { GD.PushWarning($"[prologue] missing person {name}"); return; }
        var root = ps.Instantiate(); var sk = root.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First(); for (int i = 0; i < ProPeople.N; i++) J[i] = sk.GetBoneGlobalRest(sk.FindBone(ProPeople.Names[i])).Origin; var im = new ImporterMesh(); float low = 0;
        foreach (var mi in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            var map = new int[mi.Skin.GetBindCount()]; for (int i = 0; i < map.Length; i++) { var bn = mi.Skin.GetBindName(i).ToString(); if (bn == "") bn = sk.GetBoneName(mi.Skin.GetBindBone(i)); map[i] = ProPeople.Index[bn]; }
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                var a = mi.Mesh.SurfaceGetArrays(s); var v = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(); var bo = a[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array(); var we = a[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array(); int k = bo.Length / v.Length; foreach (var p in v) low = Mathf.Min(low, p.Y);
                var ci = new float[v.Length * 4]; var cw = new float[v.Length * 4]; for (int i = 0; i < v.Length; i++) for (int q = 0; q < 4; q++) { ci[i * 4 + q] = map[bo[i * k + q]]; cw[i * 4 + q] = we[i * k + q]; }
                var o = new Godot.Collections.Array(); o.Resize((int)Godot.Mesh.ArrayType.Max); foreach (var t in new[] { Godot.Mesh.ArrayType.Vertex, Godot.Mesh.ArrayType.Normal, Godot.Mesh.ArrayType.Color, Godot.Mesh.ArrayType.Index }) o[(int)t] = a[(int)t];
                o[(int)Godot.Mesh.ArrayType.Custom0] = ci; o[(int)Godot.Mesh.ArrayType.Custom1] = cw; long f = ((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift) | ((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift);
                im.AddSurface(Godot.Mesh.PrimitiveType.Triangles, o, null, null, null, "", (ulong)f);
            }
        }
        root.QueueFree(); im.GenerateLods(60, -1, new Godot.Collections.Array()); im.GetMesh(Mesh); Sole = -low; Mesh.CustomAabb = new Aabb(new Vector3(-1.1f, -0.1f, -1.1f), new Vector3(2.2f, 2.5f, 2.2f));
    }
    public void Bake()
    {
        int w = ProPeople.N * 3, n = Math.Max(1, ProPeople.Moves.Values.Sum(m => m.N)); var d = new float[w * n * 4];
        foreach (var c in ProPeople.Moves.Values)
        {
            float lift = ProPeople.Lift(J, Sole, c);
            for (int f = 0; f < c.N; f++) { var m = ProPeople.Solve(J, c.At(f / c.Fps), lift); for (int b = 0; b < ProPeople.N; b++) { var t = m[b]; int o = ((c.Start + f) * w + b * 3) * 4; for (int r = 0; r < 3; r++) { d[o + r * 4] = t.Basis.X[r]; d[o + r * 4 + 1] = t.Basis.Y[r]; d[o + r * 4 + 2] = t.Basis.Z[r]; d[o + r * 4 + 3] = t.Origin[r]; } } }
        }
        var bytes = new byte[d.Length * 4]; Buffer.BlockCopy(d, 0, bytes, 0, bytes.Length); Bones = ImageTexture.CreateFromImage(Image.CreateFromData(w, n, false, Image.Format.Rgbaf, bytes));
    }
    /// <summary>How a joint sits at a moment of a clip, for putting things in people's hands. Turned with the joint, at the joint.</summary>
    public Transform3D Where(string clip, string joint, double s = 0) { var c = ProPeople.Move(clip); int i = ProPeople.Index[joint]; var m = ProPeople.Solve(J, c.At(s), ProPeople.Lift(J, Sole, c))[i]; return new Transform3D(m.Basis, m * J[i]); }
    public Vector3 Fist(string clip, string side, double s = 0) { var h = Where(clip, "hand_" + side, s); return h.Origin + h.Basis * ProPeople.Fist(J, side); }
    /// <summary>Metres a second at which the clip's feet stand still on the ground.</summary>
    public float Pace(string clip) { var c = ProPeople.Move(clip); return c.Stride.Z * J[0].Y / c.Seconds; }
    public ShaderMaterial Dress(params (string, Variant)[] p) { var m = PKit.Shade("crowd", p); if (Bones != null) m.SetShaderParameter(Nm.Of("bones"), Bones); return m; }
}

/// <summary>A lead: full skeleton, real hair, moved by the edit.</summary>
internal sealed partial class ProLead : Node3D
{
    Skeleton3D? _sk; readonly Vector3[] _j = new Vector3[ProPeople.N]; readonly int[] _b = new int[ProPeople.N]; readonly Basis[] _g = new Basis[ProPeople.N]; public ShaderMaterial Body = null!, Hair = null!; float _sole; readonly Dictionary<string, float> _lift = new(); readonly Dictionary<string, List<MeshInstance3D>> _worn = new(); string _scene = "?";
    public ProLead(string name, params (string, Variant)[] p)
    {
        Body = PKit.Shade("figure", p); Hair = PKit.Shade("hair");
        var ps = Keep.Load<PackedScene>($"res://assets/models/prologue/{name}.glb"); if (ps == null) { GD.PushWarning($"[prologue] missing person {name}"); return; } var root = ps.Instantiate<Node3D>(); AddChild(root); _sk = root.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        for (int i = 0; i < ProPeople.N; i++) { _b[i] = _sk.FindBone(ProPeople.Names[i]); var r = _sk.GetBoneGlobalRest(_b[i]); _j[i] = r.Origin; _g[i] = r.Basis; }
        foreach (var mi in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) { mi.MaterialOverride = mi.Name.ToString().StartsWith("hair") ? Hair : Body; mi.ExtraCullMargin = 1; var nm = mi.Name.ToString(); if (nm.StartsWith("cloth")) { var k = nm.Length > 6 ? nm[6..] : ""; if (!_worn.TryGetValue(k, out var l)) _worn[k] = l = new(); l.Add(mi); } if (!mi.Name.ToString().StartsWith("hair")) _sole = Mathf.Max(_sole, -mi.Mesh.GetAabb().Position.Y); } Wear("");
    }
    /// <summary>Clothes hang differently in every scene: "cloth_talk" is worn when a talk clip plays, "cloth" when there is nothing better.</summary>
    void Wear(string clip) { var k = clip.Split('_')[0]; if (k == _scene) return; _scene = k; bool own = _worn.ContainsKey(k); foreach (var (n, l) in _worn) foreach (var m in l) m.Visible = n == (own ? k : ""); }
    float Lift(ProMove m) => _lift.TryGetValue(m.Name, out var l) ? l : _lift[m.Name] = ProPeople.Lift(_j, _sole, m);
    /// <summary>Where a joint is at a moment of a clip, in the lead's own space.</summary>
    public Transform3D Joint(string n, string clip, double s) { var c = ProPeople.Move(clip); int i = ProPeople.Index[n]; var m = ProPeople.Solve(_j, c.At(s), Lift(c))[i]; return new Transform3D(m.Basis, m * _j[i]); }
    public Vector3 Fist(string side, string clip, double s) { var h = Joint("hand_" + side, clip, s); return h.Origin + h.Basis * ProPeople.Fist(_j, side); }
    /// <summary>Carries a point or a thing that was placed on the body at ease along with one of its joints.</summary>
    public Transform3D Carry(string n, string clip, double s) { var c = ProPeople.Move(clip); return ProPeople.Solve(_j, c.At(s), Lift(c))[ProPeople.Index[n]]; }
    public Vector3 Rest(string n) => _j[ProPeople.Index[n]];
    public float Pace(string clip) { var c = ProPeople.Move(clip); return c.Stride.Z * _j[0].Y / c.Seconds; }
    /// <summary>Plays a clip from a moment of it. more: small turns on top, in degrees.</summary>
    public void Play(string clip, double s, string more = "", float k = 1) { Wear(clip); var c = ProPeople.Move(clip); var p = c.At(s); if (Upright > 0) foreach (int i in new[] { 3, 4 }) p.Q[i] = p.Q[i].Slerp(Quaternion.Identity, Upright); Take(more == "" ? p : p.With(more, k), Lift(c)); }
    /// <summary>0 the head moves as it was recorded, 1 it is held straight.</summary>
    public float Upright;
    public ProPose Reach(ProPose p, float lift, string side, Vector3 wrist, Vector3 elbow, Vector3? fingers = null, Vector3? back = null) => ProPeople.Reach(_j, p, lift, side, wrist, elbow, fingers, back);
    /// <summary>Plays a clip, but with both wrists on given points of the world: hands on a table, on a rail.</summary>
    public void Lean(string clip, double s, Vector3 left, Vector3 right, Vector3 fingers, Vector3 back, string more = "")
    {
        Wear(clip); var c = ProPeople.Move(clip); var p = c.At(s); if (more != "") p = p.With(more); float l = Lift(c); var inv = Transform.AffineInverse(); var b = inv.Basis;
        p = Reach(p, l, "L", inv * left, b * (Transform.Basis * new Vector3(0.7f, -0.5f, -0.5f)), b * fingers, b * back); p = Reach(p, l, "R", inv * right, b * (Transform.Basis * new Vector3(-0.7f, -0.5f, -0.5f)), b * fingers, b * back); Take(p, l);
    }
    /// <summary>Sole on the floor for a pose that was made by hand.</summary>
    public float Sole => _sole;
    public void Take(ProPose p, float lift)
    {
        if (_sk == null) return; var m = ProPeople.Solve(_j, p, lift);
        for (int i = 0; i < ProPeople.N; i++) { var g = new Transform3D(m[i].Basis * _g[i], m[i] * _j[i]); int q = ProPeople.Parent[i]; var l = q < 0 ? g : new Transform3D(m[q].Basis * _g[q], m[q] * _j[q]).AffineInverse() * g; _sk.SetBonePosePosition(_b[i], l.Origin); _sk.SetBonePoseRotation(_b[i], l.Basis.GetRotationQuaternion()); }
    }
}
