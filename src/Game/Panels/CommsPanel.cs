using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>Comms: everything Atlas has said, things to ask him, the mission record and a short codex.</summary>
public partial class CommsPanel : LivePanel
{
    /// <summary>Topic buttons and a few words that pick the matching memory from Atlas's own lines.</summary>
    private static readonly (string Topic, string Key)[] Topics =
    {
        ("The Bloom", "the Bloom:"),
        ("The Merge", "came the Merge"),
        ("The First", "The First went"),
        ("The Long Sleep", "Long Sleep"),
        ("The Dyson Swarm", "Dyson Swarm"),
        ("The Silence of Earth", "Silence of Earth"),
        ("The Ceiling", "The Ceiling is"),
        ("Lumen's licence", "Lumen runs"),
        ("Who you were", "I was a person"),
    };

    private static readonly (string Title, string Body)[] Codex =
    {
        ("Entropy Gates",
            "Frames about 1,000 km across, standing along the path the Sun takes through the galaxy, close to the Solar System. We did not build them. We only reach them.\n\n" +
            "A fleet can cross a gate from the day the Lanterns find it. Each gate has a countdown: the time until the Solar System arrives at it. Once the Solar System has passed a gate, it closes for good and stays on the map as a record."),
        ("The twin universe",
            "Every crossing leads to the same other place: a twin of our universe, inverted. Each gate opens beside a different far world there.\n\n" +
            "The two sides are out of step in time, by a different number of years at every gate. A fleet on the far side is noticed more with every minute it stays."),
        ("Our Ascendants",
            "Our name for whoever left the gates on the Sun's road. Nobody has met them. The mission crosses each gate hoping to find them, or to find life that can teach us to think new thoughts again.\n\n" +
            "So far every survey has ended the same way in the record: no Ascendants."),
        ("Sleeves",
            "A sleeve is a body made for a mind to wear. Everyone alive is an uploaded mind, and a sleeve is how one of us walks, holds things and stands on a deck.\n\n" +
            "Lumen woke you into a new sleeve for this mission. Atlas wears a ship instead: he is a person, and the Ark is his body."),
        ("The Great Grove",
            "The heart of the Ark. Every tree in it is a hologram: light and memory, kept running so the ship remembers what it is looking for.\n\n" +
            "Each life piece the fleet brings home takes a place there and grows for real. Cold green is a hologram. Warm green is alive."),
        ("Lumen",
            "The group that runs this mission. Lumen woke you, commissioned the fleet, and will build a new fleet and restore Atlas if one is lost.\n\n" +
            "On paper, Lumen holds a mining and survey licence from the Republic of Sol. Its real aim is the Brain: a new mind, built from what life on far worlds can teach us."),
        ("The Republic of Sol",
            "The government of the Solar System, and the keeper of its records. This is the official account, and it is what Atlas believes.\n\n" +
            "Old Earth was a peaceful, living world. When energy ran short, volunteers chose the Long Sleep so that everyone else could go on thinking. The thinking machines of the Bloom were merged into uploaded people long ago; no machine minds exist now. Today Earth is a single lifeless city that covers the planet."),
    };

    private static int _entry;
    private RichTextLabel? _atlasLog;
    private int _atlasCount = -1;

    protected override string Signature() => $"{_entry}|{G.Session.RunHistory.Count}|{G.Session.MapRecords.Count}";

    protected override Control Build()
    {
        var row = UiKit.H(14);

        // ---- Atlas's log
        var (logCard, logBody) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 12, sep: 5);
        UiKit.Fill(logCard, true, true);
        logBody.AddChild(UiKit.Heading("Atlas's log", 18));
        logBody.AddChild(UiKit.Dim("Everything Atlas has said since you opened the game, newest first.", 12));
        var log = MakeLog(14);
        logBody.AddChild(log);
        _atlasLog = log;
        _atlasCount = -1;
        Live.Add(() =>
        {
            if (_atlasLog is null || _atlasCount == SessionLog.Atlas.Count) return;
            _atlasCount = SessionLog.Atlas.Count;
            _atlasLog.Text = SessionLog.Atlas.Count == 0
                ? $"[color=#{G.TextDim.ToHtml(false)}]Atlas has not spoken yet this session. Ask him something.[/color]"
                : string.Join("\n\n", SessionLog.Atlas.AsEnumerable().Reverse().Select(x =>
                    $"[color=#{G.TextDim.ToHtml(false)}]{x.Date}[/color]\n[color=#{G.Bronze.Lightened(0.2f).ToHtml(false)}]{SessionLog.Escape(x.Text)}[/color]"));
        });
        row.AddChild(logCard);

        // ---- ask + records
        var middle = UiKit.Width(UiKit.V(10), 430);
        var (askCard, askBody) = UiKit.CardV(pad: 12, sep: 6);
        askBody.AddChild(UiKit.Heading("Tell me about...", 18));
        var topics = new GridContainer { Columns = 2 };
        topics.AddThemeConstantOverride("h_separation", 6);
        topics.AddThemeConstantOverride("v_separation", 6);
        foreach (var (topic, key) in Topics)
        {
            string k = key;
            topics.AddChild(UiKit.Fill(UiKit.Btn(topic, () => Ask(k), null, 14)));
        }
        topics.AddChild(UiKit.Fill(UiKit.Btn("Anything at all", () => G.Atlas(AtlasEvent.RandomHistory), G.Bronze, 14)));
        askBody.AddChild(topics);
        middle.AddChild(askCard);

        var (recCard, recBody) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 12, sep: 5);
        UiKit.Fill(recCard, true, true);
        recBody.AddChild(UiKit.Heading("Mission record", 18));
        var records = MakeLog(13);
        records.Text = RecordText();
        recBody.AddChild(records);
        middle.AddChild(recCard);
        row.AddChild(middle);

        // ---- codex
        var (codexCard, codexBody) = UiKit.CardV(pad: 12, sep: 6);
        UiKit.Width(codexCard, 420);
        codexBody.AddChild(UiKit.Heading("Codex", 18));
        var entries = new GridContainer { Columns = 2 };
        entries.AddThemeConstantOverride("h_separation", 6);
        entries.AddThemeConstantOverride("v_separation", 6);
        for (int i = 0; i < Codex.Length; i++)
        {
            int index = i;
            entries.AddChild(UiKit.Fill(UiKit.Btn(Codex[i].Title, () => _entry = index, i == _entry ? G.ColdGreen : null, 13)));
        }
        codexBody.AddChild(entries);
        codexBody.AddChild(UiKit.Rule());
        var entry = Codex[System.Math.Clamp(_entry, 0, Codex.Length - 1)];
        codexBody.AddChild(UiKit.Text(entry.Title, 18, G.ColdGreen));
        var text = UiKit.Text(entry.Body, 14, G.Text, wrap: true);
        codexBody.AddChild(UiKit.Scroll(text, "codex"));
        row.AddChild(codexCard);
        return row;
    }

    private static RichTextLabel MakeLog(int size)
    {
        var log = new RichTextLabel
        {
            BbcodeEnabled = true, ScrollActive = true,
            SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            FocusMode = FocusModeEnum.None,
        };
        log.AddThemeFontSizeOverride("normal_font_size", size);
        return log;
    }

    private static void Ask(string key)
    {
        string? line = AtlasLines.For(AtlasEvent.RandomHistory).FirstOrDefault(l => l.Contains(key));
        if (line is null) G.Atlas(AtlasEvent.RandomHistory);
        else G.Say(line);
    }

    private static string RecordText()
    {
        var s = G.Session;
        string dim = G.TextDim.ToHtml(false), cold = G.ColdGreen.ToHtml(false), warm = G.WarmGreen.ToHtml(false),
               warn = G.Warn.ToHtml(false), danger = G.Danger.ToHtml(false), bronze = G.Bronze.ToHtml(false);
        var lines = new List<string> { $"[color=#{bronze}]Runs[/color]" };
        if (s.RunHistory.Count == 0) lines.Add($"[color=#{dim}]No crossings yet.[/color]");
        foreach (var r in s.RunHistory.Reverse())
        {
            bool lost = r.Outcome is RunOutcome.FleetLostDestroyed or RunOutcome.FleetLostEvacuated or RunOutcome.FleetLostRecallRefused;
            lines.Add($"[color=#{dim}]{Clock.FormatDate(r.EndedMonth)}[/color]  Run {r.Number}, {SessionLog.Escape(r.WorldName)} via {SessionLog.Escape(SessionLog.GateName(r.GateId))}");
            lines.Add($"    [color=#{cold}]{SessionLog.EncounterName(r.Encounter)}.[/color] [color=#{(lost ? danger : cold)}]{SessionLog.OutcomeText(r)}.[/color]");
            lines.Add($"    Banked {r.KnowledgeBanked:0} knowledge, {r.SamplesBanked} samples" +
                      (r.LifePiecesBanked.Count > 0 ? $", [color=#{warm}]{SessionLog.Escape(string.Join(", ", r.LifePiecesBanked))}[/color]" : "") + $". Threat {r.FinalThreat:0}.");
        }
        lines.Add("");
        lines.Add($"[color=#{bronze}]Map records[/color]");
        if (s.MapRecords.Count == 0) lines.Add($"[color=#{dim}]Nothing is on the map yet.[/color]");
        foreach (var m in s.MapRecords.Reverse())
        {
            string what = m.Kind == MapRecordKind.GateClosed
                ? $"[color=#{warn}]{SessionLog.Escape(m.GateName)}[/color]"
                : $"{SessionLog.Escape(m.World?.Name ?? "A world")} ({SessionLog.Escape(m.GateName)})";
            lines.Add($"[color=#{dim}]{Clock.FormatDate(m.Month)}[/color]  {what}: {SessionLog.Escape(UiKit.Clean(m.Note))}");
        }
        return string.Join("\n", lines);
    }
}
