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
    LandField _ground = null!; LandField? _sea; LandDressing _dress = null!; LandCarpet _carpet = null!; LandDress _plan = null!; LandAir? _air; float[] _sky = Array.Empty<float>(); ShaderMaterial _skyMat = null!; float _tide; readonly System.Diagnostics.Stopwatch _w = new();
    /// <summary>Whether it can be touched. Off while he is still aboard the ship, which stands in the same place.</summary>
    public bool Solid { get => _solidNow; set { _solidNow = value; if (_dress != null) _dress.Solid_(value); } } bool _solidNow = true;
    /// <summary>The tide, -1 low to 1 high.</summary>
    public float TideNow { get; set; } = -0.2f;
    public float SeaNow => Land.Sea + Land.Tide * TideNow;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    void Say_(string s) { var t = $"[land] {s} {_w.Elapsed.TotalSeconds:0.0}s"; if (Shot.I != null) Shot.I.Log(t); else GD.Print(t); _w.Restart(); }

    /// <summary>Make the place. The heavy work is done on other threads; the picture never stops for long.</summary>
    public async Task Build(WorldKind kind, ulong seed, string terrain = "")
    {
        _w.Restart(); Kind = kind; Seed = seed; Look = new LandLook(); PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        float[] shN = [], shF = [], open = [], shore = []; float[]? flow = null; LandSpan span = null!; float[] nrm = [], nrmF = [];
        await Task.Run(() => { Land = Core.Land.Ground.Make(seed, kind, terrain); }); Say_("ground made");
        await Task.Run(() => { (shN, shF) = Land.Skyline(); open = Land.Openness(); span = new LandSpan(Land); if (Land.Fire) flow = new float[Relief.CN * Relief.CN]; shore = Shore(Land, flow); _shore = shore; if (Airless) { _sky = new float[LandAir.W * LandAir.H * 3]; for (int i = 0; i < _sky.Length; i += 3) { _sky[i] = 0.020f; _sky[i + 1] = 0.033f; _sky[i + 2] = 0.047f; } } else { _air = new LandAir(kind == WorldKind.Ember ? Smoke : new AirMix()); _sky = _air.Sky(Land.SunUp); if (kind == WorldKind.Ember) for (int i = 0; i < _sky.Length; i += 3) { float l = _sky[i] * 0.3f + _sky[i + 1] * 0.55f + _sky[i + 2] * 0.15f, q = MathF.Pow(1 + l / 0.34f, -0.86f); _sky[i] *= q; _sky[i + 1] *= q; _sky[i + 2] *= q; } } }); Say_("light made");
        Half[] n1 = [], n2 = []; await Task.Run(() => { n1 = Normals(Land.H, Relief.M, Relief.Cell); n2 = Normals(Land.F, Relief.FM, Relief.FCell); });
        var L = Look; L.HasSea = Land.Sea > -900; PutStar(Land.SunUp); var sc = _air?.Star(Land.SunUp) ?? new[] { 2.95f, 2.68f, 2.38f }; L.StarColour = new Color(sc[0], sc[1], sc[2]); L.StarWide = 0.0062f; if (Airless) { L.Haze = new Vector4(2e-8f, 1f / 400, 0, 0); L.Mist = new Vector4(0, 1, 0, 0); L.Cover = 0; var g = new Vector3(Land.GlobeX * Mathf.Cos(Land.GlobeUp), Mathf.Sin(Land.GlobeUp), Land.GlobeZ * Mathf.Cos(Land.GlobeUp)).Normalized(); Globe = new Vector4(g.X, g.Y, g.Z, Land.GlobeWide); GlobeTurn = new Basis(new Vector3(0.35f, 1, -0.2f).Normalized(), 2.4f + 0.7f * (seed % 5)); }
        // every map is packed on another thread, and goes up to the card in a frame of its own
        async Task Put(string slot, Func<ImageTexture> make) { Piece = slot; ImageTexture t = null!; await Task.Run(() => t = make()); _slice.Restart(); L.Set(slot, t); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        await Put("map_h", () => LandLook.One(Land.H, Relief.M, Relief.M)); await Put("map_f", () => LandLook.One(Land.F, Relief.FM, Relief.FM)); await Put("map_n", () => LandLook.Raw(n1, Relief.M, Relief.M, Image.Format.Rgh, true)); await Put("map_fn", () => LandLook.Raw(n2, Relief.FM, Relief.FM, Image.Format.Rgh, true)); await Put("map_c", () => LandLook.Raw(Land.Cover, Relief.CN, Relief.CN, Image.Format.Rgba8));
        await Put("shade_near", () => LandLook.Two(shN, open, Relief.CN, Relief.CN)); await Put("shade_far", () => LandLook.One(shF, Relief.FM, Relief.FM)); await Put("sky_lut", () => LandLook.Colours(_sky, LandAir.W, LandAir.H)); L.Set("noise4", LandLook.Pic<Texture2D>("noise4.png")); await Put("map_shore", () => flow != null ? LandLook.Two(shore, flow, Relief.CN, Relief.CN) : LandLook.One(shore, Relief.CN, Relief.CN)); _slice.Restart(); Say_("pictures up");
        var wind = new Vector2(-0.45f * Mathf.Sign(Land.SunX), -0.89f).Normalized(); L.WindWay = wind; await Task.Run(() => { _plan = new LandDress(Land, seed) { WindX = wind.X, WindZ = wind.Y }; if (kind == WorldKind.Ice) _plan.Ice(); else if (kind == WorldKind.Ember) _plan.Ember(); else _plan.Coast(); }); Say_($"{_plan.All.Count} things placed");
        await Load(); Say_("models read"); Piece = "light"; Light(); await Beat(); Piece = "ground"; Ground(span); await Beat(); Piece = "sea"; if (L.HasSea && !Burning) Sea(span); await Beat(); Piece = "pools"; Say_("light, ground and sea"); if (Burning) { Fire = new LandEmber { Name = "Fire", World = this }; AddChild(Fire); await Fire.Start(Beat); } else await Pools(); await Beat(); if (Airless) { Ice = new LandIce { Name = "Ice", World = this }; AddChild(Ice); await Ice.Start(Beat); } await Beat(); Say_("pools"); _dress = new LandDressing { Name = "Dressing" }; AddChild(_dress); await _dress.Build(_plan, L, Land, Beat); _dress.Solid_(_solidNow); Say_("dressed"); await Great(); await _dress.Later(Beat); Say_("great things"); Piece = "beasts"; Beasts(); await Beat(); Piece = "lamps"; Lamps = new LandLamps { Name = "Lamps", World = this }; AddChild(Lamps); await Lamps.Build(Beat); Say_($"{Lamps.Count} way lamps"); Piece = "carpet"; Carpet(); await Beat(); Say_("built"); if (_slow.Count > 0) Say_("slow pieces: " + string.Join(", ", _slow)); Ready_ = true; if (Visible) Step(0);
    }
    /// <summary>The world where night begins: its pools are molten, its sky is smoke.</summary>
    public bool Burning => Kind == WorldKind.Ember; public LandEmber? Fire { get; private set; }
    static readonly AirMix Smoke = new() { Star = new[] { 5.6f, 3.9f, 2.9f }, Gas = new[] { 1.0e-6f, 1.5e-6f, 3.6e-6f }, GasHeight = 9000, Haze = 2.4e-5f, HazeHeight = 1500, Forward = 0.70f, HazeTint = new[] { 1f, 0.44f, 0.22f }, Layer = new[] { 0.1e-6f, 3.2e-6f, 1.6e-6f }, LayerAt = 16000, LayerWide = 12000, Radius = 9_900_000, Top = 58_000, Ground = new[] { 0.035f, 0.024f, 0.02f } };
    /// <summary>No air at all: a black sky, hard light, and no weather but what the ground does.</summary>
    public bool Airless => Kind == WorldKind.Ice; public LandIce? Ice { get; private set; } /// <summary>The world that hangs in the sky: way to it, and half its width in radians.</summary>
    public Vector4 Globe { get; private set; } public Basis GlobeTurn { get; private set; } = Basis.Identity; /// <summary>How far the ground has been roused, 0 to 1; and how far the star has gone down since he landed.</summary>
    public float Worry { get; set; } public float Sunk { get; set; } float _starUp = -1, _duskAt, _dusk = -1000;
    void PutStar(float up) { _starUp = up; Look.Star = new Vector3(Land.SunX * Mathf.Cos(up), Mathf.Sin(up), Land.SunZ * Mathf.Cos(up)).Normalized(); if (Sun != null) Sun.Basis = Basis.LookingAt(-Look.Star, Vector3.Up); }
    /// <summary>How high above this place the shadow of the hills reaches, in metres; below zero when the star shines on it.</summary>
    public float DuskAt(Vector3 p)
    {
        float tan = Mathf.Tan(_starUp), best = -1000, b = Land.Height(p.X, p.Z); var way = new Vector2(Land.SunX, Land.SunZ).Normalized(); for (float t = 6; t < 7000; t *= 1.055f) { float x = p.X + way.X * t, z = p.Z + way.Y * t; if (Mathf.Abs(x) > 8100 || Mathf.Abs(z) > 8100) break; best = Mathf.Max(best, Land.Height(x, z) - t * tan - b); } return best;
    }
    /// <summary>The choir wakes, 0 to 1.</summary>
    public void Sing(float k) => _dress?.Sing(k);
    readonly System.Diagnostics.Stopwatch _slice = new(); public double Worst { get; private set; } readonly List<string> _slow = new(); /// <summary>What is being built just now: for finding out what stops the picture.</summary>
    public static string Piece = "";
    /// <summary>Let a frame go by when this one has had its share of the work.</summary>
    async Task Beat() { double ms = _slice.Elapsed.TotalMilliseconds; Worst = Math.Max(Worst, ms); if (ms > 40) _slow.Add($"{Piece} {ms:0}"); if (ms < Slice) return; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); _slice.Restart(); }
    /// <summary>Work something out on another thread; that time does not count against the picture.</summary>
    public async Task<T> Aside<T>(Func<T> f) { var r = await Task.Run(f); _slice.Restart(); return r; } public void Fresh_() => _slice.Restart();
    /// <summary>Milliseconds of building in one frame: small while he can see something move.</summary>
    public double Slice { get; set; } = 6;
    string[] Files => Airless ? new[] { "ice", "floe", "finds", "shells", "fronds" } : Burning ? new[] { "ice", "shards", "grotto", "bells", "finds", "shells", "fronds" } : new[] { "arch", "stacks", "grotto", "boulders", "sails", "fronds", "hair", "shelves", "bells", "shells", "columns", "walls", "finds" };
    /// <summary>Read the models and pictures on other threads, and only then touch them.</summary>
    async Task Load()
    {
        var want = Files.Select(f => $"res://assets/models/land/{f}.glb").Concat(new[] { "living_a.jpg", "living_n.jpg", "waves_d.jpg", "waves_s.jpg", "cloud3.jpg", "web.png", "puff.png", "crack.png", "crack_e.png", "arcs.png", "scorch.png" }.Select(f => "res://assets/textures/land/" + f)).Where(p => ResourceLoader.Exists(p)).ToList(); if (Airless) { want.RemoveAll(p => p.Contains("living_") || p.Contains("waves_") || p.EndsWith("web.png")); want.AddRange(new[] { "res://assets/textures/land/ice_a.jpg", "res://assets/textures/land/ice_n.jpg", "res://assets/textures/land/swimmer.png", "res://assets/textures/space/living.jpg", "res://assets/textures/space/living_clouds.jpg", "res://assets/textures/space/living_data.jpg", "res://assets/textures/space/band_far.jpg", "res://assets/textures/space/detail.jpg" }.Where(p => ResourceLoader.Exists(p))); } if (Burning) { want.RemoveAll(p => p.Contains("living_") || p.Contains("waves_")); want.AddRange(new[] { "res://assets/textures/land/ember_a.jpg", "res://assets/textures/land/ember_n.jpg" }.Where(p => ResourceLoader.Exists(p))); } foreach (var p in want) ResourceLoader.LoadThreadedRequest(p, "", true); _slice.Restart();
        foreach (var p in want) { Piece = p.GetFile(); while (ResourceLoader.LoadThreadedGetStatus(p) == ResourceLoader.ThreadLoadStatus.InProgress) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); _slice.Restart(); } if (ResourceLoader.LoadThreadedGet(p) is { } r) _hold.Add(r); await Beat(); }
    }
    readonly List<Resource> _hold = new();

    static Half[] Normals(float[] h, int w, float cell)
    {
        var o = new Half[w * w * 2]; Parallel.For(0, w, j => { for (int i = 0; i < w; i++) { int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, w - 1), c = Math.Max(j - 1, 0), d = Math.Min(j + 1, w - 1); float x = (h[j * w + b] - h[j * w + a]) / ((b - a) * cell), z = (h[d * w + i] - h[c * w + i]) / ((d - c) * cell), l = MathF.Sqrt(1 + x * x + z * z); o[(j * w + i) * 2] = (Half)(-x / l); o[(j * w + i) * 2 + 1] = (Half)(-z / l); } }); return o;
    }
    float[] _shore = []; /// <summary>Metres to the water's edge, seawards positive, as far as 64 either way.</summary>
    public float ShoreAt(float x, float z) { if (_shore.Length == 0 || Land.Sea < -900) return -64; int i = Math.Clamp((int)(x + Relief.Wing), 0, Relief.CN - 1), j = Math.Clamp((int)(z + Relief.Wing), 0, Relief.CN - 1); return _shore[j * Relief.CN + i] * 64; }
    /// <summary>Metres from every place to the edge of the sea, out to 64: the sea counts up, the land down. Divided by 64.</summary>
    static float[] Shore(Relief r, float[]? level = null)
    {
        const int W = Relief.CN; var d = new float[W * W]; var inn = new bool[W * W]; const float big = 1e4f; for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) { int q = (j * 2 + 1) * Relief.M + i * 2 + 1; inn[j * W + i] = r.H[q] < r.Sea || r.Fire && r.Water[q] > -900; }
        for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) { int o = j * W + i; bool e = i > 0 && inn[o - 1] != inn[o] || j > 0 && inn[o - W] != inn[o] || i < W - 1 && inn[o + 1] != inn[o] || j < W - 1 && inn[o + W] != inn[o]; d[o] = e ? 0.5f : big; }
        const float S = 1.4142f; for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) { int o = j * W + i; if (i > 0) d[o] = Math.Min(d[o], d[o - 1] + 1); if (j > 0) { d[o] = Math.Min(d[o], d[o - W] + 1); if (i > 0) d[o] = Math.Min(d[o], d[o - W - 1] + S); if (i < W - 1) d[o] = Math.Min(d[o], d[o - W + 1] + S); } }
        for (int j = W - 1; j >= 0; j--) for (int i = W - 1; i >= 0; i--) { int o = j * W + i; if (i < W - 1) d[o] = Math.Min(d[o], d[o + 1] + 1); if (j < W - 1) { d[o] = Math.Min(d[o], d[o + W] + 1); if (i > 0) d[o] = Math.Min(d[o], d[o + W - 1] + S); if (i < W - 1) d[o] = Math.Min(d[o], d[o + W + 1] + S); } }
        if (level != null)      // and how high the running rock stands that is nearest: carried outwards from its edge
        {
            for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) level[j * W + i] = inn[j * W + i] ? r.Water[(j * 2 + 1) * Relief.M + i * 2 + 1] : -999; var near = new float[W * W]; for (int o = 0; o < W * W; o++) near[o] = inn[o] ? 0 : big; void Try(int o, int p, float s) { if (near[p] + s < near[o]) { near[o] = near[p] + s; level[o] = level[p]; } }
            for (int j = 0; j < W; j++) for (int i = 0; i < W; i++) { int o = j * W + i; if (i > 0) Try(o, o - 1, 1); if (j > 0) { Try(o, o - W, 1); if (i > 0) Try(o, o - W - 1, S); if (i < W - 1) Try(o, o - W + 1, S); } } for (int j = W - 1; j >= 0; j--) for (int i = W - 1; i >= 0; i--) { int o = j * W + i; if (i < W - 1) Try(o, o + 1, 1); if (j < W - 1) { Try(o, o + W, 1); if (i > 0) Try(o, o + W - 1, S); if (i < W - 1) Try(o, o + W + 1, S); } }
        }
        for (int o = 0; o < W * W; o++) d[o] = Math.Clamp(inn[o] ? d[o] : -d[o], -64, 64) / 64; var b = new float[W * W]; Parallel.For(0, W, j => { for (int i = 0; i < W; i++) { float s = 0; int n = 0; for (int q = -2; q <= 2; q++) for (int p = -2; p <= 2; p++) { int x = i + p, y = j + q; if (x < 0 || y < 0 || x >= W || y >= W) continue; s += d[y * W + x]; n++; } b[j * W + i] = s / n; } }); return b;
    }

    void Light()
    {
        var L = Look; float e = Mathf.Max(L.StarColour.R, Mathf.Max(L.StarColour.G, L.StarColour.B)); Sun = new DirectionalLight3D { Name = "Star", LightColor = new Color(L.StarColour.R / e, L.StarColour.G / e, L.StarColour.B / e).LinearToSrgb(), LightEnergy = e, ShadowEnabled = true, LightAngularDistance = 0.6f, ShadowBias = 0.05f, ShadowNormalBias = 1.4f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 190, DirectionalShadowSplit1 = 0.055f, DirectionalShadowSplit2 = 0.16f, DirectionalShadowSplit3 = 0.42f, DirectionalShadowBlendSplits = true, DirectionalShadowFadeStart = 0.85f, LightVolumetricFogEnergy = 1f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly };
        _sunE = e; AddChild(Sun); Sun.Basis = Basis.LookingAt(-L.Star, Vector3.Up);
        if (Airless) { Void(); return; }
        _skyMat = L.Make("sky"); if (LandLook.Pic<Texture3D>("cloud3.jpg") is { } c3) _skyMat.SetShaderParameter(Nm.Of("cloud3"), c3); if (ResourceLoader.Exists("res://assets/textures/space/ice.jpg")) _skyMat.SetShaderParameter(Nm.Of("moon_map"), Keep.Load<Texture2D>("res://assets/textures/space/ice.jpg"));
        float side = Mathf.Sign(L.Star.X) == 0 ? 1 : Mathf.Sign(L.Star.X); var moon = new Vector3(-0.40f * side, 0.50f, 0.80f).Normalized(); _skyMat.SetShaderParameter(Nm.Of("moon_at"), new Vector4(moon.X, moon.Y, moon.Z, 0.036f)); _skyMat.SetShaderParameter(Nm.Of("moon_turn"), new Basis(new Vector3(0.3f, 1, 0.1f).Normalized(), 1.9f)); _skyMat.SetShaderParameter(Nm.Of("moon_col"), new Vector3(1.5f, 1.35f, 1.2f)); _skyMat.SetShaderParameter(Nm.Of("star_disc"), new Vector3(L.StarColour.R, L.StarColour.G, L.StarColour.B) * 42f); if (Burning) { L.StarWide = 0.030f; Sun.LightAngularDistance = 1.4f; _skyMat.SetShaderParameter(Nm.Of("star_disc"), new Vector3(8.4f, 2.7f, 0.50f)); _skyMat.SetShaderParameter(Nm.Of("star_limb"), 1f); _skyMat.SetShaderParameter(Nm.Of("cloud_steps"), 60); _skyMat.SetShaderParameter(Nm.Of("cloud_soft"), 1f); _skyMat.SetShaderParameter(Nm.Of("front_fall"), 0.16f); _skyMat.SetShaderParameter(Nm.Of("stars"), new Vector4(1.1f, 0, 0, 0)); _skyMat.SetShaderParameter(Nm.Of("moon_at"), new Vector4(0, -1, 0, 0.001f)); _skyMat.SetShaderParameter(Nm.Of("front_tint"), new Vector3(1.0f, 0.60f, 0.38f)); _skyMat.SetShaderParameter(Nm.Of("front_fire"), new Vector3(0.85f, 0.20f, 0.03f)); _skyMat.SetShaderParameter(Nm.Of("cloud_tint"), new Vector3(0.52f, 0.42f, 0.42f)); L.Cover = 0.30f; L.Haze = new Vector4(7.5e-5f, 1f / 1100, 0, 0); }
        Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _skyMat, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 1f, AmbientLightEnergy = 1.40f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.0f * Gfx.Brightness, GlowEnabled = true, GlowIntensity = 0.45f, GlowBloom = 0.02f, GlowHdrThreshold = 1.3f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen, SsaoEnabled = true, SsaoRadius = 1.4f, SsaoIntensity = 2.2f, SsaoPower = 1.5f, SsaoLightAffect = 0.1f, SsilEnabled = false,
            VolumetricFogEnabled = false, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.0002f, FogSkyAffect = 0, FogLightColor = new Color(0.6f, 0.5f, 0.4f), AdjustmentEnabled = true, AdjustmentContrast = 1.05f, AdjustmentSaturation = 1.08f,
        };
    }

    /// <summary>The sky without air: stars, the star, and the ocean world over the ice.</summary>
    void Void()
    {
        var L = Look; _skyMat = L.Make("void"); var m = _skyMat; const string S = "res://assets/textures/space/"; void T(string slot, string file) { foreach (var e in new[] { ".jpg", ".png" }) if (ResourceLoader.Exists(S + file + e)) { m.SetShaderParameter(slot, Keep.Load<Texture2D>(S + file + e)); return; } GD.PushWarning($"[land] no picture {file}"); }
        T("band_far", "band_far"); T("living_map", "living"); T("living_data", "living_data"); T("living_clouds", "living_clouds"); T("detail_tile", "detail"); float far = 1 / Mathf.Sin(Globe.W); m.SetShaderParameter(Nm.Of("globe_at"), new Vector4(Globe.X * far, Globe.Y * far, Globe.Z * far, 1)); m.SetShaderParameter(Nm.Of("globe_turn"), GlobeTurn); m.SetShaderParameter(Nm.Of("light_col"), new Vector3(L.StarColour.R, L.StarColour.G, L.StarColour.B) * Mathf.Pi); m.SetShaderParameter(Nm.Of("far_sky"), new Basis(new Vector3(0.2f, 0.4f, 1).Normalized(), 1.1f)); m.SetShaderParameter(Nm.Of("star_smear"), 0f);
        float s = Mathf.Sign(Land.SunX) == 0 ? 1 : Mathf.Sign(Land.SunX), g = Mathf.Atan2(Land.GlobeX, Land.GlobeZ); m.SetShaderParameter(Nm.Of("plumes"), new[] { new Vector4(g + 0.95f * s, 0.105f, 0.055f, 0.9f), new Vector4(g + 1.35f * s, 0.055f, 0.028f, 0.7f), new Vector4(g - 0.75f * s, 0.075f, 0.040f, 0.55f), new Vector4(g + 2.7f * s, 0.085f, 0.05f, 0.8f), new Vector4(g - 1.7f * s, 0.05f, 0.03f, 0.7f) }); m.SetShaderParameter(Nm.Of("level"), Land.Near(0, 0));
        Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _skyMat, ProcessMode = Sky.ProcessModeEnum.Quality, RadianceSize = Sky.RadianceSizeEnum.Size128 }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, AmbientLightSkyContribution = 1f, AmbientLightEnergy = 1.9f, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.1f * Gfx.Brightness, GlowEnabled = true, GlowIntensity = 0.5f, GlowBloom = 0.02f, GlowHdrThreshold = 1.4f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen, SsaoEnabled = true, SsaoRadius = 1.3f, SsaoIntensity = 1.6f, SsaoPower = 1.4f, SsaoLightAffect = 0.05f, SsilEnabled = false, VolumetricFogEnabled = false, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Exponential, FogDensity = 0.0000001f, FogSkyAffect = 0, FogLightColor = new Color(0.02f, 0.03f, 0.04f), AdjustmentEnabled = true, AdjustmentContrast = 1.06f, AdjustmentSaturation = 1.06f,
        };
    }

    /// <summary>By how many metres the shaders push the far land about (land_height.gdshaderinc). LandSpan leaves room for it.</summary>
    const float Warp = 18;
    /// <summary>Review only: push it about by so much instead, on the ground and in the sea.</summary>
    public void Bend(float ground, float sea) { _groundMat?.SetShaderParameter(Nm.Of("land_warp"), ground); _seaMat?.SetShaderParameter(Nm.Of("land_warp"), sea); }
    void Ground(LandSpan span)
    {
        if (Burning) { var gm = Look.Make("ember"); LandGlassSkin.Give(gm); if (Land.Marks.Find(m => m.What == "fire") is { } burn) gm.SetShaderParameter(Nm.Of("cone"), new Vector4(burn.X, burn.Z, burn.Y, burn.Size)); if (Land.Paths.Find(t => t.Name == "crossing") is { } cr) { var (cx, _, cz) = cr.At(cr.Length * 0.5f); gm.SetShaderParameter(Nm.Of("lid"), new Vector4(cx, cz, 17, 0)); } _groundMat = gm; _ground = new LandField { Name = "Ground", Skin = gm, Whole = 16384, Smallest = 4, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (a - 0.3f, b + 0.3f, true); } }; AddChild(_ground); return; }
        if (Airless) { var ic = Look.Make("ice"); LandIceSkin.Give(ic, this); if (Land.Marks.Find(m => m.What == "vent") is { } vt) ic.SetShaderParameter(Nm.Of("breath"), new Vector4(vt.X, vt.Z, 30, 1)); _groundMat = ic; _ground = new LandField { Name = "Ground", Skin = ic, Whole = 16384, Smallest = 4, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (a - 0.3f, b + 0.3f, true); } }; AddChild(_ground); return; }
        var m = Look.Make("ground"); m.SetShaderParameter(Nm.Of("land_warp"), Warp); m.SetShaderParameter(Nm.Of("tex_a"), LandLook.Pic<Texture2DArray>("living_a.jpg") as Texture ?? LandLook.Pic<CompressedTexture2DArray>("living_a.jpg")!); m.SetShaderParameter(Nm.Of("tex_n"), LandLook.Pic<Texture2DArray>("living_n.jpg") as Texture ?? LandLook.Pic<CompressedTexture2DArray>("living_n.jpg")!);
        m.SetShaderParameter(Nm.Of("tile"), new float[] { 4f, 6f, 1.8f, 2.4f, 2.6f, 1.8f, 2.2f }); m.SetShaderParameter(Nm.Of("high"), new float[] { 0.227f, 0.489f, 0.103f, 0.022f, 0.059f, 0.073f, 0.136f }); m.SetShaderParameter(Nm.Of("rough_of"), new float[] { 0.80f, 0.82f, 0.62f, 0.86f, 0.95f, 0.85f, 0.5f });
        _groundMat = m; _ground = new LandField { Name = "Ground", Skin = m, Whole = 16384, Smallest = 4, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (a - 0.3f, b + 0.3f, true); } }; AddChild(_ground);
    }
    void Sea(LandSpan span)
    {
        var m = Look.Make("sea"); m.SetShaderParameter(Nm.Of("land_warp"), Warp); m.SetShaderParameter(Nm.Of("wave_d"), LandLook.Pic<CompressedTexture2DArray>("waves_d.jpg")!); m.SetShaderParameter(Nm.Of("wave_s"), LandLook.Pic<CompressedTexture2DArray>("waves_s.jpg")!); m.SetShaderParameter(Nm.Of("wave_k"), new Vector4(3.161f, 3.797f, 0.9f, 64)); _seaMat = m;
        _sea = new LandField { Name = "Sea", Skin = m, Whole = 16384, Smallest = 16, Shadows = false, Span = (x, z, s) => { var (a, b) = span.At(x, z, s); return (Land.Sea - 4, Land.Sea + 4, a < Land.Sea + Land.Tide + 1.2f); } }; AddChild(_sea);
    }
    /// <summary>Review: draw everything but these, joined with +: ground, sea, dress, carpet, shadow, ssao, glow, sky, far. Empty for everything.</summary>
    public void Without(string what)
    {
        var w = what.Split('+'); bool No(string n) => w.Contains(n); _ground.Visible = !No("ground"); if (_sea != null) _sea.Visible = !No("sea"); _dress.Visible = !No("dress"); _carpet.Visible = !No("carpet"); _carpet.Show_(!No("carpet")); _noCarpet = No("carpet"); Sun.ShadowEnabled = !No("shadow"); Env.SsaoEnabled = !No("ssao"); Env.GlowEnabled = !No("glow"); _skyMat.SetShaderParameter(Nm.Of("cloud_steps"), No("sky") ? 0 : 36); Sun.DirectionalShadowMode = No("split") ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Parallel4Splits; _dress.CastNone(No("dressshadow")); _ground.Cast(!No("groundshadow")); _carpet.Cast(!No("carpetshadow"));
    }
    bool _noCarpet; ShaderMaterial _seaMat = null!; public void Debug(int k) { if (k >= 10) _groundMat.SetShaderParameter(Nm.Of("dbg"), k - 10); else _seaMat.SetShaderParameter(Nm.Of("dbg"), k); } ShaderMaterial _groundMat = null!;

    /// <summary>The surfaces of the pools and the brook.</summary>
    static (Vector3[] V, Vector2[] Uv, Vector2[] U2, int[] Ix) Surface(Relief Land)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var u2 = new List<Vector2>(); var ix = new List<int>(); int M = Relief.M; float c = Relief.Cell, w = Relief.Wing;
        for (int j = 1; j < M - 1; j++) for (int i = 1; i < M - 1; i++) { float y = Land.Water[j * M + i]; if (y < -900) continue; float x = i * c - w, z = j * c - w, h = c / 2; int k = v.Count; v.Add(new(x - h, y, z - h)); v.Add(new(x + h, y, z - h)); v.Add(new(x + h, y, z + h)); v.Add(new(x - h, y, z + h)); for (int q = 0; q < 4; q++) { uv.Add(new(v[k + q].X, v[k + q].Z)); u2.Add(Vector2.Zero); } ix.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        if (Land.Stream is { } s) { int k0 = v.Count; const int A = 5; for (int i = 0; i < s.Count; i++) { int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, s.Count - 1); var d = new Vector2(s.X[b] - s.X[a], s.Z[b] - s.Z[a]).Normalized(); float drop = (s.Y[a] - s.Y[b]) / Mathf.Max(0.5f, s.S[b] - s.S[a]); for (int q = 0; q < A; q++) { float t = (q / (A - 1f) - 0.5f) * 5.2f; v.Add(new Vector3(s.X[i] - d.Y * t, s.Y[i], s.Z[i] + d.X * t)); uv.Add(new(s.S[i], t)); u2.Add(new(Mathf.Clamp(0.25f + drop * 3f, 0.2f, 2f), 0)); } if (i > 0) for (int q = 0; q < A - 1; q++) { int o = k0 + (i - 1) * A + q; ix.AddRange(new[] { o, o + 1, o + A, o + 1, o + A + 1, o + A }); } } }
        return (v.ToArray(), uv.ToArray(), u2.ToArray(), ix.ToArray());
    }
    async Task Pools()
    {
        var g = await Aside(() => Surface(Land)); if (g.V.Length == 0) return; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = g.V; arr[(int)Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Up, g.V.Length).ToArray(); arr[(int)Mesh.ArrayType.TexUV] = g.Uv; arr[(int)Mesh.ArrayType.TexUV2] = g.U2; arr[(int)Mesh.ArrayType.Index] = g.Ix; var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        AddChild(new MeshInstance3D { Name = "Pools", Mesh = mesh, MaterialOverride = Look.Make("pool"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>The landmarks: the arch and its bells, the stacks, the hollow, the old shells.</summary>
    async Task Great()
    {
        var hang = new Dictionary<string, List<Vector3>>(); const string hp = "res://assets/models/land/hang.json"; if (Godot.FileAccess.FileExists(hp)) { using var j = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(hp)); foreach (var e in j.RootElement.EnumerateObject()) hang[e.Name] = e.Value.EnumerateArray().Select(a => new Vector3((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble())).ToList(); }
        if (Airless) { foreach (var m in Land.Marks) if (m.What == "floe") _dress.Great("floe", "floe", new Transform3D(new Basis(Vector3.Up, m.Yaw) * Basis.FromScale(Vector3.One * m.Size), new Vector3(m.X, m.Y, m.Z)), 1f, true, "iceslab"); await Beat(); return; } ShaderMaterial husk = Burning ? Look.Make("glassblock") : Look.Make("husk"), bell = Look.Make("bell"); _bell = bell; var bells = new List<Transform3D>(); var g = new Rng(Rng.Mix(Seed, "bells"));
        foreach (var m in Land.Marks)
        {
            await Beat(); Piece = m.What; var t = new Transform3D(new Basis(Vector3.Up, m.Yaw) * Basis.FromScale(Vector3.One * m.Size), new Vector3(m.X, m.Y, m.Z));
            switch (m.What)
            {
                case "arch": _dress.Great("arch", "arch", t, 1.6f); Hang("arch", t, 0.55f, 1.9f); break; case "stack": _dress.Great("stacks", "stack_" + m.Seed, t, 1.5f, false); break; case "den": _dress.Great("grotto", "grotto", t, 1.1f, true, Burning ? "glass_tunnel" : null); Hang("grotto", t, 0.35f, 1.15f); break;
                case "shell": if (LandKit.Get("shells", "great_shell") is { } sh) AddChild(new MeshInstance3D { Mesh = sh, Transform = t, MaterialOverride = husk }); break;
            }
        }
        void Hang(string k, Transform3D t, float lo, float hi) { if (hang.TryGetValue(k, out var l)) foreach (var p in l) bells.Add(new Transform3D(new Basis(Vector3.Up, (float)g.Range(0, 6.28)) * Basis.FromScale(Vector3.One * (float)(lo + (hi - lo) * Math.Pow(g.Unit(), 2.2))), t * p + new Vector3(0, 0.12f, 0))); }
        if (LandKit.Get("bells", "bell_1") is { } b1) foreach (var q in bells.GroupBy(b => ((int)MathF.Floor(b.Origin.X / 24), (int)MathF.Floor(b.Origin.Z / 24)))) { var l = q.ToList(); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = b1, InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) mm.SetInstanceTransform(i, l[i]); AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = bell }); }
        await Beat();
    }
    ShaderMaterial? _bell;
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
        _carpet = new LandCarpet { Name = "Carpet" }; AddChild(_carpet); _carpet.Start(Land); var n = new LandNoise(Seed + 99); var R = Land; if (Airless) { Broken(n); return; } if (Burning) { Splinters(n); return; } ShaderMaterial Hair(float near, float far) { var m = Look.Make("hair"); m.SetShaderParameter(Nm.Of("far_out"), far); m.SetShaderParameter(Nm.Of("near_in"), near); return m; } Mesh H(string k) => LandKit.Get("hair", k)!; Mesh B(string k) => LandKit.Get("boulders", k)!;
        float Living(float x, float z) { if (R.Pool(x, z) != null) return 0; var (gx, gz) = R.Grade(x, z, 0.8f); float s = gx * gx + gz * gz; if (s > 0.8f) return 0; float l = R.Covered(0, x, z) + 0.35f * n.At(x / 3.1f, z / 3.1f) + 0.15f * n.At(x / 0.9f, z / 0.9f); return Mathf.Clamp((l - 0.34f) / 0.4f, 0, 1) * (1 - 0.6f * s); }
        float Grow(float x, float z, float a, float b, float lo, float hi, float thin) { float l = Living(x, z); if (a > l * thin + (l > 0 ? 0.06f : 0)) return 0; float d = MathF.Sqrt(x * x + z * z); float t = 0.55f + 0.75f * (n.At(x / 13, z / 13) * 0.5f + 0.5f); return Mathf.Lerp(lo, hi, b * l) * t * Mathf.Clamp((d - 4) / 7, 0.25f, 1); }
        _carpet.Add(new() { Name = "hair", Takes = new[] { H("hair_1"), H("hair_2"), H("hair_3"), H("hair_4") }, Skin = Hair(0, 17), Square = 6, Far = 17, Gap = 0.36f, Shadow = true, Salt = 1, Grow = (x, z, a, b) => Grow(x, z, a, b, 0.55f, 1.35f, 1.1f) });
        _carpet.Add(new() { Name = "hair_mid", Takes = new[] { H("hair_far_1"), H("hair_far_2") }, Skin = Hair(14, 46), Square = 12, Near = 14, Far = 46, Gap = 0.46f, Salt = 2, Grow = (x, z, a, b) => Grow(x, z, a, b, 0.8f, 1.5f, 1.0f) });
        _carpet.Add(new() { Name = "hair_far", Takes = new[] { H("hair_far_1"), H("hair_far_2") }, Skin = Hair(40, 115), Square = 24, Near = 40, Far = 115, Gap = 0.95f, Salt = 3, Grow = (x, z, a, b) => Grow(x, z, a, b, 1.5f, 2.6f, 0.9f) });
        { var cup = Look.Make("cups"); cup.SetShaderParameter(Nm.Of("far_out"), 26f); _carpet.Add(new() { Name = "cups", Takes = new[] { H("cups_1"), H("cups_2"), H("cups_3") }, Skin = cup, Square = 8, Far = 26, Gap = 0.8f, Salt = 7, Shadow = true, Lean = 0.5f, Grow = (x, z, a, b) => { if (R.Pool(x, z) != null) return 0; float k = 0.10f + 0.5f * R.Covered(1, x, z) + 0.7f * Relief.Ease(0.12f, 0.5f, n.At(x / 7 + 13, z / 7)); if (R.Covered(2, x, z) > 0.3f && R.Covered(3, x, z) < 0.6f || R.Near(x, z) < R.Sea + R.Tide + 0.6f) return 0; return a < k * 0.42f * Relief.Ease(3, 8, MathF.Sqrt(x * x + z * z)) ? 0.6f + 1.2f * b * b : 0; } }); }
        var reed = Look.Make("hair"); reed.SetShaderParameter(Nm.Of("far_out"), 90f); _carpet.Add(new() { Name = "reed", Takes = new[] { H("reed_1"), H("reed_2") }, Skin = reed, Square = 16, Far = 90, Gap = 0.9f, Salt = 4, Shadow = true, Grow = (x, z, a, b) => { float w = R.Covered(1, x, z), l = Living(x, z); float k = w * l * Relief.Ease(-0.1f, 0.4f, n.At(x / 11 + 40, z / 11)); return a < k * 0.9f ? 0.6f + 0.9f * b : 0; } });
        var stone = _dress.Skin("rock_small", 260); ShaderMaterial Pebble(float far) { var m = Look.Make("rock"); LandDressing.Stone(m); m.SetShaderParameter(Nm.Of("beds"), 0f); m.SetShaderParameter(Nm.Of("size"), 0.16f); m.SetShaderParameter(Nm.Of("far_out"), far); m.SetShaderParameter(Nm.Of("alive"), 0f); return m; }
        float Loose(float x, float z) { if (R.Pool(x, z) != null) return 0.05f; return 0.10f + 0.5f * R.Covered(3, x, z) + 0.75f * Relief.Ease(0.05f, 0.45f, n.At(x / 9 + 80, z / 9)) * (0.3f + 0.7f * Mathf.Max(R.Covered(2, x, z), 1 - R.Covered(0, x, z))); }
        _carpet.Add(new() { Name = "pebble", Takes = new[] { B("pebble_1"), B("pebble_2"), B("pebble_3") }, Skin = Pebble(24), Square = 8, Far = 24, Gap = 0.55f, Lift = 0.15f, Salt = 5, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) ? 0.018f + 0.055f * b * b : 0 });
        _carpet.Add(new() { Name = "small", Takes = new[] { B("small_1"), B("small_2"), B("small_3"), B("small_4") }, Skin = Pebble(95), Square = 24, Far = 95, Gap = 1.9f, Lift = 0.10f, Salt = 6, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) * 0.8f ? 0.06f + 0.22f * b * b * b : 0 });
    }
    /// <summary>Splinters of black glass, thick where the ground is clinker.</summary>
    void Splinters(LandNoise n)
    {
        var R = Land; Mesh B(string k) => LandKit.Get("ice", k)!; ShaderMaterial Skin(float far, float size) { var m = Look.Make("glassblock"); LandGlassSkin.Give(m); m.SetShaderParameter(Nm.Of("size"), size); m.SetShaderParameter(Nm.Of("glassy"), 0.85f); m.SetShaderParameter(Nm.Of("dust"), 0.4f); m.SetShaderParameter(Nm.Of("thin"), 0.16f); m.SetShaderParameter(Nm.Of("far_out"), far); return m; } float Loose(float x, float z) => R.Pool(x, z) != null ? 0 : 0.05f + 0.6f * R.Covered(3, x, z) + 0.6f * Relief.Ease(0.10f, 0.5f, n.At(x / 9 + 80, z / 9)) * (1 - 0.7f * R.Covered(2, x, z));
        _carpet.Add(new() { Name = "splinter", Takes = new[] { B("pebble_1"), B("pebble_2"), B("pebble_3") }, Skin = Skin(24, 0.06f), Square = 8, Far = 24, Gap = 0.50f, Lift = 0.10f, Salt = 5, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) ? 0.018f + 0.058f * b * b : 0 });
        _carpet.Add(new() { Name = "small", Takes = new[] { B("small_1"), B("small_2"), B("small_3"), B("small_4") }, Skin = Skin(95, 0.14f), Square = 24, Far = 95, Gap = 1.8f, Lift = 0.06f, Salt = 6, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) * 0.8f ? 0.06f + 0.22f * b * b * b : 0 });
    }
    /// <summary>Splinters and small pieces of ice, thick where it broke.</summary>
    void Broken(LandNoise n)
    {
        var R = Land; Mesh B(string k) => LandKit.Get("ice", k)!; ShaderMaterial Skin(float far, float size) { var m = Look.Make("iceblock"); LandIceSkin.Give(m, this); m.SetShaderParameter(Nm.Of("size"), size); m.SetShaderParameter(Nm.Of("glassy"), 0.62f); m.SetShaderParameter(Nm.Of("rime"), 0.45f); m.SetShaderParameter(Nm.Of("far_out"), far); return m; } var win = R.Marks.Find(m => m.What == "window"); var vent = R.Marks.Find(m => m.What == "vent");
        float Loose(float x, float z) { if (R.Pool(x, z) != null || win != null && (x - win.X) * (x - win.X) + (z - win.Z) * (z - win.Z) < 22 * 22) return 0; float v = vent == null ? 0 : Relief.Ease(46, 14, MathF.Sqrt((x - vent.X) * (x - vent.X) + (z - vent.Z) * (z - vent.Z))); return 0.05f + 0.55f * R.Covered(3, x, z) + 0.5f * v + 0.6f * Relief.Ease(0.10f, 0.5f, n.At(x / 9 + 80, z / 9)) * (1 - 0.7f * R.Covered(1, x, z)); }
        _carpet.Add(new() { Name = "splinter", Takes = new[] { B("pebble_1"), B("pebble_2"), B("pebble_3") }, Skin = Skin(24, 0.05f), Square = 8, Far = 24, Gap = 0.50f, Lift = 0.10f, Salt = 5, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) ? 0.018f + 0.060f * b * b : 0 });
        _carpet.Add(new() { Name = "small", Takes = new[] { B("small_1"), B("small_2"), B("small_3"), B("small_4") }, Skin = Skin(95, 0.12f), Square = 24, Far = 95, Gap = 1.8f, Lift = 0.06f, Salt = 6, Shadow = true, Grow = (x, z, a, b) => a < Loose(x, z) * 0.8f ? 0.06f + 0.24f * b * b * b : 0 });
    }
    /// <summary>True while small things near the eye are still being laid out.</summary>
    /// <summary>A loose stone of this world, and its skin.</summary>
    public (Mesh, Material)? Stone(int i) { bool rock = !Airless && !Burning; return LandKit.Get(rock ? "boulders" : "ice", $"small_{1 + i % 4}") is { } m ? (m, _dress.Skin(rock ? "rock_small" : "ice_small")) : null; }
    public bool Laying => _carpet.Busy;

    /// <summary>One frame of this world, seen from the current camera.</summary>
    public void Step(float d)
    {
        if (!Ready_) return; var cam = GetViewport().GetCamera3D(); if (cam == null) return; var L = Look; if (Airless) Night(); else Weather(); L.Clock += d; L.Blown += d * (2.5f + 9f * L.Wind); L.CloudAt += L.WindWay * d * 0.00055f; L.Sea = SeaNow; var e = cam.GlobalPosition; L.Eye = e; L.EyeUp = Mathf.Max(0.2f, e.Y - Mathf.Max(Land.Height(e.X, e.Z), L.HasSea ? L.Sea : -1000)); L.Push(); _ground.Look(e, L.EyeUp); _sea?.Look(e, L.EyeUp); _carpet.Show_(L.EyeUp < 140 && !_noCarpet); _carpet.Look(e, Hasten); _dress.Look(e); if (Ice != null) Ice.Step(d, e, L.HasFeet > 0 ? L.Feet : e, L.HasFeet > 0); Fire?.Step(d, e, L.HasFeet > 0 ? L.Feet : e, L.HasFeet > 0); _bell?.SetShaderParameter(Nm.Of("night"), Mathf.Lerp(0.30f, 1f, L.Storm));
    }
    /// <summary>The clock he can see on the ice: the star goes down, the shadow of the far ridges runs in over the plain, and what is left is the light of the great world.</summary>
    void Night()
    {
        var L = Look; float up = Mathf.Lerp(Land.SunUp, 0.022f, Relief.Clamp01(Sunk)); if (Mathf.Abs(up - _starUp) > 0.0003f) PutStar(up); if ((_duskAt -= 1) < 0) { _duskAt = 20; _dusk = DuskAt(L.Eye); } _night = Mathf.MoveToward(_night, Relief.Clamp01((_dusk + 0.5f) / 3), 0.003f); Env.TonemapExposure = Gain * 1.1f * Gfx.Brightness * (1 + 0.95f * _night) * (1 - 0.35f * L.Dark); Env.AmbientLightEnergy = 1.9f - 0.45f * Relief.Clamp01(Sunk); Sun.LightEnergy = _sunE; Sun.Visible = up > 0.004f; Gloom = _night; if (cam_ is { } c && c.IsInsideTree()) { float px = 2 * Mathf.Tan(Mathf.DegToRad(c.Fov) / 2) / Math.Max(1, GetViewport().GetVisibleRect().Size.Y); if (Mathf.Abs(px - _px) > _px * 0.04f) { _px = px; _skyMat.SetShaderParameter(Nm.Of("px"), px); } }
    }
    float _open; /// <summary>A machine's eye turns itself up in the dark; his own is 1.</summary>
    public float Gain = 1; float _night, _px = 0.0001f; Camera3D? cam_ => GetViewport().GetCamera3D();
    /// <summary>What the storm does to light, sea and air. The front stands on the horizon long before it is over him: its height is the clock he can see.</summary>
    void Weather()
    {
        var L = Look; float s = L.Storm, k = Mathf.Max(s, L.Dark); Env.AmbientLightEnergy = 1.40f * (1 - 0.36f * k) + 0.35f * L.Flash; Env.AmbientLightSkyContribution = 1 - 0.55f * k; Env.AmbientLightColor = new Color(0.25f, 0.285f, 0.32f); Env.TonemapExposure = Gfx.Brightness * (1 + 0.55f * k); L.Swell = 0.6f + 0.85f * s; Sun.LightEnergy = _sunE * (1 - 0.76f * k); Env.FogDensity = 0.00012f * (1 + 9 * L.Murk); var h = L.StarColour; Env.FogLightColor = (Burning ? new Color(0.20f, 0.105f, 0.10f) : new Color(0.55f, 0.50f, 0.46f)) * (1 - 0.6f * k); if (Burning) { Env.AmbientLightColor = new Color(0.30f, 0.19f, 0.13f); Env.AmbientLightEnergy = 2.7f * (1 - 0.25f * k); Env.TonemapExposure = Gfx.Brightness * (1.15f + 0.45f * k); float hid = Relief.Ease(0.12f, 1.05f, 1.75f * Mathf.Pow(Mathf.Clamp(Front, 0, 1), 1.5f)); L.StarShare = 1 - 0.93f * hid; // his eyes open up when he turns away from the light
            if (cam_ is { } eye && eye.IsInsideTree()) { var fw = -eye.GlobalBasis.Z; float away = 0.5f - 0.5f * new Vector2(fw.X, fw.Z).Normalized().Dot(new Vector2(L.Star.X, L.Star.Z).Normalized()); _open = Mathf.Lerp(_open, away, 1 - Mathf.Exp(-(float)GetProcessDeltaTime() * 1.6f)); } Env.TonemapExposure *= Gain * (1 + 0.80f * Relief.Ease(0.12f, 0.85f, _open) * (1 - 0.5f * hid));
             Sun.LightEnergy = _sunE * (1 - 0.76f * k) * L.StarShare; Gloom = Mathf.Max(0.45f + 0.35f * _open, Mathf.Max(hid, k)); } else Gloom = k;
        float az = Mathf.Atan2(L.Star.X, L.Star.Z) + 0.35f * Mathf.Sign(L.Star.X); float rise = Kind == WorldKind.Living ? Mathf.Pow(Mathf.Clamp(Front, 0, 1), 1.7f) : Burning ? Mathf.Pow(Mathf.Clamp(Front, 0, 1), 1.5f) : 0; L.Front = new Vector4(az, 1.75f * rise, 1.1f + 1.6f * rise, s); 
    }
    /// <summary>How dark it is where he stands, 0 day to 1 night. His helmet lamp goes by it.</summary>
    public float Gloom { get; private set; }
    /// <summary>How near the storm has come, 0 below the horizon to 1 over his head.</summary>
    public float Front { get; set; } float _sunE;
    public override void _Process(double delta) => Step((float)delta);
}
