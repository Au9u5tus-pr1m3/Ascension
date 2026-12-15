using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>The bridge: the fleet, the launch order, and every decision of a run. Rebuilt from G.Session each time.</summary>
public partial class BridgePanel : LivePanel
{
    private const string EndingSeenFlag = "ending-card-seen";

    private bool _renaming;
    private bool _confirmRefuse;
    private LineEdit? _nameEdit;
    private RichTextLabel? _log;
    private int _logCount = -1;
    private readonly Dictionary<PlayerOption, Button> _optionButtons = new();
    private readonly Dictionary<string, Button> _launchButtons = new();

    // ------------------------------------------------------------------ signature

    protected override string Signature()
    {
        var s = G.Session;
        var exp = s.Expedition;
        var parts = new List<string>
        {
            s.Fleet.Name, _renaming ? "r" : "", _confirmRefuse ? "c" : "",
            string.Join(",", s.Fleet.Ships.Select(x => $"{x.Class}{x.Count}{x.Status}")),
            s.IsGameWon && !s.HasFlag(EndingSeenFlag) ? "won" : "",
            s.Fleet.IsLost ? "lost" : "",
        };
        if (exp is not null)
        {
            parts.Add($"{exp.RunNumber}|{exp.Phase}|{exp.Stage}|{exp.Encounter}|{exp.ForcedRecallPending}");
            parts.Add(string.Join(",", s.AvailableOptions));
            parts.Add($"{exp.PushDeeperCount}|{exp.ExtendSurveyCount}|{exp.Observations}|{exp.SamplesTaken}|{exp.TypeIIWarningsIssued}|{exp.Cargo.LifePieces.Count}|{s.Expeditions.CanAffordWar}");
        }
        else
        {
            foreach (var g in s.Gates)
            {
                s.CanStartExpedition(g.Id, out string reason);
                parts.Add($"{g.Id}|{s.GateStateOf(g)}|{g.WarningLevel}|{reason}");
            }
            parts.Add(s.RunHistory.Count.ToString());
        }
        return string.Join(";", parts);
    }

    // ------------------------------------------------------------------ build

    protected override Control Build()
    {
        _optionButtons.Clear();
        _launchButtons.Clear();
        _log = null;
        _logCount = -1;
        _nameEdit = null;

        var s = G.Session;
        var row = UiKit.H(16);
        row.AddChild(BuildFleet(s));

        Control main;
        if (s.IsGameWon && !s.HasFlag(EndingSeenFlag)) main = BuildEnding(s);
        else if (s.Fleet.IsLost) main = BuildFleetLost(s);
        else if (s.Expedition is { } exp) main = BuildExpedition(s, exp);
        else main = BuildLaunch(s);
        row.AddChild(UiKit.Fill(main, true, true));
        return row;
    }

    // ------------------------------------------------------------------ fleet column

    private static string ClassName(ShipClass c) => c switch
    {
        ShipClass.Ark => "Atlas (the Ark)",
        ShipClass.Forge => "Forges",
        ShipClass.Harvester => "Harvesters",
        ShipClass.Cradle => "Cradles",
        ShipClass.Warden => "Wardens",
        ShipClass.Seedrunner => "Seedrunners",
        ShipClass.Lantern => "Lanterns",
        ShipClass.Descender => "Descenders",
        _ => "Tenders",
    };

    private Control BuildFleet(GameSession s)
    {
        var col = UiKit.Width(UiKit.V(6), 370);
        col.AddChild(UiKit.Dim("FLEET", 12));

        if (_renaming)
        {
            var edit = new LineEdit { Text = s.Fleet.Name, MaxLength = 28, SelectAllOnFocus = true };
            _nameEdit = edit;
            edit.TextSubmitted += _ => CommitRename();
            col.AddChild(edit);
            var buttons = UiKit.H(8);
            buttons.AddChild(UiKit.Btn("Save name", CommitRename, G.ColdGreen, 14));
            buttons.AddChild(UiKit.Btn("Cancel", () => _renaming = false, null, 14));
            col.AddChild(buttons);
            edit.CallDeferred(Control.MethodName.GrabFocus);
        }
        else
        {
            var nameRow = UiKit.H(8);
            var name = UiKit.Text(s.Fleet.Name, 22, G.Bronze);
            name.ClipText = true;
            nameRow.AddChild(UiKit.Fill(name));
            nameRow.AddChild(UiKit.Btn("Rename", () => _renaming = true, null, 13));
            col.AddChild(nameRow);
        }
        col.AddChild(UiKit.Dim("You name the fleet. The Ark names himself: Atlas.", 12));

        var list = UiKit.V(4);
        foreach (var ship in s.Fleet.Ships)
        {
            var (card, body) = UiKit.CardV(pad: 8, sep: 1);
            var top = UiKit.H(8);
            bool ark = ship.Class == ShipClass.Ark;
            top.AddChild(UiKit.Fill(UiKit.Text(ClassName(ship.Class), 15, ark ? G.Bronze : G.Text)));
            if (!ark) top.AddChild(UiKit.Text($"× {ship.Count}", 15, G.ColdGreen));
            var (status, colour) = ship.Status switch
            {
                ShipStatus.Ready => ("Ready", G.ColdGreen),
                ShipStatus.Deployed => ("Beyond the gate", G.Warn),
                _ => ("Lost", G.Danger),
            };
            top.AddChild(UiKit.Width(UiKit.Text(status, 13, colour), 104));
            body.AddChild(top);
            body.AddChild(UiKit.Dim(ship.Role, 12));
            list.AddChild(card);
        }
        col.AddChild(UiKit.Scroll(list, "fleet"));
        return col;
    }

    private void CommitRename()
    {
        if (_nameEdit is not null) G.Session.RenameFleet(_nameEdit.Text);
        _renaming = false;
    }

    // ------------------------------------------------------------------ launch view

    private Control BuildLaunch(GameSession s)
    {
        var col = UiKit.V(8);
        col.AddChild(UiKit.Heading("Launch"));
        col.AddChild(UiKit.Dim(s.IsTutorialDone
            ? "Pick a gate and give the order. Each crossing surveys one new world. A gate closes for good once the Solar System has passed it."
            : "Your first crossing. Atlas will guide the fleet through it, and the gate cannot close while you are away.", 14, wrap: true));

        foreach (var gate in s.Gates)
        {
            var g = gate;
            var state = s.GateStateOf(g);
            var edge = g.WarningLevel switch { GateWarningLevel.Urgent => G.Danger, GateWarningLevel.Early => G.Warn, _ => G.PanelEdge };
            var card = UiKit.Card(edge, pad: 12);
            var line = UiKit.H(16);
            card.AddChild(line);

            var left = UiKit.Width(UiKit.V(2), 300);
            left.AddChild(UiKit.Text(g.Name, 19, G.Bronze));
            left.AddChild(UiKit.Text($"Leads to {g.DestinationName}", 14, G.ColdGreen));
            left.AddChild(UiKit.Dim($"Time on the far side is {g.TimeOffsetYears:0} years out of step with ours.", 12));
            line.AddChild(left);

            var mid = UiKit.Fill(UiKit.V(2));
            var stateLabel = UiKit.Text("", 15, state == GateState.Open ? G.ColdGreen : G.Text);
            var countdown = UiKit.Dim("", 13);
            mid.AddChild(stateLabel);
            mid.AddChild(countdown);
            mid.AddChild(UiKit.Text(g.WarningLevel switch
            {
                GateWarningLevel.Urgent => "URGENT: this gate is about to close.",
                GateWarningLevel.Early => "Early notice: under a quarter of its window is left.",
                _ => "No warning.",
            }, 13, g.WarningLevel switch { GateWarningLevel.Urgent => G.Danger, GateWarningLevel.Early => G.Warn, _ => G.TextDim }));
            line.AddChild(mid);
            Live.Add(() =>
            {
                double now = G.Session.WorldMonth;
                bool open = G.Session.GateStateOf(g) == GateState.Open;
                stateLabel.Text = open ? "Open: the Solar System is at the gate" : $"Ahead: reached in {Clock.FormatCountdown(g.MonthsUntilReached(now))}";
                countdown.Text = $"Closes in {Clock.FormatCountdown(g.ClosesAtMonth - now)}. Crossable now.";
            });

            var right = UiKit.Width(UiKit.V(3), 200);
            right.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var launch = UiKit.Btn("Give the order", () => G.Session.StartExpedition(g.Id), G.Bronze, 16);
            if (!s.CanStartExpedition(g.Id, out string reason))
            {
                UiKit.Disable(launch, reason);
                right.AddChild(launch);
                right.AddChild(UiKit.Text(reason, 12, G.Warn, wrap: true));
            }
            else
            {
                right.AddChild(launch);
                right.AddChild(UiKit.Dim("Sends the whole fleet through.", 12));
            }
            _launchButtons[g.Id] = launch;
            line.AddChild(right);
            col.AddChild(card);
        }

        var bottom = UiKit.Fill(UiKit.H(12), true, true);
        if (s.RunHistory.Count > 0)
        {
            var last = s.RunHistory[^1];
            var (card, body) = UiKit.CardV(bg: UiKit.CardBgDeep);
            UiKit.Width(card, 380);
            body.AddChild(UiKit.Dim("LAST RUN", 12));
            body.AddChild(UiKit.Text($"Run {last.Number}: {last.WorldName}", 16, G.Bronze));
            body.AddChild(UiKit.Text(SessionLog.EncounterName(last.Encounter) + ". " + SessionLog.OutcomeText(last) + ".", 13, G.Text, wrap: true));
            body.AddChild(UiKit.Text("Banked: " + SessionLog.CargoText(last.KnowledgeBanked, last.SamplesBanked, last.LifePiecesBanked) + ".", 13, G.ColdGreen, wrap: true));
            body.AddChild(UiKit.Dim($"Threat at the end: {last.FinalThreat:0}", 12));
            bottom.AddChild(card);
        }
        bottom.AddChild(BuildLog("Bridge log"));
        col.AddChild(bottom);
        return col;
    }

    // ------------------------------------------------------------------ log

    private Control BuildLog(string title)
    {
        var (card, body) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 10, sep: 4);
        UiKit.Fill(card, true, true);
        body.AddChild(UiKit.Dim(title.ToUpperInvariant() + "  (newest first)", 12));
        var log = new RichTextLabel
        {
            BbcodeEnabled = true, ScrollActive = true, SelectionEnabled = false,
            SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 60), FocusMode = FocusModeEnum.None,
        };
        log.AddThemeFontSizeOverride("normal_font_size", 13);
        body.AddChild(log);
        _log = log;
        _logCount = -1;
        Live.Add(() =>
        {
            if (_log is null || _logCount == SessionLog.Bridge.Count) return;
            _logCount = SessionLog.Bridge.Count;
            _log.Text = SessionLog.Bridge.Count == 0
                ? $"[color=#{G.TextDim.ToHtml(false)}]Nothing has happened yet this session.[/color]"
                : SessionLog.ToBbCode(SessionLog.Bridge);
        });
        return card;
    }

    // ------------------------------------------------------------------ expedition view

    private Control BuildExpedition(GameSession s, ExpeditionState exp)
    {
        var col = UiKit.V(8);
        var gate = s.GateSchedule.Find(exp.GateId);

        var title = UiKit.H(12);
        title.AddChild(UiKit.Heading($"Run {exp.RunNumber}: {gate?.Name ?? "Gate"} to {exp.World.Name}"));
        if (exp.IsTutorial) title.AddChild(UiKit.Text("First run. The gate will wait for you.", 13, G.ColdGreen));
        col.AddChild(title);

        col.AddChild(BuildPhaseStrip());
        col.AddChild(BuildThreat());

        var middle = UiKit.Fill(UiKit.H(10), true, true);
        var side = UiKit.Width(UiKit.V(8), 310);
        side.AddChild(BuildWorld(exp));
        side.AddChild(BuildCargo());
        middle.AddChild(side);
        middle.AddChild(BuildLog("Run log"));
        col.AddChild(middle);

        col.AddChild(BuildSituation(s, exp));
        return col;
    }

    private Control BuildPhaseStrip()
    {
        var card = UiKit.Card(pad: 10);
        var row = UiKit.H(8);
        card.AddChild(row);
        var names = new[] { "1  Crossing", "2  Scouting", "3  Survey", "4  Encounter", "5  Return" };
        var labels = new Label[5];
        var bars = new ProgressBar[5];
        var times = new Label[5];
        for (int i = 0; i < 5; i++)
        {
            var cell = UiKit.Fill(UiKit.V(3));
            var head = UiKit.H(6);
            labels[i] = UiKit.Text(names[i], 14, G.TextDim);
            times[i] = UiKit.Text("", 13, G.ColdGreen);
            head.AddChild(UiKit.Fill(labels[i]));
            head.AddChild(times[i]);
            cell.AddChild(head);
            bars[i] = UiKit.Fill(UiKit.Bar(G.ColdGreen, 12));
            cell.AddChild(bars[i]);
            row.AddChild(cell);
        }
        Live.Add(() =>
        {
            var e = G.Session.Expedition;
            if (e is null) return;
            int at = (int)e.Phase;
            for (int i = 0; i < 5; i++)
            {
                bars[i].Value = i < at ? 1 : i == at ? e.PhaseProgress : 0;
                UiKit.Colour(labels[i], i == at ? G.Text : i < at ? G.ColdGreen.Darkened(0.3f) : G.TextDim);
                times[i].Text = i < at ? "done" : i > at ? "" : G.Session.IsWaitingForChoice ? "waiting" : UiKit.Duration(e.PhaseSecondsLeft) + " left";
                UiKit.Colour(times[i], i == at && G.Session.IsWaitingForChoice ? G.Warn : i < at ? G.TextDim : G.ColdGreen);
            }
        });
        return card;
    }

    private Control BuildThreat()
    {
        var card = UiKit.Card(pad: 10);
        var row = UiKit.H(12);
        card.AddChild(row);
        row.AddChild(UiKit.Text("THREAT", 15, G.Text));
        var bar = UiKit.Fill(UiKit.Bar(G.ColdGreen, 18));
        bar.MaxValue = 100;
        row.AddChild(bar);
        var number = UiKit.Width(UiKit.Text("0", 20, G.ColdGreen), 44);
        number.HorizontalAlignment = HorizontalAlignment.Right;
        row.AddChild(number);
        var word = UiKit.Width(UiKit.Text("", 13, G.ColdGreen, wrap: true), 330);
        word.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
        row.AddChild(word);
        Live.Add(() =>
        {
            var e = G.Session.Expedition;
            if (e is null) return;
            var colour = Hud.ThreatColour(e.Threat);
            bar.Value = e.Threat;
            UiKit.SetBarColour(bar, colour);
            number.Text = $"{e.Threat:0}";
            UiKit.Colour(number, colour);
            word.Text = e.Threat >= 70 ? "Hunted. Talks fail easily and stronger minds are likelier."
                : e.Threat >= 40 ? "Noticed. Talks can now be lost."
                : e.OnFarSide ? "Quiet. It rises every minute on the far side." : "Quiet.";
            UiKit.Colour(word, colour);
        });
        return card;
    }

    private Control BuildWorld(ExpeditionState exp)
    {
        var w = exp.World;
        var (card, body) = UiKit.CardV(pad: 10, sep: 3);
        body.AddChild(UiKit.Dim("WORLD", 12));
        body.AddChild(UiKit.Text(w.Name, 18, G.ColdGreen));
        string where = string.IsNullOrEmpty(w.HostStar) ? w.GalaxyName : $"{w.HostStar}, {w.GalaxyName}";
        if (!string.IsNullOrWhiteSpace(where)) body.AddChild(UiKit.Dim(where, 12, wrap: true));

        if (exp.Phase == ExpeditionPhase.Crossing)
        {
            body.AddChild(UiKit.Dim("Nothing is known yet. The Seedrunners will report once the fleet is through.", 13, wrap: true));
            return card;
        }
        body.AddChild(Fact("Type", UiKit.Words(w.Type.ToString())));
        body.AddChild(Fact("Gravity", $"{w.GravityG:0.00} g"));
        body.AddChild(Fact("Climate", $"{w.Climate} ({w.EquilibriumTempK:0} K)"));

        bool alive = exp.Encounter is EncounterType.NonIntelligentLife or EncounterType.TypeI or EncounterType.TypeII;
        var life = UiKit.H(8);
        life.AddChild(UiKit.Width(UiKit.Dim("Life", 13), 70));
        if (exp.Encounter is null) life.AddChild(UiKit.Dim("Not known yet", 13));
        else if (!alive) life.AddChild(UiKit.Dim("None found", 13));
        else
        {
            // Real life is the one place warm colour belongs on the bridge.
            life.AddChild(UiKit.Swatch(UiKit.Hex(w.LifeColour, G.WarmGreen), 16));
            life.AddChild(UiKit.Text("Its colour here", 13, G.WarmGreen));
        }
        body.AddChild(life);
        return card;
    }

    private static Control Fact(string name, string value)
    {
        var h = UiKit.H(8);
        h.AddChild(UiKit.Width(UiKit.Dim(name, 13), 70));
        h.AddChild(UiKit.Text(value, 14, G.Text));
        return h;
    }

    private Control BuildCargo()
    {
        var (card, body) = UiKit.CardV(pad: 10, sep: 3);
        body.AddChild(UiKit.Dim("ABOARD (banked only when the fleet is home)", 12));
        var knowledge = UiKit.Text("", 14, G.ColdGreen);
        var samples = UiKit.Text("", 14, G.ColdGreen);
        var pieces = UiKit.Text("", 14, G.WarmGreen, wrap: true);
        body.AddChild(knowledge);
        body.AddChild(samples);
        body.AddChild(pieces);
        Live.Add(() =>
        {
            var e = G.Session.Expedition;
            if (e is null) return;
            knowledge.Text = $"Knowledge: {e.Cargo.Knowledge:0}" + (e.Cargo.DiplomacyKnowledge > 0 ? $" ({e.Cargo.DiplomacyKnowledge:0} through diplomacy)" : "");
            samples.Text = $"Life samples: {e.Cargo.Samples}";
            pieces.Text = e.Cargo.LifePieces.Count == 0 ? "" : "Life pieces: " + string.Join(", ", e.Cargo.LifePieces);
            pieces.Visible = e.Cargo.LifePieces.Count > 0;
        });
        return card;
    }

    // ------------------------------------------------------------------ situation and options

    private Control BuildSituation(GameSession s, ExpeditionState exp)
    {
        var options = s.AvailableOptions;
        Color edge = G.PanelEdge;
        string heading;
        string text;
        Control? extra = null;

        if (exp.ForcedRecallPending)
        {
            edge = G.Danger;
            heading = "Forced recall";
            text = "The gate's window has ended while the fleet is on the far side. Atlas is holding the gate open by minutes. The clock is stopped until you answer.";
        }
        else switch (exp.Phase)
        {
            case ExpeditionPhase.Crossing:
                heading = "Crossing";
                text = "The fleet is threading the gate. There is nothing to decide until it is through.";
                break;
            case ExpeditionPhase.Scouting:
                heading = "Scouting";
                text = "Seedrunners are mapping the system. Knowledge comes in slowly; pushing deeper brings more, and makes us easier to notice.";
                break;
            case ExpeditionPhase.Survey:
                heading = "Survey";
                text = "Descenders are on the ground. The survey ends with whatever this world holds: nothing, life, or someone.";
                break;
            case ExpeditionPhase.Return:
                heading = "Return";
                text = "The fleet is crossing back. Everything aboard is banked the moment it is home.";
                break;
            default:
                (heading, text, edge, extra) = DescribeEncounter(s, exp);
                break;
        }

        var card = UiKit.Card(edge, pad: 12, border: edge == G.PanelEdge ? 1 : 2);
        var body = UiKit.V(6);
        card.AddChild(body);
        body.AddChild(UiKit.Text(heading, 18, edge == G.PanelEdge ? G.Bronze : edge));
        body.AddChild(UiKit.Text(text, 14, G.Text, wrap: true));
        if (extra is not null) body.AddChild(extra);

        if (options.Count == 0)
        {
            body.AddChild(UiKit.Dim("No orders to give right now.", 13));
            return card;
        }

        var row = UiKit.H(10);
        foreach (var option in options)
        {
            var o = option;
            var (label, consequence, accent) = Describe(o, s, exp);
            var cell = UiKit.Fill(UiKit.V(3));
            if (o == PlayerOption.RefuseRecall && _confirmRefuse) label = "Press again to refuse the recall";
            var button = UiKit.Btn(label, () => Press(o), accent, 16);
            button.CustomMinimumSize = new Vector2(0, 36);
            _optionButtons[o] = button;
            cell.AddChild(button);
            cell.AddChild(UiKit.Text(consequence, 12, G.TextDim, wrap: true));
            row.AddChild(cell);
        }
        body.AddChild(row);

        bool warChoice = !exp.ForcedRecallPending && exp.Stage is EncounterStage.AwaitingTypeIChoice or EncounterStage.AwaitingTalksLostChoice;
        if (warChoice && !s.Expeditions.CanAffordWar)
            body.AddChild(UiKit.Text($"War is not possible: it needs {s.Expeditions.WarMaterialsCost:0} materials and {s.Expeditions.WarFuelCost:0} fuel.", 12, G.Warn));
        return card;
    }

    private (string Heading, string Text, Color Edge, Control? Extra) DescribeEncounter(GameSession s, ExpeditionState exp)
    {
        var c = s.Config;
        switch (exp.Stage)
        {
            case EncounterStage.AwaitingTypeIChoice:
                return ("A Type I civilization",
                    "A people of one world, with cities and signals. They have seen the fleet and are asking who we are. The clock is stopped until you choose.",
                    G.Warn, null);
            case EncounterStage.Diplomacy:
            {
                var live = UiKit.Text("", 13, G.Warn);
                Live.Add(() =>
                {
                    var e = G.Session.Expedition;
                    if (e is null) return;
                    double chance = G.Session.Expeditions.TalksLossChance(e) * 100;
                    int left = Math.Max(0, G.Session.Config.TalksChecks - e.TalksChecksDone);
                    live.Text = chance <= 0
                        ? $"Trust checks still to pass: {left}. At this threat the talks cannot be lost."
                        : $"Trust checks still to pass: {left}. Chance of losing the talks at each: {chance:0}%.";
                    UiKit.Colour(live, chance <= 0 ? G.ColdGreen : G.Warn);
                });
                return ("Talks in progress", "Envoys are with them. Talking is slow, and it is the only way to learn how another mind thinks.", G.ColdGreen, live);
            }
            case EncounterStage.War:
                return ("War", "The Wardens are taking what the fleet came for. It will be quick. Nothing that could have taught us anything will be left.", G.Danger, null);
            case EncounterStage.AwaitingTalksLostChoice:
                return ("The talks are lost", "They have stopped answering. The fleet stayed too long and looked too dangerous. The clock is stopped until you choose.", G.Danger, null);
            case EncounterStage.TypeIIWarnings:
                return ("A Type II civilization",
                    "They hold a whole star's power and they are not the Ascendants. The fleet cannot fight them or talk to them. After the last warning, only the emergency protocol brings anything home.",
                    G.Danger, BuildLadder(c));
        }

        if (exp.Encounter == EncounterType.NoLife)
            return ("No life here", "A dead world. The fleet can still watch and learn a little before it turns for home.", G.PanelEdge, null);

        var slots = UiKit.Text($"Samples taken: {exp.SamplesTaken} of {s.Expeditions.SampleSlots(exp)}.   Observations: {exp.Observations} of {c.MaxObservations}.", 13, G.WarmGreen);
        return ("Life, without minds",
            "This world is alive. Nothing here thinks, but it grows. The first samples from a world carry its named life pieces, which the Brain and the Grove need.",
            G.WarmGreen.Darkened(0.35f), slots);
    }

    /// <summary>The three-step warning ladder for a Type II encounter.</summary>
    private Control BuildLadder(GameConfig c)
    {
        var col = UiKit.V(6);
        var row = UiKit.H(8);
        int count = Math.Max(1, c.TypeIIWarningCount);
        var rungs = new PanelContainer[count];
        var rungLabels = new Label[count];
        var names = new[] { "They have noticed us", "They are closing in", "LAST WARNING" };
        for (int i = 0; i < count; i++)
        {
            var (card, body) = UiKit.CardV(pad: 10, sep: 1);
            UiKit.Fill(card);
            body.AddChild(UiKit.Dim($"WARNING {i + 1} OF {count}", 12));
            rungLabels[i] = UiKit.Text(i < names.Length ? names[Math.Min(i == count - 1 ? 2 : i, 2)] : "Warning", 17, G.TextDim);
            body.AddChild(rungLabels[i]);
            rungs[i] = card;
            row.AddChild(card);
        }
        col.AddChild(row);
        var timer = UiKit.Text("", 16, G.Danger);
        col.AddChild(timer);
        int shown = -1;
        Live.Add(() =>
        {
            var e = G.Session.Expedition;
            if (e is null) return;
            int issued = e.TypeIIWarningsIssued;
            if (issued != shown)
            {
                shown = issued;
                for (int i = 0; i < count; i++)
                {
                    bool lit = i < issued;
                    bool last = lit && i == count - 1;
                    UiKit.Restyle(rungs[i], lit ? G.Danger : G.PanelEdge, lit ? new Color(last ? "4a1612" : "2a1210") : UiKit.CardBgDeep, 10, lit ? 2 : 1);
                    UiKit.Colour(rungLabels[i], lit ? (last ? Colors.White : G.Danger.Lightened(0.3f)) : G.TextDim);
                }
            }
            if (issued >= count)
                timer.Text = $"The fleet will be destroyed in {UiKit.Duration(e.PhaseSecondsLeft)}. Trigger the emergency protocol.";
            else
                timer.Text = $"Next warning in {UiKit.Duration(e.TypeIIIntervalSeconds * issued - e.PhaseElapsedSeconds)}.";
        });
        return col;
    }

    private static (string Label, string Consequence, Color? Accent) Describe(PlayerOption option, GameSession s, ExpeditionState e)
    {
        var c = s.Config;
        var m = s.Modifiers;
        double k = m.KnowledgeMultiplier;
        string war = $"Fast: about {UiKit.Minutes(c.EncounterMinutes * c.WarDurationMultiplier)}. Costs {s.Expeditions.WarMaterialsCost:0} materials and {s.Expeditions.WarFuelCost:0} fuel. " +
                     $"+{Math.Round(c.WarSamples * m.SampleMultiplier):0} samples, +{c.WarKnowledge * k:0} knowledge, no life pieces, nothing for the Mind.";
        switch (option)
        {
            case PlayerOption.PushDeeper:
                return ("Push deeper", $"+{c.PushDeeperKnowledge * k:0} knowledge and one more sample slot. Threat +{c.PushDeeperThreat:0}. ({c.MaxPushDeeper - e.PushDeeperCount} left)", G.Warn);
            case PlayerOption.ExtendSurvey:
                return ("Extend the survey", $"+{UiKit.Minutes(c.ExtendSurveyMinutes)} on the ground and +{c.ExtendSurveyKnowledge * k:0} knowledge. Threat +{c.ExtendSurveyThreat:0}. ({c.MaxExtendSurvey - e.ExtendSurveyCount} left)", G.Warn);
            case PlayerOption.Observe:
                return e.Stage == EncounterStage.TypeIIWarnings
                    ? ("Observe", $"+{c.TypeIIObserveKnowledge * k:0} knowledge. The warnings keep counting while you watch. ({c.TypeIIMaxObservations - e.Observations} left)", G.Warn)
                    : ("Observe", $"+{c.ObserveKnowledge * k:0} knowledge. Costs nothing. ({c.MaxObservations - e.Observations} left)", G.ColdGreen);
            case PlayerOption.TakeSample:
            {
                int left = s.Expeditions.SampleSlots(e) - e.SamplesTaken;
                string piece = e.SamplesTaken < e.World.LifePieces.Count ? $" carrying a life piece: {e.World.LifePieces[e.SamplesTaken]}" : "";
                return ("Take a sample", $"+1 life sample{piece}. Costs nothing. ({left} slot{(left == 1 ? "" : "s")} left)", G.WarmGreen);
            }
            case PlayerOption.ReturnHome:
                return ("Return home", "Turn for the gate now. Everything aboard is banked when the fleet arrives.", null);
            case PlayerOption.Diplomacy:
            {
                double minutes = c.EncounterMinutes * c.DiplomacyDurationMultiplier * m.DiplomacyTimeMultiplier;
                double chance = s.Expeditions.TalksLossChance(e) * 100;
                string risk = chance <= 0 ? $"Safe while threat stays under {c.TalksSafeThreat:0}." : $"Risk: {chance:0}% to lose the talks at each of {c.TalksChecks} checks.";
                return ("Diplomacy", $"Slow: about {UiKit.Minutes(minutes)}. +{c.DiplomacyKnowledge * k:0} knowledge that also counts for the Mind, +{c.DiplomacySamples} sample, +1 life piece. {risk}", G.ColdGreen);
            }
            case PlayerOption.War:
                return ("War", war, G.Danger);
            case PlayerOption.GoHomeWithWhatWeHave:
                return ("Go home with what we have", "Leave now. The cargo already aboard is kept. Nothing more is gained here.", null);
            case PlayerOption.GoToWar:
                return ("Go to war", war, G.Danger);
            case PlayerOption.EmergencyProtocol:
                return ("Trigger the emergency protocol", "The evacuation ship carries the cargo and Atlas's memory home. The gate closes for good. This fleet is lost.", G.Danger);
            case PlayerOption.AcceptRecall:
                return ("Accept the recall", "Come home now with what the fleet has aboard.", G.ColdGreen);
            default:
                return ("Refuse the recall", "Stay. The gate closes behind the fleet. The fleet and everything from this run are lost.", G.Danger);
        }
    }

    private void Press(PlayerOption option)
    {
        var s = G.Session;
        var exp = s.Expedition;
        if (exp is null) return;

        if (option == PlayerOption.RefuseRecall && !_confirmRefuse)
        {
            _confirmRefuse = true;
            return;
        }
        _confirmRefuse = false;

        string? piece = option == PlayerOption.TakeSample && exp.SamplesTaken < exp.World.LifePieces.Count ? exp.World.LifePieces[exp.SamplesTaken] : null;
        if (!s.Choose(option))
        {
            Invalidate();
            return;
        }
        switch (option)
        {
            case PlayerOption.Observe:
                SessionLog.AddBridge("Observation logged. The Lanterns learned a little more.", G.ColdGreen);
                break;
            case PlayerOption.TakeSample:
                SessionLog.AddBridge(piece is null ? "A life sample is aboard the Cradles." : $"A life sample is aboard the Cradles. It carries a life piece: {piece}.", G.WarmGreen);
                break;
            case PlayerOption.ReturnHome:
                SessionLog.AddBridge("Order given: return home.", G.Bronze);
                break;
            case PlayerOption.Diplomacy:
                SessionLog.AddBridge("Order given: send the envoys.", G.Bronze);
                break;
            case PlayerOption.War:
            case PlayerOption.GoToWar:
                SessionLog.AddBridge("Order given: war.", G.Danger);
                break;
            case PlayerOption.GoHomeWithWhatWeHave:
                SessionLog.AddBridge("Order given: go home with what we have.", G.Bronze);
                break;
            case PlayerOption.AcceptRecall:
                SessionLog.AddBridge("Recall accepted. The fleet is turning for the gate.", G.Bronze);
                break;
            case PlayerOption.RefuseRecall:
                SessionLog.AddBridge("Recall refused.", G.Danger);
                break;
        }
    }

    // ------------------------------------------------------------------ fleet lost and ending

    private Control BuildFleetLost(GameSession s)
    {
        var row = UiKit.H(12);
        var (card, body) = UiKit.CardV(G.Danger.Darkened(0.3f), UiKit.CardBgDeep, 22, 9);
        UiKit.Width(card, 640);
        var last = s.RunHistory.Count > 0 ? s.RunHistory[^1] : null;
        bool evacuated = last?.Outcome == RunOutcome.FleetLostEvacuated;

        body.AddChild(UiKit.Text("The fleet is lost", 26, G.Text));
        body.AddChild(UiKit.Text(last?.Outcome switch
        {
            RunOutcome.FleetLostEvacuated => $"At {last.WorldName} the emergency protocol was triggered. The gate was closed behind the evacuation ship. Every other ship stayed on the far side.",
            RunOutcome.FleetLostRecallRefused => $"The recall was refused at {last.WorldName}. The gate closed with the fleet beyond it. No ship came back.",
            RunOutcome.FleetLostDestroyed => $"The last warning at {last.WorldName} went unanswered. The fleet was destroyed. The gate has been sealed from our side.",
            _ => "No ship of the fleet remains.",
        }, 15, G.TextDim, wrap: true));
        body.AddChild(UiKit.Rule());

        body.AddChild(UiKit.Text("What the evacuation ship carried home", 16, G.Bronze));
        if (evacuated && last is not null)
        {
            body.AddChild(UiKit.Text($"Knowledge: {last.KnowledgeBanked:0}", 15, G.ColdGreen));
            body.AddChild(UiKit.Text($"Life samples: {last.SamplesBanked}", 15, G.ColdGreen));
            body.AddChild(UiKit.Text(last.LifePiecesBanked.Count == 0 ? "Life pieces: none" : "Life pieces: " + string.Join(", ", last.LifePiecesBanked), 15,
                last.LifePiecesBanked.Count == 0 ? G.ColdGreen : G.WarmGreen, wrap: true));
            body.AddChild(UiKit.Text("Atlas's memory, up to the moment the evacuation ship left.", 15, G.Bronze, wrap: true));
        }
        else
        {
            body.AddChild(UiKit.Text("Nothing. There was no evacuation ship. Nothing gathered on this run came home.", 15, G.Text, wrap: true));
            body.AddChild(UiKit.Text("Atlas will be restored from the record made before the fleet left. He will not remember this run.", 15, G.Bronze, wrap: true));
        }
        body.AddChild(UiKit.Rule());
        body.AddChild(UiKit.Text("Still ours at home", 16, G.Bronze));
        body.AddChild(UiKit.Text($"Half of the materials and fuel: {s.Resources.Materials:0} materials, {s.Resources.Fuel:0} fuel.", 14, G.Text, wrap: true));
        body.AddChild(UiKit.Text("All knowledge, life samples, life pieces, research and the Brain. Nothing already home was touched.", 14, G.Text, wrap: true));
        body.AddChild(UiKit.Dim($"Fleets lost so far: {s.State.LostFleetCount}", 13));
        body.AddChild(UiKit.Spacer(h: 6));
        var commission = UiKit.Btn("Commission a new fleet", () => G.Session.RestoreFleet(), G.Bronze, 18);
        commission.CustomMinimumSize = new Vector2(0, 44);
        body.AddChild(commission);
        body.AddChild(UiKit.Dim("Lumen builds a new fleet and restores Atlas. Needed before the next launch.", 12));
        _commission = commission;

        row.AddChild(card);
        row.AddChild(BuildLog("Bridge log"));
        return row;
    }

    private Button? _commission;

    private Control BuildEnding(GameSession s)
    {
        var centre = new CenterContainer();
        var (card, body) = UiKit.CardV(G.WarmGreen.Darkened(0.2f), UiKit.CardBgDeep, 30, 12, 2);
        UiKit.Width(card, 760);
        body.AddChild(UiKit.Text("It is awake", 34, G.WarmGreen));
        body.AddChild(UiKit.Text("The Brain is whole. For the first time in an age there is a new mind in the Solar System, and it is asking questions nobody has asked before.", 17, G.Text, wrap: true));
        var endings = AtlasLines.For(AtlasEvent.GameWon);
        string line = SessionLog.Atlas.LastOrDefault(x => endings.Contains(x.Text))?.Text ?? endings.FirstOrDefault() ?? "";
        body.AddChild(UiKit.Text("Atlas: \"" + UiKit.Clean(line) + "\"", 16, G.Bronze, wrap: true));
        body.AddChild(UiKit.Rule());
        int worlds = s.MapRecords.Count(r => r.Kind == MapRecordKind.WorldSurveyed);
        body.AddChild(UiKit.Text($"Fleet {s.Fleet.Name}. {s.WorldDateText} of the mission.", 15, G.ColdGreen));
        body.AddChild(UiKit.Text($"Worlds surveyed: {worlds}.   Gates closed behind us: {s.ClosedGates.Count}.   Fleets lost: {s.State.LostFleetCount}.", 15, G.ColdGreen, wrap: true));
        body.AddChild(UiKit.Text($"Life pieces growing in the Great Grove: {s.Resources.LifePieces.Count}.", 15, G.WarmGreen));
        body.AddChild(UiKit.Dim($"Hours with the game open: {s.OpenTimeHours:0.0}", 13));
        body.AddChild(UiKit.Spacer(h: 8));
        body.AddChild(UiKit.Btn("Stay with the fleet", () => G.Session.SetFlag(EndingSeenFlag), G.WarmGreen, 17));
        body.AddChild(UiKit.Dim("The gates are still out there. You can keep exploring.", 12));
        centre.AddChild(card);
        return centre;
    }

    // ------------------------------------------------------------------ test hooks

    /// <summary>For scripted test runs: presses the on-screen button of an option exactly as a click would.</summary>
    public bool DebugPress(PlayerOption option)
    {
        if (!_optionButtons.TryGetValue(option, out var b) || !IsInstanceValid(b) || b.Disabled) return false;
        b.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    /// <summary>For scripted test runs: presses a gate's launch button.</summary>
    public bool DebugLaunch(string gateId)
    {
        if (!_launchButtons.TryGetValue(gateId, out var b) || !IsInstanceValid(b) || b.Disabled) return false;
        b.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }

    /// <summary>For scripted test runs: presses "Commission a new fleet".</summary>
    public bool DebugCommission()
    {
        if (_commission is null || !IsInstanceValid(_commission)) return false;
        _commission.EmitSignal(BaseButton.SignalName.Pressed);
        return true;
    }
}
