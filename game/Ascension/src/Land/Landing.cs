using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// A landing from the launch bay to the ground and back. The survey calls it through <see cref="Landfall.Go"/>; it owns camera, keys and picture from then on,
/// begins and ends on a black screen, and never changes anything of the ship: that is only put to sleep behind it, so coming home is quick.
/// </summary>
public partial class Landing : Node3D
{
    static Landing? _i; public static Landing I { get { if (_i == null || !IsInstanceValid(_i)) { _i = new Landing { Name = "Landing" }; ((Node?)ArkScene.I ?? ((SceneTree)Engine.GetMainLoop()).CurrentScene).AddChild(_i); } return _i; } }
    /// <summary>The worlds over which the drone's and the crawler's own eyes have been tried; elsewhere the table plays those two over its small relief.</summary>
    static readonly HashSet<int> Eyed = new() { 0 };
    // built: the living coast, the ice moon and the ember world
    [System.Runtime.CompilerServices.ModuleInitializer] internal static void Open() { Landfall.Go = (s, h) => I.Go(s, h); foreach (int w in new[] { 0, 1, 2 }) Landfall.Worlds.Add(w); _ = Watch(); }
    static async Task Watch() { SceneTree? t = null; for (int i = 0; i < 900 && t == null; i++) { await Task.Delay(100).ConfigureAwait(false); try { t = Engine.GetMainLoop() as SceneTree; } catch (Exception) { } } if (t != null) Callable.From(() => { t.ProcessFrame += Eyes; }).CallDeferred(); }
    static void Eyes() { if (SurveyTable.I is not { } t || !IsInstanceValid(t) || _i is { _away: true }) return; bool own = SurveyDirector.I?.R.Site(t.Site) is not { } s || Eyed.Contains(s.World); if (own == Landfall.Plays.Contains(How.Drone)) return; foreach (var h in new[] { How.Crawler, How.Drone }) if (own) Landfall.Plays.Add(h); else Landfall.Plays.Remove(h); }
    /// <summary>He is away from the ship.</summary>
    public static bool Away => _i != null && IsInstanceValid(_i) && _i._away; bool _away;
    public LandWorld World { get; private set; } = null!; public LandCraft Craft { get; private set; } = null!; public LandVisit? Visit { get; private set; } public LandRide Ride { get; private set; } = null!; public LandFx? Fx => Visit?.Fx; public LandTale? Last { get; private set; }
    /// <summary>For tests: a script plays the ground too, and the ride is left out or not.</summary>
    public static bool Auto, NoRide; public static float Stay;
    LandData? _d; SurveyData? _sd; readonly List<(Node N, ProcessModeEnum Was, bool Seen)> _asleep = new(); Transform3D _pad; public Transform3D Pad => _pad; Godot.Environment? _env; Task? _build;
    LandData D => _d ??= LandData.Parse(Godot.FileAccess.GetFileAsString("res://data/land.json")); SurveyData Kinds => _sd ??= SurveyData.Parse(Godot.FileAccess.GetFileAsString("res://data/survey_rules.json"), Godot.FileAccess.GetFileAsString("res://data/survey_events.json"));
    static bool Ship => ArkScene.I != null && Hangar.I != null; void Log(string s) { GD.Print("[landing] " + s); Shot.I?.Log("[landing] " + s); }

    /// <summary>The craft hangs in the middle of the launch bay, over the cradles, with its nose to the door.</summary>
    static Transform3D Bay => Ship ? Hangar.I!.GlobalTransform * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(-90)), new Vector3(9.4f, -0.75f, 8)) : new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(-90)), new Vector3(0, 0, 0));

    public async Task<LandingResult> Go(SiteState site, How how)
    {
        if (how != How.OnFoot) return await Through(site, how); _now = site; if (_away) throw new InvalidOperationException("already on the ground"); _away = true; bool hold = Game.I.HoldClock; Game.I.HoldClock = true; var n = Noah.I; var env = n.Eye.Environment; bool behind = n.Behind; var stood = n.GlobalPosition; var look = n.Look; Hud.I.FadeNow(1); Say.I.Clear(); LandTalk.Fresh(); AddChild(new LandSign { Name = "Sign" });
        // if he saves and leaves while he is down there, the craft must not stay away for ever: in that save she is home again, empty, and being made ready
        if (SurveyDirector.I is { Begun: true } sd) foreach (var c in sd.R.S.Craft) if (c.Status == CraftStatus.Out && sd.R.S.Teams.All(t => t.Craft != c.Id)) { c.Status = CraftStatus.Turnaround; c.From = Game.I.S.Clock.Days; c.Until = c.From + sd.R.C.Turnaround; }
        // nothing of the ship may answer to his keys while he is away: only the menu
        ArkScene.I?.SetProcess(false); if (ArkScene.I is { } ship) foreach (var c in ship.GetChildren()) if (c is MiniMap or ShipMap or global::Ascension.Outside or Sleeper or Jobs or SurveyMarks) Sleep_(c, _early);
        try
        {
            var o = new LandingOrder { Site = site, How = how, Day = Game.I.S.Clock.Days, Fit = CraftFit.Standard }; var up = SpaceView.I is { } s ? s.SurfaceNormal((float)site.Lat, (float)site.Lon) : Vector3.Up; bool seen = Game.I.S.Heard.Contains("land_ride");
            // the world is built while he finds his seat and falls towards it
            World = new LandWorld { Name = "World", Visible = false, ProcessMode = ProcessModeEnum.Disabled, Solid = false, Slice = NoRide ? 400 : 4.5 }; AddChild(World); World.ProcessMode = ProcessModeEnum.Inherit; World.SetProcess(false); _build = World.Build(o.World, o.GroundSeed, site.Terrain); Craft = new LandCraft { Name = "Craft" }; AddChild(Craft); Ride = new LandRide { Name = "Ride", Craft = Craft, Home = this }; AddChild(Ride); Craft.GlobalTransform = Bay; Craft.RampNow(0); Craft.Solid = true; n.Behind = false;
            if (NoRide) { await Ready_(); await ToGround(); Craft.GlobalTransform = Pad; Craft.Solid = true; n.Place(Craft.Door, 180); await Hud.I.Fade(0, 0.5f); }
            else
            {
                n.Place(Craft.GlobalTransform * new Vector3(0, LandCraft.Floor + 0.02f, 1.6f), Mathf.RadToDeg(Mathf.Atan2(Craft.GlobalBasis.Z.X, Craft.GlobalBasis.Z.Z))); n.CanMove = n.CanLook = true; await Frames(4); await Hud.I.Fade(0, 1.0f); LandTalk.Once("ld_board_1");
                // he walks to his seat himself
                var seat = new TaskCompletionSource(); Craft.Seat.Label = "Strap in"; Craft.Seat.Used = () => seat.TrySetResult(); Craft.Seat.Enabled = true; LandSign.Goal("Take your seat"); n.CanUse = true; if (Auto) { await Walk(Craft.GlobalTransform * new Vector3(0, 0, -0.75f), 4); await Ride.Wait(0.5f); seat.TrySetResult(); } await seat.Task; Craft.Seat.Enabled = false; LandSign.Goal(""); LandTalk.Now("ld_strap_1"); if (Ship) Sfx.I.Music("", 9); await Ride.Sit(); await Ride.Down(Bay, up, seen, Ship); Game.I.S.Heard.Add("land_ride"); Craft.Solid = true; await Ride.Stand();
            }
            var v = Visit!; if (!NoRide) { var down = new TaskCompletionSource(); var use = new UsePoint { Label = "Lower the ramp", Reach = 1.6f, Position = new Vector3(0, LandCraft.Floor, 2.35f) }; Craft.AddChild(use); use.Used = () => down.TrySetResult(); LandSign.Goal("Lower the ramp"); if (Auto) { await Walk(Craft.GlobalTransform * new Vector3(0, 0, 1.5f), 4); await Ride.Wait(0.4f); down.TrySetResult(); } await down.Task; use.QueueFree(); LandSign.Goal(""); LandTalk.Now("ld_ramp_1"); Craft.Ramp = 1; Sfx.I.Play("land_ramp", -2); First(); while (Craft.Moving) await Frame(); LandTalk.Once("ld_noah_1"); } else { Craft.RampNow(1); await Frames(20); }
            if (Auto) AddChild(new LandWalker { Visit = v }); if (Stay > 0) GetTree().CreateTimer(Stay, false).Timeout += () => { if (IsInstanceValid(v)) v.Run.Leave(); }; Craft.Seat.Label = "Strap in and lift off"; var tale = Last = await v.Play(); Log($"{tale.End} after {tale.Seconds / 60:0.0} min: brought {tale.Brought.Count}, sent up {tale.SentUp.Count}, lost {tale.Lost.Count}, marked {tale.Marked.Count}, met {string.Join(", ", tale.Met)}");
            if (tale.End == LandEnd.Fell) { await Hud.I.Fade(1, 0.1f); await ToShip(); LandTalk.Once(GD.Randf() < 0.5f ? "ld_wake_1" : "ld_wake_2"); }
            else if (NoRide) { await Hud.I.Fade(1, 0.6f); await ToShip(); } else { Craft.Held(tale.Brought.Count); await Ride.Sit(); await Ride.Up(Bay, up, seen, Ship); Ride.Release(); int got = tale.Brought.Count + tale.SentUp.Count; LandTalk.Once(got == 0 ? "ld_home_none_1" : got >= 5 ? "ld_home_full_1" : "ld_home_some_1"); }
            tale.News = tale.Fell ? "The ground kept what he carried." : ""; return tale.Home(site, Number);
        }
        finally
        {
            _away = false; Hum(true); if (IsInsideTree())
            {
                ToShipNow(); Wake_(_early); ArkScene.I?.SetProcess(true); Ride?.Release(); n.Eye.Environment = env; n.Behind = behind; n.Place(stood, Mathf.RadToDeg(look.X), Mathf.RadToDeg(look.Y)); n.CanMove = n.CanLook = n.CanUse = true; Game.I.HoldClock = hold; foreach (var c in GetChildren()) c.QueueFree(); Visit = null; if (Ship) Sfx.I.Music("mus_survey", 8, -9, true); Log("home");
            }
        }
    }
    /// <summary>The same place through the eye of the team's crawler or of the scout drone. He never leaves the table: only the picture goes.</summary>
    async Task<LandingResult> Through(SiteState site, How how)
    {
        _now = site; if (_away) throw new InvalidOperationException("already on the ground"); _away = true; bool hold = Game.I.HoldClock; Game.I.HoldClock = true; var n = Noah.I; var mode = n.ProcessMode; bool seen = n.Visible; var mouse = Input.MouseMode; Hud.I.FadeNow(1); Say.I.Clear(); LandTalk.Fresh(); AddChild(new LandSign { Name = "Sign" }); ArkScene.I?.SetProcess(false); if (ArkScene.I is { } ship) foreach (var c in ship.GetChildren()) if (c is MiniMap or ShipMap or global::Ascension.Outside or Sleeper or Jobs or SurveyMarks) Sleep_(c, _early);
        try
        {
            var o = new LandingOrder { Site = site, How = how, Day = Game.I.S.Clock.Days }; var t = System.Diagnostics.Stopwatch.StartNew(); World = new LandWorld { Name = "World", Visible = false, Solid = false, Slice = 40 }; AddChild(World); World.SetProcess(false); LandSign.Goal(how == How.Drone ? "Waiting for the drone" : "Waiting for the crawler", "The picture takes a moment from down there"); LandSign.OverBlack(true); await World.Build(o.World, o.GroundSeed, site.Terrain); Asleep(); n.ProcessMode = ProcessModeEnum.Disabled; n.Visible = false;
            World.Visible = true; World.SetProcess(true); World.Solid = true; LandEyes e = how == How.Drone ? new LandScout { Name = "Drone" } : new LandGuide { Name = "Crawler" }; e.World = World; e.D = D; e.Kinds = Kinds; e.Order = o; AddChild(e); e.Begin(); if (!Auto) Input.MouseMode = Input.MouseModeEnum.Captured; World.Hasten = true; e.Start(); await Frames(12); World.Hasten = false; Log($"{how}: the picture is there after {t.Elapsed.TotalSeconds:0.0} s"); LandSign.OverBlack(false); await Hud.I.Fade(0, 0.6f); var tale = Last = await e.Done; Log($"{how}: {tale.End} after {tale.Seconds:0} s, brought {tale.Brought.Count}, lost {tale.Lost.Count}, marked {tale.Marked.Count}, met {string.Join(", ", tale.Met)}, harm {tale.Harm:0.00}"); return tale.Home(site, Number);
        }
        finally
        {
            _away = false; Hum(true); if (IsInsideTree()) { ToShipNow(); Wake_(_early); ArkScene.I?.SetProcess(true); n.ProcessMode = mode; n.Visible = seen; Input.MouseMode = mouse; Game.I.HoldClock = hold; foreach (var c in GetChildren()) c.QueueFree(); Log("home"); }
        }
    }
    void Asleep() { Hum(false); if (ArkScene.I is { } a) { Exterior.I?.ShowFor(false); foreach (var c in a.GetChildren()) if (c != this && c is not (Noah or PauseMenu) && !_early.Any(e => e.N == c)) Sleep_(c, _asleep); } else if (SpaceView.I is { } s) Sleep_(s, _asleep); }
    /// <summary>The first look out of the open ramp has music, once in each world; after that the place speaks for itself.</summary>
    void First() { string k = "land_seen_" + World.Kind; if (Game.I.S.Heard.Add(k) && Sfx.I.Find("mus_land") != null) Sfx.I.Music("mus_land", 0.6f, -5); }
    int _number = 100000; int Number() => SurveyDirector.I is { } d ? d.R.S.NextId++ : ++_number;
    async Task Ready_() { if (_build is { } b) await b; }
    /// <summary>On the way he looks through his own eyes: the cabin has no room for more.</summary>
    public override void _Process(double delta) { if (_away && Visit == null && Noah.I is { Behind: true } n) n.Behind = false; }
    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); async Task Frames(int k) { for (int i = 0; i < k; i++) await Frame(); }
    async Task Walk(Vector3 to, float most) { var n = Noah.I; while (most > 0) { most -= LandTime.Of(this); var v = (to - n.GlobalPosition) with { Y = 0 }; if (v.Length() < 0.2f) break; n.Look = new Vector2(Mathf.LerpAngle(n.Look.X, Mathf.Atan2(-v.X, -v.Z), 0.12f), n.Look.Y * 0.95f); n.Drive = new Vector2(0, -1); await Frame(); } n.Drive = null; }

    // the hum of the ship, everywhere inside it, stays behind when he leaves
    float? _humWas; public void Hum(bool on, float seconds = 0.01f)
    {
        int b = AudioServer.GetBusIndex("Ship"); if (b < 0 || on && _humWas == null || !on && _humWas != null) return; float to = on ? _humWas!.Value : -60; if (!on) _humWas = AudioServer.GetBusVolumeDb(b); else _humWas = null; if (seconds < 0.05f || !IsInsideTree()) { AudioServer.SetBusVolumeDb(b, to); return; } var t = CreateTween(); t.TweenMethod(Callable.From<float>(x => AudioServer.SetBusVolumeDb(b, x)), AudioServer.GetBusVolumeDb(b), to, seconds).SetEase(on ? Tween.EaseType.Out : Tween.EaseType.In);
    }

    // ------------------------------------------------ one world out, the other in
    /// <summary>The ship's skin, while he flies past it. The rooms inside stay as they are.</summary>
    public void Outside_(bool on) => _seen = on; bool _seen; public bool ShipSeen { get => _seen; set { _seen = value; if (Exterior.I is { } e) { e.ShowFor(value); e.Visible = value; } if (ArkScene.I?.Ark is { } a) a.Visible = value; } }
    readonly List<(Node N, ProcessModeEnum Was, bool Seen)> _early = new();
    static void Sleep_(Node c, List<(Node N, ProcessModeEnum Was, bool Seen)> to) { bool seen = c switch { Node3D q => q.Visible, CanvasLayer l => l.Visible, CanvasItem i => i.Visible, _ => true }; to.Add((c, c.ProcessMode, seen)); c.ProcessMode = ProcessModeEnum.Disabled; if (c is Node3D n3) n3.Visible = false; else if (c is CanvasLayer cl) cl.Visible = false; else if (c is CanvasItem ci) ci.Visible = false; }
    static void Wake_(List<(Node N, ProcessModeEnum Was, bool Seen)> l) { foreach (var (c, was, seen) in l) { if (!IsInstanceValid(c)) continue; c.ProcessMode = was; if (c is Node3D n3) n3.Visible = seen; else if (c is CanvasLayer cl) cl.Visible = seen; else if (c is CanvasItem i) i.Visible = seen; } l.Clear(); }
    /// <summary>Put the ship to sleep and let the ground be there. Waits for the ground if it is not finished.</summary>
    public async Task ToGround()
    {
        var t = System.Diagnostics.Stopwatch.StartNew(); await Ready_(); Log($"the ground was ready {(t.ElapsedMilliseconds < 40 ? "in time" : $"{t.Elapsed.TotalSeconds:0.0} s late")}, longest piece {World.Worst:0} ms"); Asleep();
        _pad = new Transform3D(Basis.Identity, new Vector3(0, World.Land.Near(0, 0), 0)); World.Visible = true; World.SetProcess(true); World.Solid = true; Noah.I.Eye.Environment = World.Env; World.Look.Adopt(Craft.Glass); var v = Visit = new LandVisit { Name = "Visit" }; AddChild(v); v.Begin(World, D, Kinds, new LandingOrder { Site = _site(), How = How.OnFoot, Day = Game.I.S.Clock.Days }, Craft); World.Hasten = true; await Frames(3); World.Hasten = false;
    }
    SiteState _site() => _now ?? new SiteState(); SiteState? _now;
    /// <summary>The other way round.</summary>
    public async Task ToShip() { ToShipNow(); await Frames(2); }
    void ToShipNow()
    {
        Wake_(_asleep); if (World != null && IsInstanceValid(World)) { World.Visible = false; World.SetProcess(false); World.Solid = false; } if (Visit != null && IsInstanceValid(Visit)) { Visit.QueueFree(); Visit = null; } if (Noah.I is { } n) n.Eye.Environment = null; if (ShipSeen) ShipSeen = false; if (Exterior.I is { } e) e.Visible = true; if (Fleet.I is { } f) f.Shown = true; if (ArkScene.I?.Ark is { } a) { a.Visible = true; a.ProcessMode = ProcessModeEnum.Inherit; } if (Craft != null && IsInstanceValid(Craft)) Craft.Solid = false;
    }
    // he went to the title from the menu: nothing of this may stay behind
    public override void _ExitTree() { if (_i == this) _i = null; if (_away) { _away = false; Hum(true); LandKeys.Clear(); } }
}
