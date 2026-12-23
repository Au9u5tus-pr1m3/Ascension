using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// The launch bay seen through thick glass. Loads the craft into their cradles, runs the travelling bridge above them,
/// and offers the hangar job its levers, fits, cradles and door. Craft are numbered 1 to 4.
/// </summary>
[Module("hangar")]
public partial class Hangar : ArkModule
{
    public static Hangar? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    /// <summary>Craft are drawn at this share of their full size so the bay holds sixteen.</summary>
    public const float CraftScale = 0.58f;
    /// <summary>0 shut, 1 fully raised. Eases by itself.</summary>
    public float BayDoor { get; set; }
    /// <summary>Set true to stop the door following the story by itself.</summary>
    public bool DoorHeld { get; set; }
    /// <summary>Which craft the travelling bridge tends, or 0 to let it wander.</summary>
    public int Attend { get; set; }
    /// <summary>Raised when a lever has been put to a new notch: craft, notch.</summary>
    public event Action<int, int>? LeverMoved;

    sealed class Cradle { public Node3D? Sled, Craft, Lever; public Vector3 Home; public Basis LeverHome; public float Out, Want, LeverAt; public int Notch; public CraftFit Fit = CraftFit.Standard; public readonly Dictionary<CraftFit, Node3D> Fits = new(); public float Pop; public Node3D? Lamp; public bool Gone, Busy; public float Kick; public readonly Dictionary<CraftFit, Transform3D> Rest = new(); public readonly List<(MeshInstance3D M, int I, Material Was)> Skin = new(); }
    readonly Cradle[] _c = new Cradle[4]; Node3D? _door, _bridge, _trolley; Vector3 _doorHome, _bridgeHome, _trolleyHome; float _t, _open, _bx, _bz, _wait, _bxWant, _bzWant; bool _doorMoving; SpotLight3D? _work; GpuParticles3D? _sparks; readonly RandomNumberGenerator _r = new() { Seed = 41 }; readonly List<Node3D> _racked = new();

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
    /// <summary>Raise the door, run the cradle out and let the craft go.</summary>
    public async Task Launch(int craft)
    {
        if (craft is < 1 or > 4 || _c[craft - 1].Gone || _c[craft - 1].Busy) return; var c = _c[craft - 1]; c.Busy = true; DoorHeld = true; BayDoor = 1; try
        {
            await Hold(2.5f); Sfx.I.At("cradle_clear", c.Sled ?? this, 2, 1, 26); SlideCradle(craft, 1); await Hold(4.2f); if (c.Craft is { } f) { Sfx.I.At("craft_launch", f, 2, 1, 30); float v = 0.6f, x = 0; var home = f.Position; while (x < 160) { float d = (float)GetProcessDeltaTime(); v += d * (6 + x * 0.5f); x += v * d; f.Position = home + new Vector3(x, 0.02f * x, 0); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } f.Visible = false; f.Position = home; c.Gone = true; }
            SlideCradle(craft, 0); await Hold(4); c.Busy = false; DoorHeld = _c.Any(x => x.Busy);
        }
        catch (ObjectDisposedException) { }
    }
    /// <summary>Put a launched craft back in its cradle.</summary>
    public void Return(int craft) { if (craft is < 1 or > 4) return; var c = _c[craft - 1]; c.Gone = false; if (c.Craft != null) c.Craft.Visible = true; }
    async Task Hold(float s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _door = Part("mv_bay_door"); _bridge = Part("mv_gantry"); _trolley = Part("mv_trolley"); _doorHome = _door?.Position ?? default; _bridgeHome = _bridge?.Position ?? default; _trolleyHome = _trolley?.Position ?? default;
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

    /// <summary>The door stands open at Neptune and while teams are down; it is shut while the ship is under way.</summary>
    static float Wanted() => Shot.I.Arg("bay") is { Length: > 0 } a ? (float)Shot.F(a) : Game.I == null ? 0.8f : Game.I.Stage switch { <= Stage.Plot => 0.8f, Stage.Arrival or Stage.Survey or Stage.Recall => 1f, >= Stage.Home => 0.8f, _ => 0f };

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d; if (!DoorHeld) BayDoor = Wanted();
        bool going = Mathf.Abs(_open - BayDoor) > 0.001f; if (going != _doorMoving) { _doorMoving = going; if (_door != null && Near && IsVisibleInTree()) Sfx.I.At(going ? "hatch_open" : "cradle_seal", _door, 0, 0.55f, 40); }
        _open = Mathf.MoveToward(_open, BayDoor, d * 0.16f); if (_door != null) _door.Position = _doorHome + new Vector3(0, 6.75f * StarSide.Ease(_open), 0);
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
        if (Attend is >= 1 and <= 4) { _bxWant = _c[Attend - 1].Home.X + 0.5f; _bzWant = _c[Attend - 1].Home.Z - _bridgeHome.Z; }
        else if (Mathf.Abs(_bx - _bxWant) < 0.02f && Mathf.Abs(_bz - _bzWant) < 0.02f && (_wait -= d) <= 0) { _wait = _r.RandfRange(4, 9); int k = _r.RandiRange(0, 3); _bxWant = _c[k].Home.X + _r.RandfRange(-1.4f, 0.8f); _bzWant = _c[k].Home.Z - _bridgeHome.Z + _r.RandfRange(-0.4f, 0.4f); if (_sparks != null && Near && _r.Randf() < 0.5f && _c[k].Craft != null) { _sparks.GlobalPosition = _trolley.GlobalPosition - new Vector3(0, 1.5f, 0); _sparks.Restart(); } }
        float x0 = _bx, z0 = _bz; _bx = Mathf.MoveToward(_bx, _bxWant, d * 0.55f * Mathf.Clamp(Mathf.Abs(_bx - _bxWant) * 2 + 0.08f, 0, 1)); _bz = Mathf.MoveToward(_bz, _bzWant, d * 0.8f * Mathf.Clamp(Mathf.Abs(_bz - _bzWant) * 2 + 0.08f, 0, 1)); _bridge.Position = _bridgeHome with { X = _bx }; _trolley.Position = _trolleyHome with { Z = _bz };
        if (Near && d > 0) { float v = new Vector2(_bx - x0, _bz - z0).Length() / d; (_crane ??= Sfx.I.Led("crane_run", _bridge, 2, 26, 3, 2.5f)).Set(Mathf.Clamp(v / 0.5f, 0, 1), 0.88f + 0.2f * v); }
    }
}
