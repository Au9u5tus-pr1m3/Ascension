using System.Globalization;
using Godot;

namespace Ascension;

/// <summary>A pose: a turn for each joint, in degrees, measured from the rest pose. "arm_L:-20,0,-34 root:0,-0.1,0"</summary>
internal sealed class ProPose
{
    public readonly Vector3[] R = new Vector3[ProPeople.N]; public Vector3 Root; public bool Feet = true; public float Lift;
    public static ProPose Of(string s) { var p = new ProPose(); return p.With(s); }
    public ProPose With(string s)
    {
        var q = Copy();
        foreach (var part in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split(':'); if (kv[0] == "free") { q.Feet = false; continue; }
            var v = kv[1].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); var w = new Vector3(v[0], v[1], v[2]);
            if (kv[0] == "root") q.Root = w; else q.R[ProPeople.Index[kv[0]]] = w;
        }
        return q;
    }
    public ProPose Copy() { var p = new ProPose { Root = Root, Feet = Feet, Lift = Lift }; Array.Copy(R, p.R, R.Length); return p; }
    public static ProPose Mix(ProPose a, ProPose b, float k) { var p = new ProPose { Root = a.Root.Lerp(b.Root, k), Feet = a.Feet && b.Feet, Lift = Mathf.Lerp(a.Lift, b.Lift, k) }; for (int i = 0; i < p.R.Length; i++) p.R[i] = a.R[i].Lerp(b.R[i], k); return p; }
    public ProPose Mirror() { var p = Copy(); for (int i = 5; i < 13; i++) { p.R[i] = Flip(R[i + 8]); p.R[i + 8] = Flip(R[i]); } for (int i = 0; i < 5; i++) p.R[i] = Flip(R[i]); p.Root.X = -Root.X; return p; }
    static Vector3 Flip(Vector3 v) => new(v.X, -v.Y, -v.Z);
}

internal static class ProPeople
{
    public static readonly string[] Names = { "hips", "spine", "chest", "neck", "head", "clav_L", "arm_L", "fore_L", "hand_L", "thigh_L", "shin_L", "foot_L", "toe_L", "clav_R", "arm_R", "fore_R", "hand_R", "thigh_R", "shin_R", "foot_R", "toe_R" };
    public static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 7, 0, 9, 10, 11, 2, 13, 14, 15, 0, 17, 18, 19 };
    public const int N = 21;
    public static readonly Dictionary<string, int> Index = Names.Select((n, i) => (n, i)).ToDictionary(x => x.n, x => x.i);
    static readonly Dictionary<string, ProFolk> All = new();
    public static readonly Dictionary<string, (int start, int count)> Clips = new();
    static readonly List<ProPose> Frames = new();

    public const string Stand = "arm_L:0,0,-35 fore_L:27,0,0 arm_R:0,0,35 fore_R:27,0,0 thigh_L:0,0,-6 thigh_R:0,0,6 ";
    static float Curve(float p, params float[] kv)
    {
        p -= Mathf.Floor(p); int n = kv.Length / 2;
        for (int i = 0; i < n; i++)
        {
            float a = kv[2 * i], b = i + 1 < n ? kv[2 * i + 2] : 1 + kv[0]; if (p < a || p > b) continue;
            float v0 = kv[2 * ((i + n - 1) % n) + 1], v1 = kv[2 * i + 1], v2 = kv[2 * ((i + 1) % n) + 1], v3 = kv[2 * ((i + 2) % n) + 1], t = (p - a) / Mathf.Max(b - a, 1e-4f);
            return 0.5f * (2 * v1 + (v2 - v0) * t + (2 * v0 - 5 * v1 + 4 * v2 - v3) * t * t + (3 * v1 - v0 - 3 * v2 + v3) * t * t * t);
        }
        return kv[1];
    }
    public static ProPose Run(float ph, float lean = 14, string more = "")
    {
        var p = ProPose.Of(Stand + "neck:-6,0,0 " + more);
        void Leg(string s, float q)
        {
            float hip = Curve(q, 0, 34, .15f, 14, .36f, -22, .5f, -10, .66f, 28, .82f, 56, .93f, 46), knee = Curve(q, 0, 16, .14f, 38, .34f, 14, .5f, 74, .64f, 112, .8f, 72, .93f, 24), ank = Curve(q, 0, -6, .2f, -18, .38f, 26, .6f, 18, .85f, -8);
            p.R[Index["thigh_" + s]] = new Vector3(-hip, 0, s == "L" ? -7 : 7); p.R[Index["shin_" + s]] = new Vector3(knee, 0, 0); p.R[Index["foot_" + s]] = new Vector3(ank, 0, 0);
        }
        Leg("L", ph); Leg("R", ph + 0.5f); float sw = Mathf.Sin(Mathf.Tau * (ph + 0.05f));
        p.R[Index["hips"]] = new Vector3(lean * 0.4f, -8 * sw, 0); p.R[Index["spine"]] = new Vector3(lean * 0.3f, 7 * sw, 0); p.R[Index["chest"]] = new Vector3(lean * 0.3f, 13 * sw, 0);
        if (!more.Contains("arm_L")) { p.R[Index["arm_L"]] = new Vector3(10 + 40 * sw, 0, -32); p.R[Index["fore_L"]] = new Vector3(-48 + 14 * sw, 0, 0); }
        if (!more.Contains("arm_R")) { p.R[Index["arm_R"]] = new Vector3(10 - 40 * sw, 0, 32); p.R[Index["fore_R"]] = new Vector3(-48 - 14 * sw, 0, 0); }
        float fl = Mathf.Max(0, Mathf.Sin(Mathf.Tau * (2 * ph - 0.72f))); p.Lift = 0.075f * fl; return p;
    }
    public static ProPose Walk(float ph, string more = "")
    {
        var p = ProPose.Of(Stand + more);
        void Leg(string s, float q)
        {
            float hip = Curve(q, 0, 26, .15f, 17, .32f, 2, .5f, -14, .62f, -4, .77f, 22, .9f, 29), knee = Curve(q, 0, 4, .12f, 17, .32f, 6, .5f, 14, .62f, 44, .74f, 60, .88f, 22), ank = Curve(q, 0, -4, .1f, 6, .4f, -9, .54f, 18, .7f, 4, .9f, -4);
            p.R[Index["thigh_" + s]] = new Vector3(-hip, 0, s == "L" ? -5 : 5); p.R[Index["shin_" + s]] = new Vector3(knee, 0, 0); p.R[Index["foot_" + s]] = new Vector3(ank, 0, 0);
        }
        Leg("L", ph); Leg("R", ph + 0.5f); float sw = Mathf.Sin(Mathf.Tau * (ph + 0.02f));
        if (!more.Contains("hips")) p.R[Index["hips"]] = new Vector3(2, -5 * sw, 0); if (!more.Contains("chest")) p.R[Index["chest"]] = new Vector3(1, 9 * sw, 0);
        if (!more.Contains("arm_L")) { p.R[Index["arm_L"]] = new Vector3(4 + 20 * sw, 0, -35); p.R[Index["fore_L"]] = new Vector3(16 + 8 * sw, 0, 0); }
        if (!more.Contains("arm_R")) { p.R[Index["arm_R"]] = new Vector3(4 - 20 * sw, 0, 35); p.R[Index["fore_R"]] = new Vector3(16 - 8 * sw, 0, 0); }
        return p;
    }

    static void Clip(string name, int n, Func<float, ProPose> f) { Clips[name] = (Frames.Count, n); for (int i = 0; i < n; i++) Frames.Add(f(i / (float)n)); }
    static void Still(string name, string s) => Clip(name, 1, _ => ProPose.Of(Stand + s));
    static float S(float p, float o = 0) => Mathf.Sin(Mathf.Tau * (p + o));

    static void MakeClips()
    {
        if (Clips.Count > 0) return;
        Clip("run", 16, p => Run(p)); Clip("run_b", 16, p => Run(p, 20, "arm_R:-150,0,24 fore_R:-10,0,0")); Clip("walk", 16, p => Walk(p));
        Clip("walk_down", 16, p => Walk(p, "neck:14,0,0 head:16,0,0 arm_L:-14,0,-33 fore_L:-20,14,0 arm_R:-14,0,33 fore_R:-20,-14,0"));
        Clip("walk_torch", 16, p => Walk(p, "neck:4,0,0 clav_R:0,2,10 arm_R:10,17,16 fore_R:-45,21,0"));
        // people waiting: weight on one leg, breathing, a glance
        Clip("wait_a", 8, p => ProPose.Of(Stand + $"hips:0,4,3 spine:1,0,-3 chest:{1.2f * S(p):0.00},0,-1 neck:12,0,0 head:{14 + 2 * S(p):0.0},{6 * S(p, .2f):0.0},0 thigh_R:-6,0,10 shin_R:10,0,0 arm_L:-6,0,-33 arm_R:-4,0,33"));
        Clip("wait_b", 8, p => ProPose.Of(Stand + $"hips:0,-6,-3 spine:0,0,3 chest:{1.4f * S(p):0.00},4,0 neck:2,8,0 head:4,{14 + 8 * S(p):0.0},0 arm_L:-26,0,-28 fore_L:-52,34,0 arm_R:-26,0,28 fore_R:-52,-34,0"));
        Clip("wait_c", 8, p => ProPose.Of(Stand + $"hips:0,0,2 chest:{1.2f * S(p):0.00},0,0 neck:-4,0,0 head:-6,{-12 + 6 * S(p):0.0},0 thigh_L:-3,0,-9 arm_L:4,0,-30 fore_L:-10,40,0 arm_R:4,0,30 fore_R:-10,-40,0"));
        Clip("umb", 8, p => ProPose.Of(Stand + $"chest:{1.2f * S(p):0.00},0,0 neck:6,0,0 head:6,{5 * S(p, .3f):0.0},0 clav_R:0,6,6 arm_R:{-16 + S(p):0.0},19,13 fore_R:-44,29,0 arm_L:-6,0,-33"));
        // protest
        Clip("pump", 12, p => ProPose.Of(Stand + $"hips:-2,{6 * S(p):0.0},0 spine:-4,0,0 chest:{-4 + 6 * S(p):0.0},{-10 * S(p):0.0},0 neck:-8,0,0 head:-10,0,0 clav_L:0,-4,12 arm_L:{24 + 8 * S(p):0.0},-18,-33 fore_L:-51,-36,0 clav_R:0,15,{-24 - 6 * S(p):0.0} arm_R:{-158 + 16 * S(p, .5f):0.0},-14,9 fore_R:{10 - 46 * Mathf.Max(0, S(p, .5f)):0.0},-30,0 thigh_L:-14,0,-7 shin_L:16,0,0"));
        Clip("pump_b", 12, p => ProPose.Of(Stand + $"hips:2,{-8 * S(p):0.0},0 chest:{4 + 8 * S(p):0.0},{12 * S(p):0.0},0 head:-12,0,0 clav_L:0,0,-12 arm_L:{-146 + 30 * S(p, .5f):0.0},0,-22 fore_L:{-30 - 34 * Mathf.Max(0, S(p, .5f)):0.0},0,0 arm_R:{-120 + 34 * S(p):0.0},0,26 fore_R:-40,0,0 thigh_R:-16,0,8 shin_R:20,0,0"));
        Clip("shout", 10, p => ProPose.Of(Stand + $"hips:4,0,0 spine:6,0,0 chest:{8 + 5 * S(p):0.0},0,0 neck:-10,0,0 head:{-14 + 4 * S(p):0.0},0,0 arm_L:{-54 + 8 * S(p):0.0},0,-20 fore_L:-60,16,0 arm_R:{-60 - 8 * S(p):0.0},0,20 fore_R:-56,-16,0 thigh_L:-22,0,-7 shin_L:26,0,0 thigh_R:10,0,7"));
        Clip("push", 10, p => ProPose.Of(Stand + $"hips:12,0,0 spine:10,0,0 chest:{12 + 4 * S(p):0.0},0,0 neck:-18,0,0 head:-14,0,0 clav_L:0,-15,25 arm_L:{-105 + 6 * S(p):0.0},9,-18 fore_L:12,-1,0 clav_R:0,15,-28 arm_R:{-116 - 6 * S(p):0.0},-10,16 fore_R:23,-9,0 thigh_L:-44,0,-7 shin_L:48,0,0 thigh_R:22,0,7 shin_R:14,0,0 foot_R:24,0,0"));
        Clip("horn", 10, p => ProPose.Of(Stand + $"hips:-4,0,0 spine:-6,0,0 chest:{-8 + 2 * S(p):0.0},0,0 neck:-6,0,0 head:-8,0,0 clav_L:0,-15,28 arm_L:{-150 + 14 * S(p):0.0},18,-5 fore_L:{24 - 14 * S(p):0.0},38,0 clav_R:0,-20,-28 arm_R:-65,22,23 fore_R:-36,68,0 thigh_L:-10,0,-12 shin_L:10,0,0 thigh_R:6,0,12"));
        // police
        Clip("shield", 8, p => ProPose.Of(Stand + $"hips:4,-24,0 spine:4,6,0 chest:{5 + 1.2f * S(p):0.0},10,0 neck:2,6,0 head:2,4,0 clav_L:0,-12,-14 arm_L:9,-27,3 fore_L:-40,-25,0 clav_R:0,-2,13 arm_R:28,18,6 fore_R:-49,16,0 thigh_L:-26,0,-8 shin_L:30,0,0 thigh_R:12,0,10 shin_R:14,0,0"));
        Clip("shield_step", 12, p => Walk(p, "hips:6,-10,0 chest:6,6,0 arm_L:-46,0,-24 fore_L:-58,34,0 arm_R:-20,0,26 fore_R:-50,0,0"));
        // the press
        Clip("press_a", 8, p => ProPose.Of(Stand + $"spine:-2,0,0 chest:{-2 + .6f * S(p):0.0},0,0 head:-2,0,0 clav_L:0,20,11 arm_L:-80,-16,-34 fore_L:-31,-51,0 clav_R:0,-20,-11 arm_R:-80,16,34 fore_R:-31,51,0"));
        Clip("press_b", 8, p => ProPose.Of(Stand + $"spine:-4,0,0 chest:{-6 + .6f * S(p):0.0},4,0 head:-16,0,0 clav_L:0,-15,28 arm_L:-132,30,-31 fore_L:30,-3,0 clav_R:0,12,-28 arm_R:-131,-36,31 fore_R:30,9,0"));
        Clip("press_c", 8, p => ProPose.Of(Stand + $"hips:10,0,0 chest:{8 + .6f * S(p):0.0},0,0 head:-10,0,0 clav_L:0,2,6 arm_L:-96,-2,-32 fore_L:-23,-49,0 clav_R:0,-2,-6 arm_R:-96,2,32 fore_R:-23,49,0 thigh_L:-52,0,-9 shin_L:62,0,0 thigh_R:-34,0,9 shin_R:58,0,0"));
        Clip("operate", 8, p => ProPose.Of(Stand + $"hips:4,0,0 chest:{6 + .6f * S(p):0.0},0,0 head:4,0,0 clav_L:0,-15,-2 arm_L:-81,4,-18 fore_L:28,-9,0 clav_R:0,15,2 arm_R:-81,-4,18 fore_R:28,9,0 thigh_L:-10,0,-9 shin_L:12,0,0"));
        // walkers with something on their mind
        Clip("lean", 8, p => ProPose.Of(Stand + $"hips:8,0,0 spine:8,0,0 chest:{10 + S(p):0.0},0,0 neck:12,0,0 head:16,0,0 arm_L:-40,0,-26 fore_L:-40,12,0 arm_R:-36,0,26 fore_R:-50,-12,0"));
    }

    public static ProFolk Get(string name)
    {
        MakeClips(); if (All.TryGetValue(name, out var f)) return f; f = new ProFolk(name); f.Bake(Frames); return All[name] = f;
    }
    public static void Reset() => All.Clear();
    public static ProPose FrameOf(string clip) { MakeClips(); return Frames[Clips[clip].start]; }

    /// <summary>INSTANCE_CUSTOM for one person.</summary>
    public static Color Custom(string clip, float phase, float speed) { MakeClips(); var c = Clips[clip]; return new Color(c.start, c.count, phase, speed); }
    public static Transform3D[] Solve(Vector3[] j, ProPose p, Vector3 toeTip, Vector3 heel)
    {
        var m = new Transform3D[N];
        for (int i = 0; i < N; i++)
        {
            var r = p.R[i] * (Mathf.Pi / 180f); var b = Basis.FromEuler(r, EulerOrder.Yxz); int q = Parent[i];
            if (q < 0) { m[i] = new Transform3D(b, j[i] + p.Root - b * j[i]); continue; }
            var pt = m[q] * j[i]; var acc = m[q].Basis * b; m[i] = new Transform3D(acc, pt - acc * j[i]);
        }
        if (p.Feet)
        {
            float lo = 1e9f; foreach (int s in new[] { 0, 8 }) { lo = Mathf.Min(lo, (m[12 + s] * new Vector3(j[12 + s].X, 0, toeTip.Z)).Y); lo = Mathf.Min(lo, (m[11 + s] * new Vector3(j[11 + s].X, 0, heel.Z)).Y); lo = Mathf.Min(lo, (m[11 + s] * new Vector3(j[11 + s].X, 0, j[12 + s].Z)).Y); }
            for (int i = 0; i < N; i++) m[i].Origin += new Vector3(0, p.Lift - lo, 0);
        }
        return m;
    }
}

/// <summary>One dressed body, ready to be drawn hundreds of times with its own movement each time.</summary>
internal sealed class ProFolk
{
    public readonly ArrayMesh Mesh = new(); public readonly Vector3[] J = new Vector3[ProPeople.N]; public ImageTexture? Bones; readonly string _name;
    public ProFolk(string name)
    {
        _name = name; var ps = Keep.Load<PackedScene>($"res://assets/models/prologue/{name}.glb"); if (ps == null) { GD.PushWarning($"[prologue] missing person {name}"); return; }
        var root = ps.Instantiate(); var sk = root.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First(); for (int i = 0; i < ProPeople.N; i++) J[i] = sk.GetBoneGlobalRest(sk.FindBone(ProPeople.Names[i])).Origin;
        foreach (var mi in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            var map = new int[mi.Skin.GetBindCount()]; for (int i = 0; i < map.Length; i++) { var bn = mi.Skin.GetBindName(i).ToString(); if (bn == "") bn = sk.GetBoneName(mi.Skin.GetBindBone(i)); map[i] = ProPeople.Index[bn]; }
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                var a = mi.Mesh.SurfaceGetArrays(s); var v = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(); var bo = a[(int)Godot.Mesh.ArrayType.Bones].AsInt32Array(); var we = a[(int)Godot.Mesh.ArrayType.Weights].AsFloat32Array(); int k = bo.Length / v.Length;
                var ci = new float[v.Length * 4]; var cw = new float[v.Length * 4]; for (int i = 0; i < v.Length; i++) for (int q = 0; q < 4; q++) { ci[i * 4 + q] = map[bo[i * k + q]]; cw[i * 4 + q] = we[i * k + q]; }
                var o = new Godot.Collections.Array(); o.Resize((int)Godot.Mesh.ArrayType.Max); foreach (var t in new[] { Godot.Mesh.ArrayType.Vertex, Godot.Mesh.ArrayType.Normal, Godot.Mesh.ArrayType.Color, Godot.Mesh.ArrayType.Index }) o[(int)t] = a[(int)t];
                o[(int)Godot.Mesh.ArrayType.Custom0] = ci; o[(int)Godot.Mesh.ArrayType.Custom1] = cw; long f = ((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift) | ((long)Godot.Mesh.ArrayCustomFormat.RgbaFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom1Shift);
                Mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, o, null, null, (Godot.Mesh.ArrayFormat)f);
            }
        }
        root.QueueFree();
    }
    public void Bake(List<ProPose> frames)
    {
        int w = ProPeople.N * 3; var d = new float[w * frames.Count * 4]; var toe = J[12] + new Vector3(0, 0, 0.09f); var heel = J[11] + new Vector3(0, 0, -0.05f);
        for (int f = 0; f < frames.Count; f++)
        {
            var m = ProPeople.Solve(J, frames[f], toe, heel);
            for (int b = 0; b < ProPeople.N; b++) { var t = m[b]; int o = (f * w + b * 3) * 4; for (int r = 0; r < 3; r++) { d[o + r * 4] = t.Basis.X[r]; d[o + r * 4 + 1] = t.Basis.Y[r]; d[o + r * 4 + 2] = t.Basis.Z[r]; d[o + r * 4 + 3] = t.Origin[r]; } }
        }
        var bytes = new byte[d.Length * 4]; Buffer.BlockCopy(d, 0, bytes, 0, bytes.Length); Bones = ImageTexture.CreateFromImage(Image.CreateFromData(w, frames.Count, false, Image.Format.Rgbaf, bytes));
    }
    /// <summary>Where a joint is on the first frame of a clip, for putting things in people's hands.</summary>
    public Vector3 Where(string clip, string joint) { var m = ProPeople.Solve(J, ProPeople.FrameOf(clip), J[12] + new Vector3(0, 0, .09f), J[11] + new Vector3(0, 0, -.05f)); int i = ProPeople.Index[joint]; return m[i] * J[i]; }
    public ShaderMaterial Dress(params (string, Variant)[] p) { var m = PKit.Shade("crowd", p); if (Bones != null) m.SetShaderParameter("bones", Bones); return m; }
}

/// <summary>A lead: full skeleton, real hair, posed by the edit.</summary>
internal sealed partial class ProLead : Node3D
{
    Skeleton3D? _sk; readonly Vector3[] _j = new Vector3[ProPeople.N]; readonly int[] _b = new int[ProPeople.N]; readonly Basis[] _g = new Basis[ProPeople.N]; public ShaderMaterial Body = null!, Hair = null!;
    public ProLead(string name, Color cloth, Color legs, Color through)
    {
        Body = PKit.Shade("figure", ("cloth", cloth), ("legs", legs)); Hair = PKit.Shade("hair", ("through", through));
        var ps = Keep.Load<PackedScene>($"res://assets/models/prologue/{name}.glb"); if (ps == null) return; var root = ps.Instantiate<Node3D>(); AddChild(root); _sk = root.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        for (int i = 0; i < ProPeople.N; i++) { _b[i] = _sk.FindBone(ProPeople.Names[i]); var r = _sk.GetBoneGlobalRest(_b[i]); _j[i] = r.Origin; _g[i] = r.Basis; }
        foreach (var mi in root.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) { mi.MaterialOverride = mi.Name.ToString().StartsWith("hair") && mi.Name != "hair" ? Hair : Body; mi.ExtraCullMargin = 1; }
    }
    public Vector3 Joint(string n, ProPose p) => ProPeople.Solve(_j, p, _j[12] + new Vector3(0, 0, .09f), _j[11] + new Vector3(0, 0, -.05f))[ProPeople.Index[n]] * _j[ProPeople.Index[n]];
    public void Take(ProPose p)
    {
        if (_sk == null) return; var m = ProPeople.Solve(_j, p, _j[12] + new Vector3(0, 0, .09f), _j[11] + new Vector3(0, 0, -.05f));
        for (int i = 0; i < ProPeople.N; i++) { var g = new Transform3D(m[i].Basis * _g[i], m[i] * _j[i]); int q = ProPeople.Parent[i]; var l = q < 0 ? g : new Transform3D(m[q].Basis * _g[q], m[q] * _j[q]).AffineInverse() * g; _sk.SetBonePosePosition(_b[i], l.Origin); _sk.SetBonePoseRotation(_b[i], l.Basis.GetRotationQuaternion()); }
    }
}
