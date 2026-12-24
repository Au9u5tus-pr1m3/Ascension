using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>Whoever is out on the ground: where he or it stands, and how it goes.</summary>
public interface ILandOne { Vector3 Feet { get; } LandRun Run { get; } bool Covered { get; } }

/// <summary>
/// The ground through the eyes of one of the team's machines, while he himself stands at the table in the lab. The world, the weather and the rules are the same as on foot;
/// only the body is another. Begins and ends on black, leaves through <see cref="Done"/>.
/// </summary>
public abstract partial class LandEyes : Node3D, ILandOne
{
    public LandWorld World = null!; public LandRun Run { get; protected set; } = null!; public LandData D = null!; public SurveyData Kinds = null!; public LandingOrder Order = null!; public LandHud Sight = null!; protected LandFx Fx = null!; protected readonly List<LandThing> Things = new(); protected List<LandPlace> Places = new(); protected LandWay Way = null!; protected Camera3D Cam = null!; protected ShaderMaterial Lens = null!; protected ColorRect Glass = null!;
    CanvasLayer _over = null!; protected float T, Loss, LossTo, Open_, OpenTo = 1; protected float Yaw, Pitch; public abstract Vector3 Feet { get; } public virtual bool Covered => false; protected readonly TaskCompletionSource<LandTale> _done = new(); public Task<LandTale> Done => _done.Task; protected bool Live; protected readonly HashSet<LandThing> Seen = new(); protected readonly Dictionary<LandThing, LandHud.Mark> MarkOf = new(); protected Relief R => World.Land; protected double Seconds = 120;
    protected abstract How Kind { get; }
    /// <summary>For tests: where it looks, whether it is his to steer yet, and whether it is over.</summary>
    public (float Yaw, float Pitch) Gaze => (Yaw, Pitch); public bool Sees => Live && Open_ > 0.5f; public abstract bool Over { get; }
    /// <summary>For tests: a script steers.</summary>
    public static bool Auto;

    public virtual void Begin()
    {
        ProcessPriority = 25; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; var (finds, places) = LandFinds.Place(R, Order, D, Kinds); LandFinds.Settle(finds, World.Stands, R); Places = places; Way = new LandWay(R, R.Sea > -900 ? R.Sea + R.Tide * 0.2f : -1000, 0.85f, World.Stands); foreach (var f in finds) { var t = LandThing.Make(f, World.Look, R); AddChild(t); t.Use.Enabled = false; Things.Add(t); }
        Fx = new LandFx { Visit = this, World = World }; AddChild(Fx); Cam = new Camera3D { Fov = 82, Near = 0.04f, Far = 60000, Environment = World.Env, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(Cam); Cam.AddChild(new AudioListener3D()); bool high = Kind == How.Drone; _beam = new SpotLight3D { LightColor = new Color("#ffe3c4"), LightEnergy = 0, SpotRange = high ? 120 : 28, SpotAngle = high ? 38 : 44, SpotAngleAttenuation = 1.7f, SpotAttenuation = 0.5f, LightSpecular = 0.7f, ShadowEnabled = true, ShadowBias = 0.05f, ShadowNormalBias = 1.2f, LightVolumetricFogEnergy = 0, Visible = false, Position = new Vector3(0.07f, high ? 0.10f : -0.06f, 0.02f) }; Cam.AddChild(_beam);
        _over = new CanvasLayer { Layer = 30 }; AddChild(_over); Lens = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/land/eye.gdshader") }; Glass = new ColorRect { Material = Lens, MouseFilter = Control.MouseFilterEnum.Ignore }; _over.AddChild(Glass); Glass.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Sight = new LandHud { Run = Run, Feet = () => Feet, Yaw = () => Yaw, Shown = 1, Map = LandMap.Draw(R, World.Kind), Machine = Kind }; Hud.I.AddChild(Sight); AddChild(new LandSounds { World = World, Ear = () => Cam.GlobalPosition });
    }
    SpotLight3D _beam = null!; protected readonly PhysicsShapeQueryParameters3D _q = new() { CollisionMask = 1 };
    public override void _ExitTree() { if (IsInstanceValid(Sight)) Sight.QueueFree(); }
    public virtual void Start() { Live = true; Cam.MakeCurrent(); World.Look.HasFeet = 0; }
    protected float Dt => Mathf.Min(LandTime.Of(this), 0.05f); protected SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); protected async Task Wait(float s) { while (s > 0 && IsInsideTree()) { s -= LandTime.Of(this); await Frame(); } }
    protected bool Hits(Vector3 a, Vector3 b) => GetWorld3D().DirectSpaceState.IntersectRay(new PhysicsRayQueryParameters3D { From = a, To = b, CollisionMask = 1 }).Count > 0;
    protected LandHud.Mark Mark_(LandThing t, bool known) { var f = t.Spot.Find; if (!MarkOf.TryGetValue(t, out var m)) { MarkOf[t] = m = new() { At = t.Heart, Find = true }; Sight.Marks.Add(m); } float w = LandWords.Worth(f); m.Worth = !known ? -1 : f.Nature == Nature.Inert ? 0 : w < 0.34f ? 1 : w < 0.67f ? 2 : 3; m.Bites = known && f.Nature == Nature.Danger; m.Tint = !known ? Hud.Amber : f.Nature == Nature.Danger ? Hud.Alert : f.Nature == Nature.Useful ? new Color(0.76f, 0.88f, 0.30f) : Hud.Dim; m.Text = known ? LandWords.Name(f, Kinds) : ""; return m; }

    public override void _Input(InputEvent e) { if (Live && !Auto && e is InputEventMouseMotion m && Pointer.Mode == Input.MouseModeEnum.Captured) Turn(-m.Relative.X * 0.0021f * Settings.Look, -m.Relative.Y * 0.0021f * Settings.Look * (Settings.InvertY ? -1 : 1)); }
    protected virtual void Turn(float yaw, float pitch) { Yaw += yaw; Pitch = Mathf.Clamp(Pitch + pitch, -1.2f, 1.0f); }

    /// <summary>The weather and what comes with it, as on foot.</summary>
    protected void Weather(float d)
    {
        var L = World.Look; float k = 1 - Mathf.Exp(-d * 0.8f); L.Storm = Mathf.Lerp(L.Storm, Run.Storm, k); L.Wind = Mathf.Lerp(L.Wind, Run.Wind, k); L.Cover = Mathf.Lerp(L.Cover, 0.42f + 0.5f * Run.Storm, k); L.Rain = Mathf.Lerp(L.Rain, Run.Rain, k); L.Murk = Mathf.Lerp(L.Murk, Run.Murk, k); L.Dark = Mathf.Lerp(L.Dark, Run.Dark, k); L.Chill = Mathf.Lerp(L.Chill, Run.Chill, k); World.TideNow = Mathf.Lerp(World.TideNow, Run.Tide, k * 0.5f); World.Worry = Mathf.Lerp(World.Worry, Run.Danger, k); World.Sunk = Relief.Ease(0.10f, 0.96f, Run.Danger); World.Front = Run.Of(Hazard.Storm) != null || World.Burning ? Relief.Ease(0.10f, Run.W.Worse + 0.06f, Run.Danger) : 0.35f * Run.Danger;
        // its own light, as the day goes
        float dark = Relief.Ease(0.12f, 0.75f, World.Gloom); _beam.Visible = dark > 0.01f; _beam.LightEnergy = dark * (World.Burning ? 3.2f : World.Airless ? 1.0f : 1.5f) * (Kind == How.Drone ? 2.4f : 1.1f); World.Gain = Mathf.Lerp(World.Gain, 1 + 0.8f * dark, 1 - Mathf.Exp(-d * 1.2f));
        while (Run.Notes.TryDequeue(out var a)) Heard(a);
    }
    protected virtual void Heard(LandNote a)
    {
        if (a.What == "hurt" || a.What == "landed" || a.What == "sting") { Sight.Hurt(); Fx.Hurt(0.18f); Loss = Mathf.Max(Loss, 0.55f); } else if (a.What == "met") { if (!LandTalk.Any("ld_met_" + ((Hazard)a.Id).ToString().ToLowerInvariant(), false, true)) LandTalk.Any("ld_again"); } else if (a.What.StartsWith("warn_")) { var s = Run.Strikes.Find(x => x.Id == a.Id); if (s != null) { Fx.Coming(s); Sight.Warn(); } } else if (a.What.StartsWith("hit_")) { var s = Run.Strikes.Find(x => x.Id == a.Id); if (s != null) { Fx.Strike(s); Loss = Mathf.Max(Loss, 0.35f * Mathf.Clamp(1 - Feet.DistanceTo(new Vector3(s.X, Feet.Y, s.Z)) / 45, 0, 1)); } } else if (a.What == "stage" && (LandStage)a.Id is LandStage.Warning or LandStage.Worse) { LandTalk.Any("lk_weather"); Sight.Warn(); Sfx.I.Play("land_warn", -6); }
    }
    protected void See(float d)
    {
        T += d; Loss = Mathf.MoveToward(Loss, LossTo, d * (LossTo > Loss ? 0.8f : 1.1f)); Open_ = Mathf.MoveToward(Open_, OpenTo, d * 1.3f); Lens.SetShaderParameter(Nm.Of("loss"), Loss); Lens.SetShaderParameter(Nm.Of("clock"), T); Lens.SetShaderParameter(Nm.Of("open_"), Open_ * Open_);
    }
    protected LandTale Tale(LandEnd end, IEnumerable<Find> got) => new() { How = Kind, End = end, Brought = end == LandEnd.Fell ? new() : got.ToList(), Lost = end == LandEnd.Fell ? got.ToList() : new(), Marked = Things.Where(t => Seen.Contains(t) && !t.Spot.Gone && !t.Spot.Extra).Select(t => t.Spot.Find).ToList(), Met = Run.Met.ToList(), Seconds = Run.Time - _began, Harm = 1 - Mathf.Clamp(Run.Body, 0, 1), Extra = Things.Where(t => t.Spot.Extra).Select(t => t.Spot.Find).ToHashSet() }; protected double _began;
}

/// <summary>
/// The team's crawler from its own eye, a hand above the ground. He picks the way: over the stones or round them, through the water or not. The good thing lies deep, and the weather is on its way.
/// </summary>
public partial class LandGuide : LandEyes
{
    /// <summary>For tests: the good way to what it is after, and whether the drill is set.</summary>
    public List<(float X, float Z)> Route() => Way.Find(_m.Where.X, _m.Where.Z, _goal.GlobalPosition.X, _goal.GlobalPosition.Z); public Vector3 Target => _goal.GlobalPosition; public bool Drilling => _drilling; public override bool Over => _over;
    protected override How Kind => How.Crawler; LandMachine _m = null!; LandThing _goal = null!; float _charge = 1, _look, _slip, _bob; Vector3 _v; bool _drilling, _over, _crossed; LandStrider? _great; float _roll; LandHud.Mark _gm = null!; public override Vector3 Feet => _m.Where; List<(float X, float Z)> _auto = new(); float _stuck, _route = 1; Vector3 _wasAt; float _side; double _lit;

    public override void Begin()
    {
        Seconds = D.Crawler.Seconds; Run = new LandRun(D, Order, Seconds / 0.72); Run.Skip(0.28f); _began = Run.Time; base.Begin(); _m = LandMachine.Make(World, 7); AddChild(_m); _m.Driven = true; _m.Use.Enabled = false; _m.Headless();
        // where it is, and what it is after: far enough that the straight way is not the best one
        var g = new Rng(Rng.Mix(Order.GroundSeed, "guide")); var deep = Things.Where(t => t.Spot.Find.Deep && !t.Spot.Extra).ToList(); if (deep.Count == 0) deep = Things.Where(t => !t.Spot.Extra).OrderByDescending(t => t.Spot.Find.Value).Take(2).ToList(); if (deep.Count == 0) deep = Things.ToList(); _goal = deep.OrderByDescending(t => t.Spot.Find.Marked ? 1 : 0).ThenByDescending(t => t.Spot.Find.Value).First(); Vector3 at = default; float best = 1e9f; var to = _goal.GlobalPosition; for (int i = 0; i < 60; i++)
        {
            double a = g.Range(0, Math.PI * 2), r = g.Range(85, 135); float x = to.X + (float)(Math.Cos(a) * r), z = to.Z + (float)(Math.Sin(a) * r); if (x * x + z * z > 400 * 400) continue; var (gx, gz) = R.Grade(x, z, 1.5f); if (gx * gx + gz * gz > 0.12f || R.Pool(x, z) != null || R.Sea > -900 && R.Near(x, z) < R.Sea + R.Tide + 0.6f) continue; var w = Way.Find(x, z, to.X, to.Z); if (w.Count == 0) continue; float l = 0, px = x, pz = z; foreach (var (u, v) in w) { l += MathF.Sqrt((u - px) * (u - px) + (v - pz) * (v - pz)); px = u; pz = v; } float s = MathF.Abs(l - 150) - (l / (float)r - 1) * 30; if (s < best) { best = s; at = new Vector3(x, 0, z); _route = l; }
        }
        if (best > 1e8f) at = to + new Vector3(60, 0, 60); var face = (to - at) with { Y = 0 }; _m.Place(at, face.Normalized()); Yaw = Mathf.Atan2(-face.X, -face.Z); _gm = new LandHud.Mark { At = to + Vector3.Up * 1.2f, Shape = 1, Text = "Deep", Always = true, Tint = Hud.Amber }; Sight.Marks.Add(_gm); Sight.Charge = 1; Look(0);
    }
    public override void Start() { base.Start(); LandSign.Goal("Reach the deep one", "Pick the way: gentle ground is cheap, steep ground is not"); LandSign.Hint("[walk]  walk     [hurry]  faster     [leave]  give it back"); LandTalk.Now("lk_crawl"); _wasAt = _m.Where; if (Auto) _auto = Way.Find(_m.Where.X, _m.Where.Z, _goal.GlobalPosition.X, _goal.GlobalPosition.Z); }

    public override void _Process(double delta)
    {
        float d = (float)delta; See(d); if (!Live) { Look(d); return; } var f = _m.Where; var L = World.Look; L.Feet = f; Run.Step(d, new LandSense { X = f.X, Y = f.Y, Z = f.Z, Speed = _v.Length(), Aboard = false, Sheltered = false, Wade = 0, Loud = 0.3f }); Weather(d); Fx.Step(d, f); if (!_drilling && !_over) Drive(d, f); else if (!_creep) _m.Wish = Vector3.Zero; Sight.Charge = _charge; Look(d); Near(f);
        if (!_crossed && World.Kind == WorldKind.Living && f.DistanceTo(_goal.GlobalPosition) < _route * 0.62f) Cross(f);
        if (_great != null && IsInstanceValid(_great)) { float near = _great.Where.DistanceTo(f); if (_great.Fell_ && near < 120) { _shake = Mathf.Max(_shake, 0.05f * Mathf.Clamp(1 - near / 110, 0, 1)); LandEar.At("land_thud", this, _great.Where with { Y = f.Y }, 6, 0.5f, 30); _great.Fell_ = false; } }
        if (_over) return; if (Run.Body <= 0.02f || Run.Time > Run.Long) _ = Finish(LandEnd.Fell, "lk_lost"); else if (_charge <= 0) _ = Finish(LandEnd.CalledOff, "lk_flat"); else if (LandKeys.Leave && !_drilling) _ = Ask();
    }
    float _shake; readonly FastNoiseLite _n = new() { Frequency = 1 };
    void Look(float d)
    {
        // the eye rides on the body: it tips with it, and every step comes through
        var b = _m.Eye; _shake = Mathf.MoveToward(_shake, 0, d * 0.06f); float q = _shake + Fx.Shake + (_drilling ? 0.006f : 0); var up = _m.Body.GlobalBasis.Y; _roll = Mathf.LerpAngle(_roll, Mathf.Asin(Mathf.Clamp(up.Dot(new Basis(Vector3.Up, Yaw).X), -0.6f, 0.6f)) * -0.75f, 1 - Mathf.Exp(-d * 6)); float tip = Mathf.Asin(Mathf.Clamp(up.Dot(new Basis(Vector3.Up, Yaw).Z), -0.7f, 0.7f)) * 0.6f; var o = b.Origin + _m.Body.GlobalBasis * new Vector3(0, 0.07f, -0.16f) + new Vector3(_n.GetNoise2D(T * 23, 0), _n.GetNoise2D(T * 25, 40), _n.GetNoise2D(T * 21, 80)) * q; var look = Basis.FromEuler(new Vector3(Mathf.Clamp(Pitch + tip, -1.3f, 1.2f), Yaw, _roll)); Cam.GlobalTransform = new Transform3D(look, o);
        // while it drills he looks through the eye under its belly: past the drill at the thing itself
        if (_belly) { var m = _m.Body.GlobalTransform; var at = m * new Vector3(0.20f, -0.10f, 0.60f) + new Vector3(_n.GetNoise2D(T * 31, 0), _n.GetNoise2D(T * 33, 40), _n.GetNoise2D(T * 29, 80)) * (0.004f + q); Cam.GlobalTransform = new Transform3D(Basis.LookingAt((m * new Vector3(-0.05f, -0.56f, -0.45f) - at).Normalized(), Vector3.Up), at); }
    }
    bool _belly, _creep; OmniLight3D? _under;
    protected override void Turn(float yaw, float pitch) { base.Turn(yaw, pitch); Pitch = Mathf.Clamp(Pitch, -0.9f, 0.8f); }

    void Drive(float d, Vector3 f)
    {
        var i = Auto ? Script(f, d) : Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")); var stick = Pads.Look; if (stick.LengthSquared() > 0.0001f) Turn(-stick.X * d * 2.2f, -stick.Y * d * 1.5f); bool run = Auto || Pads.Hurry; var want = new Basis(Vector3.Up, Yaw) * new Vector3(i.X, 0, i.Y); float top = D.Crawler.Speed * (run ? 1.75f : 1), climb = 0, wade = 0;
        if (want.LengthSquared() > 0.01f)
        {
            want = want.Normalized(); var (gx, gz) = R.Grade(f.X, f.Z, 0.9f); climb = gx * want.X + gz * want.Z; float cross = Mathf.Abs(gx * want.Z - gz * want.X); if (climb > 0.95f) { top = 0; if ((_slip -= d) < 0) { _slip = 1.2f; Sight.Hurt(); Run.Sting(0.35f); _shake = 0.02f; LandTalk.Any("lk_steep"); } } else top *= 1 - 0.62f * Mathf.Clamp((climb - 0.20f) / 0.7f, 0, 1); if (cross > 0.8f) top *= 0.6f;
            var top_ = R.Pool(f.X, f.Z) ?? -1000; float sea = World.Look.HasSea ? World.SeaNow : -1000, ground = R.Near(f.X, f.Z); wade = Mathf.Max(0, Mathf.Max(top_, ground < sea ? sea : -1000) - ground); var ahead = f + want * 1.1f; float deep = Mathf.Max(R.Pool(ahead.X, ahead.Z) ?? -1000, sea) - R.Near(ahead.X, ahead.Z); if (deep > 0.75f || R.Fire && (R.Pool(ahead.X, ahead.Z) != null || R.Pool(f.X + want.X * 0.5f, f.Z + want.Z * 0.5f) != null)) { top = 0; LandTalk.Any(R.Fire ? "lk_hot" : "lk_deep"); } else top *= 1 - 0.5f * Mathf.Clamp(wade / 0.6f, 0, 1);
            // stones stand in the way
            var from = _m.Body.GlobalPosition + new Vector3(0, 0.05f, 0); bool Free(Vector3 way) { var q = _q; q.Shape = _ball; q.Transform = new Transform3D(Basis.Identity, from); q.Motion = way * 0.5f; var o = GetWorld3D().DirectSpaceState.CastMotion(q); return o.Length == 0 || o[0] > 0.95f; } if (top > 0 && !Free(want)) { var a = want.Rotated(Vector3.Up, 0.9f); var b = want.Rotated(Vector3.Up, -0.9f); if (Free(a)) want = a; else if (Free(b)) want = b; else top = 0; }
        }
        else top = 0; _v = _v.Lerp(want * top, 1 - Mathf.Exp(-d * 4)); if (top == 0) _v = _v.MoveToward(Vector3.Zero, d * 3); _m.Wish = _v; _m.Face(new Basis(Vector3.Up, Yaw) * Vector3.Forward, 1.5f); float sp = _v.Length(); _charge -= d * (0.0011f + sp * 0.0030f * (1 + 2.6f * Mathf.Max(0, climb)) * (run ? 1.35f : 1) * (1 + 1.5f * Mathf.Clamp(wade / 0.4f, 0, 1))) / D.Crawler.Charge; if (_charge < 0.25f) LandTalk.Once("lk_low");
    }
    readonly SphereShape3D _ball = new() { Radius = 0.40f };
    Vector2 Script(Vector3 f, float d)
    {
        if (_auto.Count == 0) return Vector2.Zero; while (_auto.Count > 1 && new Vector2(_auto[0].X - f.X, _auto[0].Z - f.Z).Length() < 2.4f) _auto.RemoveAt(0); var v = new Vector2(_auto[0].X - f.X, _auto[0].Z - f.Z); Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-v.X, -v.Y), 1 - Mathf.Exp(-d * 2)); Pitch = Mathf.Lerp(Pitch, -0.05f, d); if ((_stuck += d) > 1.5f) { _side = f.DistanceTo(_wasAt) < 0.5f ? (_side == 0 ? 1 : -_side) : 0; _wasAt = f; _stuck = 0; } return new Vector2(_side, -1).Normalized();
    }

    void Near(Vector3 f)
    {
        foreach (var t in Things) { if (t == _goal || Seen.Contains(t)) continue; float l = t.GlobalPosition.DistanceTo(f); if (l < 14 && !MarkOf.ContainsKey(t)) Mark_(t, false); if (l < 4.5f) { Seen.Add(t); Mark_(t, true); Sfx.I.Play("land_read", -12); } } float away = new Vector2(_goal.GlobalPosition.X - f.X, _goal.GlobalPosition.Z - f.Z).Length(); if (_drilling || _over) return; if (away < 2.1f) { LandSign.Ask(Hud.Click, "Set the drill"); if (Auto || LandKeys.Clicked) _ = Drill(); } else LandSign.NoAsk();
    }
    async Task Drill()
    {
        _drilling = true; LandSign.NoAsk(); LandTalk.Now("lk_drill"); _creep = true; for (float u = 0; u < 3 && IsInsideTree() && !_over; u += LandTime.Of(this)) { var v = (_goal.GlobalPosition - _m.Where) with { Y = 0 }; float l = v.Length(), k = 1 - Mathf.Exp(-LandTime.Of(this) * 3); _m.Face(v, 2.2f); _m.Wish = l > 1.25f ? v / l * 0.8f : Vector3.Zero; Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-v.X, -v.Z), k); Pitch = Mathf.Lerp(Pitch, -0.42f, k); if (l < 1.3f && u > 1.1f) break; await Frame(); }
        _creep = false; _m.Wish = Vector3.Zero; if (_over || !IsInsideTree()) return; Loss = 0.7f; Sfx.I.Play("land_card", -8); _belly = true; _under = new OmniLight3D { LightColor = new Color("#ffd9ae"), LightEnergy = 0.9f, OmniRange = 3, Position = new Vector3(0, -0.22f, 0.25f) }; _m.Body.AddChild(_under); LandSign.Goal("Hold the drill true", "Keep the bubble in the ring until the core is out");
        bool ok = await LandCrew.Steady(Sight, _m, this, () => _over || !IsInsideTree(), D.Crawler.Drill, Auto); if (_over || !IsInsideTree()) return; _belly = false; Loss = 0.6f; _under?.QueueFree(); _under = null; if (ok) { _goal.Spot.Gone = true; _goal.Leave(); Sfx.I.Play("land_stow", -4); Hud.I.Toast(LandWords.Name(_goal.Spot.Find, Kinds) + " · in the rack", 4); await Finish(LandEnd.Home, "lk_core"); } else { _drilling = false; LandSign.Goal("Reach the deep one"); }
    }
    /// <summary>A great one walks across in front of it, near enough to feel.</summary>
    void Cross(Vector3 f)
    {
        _crossed = true; var way = ((_goal.GlobalPosition - f) with { Y = 0 }).Normalized(); var side = new Vector3(-way.Z, 0, way.X) * (GD.Randf() < 0.5f ? 1 : -1); var mid = f + way * 34; _great = LandStrider.Great(World, 25, 6.2f, mid + side * 82, mid - side * 30, mid - side * 260); _great.Near_ = 5; AddChild(_great); LandTalk.Now("lk_great", 3);
    }
    async Task Ask() { Live = false; _m.Wish = Vector3.Zero; int a = await Choose.Ask("Give it back to the team?", new("Give it back", "They will find their own way, more slowly."), new("Go on", "It is yours a little longer.")); if (!IsInsideTree()) return; Live = true; if (a == 0) await Finish(LandEnd.CalledOff, "lk_back"); }
    async Task Finish(LandEnd e, string line)
    {
        if (_over) return; _over = true; LandSign.Goal(""); LandSign.NoAsk(); LandSign.Hint(""); LandTalk.Now(line); if (e == LandEnd.Fell) { LossTo = 1; Sfx.I.Play("land_fall", -4); await Wait(2.4f); } else await Wait(e == LandEnd.Home ? 3.6f : 1.6f); OpenTo = 0; await Wait(0.8f); await Hud.I.Fade(1, 0.4f); Live = false; _done.TrySetResult(Tale(e, _goal.Spot.Gone ? new[] { _goal.Spot.Find } : Array.Empty<Find>()));
    }
}

/// <summary>Two minutes in the air over the place, with the scout drone: find what is dangerous, mark what is worth a crew's while, and be back before the wind takes it.</summary>
public partial class LandScout : LandEyes
{
    /// <summary>For tests: how much is marked, whether the ring lies on something, and the nearest thing that it has not looked at.</summary>
    public int Marked => Seen.Count + _perils.Count(p => p.Known); public bool Rests => _aim != null; public override bool Over => _over; public Vector3? Unseen() { var l = Things.Where(t => !Seen.Contains(t)).Select(t => t.Heart).Concat(_perils.Where(p => !p.Known).Select(p => p.At + Vector3.Up)).OrderBy(p => p.DistanceTo(_at)).ToList(); return l.Count == 0 ? null : l[0]; }
    protected override How Kind => How.Drone; Vector3 _at, _v; float _charge = 1, _hold, _bank, _nod; bool _over; public override Vector3 Feet => _at; sealed class Peril { public Hazard Kind; public Vector3 At; public LandHud.Mark Mark = null!; public bool Known; } readonly List<Peril> _perils = new(); object? _aim; AudioStreamPlayer? _hum; int _found; readonly FastNoiseLite _n = new() { Frequency = 1 }; float _go; int _leg;

    public override void Begin()
    {
        Seconds = D.Drone.Seconds; Run = new LandRun(D, Order, Seconds / 0.62); Run.Skip(0.20f); _began = Run.Time; base.Begin(); Cam.Fov = 76; _at = new Vector3(0, R.Near(0, 0) + 9, 4); Yaw = Mathf.Pi; Pitch = -0.12f; Dangers(); Sight.Charge = 1; Sight.Marks.Add(new LandHud.Mark { Shape = 2, Tint = Hud.Amber, At = new Vector3(0, R.Near(0, 0) + 3, 0), Always = true }); foreach (var t in Things) if (t.Spot.Find.Marked) { Seen.Add(t); Mark_(t, true); } Look(0);
    }
    /// <summary>What is dangerous here has places of its own, and from the air it shows.</summary>
    void Dangers()
    {
        var g = new Rng(Rng.Mix(Order.GroundSeed, "peril")); foreach (var h in Order.Site.Hazards)
        {
            int n = h.Kind is Hazard.Tide or Hazard.Dust or Hazard.Cold ? 1 : 3; for (int k = 0; k < n; k++) for (int i = 0; i < 80; i++)
                {
                    double a = g.Range(0, Math.PI * 2), r = g.Range(70, 330); float x = (float)(Math.Cos(a) * r), z = (float)(Math.Sin(a) * r); var (gx, gz) = R.Grade(x, z, 3); float y = R.Near(x, z); bool wet = R.Sea > -900 && y < R.Sea + R.Tide; if (h.Kind == Hazard.Tide ? !(R.Sea > -900 && Math.Abs(y - R.Sea) < 0.5f) : wet || gx * gx + gz * gz > 0.3f || R.Pool(x, z) != null) continue; if (_perils.Any(p => new Vector2(p.At.X - x, p.At.Z - z).Length() < 70)) continue; var at = new Vector3(x, h.Kind == Hazard.Tide ? R.Sea : y, z); _perils.Add(new Peril { Kind = h.Kind, At = at });
                    switch (h.Kind)
                    {
                        case Hazard.Storm: Fx.Lasting(at, 9, 3); Fx.Lasting(at + new Vector3(7, 0, 4), 4, 3); break; case Hazard.Vents: Fx.Lasting(at, 7, 1); Fx.Steam(at, new Color(0.75f, 0.75f, 0.75f), 5); break; case Hazard.Quakes: Fx.Lasting(at, 9, 1, 0.12f); break; case Hazard.Toxins: Fx.Steam(at, new Color(0.40f, 0.38f, 0.10f), 9); break; case Hazard.ThinIce: Fx.Lasting(at, 9, 2); break; case Hazard.Dust: Fx.Steam(at, World.Burning ? new Color(0.15f, 0.12f, 0.11f) : new Color(0.50f, 0.42f, 0.32f), 12); break; case Hazard.Cold: Fx.Lasting(at, 9, 2); Fx.Steam(at, new Color(0.50f, 0.62f, 0.72f), 8); break;
                        case Hazard.Animals: Fx.Lasting(at, 8, 4); for (int q = 0; q < 3; q++) AddChild(LandStrider.Round(World, at + new Vector3((float)g.Range(-9, 9), 0, (float)g.Range(-9, 9)), 11)); break;
                    }
                    break;
                }
        }
    }
    public override void Start() { base.Start(); LandSign.Goal("Mark what is worth a crew's while", "And every danger you can find"); LandSign.Hint("[walk]  fly where you look     [confirm]  up     Hold [grab]  mark     [leave]  bring it back"); LandTalk.Now("lk_drone"); _hum = World.Airless ? Sfx.I.Bed("land_rush", -30, "Fx") : Sfx.I.Bed("land_drone", -14, "Fx") ?? Sfx.I.Bed("land_rush", -22, "Fx"); }
    public override void _ExitTree() { base._ExitTree(); if (_hum != null && IsInstanceValid(_hum)) _hum.QueueFree(); }
    // four small motors work harder when it flies faster, climbs, or has the wind against it. The same note for two minutes would be a howl
    float _work, _workSet = -1;
    void Rotors(float d)
    {
        if (_hum == null || !IsInstanceValid(_hum)) return; float want = _over ? 0.1f : Mathf.Clamp(0.12f + 0.62f * _v.Length() / D.Drone.Speed + 0.05f * Mathf.Max(0, _v.Y) + 0.3f * Mathf.Max(0, Run.Wind - 0.35f), 0, 1.2f);
        _work = Mathf.Lerp(_work, want, 1 - Mathf.Exp(-d * 2.2f)); if (Mathf.Abs(_work - _workSet) < 0.012f) return; _workSet = _work; _hum.PitchScale = 0.86f + 0.28f * _work; _hum.VolumeDb = (World.Airless ? -34 : -19) + 7 * _work;
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; See(d); if (!Live) { Look(d); return; } Run.Step(d, new LandSense { X = _at.X, Y = _at.Y, Z = _at.Z, Speed = 0, Aboard = true }); Weather(d); Fx.Step(d, _at); World.Look.Feet = _at; if (!_over) { Fly(d); Marking(d); } Rotors(d); Look(d); _charge = 1 - (float)((Run.Time - _began) / Seconds); Sight.Charge = Mathf.Max(0, _charge);
        if (_over) return; if (_charge <= 0) _ = Finish(false); else if (LandKeys.Leave) _ = Finish(true);
    }
    void Fly(float d)
    {
        var i = Auto ? Script(d) : Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")); var stick = Pads.Look; if (stick.LengthSquared() > 0.0001f) Turn(-stick.X * d * 2.0f, -stick.Y * d * 1.4f); var look = Basis.FromEuler(new Vector3(Pitch, Yaw, 0)); var want = (look * new Vector3(i.X, 0, i.Y)) * D.Drone.Speed * (Pads.Hurry ? 1.35f : 1); if (Input.IsActionPressed(Nm.Of("confirm")) && !Auto) want.Y += D.Drone.Speed * 0.6f;
        // the wind has a say, more and more
        var W = World.Look; float gust = Mathf.Max(0, Run.Wind - 0.35f); want += new Vector3(W.WindWay.X, 0, W.WindWay.Y) * gust * 6 + new Vector3(_n.GetNoise2D(T * 0.9f, 3), _n.GetNoise2D(T * 1.1f, 60) * 0.6f, _n.GetNoise2D(T * 0.8f, 120)) * gust * 9;
        float ground = Mathf.Max(R.Near(_at.X, _at.Z), W.HasSea ? World.SeaNow : -1000), ahead = Mathf.Max(R.Near(_at.X + _v.X * 0.7f, _at.Z + _v.Z * 0.7f), ground), high = _at.Y - Mathf.Max(ground, ahead); if (high < 4) want.Y = Mathf.Max(want.Y, (4 - high) * 4); if (high > 55) want.Y = Mathf.Min(want.Y, (55 - high) * 1.2f); float far = new Vector2(_at.X, _at.Z).Length(); if (far > 430) want += new Vector3(-_at.X, 0, -_at.Z).Normalized() * (far - 430) * 0.7f; _v = _v.Lerp(want, 1 - Mathf.Exp(-d * (World.Airless ? 1.2f : 2.1f)));
        var q = _q; q.Shape = _ball; q.Transform = new Transform3D(Basis.Identity, _at); q.Motion = _v * d * 3; var o = GetWorld3D().DirectSpaceState.CastMotion(q); if (o.Length > 0 && o[0] < 0.9f) { _v = _v * -0.3f + Vector3.Up * 3; Loss = Mathf.Max(Loss, 0.4f); Sight.Hurt(); } _at += _v * d; var side = look.X.Dot(_v) / D.Drone.Speed; _bank = Mathf.Lerp(_bank, -side * 0.24f, 1 - Mathf.Exp(-d * 3)); _nod = Mathf.Lerp(_nod, look.Z.Dot(_v) / D.Drone.Speed * 0.10f, 1 - Mathf.Exp(-d * 3)); if (_hum != null) _hum.PitchScale = (World.Airless ? 1.5f : 0.9f) + 0.25f * _v.Length() / D.Drone.Speed;
    }
    readonly SphereShape3D _ball = new() { Radius = 0.6f };
    void Look(float d) { float q = Fx.Shake + 0.004f * Mathf.Max(0, Run.Wind - 0.4f); Cam.GlobalTransform = new Transform3D(Basis.FromEuler(new Vector3(Pitch + _nod, Yaw, _bank)), _at + new Vector3(_n.GetNoise2D(T * 20, 0), _n.GetNoise2D(T * 22, 40), 0) * q * 3); }
    void Marking(float d)
    {
        var o = Cam.GlobalPosition; var way = -Cam.GlobalBasis.Z; object? best = null; float score = 0.985f; Vector3 at = default; void Try(object w, Vector3 p, float reach) { var v = p - o; float l = v.Length(); if (l > reach) return; float s = v.Dot(way) / l + 0.25f / Mathf.Max(l, 8); if (s > score) { score = s; best = w; at = p; } } foreach (var t in Things) { float l = t.GlobalPosition.DistanceTo(o); if (l < D.Drone.Reach && !MarkOf.ContainsKey(t) && !t.Spot.Gone) Mark_(t, false); if (!Seen.Contains(t)) Try(t, t.Heart, D.Drone.Reach); } foreach (var p in _perils) if (!p.Known) Try(p, p.At + Vector3.Up, D.Drone.Reach * 1.4f);
        if (best != _aim) { _aim = best; _hold = 0; } bool held = Auto ? best != null : LandKeys.Trigger; Sight.Raised = 1; Sight.Aim = best != null ? at : null; _hold = best != null && held ? _hold + d : Mathf.MoveToward(_hold, 0, d * 2); Sight.Reading = Mathf.Clamp(_hold / D.Drone.Mark, 0, 1); if (best == null || _hold < D.Drone.Mark) return; _hold = 0; _aim = null; _found++; Sfx.I.Play("land_read", -5); if (best is LandThing g) { Seen.Add(g); g.Lit(1); Mark_(g, true); LandTalk.Any("lk_marked"); } else if (best is Peril p) { p.Known = true; Run.Met.Add(p.Kind); p.Mark = new LandHud.Mark { At = p.At + Vector3.Up * 2, Shape = 4, Tint = Hud.Alert, Text = World.Airless && p.Kind == Hazard.Toxins ? "Bad vapour" : p.Kind == Hazard.Dust ? World.Airless ? "Falling snow" : World.Burning ? "Ash" : "Dust" : Names[p.Kind] }; Sight.Marks.Add(p.Mark); LandTalk.Any("lk_peril"); }
        Sight.Tally = (Seen.Count, _perils.Count(p => p.Known));
    }
    static readonly Dictionary<Hazard, string> Names = new() { [Hazard.Storm] = "Lightning ground", [Hazard.Tide] = "The tide comes this far", [Hazard.Animals] = "Hunters", [Hazard.Toxins] = "Bad air", [Hazard.Vents] = "Vents", [Hazard.Quakes] = "Loose ground", [Hazard.Dust] = "Dust", [Hazard.Cold] = "Deep cold", [Hazard.ThinIce] = "Thin ice" };
    Vector2 Script(float d)
    {
        var goals = Things.Where(t => !Seen.Contains(t)).Select(t => t.Heart).Concat(_perils.Where(p => !p.Known).Select(p => p.At)).OrderBy(p => p.DistanceTo(_at)).ToList(); if (goals.Count == 0) return Vector2.Zero; var v = goals[0] - _at; float l = v.Length(); Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(-v.X, -v.Z), 1 - Mathf.Exp(-d * 1.8f)); Pitch = Mathf.Lerp(Pitch, Mathf.Clamp(Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), -0.9f, 0.2f), 1 - Mathf.Exp(-d * 2)); return new Vector2(0, l > 24 ? -1 : l > 14 ? -0.25f : 0.3f);
    }
    async Task Finish(bool called) { if (_over) return; _over = true; LandSign.Goal(""); LandSign.Hint(""); Sight.Aim = null; Sight.Raised = 0; LandTalk.Now(_found == 0 ? "lk_none" : called ? "lk_home" : "lk_empty"); if (!called) LossTo = 0.8f; await Wait(called ? 1.8f : 2.6f); OpenTo = 0; await Wait(0.8f); await Hud.I.Fade(1, 0.4f); Live = false; _done.TrySetResult(Tale(LandEnd.Home, Array.Empty<Find>())); }
}
