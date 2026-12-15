using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Game.Ark.Layout;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>
/// Test-only (ASC_DEBUG_SCRIPT=1): walks the Ark the way a player would. Simulated key and mouse input where possible,
/// hub calls otherwise: click-to-walk, keyboard walking, a lift ride, the tram, a hatch, the keel, the crown,
/// a waypoint from the ship map, crew talk. Prints each step and "ARK SCRIPT OK" at the end, then quits.
/// ASC_DEBUG_SCRIPT_SHOTS=prefix also saves a screenshot at a few steps.
/// </summary>
public partial class ArkDebugScript : Node
{
    private readonly ArkHub _hub;
    private readonly List<(string Name, Func<bool> Start, Func<bool> Done)> _steps = new();
    private int _i = -1;
    private float _t, _total;
    private string? _shots;
    private int _fails;
    private static bool _shotsWanted => !string.IsNullOrEmpty(OS.GetEnvironment("ASC_DEBUG_SCRIPT_SHOTS"));

    public ArkDebugScript(ArkHub hub) { _hub = hub; }
    public ArkDebugScript() { _hub = null!; }

    public override void _Ready()
    {
        Engine.TimeScale = _shotsWanted ? 1 : 5; // walk fast unless taking pictures
        _shots = OS.GetEnvironment("ASC_DEBUG_SCRIPT_SHOTS");
        if (string.IsNullOrEmpty(_shots)) _shots = null;
        var plan = _hub.Plan;
        var d1 = plan.Deck(1); var d2 = plan.Deck(2); var d3 = plan.Deck(3); var d4 = plan.Deck(4);

        Add("start on deck 2", () => { _hub.SetLevel(d2, new Vector2(230, 0)); return true; }, () => _hub.Level == d2);
        Add("keyboard walk toward the bow", () => { Press("ark_right", true); return true; }, () => _t > 1.5f);
        Add("release key", () => { Press("ark_right", false); return true; }, () => _hub.PlayerU.X > 233);
        Add("mouse click-to-walk to the middle lift", () => Click(new Vector2(plan.Lifts[1].X, 0)), () => !_hub.Walking && _hub.PlayerU.DistanceTo(new Vector2(plan.Lifts[1].X, 0)) < 3);
        Add("lift menu open (clicking the lift uses it; else press E)", () => { if (!_hub.Menu.Visible) Key(Godot.Key.E); return true; }, () => _hub.Menu.Visible);
        Add("pick deck 3 with key 3", () => { Key(Godot.Key.Key3); return true; }, () => _hub.Level == d3 && _hub.Transition == null);
        Add("walk to the Grove tram stop", () => _hub.WalkTo(StationPos(d3, "t-grove")), () => !_hub.Walking);
        Add("call the tram", () => { _hub.Interact(_hub.Near); return _hub.Menu.Visible; }, () => _hub.Menu.Visible);
        Add("ride to the research wing", () => { var t = d3.Tram!; _hub.RideTram(t.Stations.First(s => s.Id == "t-grove"), t.Stations.First(s => s.Id == "t-research")); return _hub.Ride != null; },
            () => { if (_t > 1.2f && _shots != null) { Shot("tram"); } return _t > 1.5f; });
        Add("skip the ride with Esc", () => { Key(Godot.Key.Escape); return true; }, () => _hub.Ride == null && Mathf.Abs(_hub.PlayerU.X - 215) < 4);
        Add("walk into the research wing hall", () => _hub.WalkTo(d3.Room("wing")!.Spot), () => !_hub.Walking);
        Add("walk to the crawlway hatch", () => _hub.WalkTo(new Vector2(272, SpineView.HatchY(d3))), () => !_hub.Walking);
        Add("use the hatch: down to deck 4", () => { _hub.Crawl(272, 4); return true; }, () => _hub.Level == d4 && _hub.Transition == null);
        Add("walk to the stern lift (long walk)", () => _hub.WalkTo(new Vector2(plan.Lifts[0].X, 0)), () => !_hub.Walking);
        Add("ride to the keel", () => { _hub.RideLift(plan.Lifts[0], plan.Keel); return true; }, () => _hub.Level == plan.Keel && _hub.Transition == null);
        Add("visit the evacuation bay", () => _hub.WalkTo(plan.Keel.Room("keel-evac")!.Spot), () => !_hub.Walking);
        Add("look around", () => { _hub.Interact(_hub.Near); return true; }, () => _t > 0.3f);
        Add("back to the lift", () => _hub.WalkTo(new Vector2(plan.Lifts[0].X, 0)), () => !_hub.Walking);
        Add("ride to deck 1", () => { _hub.RideLift(plan.Lifts[0], d1); return true; }, () => _hub.Level == d1 && _hub.Transition == null);
        Add("try the Lumen door", () => _hub.WalkTo(d1.Room("lumen")!.Spot), () => !_hub.Walking);
        Add("walk to the bridge stair", () => _hub.WalkTo(d1.Room("bridge")!.Props.First(p => p.Kind == PropKind.Stair).C), () => !_hub.Walking);
        Add("climb to the crown", () => { _hub.Interact(_hub.Near); return true; }, () => _hub.Level == plan.Crown && _hub.Transition == null);
        Add("walk to the seat", () => _hub.WalkTo(new Vector2(1.4f, 0)), () => !_hub.Walking);
        Add("crown: back down", () => _hub.WalkTo(new Vector2(-12, 0)), () => !_hub.Walking);
        Add("use the stair", () => { _hub.Interact(_hub.Near); return true; }, () => _hub.Level == d1 && _hub.Transition == null);
        Add("open the ship map with M", () => { Key(Godot.Key.M); return true; }, () => _hub.ShipMap.Visible);
        Add("pick the Great Grove as waypoint", () => _hub.ShipMap.Pick("grove"), () => _hub.Waypoint != null && _hub.GuidePath.Count > 1);
        Add("talk to a crew member", () =>
        {
            var c = _hub.Crew.FirstOrDefault(c => c.Level == _hub.Level.Id && !c.InLift && !c.Def.Thinker);
            if (c == null) return true;
            _hub.SetLevel(_hub.Level, c.U + new Vector2(1.2f, 0));
            _hub.Interact(new Interactable { Kind = TargetKind.Crew, Crew = c, Pos = c.U });
            return true;
        }, () => _t > 0.5f);
        Add("simulate a minute of crew routines", () => true, () => _t > 3f);
        Add("guided walk: grove panel advances to step 2", () => { G.Ui.GuidedWalkStep = 1; G.OpenPanel("grove"); return true; }, () => G.Ui.GuidedWalkStep == 2 && _t > 0.5f);
        Add("close it", () => { G.ClosePanel(); return true; }, () => G.OpenPanelId == null);
        Add("guided walk: research panel advances to step 3", () => { G.OpenPanel("research"); return true; }, () => G.Ui.GuidedWalkStep == 3 && _t > 0.5f);
        Add("close it", () => { G.ClosePanel(); return true; }, () => G.OpenPanelId == null);
        Add("guided walk: map panel advances to step 4", () => { G.OpenPanel("map"); return true; }, () => G.Ui.GuidedWalkStep == 4 && _t > 1f);
        Add("close it", () => { G.ClosePanel(); return true; }, () => G.OpenPanelId == null && _t > 0.5f);
        base._Ready();
    }

    private static Vector2 StationPos(DeckPlan d, string id)
    {
        var s = d.Tram!.Stations.First(s => s.Id == id);
        return new Vector2(s.X, d.Tram.LaneY1 + 1.2f);
    }

    private void Add(string name, Func<bool> start, Func<bool> done) => _steps.Add((name, start, done));

    private static void Press(string action, bool on)
    {
        var e = new InputEventAction { Action = action, Pressed = on, Strength = on ? 1 : 0 };
        Input.ParseInputEvent(e);
    }

    private static void Key(Key k)
    {
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = false });
    }

    private bool Click(Vector2 u)
    {
        // canvas -> viewport -> window coordinates (headless windows are tiny and stretched)
        var vp = _hub.GetViewport().GetCanvasTransform() * (u * ArkPlan.U);
        var screen = _hub.GetViewport().GetScreenTransform() * vp;
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = screen, GlobalPosition = screen });
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = screen, GlobalPosition = screen });
        return true;
    }

    private void Shot(string name)
    {
        if (_shots == null) return;
        ArkUtil.Shoot(this, $"{_shots}_{name}.png");
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt;
        _total += dt;
        if (_i < 0 || (_i < _steps.Count && SafeDone()))
        {
            _i++;
            _t = 0;
            if (_i >= _steps.Count)
            {
                GD.Print(_fails == 0 ? "ARK SCRIPT OK" : $"ARK SCRIPT FINISHED WITH {_fails} PROBLEMS");
                GetTree().Quit();
                return;
            }
            var s = _steps[_i];
            bool ok;
            try { ok = s.Start(); }
            catch (Exception e) { GD.PrintErr($"ARK SCRIPT step '{s.Name}' threw: {e}"); ok = false; }
            GD.Print($"ARK SCRIPT step {_i + 1}/{_steps.Count}: {s.Name}{(ok ? "" : " (could not start)")}  [{_hub.Level.Id} {_hub.PlayerU.X:F1},{_hub.PlayerU.Y:F1}]");
            if (!ok) _fails++;
        }
        else if (_t > 75)
        {
            GD.PrintErr($"ARK SCRIPT step '{_steps[_i].Name}' timed out at {_hub.Level.Id} {_hub.PlayerU}");
            _fails++;
            _t = 0;
            _i++;
            if (_i >= _steps.Count) { GD.Print("ARK SCRIPT FINISHED WITH PROBLEMS"); GetTree().Quit(); }
            else _steps[_i].Start();
        }
    }

    private bool SafeDone()
    {
        try { return _steps[_i].Done(); }
        catch (Exception e) { GD.PrintErr($"ARK SCRIPT check '{_steps[_i].Name}' threw: {e}"); _fails++; return true; }
    }
}
