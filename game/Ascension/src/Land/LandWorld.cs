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
    /// <summary>Lay out everything near at once: for a picture, or behind a closed door.</summary>
    public bool Hasten { get; set; }
    LandField _ground = null!; LandField? _sea; LandDressing _dress = null!; LandCarpet _carpet = null!; LandDress _plan = null!; LandAir _air = null!; float[] _sky = Array.Empty<float>(); ShaderMaterial _skyMat = null!; float _tide; readonly System.Diagnostics.Stopwatch _w = new();
    /// <summary>Whether it can be touched. Off while he is still aboard the ship, which stands in the same place.</summary>
    public bool Solid { get => _solidNow; set { _solidNow = value; if (_dress != null) _dress.Solid_(value); } } bool _solidNow = true;
    /// <summary>The tide, -1 low to 1 high.</summary>
    public float TideNow { get; set; } = -0.2f;
    public float SeaNow => Land.Sea + Land.Tide * TideNow;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    void Say_(string s) { GD.Print($"[land] {s} {_w.Elapsed.TotalSeconds:0.0}s"); Shot.I?.Log($"[land] {s} {_w.Elapsed.TotalSeconds:0.0}s"); _w.Restart(); }

    /// <summary>Make the place. The heavy work is done on other threads; the picture never stops for long.</summary>
    public async Task Build(WorldKind kind, ulong seed, string terrain = "")
    {
        _w.Restart(); Kind = kind; Seed = seed; Look = new LandLook(); PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        float[] shN = [], shF = [], open = [], shore = []; LandSpan span = null!; float[] nrm = [], nrmF = [];
        await Task.Run(() => { Land = Core.Land.Ground.Make(seed, kind, terrain); }); Say_("ground made");
        await Task.Run(() => { (shN, shF) = Land.Skyline(); open = Land.Openness(); span = new LandSpan(Land); shore = Shore(Land); _shore = shore; _air = new LandAir(new AirMix()); _sky = _air.Sky(Land.SunUp); }); Say_("light made");
        Half[] n1 = [], n2 = []; await Task.Run(() => { n1 = Normals(Land.H, Relief.M, Relief.Cell); n2 = Normals(Land.F, Relief.FM, Relief.FCell); });
        var L = Look; L.HasSea = Land.Sea > -900; L.Star = new Vector3(Land.SunX * Mathf.Cos(Land.SunUp), Mathf.Sin(Land.SunUp), Land.SunZ * Mathf.Cos(Land.SunUp)).Normalized(); var sc = _air.Star(Land.SunUp); L.StarColour = new Color(sc[0], sc[1], sc[2]); L.StarWide = 0.0062f;
        L.Set("map_h", LandLook.One(Land.H, Relief.M, Relief.M)); L.Set("map_f", LandLook.One(Land.F, Relief.FM, Relief.FM)); L.Set("map_n", LandLook.Raw(n1, Relief.M, Relief.M, Image.Format.Rgh, true)); L.Set("map_fn", LandLook.Raw(n2, Relief.FM, Relief.FM, Image.Format.Rgh, true)); L.Set("map_c", LandLook.Raw(Land.Cover, Relief.CN, Relief.CN, Image.Format.Rgba8));
        L.Set("shade_near", LandLook.Two(shN, open, Relief.CN, Relief.CN)); L.Set("shade_far", LandLook.One(shF, Relief.FM, Relief.FM)); L.Set("sky_lut", LandLook.Colours(_sky, LandAir.W, LandAir.H)); L.Set("noise4", LandLook.Pic<Texture2D>("noise4.png")); L.Set("map_shore", LandLook.One(shore, Relief.CN, Relief.CN)); Say_("pictures up");
        var wind = new Vector2(-0.45f * Mathf.Sign(Land.SunX), -0.89f).Normalized(); L.WindWay = wind; await Task.Run(() => { _plan = new LandDress(Land, seed) { WindX = wind.X, WindZ = wind.Y }; _plan.Coast(); }); Say_($"{_plan.All.Count} things placed");
        await Load(); Say_("models read"); Light(); await Beat(); Ground(span); if (L.HasSea) Sea(span); await Beat(); Say_("light, ground and sea"); Pools(); await Beat(); Say_("pools"); _dress = new LandDressing { Name = "Dressing" }; AddChild(_dress); await _dress.Build(_plan, L, Land, Beat); _dress.Solid_(_solidNow); Say_("dressed"); await Great(); Say_("great things"); Beasts(); await Beat(); Lamps = new LandLamps { Name = "Lamps", World = this }; AddChild(Lamps); await Lamps.Build(Beat); Say_($"{Lamps.Count} way lamps"); Carpet(); Say_("built"); Ready_ = true; if (Visible) Step(0);
    }
    readonly System.Diagnostics.Stopwatch _slice = new(); public double Worst { get; private set; }
    /// <summary>Let a frame go by when this one has had its share of the work.</summary>
    async Task Beat() { double ms = _slice.Elapsed.TotalMilliseconds; Worst = Math.Max(Worst, ms); if (ms < Slice) return; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); _slice.Restart(); }
    /// <summary>Milliseconds of building in one frame: small while he can see something move.</summary>
    public double Slice { get; set; } = 6;
    static readonly string[] Files = { "arch", "stacks", "grotto", "boulders", "sails", "fronds", "hair", "shelves", "bells", "shells", "columns", "walls", "finds" };
    /// <summary>Read the models and pictures on other threads, and only then touch them.</summary>
    async Task Load()
    {
        var want = Files.Select(f => $"res://assets/models/land/{f}.glb").Concat(new[] { "living_a.jpg", "living_n.jpg", "waves_d.jpg", "waves_s.jpg", "cloud3.jpg", "web.png", "puff.png", "crack.png", "crack_e.png", "arcs.png", "scorch.png" }.Select(f => "res://assets/textures/land/" + f)).Where(p => ResourceLoader.Exists(p)).ToList(); foreach (var p in want) ResourceLoader.LoadThreadedRequest(p, "", true); _slice.Restart();
        foreach (var p in want) { while (ResourceLoader.LoadThreadedGetStatus(p) == ResourceLoader.ThreadLoadStatus.InProgress) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (ResourceLoader.LoadThreadedGet(p) is { } r) _hold.Add(r); await Beat(); }
    }
    readonly List<Resource> _hold = new();

    static Half[] Normals(float[] h, int w, float cell)
    {
        var o = new Half[w * w * 2]; Parallel.For(0, w, j => { for (int i = 0; i < w; i++) { int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, w - 1), c = Math.Max(j - 1, 0), d = Math.Min(j + 1, w - 1); float x = (h[j * w + b] - h[j * w + a]) / ((b - a) * cell), z = (h[d * w + i] - h[c * w + i]) / ((d - c) * cell), l = MathF.Sqrt(1 + x * x + z * z); o[(j * w + i) * 2] = (Half)(-x / l); o[(j * w + i) * 2 + 1] = (Half)(-z / l); } }); return o;
    }
    float[] _shore = []; /// <summary>Metres to the water's edge, seawards positive, as far as 64 either way.</summary>
    public float ShoreAt(float x, float z) { if (_shore.Length == 0 || Land.Sea < -900) return -64; int i = Math.Clamp((int)(x + Relief.Wing), 0, Relief.CN - 1), j = Math.Clamp((int)(z + Relief.Wing), 0, Relief.CN - 1); return _shore[j * Relief.CN + i] * 64; }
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
        var L = Look; float e = Mathf.Max(L.StarColour.R, Mathf.Max(L.StarColour.G, L.StarColour.B)); Sun = new DirectionalLight3D { Name = "Star", LightColor = new Color(L.StarColour.R / e, L.StarColour.G / e, L.StarColour.B / e).LinearToSrgb(), LightEnergy = e, ShadowEnabled = true, LightAngularDistance = 0.6f, ShadowBias = 0.05f, ShadowNormalBias = 1.4f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 190, DirectionalShadowSplit1 = 0.055f, DirectionalShadowSplit2 = 0.16f, DirectionalShadowSplit3 = 0.42f, DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = 0.85f, LightVolumetricFogEnergy = 1f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly };
        _sunE = e; AddChild(Sun); Sun.Basis = Basis.LookingAt(-L.Star, Vector3.Up);
        _skyMat = L.Make("sky"); if (LandLook.Pic<Texture3D>("cloud3.jpg") is { } c3) _skyMat.SetShaderParameter("cloud3", c3); if (ResourceLoader.Exists("res://assets/textures/space/ice.jpg")) _skyMat.SetShaderParameter("moon_map", Keep.Load<Texture2D>("res://assets/textures/space/ice.jpg"));
        float side = Mathf.Sign(L.Star.X) == 0 ? 1 : Mathf.Sign(L.Star.X); var moon = new Vector3(-0.40f * side, 0.50f, 0.80f).Normalized(); _skyMat.SetShaderParameter("moon_at", new Vector4(moon.X, moon.Y, moon.Z, 0.036f)); _skyMat.SetShaderParameter("moon_turn", new Basis(new Vector3(0.3f, 1, 0.1f).Normalized(), 1.9f)); _skyMat.SetShaderParameter("moon_col", new Vector3(1.5f, 1.35f, 1.2f)); _skyMat.SetShaderParameter("star_disc", new Vector3(L.StarColour.R, L.StarColour.G, L.StarColour.B) * 42f);
        Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _skyMat, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 1f, AmbientLightEnergy = 1.40f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.0f * Gfx.Brightness, GlowEnabled = true, GlowIntensity = 0.45f, GlowBloom = 0.02f, GlowHdrThreshold = 1.3f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen, SsaoEnabled = true, SsaoRadius = 1.4f, SsaoIntensity = 2.2f, SsaoPower = 1.5f, SsaoLightAffect = 0.1f, SsilEnabled = false,
            VolumetricFogEnabled = false, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.0002f, FogSkyAffect = 0, FogLightColor = new Color(0.6f, 0.5f, 0.4f), AdjustmentEnabled = true, AdjustmentContrast = 1.05f, AdjustmentSaturation = 1.08f,
        };
    }

    void Ground(LandSpan span)
    {
        var m = Look.Make("ground"); m.SetShaderParameter("tex_a", LandLook.Pic<Texture2DArray>("living_a.jpg") as Texture ?? LandLook.Pic<CompressedTexture2DArray>("living_a.jpg")!); m.SetShaderParameter("tex_n", LandLook.Pic<Texture2DArray>("living_n.jpg") as Texture ?? LandLook.Pic<CompressedTexture2DArray>("living_n.jpg")!);
        m.SetShaderParameter("tile", new float[] { 4f, 6f, 1.8f, 2.4f, 2.6f, 1.8f, 2.2f }); m.SetShaderParameter("high", new float[] { 0.227f, 0.489f, 0.103f, 0.022f, 0.059f, 0.073f, 0.136f }); m.SetShaderParameter("rough_of", new float[] { 0.80f, 0.82f, 0.62f, 0.86f, 0.95f, 0.85f, 0.5f });
        _groundMat = m; _ground = new LandField { Name = "Ground", Skin = m, Whole = 16384, Smallest = 4, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (a - 0.3f, b + 0.3f, true); } }; AddChild(_ground);
    }
    void Sea(LandSpan span)
    {
        var m = Look.Make("sea"); m.SetShaderParameter("wave_d", LandLook.Pic<CompressedTexture2DArray>("waves_d.jpg")!); m.SetShaderParameter("wave_s", LandLook.Pic<CompressedTexture2DArray>("waves_s.jpg")!); m.SetShaderParameter("wave_k", new Vector4(3.161f, 3.797f, 0.9f, 64)); _seaMat = m;
        _sea = new LandField { Name = "Sea", Skin = m, Whole = 16384, Smallest = 16, Shadows = false, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (Land.Sea - 4, Land.Sea + 4, a < Land.Sea + Land.Tide + 1.2f); } }; AddChild(_sea);
    }
    /// <summary>Review: draw everything but these, joined with +: ground, sea, dress, carpet, shadow, ssao, glow, sky, far. Empty for everything.</summary>
    public void Without(string what)
    {
        var w = what.Split('+'); bool No(string n) => w.Contains(n); _ground.Visible = !No("ground"); if (_sea != null) _sea.Visible = !No("sea"); _dress.Visible = !No("dress"); _carpet.Visible = !No("carpet"); _carpet.Show_(!No("carpet")); _noCarpet = No("carpet"); Sun.ShadowEnabled = !No("shadow"); Env.SsaoEnabled = !No("ssao"); Env.GlowEnabled = !No("glow"); _skyMat.SetShaderParameter("cloud_steps", No("sky") ? 0 : 36); Sun.DirectionalShadowMode = No("split") ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits; _dress.CastNone(No("dressshadow")); _ground.Cast(!No("groundshadow")); _carpet.Cast(!No("carpetshadow"));
    }
    bool _noCarpet; ShaderMaterial _seaMat = null!; public void Debug(int k) { if (k >= 10) _groundMat.SetShaderParameter("dbg", k - 10); else _seaMat.SetShaderParameter("dbg", k); } ShaderMaterial _groundMat = null!;

    /// <summary>The surfaces of the pools and the brook.</summary>
    void Pools()
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var u2 = new List<Vector2>(); var ix = new List<int>(); int M = Relief.M; float c = Relief.Cell, w = Relief.Wing;
        for (int j = 1; j < M - 1; j++) for (int i = 1; i < M - 1; i++) { float y = Land.Water[j * M + i]; if (y < -900) continue; float x = i * c - w, z = j * c - w, h = c / 2; int k = v.Count; v.Add(new(x - h, y, z - h)); v.Add(new(x + h, y, z - h)); v.Add(new(x + h, y, z + h)); v.Add(new(x - h, y, z + h)); for (int q = 0; q < 4; q++) { uv.Add(new(v[k + q].X, v[k + q].Z)); u2.Add(Vector2.Zero); } ix.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        if (Land.Stream is { } s) { int k0 = v.Count; const int A = 5; for (int i = 0; i < s.Count; i++) { int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, s.Count - 1); var d = new Vector2(s.X[b] - s.X[a], s.Z[b] - s.Z[a]).Normalized(); float drop = (s.Y[a] - s.Y[b]) / Mathf.Max(0.5f, s.S[b] - s.S[a]); for (int q = 0; q < A; q++) { float t = (q / (A - 1f) - 0.5f) * 5.2f; v.Add(new Vector3(s.X[i] - d.Y * t, s.Y[i], s.Z[i] + d.X * t)); uv.Add(new(s.S[i], t)); u2.Add(new(Mathf.Clamp(0.25f + drop * 3f, 0.2f, 2f), 0)); } if (i > 0) for (int q = 0; q < A - 1; q++) { int o = k0 + (i - 1) * A + q; ix.AddRange(new[] { o, o + 1, o + A, o + 1, o + A + 1, o + A }); } } }
        if (v.Count == 0) return; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Up, v.Count).ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = u2.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        AddChild(new MeshInstance3D { Name = "Pools", Mesh = mesh, MaterialOverride = Look.Make("pool"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>The landmarks: the arch and its bells, the stacks, the hollow, the old shells.</summary>
    async Task Great()
    {
        var hang = new Dictionary<string, List<Vector3>>(); const string hp = "res://assets/models/land/hang.json"; if (Godot.FileAccess.FileExists(hp)) { using var j = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(hp)); foreach (var e in j.RootElement.EnumerateObject()) hang[e.Name] = e.Value.EnumerateArray().Select(a => new Vector3((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble())).ToList(); }
        ShaderMaterial husk = Look.Make("husk"), bell = Look.Make("bell"); _bell = bell; var bells = new List<Transform3D>(); var g = new Rng(Rng.Mix(Seed, "bells"));
        foreach (var m in Land.Marks)
        {
            await Beat(); var t = new Transform3D(new Basis(Vector3.Up, m.Yaw) * Basis.FromScale(Vector3.One * m.Size), new Vector3(m.X, m.Y, m.Z));
            switch (m.What)
            {
                case "arch": _dress.Great("arch", "arch", t, 1.6f); Hang("arch", t, 0.55f, 1.9f); break; case "stack": _dress.Great("stacks", "stack_" + m.Seed, t, 1.5f, false); break; case "den": _dress.Great("grotto", "grotto", t, 1.1f); Hang("grotto", t, 0.35f, 1.15f); break;
                case "shell": if (LandKit.Get("shells", "great_shell") is { } sh) AddChild(new MeshInstance3D { Mesh = sh, Transform = t, MaterialOverride = husk }); break;
            }
        }
        void Hang(string k, Transform3D t, float lo, float hi) { if (hang.TryGetValue(k, out var l)) foreach (var p in l) bells.Add(new Transform3D(new Basis(Vector3.Up, (float)g.Range(0, 6.28)) * Basis.FromScale(Vector3.One * (float)(lo + (hi - lo) * Math.Pow(g.Unit(), 2.2))), t * p + new Vector3(0, 0.12f, 0))); }
        if (LandKit.Get("bells", "bell_1") is { } b1) foreach (var q in bells.GroupBy(b => ((int)MathF.Floor(b.Origin.X / 24), (int)MathF.Floor(b.Origin.Z / 24)))) { var l = q.ToList(); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = b1, InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) mm.SetInstanceTransform(i, l[i]); AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = bell }); }
        await Beat();
    }
    ShaderMaterial _bell = null!;
    /// <summary>The way lamps and the light on the lander. What stands about, for whoever needs a way round it.</summary>
    public LandLamps Lamps { get; private set; } = null!; public IReadOnlyList<Stand> Stands => _plan.All;

    /// <summary>What is alive far out: great ones wading where the haze is, and wings about the cliffs. None of it ever comes near.</summary>
    void Beasts()
    {
        if (Kind != WorldKind.Living) return; var g = new RandomNumberGenerator { Seed = Seed ^ 77 }; float s = Mathf.Sign(Land.SunX) is var q && q == 0 ? 1 : q; Vector3 W(float x, float z) => new(x * s, 0, z);
        // three of them, each on a round of its own through the shallows, across the light
        AddChild(LandStrider.Great(this, 74, 5.2f, W(-420, 1000), W(60, 860), W(520, 980), W(260, 1240), W(-240, 1280))); AddChild(LandStrider.Great(this, 58, 4.6f, W(180, 1180), W(-360, 1260), W(-700, 1020), W(-420, 900))); AddChild(LandStrider.Great(this, 46, 4.2f, W(560, 700), W(760, 900), W(980, 720), W(800, 560)));
        var arch = Land.Marks.Find(m => m.What == "arch"); if (arch != null) AddChild(LandFlock.Make(this, new Vector3(arch.X, 62, arch.Z + 30), 30, 62)); AddChild(LandFlock.Make(this, W(210, 420) with { Y = 46 }, 22, 80));
    }

    void Carpet()
    {
        _carpet = new LandCarpet { Name = "Carpet" }; AddChild(_carpet); _carpet.Start(Land); var n = new LandNoise(Seed + 99); var R = Land; ShaderMaterial Hair(float near, float far) { var m = Look.Make("hair"); m.SetShaderParameter("far_out", far); m.SetShaderParameter("near_in", near); return m; } Mesh H(string k) => LandKit.Get("hair", k)!; Mesh B(string k) => LandKit.Get("boulders", k)!;
        float Living(float x, float z) { if (R.Pool(x, z) != null) return 0; var (gx, gz) = R.Grade(x, z, 0.8f); float s = gx * gx + gz * gz; if (s > 0.8f) return 0; float l = R.Covered(0, x, z) + 0.35f * n.At(x / 3.1f, z / 3.1f) + 0.15f * n.At(x / 0.9f, z / 0.9f); return Mathf.Clamp((l - 0.34f) / 0.4f, 0, 1) * (1 - 0.6f * s); }
        float Grow(float x, float z, float a, float b, float lo, float hi, float thin) { float l = Living(x, z); if (a > l * thin + (l > 0 ? 0.06f : 0)) return 0; float d = MathF.Sqrt(x * x + z * z); float t = 0.55f + 0.75f * (n.At(x / 13, z / 13) * 0.5f + 0.5f); return Mathf.Lerp(lo, hi, b * l) * t * Mathf.Clamp((d - 4) / 7, 0.25f, 1); }
        _carpet.Add(new() { Name = "hair", Takes = new[] { H("hair_1"), H("hair_2"), H("hair_3"), H("hair_4") }, Skin = Hair(0, 17), Square = 6, Far = 17, Gap = 0.36f, Shadow = true, Salt = 1, Grow = (x, z, a, b) => Grow(x, z, a, b, 0.55f, 1.35f, 1.1f) });
        _carpet.Add(new() { Name = "hair_mid", Takes = new[] { H("hair_far_1"), H("hair_far_2") }, Skin = Hair(14, 46), Square = 12, Near = 14, Far = 46, Gap = 0.46f, Salt = 2, Grow = (x, z, a, b) => Grow(x, z, a, b, 0.8f, 1.5f, 1.0f) });
        _carpet.Add(new() { Name = "hair_far", Takes = new[] { H("hair_far_1"), H("hair_far_2") }, Skin = Hair(40, 115), Square = 24, Near = 40, Far = 115, Gap = 0.95f, Salt = 3, Grow = (x, z, a, b) => Grow(x, z, a, b, 1.5f, 2.6f, 0.9f) });
        { var cup = Look.Make("cups"); cup.SetShaderParameter("far_out", 26f); _carpet.Add(new() { Name = "cups", Takes = new[] { H("cups_1"), H("cups_2"), H("cups_3") }, Skin = cup, Square = 8, Far = 26, Gap = 0.8f, Salt = 7, Shadow = true, Lean = 0.5f, Grow = (x, z, a, b) => { if (R.Pool(x, z) != null) return 0; float k = 0.10f + 0.5f * R.Covered(1, x, z) + 0.7f * Relief.Ease(0.12f, 0.5f, n.At(x / 7 + 13, z / 7)); if (R.Covered(2, x, z) > 0.3f && R.Covered(3, x, z) < 0.6f || R.Near(x, z) < R.Sea + R.Tide + 0.6f) return 0; return a < k * 0.42f * Relief.Ease(3, 8, MathF.Sqrt(x * x + z * z)) ? 0.6f + 1.2f * b * b : 0; } }); }
        var reed = Look.Make("hair"); reed.SetShaderParameter("far_out", 90f); _carpet.Add(new() { Name = "reed", Takes = new[] { H("reed_1"), H("reed_2") }, Skin = reed, Square = 16, Far = 90, Gap = 0.9f, Salt = 4, Shadow = true, Grow = (x, z, a, b) => { float w = R.Covered(1, x, z), l = Living(x, z); float k = w * l * Relief.Ease(-0.1f, 0.4f, n.At(x / 11 + 40, z / 11)); return a < k * 0.9f ? 0.6f + 0.9f * b : 0; } });
        var stone = _dress.Skin("rock_small", 260); ShaderMaterial Pebble(float far) { var m = Look.Make("rock"); LandDressing.Stone(m); m.SetShaderParameter("beds", 0f); m.SetShaderParameter("size", 0.16f); m.SetShaderParameter("far_out", far); m.SetShaderParameter("alive", 0f); return m; }
        float Loose(float x, float z) { if (R.Pool(x, z) != null) return 0.05f; return 0.10f + 0.5f * R.Covered(3, x, z) + 0.75f * Relief.Ease(0.05f, 0.45f, n.At(x / 9 + 80, z / 9)) * (0.3f + 0.7f * Mathf.Max(R.Covered(2, x, z), 1 - R.Covered(0, x, z))); }
        _carpet.Add(new() { Name = "pebble", Takes = new[] { B("pebble_1"), B("pebble_2"), B("pebble_3") }, Skin = Pebble(24), Square = 8, Far = 24, Gap = 0.55f, Lift = 0.15f, Salt = 5, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) ? 0.018f + 0.055f * b * b : 0 });
        _carpet.Add(new() { Name = "small", Takes = new[] { B("small_1"), B("small_2"), B("small_3"), B("small_4") }, Skin = Pebble(95), Square = 24, Far = 95, Gap = 1.9f, Lift = 0.10f, Salt = 6, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) * 0.8f ? 0.06f + 0.22f * b * b * b : 0 });
    }
    /// <summary>True while small things near the eye are still being laid out.</summary>
    public bool Laying => _carpet.Busy;

    /// <summary>One frame of this world, seen from the current camera.</summary>
    public void Step(float d)
    {
        if (!Ready_) return; var cam = GetViewport().GetCamera3D(); if (cam == null) return; var L = Look; Weather(); L.Clock += d; L.Blown += d * (2.5f + 9f * L.Wind); L.CloudAt += L.WindWay * d * 0.00055f; L.Sea = SeaNow; var e = cam.GlobalPosition; L.Eye = e; L.EyeUp = Mathf.Max(0.2f, e.Y - Mathf.Max(Land.Height(e.X, e.Z), L.HasSea ? L.Sea : -1000)); L.Push(); _ground.Look(e, L.EyeUp); _sea?.Look(e, L.EyeUp); _carpet.Show_(L.EyeUp < 140 && !_noCarpet); _carpet.Look(e, Hasten); _dress.Look(e); _bell.SetShaderParameter("night", Mathf.Lerp(0.30f, 1f, L.Storm));
    }
    /// <summary>What the storm does to light, sea and air. The front stands on the horizon long before it is over him: its height is the clock he can see.</summary>
    void Weather()
    {
        var L = Look; float s = L.Storm, k = Mathf.Max(s, L.Dark); Env.AmbientLightEnergy = 1.40f * (1 - 0.36f * k) + 0.35f * L.Flash; Env.AmbientLightSkyContribution = 1 - 0.55f * k; Env.AmbientLightColor = new Color(0.25f, 0.285f, 0.32f); Env.TonemapExposure = Gfx.Brightness * (1 + 0.55f * k); L.Swell = 0.6f + 0.85f * s; Sun.LightEnergy = _sunE * (1 - 0.76f * k); Env.FogDensity = 0.00012f * (1 + 9 * L.Murk); var h = L.StarColour; Env.FogLightColor = new Color(0.55f, 0.50f, 0.46f) * (1 - 0.6f * k);
        float az = Mathf.Atan2(L.Star.X, L.Star.Z) + 0.35f * Mathf.Sign(L.Star.X); float rise = Kind == WorldKind.Living ? Mathf.Pow(Mathf.Clamp(Front, 0, 1), 1.7f) : 0; L.Front = new Vector4(az, 1.75f * rise, 1.1f + 1.6f * rise, s); 
    }
    /// <summary>How near the storm has come, 0 below the horizon to 1 over his head.</summary>
    public float Front { get; set; } float _sunE;
    public override void _Process(double delta) => Step((float)delta);
}
