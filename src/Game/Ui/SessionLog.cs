using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Godot;

namespace Ascension.Game.Ui;

/// <summary>
/// What was said and what happened since the game was opened. Panels are freed when closed, so the
/// always-on HUD feeds these lists and the panels only read them.
/// </summary>
public static class SessionLog
{
    public sealed record Entry(string Date, string Text, Color Colour);

    private const int Max = 300;

    /// <summary>Every line Atlas has said this session, oldest first.</summary>
    public static readonly List<Entry> Atlas = new();
    /// <summary>The bridge's running log, oldest first.</summary>
    public static readonly List<Entry> Bridge = new();

    private static string Now => G.Session.WorldDateText;

    public static void AddAtlas(string text)
    {
        Atlas.Add(new Entry(Now, text, G.Bronze));
        if (Atlas.Count > Max) Atlas.RemoveAt(0);
    }

    public static void AddBridge(string text, Color? colour = null)
    {
        Bridge.Add(new Entry(Now, text, colour ?? G.Text));
        if (Bridge.Count > Max) Bridge.RemoveAt(0);
    }

    public static string GateName(string gateId) => G.Session.GateSchedule.Find(gateId)?.Name ?? "A gate";

    public static string PhaseName(ExpeditionPhase p) => p switch
    {
        ExpeditionPhase.Crossing => "Crossing",
        ExpeditionPhase.Scouting => "Scouting",
        ExpeditionPhase.Survey => "Survey",
        ExpeditionPhase.Encounter => "Encounter",
        _ => "Return",
    };

    public static string EncounterName(EncounterType? t) => t switch
    {
        EncounterType.NoLife => "No life",
        EncounterType.NonIntelligentLife => "Life, no minds",
        EncounterType.TypeI => "Type I civilization",
        EncounterType.TypeII => "Type II civilization",
        _ => "Not reached",
    };

    public static string OutcomeText(RunRecord r) => r.Outcome switch
    {
        RunOutcome.Returned => "Came home",
        RunOutcome.ForcedRecall => "Recalled as the gate window ended",
        RunOutcome.FleetLostEvacuated => "Fleet lost; the evacuation ship came home",
        RunOutcome.FleetLostDestroyed => "Fleet destroyed; nothing came home",
        _ => "Fleet lost behind a closed gate",
    };

    public static string CargoText(double knowledge, int samples, IReadOnlyCollection<string> pieces)
    {
        string text = $"{knowledge:0} knowledge, {samples} life sample{(samples == 1 ? "" : "s")}";
        if (pieces.Count > 0) text += ", life pieces: " + string.Join(", ", pieces);
        return text;
    }

    /// <summary>Turns core events into bridge log lines. Called once per event by the HUD.</summary>
    public static void Feed(GameEvent e)
    {
        switch (e)
        {
            case ExpeditionStarted s:
                AddBridge($"The order is given. The fleet enters {GateName(s.GateId)}, bound for {s.World.Name}." +
                          (s.IsTutorial ? " First run: Atlas will talk you through it." : ""), G.Bronze);
                break;
            case PhaseChanged p:
                AddBridge(p.Phase switch
                {
                    ExpeditionPhase.Crossing => "Crossing: the fleet is threading the gate.",
                    ExpeditionPhase.Scouting => "Scouting: we are on the far side. Seedrunners are fanning out.",
                    ExpeditionPhase.Survey => "Survey: Descenders are going down to the world.",
                    ExpeditionPhase.Encounter => G.Session.Expedition?.Stage switch
                    {
                        EncounterStage.Diplomacy => "Talks have begun. This will take a while.",
                        EncounterStage.War => "The Wardens are moving. War has begun.",
                        _ => "Encounter: the survey has found what this world holds.",
                    },
                    _ => "Return: the fleet is crossing back to the home side.",
                }, G.ColdGreen);
                break;
            case EncounterStarted enc:
                AddBridge(enc.Type switch
                {
                    EncounterType.NoLife => $"{enc.World.Name} is empty. No life found.",
                    EncounterType.NonIntelligentLife => $"Life on {enc.World.Name}. Nothing that thinks, but it is alive.",
                    EncounterType.TypeI => $"A Type I civilization on {enc.World.Name}. They have seen us. Talk, or fight.",
                    _ => $"A Type II civilization at {enc.World.Name}. Far stronger than we are.",
                }, enc.Type switch
                {
                    EncounterType.NonIntelligentLife => G.WarmGreen,
                    EncounterType.TypeI => G.Warn,
                    EncounterType.TypeII => G.Danger,
                    _ => G.Text,
                });
                break;
            case ThreatChanged t:
                AddBridge($"{t.Cause}. Threat is now {t.Threat:0}.", G.Warn);
                break;
            case TalksLost:
                AddBridge("The talks are lost. Go home with what we have, or go to war.", G.Danger);
                break;
            case DiplomacyWon d:
                AddBridge($"The talks held. {d.KnowledgeGained:0} knowledge won through diplomacy, and a gift of life.", G.WarmGreen);
                break;
            case WarWon w:
                AddBridge($"The war is over. {w.SamplesGained} samples taken. Little was learned.", G.Warn);
                break;
            case TypeIIWarning w:
                AddBridge($"WARNING {w.Level} of {w.Of}. " + (w.Level >= w.Of
                    ? "This is the last one. Trigger the emergency protocol."
                    : "They are closing on the fleet."), G.Danger);
                break;
            case EmergencyProtocolTriggered:
                AddBridge("Emergency protocol triggered. The evacuation ship is away. The gate is being closed behind it.", G.Danger);
                break;
            case ForcedRecall f:
                AddBridge($"{GateName(f.GateId)}: the window has ended. Recall the fleet now or lose it.", G.Danger);
                break;
            case ExpeditionReturned r:
                AddBridge($"The fleet is home from {r.Run.WorldName}. Banked: " +
                          CargoText(r.Run.KnowledgeBanked, r.Run.SamplesBanked, r.Run.LifePiecesBanked) + ".", G.Bronze);
                break;
            case FleetLost l:
                AddBridge(l.Evacuated
                    ? "The fleet is lost. The evacuation ship reached home with this run's cargo."
                    : "The fleet is lost. Nothing from this run came home.", G.Danger);
                break;
            case FleetRestored:
                AddBridge("Lumen has commissioned a new fleet. Atlas has been restored.", G.Bronze);
                break;
            case GateClosed c when c.Reason != GateCloseReason.WindowEnded:
                AddBridge($"{GateName(c.GateId)} is closed for good.", G.Warn);
                break;
        }
    }

    /// <summary>The newest entries first, as BBCode for a RichTextLabel.</summary>
    public static string ToBbCode(IEnumerable<Entry> entries, int limit = 120)
    {
        var lines = entries.Reverse().Take(limit)
            .Select(x => $"[color=#{G.TextDim.ToHtml(false)}]{x.Date}[/color]  [color=#{x.Colour.ToHtml(false)}]{Escape(UiKit.Clean(x.Text))}[/color]");
        return string.Join("\n", lines);
    }

    public static string Escape(string text) => text.Replace("[", "[lb]");
}
