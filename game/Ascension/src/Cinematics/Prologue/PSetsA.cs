using Godot;
using static Ascension.PKit;

namespace Ascension;

/// <summary>Earth from orbit, alive or dry: the angle, the light and the slow turn of Praj's first prologue. One full screen card.</summary>
internal sealed partial class ProEarthSet : ProFilmSet
{
    ShaderMaterial _m = null!;
    public override void Build()
    {
        Env = PKit.Env(Colors.Black, 0, 1.0f); Env.TonemapMode = Godot.Environment.ToneMapper.Linear; Env.GlowEnabled = Env.VolumetricFogEnabled = Env.SsaoEnabled = Env.SsilEnabled = Env.FogEnabled = false;
        ProLook = new(V(1, 1, 1), V(1, 1, 1), V(1, 1, 1), 1f, 1f, 1f, 0.026f, 0.10f, 0.10f, 0f, 0f, 0.0005f);
        _m = Shade("planet"); foreach (var n in new[] { ("surface", "earth_surface.jpg"), ("clouds", "earth_clouds.jpg"), ("height", "earth_height.png"), ("bath", "earth_bath.png") }) _m.SetShaderParameter(n.Item1, Texture(n.Item2));
        var q = Put(this, new QuadMesh { Size = Vector2.One }, Transform3D.Identity, _m, false); q.CustomAabb = new Aabb(-V(9e3f, 9e3f, 9e3f), V(18e3f, 18e3f, 18e3f)); q.IgnoreOcclusionCulling = true;
    }
    /// <summary>s counts from the first frame of the shot, so both Earths begin at the same longitude. A tenth of a degree a second, and nothing else moves.</summary>
    public void At(float s, bool dry) { _m.SetShaderParameter(Nm.Of("desert"), dry ? 1f : 0f); _m.SetShaderParameter(Nm.Of("spin"), s * 0.1f); }
}

/// <summary>The remembered room: a tall window at dusk, a curtain that will not keep still, two people against the light.</summary>
internal sealed partial class ProRoomSet : ProFilmSet
{
    public ProLead He = null!, Her = null!; public MeshInstance3D Veil = null!, Left = null!, Right = null!; ShaderMaterial _veil = null!, _steam = null!; DirectionalLight3D _sun = null!; AreaLight3D _pane = null!, _fill = null!; public MeshInstance3D Flare = null!; Node3D _tea = null!, _chair = null!, _plant = null!;
    static readonly Vector3 SunDir = new(-0.040f, 0.062f, -1f);
    public override void Build()
    {
        Env = PKit.Env(L(1f, 0.62f, 0.38f), 0.020f, 1.0f); Haze(Env, 0.017f, 12f, L(1f, 0.80f, 0.58f), 0.55f); Mist(Env, L(0.92f, 0.36f, 0.11f), 0.62f, 0.00105f); Env.VolumetricFogSkyAffect = 0.6f; Env.SsaoRadius = 0.5f;
        ProLook = new(V(1.04f, 0.97f, 0.90f), V(1.03f, 0.99f, 0.92f), V(1.05f, 1.0f, 0.90f), 1.04f, 1.22f, 1f, 0.050f, 0.70f, 0.60f, 0.001f, 0, 0.0018f);
        Sky(("low", L(1f, 0.40f, 0.10f)), ("mid", L(0.80f, 0.27f, 0.12f)), ("top", L(0.17f, 0.10f, 0.13f)), ("sun_dir", SunDir), ("sun_color", L(1f, 0.60f, 0.24f)), ("energy", 0.72f), ("sun_size", 0.026f), ("sun_energy", 7f), ("clouds", 0.7f));
        _sun = Sun(this, V(-0.42f, 0.24f, -1f), L(1f, 0.56f, 0.24f), 4.2f, 30, 0.13f); _sun.LightAngularDistance = 1.0f;
        // the window itself is the big soft lamp of this room; a pale wall gives a little back
        _pane = new AreaLight3D { AreaSize = new Vector2(3.0f, 3.3f), AreaRange = 11, LightColor = L(1f, 0.60f, 0.32f), LightEnergy = 5.5f, LightVolumetricFogEnergy = 0.10f, ShadowEnabled = true, ShadowBlur = 2f, Transform = new Transform3D(Basis.LookingAt(V(0, -0.10f, 1f), Vector3.Up), V(0, 1.95f, 0.02f)) }; AddChild(_pane);
        _fill = new AreaLight3D { AreaSize = new Vector2(3.4f, 2.4f), AreaRange = 12, LightColor = L(0.80f, 0.74f, 0.86f), LightEnergy = 0.55f, LightVolumetricFogEnergy = 0, LightSpecular = 0.3f, Transform = new Transform3D(Basis.LookingAt(V(0.62f, -0.10f, -0.8f), Vector3.Up), V(-3.4f, 1.9f, 5.2f)) }; AddChild(_fill);
        Put(this, "room", "main", Transform3D.Identity); Ground(Shade("floor_tiles", ("base", L(0.050f, 0.027f, 0.015f)), ("tile", 0.13f), ("gloss", 0.22f), ("vents", 0f)), 16, 16, V(0, 0, 7.8f));
        var pl = Mat("plaster"); foreach (int s in new[] { -1, 1 }) Put(this, new PlaneMesh { Size = new Vector2(12, 5) }, new Transform3D(new Basis(Vector3.Forward, s * Mathf.Pi / 2) * new Basis(Vector3.Up, 0), V(s * 4.1f, 2.2f, 5.5f)), pl); Put(this, new PlaneMesh { Size = new Vector2(12, 12), FlipFaces = true }, At(V(0, 4.3f, 5.8f)), pl);
        var tw = new List<Transform3D>[6]; for (int i = 0; i < 6; i++) tw[i] = new();
        for (int i = 0; i < 170; i++) { float z = -Rf(230, 1900), x = Rf(-1, 1) * (70 + -z * 0.60f); if (Mathf.Abs(x / -z + 0.040f) < 0.040f) x += -z * 0.09f * (x < 0 ? -1 : 1); tw[i % 6].Add(At(V(x, -74 + Rf(-16, 8), z), R.RandiRange(0, 3) * 90 + Rf(-8, 8), 0, 0, Rf(0.75f, 1.35f))); }
        var city = Shade("tower", ("base", L(0.030f, 0.020f, 0.018f)), ("warm", L(1f, 0.62f, 0.28f)), ("energy", 3.4f), ("lit", 0.24f), ("bay", 2.4f)); for (int i = 0; i < 6; i++) { var m = Part("towers", $"tw_{i}"); m.SurfaceSetMaterial(0, city); Many(this, m, tw[i], null, null, false); }
        MeshInstance3D Sheer(float x, float y, float w, float z, float folds, float wind, float seed, float cover) { var q = Put(this, new QuadMesh { Size = Vector2.One, SubdivideWidth = 150, SubdivideDepth = 46 }, new Transform3D(Basis.Identity.Scaled(V(w, 3.62f, 1)), V(x, y, z)), Shade("curtain", ("folds", folds), ("wind", wind), ("seed", seed), ("cover", cover), ("glow", 0.55f)), false); q.ExtraCullMargin = 2; return q; }
        Left = Sheer(-1.72f, 1.84f, 1.15f, 0.24f, 8, 0.35f, 0.31f, 0.86f); Right = Sheer(1.74f, 1.84f, 1.10f, 0.24f, 8, 0.45f, 0.77f, 0.86f); Veil = Sheer(0.42f, 1.84f, 1.75f, 0.36f, 6, 1.0f, 0.12f, 0.40f); _veil = (ShaderMaterial)Veil.MaterialOverride; Left.CastShadow = Right.CastShadow = GeometryInstance3D.ShadowCastingSetting.On; foreach (var q in new[] { Left, Right, Veil }) q.Layers = 2; _pane.LightCullMask = _fill.LightCullMask = ~2u;
        _tea = new Node3D { Position = V(0.92f, 0.78f, 1.35f) }; AddChild(_tea); Put(_tea, "tea", "main", At(V(0, 0.0065f, 0))); Put(_tea, "tea", "liquid", At(V(0, 0.0065f, 0)), null, false); Put(_tea, "tea", "table", Transform3D.Identity);
        _steam = Shade("puffs", ("rise", V(0.004f, 0.24f, 0)), ("drift", V(0.030f, 0, 0.004f)), ("spread0", 0.012f), ("spread1", 0.030f), ("size0", 0.013f), ("size1", 0.055f), ("speed", 0.20f), ("curl", 0.018f), ("lit", L(1f, 0.72f, 0.42f)), ("dark", L(0.30f, 0.15f, 0.07f)), ("light_dir", V(-0.2f, 0.3f, -1f)), ("opacity", 0.16f), ("energy", 0.85f), ("soft", 0.01f));
        Cards(_tea, 60, V(0, 0.09f, 0), _steam, new Aabb(V(-1, -1, -1), V(2, 2, 2)), i => new Color(i / 60f, Rf(0, 1), 0, Rf(0.7f, 1.3f)));
        _chair = Put(this, "chair", "main", At(V(-1.62f, 0, 1.55f), 118)); _plant = Put(this, "plant", "main", At(V(1.92f, 0, 0.72f), 40)); Put(this, "chair", "main", At(V(1.62f, 0, 1.75f), -128));
        var dust = Shade("motes", ("box", V(5, 3.2f, 4.5f)), ("flow", V(0.02f, 0.012f, 0.015f)), ("wander", 0.12f), ("size", 0.0026f), ("tint", L(1f, 0.62f, 0.30f)), ("energy", 1.2f), ("flicker", 0.5f)); Cards(this, 260, V(0, 1.6f, 2.3f), dust, new Aabb(V(-4, -3, -4), V(8, 6, 8)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), Rf(0.4f, 1.6f)));
        He = new ProLead("lead_he", ("cloth", L(0.055f, 0.062f, 0.080f)), ("legs", L(0.040f, 0.036f, 0.034f)), ("skin", L(0.27f, 0.155f, 0.105f)), ("knit", 0f), ("fuzz", 0.12f)); AddChild(He);
        Her = new ProLead("lead_she", ("cloth", L(0.36f, 0.29f, 0.215f)), ("legs", L(0.075f, 0.062f, 0.055f)), ("skin", L(0.33f, 0.20f, 0.145f)), ("knit", 1f), ("fuzz", 0.30f)); AddChild(Her); He.Hair.SetShaderParameter(Nm.Of("tint"), L(0.030f, 0.019f, 0.013f)); Her.Hair.SetShaderParameter(Nm.Of("tint"), L(0.075f, 0.042f, 0.025f)); Her.Hair.SetShaderParameter(Nm.Of("wind"), 0.5f);
        Flare = Shine(this, V(-0.62f, 2.10f, -11), 3.0f, L(1f, 0.55f, 0.20f), 0.45f, 20, 0.12f);
    }
    public override void Tick(double t) => _sun.LightEnergy = 4.2f * (0.96f + 0.04f * Mathf.Sin((float)t * 1.1f));
    /// <summary>The two of them in one recorded scene, he on the left and she on the right as we see it from the room.</summary>
    public void Both(string scene, double s, Vector3 at, float yaw = 0, string he = "", string she = "") { He.Visible = Her.Visible = true; He.Transform = Her.Transform = At(at, yaw); He.Play(scene + "_he", s, he); Her.Play(scene + "_she", s, she); }
    /// <summary>One of them alone.</summary>
    public void Only(ProLead who, string clip, double s, Vector3 at, float yaw, string more = "", float k = 1) { He.Visible = who == He; Her.Visible = who == Her; who.Transform = At(at, yaw); who.Play(clip, s, more, k); }
    /// <summary>Both, each with a movement and a place of their own.</summary>
    public void Apart(string he, double hs, Vector3 hAt, float hYaw, string she, double ss, Vector3 sAt, float sYaw) { He.Visible = Her.Visible = true; He.Transform = At(hAt, hYaw); He.Play(he, hs); Her.Transform = At(sAt, sYaw); Her.Play(she, ss); }
    public void Nobody() => He.Visible = Her.Visible = false;
    /// <summary>What else is in the picture. veil: where the loose curtain hangs (x, z, width), or nothing.</summary>
    public void Dress(Vector3? veil = null, bool tea = false, bool chair = false, bool plant = false, float wind = 1, float cover = 0.4f, float glow = 0.55f) { Veil.Visible = veil != null; if (veil is { } v) Veil.Transform = new Transform3D(Basis.Identity.Scaled(V(v.Z, 3.62f, 1)), V(v.X, 1.84f, v.Y)); _tea.Visible = tea; _chair.Visible = chair; _plant.Visible = plant; _veil.SetShaderParameter(Nm.Of("wind"), wind); _veil.SetShaderParameter(Nm.Of("cover"), cover); _veil.SetShaderParameter(Nm.Of("glow"), glow); }
    /// <summary>How much of the light comes back from the room, for shots from the dark side.</summary>
    public void Light(float window = 1, float back = 1) { _pane.LightEnergy = 5.5f * window; _fill.LightEnergy = 0.55f * back; }
}

/// <summary>The announcement: one white figure in front of more light than anybody can look at.</summary>
internal sealed partial class ProStageSet : ProFilmSet
{
    public ProLead Her = null!; MeshInstance3D _face = null!; AreaLight3D _key = null!; readonly List<(MeshInstance3D card, Vector3 at)> _pops = new(); readonly OmniLight3D[] _omni = new OmniLight3D[5]; ShaderMaterial _lamps = null!; readonly List<ShaderMaterial> _glass = new(); SpotLight3D _back = null!, _front = null!; readonly List<SpotLight3D> _side = new(); Node3D _lensRow = null!, _desk = null!, _pit = null!; public ShaderMaterial Wall = null!;
    static readonly double[] Beats = { 35.48, 35.66, 36.20, 36.48, 36.68, 37.2, 37.34, 37.48, 37.56, 38.33, 38.64, 38.96, 39.22, 39.56, 39.78, 40.38, 40.51, 41.01, 41.48, 41.72, 42.04, 42.76, 43.57, 44.32, 44.51, 45.44, 45.82, 46.12, 46.68, 47.6, 47.96, 48.7, 49.48, 50.14, 50.22, 50.8, 51.34, 52.77, 53.22, 53.38, 54.1, 54.53, 54.72, 55.04, 55.5, 55.9 };
    public override void Build()
    {
        Env = PKit.Env(L(0.5f, 0.62f, 0.85f), 0.02f, 1.0f); Haze(Env, 0.0125f, 34, L(0.86f, 0.92f, 1f), 0.40f); Env.SsrEnabled = true; Env.SsrMaxSteps = 48;
        ProLook = new(V(0.86f, 0.98f, 1.14f), V(0.97f, 1f, 1.04f), V(1f, 1f, 1.0f), 0.80f, 1.36f, 1f, 0.055f, 0.40f, 0.45f, 0f, 0.55f, 0.0024f);
        Ground(Shade("floor_tiles", ("base", L(0.018f, 0.019f, 0.022f)), ("tile", 1.8f), ("gloss", 0.09f), ("vents", 0f)), 90, 70, V(0, 0, 10));
        var plat = new CylinderMesh { TopRadius = 6.2f, BottomRadius = 6.3f, Height = 0.86f, RadialSegments = 96, Rings = 1 }; Put(this, plat, At(V(0, 0.43f, -3.2f)), Shade("floor_tiles", ("base", L(0.05f, 0.052f, 0.056f)), ("tile", 1.2f), ("gloss", 0.12f), ("vents", 0f))); foreach (var (r, y) in new[] { (6.27f, 0.80f), (6.30f, 0.12f) }) Put(this, new TorusMesh { InnerRadius = r, OuterRadius = r + 0.05f, Rings = 96, RingSegments = 8 }, At(V(0, y, -3.2f)), Shade("flat_glow", ("tint", L(0.85f, 0.93f, 1f)), ("energy", y > 0.5f ? 5f : 1.4f)), false);
        var bl = new List<Transform3D>(); for (int y = 0; y < 7; y++) for (int x = -9; x <= 9; x++) { float a = x * 0.068f; bl.Add(new Transform3D(new Basis(Vector3.Up, -a), V(Mathf.Sin(a) * 12.5f, 1.35f + y * 0.86f, 3.2f - Mathf.Cos(a) * 12.5f))); } Many(this, Part("blinder"), bl); _lamps = Shade("lamps", ("tint", L(0.93f, 0.97f, 1f)), ("energy", 6.5f), ("vary", 0.62f)); Many(this, Part("blinder", "lamp"), bl, null, _lamps, false);
        _back = Spot(this, V(0, 3.4f, -8.6f), V(0, 1.5f, 9f), L(0.88f, 0.94f, 1f), 11, 40, 36, true, 1.0f, 0, 0.7f); foreach (int s in new[] { -1, 1 }) { _side.Add(Spot(this, V(s * 5.5f, 5.8f, -8f), V(-s * 1.2f, 1.2f, 3f), L(0.80f, 0.90f, 1f), 7, 32, 22, s < 0, 1.1f)); _side.Add(Spot(this, V(s * 7f, 6.6f, -2f), V(0, 1.6f, -1.6f), L(0.9f, 0.95f, 1f), 5, 14, 16, false, 0.8f)); }
        var tr = new List<Transform3D>(); for (int i = -3; i <= 3; i++) { tr.Add(At(V(i * 3, 7.6f, -4))); tr.Add(At(V(i * 3, 8.2f, 3))); tr.Add(At(V(-9.6f, 7.8f, i * 3), 90)); tr.Add(At(V(9.6f, 7.8f, i * 3), 90)); } Many(this, Part("truss"), tr); var hung = new List<Transform3D>(); for (int i = -5; i <= 5; i++) hung.Add(At(V(i * 1.7f, 7.0f, -4), 0, -24)); Many(this, Part("blinder"), hung); Many(this, Part("blinder", "lamp"), hung, null, _lamps, false);
        Her = new ProLead("she_white", ("cloth", L(0.60f, 0.62f, 0.66f)), ("legs", L(0.50f, 0.52f, 0.56f)), ("skin", L(0.46f, 0.31f, 0.24f)), ("knit", 0f), ("fuzz", 0.10f)); AddChild(Her); Her.Hair.SetShaderParameter(Nm.Of("tint"), L(0.10f, 0.055f, 0.032f)); Her.Hair.SetShaderParameter(Nm.Of("through"), L(1f, 0.86f, 0.70f)); Her.Hair.SetShaderParameter(Nm.Of("wind"), 0.2f);
        _face = Shine(this, Vector3.Zero, 0.40f, L(1f, 0.98f, 0.94f), 0, 3.2f, 0.0f);
        _key = new AreaLight3D { AreaSize = new Vector2(2.2f, 1.6f), AreaRange = 9, LightColor = L(0.86f, 0.93f, 1f), LightEnergy = 0, LightVolumetricFogEnergy = 0, Transform = new Transform3D(Basis.LookingAt(V(0.80f, -0.38f, -0.72f), Vector3.Up), V(-2.9f, 3.35f, 0.9f)) }; AddChild(_key);
        _desk = new Node3D { Position = V(0, 0.86f, -1.05f) }; AddChild(_desk); Put(_desk, "lectern", "main", Transform3D.Identity);
        for (int i = 0; i < 11; i++) { float x = (i - 5) * 0.082f + Rf(-0.012f, 0.012f); bool big = i % 3 == 1; Put(_desk, "mic", big ? "big" : "main", At(V(x, 1.158f, 0.10f + Rf(-0.04f, 0.04f)), 180 + Rf(-22, 22) + (big ? 0 : x * -60), big ? 24 : 0, 0, (big ? 0.80f : Rf(0.72f, 0.86f)))); }
        // the press: rows of people behind their cameras
        _pit = new Node3D(); AddChild(_pit); var who = new[] { "p_coat", "p_puff", "p_fem", "p_hood" }; var lists = new[] { new List<Transform3D>(), new(), new(), new() }; var clip = new[] { new List<string>(), new(), new(), new() }; var cams = new List<Transform3D>();
        for (int r = 0; r < 5; r++) for (int i = -9; i <= 9; i++)
            {
                float x = i * 0.74f + Rf(-0.14f, 0.14f) + (r % 2) * 0.37f, z = 4.9f + r * 0.98f + Rf(-0.15f, 0.15f) + x * x * 0.012f; int k = R.RandiRange(0, 3); string c = r == 0 ? "press_c" : R.Randf() < 0.13f && Mathf.Abs(x) > 1.4f ? "press_b" : "press_a"; float yaw = 180 + Mathf.RadToDeg(Mathf.Atan2(x, z + 1.5f)); lists[k].Add(At(V(x, 0, z), yaw)); clip[k].Add(c);
                var folk = ProPeople.Get(who[k]); var off = (folk.Where(c, "hand_L").Origin + folk.Where(c, "hand_R").Origin) * 0.5f + V(0, 0.045f, 0.075f); var b = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); var p = V(x, 0, z) + b * off; cams.Add(new Transform3D(b.Scaled(V(1.22f, 1.22f, 1.22f)), p)); if (_pops.Count < 34 && R.Randf() < 0.5f) _pops.Add((Shine(this, p + b * V(0, 0.15f, 0.08f), 0.85f, L(0.90f, 0.95f, 1f), 7, 40, 0.30f), p));
            }
        for (int k = 0; k < 4; k++) { int kk = k; Crowd(who[k], lists[k], i => (clip[kk][i], 0.9f), ("cloth", L(0.020f, 0.021f, 0.025f)), ("tint_vary", 0.5f)); } Many(this, Part("press_cam"), cams);
        var finder = Shade("finder", ("energy", 1.1f)); foreach (var (x, z, y) in new[] { (-3.6f, 3.4f, 158f), (4.3f, 3.0f, 208f), (-6.6f, 6.4f, 145f) }) { var tv = Put(this, "tv_cam", "main", At(V(x, 0, z), y)); for (int i = 0; i < tv.Mesh.GetSurfaceCount(); i++) if (tv.Mesh.SurfaceGetMaterial(i) == Mat("screenglow")) tv.SetSurfaceOverrideMaterial(i, finder); var b = new Basis(Vector3.Up, Mathf.DegToRad(y)); Crowd("p_hood", new[] { At(V(x, 0, z) + b * V(0.0f, 0, -1.34f), y) }, _ => ("press_a", 0.9f), ("cloth", L(0.02f, 0.02f, 0.024f))); }
        foreach (int q in new[] { -1, 1 }) Spot(this, V(q * 6.5f, 6.4f, 12f), V(q * 0.8f, 1.2f, 4.5f), L(0.70f, 0.82f, 1f), 3.0f, 16, 40, false, 0.4f); _front = Spot(this, V(-3.4f, 5.2f, 8.5f), V(0, 2.0f, -2.2f), L(0.90f, 0.95f, 1f), 0, 18, 17, true, 0.25f, 0, 0.6f);
        for (int i = 0; i < _omni.Length; i++) _omni[i] = Omni(this, Vector3.Zero, L(0.85f, 0.93f, 1f), 0, 9, false, 0.35f);
        // a rack of long lenses, for the inserts
        _lensRow = new Node3D { Position = V(0, 40, 0) }; AddChild(_lensRow); for (int i = 0; i < 7; i++) { float s = Rf(0.9f, 1.25f); var t = new Transform3D(Basis.FromEuler(new Vector3(-Mathf.Pi / 2 + Rf(-0.06f, 0.06f), 0, 0)).Rotated(Vector3.Up, Rf(-0.10f, 0.10f)).Scaled(Vector3.One * s), V((i - 3) * 0.165f, 0.015f * (i % 2) + (i % 3) * 0.02f, -0.16f * ((i * 3) % 4))); Put(_lensRow, "lens", "main", t); var g = Shade("lens", ("coat_a", i % 2 == 0 ? L(0.35f, 0.14f, 0.85f) : L(0.10f, 0.35f, 0.75f)), ("coat_b", i % 3 == 0 ? L(1f, 0.5f, 0.15f) : L(0.85f, 0.25f, 0.45f))); _glass.Add(g); Put(_lensRow, "lens", "glass", t, g, false); }
        for (int i = 0; i < 9; i++) Shine(_lensRow, V(Rf(-2.4f, 2.4f), Rf(-0.6f, 1.1f), -2.6f - Rf(0, 1.5f)), Rf(0.14f, 0.34f), i % 3 == 0 ? L(1f, 0.8f, 0.55f) : L(0.75f, 0.88f, 1f), 1.7f, 14); Spot(_lensRow, V(-1.1f, 1.3f, 0.9f), V(0, 0, 0.1f), L(0.8f, 0.9f, 1f), 2.4f, 5, 40, true); Spot(_lensRow, V(1.3f, 0.6f, -1.2f), V(0, 0, 0.1f), L(0.7f, 0.85f, 1f), 4.5f, 5, 50, false); 
        _pits = _lensRow.GetChildCount();
    }
    int _pits;
    /// <summary>How bright the bulbs are just now, from the sound's own list of shutter clicks.</summary>
    public static float Flash(double t) { float e = 0; foreach (var b in Beats) if (t >= b && t < b + 0.3) e = Mathf.Max(e, Mathf.Exp((float)(b - t) * 17)); return e; }
    float _wall = 1;
    /// <summary>The wall of lamps: full in the wide shots, low when she has to be the brightest thing in the frame.</summary>
    public void Lamps(float k) { _wall = k; _lamps.SetShaderParameter(Nm.Of("power"), k); _back.LightEnergy = 11 * Mathf.Lerp(0.45f, 1f, k); _back.LightVolumetricFogEnergy = Mathf.Lerp(0.45f, 1f, k); for (int i = 0; i < 4; i++) _side[i].LightEnergy = i % 2 == 0 ? 7 : 5; _back.ShadowEnabled = true; _side[0].ShadowEnabled = _front.ShadowEnabled = false; }
    /// <summary>Seen from behind: the wall is at our back and nearly out, one lamp from the side shows her, and the pit has its bulbs.</summary>
    public void Behind(float side = 1) { Lamps(0.12f); _back.LightEnergy = 0.55f; _back.LightVolumetricFogEnergy = 0.3f; _side[0].LightEnergy = 4.2f * side; _side[1].LightEnergy = 1.6f * side; _side[2].LightEnergy = 0.25f * side; _side[3].LightEnergy = 0.2f * side; _back.ShadowEnabled = false; _side[0].ShadowEnabled = true; }
    public Vector3 Eye; public float Storm;
    /// <summary>How far her face is lost in the light: 0 a face, 1 only light, 3 the light takes all of her.</summary>
    float _lost;
    public void Lost(float k, float beam = 1) { _lost = k; Her.Body.SetShaderParameter(Nm.Of("face_glow"), 0.55f * Mathf.Min(k, 1) + 2.8f * Mathf.Max(0, k - 1)); Her.Body.SetShaderParameter(Nm.Of("spirit"), Mathf.Clamp((k - 1) / 2, 0, 1)); Her.Hair.SetShaderParameter(Nm.Of("glow"), 0.9f * Mathf.Max(0, k - 1)); _back.LightVolumetricFogEnergy *= beam; }
    public override void Tick(double t)
    {
        double slot = 0.075; int n = (int)(t / slot); for (int i = 0; i < _pops.Count; i++) { float e = 0; for (int k = 0; k < 4; k++) { double q = (n - k) * slot; if (Hash((n - k) * 3.1 + i * 7.7) > 0.965f) e = Mathf.Max(e, Mathf.Exp((float)(q - t) * 15)); } foreach (var b in Beats) if (t >= b && t < b + 0.3 && Hash(b * 5.3 + i * 1.7) > 0.72f) e = Mathf.Max(e, Mathf.Exp((float)(b - t) * 15)); if (Storm > 0) for (int k = 0; k < 4; k++) { double q = (n - k) * slot; if (Hash((n - k) * 1.7 + i * 3.3) > 1 - 0.45f * Storm) e = Mathf.Max(e, (1 + Storm) * Mathf.Exp((float)(q - t) * 9)); } if (_pops[i].at.DistanceTo(Eye) < 3.2f) e = 0; _pops[i].card.Visible = e > 0.02f; _pops[i].card.SetInstanceShaderParameter(Nm.Of("level"), e); }
        for (int i = 0; i < _omni.Length; i++) { float e = 0; Vector3 at = Vector3.Zero; int m = 0; foreach (var b in Beats) { m++; if (m % _omni.Length == i && t >= b && t < b + 0.35) { e = Mathf.Exp((float)(b - t) * 13); at = _pops[(int)(Hash(b * 9.1) * _pops.Count) % _pops.Count].at; } } _omni[i].LightEnergy = e * 6; _omni[i].Position = at + V(0, 0.15f, -0.1f); _omni[i].Visible = e > 0.02f && at.DistanceTo(Eye) > 3.2f; }
        float f = Flash(t); foreach (var g in _glass) g.SetShaderParameter(Nm.Of("flash"), f);
    }
    /// <summary>Both hands on the near edge of the lectern.</summary>
    public void AtDesk(double s, float key = 1, string more = "") { Block(V(0, 0.86f, -1.60f), 0, "desk", s, true, key); float b = 0.004f * Mathf.Sin((float)s * 1.3f); Her.Lean("desk", s, RightHand * V(-1, 1, 1) + V(0, b, 0), RightHand + V(0, b * 0.6f, 0), V(0.10f, 0.25f, 0.96f), V(0, 1, -0.25f), more); }
    public static readonly Vector3 RightHand = new(-0.205f, 1.974f, -1.335f);
    /// <summary>key: how much light reaches her front.</summary>
    public void Block(Vector3 at, float yaw, string clip, double s, bool desk = true, float key = 1, string more = "", float k = 1) { Her.Transform = At(at, yaw); Her.Play(clip, s, more, k); _desk.Visible = desk; _key.LightEnergy = 1.5f * key; _key.ShadowEnabled = key > 2; _front.LightEnergy = 5.5f * key; var h = Her.Transform * Her.Joint("head", clip, s).Origin; _face.Position = h + V(0, 0.075f, 0.05f); ((ShaderMaterial)_face.MaterialOverride).SetShaderParameter(Nm.Of("energy"), 0.30f * Mathf.Min(_lost, 2.5f)); }
}
