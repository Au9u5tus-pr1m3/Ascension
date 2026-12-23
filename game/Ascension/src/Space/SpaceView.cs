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
    /// <summary>Leaving, step one: how far the ship has come about. 0 parked, 1 with the gate dead ahead.</summary>
    public float Turn { get; set; }
    /// <summary>Leaving, step two: how far it has flown towards the gate since the engines lit, in radii of Neptune.</summary>
    public float Away { get; set; }
    /// <summary>The weeks between Neptune and the gate, 0 to 1: the Sun slowly falls behind.</summary>
    public float Voyage { get; set; }
    /// <summary>The whole way out in one number, for tests and saves: 0 in parking orbit, 1 with Neptune gone from sight. On the way home it runs back from 1 to 0.</summary>
    public float Departure { get => _departure; set { _departure = Mathf.Clamp(value, 0, 1); Turn = Ease(0, 0.25f, _departure); Away = _departure <= 0.25f ? 0 : Flown((_departure - 0.25f) / 0.75f); if (_departure <= 0) Voyage = 0; } }
    float _departure;
    /// <summary>How far the ship has got when the burn is this far along (0 to 1): gently at first, then faster and faster.</summary>
    public static float Flown(float k) => 0.0011f * (Mathf.Exp(Mathf.Clamp(k, 0, 1) * 9.2f) - 1) + 0.9f * k * k;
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
    /// <summary>Turns everything outside, for a room whose windows would otherwise look away from the world. Set it every frame while it is needed; it goes back by itself.</summary>
    public Basis RoomTurn { get; set; } = Basis.Identity;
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
        RoomTurn = Basis.Identity;      // whoever wants it asks again next frame, so it can never be left on
    }

    void Shared(ShaderMaterial m)
    {
        if (_box.MaterialOverride != m) _box.MaterialOverride = m;
        m.SetShaderParameter(Nm.Of("clock"), (float)(_clock % 7200.0)); m.SetShaderParameter(Nm.Of("exposure"), Exposure); m.SetShaderParameter(Nm.Of("shimmer"), Mathf.Max(Thrust, Brake)); m.SetShaderParameter(Nm.Of("room"), RoomTurn.Transposed());
    }

    /// <summary>Put a globe in the picture: direction and distance in its own radii, turned the given way.</summary>
    void PlaceGlobe(ShaderMaterial m, Vector3 dir, float dist, Basis turn)
    {
        _radius = 105000f / Mathf.Sqrt(Mathf.Max(dist * dist - 1f, 0.05f)); _centre = dir * (dist * _radius); _turn = turn; _globe = true; WorldDirection = dir; if (Now == Mode.Crossing) Bodies[0] = dir; else if (Now == Mode.FarSystem) Bodies[_trip >= 0 ? (_trip < 0.5f ? _from : _to) : World] = dir;
        m.SetShaderParameter(Nm.Of("world_at"), (_centre - Eye()) / _radius); m.SetShaderParameter(Nm.Of("world_turn"), turn.Transposed());
    }

    void Light(Vector3 toStar, Color c, float energy)
    {
        StarDirection = toStar; Sun.LightColor = c; Sun.LightEnergy = energy; Sun.Visible = energy > 0.003f && !SunShut;
        Sun.Basis = RoomTurn * Basis.LookingAt(-toStar, Mathf.Abs(toStar.Y) > 0.98f ? Vector3.Right : Vector3.Up);
    }

    // ------------------------------------------------ home: Neptune and the long dark
    /// <summary>How bright our galaxy shows on the long dark leg, against a sky with a planet in it.</summary>
    public static float HomeGlow = 8f;
    static readonly Color SunCol = new(0.93f, 0.965f, 1f), OrangeCol = new(1f, 0.70f, 0.43f);
    static readonly Vector3 RimCold = new(0.70f, 0.84f, 1f), RimWarm = new(1f, 0.60f, 0.27f);

    void Home()
    {
        var m = _home; Shared(m); float dep = Now == Mode.Cruise ? 1f : _departure; float turned = Now == Mode.Cruise ? 1f : Turn, away = Now == Mode.Cruise ? Mathf.Max(Away, Flown(1)) : Away;
        var sky = Homeward ? SpaceMap.HomeSky(dep, true) : SpaceMap.TurnSky(turned); var sun = Homeward ? SpaceMap.SunDir(dep, true) : SpaceMap.SunOut(turned, Voyage);
        // On the way out the ship only ever flies forwards: Neptune slides under the keel and falls astern. Coming home it grows out of the dark ahead.
        float dist; Vector3 dir;
        if (Homeward) { dist = 1 + Mathf.Exp(SpaceMap.Curve(dep, -2.002f, -1.05f, 0.14f, 1.335f, 3.1f, 6.9f)); dir = SpaceMap.Path(dep, Dir(46, -50), Dir(38, -40), Dir(24, -22), Dir(14, -9), Dir(8, -4), Dir(4, -1)); }
        else { var to = sky * SpaceMap.NeptuneInOrbit * SpaceMap.OrbitRadii - Vector3.Forward * away; dist = Mathf.Max(to.Length(), 1.03f); dir = to.Normalized(); }
        bool near = Homeward ? Now == Mode.Neptune || dep < 1 || true : dist < 1500f; float gone = Ease(8f, 60f, dist);
        m.SetShaderParameter(Nm.Of("home_sky"), SpaceMap.HomeGalaxy * sky.Transposed()); m.SetShaderParameter(Nm.Of("sun_dir"), sun); m.SetShaderParameter(Nm.Of("sun_power"), Lerp(1f, 0.55f, Homeward ? dep : Mathf.Max(gone * 0.5f, Voyage))); m.SetShaderParameter(Nm.Of("with_neptune"), near); m.SetShaderParameter(Nm.Of("home_gain"), Lerp(3f, HomeGlow, Homeward ? Ease(0.35f, 0.9f, dep) : gone));
        _homeFor = Now == Mode.Neptune && dep < 0.0005f ? _homeFor + 1 : 0; if (_homeFor > 90) Homeward = false;      // settled in orbit: the next departure is outward again
        var turn = sky * SpaceMap.NeptuneTurn * new Basis(Vector3.Up, Mathf.DegToRad((float)(_clock * 0.045 % 360.0)));
        PlaceGlobe(m, dir, dist, turn); m.SetShaderParameter(Nm.Of("ring_pole"), (turn * Vector3.Up).Normalized()); m.SetShaderParameter(Nm.Of("ring_gain"), 1f - Ease(12f, 60f, dist)); m.SetShaderParameter(Nm.Of("light_col"), new Vector3(SunCol.R, SunCol.G, SunCol.B) * 7.2f);
        FarGate(m, (sky * SpaceMap.GateInOrbit).Normalized(), RimAngle(900));
        WorldShine = new Color(0.12f, 0.30f, 0.70f) * (1f / (dist * dist)); _globe = Now == Mode.Neptune && dist < 12f; if (!_globe) WorldDirection = Homeward ? dir : Vector3.Forward;
        Light(sun, SunCol, Lerp(1.15f, 0.42f, Homeward ? dep : Mathf.Max(gone * 0.4f, Voyage)));
    }

    /// <summary>The gate from far off: a warm point that breathes, so the stars near it seem to swim.</summary>
    void FarGate(ShaderMaterial m, Vector3 axis, float rim, float power = 0.55f, float breathe = 1)
    {
        float t = (float)(_clock % 3600.0), pulse = 0.5f + 0.5f * Mathf.Sin(t * 3.4f), hint = Mathf.Clamp(GateGlint, 0, 1);
        Gate(m, axis, rim, power * (1 + breathe * 0.22f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 0.43f + 1) + hint * (0.5f + 2.2f * pulse)));
        m.SetShaderParameter(Nm.Of("bend_out"), 0.20f * (1 + breathe * (0.30f * Mathf.Sin(t * 0.9f) + 0.18f * Mathf.Sin(t * 2.3f + 2)) + hint * 0.6f * pulse)); GateDirection = axis;
    }

    static void Gate(ShaderMaterial m, Vector3 axis, float rim, float power)
    {
        m.SetShaderParameter(Nm.Of("gate_axis"), axis); m.SetShaderParameter(Nm.Of("gate_angle"), rim); m.SetShaderParameter(Nm.Of("rim_power"), power);
    }

    // ------------------------------------------------ the gate and the crossing
    /// <summary>Angle from the middle of the gate to its rim, for a point this many ring radii away.</summary>
    static float RimAngle(float away) => Mathf.Asin(Mathf.Clamp(1f / Mathf.Max(away, 1f), 0, 1));

    /// <summary>The crossing takes this many seconds from the lip of the gate to orbit. Cross runs 0 to 1 over it; these are the moments within.</summary>
    public const float CrossSeconds = 46f, LipAt = 9f, GoAt = 11f, OutAt = 27f, NewDawn = 29.8f;

    void GateView()
    {
        var m = _gate; Shared(m); float a = Mathf.Clamp(Approach, 0, 1), c = Now == Mode.Crossing ? Mathf.Clamp(Cross, 0, 1) : 0; if (Now == Mode.Crossing) a = 1;
        const float Lip = 1.52f; float s = c * CrossSeconds; bool through = s >= OutAt;
        float away = Mathf.Exp(Mathf.Lerp(Mathf.Log(900f), Mathf.Log(Lip), Mathf.Pow(a, 0.80f)));
        var axis = SpaceMap.GateAxis; float rim = RimAngle(away), windIn = 0, windOut = 0, pulse = 0, rimPower = Lerp(0.55f, 1f, a * 1.4f), show = 0;
        float jump = 0, lines = 0, throat = 0, flare = 0, mouth = 0, warm = 0;
        if (c > 0)
        {
            // up to the lip, faster and faster, with the far sky opening round the bow
            float go = Mathf.Clamp(s / LipAt, 0, 1); rim = Mathf.Lerp(rim, Mathf.Pi / 2, Mathf.Clamp(0.30f * go + 0.70f * Mathf.Pow(go, 3.2f), 0, 1)); windIn = 2.2f * Ease(3f, LipAt, s); windOut = 1.4f * Ease(4f, LipAt, s);
            pulse = 0.5f * Ease(4f, LipAt, s) * (1 - Ease(LipAt, GoAt, s)); rimPower = Mathf.Lerp(1f, 1.7f, Ease(2f, LipAt, s));
            // the stars let go of their places
            float pull = Mathf.Clamp((s - LipAt) / (GoAt - 0.12f - LipAt), 0, 1); lines = pull * pull * pull; jump = Ease(LipAt - 0.1f, GoAt - 0.5f, s); throat = Mathf.Clamp((s - GoAt) / 0.22f, 0, 1); flare = s < GoAt ? 0 : 1.5f * Mathf.Exp(-(s - GoAt) * 2.6f);
            warm = Ease(GoAt + 5f, OutAt - 4f, s); if (_homeward) warm = 1 - warm; if (s < GoAt) warm = _homeward ? 1 : 0;
            // the way out: a point of the new sky ahead, that opens and is suddenly everywhere
            mouth = s < OutAt - 2.2f ? 0 : 0.055f * Ease(OutAt - 2.2f, OutAt - 0.5f, s) + 0.945f * Mathf.Pow(Mathf.Clamp((s - (OutAt - 0.55f)) / 0.55f, 0, 1), 3f);
            flare += 0.55f * Ease(OutAt - 0.45f, OutAt - 0.02f, s) * (1 - Ease(OutAt, OutAt + 0.9f, s));
            if (through) { jump = throat = lines = mouth = 0; windIn = windOut = pulse = 0; }
            if (s > OutAt - 2.4f)
            {
                float t = Mathf.Clamp((s - OutAt) / (CrossSeconds - OutAt), 0, 1); rim = Mathf.Pi - RimAngle(Mathf.Exp(Mathf.Log(_homeward ? 900f : SpaceMap.GateAstern) * Mathf.Lerp(0.42f, 1f, 1 - Mathf.Pow(1 - t, 2.2f))));
                axis = (-SpaceMap.GateAxis).Slerp(_homeward ? Vector3.Back : SpaceMap.GateBehind, Ease(0.1f, 1f, t)).Normalized() * -1f; rimPower = 0.8f; show = _homeward ? 0 : 1; windIn = windOut = 0;
            }
        }
        Rush(s); float into = Mathf.Clamp((s - OutAt - 1.6f) / (CrossSeconds - OutAt - 1.6f), 0, 1);
        // The far side as the ship drops out: the new world whole and dead ahead, its star burning beside it. Then the ship glides in and the day side turns towards it.
        var far = SpaceMap.Vantages[0]; float glide = into * into * into * (into * (into * 6 - 15) + 10), swing = _homeward ? 1 : glide;
        var q = _homeward ? Quaternion.Identity : SpaceMap.DropSwing.Slerp(Quaternion.Identity, swing); var b = new Basis(q);
        var star = (b * far.ToStar).Normalized(); float hurl = through ? 1 - Mathf.Exp(-(s - OutAt) * 4.2f) : 0; var world = SpaceMap.DropWorld.Slerp(far.ToWorld, glide).Normalized(); float dist = Mathf.Exp(Mathf.Lerp(Mathf.Lerp(Mathf.Log(70f), Mathf.Log(4.1f), hurl), Mathf.Log(far.Dist), glide)); if (c >= 1) dist = far.Dist;
        var home = _homeward ? SpaceMap.HomeSky(1, true) : SpaceMap.TurnSky(1); var sun = _homeward ? SpaceMap.SunDir(1, true) : SpaceMap.SunOut(1, 1);
        if (_homeward) star = Dir(150, 14);
        if (c <= 0 && a < 0.35f) FarGate(m, SpaceMap.GateAxis, rim, Lerp(0.55f, rimPower, a / 0.35f), 1 - a / 0.35f); else { Gate(m, axis, rim, rimPower); m.SetShaderParameter(Nm.Of("bend_out"), 0.20f); }
        GateDirection = rim > Mathf.Pi * 0.5f ? -axis : axis; m.SetShaderParameter(Nm.Of("star_smear"), 2.6f); m.SetShaderParameter(Nm.Of("rim_near"), _homeward ? RimWarm : RimCold); m.SetShaderParameter(Nm.Of("rim_far"), _homeward ? RimCold : RimWarm); m.SetShaderParameter(Nm.Of("wind_in"), windIn); m.SetShaderParameter(Nm.Of("wind_out"), windOut);
        m.SetShaderParameter(Nm.Of("hush"), 1f); m.SetShaderParameter(Nm.Of("pulse"), pulse); m.SetShaderParameter(Nm.Of("homeward"), _homeward); m.SetShaderParameter(Nm.Of("world_show"), show);
        m.SetShaderParameter(Nm.Of("jump"), jump); m.SetShaderParameter(Nm.Of("draw_out"), lines); m.SetShaderParameter(Nm.Of("throat"), throat); m.SetShaderParameter(Nm.Of("flare"), flare); m.SetShaderParameter(Nm.Of("mouth"), mouth); m.SetShaderParameter(Nm.Of("warm"), warm); m.SetShaderParameter(Nm.Of("rush"), _rush);
        m.SetShaderParameter(Nm.Of("home_sky"), SpaceMap.HomeGalaxy * home.Transposed()); m.SetShaderParameter(Nm.Of("far_sky"), SpaceMap.FarGalaxy * far.Turn.Transposed() * b.Transposed());
        m.SetShaderParameter(Nm.Of("home_gain"), HomeGlow); m.SetShaderParameter(Nm.Of("sun_dir"), sun); m.SetShaderParameter(Nm.Of("sun_power"), 0.55f); m.SetShaderParameter(Nm.Of("star_dir"), star); m.SetShaderParameter(Nm.Of("star_size"), far.StarSize); m.SetShaderParameter(Nm.Of("star_power"), 1f);
        m.SetShaderParameter(Nm.Of("light_col"), far.Tint * far.Light); Storms(m, 0); Scan(m, false);
        Others(m, 0, b * far.Turn, SpaceMap.Ship(0, far.Dist)); PlaceGlobe(m, world, dist, b * SpaceMap.WorldTurn(0, _spin)); _globe = through && !_homeward;
        WorldDirection = _globe ? world : SpaceMap.GateAxis; InJump = jump * (1 - mouth); JumpLight = (_homeward ? warm : 1 - warm) > 0.5f ? new Color(0.50f, 0.72f, 1f) : new Color(1f, 0.62f, 0.32f); JumpLight = new Color(0.50f, 0.72f, 1f).Lerp(new Color(1f, 0.62f, 0.32f), warm);
        // the old sun is weak out here; the new one takes over through the ring, is lost in the jump, and is there at once on the other side
        if (_homeward) { float k = through ? 1 : 0; Light(k > 0 ? sun : star, k > 0 ? SunCol : OrangeCol, k > 0 ? 0.42f * k : 1.35f * (1 - Ease(LipAt - 1f, GoAt, s))); }
        else if (c > 0) Light(star, OrangeCol, through ? 1.5f * Ease(OutAt - 0.1f, OutAt + 0.8f, s) : 0.62f * (1 - Ease(LipAt - 1f, GoAt, s)));
        else { float k = Ease(0.55f, 1f, a); if (a < 0.55f) Light(sun, SunCol, 0.42f * (1 - Ease(0.35f, 0.55f, a))); else Light(star, OrangeCol, 0.62f * k); }
        WorldShine = through ? SpaceMap.Shine[0] * (1.5f / (dist * dist) * (_homeward ? 0 : 1)) : Colors.Black;
    }

    /// <summary>1 while nothing but the jump shows outside; its colour now. Lamps, glass and shake follow it.</summary>
    public float InJump { get; private set; }
    public Color JumpLight { get; private set; } = Colors.White;
    /// <summary>Distance fallen down the throat, in radii of the tunnel, and how fast it goes by now.</summary>
    public float Fallen => _rush;
    public float FallSpeed { get; private set; }
    float _rush;
    void Rush(float s)
    {
        // the area under the speed: builds from the lip, holds with a slow swell, and stops dead
        static float Speed(float x) => x < LipAt || x >= OutAt ? 0 : x < GoAt ? 9f * Mathf.Pow((x - LipAt) / (GoAt - LipAt), 3f) : (52f - 22f * Mathf.Sin(Mathf.Clamp((x - GoAt) / 7f, 0, 1) * Mathf.Pi)) * (1 + 0.5f * Ease(OutAt - 3f, OutAt - 0.2f, x));
        FallSpeed = Speed(s); float sum = 0; for (float x = LipAt; x < Mathf.Min(s, OutAt); x += 0.04f) sum += Speed(x + 0.02f) * Mathf.Min(0.04f, s - x); _rush = sum;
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
        m.SetShaderParameter(Nm.Of("star_dir"), star); m.SetShaderParameter(Nm.Of("star_size"), SpaceMap.StarSize(au)); m.SetShaderParameter(Nm.Of("star_power"), 1f); m.SetShaderParameter(Nm.Of("light_col"), v.Tint * bright);
        m.SetShaderParameter(Nm.Of("far_sky"), SpaceMap.FarGalaxy * turn.Transposed()); m.SetShaderParameter(Nm.Of("home_sky"), SpaceMap.HomeGalaxy); m.SetShaderParameter(Nm.Of("sun_dir"), Dir(178, 3)); m.SetShaderParameter(Nm.Of("sun_power"), 0.4f);
        Others(m, focus, turn, pos); PlaceGlobe(m, (turn * dirSys).Normalized(), dist, turn * v.Turn.Transposed() * SpaceMap.WorldTurn(focus, _spin)); _globe = dist < 12;
        if (focus == 1) m.SetShaderParameter(Nm.Of("vents"), SpaceMap.Vents);
        // the gate they came through, small, astern: from this side home's cold light is inside the ring
        m.SetShaderParameter(Nm.Of("rim_near"), RimWarm); m.SetShaderParameter(Nm.Of("rim_far"), RimCold);
        var toGate = SpaceMap.GateFar - pos; float ring = Mathf.Asin((float)Math.Min(SpaceMap.GateRadiusKm / Math.Max(toGate.Length, 501), 0.99)); GateDirection = (turn * toGate.Unit()).Normalized();
        if (ring < 0.004f) FarGate(m, GateDirection, Mathf.Max(ring, 0.0011f), 0.45f); else { Gate(m, GateDirection, ring, 0.8f); m.SetShaderParameter(Nm.Of("bend_out"), 0.20f); }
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
            var u = (turn * rel.Unit()).Normalized(); Bodies[i] = u; at[i] = new Vector4(u.X * face, u.Y * face, u.Z * face, i);
            if (focus == 0 && i == 1 && r < 400) { moon = true; m.SetShaderParameter(Nm.Of("moon_at"), new Vector4(u.X * r, u.Y * r, u.Z * r, 1)); m.SetShaderParameter(Nm.Of("moon_turn"), (turn * SpaceMap.MoonTurn(focus)).Transposed()); m.SetShaderParameter(Nm.Of("parent_dir"), -u); at[i].W = -1; }
            if (focus == 1 && i == 0 && r < 400) { parent = true; m.SetShaderParameter(Nm.Of("parent_at"), new Vector4(u.X * r, u.Y * r, u.Z * r, 1)); m.SetShaderParameter(Nm.Of("parent_turn"), (turn * SpaceMap.Vantages[0].Turn.Transposed() * SpaceMap.WorldTurn(0, _spin)).Transposed()); m.SetShaderParameter(Nm.Of("parent_dir"), u); at[i].W = -1; }
        }
        if (focus == 0 && !moon) m.SetShaderParameter(Nm.Of("moon_at"), new Vector4(0, 0, 1, 0));
        if (focus == 1 && !parent) m.SetShaderParameter(Nm.Of("parent_at"), new Vector4(0, 0, 1, 0));
        m.SetShaderParameter(Nm.Of("other_at"), at); m.SetShaderParameter(Nm.Of("other_col"), cols); m.SetShaderParameter(Nm.Of("other_pole"), (turn * SpaceMap.GiantPole).Normalized());
    }

    /// <summary>Direction from the ship to each of the four worlds beyond the gate, for labels.</summary>
    public readonly Vector3[] Bodies = { Vector3.Forward, Vector3.Forward, Vector3.Forward, Vector3.Forward };

    /// <summary>Degrees that the living world's clouds have gone round to the east since the ship came. The globe on the lab's table shows the same (SUR-09).</summary>
    public static float CloudDrift; static readonly Vector4[][] _stormNow = new Vector4[4][];
    static void Storms(ShaderMaterial m, int world)
    {
        var s = SpaceMap.Storms[world]; m.SetShaderParameter(Nm.Of("cloud_drift"), -CloudDrift / 360f);
        if (world == 0 && s != null && CloudDrift != 0) { var n = _stormNow[0] ??= new Vector4[s.Length]; var b = new Basis(Vector3.Up, Mathf.DegToRad(CloudDrift) * East); for (int i = 0; i < s.Length; i++) { var v = b * new Vector3(s[i].X, s[i].Y, s[i].Z); n[i] = new Vector4(v.X, v.Y, v.Z, s[i].W); } s = n; }
        m.SetShaderParameter(Nm.Of("storm_at"), s);
    }
    static readonly float East = Mathf.Sign(SpaceMap.LatLon(0, 0).Cross(SpaceMap.LatLon(0, 10)).Y);

    void Scan(ShaderMaterial m, bool on)
    {
        int k = _scan switch { "atmosphere" => 1, "heat" => 2, "radio" => 3, "night" => 4, _ => 0 };
        m.SetShaderParameter(Nm.Of("scan_kind"), on && _scanShown > 0.001f ? k : 0); m.SetShaderParameter(Nm.Of("scan_amount"), _scanShown);
        if (on && _globe) { var side = WorldDirection.Cross(Vector3.Up).Normalized(); m.SetShaderParameter(Nm.Of("scan_axis"), (_turn.Transposed() * (side * 0.94f + Vector3.Down * 0.34f)).Normalized()); }
    }
}
