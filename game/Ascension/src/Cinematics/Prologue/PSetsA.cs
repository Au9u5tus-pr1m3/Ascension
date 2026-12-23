using Godot;
using static Ascension.PKit;

namespace Ascension;

/// <summary>Earth from orbit, alive or dry. One full screen card, ray traced.</summary>
internal sealed partial class ProEarthSet : ProFilmSet
{
    ShaderMaterial _m = null!; public Vector3 Centre = new(-0.42f, -0.735f, -3.30f);
    public override void Build()
    {
        Env = PKit.Env(Colors.Black, 0, 1.0f); Env.VolumetricFogEnabled = false; Env.SsaoEnabled = Env.SsilEnabled = false;
        ProLook = new(V(0.92f, 0.98f, 1.12f), V(1, 1, 1), V(1.03f, 1.0f, 0.96f), 1.06f, 1.22f, 1f, 0.034f, 0.30f, 0.34f);
        _m = Shade("planet"); foreach (var n in new[] { ("surface", "earth_surface.jpg"), ("clouds", "earth_clouds.jpg"), ("height", "earth_height.png"), ("bath", "earth_bath.png") }) _m.SetShaderParameter(n.Item1, Texture(n.Item2));
        var q = Put(this, new QuadMesh { Size = Vector2.One }, Transform3D.Identity, _m, false); q.CustomAabb = new Aabb(-V(9e3f, 9e3f, 9e3f), V(18e3f, 18e3f, 18e3f)); q.IgnoreOcclusionCulling = true;
    }
    /// <summary>s counts from the first frame of the shot, so both Earths begin at the same longitude.</summary>
    public void At(float s, bool dry) { _m.SetShaderParameter("desert", dry ? 1f : 0f); _m.SetShaderParameter("spin", s * 0.22f); _m.SetShaderParameter("centre", Centre + V(0.010f * s, 0.006f * s, 0.030f * s)); _m.SetShaderParameter("sun", V(0.90f, 0.42f, 0.06f)); }
}

/// <summary>The remembered room: a tall window at dusk, a curtain that will not keep still, two people against the light.</summary>
internal sealed partial class ProRoomSet : ProFilmSet
{
    public ProLead Noah = null!, Mira = null!; public MeshInstance3D Veil = null!, Left = null!, Right = null!; ShaderMaterial _veil = null!, _steam = null!; DirectionalLight3D _sun = null!; public MeshInstance3D Flare = null!; Node3D _tea = null!, _chair = null!, _plant = null!;
    static readonly Vector3 SunDir = new(-0.040f, 0.062f, -1f);
    public override void Build()
    {
        Env = PKit.Env(L(1f, 0.55f, 0.28f), 0.022f, 1.0f); Haze(Env, 0.030f, 12f, L(1f, 0.80f, 0.58f), 0.55f); Mist(Env, L(0.92f, 0.36f, 0.11f), 0.62f, 0.00105f); Env.VolumetricFogSkyAffect = 0.6f; Env.SsaoRadius = 0.5f;
        ProLook = new(V(1.06f, 0.96f, 0.86f), V(1.04f, 0.99f, 0.90f), V(1.05f, 1.0f, 0.90f), 1.06f, 1.24f, 1f, 0.060f, 0.85f, 0.62f, 0.002f, 0, 0.0022f);
        Sky(("low", L(1f, 0.40f, 0.10f)), ("mid", L(0.80f, 0.27f, 0.12f)), ("top", L(0.17f, 0.10f, 0.13f)), ("sun_dir", SunDir), ("sun_color", L(1f, 0.60f, 0.24f)), ("energy", 0.72f), ("sun_size", 0.026f), ("sun_energy", 7f), ("clouds", 0.7f));
        _sun = Sun(this, V(-0.12f, 0.17f, -1f), L(1f, 0.52f, 0.20f), 3.4f, 30, 0.40f); _sun.LightAngularDistance = 1.4f;
        Spot(this, V(0, 2.3f, -2.6f), V(0, 1.1f, 4f), L(1f, 0.56f, 0.26f), 1.7f, 15, 62, false, 0.10f); Spot(this, V(-3.4f, 2.6f, -1.6f), V(0.4f, 1.3f, 2f), L(1f, 0.44f, 0.18f), 1.1f, 12, 48, false, 0f);
        Put(this, "room", "main", Transform3D.Identity); Ground(Shade("floor_tiles", ("base", L(0.050f, 0.027f, 0.015f)), ("tile", 0.13f), ("gloss", 0.22f), ("vents", 0f)), 16, 16, V(0, 0, 7.8f));
        var pl = Mat("plaster"); foreach (int s in new[] { -1, 1 }) Put(this, new PlaneMesh { Size = new Vector2(12, 5) }, new Transform3D(new Basis(Vector3.Forward, s * Mathf.Pi / 2) * new Basis(Vector3.Up, 0), V(s * 4.1f, 2.2f, 5.5f)), pl); Put(this, new PlaneMesh { Size = new Vector2(12, 12), FlipFaces = true }, At(V(0, 4.3f, 5.8f)), pl);
        var tw = new List<Transform3D>[6]; for (int i = 0; i < 6; i++) tw[i] = new();
        for (int i = 0; i < 170; i++) { float z = -Rf(230, 1900), x = Rf(-1, 1) * (70 + -z * 0.60f); if (Mathf.Abs(x / -z + 0.040f) < 0.040f) x += -z * 0.09f * (x < 0 ? -1 : 1); tw[i % 6].Add(At(V(x, -74 + Rf(-16, 8), z), R.RandiRange(0, 3) * 90 + Rf(-8, 8), 0, 0, Rf(0.75f, 1.35f))); }
        var city = Shade("tower", ("base", L(0.030f, 0.020f, 0.018f)), ("warm", L(1f, 0.62f, 0.28f)), ("energy", 4.5f), ("lit", 0.30f), ("bay", 2.4f)); for (int i = 0; i < 6; i++) { var m = Part("towers", $"tw_{i}"); m.SurfaceSetMaterial(0, city); Many(this, m, tw[i], null, null, false); }
        MeshInstance3D Sheer(float x, float y, float w, float z, float folds, float wind, float seed, float cover) { var q = Put(this, new QuadMesh { Size = Vector2.One, SubdivideWidth = 150, SubdivideDepth = 46 }, new Transform3D(Basis.Identity.Scaled(V(w, 3.62f, 1)), V(x, y, z)), Shade("curtain", ("folds", folds), ("wind", wind), ("seed", seed), ("cover", cover), ("glow", 0.55f)), false); q.ExtraCullMargin = 2; return q; }
        Left = Sheer(-1.72f, 1.84f, 1.15f, 0.24f, 8, 0.35f, 0.31f, 0.86f); Right = Sheer(1.74f, 1.84f, 1.10f, 0.24f, 8, 0.45f, 0.77f, 0.86f); Veil = Sheer(0.42f, 1.84f, 1.75f, 0.36f, 6, 1.0f, 0.12f, 0.40f); _veil = (ShaderMaterial)Veil.MaterialOverride; Left.CastShadow = Right.CastShadow = GeometryInstance3D.ShadowCastingSetting.On;
        _tea = new Node3D { Position = V(0.92f, 0.78f, 1.35f) }; AddChild(_tea); Put(_tea, "tea", "main", At(V(0, 0.0065f, 0))); Put(_tea, "tea", "liquid", At(V(0, 0.0065f, 0)), null, false); Put(_tea, "tea", "table", Transform3D.Identity);
        _steam = Shade("puffs", ("rise", V(0.004f, 0.24f, 0)), ("drift", V(0.030f, 0, 0.004f)), ("spread0", 0.012f), ("spread1", 0.030f), ("size0", 0.013f), ("size1", 0.055f), ("speed", 0.20f), ("curl", 0.018f), ("lit", L(1f, 0.72f, 0.42f)), ("dark", L(0.30f, 0.15f, 0.07f)), ("light_dir", V(-0.2f, 0.3f, -1f)), ("opacity", 0.16f), ("energy", 0.85f), ("soft", 0.01f));
        Cards(_tea, 60, V(0, 0.09f, 0), _steam, new Aabb(V(-1, -1, -1), V(2, 2, 2)), i => new Color(i / 60f, Rf(0, 1), 0, Rf(0.7f, 1.3f)));
        _chair = Put(this, "chair", "main", At(V(-1.62f, 0, 1.55f), 118)); _plant = Put(this, "plant", "main", At(V(1.92f, 0, 0.72f), 40)); Put(this, "chair", "main", At(V(1.62f, 0, 1.75f), -128));
        var dust = Shade("motes", ("box", V(5, 3.2f, 4.5f)), ("flow", V(0.02f, 0.012f, 0.015f)), ("wander", 0.12f), ("size", 0.0034f), ("tint", L(1f, 0.62f, 0.30f)), ("energy", 1.6f), ("flicker", 0.5f)); Cards(this, 420, V(0, 1.6f, 2.3f), dust, new Aabb(V(-4, -3, -4), V(8, 6, 8)), _ => new Color(R.Randf(), R.Randf(), R.Randf(), Rf(0.4f, 1.6f)));
        Noah = new ProLead("noah", L(0.030f, 0.030f, 0.036f), L(0.020f, 0.020f, 0.022f), L(1f, 0.44f, 0.15f)); AddChild(Noah); Mira = new ProLead("mira", L(0.075f, 0.052f, 0.036f), L(0.05f, 0.035f, 0.03f), L(1f, 0.46f, 0.16f)); AddChild(Mira); Mira.Hair.SetShaderParameter("wind", 1.6f);
        Flare = Shine(this, V(-0.62f, 2.10f, -11), 3.0f, L(1f, 0.55f, 0.20f), 0.55f, 20, 0.25f);
    }
    const string Still = ProPeople.Stand;
    static readonly ProPose N0 = ProPose.Of(Still + "hips:0,0,2 chest:4,0,0 neck:10,0,0 head:12,0,0 arm_L:-8,0,-33 arm_R:-10,0,32 fore_R:6,0,0"), N1 = ProPose.Of(Still + "hips:2,-4,0 spine:3,0,0 chest:6,-6,0 neck:2,-8,0 head:2,-10,0 arm_R:-34,0,30 fore_R:-30,-12,0 arm_L:-4,0,-32 fore_L:18,0,0 thigh_L:-8,0,-6 shin_L:6,0,0"),
        N2 = ProPose.Of(Still + "hips:4,-4,0 spine:4,0,0 chest:8,-4,0 neck:4,-6,0 head:4,-8,0 arm_R:-50,0,22 fore_R:-50,-24,0 arm_L:-46,0,-22 fore_L:-46,24,0 thigh_L:-12,0,-6 shin_L:10,0,0"), N3 = ProPose.Of(Still + "hips:0,10,-2 chest:8,12,0 neck:16,14,0 head:18,12,0 arm_L:-4,0,-34 arm_R:-4,0,34"),
        M0 = ProPose.Of(Still + "hips:0,0,-2 chest:-2,4,0 neck:0,6,0 head:-4,8,0 arm_L:-22,0,-26 fore_L:-66,40,0 arm_R:-22,0,26 fore_R:-66,-40,0"), M1 = ProPose.Of(Still + "hips:0,4,-2 chest:0,8,0 neck:2,18,0 head:2,22,0 arm_L:-16,0,-28 fore_L:-60,40,0 arm_R:-14,0,30 fore_R:-40,-30,0"), M2 = ProPose.Of(Still + "hips:0,4,-2 chest:-4,8,0 neck:-6,14,4 head:-12,12,6 arm_L:-16,0,-28 fore_L:-60,40,0 arm_R:-10,0,32 fore_R:-30,-24,0"), M3 = ProPose.Of(Still + "hips:0,0,-1 chest:3,2,0 neck:8,4,0 head:10,2,-2 arm_L:-6,0,-33 fore_L:10,0,0 arm_R:-26,0,28 fore_R:-48,-20,0");
    static readonly ProPose[] Ns = { N0, N1, N2, N3 }, Ms = { M0, M1, M2, M3 };
    static ProPose Key(ProPose[] set, double t, params float[] kv)
    { for (int i = kv.Length / 2 - 1; i >= 0; i--) if (t >= kv[2 * i]) { if (i + 1 >= kv.Length / 2) return set[(int)kv[2 * i + 1]]; float a = kv[2 * i + 2] - 0.85f; return ProPose.Mix(set[(int)kv[2 * i + 1]], set[(int)kv[2 * i + 3]], SS(a, kv[2 * i + 2], t)); } return set[(int)kv[1]]; }
    public override void Tick(double t)
    {
        var n = Key(Ns, t, 12.8f, 0, 15.4f, 1, 17.9f, 2, 19.4f, 0, 22.2f, 2, 23.9f, 1, 25.6f, 3, 29.0f, 0, 32.9f, 3, 36, 3); var m = Key(Ms, t, 12.8f, 0, 17.2f, 1, 19.7f, 0, 22.0f, 1, 26.4f, 2, 27.6f, 3, 33.2f, 0, 36, 0);
        float b = Mathf.Sin((float)t * 1.35f), c = Mathf.Sin((float)t * 1.12f + 1); n = n.Copy(); n.R[2].X += 0.8f * b; n.R[4].Y += 1.4f * Mathf.Sin((float)t * 0.7f); n.R[4].X += 1.2f * Mathf.Sin((float)t * 0.9f + 2); m = m.Copy(); m.R[2].X += 0.8f * c; m.R[4].Y += 1.8f * Mathf.Sin((float)t * 0.61f + 1); m.R[4].Z += 1.2f * Mathf.Sin((float)t * 0.83f);
        Noah.Take(n); Mira.Take(m); _sun.LightEnergy = 3.4f * (0.93f + 0.07f * Mathf.Sin((float)t * 1.7f));
    }
    public void Block(Vector3 noah, float nyaw, Vector3 mira, float myaw, bool veil = true, bool tea = true, bool chair = true, bool plant = true) { Noah.Transform = At(noah, nyaw); Mira.Transform = At(mira, myaw); Veil.Visible = veil; _tea.Visible = tea; _chair.Visible = chair; _plant.Visible = plant; }
    public void Wind(float w, float cover) { _veil.SetShaderParameter("wind", w); _veil.SetShaderParameter("cover", cover); }
}

/// <summary>The announcement: one white figure in front of more light than anybody can look at.</summary>
internal sealed partial class ProStageSet : ProFilmSet
{
    public ProLead Her = null!; readonly List<(MeshInstance3D card, Vector3 at)> _pops = new(); readonly OmniLight3D[] _omni = new OmniLight3D[5]; ShaderMaterial _lamps = null!; readonly List<ShaderMaterial> _glass = new(); SpotLight3D _back = null!; Node3D _lensRow = null!, _desk = null!, _pit = null!; public ShaderMaterial Wall = null!;
    static readonly double[] Beats = { 35.48, 35.66, 36.20, 36.48, 36.68, 37.2, 37.34, 37.48, 37.56, 38.33, 38.64, 38.96, 39.22, 39.56, 39.78, 40.38, 40.51, 41.01, 41.48, 41.72, 42.04, 42.76, 43.57, 44.32, 44.51, 45.44, 45.82, 46.12, 46.68, 47.6, 47.96, 48.7, 49.48, 50.14, 50.22, 50.8, 51.34, 52.77, 53.22, 53.38, 54.1, 54.53, 54.72, 55.04, 55.5, 55.9 };
    public override void Build()
    {
        Env = PKit.Env(L(0.5f, 0.62f, 0.85f), 0.02f, 1.0f); Haze(Env, 0.0125f, 34, L(0.86f, 0.92f, 1f), 0.40f); Env.SsrEnabled = true; Env.SsrMaxSteps = 48;
        ProLook = new(V(0.86f, 0.98f, 1.14f), V(0.97f, 1f, 1.04f), V(1f, 1f, 1.0f), 0.80f, 1.36f, 1f, 0.055f, 0.40f, 0.45f, 0f, 0.55f, 0.0024f);
        Ground(Shade("floor_tiles", ("base", L(0.018f, 0.019f, 0.022f)), ("tile", 1.8f), ("gloss", 0.09f), ("vents", 0f)), 90, 70, V(0, 0, 10));
        var plat = new CylinderMesh { TopRadius = 6.2f, BottomRadius = 6.3f, Height = 0.86f, RadialSegments = 96, Rings = 1 }; Put(this, plat, At(V(0, 0.43f, -3.2f)), Shade("floor_tiles", ("base", L(0.05f, 0.052f, 0.056f)), ("tile", 1.2f), ("gloss", 0.12f), ("vents", 0f))); foreach (var (r, y) in new[] { (6.27f, 0.80f), (6.30f, 0.12f) }) Put(this, new TorusMesh { InnerRadius = r, OuterRadius = r + 0.05f, Rings = 96, RingSegments = 8 }, At(V(0, y, -3.2f)), Shade("flat_glow", ("tint", L(0.85f, 0.93f, 1f)), ("energy", y > 0.5f ? 5f : 1.4f)), false);
        var bl = new List<Transform3D>(); for (int y = 0; y < 7; y++) for (int x = -9; x <= 9; x++) { float a = x * 0.068f; bl.Add(new Transform3D(new Basis(Vector3.Up, -a), V(Mathf.Sin(a) * 12.5f, 1.35f + y * 0.86f, 3.2f - Mathf.Cos(a) * 12.5f))); } Many(this, Part("blinder"), bl); _lamps = Shade("lamps", ("tint", L(0.93f, 0.97f, 1f)), ("energy", 6.5f), ("vary", 0.62f)); Many(this, Part("blinder", "lamp"), bl, null, _lamps, false);
        _back = Spot(this, V(0, 3.4f, -8.6f), V(0, 1.5f, 9f), L(0.88f, 0.94f, 1f), 11, 40, 36, true, 1.0f, 0, 0.7f); foreach (int s in new[] { -1, 1 }) { Spot(this, V(s * 5.5f, 5.8f, -8f), V(-s * 1.2f, 1.2f, 3f), L(0.80f, 0.90f, 1f), 7, 32, 22, false, 1.1f); Spot(this, V(s * 7f, 6.6f, -2f), V(0, 1.6f, -1.6f), L(0.9f, 0.95f, 1f), 5, 14, 16, false, 0.8f); }
        var tr = new List<Transform3D>(); for (int i = -3; i <= 3; i++) { tr.Add(At(V(i * 3, 7.6f, -4))); tr.Add(At(V(i * 3, 8.2f, 3))); tr.Add(At(V(-9.6f, 7.8f, i * 3), 90)); tr.Add(At(V(9.6f, 7.8f, i * 3), 90)); } Many(this, Part("truss"), tr); var hung = new List<Transform3D>(); for (int i = -5; i <= 5; i++) hung.Add(At(V(i * 1.7f, 7.0f, -4), 0, -24)); Many(this, Part("blinder"), hung); Many(this, Part("blinder", "lamp"), hung, null, _lamps, false);
        Her = new ProLead("mira_white", L(0.80f, 0.82f, 0.86f), L(0.72f, 0.74f, 0.80f), L(1f, 0.97f, 0.92f)); AddChild(Her); Her.Body.SetShaderParameter("skin", L(0.9f, 0.86f, 0.84f)); Her.Body.SetShaderParameter("lit_from_inside", 0.72f); Her.Body.SetShaderParameter("fuzz", 0.9f); Her.Body.SetShaderParameter("blank", 0.35f); Her.Hair.SetShaderParameter("glow", 0.35f); Her.Hair.SetShaderParameter("tint", L(0.55f, 0.52f, 0.5f));
        _desk = new Node3D { Position = V(0, 0.86f, -1.05f) }; AddChild(_desk); Put(_desk, "lectern", "main", At(V(0, 0, 0), 180));
        for (int i = 0; i < 11; i++) { float x = (i - 5) * 0.082f + Rf(-0.012f, 0.012f); bool big = i % 3 == 1; Put(_desk, "mic", big ? "big" : "main", At(V(x, 1.10f + (big ? 0.02f : 0), 0.22f + Rf(-0.05f, 0.05f)), 180 + Rf(-22, 22) + (big ? 0 : x * -60), big ? 24 : 0, 0, big ? 1f : Rf(0.86f, 1.05f))); }
        // the press: rows of people behind their cameras
        _pit = new Node3D(); AddChild(_pit); var who = new[] { "p_coat", "p_puff", "p_fem", "p_hood" }; var lists = new[] { new List<Transform3D>(), new(), new(), new() }; var clip = new[] { new List<string>(), new(), new(), new() }; var cams = new List<Transform3D>();
        for (int r = 0; r < 5; r++) for (int i = -9; i <= 9; i++)
            {
                float x = i * 0.74f + Rf(-0.14f, 0.14f) + (r % 2) * 0.37f, z = 4.9f + r * 0.98f + Rf(-0.15f, 0.15f) + x * x * 0.012f; int k = R.RandiRange(0, 3); string c = r == 0 ? "press_c" : R.Randf() < 0.13f && Mathf.Abs(x) > 1.4f ? "press_b" : "press_a"; float yaw = 180 + Mathf.RadToDeg(Mathf.Atan2(x, z + 1.5f)); lists[k].Add(At(V(x, 0, z), yaw)); clip[k].Add(c);
                var folk = ProPeople.Get(who[k]); var off = (folk.Where(c, "hand_L") + folk.Where(c, "hand_R")) * 0.5f + V(0, 0.075f, 0.055f); var b = new Basis(Vector3.Up, Mathf.DegToRad(yaw)); var p = V(x, 0, z) + b * off; cams.Add(new Transform3D(b.Scaled(V(1.22f, 1.22f, 1.22f)), p)); if (_pops.Count < 34 && R.Randf() < 0.5f) _pops.Add((Shine(this, p + b * V(0, 0.15f, 0.08f), 0.85f, L(0.90f, 0.95f, 1f), 7, 40, 0.30f), p));
            }
        for (int k = 0; k < 4; k++) { int kk = k; Crowd(who[k], lists[k], i => (clip[kk][i], 0.18f), ("cloth", L(0.020f, 0.021f, 0.025f)), ("tint_vary", 0.5f)); } Many(this, Part("press_cam"), cams);
        var finder = Shade("finder", ("energy", 1.1f)); foreach (var (x, z, y) in new[] { (-3.6f, 3.4f, 158f), (4.3f, 3.0f, 208f), (-6.6f, 6.4f, 145f) }) { var tv = Put(this, "tv_cam", "main", At(V(x, 0, z), y)); for (int i = 0; i < tv.Mesh.GetSurfaceCount(); i++) if (tv.Mesh.SurfaceGetMaterial(i) == Mat("screenglow")) tv.SetSurfaceOverrideMaterial(i, finder); var b = new Basis(Vector3.Up, Mathf.DegToRad(y)); Crowd("p_hood", new[] { At(V(x, 0, z) + b * V(0.0f, 0, -1.34f), y) }, _ => ("operate", 0.2f), ("cloth", L(0.02f, 0.02f, 0.024f))); }
        for (int i = 0; i < _omni.Length; i++) _omni[i] = Omni(this, Vector3.Zero, L(0.85f, 0.93f, 1f), 0, 9, false, 1.6f);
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
    public void Lamps(float k) { _wall = k; _lamps.SetShaderParameter("power", k); _back.LightEnergy = 11 * Mathf.Lerp(0.45f, 1f, k); _back.LightVolumetricFogEnergy = Mathf.Lerp(0.45f, 1f, k); }
    /// <summary>How far she has turned into light: 0 a person in white, 1 only the light.</summary>
    public void Spirit(float k, float beam = 1) { Her.Body.SetShaderParameter("spirit", k); Her.Hair.SetShaderParameter("glow", Mathf.Lerp(0.35f, 2.6f, k)); _back.LightVolumetricFogEnergy *= beam; }
    public ProPose Stand_ = ProPose.Of(ProPeople.Stand + "chest:-1,0,0 head:-2,0,0 clav_L:0,-5,-8 arm_L:-5,-10,-4 fore_L:-25,-12,0 clav_R:0,5,8 arm_R:-5,10,4 fore_R:-25,12,0"),
        Sides = ProPose.Of(ProPeople.Stand + "chest:-3,0,0 neck:-2,0,0 head:-2,0,0 clav_L:0,0,-17 arm_L:10,-6,-13 fore_L:27,0,0 clav_R:0,0,17 arm_R:10,6,13 fore_R:27,0,0"),
        Clasp = ProPose.Of(ProPeople.Stand + "chest:-3,0,0 neck:-2,0,0 head:-2,0,0 clav_L:0,-7,-9 arm_L:6,-30,-24 fore_L:-7,-27,0 clav_R:0,6,7 arm_R:5,30,24 fore_R:-12,28,0"),
        Talk = ProPose.Of(ProPeople.Stand + "chest:2,3,0 head:4,6,0 clav_L:0,-6,-7 arm_L:-8,-11,-4 fore_L:-25,-13,0 clav_R:0,5,4 arm_R:-16,12,9 fore_R:-49,21,0");
    public override void Tick(double t)
    {
        double slot = 0.075; int n = (int)(t / slot); for (int i = 0; i < _pops.Count; i++) { float e = 0; for (int k = 0; k < 4; k++) { double q = (n - k) * slot; if (Hash((n - k) * 3.1 + i * 7.7) > 0.965f) e = Mathf.Max(e, Mathf.Exp((float)(q - t) * 15)); } foreach (var b in Beats) if (t >= b && t < b + 0.3 && Hash(b * 5.3 + i * 1.7) > 0.72f) e = Mathf.Max(e, Mathf.Exp((float)(b - t) * 15)); _pops[i].card.Visible = e > 0.02f; _pops[i].card.SetInstanceShaderParameter("level", e); }
        for (int i = 0; i < _omni.Length; i++) { float e = 0; Vector3 at = Vector3.Zero; int m = 0; foreach (var b in Beats) { m++; if (m % _omni.Length == i && t >= b && t < b + 0.35) { e = Mathf.Exp((float)(b - t) * 13); at = _pops[(int)(Hash(b * 9.1) * _pops.Count) % _pops.Count].at; } } _omni[i].LightEnergy = e * 6; _omni[i].Position = at + V(0, 0.15f, -0.1f); _omni[i].Visible = e > 0.02f; }
        float f = Flash(t); foreach (var g in _glass) g.SetShaderParameter("flash", f);
    }
    public void Block(Vector3 at, float yaw, ProPose p, bool desk = true) { Her.Transform = At(at, yaw); Her.Take(p); _desk.Visible = desk; }
}
