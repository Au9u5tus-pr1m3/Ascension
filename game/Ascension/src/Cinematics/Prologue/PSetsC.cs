using Godot;
using static Ascension.PKit;

namespace Ascension;

/// <summary>The town that is one machine, on a dry plain at dusk.</summary>
internal sealed partial class ProTownSet : ProFilmSet
{
    static readonly Vector3 SunDir = new(-0.55f, 0.075f, -1f);
    public static readonly Vector3 Pylon0 = new(620, 0, 560);
    public override void Build()
    {
        Env = PKit.Env(L(0.62f, 0.38f, 0.30f), 0.20f, 1.05f); Env.VolumetricFogEnabled = false; Mist(Env, L(0.62f, 0.26f, 0.115f), 0.56f, 0.00019f, 0.0f, 0.05f); Env.FogHeight = 40; Env.FogHeightDensity = 0.0016f; Env.FogAerialPerspective = 0f; Env.SsaoEnabled = false; Env.SsilEnabled = false;
        ProLook = new(V(0.94f, 0.95f, 1.08f), V(1.02f, 0.98f, 0.95f), V(1.05f, 1.0f, 0.92f), 1.0f, 1.28f, 1f, 0.050f, 0.55f, 0.50f, 0f, 0f, 0.0014f);
        Sky(("low", L(0.80f, 0.32f, 0.13f)), ("mid", L(0.50f, 0.19f, 0.12f)), ("top", L(0.085f, 0.066f, 0.105f)), ("sun_dir", SunDir), ("sun_color", L(1f, 0.52f, 0.20f)), ("energy", 0.50f), ("sun_size", 0.017f), ("sun_energy", 9f), ("clouds", 0.85f), ("band", 1.1f)); var sun = Sun(this, SunDir * V(1, 1.7f, 1), L(1f, 0.50f, 0.22f), 2.9f, 2600, 0); sun.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits; sun.DirectionalShadowSplit1 = 0.16f; sun.DirectionalShadowBlendSplits = false;
        var plain = Shade("dry", ("plain", 1f), ("base", L(0.20f, 0.115f, 0.070f)), ("salt", L(0.32f, 0.22f, 0.14f)), ("salty", 0.5f)); Ground(plain, 16000, 16000, Vector3.Zero, 4);
        var near = new PlaneMesh { Size = new Vector2(260, 260), SubdivideWidth = 120, SubdivideDepth = 120 }; Put(this, Rough(near, 1.5f, 0.030f), At(Pylon0 + V(0, 0.15f, 30)), Shade("dry", ("base", L(0.21f, 0.12f, 0.072f)), ("salt", L(0.34f, 0.24f, 0.15f)), ("salty", 0.3f), ("scale", 0.10f)), true);
        var h = new List<Transform3D>(); var ch = new List<Transform3D>(); var gl = new List<Transform3D>(); var road = Shade("dry", ("plain", 1f), ("base", L(0.05f, 0.042f, 0.040f)), ("salty", 0.1f));
        for (int x = -6; x <= 6; x++) for (int z = 0; z < 15; z++) { if (R.Randf() < 0.07f) continue; var p = V(x * 186 + (z & 1) * 10, 0, -z * 104 + 40); h.Add(At(p, 0, 0, 0, 1)); for (int i = 0; i < 9; i++) for (int j = 0; j < 3; j++) if (Mathf.Abs(i - 4) % 3 != 0 || j > 0) ch.Add(At(p + V(-60 + i * 15, 17.9f, -8 + j * 13f))); for (int i = 0; i < 9; i++) { gl.Add(At(p + V(-84 + i * 21, 6.5f, 47), 0, 0, 0, Rf(1.2f, 2.0f))); if (i % 2 == 0) gl.Add(At(p + V(-84 + i * 21, 6.5f, 57), 0, 0, 0, Rf(1.0f, 1.8f))); } for (int i = 0; i < 3; i++) gl.Add(At(p + V(90, 6.5f, -30 + i * 30), 0, 0, 0, Rf(1.4f, 2.2f))); }
        Field(this, Part("datahall"), h, 520f); Field(this, Part("datahall", "chiller"), ch, 420f, null, null, false); for (int z = 0; z < 15; z++) Put(this, new PlaneMesh { Size = new Vector2(2500, 15) }, At(V(0, 0.25f, -z * 104 + 92)), road, false); for (int x = -6; x <= 7; x++) Put(this, new PlaneMesh { Size = new Vector2(14, 1700) }, At(V(x * 186 - 93, 0.3f, -700)), road, false);
        Many(this, new QuadMesh { Size = new Vector2(2, 2) }, gl, null, Lamp(L(1f, 0.60f, 0.26f), 3.5f), false, 5);
        // towers and their weather
        var ct = new List<Transform3D>(); foreach (var (x, z) in new[] { (-520f, -640f), (-330f, -760f), (-560f, -900f), (-360f, -1040f), (760f, -900f), (930f, -1060f), (700f, -1180f), (980f, 60f), (1160f, -90f) }) ct.Add(At(V(x, 0, z), Rf(0, 90), 0, 0, Rf(0.95f, 1.15f))); Many(this, Part("cooling_tower"), ct); foreach (var t in ct) { var st = Shade("puffs", ("rise", V(60, 420, -20)), ("drift", V(560, 60, -120)), ("spread0", 14f), ("spread1", 80f), ("size0", 24f), ("size1", 105f), ("speed", 0.016f), ("curl", 26f), ("power", 0.8f), ("lit", L(0.95f, 0.50f, 0.30f)), ("dark", L(0.075f, 0.050f, 0.062f)), ("light_dir", V(-0.55f, 0.45f, -0.45f)), ("opacity", 0.62f), ("soft", 20f), ("energy", 0.80f)); Cards(this, 44, t.Origin + V(0, 112, 0), st, new Aabb(V(-400, -100, -500), V(1600, 1200, 1000)), i => new Color(i / 44f, Rf(0, 1), 0, Rf(0.8f, 1.25f))); }
        // small vents on the roofs
        var vt = Shade("puffs", ("rise", V(6, 46, 0)), ("drift", V(60, 0, -10)), ("spread0", 1.5f), ("spread1", 9f), ("size0", 3f), ("size1", 17f), ("speed", 0.05f), ("curl", 4f), ("lit", L(1f, 0.60f, 0.38f)), ("dark", L(0.15f, 0.10f, 0.11f)), ("light_dir", V(-0.55f, 0.35f, -0.6f)), ("opacity", 0.36f), ("soft", 4f)); for (int i = 0; i < 20; i++) { var p = h[R.RandiRange(0, Math.Min(90, h.Count - 1))].Origin; Cards(this, 10, p + V(Rf(-50, 50), 26, Rf(-15, 15)), vt, new Aabb(V(-40, -10, -60), V(160, 120, 120)), _ => new Color(R.Randf(), R.Randf(), 0, Rf(0.7f, 1.4f))); }
        // pylons marching in from the plain
        var py = new List<Transform3D>(); var wire = new SurfaceTool(); wire.Begin(Mesh.PrimitiveType.Triangles); foreach (var (a, d, n) in new[] { (Pylon0, V(-108, 0, -208), 8), (Pylon0 + V(150, 0, 40), V(-104, 0, -214), 8), (V(-1500, 0, 420), V(150, 0, -150), 9), (V(-1420, 0, 520), V(150, 0, -150), 9) })
            { float yaw = Mathf.RadToDeg(Mathf.Atan2(d.X, d.Z)); var bs = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); for (int i = -1; i < n; i++) { var p = a + d * i; py.Add(At(p, yaw, 0, 0, 1.12f)); if (i < n - 1) foreach (var (y, w) in new[] { (31f, 8.5f), (36f, 11f), (41f, 7.5f) }) foreach (int s in new[] { -1, 1 }) Wire(wire, p + bs * V(s * w, y - 1.7f, 0) * 1.12f, p + d + bs * V(s * w, y - 1.7f, 0) * 1.12f, 9f, 0.10f); } }
        Many(this, Part("pylon"), py); Put(this, wire.Commit(), Transform3D.Identity, Mat("lattice"), false); var rk = new List<Transform3D>(); for (int i = 0; i < 70; i++) rk.Add(At(Pylon0 + V(Rf(-60, 60), 0.1f, Rf(-40, 95)), Rf(0, 360), Rf(-20, 20), 0, Rf(0.15f, 1.1f))); Many(this, Part("rocks", "rock_1"), rk, null, Shade("concrete", ("base", L(0.12f, 0.07f, 0.045f)), ("board", 90f), ("runs", 0.2f)));
        var dust = Shade("puffs", ("rise", V(8, 7, 0)), ("drift", V(80, 0, -12)), ("spread0", 14f), ("spread1", 34f), ("size0", 9f), ("size1", 30f), ("speed", 0.05f), ("curl", 5f), ("lit", L(0.95f, 0.46f, 0.22f)), ("dark", L(0.28f, 0.13f, 0.08f)), ("light_dir", V(-0.55f, 0.3f, -1)), ("opacity", 0.16f), ("soft", 9f)); for (int i = 0; i < 5; i++) Cards(this, 22, Pylon0 + V(-90 + i * 30, 1, -30 - i * 46), dust, new Aabb(V(-60, -10, -80), V(260, 60, 160)), _ => new Color(R.Randf(), R.Randf(), 0, Rf(0.7f, 1.3f)));
    }
    static ShaderMaterial Lamp(Color c, float e)
    {
        var m = new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial; render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled; uniform vec3 tint : source_color; uniform float energy = 6.0; void vertex(){ vec3 p = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz); s = max(s, distance(p, CAMERA_POSITION_WORLD) * 0.0011); VERTEX = (inverse(MODEL_MATRIX) * vec4(p + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s, 1.0)).xyz; } void fragment(){ vec2 u = UV * 2.0 - 1.0; float r = dot(u,u); ALBEDO = tint * energy; ALPHA = clamp(exp(-r * 9.0) + 0.10 * exp(-r * 2.5), 0.0, 1.0) * (1.0 - smoothstep(0.6, 1.0, r)); }" } };
        m.SetShaderParameter(Nm.Of("tint"), c); m.SetShaderParameter(Nm.Of("energy"), e); return m;
    }
    static void Wire(SurfaceTool st, Vector3 a, Vector3 b, float sag, float r)
    {
        const int n = 14; Vector3 P(int i) { float t = i / (float)n; return a.Lerp(b, t) - V(0, sag * 4 * t * (1 - t), 0); } var side = (b - a).Cross(Vector3.Up).Normalized() * r; Vector3[] o = { side, V(0, r * 1.4f, 0) - side * 0.5f, V(0, -r * 1.4f, 0) - side * 0.5f };
        for (int i = 0; i < n; i++) { var p = P(i); var q = P(i + 1); for (int k = 0; k < 3; k++) { int j = (k + 1) % 3; foreach (var (v, nn) in new[] { (p + o[k], o[k]), (q + o[k], o[k]), (q + o[j], o[j]), (p + o[k], o[k]), (q + o[j], o[j]), (p + o[j], o[j]) }) { st.SetNormal(nn.Normalized()); st.AddVertex(v); } } }
    }
    /// <summary>A plane with some ground in it.</summary>
    internal static ArrayMesh Rough(PlaneMesh p, float amp, float scale, Func<float, float, float>? extra = null)
    {
        var a = p.GetMeshArrays(); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var n = new FastNoiseLite { Seed = 7, Frequency = scale, FractalOctaves = 5 }; for (int i = 0; i < v.Length; i++) { float e = 1 - Mathf.Clamp((Mathf.Max(Mathf.Abs(v[i].X) / (p.Size.X * 0.5f), Mathf.Abs(v[i].Z) / (p.Size.Y * 0.5f)) - 0.8f) / 0.2f, 0, 1); v[i].Y += (n.GetNoise2D(v[i].X, v[i].Z) * amp + (extra?.Invoke(v[i].X, v[i].Z) ?? 0)) * e - (1 - e) * 0.3f; }
        a[(int)Mesh.ArrayType.Vertex] = v; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); var st = new SurfaceTool(); st.CreateFrom(m, 0); st.GenerateNormals(); return st.Commit();
    }
}

/// <summary>What comes out of the pipe, and where it goes.</summary>
internal sealed partial class ProSeaSet : ProFilmSet
{
    static readonly Vector3 SunDir = new(0.42f, 0.085f, -1f);
    public override void Build()
    {
        Env = PKit.Env(L(0.50f, 0.42f, 0.38f), 0.42f, 1.15f); Haze(Env, 0.0030f, 90, L(0.95f, 0.80f, 0.68f), 0.4f, 0.03f); Mist(Env, L(0.40f, 0.26f, 0.19f), 0.55f, 0.0021f, 0f, 0.2f); Env.SsrEnabled = true; Env.SsrDepthTolerance = 1f;
        ProLook = new(V(0.92f, 0.97f, 1.07f), V(1.0f, 0.99f, 0.96f), V(1.04f, 1.0f, 0.93f), 0.88f, 1.30f, 1f, 0.055f, 0.45f, 0.52f, 0f, 0f, 0.0016f);
        Sky(("low", L(0.62f, 0.34f, 0.20f)), ("mid", L(0.34f, 0.22f, 0.18f)), ("top", L(0.11f, 0.095f, 0.105f)), ("sun_dir", SunDir), ("sun_color", L(1f, 0.52f, 0.26f)), ("energy", 0.62f), ("sun_size", 0.020f), ("sun_energy", 5f), ("clouds", 1f), ("band", 1.4f)); Sun(this, SunDir * V(1, 2.2f, 1), L(1f, 0.55f, 0.30f), 2.6f, 90, 0.6f);
        var w = Shade("water", ("amp", 0.30f), ("len", 9.0f), ("foam", 0.85f), ("spill", V(0, 0, 4.2f)), ("spill_r", 5.8f), ("oil", 0.6f), ("dirw", new Vector2(-0.35f, -1f)), ("rough", 0.12f), ("s_dir", SunDir)); Put(this, new PlaneMesh { Size = new Vector2(240, 260), SubdivideWidth = 420, SubdivideDepth = 420 }, At(V(0, -4.1f, 60)), w, false).ExtraCullMargin = 5; var far = Shade("water", ("amp", 0.05f), ("len", 60f), ("foam", 0.2f), ("oil", 0.5f), ("rough", 0.24f), ("s_dir", SunDir)); Ground(far, 4000, 4000, V(0, -4.5f, 0));
        Put(this, "outfall", "main", At(Vector3.Zero)); Spot(this, V(-9, 5, 16), V(0, -0.6f, 0), L(1f, 0.72f, 0.52f), 5, 34, 26, true, 0.2f); Omni(this, V(3.5f, 5.6f, 3.0f), L(1f, 0.62f, 0.30f), 3.2f, 14, false, 1.2f); Put(this, new CylinderMesh { TopRadius = 1.6f, BottomRadius = 1.6f, Height = 0.05f }, At(V(0, 0, -5), 0, 90), Mat("black"), false);
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int U = 26, N = 34; Vector3 P(int i, int j) { float u = i / (float)U, v = j / (float)N; float a = Mathf.Lerp(-1.12f, 1.12f, u); float x = Mathf.Sin(a) * 1.58f * (1 + 0.35f * v), y0 = -Mathf.Cos(a) * 1.58f; float dz = v < 0.25f ? Mathf.Lerp(-4f, 1.0f, v / 0.25f) : 1.0f + 2.9f * Mathf.Pow((v - 0.25f) / 0.75f, 0.75f), dy = v < 0.25f ? 0 : -4.2f * Mathf.Pow((v - 0.25f) / 0.75f, 1.75f); return V(x, Mathf.Lerp(y0 + 0.02f, y0 * 0.45f - 0.9f, Mathf.Clamp((v - 0.2f) * 2, 0, 1)) + 0.12f + dy, dz); }
        for (int j = 0; j < N; j++) for (int i = 0; i < U; i++) foreach (var (a, b) in new[] { (0, 0), (0, 1), (1, 1), (0, 0), (1, 1), (1, 0) }) { st.SetUV(new Vector2((i + a) / (float)U, (j + b) / (float)N)); st.AddVertex(P(i + a, j + b)); } st.Index(); st.GenerateNormals(); Put(this, st.Commit(), Transform3D.Identity, Shade("pour"), true);
        foreach (var (p, sz, sp, op, n) in new[] { (V(0, -4.1f, 4.4f), 0.75f, 0.34f, 0.30f, 46), (V(0, -4.0f, 5.0f), 1.3f, 0.14f, 0.10f, 26) }) { var s = Shade("puffs", ("rise", V(0.3f, 2.6f * sz, 1.2f)), ("drift", V(2.5f, -0.5f, 2.2f)), ("spread0", 1.4f), ("spread1", 3.4f * sz), ("size0", 0.55f), ("size1", 2.1f * sz), ("speed", sp), ("curl", 0.5f), ("lit", L(0.75f, 0.58f, 0.46f)), ("dark", L(0.17f, 0.12f, 0.095f)), ("light_dir", V(0.4f, 0.5f, -1)), ("opacity", op), ("soft", 0.6f)); Cards(this, n, p, s, new Aabb(V(-10, -4, -8), V(24, 16, 24)), i => new Color(i / (float)n, Rf(0, 1), 0, Rf(0.7f, 1.3f))); }
        var spray = Shade("motes", ("box", V(8, 4, 7)), ("flow", V(0.6f, 1.2f, 0.5f)), ("wander", 0.5f), ("size", 0.016f), ("tint", L(0.8f, 0.6f, 0.45f)), ("energy", 1.2f), ("flicker", 0.5f), ("streak", 1f), ("fade_low", 0.8f)); Cards(this, 500, V(0, -2.4f, 4.4f), spray, new Aabb(V(-8, -5, -8), V(16, 12, 16)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), Rf(0.4f, 1.6f)));
        var rock = new[] { new List<Transform3D>(), new(), new(), new() }; for (int i = 0; i < 90; i++) { int s = R.Randf() < 0.5f ? -1 : 1; float x = s * Rf(4.6f, 40), z = Rf(-2.4f, 3.2f) + Mathf.Abs(x) * 0.02f; if (Mathf.Abs(x) < 12 && z > 1.4f) z -= 2; rock[i % 4].Add(At(V(x, -4.4f + Rf(-0.4f, 0.5f), z), Rf(0, 360), Rf(-25, 25), Rf(-25, 25), Rf(0.5f, 2.1f))); } for (int i = 0; i < 4; i++) Many(this, Part("rocks", $"rock_{i}"), rock[i]); for (int i = 0; i < 9; i++) Put(this, "rocks", $"cliff_{i % 3}", At(V(i < 5 ? 15 + i * 15 : -15 - (i - 5) * 16, -4.0f, -7 - Rf(0, 5)), Rf(-22, 22) + (i % 2) * 180, 0, 0, Rf(4.2f, 6.4f)));
        var ct = new List<Transform3D>(); foreach (var (x, z) in new[] { (-190f, -420f), (-110f, -470f), (175f, -430f), (250f, -500f) }) ct.Add(At(V(x, -5, z), 0, 0, 0, 0.72f)); Many(this, Part("cooling_tower"), ct); foreach (var t in ct) Cards(this, 40, t.Origin + V(0, 82, 0), Shade("puffs", ("rise", V(20, 180, 0)), ("drift", V(170, 20, 0)), ("spread0", 9f), ("spread1", 34f), ("size0", 16f), ("size1", 62f), ("speed", 0.018f), ("curl", 12f), ("lit", L(0.80f, 0.50f, 0.36f)), ("dark", L(0.16f, 0.11f, 0.10f)), ("light_dir", V(0.4f, 0.3f, -1)), ("opacity", 0.5f), ("soft", 10f)), new Aabb(V(-150, -50, -100), V(500, 450, 200)), i => new Color(i / 40f, Rf(0, 1), 0, Rf(0.8f, 1.2f))); var hl = new List<Transform3D>(); for (int i = 0; i < 9; i++) hl.Add(At(V(-420 + i * 118, -4, -560 - (i % 3) * 60), 0, 0, 0, 0.55f)); Many(this, Part("datahall"), hl);
    }
}

/// <summary>The reef, after.</summary>
internal sealed partial class ProReefSet : ProFilmSet
{
    MultiMeshInstance3D _fish = null!; readonly List<Vector4> _f = new();
    static float H(float x, float z) => 0.9f * Mathf.Sin(x * 0.33f + 1.2f) * Mathf.Cos(z * 0.27f) + 0.5f * Mathf.Sin(x * 0.71f + z * 0.5f) + 0.035f * Mathf.Max(0, -z - 6) + 0.10f * Mathf.Max(0, Mathf.Abs(x) - 5);
    public override void Build()
    {
        Env = PKit.Env(L(0.10f, 0.42f, 0.46f), 0.42f, 1.05f); Env.BackgroundColor = L(0.012f, 0.080f, 0.098f); Haze(Env, 0.026f, 30, L(0.45f, 0.85f, 0.86f), 0.62f, 0.10f, L(0.015f, 0.10f, 0.12f), 0.08f); Mist(Env, L(0.012f, 0.085f, 0.105f), 1f, 0.050f);
        ProLook = new(V(0.84f, 1.02f, 1.08f), V(0.94f, 1.02f, 1.02f), V(1.0f, 1.02f, 0.98f), 0.82f, 1.26f, 1f, 0.050f, 0.30f, 0.55f, 0f, 0f, 0.0020f);
        var g = ProTownSet.Rough(new PlaneMesh { Size = new Vector2(70, 70), SubdivideWidth = 170, SubdivideDepth = 170 }, 0.55f, 0.35f, (x, z) => H(x, z - 20)); Put(this, g, At(V(0, 0, -20)), Shade("coral", ("is_sand", 1f)));
        var n = new FastNoiseLite { Seed = 7, Frequency = 0.35f, FractalOctaves = 5 }; float Y(float x, float z) => H(x, z) + n.GetNoise2D(x, z + 20) * 0.55f; var all = new Dictionary<string, List<Transform3D>>(); void A(string k, Transform3D t) { if (!all.TryGetValue(k, out var l)) all[k] = l = new(); l.Add(t); }
        for (int i = 0; i < 430; i++) { float z = 4.5f - 27 * Mathf.Pow(R.Randf(), 0.85f), x = Rf(-1, 1) * (4.5f + Mathf.Abs(z) * 0.75f); float q = R.Randf(); if (Mathf.Abs(x) < 0.5f && z > 0.5f) continue; string k = q < 0.74f ? $"stag_{i % 4}" : q < 0.86f ? $"table_{i % 2}" : $"brain_{i % 2}"; A(k, At(V(x, Y(x, z) - 0.05f, z), Rf(0, 360), Rf(-14, 14), Rf(-14, 14), Rf(0.65f, 1.55f) * (q > 0.86f ? 0.8f : 1))); } foreach (var (k, l) in all) Field(this, Part("coral", k), l, 7f);
        { var su = Sun(this, V(0.25f, 1, -0.22f), L(0.50f, 0.95f, 0.95f), 2.0f, 15, 0.4f); su.DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel2Splits; su.DirectionalShadowBlendSplits = false; } Env.SsaoEnabled = false; for (int i = 0; i < 7; i++) { var p = V(Rf(-9, 9), 13, -3 - Rf(0, 17)); Spot(this, p, p + V(Rf(-3.2f, -1.4f), -13, Rf(0.5f, 2.5f)), L(0.55f, 1f, 0.98f), Rf(14, 34), 24, Rf(2.5f, 6.0f), false, 5f, 0, 0.5f); }
        var sn = Shade("motes", ("box", V(9, 5, 10)), ("flow", V(0.05f, -0.05f, 0.03f)), ("wander", 0.22f), ("size", 0.0085f), ("tint", L(0.65f, 0.95f, 0.95f)), ("energy", 1.1f), ("flicker", 0.3f)); Cards(this, 900, V(0, 2.4f, -1), sn, new Aabb(V(-8, -6, -8), V(16, 12, 16)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), Rf(0.3f, 1.7f)));
        for (int i = 0; i < 34; i++) _f.Add(new Vector4(Rf(-1, 1), Rf(-0.5f, 0.5f), Rf(-1, 1), Rf(0, 1))); _fish = Many(this, Part("coral", "fish"), _f.Select(_ => Transform3D.Identity).ToList(), null, null, true, 30); _fish.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        // the surface, seen from below
        var top = new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial; render_mode unshaded, cull_disabled, shadows_disabled; uniform sampler2D noise : repeat_enable; uniform float clock; varying vec3 w; void vertex(){ w = (MODEL_MATRIX * vec4(VERTEX,1.0)).xyz; } void fragment(){ float a = texture(noise, w.xz*0.05+vec2(clock*0.01,0.0)).g; float b = texture(noise, w.xz*0.083-vec2(0.0,clock*0.013)).g; float s = pow(min(a,b)*1.3,5.0); float d = exp(-0.004*dot(w.xz-vec2(1.5,-9.0), w.xz-vec2(1.5,-9.0))); ALBEDO = vec3(0.02,0.16,0.18)*0.7 + vec3(0.5,1.0,0.95)*s*d*3.0 + vec3(0.12,0.42,0.42)*d*0.8; }" } }; top.SetShaderParameter(Nm.Of("noise"), PKit.Noise); _top = top; Put(this, new PlaneMesh { Size = new Vector2(160, 160) }, At(V(0, 12, -20)), top, false);
    }
    ShaderMaterial _top = null!;
    public override void Tick(double t)
    {
        _top.SetShaderParameter(Nm.Of("clock"), (float)t); var mm = _fish.Multimesh; for (int i = 0; i < _f.Count; i++) { var q = _f[i]; float s = (float)(t - 94.04); var p = V(2.6f + s * 1.5f + q.X * 1.5f, 2.5f + q.Y * 0.8f + 0.12f * Mathf.Sin(s * 1.4f + q.W * 6), -6.5f - s * 0.8f + q.Z * 1.2f); float sw = 0.35f * Mathf.Sin((float)t * 11 + q.W * 40); mm.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, Mathf.Pi + 0.45f + sw * 0.35f).Scaled(Vector3.One * (0.16f + 0.07f * q.W)), p)); }
    }
}

/// <summary>The ward: people lying in rows, and light standing where their faces were.</summary>
internal sealed partial class ProWardSet : ProFilmSet
{
    ProLead _nurse = null!; Node3D _strips = null!; ShaderMaterial _trail = null!, _halo = null!;
    public override void Build()
    {
        Env = PKit.Env(L(0.55f, 0.70f, 0.88f), 0.035f, 1.10f); Haze(Env, 0.014f, 48, L(0.82f, 0.90f, 1f), 0.4f); Mist(Env, L(0.060f, 0.080f, 0.110f), 0.5f, 0.014f, 1f); Env.SsrEnabled = true; Env.SsrMaxSteps = 56; Env.SsrDepthTolerance = 0.4f;
        ProLook = new(V(0.86f, 0.98f, 1.12f), V(0.97f, 1.0f, 1.03f), V(1.03f, 1.0f, 0.95f), 0.78f, 1.28f, 1f, 0.050f, 0.50f, 0.52f, 0f, 0f, 0.0018f);
        Ground(Shade("floor_tiles", ("base", L(0.075f, 0.080f, 0.085f)), ("tile", 0.9f), ("gloss", 0.10f), ("vents", 0f)), 40, 150, V(0, 0, -58)); Put(this, new PlaneMesh { Size = new Vector2(40, 150), FlipFaces = true }, At(V(0, 4.6f, -58)), Shade("concrete", ("base", L(0.05f, 0.052f, 0.056f)), ("board", 1.2f), ("runs", 0.2f))); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 24; i++) { Put(this, new CylinderMesh { TopRadius = 0.20f, BottomRadius = 0.20f, Height = 4.6f, RadialSegments = 24 }, At(V(s * 6.4f, 2.3f, 4 - i * 5.4f)), Mat("concrete")); }
        var c = new List<Transform3D>(); for (int i = 0; i < 46; i++) foreach (float x in new[] { -4.6f, -2.35f, 2.35f, 4.6f }) c.Add(At(V(x, 0, 2.6f - i * 2.7f + (Mathf.Abs(x) > 3 ? 0.5f : 0)), x < 0 ? 90 + 24 : -90 - 24)); Many(this, Part("recliner"), c); _halo = (ShaderMaterial)Mat("halo"); Many(this, Part("recliner", "halo"), c, null, null, false);
        Field(this, Part("patient", "person"), c, 6f, null, Shade("figure", ("cloth", L(0.42f, 0.45f, 0.48f)), ("legs", L(0.05f, 0.055f, 0.065f)), ("skin", L(0.40f, 0.27f, 0.21f)), ("fuzz", 0.15f))); Field(this, Part("patient", "sheet"), c, 6f, null, Shade("figure", ("cloth", L(0.55f, 0.59f, 0.63f)), ("fuzz", 0.22f)));
        // light trails: ribbons that rise from each head
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); for (int k = 0; k < 3; k++) { float a = k * Mathf.Pi / 3; var side = V(Mathf.Cos(a), 0, Mathf.Sin(a)); for (int i = 0; i < 20; i++) foreach (var (u, v) in new[] { (0, 0), (0, 1), (1, 1), (0, 0), (1, 1), (1, 0) }) { float q = (i + v) / 20f; st.SetUV(new Vector2(u, q)); st.AddVertex(side * (u * 2 - 1) * Mathf.Lerp(0.11f, 0.20f, q) + V(0, q * 0.95f, -q * q * 0.22f)); } } _trail = Shade("trail", ("energy", 1.5f)); Many(this, st.Commit(), c.Select(t => t * At(V(0, 1.12f, 0.80f))).ToList(), i => new Color(Hash(i * 3.7), 0, 0, 0), _trail, false, 1.5f);
        var sl = new List<Transform3D>(); for (int i = 0; i < 26; i++) foreach (float x in new[] { -3.5f, 3.5f }) sl.Add(At(V(x, 4.5f, 3 - i * 4.8f))); Many(this, new BoxMesh { Size = V(0.10f, 0.05f, 3.3f) }, sl, null, Shade("flat_glow", ("tint", L(0.82f, 0.92f, 1f)), ("energy", 6f)), false); for (int i = 0; i < 9; i++) foreach (int s in new[] { -1, 1 }) Spot(this, V(s * 3.5f, 4.4f, 2 - i * 5.4f), V(s * 3.3f, 0, 1.9f - i * 5.4f), L(0.78f, 0.90f, 1f), 5, 7.5f, 50, i < 2, 1.4f, 0, 0.8f); Spot(this, V(0, 3.2f, -62), V(0, 1.0f, 0), L(0.80f, 0.91f, 1f), 22, 75, 14, true, 1.2f);
        _nurse = new ProLead("lead_coat", ("cloth", L(0.040f, 0.046f, 0.055f)), ("legs", L(0.025f, 0.027f, 0.032f)), ("skin", L(0.20f, 0.12f, 0.09f))); AddChild(_nurse);
        _strips = new Node3D(); AddChild(_strips); for (int i = 0; i < 7; i++) { var q = Put(_strips, new QuadMesh { Size = Vector2.One, SubdivideWidth = 40, SubdivideDepth = 30 }, new Transform3D(Basis.Identity.Scaled(V(0.50f, 3.4f, 1)), V(-1.75f + i * 0.58f, 1.7f, 3.5f + (i & 1) * 0.05f)), Shade("curtain", ("folds", 1.2f), ("depth", 0.02f), ("wind", 0.10f), ("seed", i * 0.37f), ("cover", 0.10f), ("glow", 0.10f), ("glow_low", 0.8f), ("tint", L(0.55f, 0.65f, 0.72f)), ("through", L(0.7f, 0.85f, 1f))), false); q.ExtraCullMargin = 1; }
    }
    /// <summary>Somebody on the round, at a walk. z: where they were when the shot began.</summary>
    public void Block(double s, float z, float x = 0.1f, bool strips = false) { _nurse.Visible = z < 90; _strips.Visible = strips; if (z > 90) return; _nurse.Transform = At(V(x, 0, z - _nurse.Pace("walk_b") * (float)s), 180); _nurse.Play("walk_b", s); }
}

/// <summary>Where the sea was: a ship on cracked mud, and the machines' lights on the horizon.</summary>
internal sealed partial class ProDrySeaSet : ProFilmSet
{
    static readonly Vector3 SunDir = new(-0.36f, 0.105f, -1f);
    public override void Build()
    {
        Env = PKit.Env(L(0.62f, 0.40f, 0.28f), 0.30f, 1.10f); Haze(Env, 0.0012f, 160, L(1f, 0.78f, 0.58f), 0.45f, 0.01f); Mist(Env, L(0.62f, 0.29f, 0.145f), 0.60f, 0.0011f, 0f, 0.2f); Env.FogHeight = 2; Env.FogHeightDensity = 0.012f; Env.SsilEnabled = false;
        ProLook = new(V(0.96f, 0.95f, 1.03f), V(1.03f, 0.98f, 0.93f), V(1.05f, 1.0f, 0.91f), 0.98f, 1.28f, 1f, 0.052f, 0.55f, 0.50f, 0f, 0f, 0.0015f);
        Sky(("low", L(0.98f, 0.44f, 0.18f)), ("mid", L(0.60f, 0.27f, 0.15f)), ("top", L(0.20f, 0.115f, 0.095f)), ("sun_dir", SunDir), ("sun_color", L(1f, 0.60f, 0.30f)), ("energy", 0.62f), ("sun_size", 0.022f), ("sun_energy", 7f), ("clouds", 0.5f), ("band", 1.5f)); Sun(this, SunDir * V(1, 1.9f, 1), L(1f, 0.54f, 0.26f), 3.3f, 170, 0.6f);
        var mud = Shade("dry", ("scale", 0.115f), ("salty", 0.45f)); Put(this, ProTownSet.Rough(new PlaneMesh { Size = new Vector2(240, 240), SubdivideWidth = 190, SubdivideDepth = 190 }, 0.75f, 0.028f, (x, z) => 1.5f * Mathf.Exp(-((x - 4) * (x - 4) / 90 + (z + 34) * (z + 34) / 500))), At(V(0, 0, 0)), mud); Ground(mud, 9000, 9000, V(0, -0.35f, 0));
        Put(this, "ship", "main", At(V(5.5f, -0.75f, -35), 142, 3.5f, 11.5f)); Spot(this, V(-34, 13, 16), V(4, 5, -32), L(1f, 0.70f, 0.48f), 9, 90, 24, false, 0.1f); var rk = new List<Transform3D>(); for (int i = 0; i < 60; i++) rk.Add(At(V(Rf(-50, 50), -0.1f, 10 - Rf(0, 70)), Rf(0, 360), 0, 0, Rf(0.12f, 0.7f))); Many(this, Part("rocks", "rock_2"), rk, null, Shade("concrete", ("base", L(0.16f, 0.10f, 0.065f)), ("board", 90f), ("runs", 0.2f)));
        // ribs of something that lived here
        var bone = new StandardMaterial3D { AlbedoColor = L(0.52f, 0.44f, 0.34f), Roughness = 0.85f }; for (int i = 0; i < 11; i++) foreach (int s in new[] { -1, 1 }) { float k = 1 - Mathf.Pow((i - 4.5f) / 7f, 2); Put(this, Rib(1.15f * k), At(V(-6.6f + i * 0.60f, -0.12f, 0.9f - i * 0.36f), 59 + (s < 0 ? 180 : 0) + Rf(-4, 4), 0, Rf(-9, 9)), bone); } for (int i = 0; i < 24; i++) Put(this, "rocks", "rock_0", At(V(-7.4f + i * 0.34f, 0.0f, 1.38f - i * 0.204f), Rf(0, 360), Rf(-20, 20), 0, 0.13f * (1 - Mathf.Pow((i - 10) / 17f, 2))), bone);
        var ct = new List<Transform3D>(); foreach (var (x, z) in new[] { (-330f, -800f), (-215f, -870f), (330f, -900f), (440f, -840f) }) ct.Add(At(V(x, -2, z))); Many(this, Part("cooling_tower"), ct); foreach (var t in ct) Cards(this, 44, t.Origin + V(0, 112, 0), Shade("puffs", ("rise", V(40, 260, 0)), ("drift", V(260, 40, 0)), ("spread0", 14f), ("spread1", 50f), ("size0", 22f), ("size1", 90f), ("speed", 0.016f), ("curl", 18f), ("lit", L(1f, 0.55f, 0.32f)), ("dark", L(0.30f, 0.15f, 0.10f)), ("light_dir", V(-0.4f, 0.3f, -1)), ("opacity", 0.42f), ("soft", 10f)), new Aabb(V(-200, -80, -150), V(700, 600, 300)), i => new Color(i / 44f, Rf(0, 1), 0, Rf(0.8f, 1.2f))); var hl = new List<Transform3D>(); for (int i = 0; i < 12; i++) hl.Add(At(V(-560 + i * 104, -2, -640 - (i % 3) * 60), 0, 0, 0, 0.62f)); Many(this, Part("datahall"), hl);
        var dust = Shade("puffs", ("rise", V(3, 2.6f, 0)), ("drift", V(38, 0.5f, 5)), ("spread0", 5f), ("spread1", 14f), ("size0", 2.2f), ("size1", 10f), ("speed", 0.085f), ("curl", 1.6f), ("lit", L(1f, 0.56f, 0.30f)), ("dark", L(0.36f, 0.18f, 0.10f)), ("light_dir", V(-0.4f, 0.3f, -1)), ("opacity", 0.20f), ("soft", 3f)); for (int i = 0; i < 6; i++) Cards(this, 26, V(-34 + (i % 3) * 14, 0.2f, -8 - i * 9), dust, new Aabb(V(-20, -5, -30), V(90, 25, 60)), _ => new Color(R.Randf(), R.Randf(), 0, Rf(0.7f, 1.4f)));
        var grit = Shade("motes", ("box", V(18, 5, 16)), ("flow", V(3.4f, 0.12f, 0.6f)), ("wander", 0.25f), ("size", 0.007f), ("tint", L(1f, 0.70f, 0.42f)), ("energy", 2.4f), ("flicker", 0.4f), ("streak", 2.5f)); Cards(this, 900, V(0, 2, 2), grit, new Aabb(V(-20, -8, -20), V(40, 20, 40)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), Rf(0.4f, 1.6f)));
    }
    static ArrayMesh Rib(float s)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int n = 16, m = 8; Vector3 P(int i, int j) { float t = i / (float)n, a = -0.12f + t * 1.42f, r = 0.052f * (1 - 0.80f * t * t); var c = V(0.10f * t * t, Mathf.Sin(a) * 1.30f, Mathf.Cos(a) * 0.92f + 0.10f) * s; var tan = V(0, Mathf.Cos(a), -Mathf.Sin(a)); var nn = V(0, Mathf.Sin(a), Mathf.Cos(a)); float q = j / (float)m * Mathf.Tau; return c + (Vector3.Right * Mathf.Cos(q) * 1.5f + nn * Mathf.Sin(q)) * r + tan * 0; }
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) foreach (var (a, b) in new[] { (0, 0), (1, 1), (0, 1), (0, 0), (1, 0), (1, 1) }) { st.SetSmoothGroup(0); st.AddVertex(P(i + a, (j + b) % m)); } st.Index(); st.GenerateNormals(); return st.Commit();
    }
}
