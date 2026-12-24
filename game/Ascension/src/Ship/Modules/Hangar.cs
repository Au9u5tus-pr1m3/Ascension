using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The launch bay seen through thick glass. Loads the craft into their cradles, runs the travelling bridge above them,
/// and offers the hangar job its levers, fits, cradles and door. Craft are numbered 1 to 4.
/// The door is the ship's own at ten times the size (art/parts_bay.py): two lamps turn, three pins draw back, and two leaves run apart along the ship. It is shut unless a craft
/// goes through it. The face that space sees belongs to the Exterior and is moved from here.
/// </summary>
[Module("hangar")]
public partial class Hangar : ArkModule
{
    public static Hangar? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    /// <summary>Craft are drawn at this share of their full size so the bay holds sixteen.</summary>
    public const float CraftScale = 0.58f;
    /// <summary>0 shut, 1 wide open. It runs there by itself, pins first.</summary>
    public float BayDoor { get; set; }
    // the same numbers as in art/parts_bay.py: how far the leaves run and the pins draw back, in metres; and how long both take
    const float Travel = 6.95f, PinBack = 0.66f, PinTime = 1.15f, LeafTime = 5.2f;
    /// <summary>Seconds from the word to the open door.</summary>
    public const float Opening = PinTime + LeafTime;
    /// <summary>How far apart the leaves stand, 0 to 1.</summary>
    public float Gap => StarSide.Ease(_open);
    /// <summary>The lamps over the door turn and the line in it burns: something is about to pass.</summary>
    public bool Warn { get; set; }
    Node3D? _leafL, _leafR, _pins, _bar; Vector3 _l0, _r0, _p0; float _pin, _lit = 0.35f, _run, _warn, _turn; int _way; readonly List<GeometryInstance3D> _lines = new(); readonly List<(SpotLight3D S, Node3D? Glow)> _beacons = new();
    /// <summary>Set true to stop the door following the story by itself.</summary>
    public bool DoorHeld { get; set; }
    /// <summary>Which craft the travelling bridge tends, or 0 to let it wander.</summary>
    public int Attend { get; set; }
    /// <summary>Raised when a lever has been put to a new notch: craft, notch.</summary>
    public event Action<int, int>? LeverMoved;

    sealed class Cradle { public Node3D? Sled, Craft, Lever; public Vector3 Home; public Basis LeverHome; public float Out, Want, LeverAt; public int Notch; public CraftFit Fit = CraftFit.Standard; public readonly Dictionary<CraftFit, Node3D> Fits = new(); public float Pop; public Node3D? Lamp; public bool Gone, Busy; public float Kick; public readonly Dictionary<CraftFit, Transform3D> Rest = new(); public readonly List<(MeshInstance3D M, int I, Material Was)> Skin = new(); }
    readonly Cradle[] _c = new Cradle[4]; Node3D? _bridge, _trolley; Vector3 _bridgeHome, _trolleyHome; float _t, _open, _bx, _bz, _wait, _bxWant, _bzWant; SpotLight3D? _work; GpuParticles3D? _sparks; readonly RandomNumberGenerator _r = new() { Seed = 41 }; readonly List<Node3D> _racked = new();

    /// <summary>The craft in a cradle, once its model has loaded.</summary>
    public Node3D? Craft(int craft) => craft is >= 1 and <= 4 ? _c[craft - 1].Craft : null;
    public CraftFit FitOf(int craft) => craft is >= 1 and <= 4 ? _c[craft - 1].Fit : CraftFit.Standard;
    /// <summary>Show a craft with its armour, drill or long-stay tanks fitted.</summary>
    public void ShowFit(int craft, CraftFit fit)
    {
        if (craft is < 1 or > 4) return; var c = _c[craft - 1]; bool change = c.Fit != fit; c.Fit = fit; foreach (var (f, n) in c.Fits) n.Visible = f == fit; Plate(c); if (!change) return; c.Pop = 1;
        if (_sparks != null && c.Craft != null && IsVisibleInTree()) { _sparks.GlobalPosition = c.Craft.GlobalPosition + new Vector3(0, 0.9f, 0); _sparks.Restart(); Sfx.I.At("clamp", c.Craft, -2, 0.6f, 24); }
    }
    /// <summary>The notch a lever stands at, 0 to 3.</summary>
    public int LeverPulled(int craft) => craft is >= 1 and <= 4 ? _c[craft - 1].Notch : 0;
    /// <summary>Put a lever to a notch, 0 to 3. The four notches match the four fits in order.</summary>
    public void PullLever(int craft, int notch)
    {
        if (craft is < 1 or > 4) return; var c = _c[craft - 1]; notch = Mathf.Clamp(notch, 0, 3); if (c.Notch == notch) return; c.Notch = notch; if (c.Lever != null) Sfx.I.At("lever", c.Lever, -6, 1.1f, 6); LeverMoved?.Invoke(craft, notch);
    }
    /// <summary>Slide a cradle along its rails: 0 home, 1 at the door.</summary>
    public void SlideCradle(int craft, float t) { if (craft is >= 1 and <= 4) _c[craft - 1].Want = Mathf.Clamp(t, 0, 1); }
    /// <summary>His own craft stands on the rails in the middle of the bay, behind a shut door: cradles two and three make room for it, the bridge waits at the back, and the lamps are not put out when he looks back from far away.</summary>
    public bool Ride
    {
        get => _ride; set
        {
            if (_ride == value) return; _ride = value; Warn = false; DoorHeld = value; BayDoor = 0; _open = _pin = 0; _way = 0; foreach (int i in new[] { 1, 2 }) if (_c[i].Sled is { } s) s.Visible = !value; if (value && _trolley != null) { _bx = _bxWant = 3.0f; _bz = _bzWant = -4.95f; } else _wait = 2; foreach (var l in GetChildren().OfType<SpotLight3D>()) { l.DistanceFadeBegin = value ? 420 : 40; l.DistanceFadeShadow = value ? 60 : 14; } Leaves(0);
        }
    }
    bool _ride;
    /// <summary>Open the door, run the cradle out and let the craft go.</summary>
    public async Task Launch(int craft)
    {
        if (craft is < 1 or > 4 || _c[craft - 1].Gone || _c[craft - 1].Busy) return; var c = _c[craft - 1]; c.Busy = true; DoorHeld = Warn = true; BayDoor = 1; try
        {
            await Hold(2.5f); Sfx.I.At("cradle_clear", c.Sled ?? this, 2, 1, 26); SlideCradle(craft, 1); await Hold(4.2f); if (c.Craft is { } f) { Sfx.I.At("craft_launch", f, 2, 1, 30); float v = 0.6f, x = 0; var home = f.Position; while (x < 160) { float d = (float)GetProcessDeltaTime(); v += d * (6 + x * 0.5f); x += v * d; f.Position = home + new Vector3(x, 0.02f * x, (craft == 1 ? 0.35f : craft == 4 ? -0.35f : 0) * Mathf.Min(1, x / 5)); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } f.Visible = false; f.Position = home; c.Gone = true; }
            SlideCradle(craft, 0); await Hold(4); c.Busy = false; DoorHeld = Warn = _c.Any(x => x.Busy);
        }
        catch (ObjectDisposedException) { }
    }
    /// <summary>Open the door to a craft that comes home. She has turned outside and backs in on to her cradle.</summary>
    public async Task Arrive(int craft)
    {
        if (craft is < 1 or > 4 || !_c[craft - 1].Gone || _c[craft - 1].Busy) return; var c = _c[craft - 1]; c.Busy = true; DoorHeld = Warn = true; BayDoor = 1; SlideCradle(craft, 1); try
        {
            await Hold(Opening - 0.8f); if (c.Craft is { } f) { var home = f.Position; float x = 110, side = craft == 1 ? 0.35f : craft == 4 ? -0.35f : 0; f.Position = home + new Vector3(x, 1.2f, 0); f.Visible = true; Sfx.I.At("craft_return", f, 0, 1, 34); while (x > 0.01f) { x = Mathf.Max(0, x - Mathf.Clamp(x * 0.62f, 0.30f, 19) * (float)GetProcessDeltaTime()); f.Position = home + new Vector3(x, 0.010f * x, side * Mathf.Min(1, x / 5)); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } f.Position = home; c.Gone = false; Sfx.I.At("cradle_seal", f, -4, 1, 26); }
            c.Gone = false; SlideCradle(craft, 0); await Hold(4.2f); c.Busy = false; DoorHeld = Warn = _c.Any(x => x.Busy);
        }
        catch (ObjectDisposedException) { }
    }
    // what the survey says of the first four craft: one that is sent out leaves by the door while he stands at the glass, and is simply gone when nobody looked.
    // While the hangar job waits for him all four stand there: spare ones from the racks take the places of those that are out
    readonly CraftStatus?[] _was = new CraftStatus?[4];
    /// <summary>The craft he is out in himself, by her number in the survey, or -1. She goes and comes with him in her (LandRide), so nobody watches her from here.</summary>
    public int Own = -1;
    void Keep_()
    {
        if (_ride || Landing.Away || SurveyDirector.I is not { Begun: true } d) return; bool here = Near && Visible && Ark.I?.Here == "hangar", all = Expedition.I is { } e && e.Open.Contains(Job.Hangar); var l = d.R.S.Craft; for (int i = 0; i < 4 && i < l.Count; i++)
        {
            var c = _c[i]; if (c.Busy) continue; var now = l[i].Status; bool news = _was[i] != null && _was[i] != now, gone = !all && l[i].Id != Own && now is (CraftStatus.Out or CraftStatus.Lost); _was[i] = now; if (gone == c.Gone) continue;
            if (!here) { if (gone) { c.Gone = true; if (c.Craft is { } f) f.Visible = false; } else Return(i + 1); } else if (news && now != CraftStatus.Lost || all) _ = gone ? Launch(i + 1) : Arrive(i + 1);
        }
    }
    /// <summary>Put a launched craft back in its cradle.</summary>
    public void Return(int craft) { if (craft is < 1 or > 4) return; var c = _c[craft - 1]; c.Gone = false; if (c.Craft != null) c.Craft.Visible = true; }
    async Task Hold(float s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _leafL = Part("mv_bay_l"); _leafR = Part("mv_bay_r"); _pins = Part("mv_bay_pins"); _bar = Part("glow_bay_bar"); _l0 = _leafL?.Position ?? default; _r0 = _leafR?.Position ?? default; _p0 = _pins?.Position ?? default; foreach (var n in new[] { "line_bay_l", "line_bay_r" }) if (Part(n) is GeometryInstance3D g) { Door.Lined(g); _lines.Add(g); }
        for (int i = 1; i <= 2; i++) if (Mark($"beacon_{i}") is { } bm) { var s = new SpotLight3D { Name = $"Turn{i}", Position = bm.At.Origin, LightColor = new Color("#ff9a2e"), LightEnergy = 0, SpotRange = 15, SpotAngle = 27, SpotAngleAttenuation = 0.8f, SpotAttenuation = 0.8f, LightSpecular = 0.6f, LightVolumetricFogEnergy = 1.5f, ShadowEnabled = false, Visible = false }; AddChild(s); _beacons.Add((s, Part($"glow_bay_beacon_{i}"))); }
        _bridge = Part("mv_gantry"); _trolley = Part("mv_trolley"); _bridgeHome = _bridge?.Position ?? default; _trolleyHome = _trolley?.Position ?? default;
        for (int i = 0; i < 4; i++) { var c = _c[i] = new Cradle { Sled = Part($"mv_cradle_{i + 1}"), Lever = Part($"mv_lever_{i + 1}"), Lamp = Part($"glow_craft_{i + 1}") }; c.Home = c.Sled?.Position ?? default; c.LeverHome = c.Lever?.Basis ?? Basis.Identity; }
        // the ship's haze would fill a room this size: thin it here
        if (Gfx.Quality != Gfx.Level.Low && Mark("probe_bay") is { } pb) AddChild(new FogVolume { Position = pb.At.Origin, Size = pb.V("size", new Vector3(14, 11, 14)), Shape = RenderingServer.FogVolumeShape.Box, Material = new FogMaterial { Density = -0.0195f, EdgeFade = 0.05f } });
        LoadCraft();
        if (_trolley != null) { _work = new SpotLight3D { Position = new Vector3(-0.30f, -0.06f, 0), RotationDegrees = new Vector3(-90, 0, 0), LightColor = new Color("#fff0dc"), LightEnergy = 9f, SpotRange = 7f, SpotAngle = 42, ShadowEnabled = true, LightSize = 0.05f, LightVolumetricFogEnergy = 0.5f }; _trolley.AddChild(_work); }
        _sparks = StarSide.Sparks(this, new Vector3(6, -2, 8), Vector3.Up, 40, 3f, 0.8f); _open = BayDoor = Wanted(); _bx = _bxWant = _bridgeHome.X; _bz = _bzWant = _trolleyHome.Z;
        if (Shot.I.Arg("fit") != "") for (int i = 1; i <= 4; i++) ShowFit(i, (CraftFit)(i - 1));
        if (Shot.I.Arg("launch") is { Length: > 0 } go) _ = TryLaunch((int)Shot.F(go));
    }

    /// <summary>Review only (--launch 2): send a craft out, put it back, and write down what happened.</summary>
    async Task TryLaunch(int craft)
    {
        await Hold(1.2f); if (Craft(craft) is not { } f) { Shot.I.Log("[hangar] launch: no craft"); return; }
        var c = _c[craft - 1]; var home = f.Position; float t0 = _t; Shot.I.Log($"[hangar] launch {craft}: starts, door {_open:0.00}"); await Launch(craft);
        Shot.I.Log($"[hangar] launch {craft}: over after {_t - t0:0.0} s, gone {c.Gone}, seen {f.Visible}, cradle out {c.Out:0.00}, door {_open:0.00}, held {DoorHeld}"); Return(craft); Shot.I.Log($"[hangar] return {craft}: gone {c.Gone}, seen {f.Visible}, {f.Position.DistanceTo(home):0.000} m from its place");
    }

    void LoadCraft()
    {
        const string path = "res://assets/models/props/descender.glb"; if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } scene) { GD.Print("[hangar] no craft model yet"); return; }
        for (int i = 0; i < 4; i++)
        {
            if (Mark($"craft_{i + 1}") is not { } m) continue; var c = _c[i]; var n = Make(scene, false); var parent = c.Sled ?? this; parent.AddChild(n); n.GlobalTransform = GlobalTransform * m.At * Transform3D.Identity.Scaled(Vector3.One * CraftScale); c.Craft = n;
            foreach (var (f, name) in new[] { (CraftFit.Armoured, "mv_fit_armour"), (CraftFit.DeepSampler, "mv_fit_drill"), (CraftFit.LongStay, "mv_fit_tanks") }) if (n.FindChild(name, true, false) is Node3D p) { c.Fits[f] = p; c.Rest[f] = p.Transform; }
            c.Fit = Game.I != null && Game.I.S.Jobs.Craft.Count > i ? Game.I.S.Jobs.Craft[i] : CraftFit.Standard; foreach (var (f, p) in c.Fits) p.Visible = f == c.Fit;
            if (n.FindChild("body", true, false) is MeshInstance3D { Mesh: not null } hull) for (int k = 0; k < hull.Mesh.GetSurfaceCount(); k++) if (hull.GetSurfaceOverrideMaterial(k) is { } was && (was == Mats.Get("hull") || was == Mats.Get("pale"))) c.Skin.Add((hull, k, was));
            Plate(c);
        }
        foreach (var m in Markers.Values.Where(x => x.Name.StartsWith("craft_rack_"))) { var n = Make(scene, true); AddChild(n); n.Transform = m.At * Transform3D.Identity.Scaled(Vector3.One * CraftScale); _racked.Add(n); }
    }
    /// <summary>One craft, engines cold, wings folded up so it fits between its neighbours.</summary>
    static Node3D Make(PackedScene scene, bool racked)
    {
        var n = scene.Instantiate<Node3D>(); Mats.Dress(n); Still(n, racked); Casters.Give(n, "props_descender");
        if (n.FindChild("mv_wing_s", true, false) is Node3D s) s.RotateZ(Mathf.DegToRad(96)); if (n.FindChild("mv_wing_p", true, false) is Node3D p) p.RotateZ(Mathf.DegToRad(-96)); if (n.FindChild("mv_dish", true, false) is Node3D d) d.Scale = Vector3.One * 0.5f;
        if (racked) foreach (var f in new[] { "mv_fit_armour", "mv_fit_drill", "mv_fit_tanks" }) if (n.FindChild(f, true, false) is Node3D x) x.Visible = false; return n;
    }
    static void Still(Node n, bool racked)
    {
        if (n is GeometryInstance3D g) { if (n.Name.ToString().StartsWith("glow_")) g.Visible = false; else if (racked) { g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.LodBias = 0.5f; } }
        foreach (var c in n.GetChildren()) Still(c, racked);
    }

    /// <summary>The door is shut unless a craft goes through it.</summary>
    static float Wanted() => Shot.I.Arg("bay") is { Length: > 0 } a ? (float)Shot.F(a) : 0;

    /// <summary>Pins first, then the leaves; and home again the other way round. The lines, the lamps over the door and the outer face follow.</summary>
    void Leaves(float d)
    {
        bool heard = Near && IsVisibleInTree(); void Tell(int way, string cue, float db) { if (_way == way) return; _way = way; if (heard && cue != "" && _leafL != null) Sfx.I.At(cue, _leafL, db, 1, 60); }
        if (BayDoor > _open + 0.0005f) { if (_pin < 1) { Tell(1, "bay_unlock", 2); _pin = Mathf.MoveToward(_pin, 1, d / PinTime); } else { Tell(2, "bay_open", 4); _open = Mathf.MoveToward(_open, BayDoor, d / LeafTime); } }
        else if (BayDoor < _open - 0.0005f) { Tell(3, "bay_shut", 3); _open = Mathf.MoveToward(_open, BayDoor, d / LeafTime); }
        else { if (_open <= 0 && _pin > 0) _pin = Mathf.MoveToward(_pin, 0, d / PinTime); if (_way != 0 && (_open > 0 || _pin <= 0)) _way = 0; }
        float gap = Gap, pin = StarSide.Ease(_pin); if (_leafL != null) _leafL.Position = _l0 + new Vector3(0, 0, -Travel * gap); if (_leafR != null) _leafR.Position = _r0 + new Vector3(0, 0, Travel * gap); if (_pins != null) _pins.Position = _p0 + new Vector3(-PinBack * pin, 0, 0);
        bool on = Warn || _way != 0; _warn = Mathf.MoveToward(_warn, on ? 1 : 0, d * 1.6f); _turn += d * 2.6f; _lit = Mathf.Lerp(_lit, on ? 1.9f : _open > 0 ? 1.1f : 0.42f, 1 - Mathf.Exp(-d * 3)); _run = Mathf.MoveToward(_run, on && _open <= 0 ? 1 : 0, d * 2); foreach (var g in _lines) { g.SetInstanceShaderParameter(Nm.Of("level"), _lit); g.SetInstanceShaderParameter(Nm.Of("run"), _run); }
        StarSide.Level(_bar, 0.22f + _warn * (1.1f + 0.6f * Mathf.Sin(_t * 7.5f))); for (int i = 0; i < _beacons.Count; i++) { var (s, glow) = _beacons[i]; s.Visible = _warn > 0.01f && Near; s.LightEnergy = 26 * _warn; s.Basis = new Basis(Vector3.Up, (i == 0 ? 1 : -1) * _turn + i * 1.4f) * new Basis(Vector3.Right, -0.42f); StarSide.Level(glow, 0.12f + 2.6f * _warn); }
        Exterior.I?.Bay(gap, pin, _lit, _run, _warn);
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d; if (!DoorHeld) BayDoor = Wanted();
        Keep_(); Leaves(d);
        for (int i = 0; i < 4; i++)
        {
            var c = _c[i]; c.Out = Mathf.MoveToward(c.Out, c.Want, d * 0.26f); if (c.Sled != null) c.Sled.Position = c.Home + new Vector3(5.3f * StarSide.Ease(c.Out), 0, 0); c.LeverAt = Mathf.Lerp(c.LeverAt, c.Notch, 1 - Mathf.Exp(-d * 14)); if (c.Lever != null) c.Lever.Basis = c.LeverHome * new Basis(Vector3.Right, Mathf.DegToRad(-34 + 23 * c.LeverAt)); c.Pop = Mathf.MoveToward(c.Pop, 0, d * 2.2f);
            Pose(c); StarSide.Level(c.Lamp, c.Gone ? 0.05f : c.Fit == CraftFit.Standard ? 0.35f : 0.9f + 0.3f * c.Pop);
        }
        Tend(d);
    }

    // The glass looks down on the tails, where a fit would hardly show. In its cradle an armoured craft wears dark plate all over, the drill stands
    // up over the nose and the tanks ride high. All of it settles to the true shape as the cradle runs out to the door.
    static void Plate(Cradle c) { foreach (var (m, i, was) in c.Skin) if (IsInstanceValid(m)) m.SetSurfaceOverrideMaterial(i, c.Fit == CraftFit.Armoured ? Mats.Get("dark") : was); }
    static void Pose(Cradle c)
    {
        if (!c.Fits.TryGetValue(c.Fit, out var f) || !c.Rest.TryGetValue(c.Fit, out var r)) return; float k = 1 - StarSide.Ease(c.Out); bool drill = c.Fit == CraftFit.DeepSampler;
        var lift = drill ? new Vector3(0, 1.53f * k, -0.15f * k - 1.6f * Mathf.Sin(Mathf.Pi * k)) : c.Fit == CraftFit.LongStay ? new Vector3(0, 0.60f * k, 0) : Vector3.Zero;
        f.Transform = new Transform3D(r.Basis * new Basis(Vector3.Right, Mathf.DegToRad(drill ? 104 * k : 0)) * Basis.FromScale(Vector3.One * (1 + 0.10f * c.Pop * c.Pop)), r.Origin + lift);
    }

    Sfx.Lead? _crane;
    // the bridge drifts from craft to craft, stopping to work
    void Tend(float d)
    {
        if (_bridge == null || _trolley == null) return;
        if (_ride) { _bridge.Position = _bridgeHome with { X = _bx }; _trolley.Position = _trolleyHome with { Z = _bz }; return; }
        if (Attend is >= 1 and <= 4) { _bxWant = _c[Attend - 1].Home.X + 0.5f; _bzWant = _c[Attend - 1].Home.Z - _bridgeHome.Z; }
        else if (Mathf.Abs(_bx - _bxWant) < 0.02f && Mathf.Abs(_bz - _bzWant) < 0.02f && (_wait -= d) <= 0) { _wait = _r.RandfRange(4, 9); int k = _r.RandiRange(0, 3); _bxWant = _c[k].Home.X + _r.RandfRange(-1.4f, 0.8f); _bzWant = _c[k].Home.Z - _bridgeHome.Z + _r.RandfRange(-0.4f, 0.4f); if (_sparks != null && Near && _r.Randf() < 0.5f && _c[k].Craft != null) { _sparks.GlobalPosition = _trolley.GlobalPosition - new Vector3(0, 1.5f, 0); _sparks.Restart(); } }
        float x0 = _bx, z0 = _bz; _bx = Mathf.MoveToward(_bx, _bxWant, d * 0.55f * Mathf.Clamp(Mathf.Abs(_bx - _bxWant) * 2 + 0.08f, 0, 1)); _bz = Mathf.MoveToward(_bz, _bzWant, d * 0.8f * Mathf.Clamp(Mathf.Abs(_bz - _bzWant) * 2 + 0.08f, 0, 1)); _bridge.Position = _bridgeHome with { X = _bx }; _trolley.Position = _trolleyHome with { Z = _bz };
        if (Near && d > 0) { float v = new Vector2(_bx - x0, _bz - z0).Length() / d; (_crane ??= Sfx.I.Led("crane_run", _bridge, 2, 26, 3, 2.5f)).Set(Mathf.Clamp(v / 0.5f, 0, 1), 0.88f + 0.2f * v); }
    }
}
