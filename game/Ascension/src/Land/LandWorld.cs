using Ascension.Core;
using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>One landing site as a place to look at and stand on: ground, sea, sky, light and all that grows. Knows nothing of rules or story.</summary>
public partial class LandWorld : Node3D
{
    public static LandWorld? I { get; private set; }
    public Relief Land { get; private set; } = null!; public LandLook Look { get; private set; } = null!; public Godot.Environment Env { get; private set; } = null!; public DirectionalLight3D Sun { get; private set; } = null!;
    public WorldKind Kind { get; private set; } public ulong Seed { get; private set; } public bool Ready_ { get; private set; }
    LandField _ground = null!; LandField? _sea; LandAir _air = null!; float[] _sky = Array.Empty<float>(); ShaderMaterial _skyMat = null!; float _tide; readonly System.Diagnostics.Stopwatch _w = new();
    /// <summary>The tide, -1 low to 1 high.</summary>
    public float TideNow { get; set; } = -0.2f;
    public float SeaNow => Land.Sea + Land.Tide * TideNow;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    void Say_(string s) { GD.Print($"[land] {s} {_w.Elapsed.TotalSeconds:0.0}s"); Shot.I?.Log($"[land] {s} {_w.Elapsed.TotalSeconds:0.0}s"); _w.Restart(); }

    /// <summary>Make the place. The heavy work is done on other threads; the picture never stops for long.</summary>
    public async Task Build(WorldKind kind, ulong seed)
    {
        _w.Restart(); Kind = kind; Seed = seed; Look = new LandLook(); PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        float[] shN = [], shF = [], open = [], shore = []; LandSpan span = null!; float[] nrm = [], nrmF = [];
        await Task.Run(() => { Land = LivingCoast.Make(seed, new CoastShape()); }); Say_("ground made");
        await Task.Run(() => { (shN, shF) = Land.Skyline(); open = Land.Openness(); span = new LandSpan(Land); shore = Shore(Land); _air = new LandAir(new AirMix()); _sky = _air.Sky(Land.SunUp); }); Say_("light made");
        Half[] n1 = [], n2 = []; await Task.Run(() => { n1 = Normals(Land.H, Relief.M, Relief.Cell); n2 = Normals(Land.F, Relief.FM, Relief.FCell); });
        var L = Look; L.HasSea = Land.Sea > -900; L.Star = new Vector3(Land.SunX * Mathf.Cos(Land.SunUp), Mathf.Sin(Land.SunUp), Land.SunZ * Mathf.Cos(Land.SunUp)).Normalized(); var sc = _air.Star(Land.SunUp); L.StarColour = new Color(sc[0], sc[1], sc[2]); L.StarWide = 0.0062f;
        L.Set("map_h", LandLook.One(Land.H, Relief.M, Relief.M)); L.Set("map_f", LandLook.One(Land.F, Relief.FM, Relief.FM)); L.Set("map_n", LandLook.Raw(n1, Relief.M, Relief.M, Image.Format.Rgh, true)); L.Set("map_fn", LandLook.Raw(n2, Relief.FM, Relief.FM, Image.Format.Rgh, true)); L.Set("map_c", LandLook.Raw(Land.Cover, Relief.CN, Relief.CN, Image.Format.Rgba8));
        L.Set("shade_near", LandLook.Two(shN, open, Relief.CN, Relief.CN)); L.Set("shade_far", LandLook.One(shF, Relief.FM, Relief.FM)); L.Set("sky_lut", LandLook.Colours(_sky, LandAir.W, LandAir.H)); L.Set("noise4", LandLook.Pic<Texture2D>("noise4.png")); L.Set("map_shore", LandLook.One(shore, Relief.CN, Relief.CN)); Say_("pictures up");
        Light(); Ground(span); if (L.HasSea) Sea(span); Pools(); Say_("built"); Ready_ = true; Step(0);
    }

    static Half[] Normals(float[] h, int w, float cell)
    {
        var o = new Half[w * w * 2]; Parallel.For(0, w, j => { for (int i = 0; i < w; i++) { int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, w - 1), c = Math.Max(j - 1, 0), d = Math.Min(j + 1, w - 1); float x = (h[j * w + b] - h[j * w + a]) / ((b - a) * cell), z = (h[d * w + i] - h[c * w + i]) / ((d - c) * cell), l = MathF.Sqrt(1 + x * x + z * z); o[(j * w + i) * 2] = (Half)(-x / l); o[(j * w + i) * 2 + 1] = (Half)(-z / l); } }); return o;
    }
    /// <summary>Metres from every place to the edge of the sea, out to 64: the sea counts up, the land down. Divided by 64.</summary>
    static float[] Shore(Relief r)
    {
        const int W = Relief.CN; var d = new float[W * W]; var inn = new bool[W * W]; const float big = 1e4f; for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) inn[j * W + i] = r.H[(j * 2 + 1) * Relief.M + i * 2 + 1] < r.Sea;
        for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) { int o = j * W + i; bool e = i > 0 && inn[o - 1] != inn[o] || j > 0 && inn[o - W] != inn[o] || i < W - 1 && inn[o + 1] != inn[o] || j < W - 1 && inn[o + W] != inn[o]; d[o] = e ? 0.5f : big; }
        const float S = 1.4142f; for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) { int o = j * W + i; if (i > 0) d[o] = Math.Min(d[o], d[o - 1] + 1); if (j > 0) { d[o] = Math.Min(d[o], d[o - W] + 1); if (i > 0) d[o] = Math.Min(d[o], d[o - W - 1] + S); if (i < W - 1) d[o] = Math.Min(d[o], d[o - W + 1] + S); } }
        for (int j = W - 1; j >= 0; j--) for (int i = W - 1; i >= 0; i--) { int o = j * W + i; if (i < W - 1) d[o] = Math.Min(d[o], d[o + 1] + 1); if (j < W - 1) { d[o] = Math.Min(d[o], d[o + W] + 1); if (i > 0) d[o] = Math.Min(d[o], d[o + W - 1] + S); if (i < W - 1) d[o] = Math.Min(d[o], d[o + W + 1] + S); } }
        for (int o = 0; o < W * W; o++) d[o] = Math.Clamp(inn[o] ? d[o] : -d[o], -64, 64) / 64; var b = new float[W * W]; Parallel.For(0, W, j => { for (int i = 0; i < W; i++) { float s = 0; int n = 0; for (int q = -2; q <= 2; q++) for (int p = -2; p <= 2; p++) { int x = i + p, y = j + q; if (x < 0 || y < 0 || x >= W || y >= W) continue; s += d[y * W + x]; n++; } b[j * W + i] = s / n; } }); return b;
    }

    void Light()
    {
        var L = Look; float e = Mathf.Max(L.StarColour.R, Mathf.Max(L.StarColour.G, L.StarColour.B)); Sun = new DirectionalLight3D { Name = "Star", LightColor = new Color(L.StarColour.R / e, L.StarColour.G / e, L.StarColour.B / e).LinearToSrgb(), LightEnergy = e, ShadowEnabled = true, LightAngularDistance = 0.6f, ShadowBias = 0.05f, ShadowNormalBias = 1.4f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 170, DirectionalShadowSplit1 = 0.055f, DirectionalShadowSplit2 = 0.16f, DirectionalShadowSplit3 = 0.42f, DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = 0.85f, LightVolumetricFogEnergy = 1f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly };
        AddChild(Sun); Sun.Basis = Basis.LookingAt(-L.Star, Vector3.Up);
        _skyMat = L.Make("sky"); if (LandLook.Pic<Texture3D>("cloud3.jpg") is { } c3) _skyMat.SetShaderParameter("cloud3", c3); if (ResourceLoader.Exists("res://assets/textures/space/ice.jpg")) _skyMat.SetShaderParameter("moon_map", Keep.Load<Texture2D>("res://assets/textures/space/ice.jpg"));
        float side = Mathf.Sign(L.Star.X) == 0 ? 1 : Mathf.Sign(L.Star.X); var moon = new Vector3(-0.42f * side, 0.36f, 0.86f).Normalized(); _skyMat.SetShaderParameter("moon_at", new Vector4(moon.X, moon.Y, moon.Z, 0.026f)); _skyMat.SetShaderParameter("moon_turn", new Basis(new Vector3(0.3f, 1, 0.1f).Normalized(), 1.9f)); _skyMat.SetShaderParameter("moon_col", new Vector3(0.62f, 0.55f, 0.48f)); _skyMat.SetShaderParameter("star_disc", new Vector3(L.StarColour.R, L.StarColour.G, L.StarColour.B) * 42f);
        Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _skyMat, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 1f, AmbientLightEnergy = 1f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.0f * Gfx.Brightness, GlowEnabled = true, GlowIntensity = 0.45f, GlowBloom = 0.02f, GlowHdrThreshold = 1.3f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen, SsaoEnabled = true, SsaoRadius = 1.4f, SsaoIntensity = 2.2f, SsaoPower = 1.5f, SsaoLightAffect = 0.1f, SsilEnabled = false,
            VolumetricFogEnabled = false, FogEnabled = false, AdjustmentEnabled = true, AdjustmentContrast = 1.05f, AdjustmentSaturation = 1.08f,
        };
    }

    void Ground(LandSpan span)
    {
        var m = Look.Make("ground"); m.SetShaderParameter("tex_a", LandLook.Pic<Texture2DArray>("living_a.jpg") as Texture ?? LandLook.Pic<CompressedTexture2DArray>("living_a.jpg")!); m.SetShaderParameter("tex_n", LandLook.Pic<Texture2DArray>("living_n.jpg") as Texture ?? LandLook.Pic<CompressedTexture2DArray>("living_n.jpg")!);
        m.SetShaderParameter("tile", new float[] { 4f, 6f, 1.8f, 2.4f, 2.6f, 1.8f }); m.SetShaderParameter("high", new float[] { 0.227f, 0.489f, 0.103f, 0.022f, 0.059f, 0.073f }); m.SetShaderParameter("rough_of", new float[] { 0.80f, 0.82f, 0.62f, 0.86f, 0.95f, 0.85f });
        _ground = new LandField { Name = "Ground", Skin = m, Whole = 16384, Smallest = 4, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (a - 0.3f, b + 0.3f, true); } }; AddChild(_ground);
    }
    void Sea(LandSpan span)
    {
        var m = Look.Make("sea"); m.SetShaderParameter("wave_d", LandLook.Pic<CompressedTexture2DArray>("waves_d.jpg")!); m.SetShaderParameter("wave_s", LandLook.Pic<CompressedTexture2DArray>("waves_s.jpg")!); m.SetShaderParameter("wave_k", new Vector4(3.161f, 3.797f, 0.9f, 64)); _seaMat = m;
        _sea = new LandField { Name = "Sea", Skin = m, Whole = 16384, Smallest = 16, Shadows = false, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (Land.Sea - 4, Land.Sea + 4, a < Land.Sea + Land.Tide + 1.2f); } }; AddChild(_sea);
    }
    ShaderMaterial _seaMat = null!; public void Debug(int k) => _seaMat.SetShaderParameter("dbg", k);

    /// <summary>The surfaces of the pools and the brook.</summary>
    void Pools()
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var u2 = new List<Vector2>(); var ix = new List<int>(); int M = Relief.M; float c = Relief.Cell, w = Relief.Wing;
        for (int j = 1; j < M - 1; j++) for (int i = 1; i < M - 1; i++) { float y = Land.Water[j * M + i]; if (y < -900) continue; float x = i * c - w, z = j * c - w, h = c / 2; int k = v.Count; v.Add(new(x - h, y, z - h)); v.Add(new(x + h, y, z - h)); v.Add(new(x + h, y, z + h)); v.Add(new(x - h, y, z + h)); for (int q = 0; q < 4; q++) { uv.Add(new(v[k + q].X, v[k + q].Z)); u2.Add(Vector2.Zero); } ix.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        if (Land.Stream is { } s) { int k0 = v.Count; const int A = 5; for (int i = 0; i < s.Count; i++) { int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, s.Count - 1); var d = new Vector2(s.X[b] - s.X[a], s.Z[b] - s.Z[a]).Normalized(); float drop = (s.Y[a] - s.Y[b]) / Mathf.Max(0.5f, s.S[b] - s.S[a]); for (int q = 0; q < A; q++) { float t = (q / (A - 1f) - 0.5f) * 5.2f; v.Add(new Vector3(s.X[i] - d.Y * t, s.Y[i], s.Z[i] + d.X * t)); uv.Add(new(s.S[i], t)); u2.Add(new(Mathf.Clamp(0.25f + drop * 3f, 0.2f, 2f), 0)); } if (i > 0) for (int q = 0; q < A - 1; q++) { int o = k0 + (i - 1) * A + q; ix.AddRange(new[] { o, o + 1, o + A, o + 1, o + A + 1, o + A }); } } }
        if (v.Count == 0) return; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Up, v.Count).ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = u2.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        AddChild(new MeshInstance3D { Name = "Pools", Mesh = mesh, MaterialOverride = Look.Make("pool"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>One frame of this world, seen from the current camera.</summary>
    public void Step(float d)
    {
        if (!Ready_) return; var cam = GetViewport().GetCamera3D(); if (cam == null) return; var L = Look; L.Clock += d; L.Blown += d * (2.5f + 9f * L.Wind); L.CloudAt += L.WindWay * d * 0.00055f; L.Sea = SeaNow; var e = cam.GlobalPosition; L.Eye = e; L.EyeUp = Mathf.Max(0.2f, e.Y - Mathf.Max(Land.Height(e.X, e.Z), L.HasSea ? L.Sea : -1000)); L.Push(); _ground.Look(e, L.EyeUp); _sea?.Look(e, L.EyeUp);
    }
    public override void _Process(double delta) => Step((float)delta);
}
