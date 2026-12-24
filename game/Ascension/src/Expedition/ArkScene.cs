using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>The ship, whole: space outside, the paths inside, Noah, the crawlers, and the story that runs through it.</summary>
public partial class ArkScene : Node3D
{
    public static ArkScene? I { get; private set; }
    public Ark Ark { get; private set; } = null!; public SpaceView Space { get; private set; } = null!; public Expedition Story { get; private set; } = null!; public Flight Fly { get; private set; } = null!;
    Godot.Environment _env = null!; float _save;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; Cabin.OnUse = null; Game.I.HoldClock = false; if (Sfx.I != null && IsInstanceValid(Sfx.I) && Sfx.I.IsInsideTree()) Sfx.I.LeaveShip(); }

    public override void _Ready()
    {
        _env = Gfx.Interior(); AddChild(new WorldEnvironment { Environment = _env });
        Space = new SpaceView { Name = "Space" }; AddChild(Space); Ark = new Ark { Name = "Ark" }; AddChild(Ark);
        AddChild(new Noah { Name = "Noah", Position = Ark.Places.TryGetValue("glass_bridge", out var b) ? b.GlobalPosition + new Vector3(0.9f, 0.02f, -1.6f) : Vector3.Zero });
        Shot.Doing = "ship built, story next"; Fly = new Flight { Name = "Flight" }; AddChild(Fly); Story = new Expedition { Name = "Story", Ark = Ark, Space = Space, Fly = Fly }; AddChild(Story);
        AddChild(new Outside { Name = "Outside" }); AddChild(new Exterior { Name = "Exterior" }); AddChild(new SideJets { Name = "SideJets" }); AddChild(new Fleet { Name = "Fleet" }); AddChild(new JumpGlow { Name = "JumpGlow" }); AddChild(new MiniMap { Name = "MiniMap" }); AddChild(new ShipMap { Name = "Map" }); AddChild(new PauseMenu { Name = "Pause" }); AddChild(new Sleeper { Name = "Sleeper" }); AddChild(new Jobs { Name = "Jobs" });
        if (Shot.I.Arg("nocrawl") == "") { Shot.Doing = "crawlers"; AddChild(new CrawlerLife { Name = "Crawlers" }); AddChild(new CrawlersOut { Name = "CrawlersOut" }); } Shot.Doing = "the ship is up";
        Ark.Entered += p => Bed(p); if (Shot.I.Arg("play") != "" && Shot.I.Arg("saves") == "" && Shot.I.Arg("ui") == "" && Shot.I.Arg("perf") == "" && Shot.I.Arg("loop") == "" && Shot.I.Arg("pkeys") == "" && Shot.I.Arg("padtour") == "") AddChild(new Playthrough { Name = "Playthrough" });
        if (Shot.I.Arg("clumsy") != "") AddChild(new Clumsy { Name = "Clumsy" }); if (Shot.I.Arg("chair") != "") AddChild(new ChairTest { Name = "ChairTest" }); if (Shot.I.Arg("bed") != "") AddChild(new BedTest { Name = "BedTest" }); if (Shot.I.Arg("ear") != "") AddChild(new EarTest { Name = "EarTest" }); if (Shot.I.Arg("tableear") != "") AddChild(new TableEar { Name = "TableEar" }); if (Shot.I.Arg("ears") != "") AddChild(new EarWalk { Name = "EarWalk" }); if (Shot.I.Arg("outtour") != "") AddChild(new OutTour { Name = "OutTour" }); if (Shot.I.Arg("leave") != "" && GetTree().Root.GetNodeOrNull("Leave") == null) GetTree().Root.CallDeferred(Node.MethodName.AddChild, new LeaveTest { Name = "Leave" }); if (Shot.I.Arg("trip") != "" && GetTree().Root.GetNodeOrNull("Trip") == null) GetTree().Root.CallDeferred(Node.MethodName.AddChild, new LandTrip { Name = "Trip", Aboard = true }); if (Shot.I.Arg("uses") != "") AddChild(new UseTest { Name = "UseTest" });
        Callable.From(Story.Run).CallDeferred();
    }

    /// <summary>1 lets the ship fall away behind what he bends over: its bed goes down by six decibels, slowly.</summary>
    public float Lean { set => Sfx.I.AirLean = value; }
    /// <summary>Room tone for wherever Noah is.</summary>
    void Bed(string place)
    {
        string want = place switch { "glass_bridge" or "crown" => "bed_bridge", "cabin" => "bed_cabin", "core_p2" or "core_s2" => "bed_core", "stacks_p" or "stacks_s" => "bed_stacks", "gallery_p" or "gallery_s" => "bed_flank", "waking_pod" => "", "grove" => "bed_grove_empty", _ => place[0] is 'P' or 'S' || place.StartsWith("bridge_") || Ark.Places[place].Position.X is > 5 or < -5 ? "bed_flank" : "bed_spine" };
        Sfx.I.Air(want, want == "bed_cabin" ? "Fx" : "Ship");   // his room keeps the ship out (the Ship bus goes down in there), but never falls quite silent
    }

    Vector3 _safe; float _step;
    /// <summary>Should he ever slip through a floor, he is back where he last stood before he knows it.</summary>
    void Catch(float d)
    {
        if (Noah.I is not { } n || !Ark.Visible) return; if (n.GlobalPosition.Y < -14) { Shot.I.Log($"PROBLEM: he fell out of the ship near {_safe:0.0}"); n.Velocity = Vector3.Zero; n.Place(_safe, Mathf.RadToDeg(n.Look.X), Mathf.RadToDeg(n.Look.Y)); return; }
        _step += d; if (_step > 0.4f && n.HasControl && n.IsOnFloor()) { _step = 0; _safe = n.GlobalPosition + new Vector3(0, 0.03f, 0); }
    }

    public override void _Process(double delta)
    {
        Catch((float)delta);
        // starlight only where there is glass, and only as far as can be seen through it
        bool outside = Outside.I is { On: true }; var here = Ark.Here; bool deep = !outside && here is "mind_archive" or "fibre_arch" or "J2" or "gyroscope" or "switchgear" or "magnetic_spine" or "J3" or "reactor_shield" or "core_p2" or "core_s2" or "stacks_p" or "stacks_s" or "fuel_tanks" or "grove"; bool wide = outside || here is "glass_bridge" or "crown" or "approach" or "J1" or "cabin" or "airlock" or "lab_windows" || here.StartsWith("bridge_");
        if (Space.SunShut != deep) { Space.SunShut = deep; if (deep) Space.Sun.Visible = false; } Daylight.Rule(Space.Sun, outside || Daylight.Enters(Ark.Drawn, Space.Sun.GlobalBasis.Z)); var split = wide ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits; if (Space.Sun.DirectionalShadowMode != split) { Space.Sun.DirectionalShadowMode = split; Space.Sun.DirectionalShadowMaxDistance = wide ? 190 : 46; Space.Sun.DirectionalShadowSplit1 = wide ? 0.06f : 0.22f; }
        // the air is dusty among the machines and clean behind the glass, where the stars have to stay sharp
        float dust = outside ? 0f : here switch { "glass_bridge" or "crown" => 0.0012f, "approach" => 0.010f, "cabin" => 0.012f, _ => Ark.Here.StartsWith("bridge_") ? 0.004f : 0.022f }; _env.VolumetricFogDensity = Mathf.Lerp(_env.VolumetricFogDensity, dust, 1 - Mathf.Exp(-(float)delta * 1.8f)); _env.VolumetricFogEnabled = Gfx.Quality != Gfx.Level.Low && _env.VolumetricFogDensity > 0.0004f;
        var c = Game.I.S.Clock; var st = Game.I.Stage; bool run = st is Stage.Cruise or Stage.Homeward or Stage.Survey;
        if (st is Stage.Survey && Noah.I is { } n && !GetTree().Paused)      // on the voyage the days fly while he sleeps, and only then
        {
            // on a controller the same buttons step through menus, so there they are only his while he walks
            int was = c.Speed; bool his = !Pads.On || n.HasControl && !Choose.IsOpen; if (his && Input.IsActionJustPressed(Nm.Of("faster"))) c.Speed = c.Speed switch { 1 => 4, 4 => 16, _ => 16 }; if (his && Input.IsActionJustPressed(Nm.Of("slower"))) c.Speed = c.Speed switch { 16 => 4, _ => 1 };
            if (was != c.Speed) { Sfx.I.Play("ui_tick", -8, c.Speed switch { 1 => 0.85f, 4 => 1f, _ => 1.2f }, "Ui"); Hud.I.Toast(c.Speed == 1 ? "Time at its own pace" : $"Time ×{c.Speed}", 1.6f); }
        }
        var sol = c.SolAngle.ToString("0.000000000", System.Globalization.CultureInfo.InvariantCulture); string rad = $"{sol[..5]} {sol[5..8]} {sol[8..]}";
        string gate = st >= Stage.Plot && st < Stage.Homeward ? $"\nGate 4 closes in {Math.Max(0, Gate4.DaysLeft(c)):N0} days" : ""; Hud.I.ClockText($"{c.EarthYear:N2}", $"GY 21 · {rad}{gate}{(run && c.Speed > 1 ? $"\n×{c.Speed}" : "")}");
        _save += (float)delta; if (_save > 45) { _save = 0; if (st is not (Stage.Launch or Stage.Crossing or Stage.ReturnCrossing or Stage.Waking)) Game.I.Save(); }
    }
}
