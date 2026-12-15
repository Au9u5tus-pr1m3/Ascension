using System;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Panels;
using Godot;

namespace Ascension.Game.Ui;

/// <summary>
/// Test-only hooks, active only when an environment variable asks for them:
///   ASC_DEBUG_PANEL=room:png[:scenario]  open a panel after 1 s, save a screenshot after 2 s, quit.
///   ASC_DEBUG_PLAY=png-prefix            play the first run by pressing the Bridge's own buttons, then quit.
/// Nothing here runs in normal play.
/// </summary>
public partial class DebugHooks : Node
{
    public static bool Wanted => OS.HasEnvironment("ASC_DEBUG_PANEL") || OS.HasEnvironment("ASC_DEBUG_PLAY");

    private double _t;
    private string _room = "", _png = "", _scenario = "";
    private bool _opened, _shot;
    private bool _play;
    private string _playPrefix = "";
    private int _step;
    private double _wait;
    private ExpeditionPhase? _lastPhase;
    private int _shots;

    public override void _Ready()
    {
        if (OS.HasEnvironment("ASC_DEBUG_PLAY"))
        {
            _play = true;
            _playPrefix = OS.GetEnvironment("ASC_DEBUG_PLAY");
            return;
        }
        var parts = OS.GetEnvironment("ASC_DEBUG_PANEL").Split(':');
        _room = parts[0];
        _png = parts.Length > 1 ? parts[1] : "/tmp/asc_panel.png";
        _scenario = parts.Length > 2 ? parts[2] : "";
    }

    public override void _Process(double delta)
    {
        _t += delta;
        if (_play) { Play(delta); return; }

        if (!_opened && _t >= 1)
        {
            _opened = true;
            try { Scenario(_scenario); }
            catch (Exception e) { GD.PrintErr("DEBUG scenario failed: " + e); }
            if (_room != "none") G.OpenPanel(_room);
        }
        if (!_shot && _t >= 2.2)
        {
            _shot = true;
            Shot(_png);
            GetTree().Quit();
        }
    }

    private void Shot(string path)
    {
        if (DisplayServer.GetName() == "headless") { GD.Print("DEBUG screenshot skipped: no display"); return; }
        var image = GetViewport().GetTexture()?.GetImage();
        GD.Print($"DEBUG screenshot {path}: {image?.SavePng(path)}");
    }

    // ------------------------------------------------------------------ scenarios for screenshots

    private static void Scenario(string name)
    {
        var s = G.Session;
        var c = s.Config;
        void Odds(double none, double life, double one, double two)
        {
            c.OddsNoLife = none; c.OddsNonIntelligentLife = life; c.OddsTypeI = one; c.OddsTypeII = two;
        }
        void Launch(bool tutorial)
        {
            s.State.Flags.TutorialDone = !tutorial;
            s.StartExpedition(s.Gates[0].Id);
        }
        double toEncounter = (c.CrossingMinutes + c.ScoutingMinutes + c.SurveyMinutes) * 60 + 1;

        switch (name)
        {
            case "":
                break;
            case "scout":
                Launch(true); s.Tick(c.CrossingMinutes * 60 + 70); s.PushDeeper();
                break;
            case "life":
                Launch(true); s.Tick(toEncounter); s.Observe(); s.TakeSample();
                break;
            case "type1":
                Odds(0, 0, 1, 0); Launch(false); s.Tick(toEncounter);
                break;
            case "talks":
                Odds(0, 0, 1, 0); Launch(false); s.Tick(toEncounter); s.ChooseDiplomacy(); s.Tick(30);
                break;
            case "talkslost":
                Odds(0, 0, 1, 0); c.TalksMaxLossChance = 1; Launch(false); s.Tick(toEncounter);
                s.Expedition!.Threat = 100; s.ChooseDiplomacy(); s.Tick(400);
                break;
            case "type2":
                Odds(0, 0, 0, 1); Launch(false); s.Tick(toEncounter); s.Tick(s.Expedition!.TypeIIIntervalSeconds + 5);
                break;
            case "type2last":
                Odds(0, 0, 0, 1); Launch(false); s.Tick(toEncounter); s.Tick(s.Expedition!.TypeIIIntervalSeconds * 2 + 5);
                break;
            case "lost":
                Odds(0, 0, 0, 1); Launch(false); s.Tick(toEncounter); s.Observe(); s.TriggerEmergencyProtocol();
                break;
            case "destroyed":
                Odds(0, 0, 0, 1); Launch(false); s.Tick(toEncounter); s.Tick(600);
                break;
            case "recall":
                Launch(false); s.Tick(c.CrossingMinutes * 60 + 60);
                s.Gates.First(g => g.Id == s.Expedition!.GateId).ClosesAtMonth = s.WorldMonth; s.Tick(1);
                break;
            case "rich":
            case "won":
                Launch(true); s.Tick(toEncounter); s.TakeSample(); s.TakeSample(); s.TakeSample(); s.ReturnHome(); s.Tick(c.ReturnMinutes * 60 + 1);
                s.Resources.Knowledge += 900; s.Resources.LifeSamples += 9; s.Resources.DiplomacyKnowledge += 60;
                s.Resources.Materials += 300; s.Resources.Fuel += 300;
                foreach (var p in c.LifePiecePool.Take(7))
                    if (!s.Resources.LifePieces.Contains(p)) s.Resources.LifePieces.Add(p);
                s.StartResearch("science-1"); s.StartResearch("defence-1"); s.Tick(301);
                s.StartResearch("science-2"); s.StartResearch("propulsion-1"); s.StartResearch("mind-1"); s.Tick(120);
                s.BuildNextBrainNode();
                if (name == "won")
                {
                    foreach (var n in s.Brain.Nodes)
                        if (!s.State.Brain.Completed.Contains(n.Id)) s.State.Brain.Completed.Add(n.Id);
                    s.State.Flags.GameWon = true;
                    G.Atlas(AtlasEvent.GameWon);
                }
                G.Atlas(AtlasEvent.RandomHistory);
                break;
            case "vault":
                s.Resources.Fuel = 400; s.WakeThinkers(); s.WakeThinkers(); s.WakeThinkers();
                break;
            case "noticed":
                Odds(1, 0, 0, 0); Launch(false); s.Tick(c.CrossingMinutes * 60 + 30); s.Expedition!.Threat = 55;
                break;
            case "toasts":
                Launch(true); s.Tick(c.CrossingMinutes * 60 + 10);
                Hud.Instance?.Toast("Research finished: Sharper Telescopes.", G.ColdGreen);
                Hud.Instance?.Toast("New gate detected ahead: Ember Gate, leading to Kepler-62 f.", G.ColdGreen);
                Hud.Instance?.Toast("Ember Gate: a quarter of its window is left. It will close.", G.Warn);
                break;
            case "toastsbanner":
                Odds(0, 0, 1, 0); Launch(false); s.Tick(toEncounter);
                Hud.Instance?.Toast("Research finished: Sharper Telescopes.", G.ColdGreen);
                Hud.Instance?.Toast("New gate detected ahead: Ember Gate, leading to Kepler-62 f.", G.ColdGreen);
                break;
            case "ledger":
                Scenario("rich"); AdminPanel.Section = 1;
                break;
            case "records":
                Scenario("rich"); AdminPanel.Section = 2;
                break;
            case "republic":
                Scenario("rich"); AdminPanel.Section = 3;
                break;
            case "codex":
                AdminPanel.Section = 4;
                break;
            case "final":
                foreach (var n in s.Brain.Nodes.Take(s.Brain.Nodes.Count - 1)) s.State.Brain.Completed.Add(n.Id);
                s.State.OpenTimeSeconds = 12.4 * 3600;
                break;
            default:
                GD.PrintErr("DEBUG unknown scenario " + name);
                break;
        }
    }

    // ------------------------------------------------------------------ scripted first run through the Bridge buttons

    private static BridgePanel? FindBridge(Node n)
    {
        foreach (var child in n.GetChildren())
        {
            if (child is BridgePanel b) return b;
            if (FindBridge(child) is { } deeper) return deeper;
        }
        return null;
    }

    private void Fail(string why)
    {
        GD.PrintErr("DEBUG PLAY FAILED: " + why);
        GetTree().Quit(1);
    }

    private void Play(double delta)
    {
        var s = G.Session;
        var exp = s.Expedition;
        if (exp is not null && exp.Phase != _lastPhase)
        {
            _lastPhase = exp.Phase;
            GD.Print($"DEBUG PLAY phase {exp.Phase} threat {exp.Threat:0.0} options [{string.Join(", ", s.AvailableOptions)}]");
        }
        if (_t > 240) { Fail("timed out at step " + _step); return; }
        _wait -= delta;
        if (_wait > 0) return;

        var bridge = FindBridge(GetTree().Root);
        switch (_step)
        {
            case 0:
                if (_t < 1) return;
                G.OpenPanel("bridge");
                _step = 1; _wait = 0.5;
                break;
            case 1:
                if (bridge is null) { Fail("bridge panel did not open"); return; }
                if (!bridge.DebugLaunch(s.Gates[0].Id)) { Fail("launch button missing or disabled"); return; }
                if (s.Expedition is null) { Fail("launch button did not start the expedition"); return; }
                GD.Print($"DEBUG PLAY launched, tutorial={s.Expedition.IsTutorial}");
                s.Config.DebugTimeScale = 20;
                _step = 2; _wait = 0.3;
                break;
            case 2: // scouting: push deeper once
                if (exp is null) { Fail("expedition ended early"); return; }
                if (exp.Phase != ExpeditionPhase.Scouting) return;
                if (bridge is null || !bridge.DebugPress(PlayerOption.PushDeeper)) return;
                if (exp.PushDeeperCount != 1) { Fail("Push deeper button did not reach the core"); return; }
                GD.Print($"DEBUG PLAY pushed deeper, threat {exp.Threat:0.0}");
                Shot(_playPrefix + "_scout.png");
                _step = 3; _wait = 0.3;
                break;
            case 3: // survey: extend once
                if (exp is null) { Fail("expedition ended early"); return; }
                if (exp.Phase != ExpeditionPhase.Survey) return;
                if (bridge is null || !bridge.DebugPress(PlayerOption.ExtendSurvey)) return;
                if (exp.ExtendSurveyCount != 1) { Fail("Extend survey button did not reach the core"); return; }
                GD.Print($"DEBUG PLAY extended survey, threat {exp.Threat:0.0}");
                _step = 4; _wait = 0.3;
                break;
            case 4: // encounter: observe, then sample until no slots
                if (exp is null) { Fail("expedition ended early"); return; }
                if (exp.Phase != ExpeditionPhase.Encounter) return;
                s.Config.DebugTimeScale = 1;
                if (exp.Encounter != EncounterType.NonIntelligentLife) { Fail("first run should meet non-intelligent life, got " + exp.Encounter); return; }
                if (bridge is null) return;
                if (exp.Observations == 0)
                {
                    if (!bridge.DebugPress(PlayerOption.Observe)) return;
                    if (exp.Observations != 1) { Fail("Observe button did not reach the core"); return; }
                    _wait = 0.2;
                    return;
                }
                if (s.AvailableOptions.Contains(PlayerOption.TakeSample))
                {
                    int before = exp.SamplesTaken;
                    if (!bridge.DebugPress(PlayerOption.TakeSample)) return;
                    if (exp.SamplesTaken != before + 1) { Fail("Take sample button did not reach the core"); return; }
                    _wait = 0.2;
                    return;
                }
                GD.Print($"DEBUG PLAY samples {exp.Cargo.Samples}, pieces [{string.Join(", ", exp.Cargo.LifePieces)}], knowledge {exp.Cargo.Knowledge:0}");
                Shot(_playPrefix + "_life.png");
                _step = 5; _wait = 0.3;
                break;
            case 5:
                if (exp is null) { Fail("expedition ended early"); return; }
                if (bridge is null || !bridge.DebugPress(PlayerOption.ReturnHome)) return;
                if (exp.Phase != ExpeditionPhase.Return) { Fail("Return home button did not reach the core"); return; }
                s.Config.DebugTimeScale = 20;
                _step = 6; _wait = 0.3;
                break;
            case 6:
                if (s.Expedition is not null) return;
                s.Config.DebugTimeScale = 1;
                var run = s.RunHistory.LastOrDefault();
                if (run is null) { Fail("no run record"); return; }
                GD.Print($"DEBUG PLAY home: outcome {run.Outcome}, knowledge {run.KnowledgeBanked:0}, samples {run.SamplesBanked}, pieces [{string.Join(", ", run.LifePiecesBanked)}], " +
                         $"resources K{s.Resources.Knowledge:0} S{s.Resources.LifeSamples} P{s.Resources.LifePieces.Count}, tutorialDone {s.IsTutorialDone}, fleetReady {s.Fleet.IsReady}");
                _step = 7; _wait = 0.6;
                break;
            case 7:
                Shot(_playPrefix + "_home.png");
                GD.Print("DEBUG PLAY OK");
                GetTree().Quit();
                _step = 8;
                break;
        }
    }
}
