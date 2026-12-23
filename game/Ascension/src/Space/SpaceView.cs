using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Everything outside the hull. The ship sits at the origin and never moves; this moves round it.
/// All of space is one box drawn at the very back of the picture. Its shader works out, for each pixel, where the light came
/// from: round worlds, air, rings, stars, and the bent light of the gate. Nothing has corners and nothing can clip.
/// </summary>
public partial class SpaceView : Node3D
{
    public static SpaceView? I { get; private set; }
    public enum Mode { Neptune, Cruise, Gate, Crossing, FarSystem }

    // ------------------------------------------------ what other code relies on
    /// <summary>The star's light. Shines along its own -Z.</summary>
    public DirectionalLight3D Sun { get; private set; } = null!;
    /// <summary>Set while Noah is deep in the ship where no window lets the star in: its light and its costly shadows rest.</summary>
    public bool SunShut;
    public Mode Now { get; protected set; } = Mode.Neptune;
    /// <summary>Main engines, 0 to 1. Drives exhaust glow, star shimmer and the speed of the dust.</summary>
    public float Thrust { get; set; }
    /// <summary>Forward jets, 0 to 1.</summary>
    public float Brake { get; set; }
    /// <summary>0 in parking orbit at Neptune, 1 with Neptune gone from sight.</summary>
    public float Departure { get; set; }
    /// <summary>0 the gate is a point of light, 1 it fills the glass.</summary>
    public float Approach { get; set; }
    /// <summary>0 at the lip of the gate, 1 through and arrived.</summary>
    public float Cross { get; set; }
    /// <summary>True beyond the gate.</summary>
    public bool FarSide { get; set; }
    /// <summary>Which world the ship is orbiting on the far side.</summary>
    public int World { get; protected set; }

    // ------------------------------------------------ extras
    /// <summary>On the way back to Neptune: the gate lies astern and home grows ahead. Set by itself after the homeward crossing; set it by hand when loading a save.</summary>
    public bool Homeward { get; set; }
    /// <summary>True while the ship is flying between worlds.</summary>
    public bool Travelling => _trip >= 0;
    /// <summary>Direction from the ship to the star, and to the middle of the world below (or the gate's centre).</summary>
    public Vector3 StarDirection { get; private set; } = Vector3.Back;
    public Vector3 WorldDirection { get; private set; } = Vector3.Forward;
    /// <summary>Direction from the ship to the middle of the gate, in every mode. In parking orbit it is a faint point to be found by eye.</summary>
    public Vector3 GateDirection { get; private set; } = SpaceMap.GateInOrbit;
    /// <summary>0 to 1: makes the distant gate pulse a little brighter, as a hint.</summary>
    public float GateGlint { get; set; }
    /// <summary>How the light of the world below falls on the ship: colour times strength. Useful for soft fill lights by the windows.</summary>
    public Color WorldShine { get; private set; } = Colors.Black;
    /// <summary>How fast the world turns under the ship, in degrees a second.</summary>
    public float SpinRate { get; set; } = 0.022f;
    /// <summary>Overall brightness of space. 1 is right for Gfx.Interior().</summary>
    public float Exposure { get; set; } = 1f;

    MeshInstance3D _box = null!;
    ShaderMaterial _home = null!, _gate = null!; readonly ShaderMaterial?[] _far = new ShaderMaterial?[4];
    static readonly string[] FarNames = { "far_living", "far_ice", "far_ember", "far_giant" };
    SpaceDust _dust = null!; SpaceCraft _craft = null!;
    double _clock; float _spin; bool _homeward; int _homeFor;
    float _trip = -1, _tripTime = 1; int _from, _to; TaskCompletionSource? _arrived;
    string _scan = ""; float _scanAmount, _scanShown;
    // the globe on show, for SurfacePoint: centre in world space, radius in metres, and its turn
    Vector3 _centre; float _radius; Basis _turn = Basis.Identity; bool _globe;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        ProcessPriority = 500;      // after the camera has moved
        Sun = new DirectionalLight3D
        {
            Name = "Sun", LightEnergy = 1.1f, LightVolumetricFogEnergy = 0, ShadowEnabled = true, LightAngularDistance = 0.12f, ShadowBias = 0.04f, ShadowNormalBias = 1.2f,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 190, DirectionalShadowSplit1 = 0.06f, DirectionalShadowSplit2 = 0.16f, DirectionalShadowSplit3 = 0.42f, DirectionalShadowBlendSplits = true,
        };
        AddChild(Sun);
        _home = Make("home"); _gate = Make("gate");
        _box = new MeshInstance3D
        {
            Name = "Sky", Mesh = new BoxMesh { Size = Vector3.One * 60000 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled,
            MaterialOverride = _home, ExtraCullMargin = 16384, IgnoreOcclusionCulling = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
        };
        AddChild(_box);
        _dust = new SpaceDust(); AddChild(_dust);
        _craft = new SpaceCraft(this); AddChild(_craft);
        SpaceMap.Build();
        _Process(0);
        if (!Gfx.ShotMode) Warm();
    }

    // ------------------------------------------------ materials
    static Texture2D? Tex(string file)
    {
        var p = $"res://assets/textures/space/{file}";
        if (ResourceLoader.Exists(p)) return Keep.Load<Texture2D>(p);
        GD.PushWarning($"Space picture missing: {file}"); return null;
    }

    static readonly Dictionary<string, string[]> Needs = new()
    {
        ["home"] = new[] { "band_home", "neptune_map=neptune", "detail_tile=detail" },
        ["gate"] = new[] { "band_home", "band_far", "living_map=living", "living_data", "living_clouds", "ice_map=ice", "ice_height", "detail_tile=detail" },
        ["far_living"] = new[] { "band_home", "band_far", "living_map=living", "living_data", "living_clouds", "ice_map=ice", "ice_height", "detail_tile=detail" },
        ["far_ice"] = new[] { "band_home", "band_far", "living_map=living", "living_data", "living_clouds", "ice_map=ice", "ice_height", "detail_tile=detail" },
        ["far_ember"] = new[] { "band_home", "band_far", "ember_map=ember", "ember_data", "detail_tile=detail" },
        ["far_giant"] = new[] { "band_home", "band_far", "giant_map=giant", "ring_strip=rings", "detail_tile=detail" },
    };

    static ShaderMaterial Make(string name)
    {
        var m = new ShaderMaterial { Shader = Keep.Load<Shader>($"res://shaders/space/{name}.gdshader"), RenderPriority = -100 };
        foreach (var n in Needs[name])
        {
            var p = n.Split('='); var t = Tex($"{p[^1]}.{(p[^1] == "rings" ? "png" : "jpg")}");
            if (t != null) m.SetShaderParameter(p[0], t);
        }
        return m;
    }

    ShaderMaterial Far(int i) => _far[i] ??= Make(FarNames[i]);
    /// <summary>Loads every picture and draws every shader once, so nothing hitches later. Runs by itself for the first frames, behind the opening fade.</summary>
    public async void Warm()
    {
        var all = new List<Material> { _gate }; for (int i = 0; i < 4; i++) all.Add(Far(i));
        var tmp = all.Select(m => new MeshInstance3D { Mesh = _box.Mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 16384 }).ToList();
        foreach (var t in tmp) AddChild(t);
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        foreach (var t in tmp) if (IsInstanceValid(t)) t.QueueFree();
    }

    // ------------------------------------------------ control
    public virtual void SetMode(Mode m)
    {
        Now = m;
        if (m is Mode.Gate or Mode.Crossing) _homeward = FarSide;
        if (m == Mode.Crossing && _homeward) Homeward = true;
        if (m is Mode.Neptune or Mode.Cruise) FarSide = false;
        if (m == Mode.FarSystem) FarSide = true;
        if (IsNodeReady()) _Process(0);
    }

    /// <summary>Move the ship to another world's orbit; takes the given real seconds.</summary>
    public virtual Task GoToWorld(int index, float seconds)
    {
        index = Mathf.Clamp(index, 0, 3);
        if (_trip >= 0) { World = _to; _trip = -1; _arrived?.TrySetResult(); }
        if (index == World || seconds <= 0.01f) { World = index; _scanAmount = _scanShown = 0; if (IsNodeReady()) _Process(0); return Task.CompletedTask; }
        _from = World; _to = index; _trip = 0; _tripTime = seconds; _arrived = new TaskCompletionSource(); _scan = ""; _scanAmount = 0;
        return _arrived.Task;
    }

    /// <summary>Show a scan layer on the world below: "atmosphere", "heat", "radio", "night". 0 off, 1 full.</summary>
    public virtual void ShowScan(string layer, float amount)
    {
        amount = Mathf.Clamp(amount, 0, 1);
        if (amount <= 0) { if (layer == _scan || layer == "") _scanAmount = 0; return; }
        if (layer != _scan) { _scan = layer; _scanShown = 0; }
        _scanAmount = amount;
    }

    /// <summary>A point on the surface of the world below, in world space, or null when it is over the horizon.</summary>
    public virtual Vector3? SurfacePoint(float latDeg, float lonDeg)
    {
        if (!_globe) return null;
        var n = _turn * SpaceMap.LatLon(latDeg, lonDeg); var p = _centre + n * _radius; var eye = Eye();
        return n.Dot((eye - p).Normalized()) > 0.015f ? p : null;
    }

    /// <summary>The place under a pointer ray, as latitude and longitude, or null when it misses the globe.</summary>
    public (float Lat, float Lon)? PickSurface(Vector3 from, Vector3 dir)
    {
        if (!_globe) return null;
        dir = dir.Normalized(); var c = _centre - from; float b = c.Dot(dir), d = _radius * _radius - (c - dir * b).LengthSquared();
        if (b < 0 || d < 0) return null;
        var q = _turn.Transposed() * ((from + dir * (b - Mathf.Sqrt(d)) - _centre) / _radius);
        return (Mathf.RadToDeg(Mathf.Asin(Mathf.Clamp(q.Y, -1, 1))), Mathf.RadToDeg(Mathf.Atan2(q.X, q.Z)));
    }

    /// <summary>The way straight up from a place on the globe, in world space: for laying rings and marks flat on the ground.</summary>
    public Vector3 SurfaceNormal(float latDeg, float lonDeg) => _turn * SpaceMap.LatLon(latDeg, lonDeg);
    /// <summary>Radius of the visible globe in world units (space is shrunk so it fits the camera).</summary>
    public float GlobeRadius => _radius;
    /// <summary>Middle of the visible globe in world space, and the turn from its own frame to the ship's.</summary>
    public Vector3 WorldCentre => _centre;
    public Basis WorldTurnNow => _turn;
    /// <summary>Latitude and longitude of the ground straight below the ship.</summary>
    public (float Lat, float Lon) Below { get { var q = _turn.Transposed() * -_centre.Normalized(); return (Mathf.RadToDeg(Mathf.Asin(q.Y)), Mathf.RadToDeg(Mathf.Atan2(q.X, q.Z))); } }

    /// <summary>A landing craft dropping towards a site, or climbing back.</summary>
    public virtual void FlyCraft(float latDeg, float lonDeg, bool down, float seconds) => _craft.Fly(latDeg, lonDeg, down, seconds);

    /// <summary>Landing craft in flight now, in world space, oldest first: for labels and sounds.</summary>
    public IEnumerable<Vector3> CraftInFlight => _craft.Places;

    Vector3 Eye() => GetViewport()?.GetCamera3D()?.GlobalPosition ?? Vector3.Zero;

    // ------------------------------------------------ every frame
    static float Ease(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    static float Lerp(float a, float b, float t) => a + (b - a) * Mathf.Clamp(t, 0, 1);
    static Vector3 Dir(float az, float el) => SpaceMap.Dir(az, el);

    public override void _Process(double delta)
    {
        float d = (float)delta; _clock += delta; _spin += d * SpinRate;
        _scanShown = Mathf.MoveToward(_scanShown, _scanAmount, d * 2.5f + (d == 0 ? 1 : 0));
        _globe = false;
        switch (Now)
        {
            case Mode.Neptune: case Mode.Cruise: Home(); break;
            case Mode.Gate: case Mode.Crossing: GateView(); break;
            default: FarView(d); break;
        }
        _dust.Drive(d, Thrust, Brake, StarDirection, Now, Cross);
    }

    void Shared(ShaderMaterial m)
    {
        if (_box.MaterialOverride != m) _box.MaterialOverride = m;
        m.SetShaderParameter("clock", (float)(_clock % 7200.0)); m.SetShaderParameter("exposure", Exposure); m.SetShaderParameter("shimmer", Mathf.Max(Thrust, Brake));
    }

    /// <summary>Put a globe in the picture: direction and distance in its own radii, turned the given way.</summary>
    void PlaceGlobe(ShaderMaterial m, Vector3 dir, float dist, Basis turn)
    {
        _radius = 105000f / Mathf.Sqrt(Mathf.Max(dist * dist - 1f, 0.05f)); _centre = dir * (dist * _radius); _turn = turn; _globe = true; WorldDirection = dir;
        m.SetShaderParameter("world_at", (_centre - Eye()) / _radius); m.SetShaderParameter("world_turn", turn.Transposed());
    }

    void Light(Vector3 toStar, Color c, float energy)
    {
        StarDirection = toStar; Sun.LightColor = c; Sun.LightEnergy = energy; Sun.Visible = energy > 0.003f && !SunShut;
        Sun.Basis = Basis.LookingAt(-toStar, Mathf.Abs(toStar.Y) > 0.98f ? Vector3.Right : Vector3.Up);
    }

    // ------------------------------------------------ home: Neptune and the long dark
    static readonly Color SunCol = new(0.93f, 0.965f, 1f), OrangeCol = new(1f, 0.70f, 0.43f);
    static readonly Vector3 RimCold = new(0.70f, 0.84f, 1f), RimWarm = new(1f, 0.60f, 0.27f);

    void Home()
    {
        var m = _home; Shared(m); float dep = Now == Mode.Cruise ? 1f : Mathf.Clamp(Departure, 0, 1);
        var sky = SpaceMap.HomeSky(dep, Homeward); var sun = SpaceMap.SunDir(dep, Homeward); bool near = Now == Mode.Neptune || Homeward;
        m.SetShaderParameter("home_sky", SpaceMap.HomeGalaxy * sky.Transposed()); m.SetShaderParameter("sun_dir", sun); m.SetShaderParameter("sun_power", Lerp(1f, 0.55f, dep)); m.SetShaderParameter("with_neptune", near);
        // Neptune sinks and shrinks to a whole ringed globe off the starboard bow, then slides away astern. Coming home it grows out of the dark ahead.
        float dist = 1 + Mathf.Exp(SpaceMap.Curve(dep, -2.002f, -1.05f, 0.14f, 1.335f, 3.1f, 6.9f));
        var dir = Homeward ? SpaceMap.Path(dep, Dir(46, -50), Dir(38, -40), Dir(24, -22), Dir(14, -9), Dir(8, -4), Dir(4, -1)) : SpaceMap.Path(dep, Dir(46, -50), Dir(39, -41), Dir(29, -20), Dir(37, -10), Dir(80, -9), Dir(174, -8));
        _homeFor = Now == Mode.Neptune && dep < 0.0005f ? _homeFor + 1 : 0; if (_homeFor > 90) Homeward = false;      // settled in orbit: the next departure is outward again
        var turn = sky * SpaceMap.NeptuneTurn * new Basis(Vector3.Up, Mathf.DegToRad((float)(_clock * 0.045 % 360.0)));
        PlaceGlobe(m, dir, dist, turn); m.SetShaderParameter("ring_pole", (turn * Vector3.Up).Normalized()); m.SetShaderParameter("ring_gain", 1f - Ease(12f, 60f, dist)); m.SetShaderParameter("light_col", new Vector3(SunCol.R, SunCol.G, SunCol.B) * 7.2f);
        FarGate(m, (sky * SpaceMap.GateInOrbit).Normalized(), RimAngle(900));
        WorldShine = new Color(0.12f, 0.30f, 0.70f) * (1f / (dist * dist)); _globe = Now == Mode.Neptune && dist < 12f; if (!_globe) WorldDirection = Homeward ? dir : Vector3.Forward;
        Light(sun, SunCol, Lerp(1.15f, 0.42f, dep));
    }

    /// <summary>The gate from far off: a warm point that breathes, so the stars near it seem to swim.</summary>
    void FarGate(ShaderMaterial m, Vector3 axis, float rim, float power = 0.55f, float breathe = 1)
    {
        float t = (float)(_clock % 3600.0), pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.4f), hint = Mathf.Clamp(GateGlint, 0, 1);
        Gate(m, axis, rim, power * (1 + breathe * 0.22f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 0.43f + 1) + hint * (0.5f + 2.2f * pulse)));
        m.SetShaderParameter("bend_out", 0.20f * (1 + breathe * (0.30f * Mathf.Sin(t * 0.9f) + 0.18f * Mathf.Sin(t * 2.3f + 2)) + hint * 0.6f * pulse)); GateDirection = axis;
    }

    static void Gate(ShaderMaterial m, Vector3 axis, float rim, float power)
    {
        m.SetShaderParameter("gate_axis", axis); m.SetShaderParameter("gate_angle", rim); m.SetShaderParameter("rim_power", power);
    }

    // ------------------------------------------------ the gate and the crossing
    /// <summary>Angle from the middle of the gate to its rim, for a point this many ring radii away.</summary>
    static float RimAngle(float away) => Mathf.Asin(Mathf.Clamp(1f / Mathf.Max(away, 1f), 0, 1));

    void GateView()
    {
        var m = _gate; Shared(m); float a = Mathf.Clamp(Approach, 0, 1), c = Now == Mode.Crossing ? Mathf.Clamp(Cross, 0, 1) : 0; if (Now == Mode.Crossing) a = 1;
        const float Lip = 1.52f;
        float away = Mathf.Exp(Mathf.Lerp(Mathf.Log(900f), Mathf.Log(Lip), Mathf.Pow(a, 0.80f)));
        var axis = SpaceMap.GateAxis; float rim, windIn, windOut, hush = 1, pulse = 0, rimPower = Lerp(0.55f, 1f, a * 1.4f), show = 0;
        rim = RimAngle(away); windIn = 0; windOut = 0;
        if (c > 0)
        {
            float half = Mathf.Pi / 2;
            float go = Ease(0, 0.20f, c); go = Mathf.Lerp(c / 0.20f, go, 0.5f); rim = Mathf.Lerp(rim, half, Mathf.Clamp(Mathf.Pow(go, 1.25f), 0, 1));
            if (c > 0.60f) { float t = (c - 0.60f) / 0.40f; rim = Mathf.Pi - RimAngle(Mathf.Exp(Mathf.Log(_homeward ? 900f : SpaceMap.GateAstern) * Mathf.Pow(t, 1.3f))); axis = (-SpaceMap.GateAxis).Slerp(_homeward ? Vector3.Back : SpaceMap.GateBehind, Ease(0.70f, 1f, c)).Normalized() * -1f; }
            float open = Ease(0.57f, 0.84f, c);
            windIn = 44f * Mathf.Pow(Ease(0.05f, 0.40f, c), 2.2f) * Mathf.Pow(1f - open, 3.2f); windOut = 30f * Mathf.Pow(Ease(0.10f, 0.42f, c), 2f) * (1f - Ease(0.72f, 1f, c));
            hush = Lerp(1f, 0.05f, Ease(0.26f, 0.47f, c)); hush = Mathf.Max(hush, Ease(0.565f, 0.76f, c));
            pulse = Ease(0.07f, 0.20f, c) * (1f - Ease(0.36f, 0.50f, c)) + 0.55f * Ease(0.60f, 0.68f, c) * (1f - Ease(0.70f, 0.84f, c));
            rimPower = Mathf.Lerp(1f, 1.5f, Ease(0, 0.15f, c)) * (1f - Ease(0.18f, 0.30f, c)) + 0.6f * Ease(0.62f, 0.7f, c);
            show = _homeward ? 0 : Ease(0.52f, 0.58f, c);
        }
        // the far side: the orange star waits near the middle of the ring; once through, the ship swings round and the new world rolls into view
        var far = SpaceMap.Vantages[0]; float swing = Ease(0.62f, 1f, c); swing = Mathf.Lerp(swing, 1 - Mathf.Pow(1 - swing, 2), 0.4f);
        var q = _homeward ? Quaternion.Identity : SpaceMap.GateSwing.Inverse().Slerp(Quaternion.Identity, swing); var b = new Basis(q);
        var star = (b * far.ToStar).Normalized(); var world = (b * far.ToWorld).Normalized(); float dist = Mathf.Lerp(3.4f, far.Dist, 1 - Mathf.Pow(1 - Ease(0.58f, 1f, c), 1.6f));
        var home = SpaceMap.HomeSky(1, _homeward); var sun = SpaceMap.SunDir(1, _homeward);
        if (_homeward) star = Dir(150, 14);
        if (c <= 0 && a < 0.35f) FarGate(m, SpaceMap.GateAxis, rim, Lerp(0.55f, rimPower, a / 0.35f), 1 - a / 0.35f); else { Gate(m, axis, rim, rimPower); m.SetShaderParameter("bend_out", 0.20f); }
        GateDirection = rim > Mathf.Pi * 0.5f ? -axis : axis; m.SetShaderParameter("star_smear", 2.6f); m.SetShaderParameter("rim_near", _homeward ? RimWarm : RimCold); m.SetShaderParameter("rim_far", _homeward ? RimCold : RimWarm); m.SetShaderParameter("wind_in", windIn); m.SetShaderParameter("wind_out", windOut);
        m.SetShaderParameter("hush", hush); m.SetShaderParameter("pulse", pulse); m.SetShaderParameter("homeward", _homeward); m.SetShaderParameter("world_show", show);
        m.SetShaderParameter("home_sky", SpaceMap.HomeGalaxy * home.Transposed()); m.SetShaderParameter("far_sky", SpaceMap.FarGalaxy * far.Turn.Transposed() * b.Transposed());
        m.SetShaderParameter("sun_dir", sun); m.SetShaderParameter("sun_power", 0.55f); m.SetShaderParameter("star_dir", star); m.SetShaderParameter("star_size", far.StarSize); m.SetShaderParameter("star_power", 1f);
        m.SetShaderParameter("light_col", far.Tint * far.Light); Storms(m, 0); Scan(m, false);
        Others(m, 0, b * far.Turn, SpaceMap.Ship(0, far.Dist)); PlaceGlobe(m, world, dist, b * SpaceMap.WorldTurn(0, _spin)); _globe = show > 0.5f && c > 0.7f;
        WorldDirection = _globe ? world : SpaceMap.GateAxis;
        // the old sun is weak out here; the new one takes over through the ring, goes out in the throat, then floods in
        if (_homeward) { float k = Ease(0.55f, 0.95f, c); Light(k > 0 ? sun : star, k > 0 ? SunCol : OrangeCol, k > 0 ? 0.42f * k : 1.35f * (1 - Ease(0.1f, 0.45f, c))); }
        else if (c > 0) Light(star, OrangeCol, (0.62f * (1 - Ease(0.16f, 0.44f, c)) + 1.5f * Ease(0.60f, 0.86f, c)));
        else { float k = Ease(0.55f, 1f, a); if (a < 0.55f) Light(sun, SunCol, 0.42f * (1 - Ease(0.35f, 0.55f, a))); else Light(star, OrangeCol, 0.62f * k); }
        WorldShine = SpaceMap.Shine[0] * (1.5f / (far.Dist * far.Dist) * show * swing);
    }

    // ------------------------------------------------ beyond the gate
    void FarView(float d)
    {
        int focus = World; float s = 0, alt = 1;
        if (_trip >= 0)
        {
            _trip = Mathf.Min(1, _trip + d / _tripTime); s = _trip; s = Mathf.Lerp(s, Ease(0, 1, s), 0.7f); focus = s < 0.5f ? _from : _to;
            // away along a straight climb that keeps doubling, then the same in reverse
            float k = s < 0.5f ? s * 2 : (1 - s) * 2; alt = Mathf.Exp(Mathf.Pow(k, 1.45f) * 8.2f);
        }
        var v = SpaceMap.Vantages[focus]; var m = Far(focus); Shared(m);
        var turn = v.Turn;                                                       // system frame to ship frame
        if (_trip >= 0) turn = new Basis(SpaceMap.Vantages[_from].Turn.GetRotationQuaternion().Slerp(SpaceMap.Vantages[_to].Turn.GetRotationQuaternion(), Ease(0.12f, 0.88f, s)));
        float dist = 1 + (v.Dist - 1) * alt; var dirSys = v.Turn.Transposed() * v.ToWorld; var pos = SpaceMap.Ship(focus, Mathf.Min(dist, 60f));
        if (_trip >= 0)
        {
            float t = Ease(0.36f, 0.64f, s); Km a = SpaceMap.Ship(_from, s < 0.5f ? Mathf.Min(dist, 60f) : 60f), b = SpaceMap.Ship(_to, s < 0.5f ? 60f : Mathf.Min(dist, 60f));
            pos = Km.Of(a.Unit().Slerp(b.Unit(), t)) * Math.Exp(Math.Log(a.Length) + (Math.Log(b.Length) - Math.Log(a.Length)) * t);
        }
        var star = (turn * (-pos).Unit()).Normalized(); float au = (float)(pos.Length / Km.Au);
        float bright = v.Light; if (_trip >= 0) bright = Mathf.Lerp(SpaceMap.Vantages[_from].Light, SpaceMap.Vantages[_to].Light, Ease(0.3f, 0.7f, s));
        m.SetShaderParameter("star_dir", star); m.SetShaderParameter("star_size", SpaceMap.StarSize(au)); m.SetShaderParameter("star_power", 1f); m.SetShaderParameter("light_col", v.Tint * bright);
        m.SetShaderParameter("far_sky", SpaceMap.FarGalaxy * turn.Transposed()); m.SetShaderParameter("home_sky", SpaceMap.HomeGalaxy); m.SetShaderParameter("sun_dir", Dir(178, 3)); m.SetShaderParameter("sun_power", 0.4f);
        Others(m, focus, turn, pos); PlaceGlobe(m, (turn * dirSys).Normalized(), dist, turn * v.Turn.Transposed() * SpaceMap.WorldTurn(focus, _spin)); _globe = dist < 12;
        if (focus == 1) m.SetShaderParameter("vents", SpaceMap.Vents);
        // the gate they came through, small, astern: from this side home's cold light is inside the ring
        m.SetShaderParameter("rim_near", RimWarm); m.SetShaderParameter("rim_far", RimCold);
        var toGate = SpaceMap.GateFar - pos; float ring = Mathf.Asin((float)Math.Min(SpaceMap.GateRadiusKm / Math.Max(toGate.Length, 501), 0.99)); GateDirection = (turn * toGate.Unit()).Normalized();
        if (ring < 0.004f) FarGate(m, GateDirection, Mathf.Max(ring, 0.0011f), 0.45f); else { Gate(m, GateDirection, ring, 0.8f); m.SetShaderParameter("bend_out", 0.20f); }
        Storms(m, focus); Scan(m, true); Light(star, OrangeCol, Mathf.Lerp(1.5f, 1.15f, focus == 3 ? 1 : 0));
        WorldShine = SpaceMap.Shine[focus] * (1.5f / (dist * dist));
        if (_trip >= 1) { World = _to; _trip = -1; var t = _arrived; _arrived = null; t?.TrySetResult(); }
    }

    /// <summary>The other worlds in their true places, seen from pos: points of light, or discs when near.</summary>
    void Others(ShaderMaterial m, int focus, Basis turn, Km pos)
    {
        var at = new Vector4[4]; var cols = new Vector3[4]; bool moon = false, parent = false;
        for (int i = 0; i < 4; i++)
        {
            at[i] = new Vector4(0, 0, 1, -1); cols[i] = SpaceMap.Tints[i]; if (i == focus) continue;
            var rel = SpaceMap.Place(i, focus) - pos; float r = (float)(rel.Length / SpaceMap.Vantages[i].RadiusKm), face = i == 3 ? Mathf.Min(r, 520f) : r;      // the giant is drawn a little larger than life so its rings can be made out
            var u = (turn * rel.Unit()).Normalized(); at[i] = new Vector4(u.X * face, u.Y * face, u.Z * face, i);
            if (focus == 0 && i == 1 && r < 400) { moon = true; m.SetShaderParameter("moon_at", new Vector4(u.X * r, u.Y * r, u.Z * r, 1)); m.SetShaderParameter("moon_turn", (turn * SpaceMap.MoonTurn(focus)).Transposed()); m.SetShaderParameter("parent_dir", -u); at[i].W = -1; }
            if (focus == 1 && i == 0 && r < 400) { parent = true; m.SetShaderParameter("parent_at", new Vector4(u.X * r, u.Y * r, u.Z * r, 1)); m.SetShaderParameter("parent_turn", (turn * SpaceMap.Vantages[0].Turn.Transposed() * SpaceMap.WorldTurn(0, _spin)).Transposed()); m.SetShaderParameter("parent_dir", u); at[i].W = -1; }
        }
        if (focus == 0 && !moon) m.SetShaderParameter("moon_at", new Vector4(0, 0, 1, 0));
        if (focus == 1 && !parent) m.SetShaderParameter("parent_at", new Vector4(0, 0, 1, 0));
        m.SetShaderParameter("other_at", at); m.SetShaderParameter("other_col", cols); m.SetShaderParameter("other_pole", (turn * SpaceMap.GiantPole).Normalized());
    }

    static void Storms(ShaderMaterial m, int world) => m.SetShaderParameter("storm_at", SpaceMap.Storms[world]);

    void Scan(ShaderMaterial m, bool on)
    {
        int k = _scan switch { "atmosphere" => 1, "heat" => 2, "radio" => 3, "night" => 4, _ => 0 };
        m.SetShaderParameter("scan_kind", on && _scanShown > 0.001f ? k : 0); m.SetShaderParameter("scan_amount", _scanShown);
        if (on && _globe) { var side = WorldDirection.Cross(Vector3.Up).Normalized(); m.SetShaderParameter("scan_axis", (_turn.Transposed() * (side * 0.94f + Vector3.Down * 0.34f)).Normalized()); }
    }
}
