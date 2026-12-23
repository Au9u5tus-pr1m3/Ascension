using Godot;

namespace Ascension;

/// <summary>Loads the prologue's models, gives them their surfaces and places them.</summary>
internal static class PKit
{
    const string Models = "res://assets/models/prologue/", Tex = "res://assets/textures/prologue/", Sh = "res://shaders/prologue/";
    static readonly Dictionary<string, Dictionary<string, Mesh>> Files = new();
    static readonly Dictionary<string, Material> Cache = new();
    static readonly List<ShaderMaterial> Clocked = new();

    public static Texture2D Noise => Keep.Load<Texture2D>(Tex + "noise.png")!;
    public static Texture2D Texture(string n) => Keep.Load<Texture2D>(Tex + n)!;

    public static void Reset() { Files.Clear(); Cache.Clear(); Clocked.Clear(); }

    /// <summary>Every material that moves reads the same clock as the edit.</summary>
    public static void Clock(double t) { foreach (var m in Clocked) m.SetShaderParameter(Nm.Of("clock"), (float)t); }

    public static ShaderMaterial Shade(string shader, params (string, Variant)[] p)
    {
        var s = Keep.Load<Shader>($"{Sh}{shader}.gdshader")!;
        var m = new ShaderMaterial { Shader = s };
        foreach (var u in s.GetShaderUniformList())
        {
            var n = u.AsGodotDictionary()["name"].AsString();
            if (n == "noise") m.SetShaderParameter(Nm.Of("noise"), Noise);
            if (n == "cracks") m.SetShaderParameter(Nm.Of("cracks"), Texture("cracks.png"));
            if (n == "clock") Clocked.Add(m);
        }
        foreach (var (k, v) in p) m.SetShaderParameter(k, v);
        return m;
    }

    static StandardMaterial3D Plain(float r, float g, float b, float rough, float metal = 0, float back = 0)
    {
        var m = new StandardMaterial3D { AlbedoColor = new Color(r, g, b).LinearToSrgb(), Roughness = rough, Metallic = metal };
        if (back > 0) { m.BacklightEnabled = true; m.Backlight = new Color(r, g, b) * back; }
        return m;
    }
    public static Color Lin(float r, float g, float b) => new Color(r, g, b).LinearToSrgb();
    static Material Glow(float r, float g, float b, float e) => Shade("flat_glow", ("tint", Lin(r, g, b)), ("energy", e));

    public static Material Mat(string name)
    {
        if (Cache.TryGetValue(name, out var hit)) return hit;
        Material m = name switch
        {
            "plaster" => Shade("concrete", ("base", Lin(0.20f, 0.155f, 0.115f)), ("board", 50f), ("runs", 0.15f), ("rough", 0.95f)),
            "wood" => Shade("metal_big", ("paint", Lin(0.055f, 0.030f, 0.017f)), ("rust", Lin(0.03f, 0.016f, 0.009f)), ("rusty", 0.25f), ("scale", 2.2f), ("rough", 0.42f), ("metal", 0f), ("runs", 0f)),
            "teaglass" => Shade("teaglass", ("bend", 0.10f)),
            "tealiquid" => Shade("tea"),
            "porcelain" => Plain(0.55f, 0.50f, 0.44f, 0.14f), "silver" => Plain(0.7f, 0.66f, 0.6f, 0.2f, 1),
            "terracotta" => Plain(0.13f, 0.06f, 0.035f, 0.8f), "stem" => Plain(0.02f, 0.022f, 0.012f, 0.7f), "leaf" => Plain(0.018f, 0.030f, 0.012f, 0.45f, 0, 3.0f),
            "foam" => Plain(0.012f, 0.012f, 0.014f, 0.95f), "umb" => Plain(0.012f, 0.013f, 0.016f, 0.28f, 0, 1.2f),
            "lensglass" => Shade("lens"), "carglass" => Plain(0.004f, 0.004f, 0.005f, 0.08f),
            "lamp" => Glow(1f, 0.96f, 0.90f, 14f), "lampface" => Glow(1f, 0.66f, 0.32f, 6f), "screenglow" => Glow(0.6f, 0.75f, 1f, 1.6f), "slit" => Glow(0.62f, 0.78f, 1f, 0.28f), "doorlight" => Glow(0.93f, 0.97f, 1f, 4.5f), "halo" => Glow(0.80f, 0.90f, 1f, 2.6f), "vitals" => Glow(0.55f, 0.75f, 1f, 1.2f),
            "sheet" => Plain(0.5f, 0.53f, 0.56f, 0.95f), "poly" => Shade("poly"), "paint" => Shade("metal_big", ("paint", Lin(0.030f, 0.030f, 0.034f)), ("rust", Lin(0.035f, 0.018f, 0.011f)), ("rusty", 0.75f), ("scale", 1.6f), ("rough", 0.35f), ("metal", 0.4f)),
            "concrete" => Shade("concrete"), "window" => Shade("window"), "facade" => Shade("tower"), "facade_rib" => Plain(0.035f, 0.034f, 0.036f, 0.7f),
            "perf" => Shade("perf"), "led" => Shade("led"), "cable_a" => Plain(0.020f, 0.032f, 0.050f, 0.5f), "cable_b" => Plain(0.13f, 0.065f, 0.018f, 0.5f),
            "clad" => Shade("metal_big", ("paint", Lin(0.30f, 0.29f, 0.275f)), ("rusty", 0.12f), ("scale", 0.05f), ("panel", 4f), ("rough", 0.5f)), "clad_rib" => Shade("metal_big", ("paint", Lin(0.20f, 0.19f, 0.18f)), ("rusty", 0.16f), ("scale", 0.08f)), "louver" => Plain(0.02f, 0.02f, 0.022f, 0.5f, 0.5f),
            "tower_shell" => Shade("concrete", ("base", Lin(0.27f, 0.25f, 0.23f)), ("scale", 0.12f), ("board", 0.5f), ("runs", 1f)), "lattice" => Plain(0.055f, 0.050f, 0.046f, 0.55f, 0.6f), "insul" => Plain(0.05f, 0.022f, 0.012f, 0.2f),
            "rock" => Shade("concrete", ("base", Lin(0.055f, 0.050f, 0.046f)), ("board", 90f), ("runs", 0.3f), ("wet", 0.9f), ("scale", 0.8f)), "rust" => Shade("metal_big", ("paint", Lin(0.09f, 0.05f, 0.032f)), ("rusty", 1f), ("scale", 0.55f), ("rough", 0.6f), ("metal", 0.5f)),
            "coral" => Shade("coral"), "fish" => Plain(0.05f, 0.07f, 0.08f, 0.3f, 0.4f), "hullrust" => Shade("metal_big", ("paint", Lin(0.055f, 0.075f, 0.085f)), ("low_paint", Lin(0.14f, 0.035f, 0.02f)), ("waterline", 2.3f), ("rusty", 0.72f), ("scale", 0.32f), ("panel", 2.4f), ("rough", 0.6f)), "shippaint" => Shade("metal_big", ("paint", Lin(0.42f, 0.38f, 0.32f)), ("rusty", 0.55f), ("scale", 0.45f), ("rough", 0.6f), ("metal", 0f)),
            "black" => Plain(0.002f, 0.002f, 0.002f, 0.3f), "body" or "cloth" or "skin" or "hair" or "person" => new StandardMaterial3D(),
            "ceramic" or "leather" => Mats.Get(name), _ => Mats.Get(name)
        };
        return Cache[name] = m;
    }

    public static Mesh Part(string file, string obj = "main")
    {
        if (!Files.TryGetValue(file, out var d))
        {
            d = new();
            if (Keep.Load<PackedScene>($"{Models}{file}.glb") is { } ps)
            {
                var root = ps.Instantiate(); Walk(root, d); root.QueueFree();
            }
            else GD.PushWarning($"[prologue] missing model {file}");
            Files[file] = d;
        }
        if (d.TryGetValue(obj, out var m)) return m;
        GD.PushWarning($"[prologue] {file} has no part '{obj}' (has {string.Join(", ", d.Keys)})");
        return new BoxMesh { Size = Vector3.One * 0.01f };
    }

    static void Walk(Node n, Dictionary<string, Mesh> d)
    {
        if (n is MeshInstance3D mi && mi.Mesh is { } m)
        {
            for (int i = 0; i < m.GetSurfaceCount(); i++)
            {
                var name = m.SurfaceGetMaterial(i)?.ResourceName ?? "";
                if (name == "" && m is ArrayMesh a) name = a.SurfaceGetName(i);
                m.SurfaceSetMaterial(i, Mat(name.Split('.')[0]));
            }
            d[n.Name.ToString()] = m;
        }
        foreach (var c in n.GetChildren()) Walk(c, d);
    }

    public static Transform3D At(Vector3 p, float yaw = 0, float pitch = 0, float roll = 0, float scale = 1)
        => new(Basis.FromEuler(new Vector3(Mathf.DegToRad(pitch), Mathf.DegToRad(yaw), Mathf.DegToRad(roll))).Scaled(Vector3.One * scale), p);

    public static MeshInstance3D Put(Node3D parent, Mesh mesh, Transform3D t, Material? over = null, bool shadow = true)
    {
        var mi = new MeshInstance3D { Mesh = mesh, Transform = t, MaterialOverride = over, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(mi); mi.SetInstanceShaderParameter(Nm.Of("heat"), 0f); mi.SetInstanceShaderParameter(Nm.Of("frost"), 0f); return mi;   // unset values read a neighbour's number
    }
    public static MeshInstance3D Put(Node3D parent, string file, string obj, Transform3D t, Material? over = null, bool shadow = true) => Put(parent, Part(file, obj), t, over, shadow);

    public static MultiMeshInstance3D Many(Node3D parent, Mesh mesh, IReadOnlyList<Transform3D> t, Func<int, Color>? custom = null, Material? over = null, bool shadow = true, float margin = 0)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = custom != null, Mesh = mesh, InstanceCount = t.Count };
        for (int i = 0; i < t.Count; i++) { mm.SetInstanceTransform(i, t[i]); if (custom != null) mm.SetInstanceCustomData(i, custom(i)); }
        var mi = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = over, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = margin };
        parent.AddChild(mi); return mi;
    }

    /// <summary>Like Many, but split into tiles: distant tiles use simpler meshes and tiles out of view cost nothing.</summary>
    public static void Field(Node3D parent, Mesh mesh, IReadOnlyList<Transform3D> t, float cell, Func<int, Color>? custom = null, Material? over = null, bool shadow = true, float margin = 0)
    {
        foreach (var g in Enumerable.Range(0, t.Count).GroupBy(i => (Mathf.FloorToInt(t[i].Origin.X / cell), Mathf.FloorToInt(t[i].Origin.Y / cell), Mathf.FloorToInt(t[i].Origin.Z / cell))))
        { var ix = g.ToArray(); Many(parent, mesh, ix.Select(i => t[i]).ToArray(), custom == null ? null : k => custom(ix[k]), over, shadow, margin); }
    }

    /// <summary>A cloud of cards moved by their shader.</summary>
    public static MultiMeshInstance3D Cards(Node3D parent, int n, Vector3 at, ShaderMaterial mat, Aabb box, Func<int, Color> custom)
    {
        var t = new Transform3D[n]; Array.Fill(t, Transform3D.Identity);
        var mi = Many(parent, new QuadMesh { Size = new Vector2(2, 2) }, t, custom, mat, false); mi.Position = at; mi.CustomAabb = box; return mi;
    }

    public static SpotLight3D Spot(Node3D p, Vector3 at, Vector3 to, Color c, float energy, float range, float angle, bool shadow = true, float fog = 1f, float size = 0f, float soft = 1f)
    {
        var l = new SpotLight3D { LightColor = c, LightEnergy = energy, SpotRange = range, SpotAngle = angle, SpotAttenuation = 1f, SpotAngleAttenuation = soft, ShadowEnabled = shadow, LightVolumetricFogEnergy = fog, LightSize = size, ShadowBias = 0.03f, ShadowNormalBias = 1.2f, ShadowBlur = 1.4f };
        l.Transform = new Transform3D(Basis.LookingAt((to - at).Normalized(), Mathf.Abs((to - at).Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up), at); p.AddChild(l); return l;
    }
    public static OmniLight3D Omni(Node3D p, Vector3 at, Color c, float energy, float range, bool shadow = false, float fog = 1f)
    { var l = new OmniLight3D { Position = at, LightColor = c, LightEnergy = energy, OmniRange = range, OmniAttenuation = 1.2f, ShadowEnabled = shadow, OmniShadowMode = OmniLight3D.ShadowMode.DualParaboloid, LightVolumetricFogEnergy = fog, ShadowBias = 0.04f }; p.AddChild(l); return l; }
    public static DirectionalLight3D Sun(Node3D p, Vector3 toSun, Color c, float energy, float far = 120f, float fog = 1f)
    {
        var l = new DirectionalLight3D { LightColor = c, LightEnergy = energy, ShadowEnabled = true, DirectionalShadowMaxDistance = far, LightVolumetricFogEnergy = fog, LightAngularDistance = 0.6f, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, ShadowBlur = 1.2f, DirectionalShadowBlendSplits = true, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly };
        l.Transform = new Transform3D(Basis.LookingAt(-toSun.Normalized(), Vector3.Up), Vector3.Zero); p.AddChild(l); return l;
    }
    public static MeshInstance3D Shine(Node3D p, Vector3 at, float size, Color c, float energy, float core = 26, float streak = 0)
    { var m = Put(p, new QuadMesh { Size = new Vector2(2, 2) }, new Transform3D(Basis.Identity.Scaled(Vector3.One * size), at), Shade("shine", ("tint", c), ("energy", energy), ("core", core), ("streak", streak)), false); m.ExtraCullMargin = size * 2; return m; }

    public static Godot.Environment Env(Color ambient, float amount, float exposure = 1f)
    {
        var e = Gfx.Interior();
        e.AmbientLightColor = ambient; e.AmbientLightEnergy = amount; e.TonemapExposure = exposure; e.AdjustmentEnabled = false;
        e.GlowIntensity = 0.42f; e.GlowStrength = 1.0f; e.GlowBloom = 0.015f; e.GlowHdrThreshold = 1.0f; e.VolumetricFogSkyAffect = 1f; e.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen;
        e.SetGlowLevel(0, 0.2f); e.SetGlowLevel(1, 0.6f); e.SetGlowLevel(2, 1f); e.SetGlowLevel(3, 1f); e.SetGlowLevel(4, 1f); e.SetGlowLevel(5, 0.8f); e.SetGlowLevel(6, 0.5f);
        e.SsrEnabled = false; e.SsilEnabled = false; e.VolumetricFogTemporalReprojectionEnabled = true;
        return e;
    }
    public static void Haze(Godot.Environment e, float density, float length, Color albedo, float aniso = 0.45f, float ambient = 0f, Color? emission = null, float emit = 0f)
    { e.VolumetricFogEnabled = Gfx.Quality != Gfx.Level.Low; e.VolumetricFogDensity = density; e.VolumetricFogLength = length; e.VolumetricFogAlbedo = albedo; e.VolumetricFogAnisotropy = aniso; e.VolumetricFogAmbientInject = ambient; e.VolumetricFogDetailSpread = 2f; if (emission is { } c) { e.VolumetricFogEmission = c; e.VolumetricFogEmissionEnergy = emit; } }
    public static void Mist(Godot.Environment e, Color c, float energy, float density, float sky = 0f, float sun = 0f)
    { e.FogEnabled = true; e.FogMode = Godot.Environment.FogModeEnum.Exponential; e.FogLightColor = c; e.FogLightEnergy = energy; e.FogDensity = density; e.FogSkyAffect = sky; e.FogSunScatter = sun; }
}
