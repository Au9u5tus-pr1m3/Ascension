using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>Administration: the crew roster, resource ledgers, mission records, letters from the Republic of Sol, and the codex.</summary>
public partial class AdminPanel : LivePanel
{
    private static readonly string[] Sections = { "Crew", "Ledgers", "Mission records", "Republic of Sol", "Codex" };
    private static int _section;
    /// <summary>Which section is shown (0 crew, 1 ledgers, 2 records, 3 Republic, 4 codex). Kept between openings.</summary>
    public static int Section { get => _section; set => _section = Math.Clamp(value, 0, Sections.Length - 1); }
    private static int _entry;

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
        ("The Archive Vault",
            "Where the volunteers of the Long Sleep are kept. Many millions still sleep. About two million are awake and work on the mission's research from the server column at the heart of the Ark.\n\n" +
            "The Commander can wake more in batches. Each batch costs fuel once and makes research a little faster."),
        ("Lumen",
            "The group that runs this mission. Lumen woke you, commissioned the fleet, and will build a new fleet and restore Atlas if one is lost.\n\n" +
            "On paper, Lumen holds a mining and survey licence from the Republic of Sol. Its real aim is the Brain: a new mind, built from what life on far worlds can teach us."),
        ("The Republic of Sol",
            "The government of the Solar System, and the keeper of its records. This is the official account, and it is what Atlas believes.\n\n" +
            "Old Earth was a peaceful, living world. When energy ran short, volunteers chose the Long Sleep so that everyone else could go on thinking. The thinking machines of the Bloom were merged into uploaded people long ago; every mind is a human mind now. Today Earth is a single lifeless city that covers the planet."),
    };

    /// <summary>Letters from the Republic's Bureau of Mines. Flavour only: nothing here asks anything of the player.</summary>
    private static IEnumerable<(string From, string Text)> RepublicLetters(GameSession s)
    {
        int runs = s.RunHistory.Count;
        int quota = 400 + runs * 150;
        yield return ("Bureau of Mines, Republic of Sol",
            $"Licence holder Lumen, survey fleet {s.Fleet.Name}: your assay quota for this reporting period is {quota} tonnes of mixed ore equivalent. Reports are due at the end of each mission year.");
        yield return ("Office of Records, Republic of Sol",
            "A reminder that all survey vessels must log their position with the Office of Records. The Republic keeps perfect records. Thank you for helping us keep them.");
        if (runs >= 1)
            yield return ("Bureau of Mines, Republic of Sol",
                $"Received: survey summary for {runs} crossing{(runs == 1 ? "" : "s")}. Ore grades noted. The Bureau commends the fleet's efficiency and raises next period's quota accordingly.");
        if (s.Resources.Materials >= 200)
            yield return ("Bureau of Mines, Republic of Sol",
                $"Our figures show {s.Resources.Materials:0} units of refined material held aboard. Please confirm whether these are for shipment or for fleet maintenance. No reply is required if for maintenance.");
        if (s.Thinkers.BatchesWoken > 0)
            yield return ("Office of the Long Sleep, Republic of Sol",
                $"Notice: {s.Thinkers.BatchesWoken} batch{(s.Thinkers.BatchesWoken == 1 ? "" : "es")} of volunteers woken for assay work under your licence. The Office thanks them for their service, again.");
        if (s.State.LostFleetCount > 0)
            yield return ("Bureau of Mines, Republic of Sol",
                "The Bureau notes the loss of survey vessels. A replacement licence has been issued without charge. Accidents happen in deep mining.");
        if (s.Brain.CompletedCount >= 3)
            yield return ("Office of Energy, Republic of Sol",
                "The Ark's reactor draw is above the norm for a mining survey. Please check your smelters. This is a courtesy notice.");
    }

    protected override string Signature()
    {
        var s = G.Session;
        return $"{_section}|{_entry}|{s.RunHistory.Count}|{s.MapRecords.Count}|{SessionLog.Ledger.Count}|{s.Thinkers.BatchesWoken}|{s.Brain.CompletedCount}|{s.State.LostFleetCount}|{s.Resources.Materials >= 200}";
    }

    protected override Control Build()
    {
        var row = UiKit.H(16);
        var nav = UiKit.Width(UiKit.V(6), 220);
        nav.AddChild(UiKit.Dim("ADMINISTRATION", 12));
        for (int i = 0; i < Sections.Length; i++)
        {
            int index = i;
            var b = UiKit.Fill(UiKit.Btn(Sections[i], () => _section = index, i == _section ? G.Bronze : null, 15));
            b.Alignment = HorizontalAlignment.Left;
            b.CustomMinimumSize = new Vector2(0, 36);
            nav.AddChild(b);
        }
        nav.AddChild(UiKit.Spacer(h: 10));
        var q = CrewRoster.Find("quartermaster");
        if (q is not null) nav.AddChild(UiKit.Dim($"Office of {q.Name}, {q.Role.ToLowerInvariant()}.", 12, wrap: true));
        row.AddChild(nav);

        var main = _section switch
        {
            0 => BuildCrew(),
            1 => BuildLedgers(),
            2 => BuildRecords(),
            3 => BuildRepublic(),
            _ => BuildCodex(),
        };
        row.AddChild(UiKit.Fill(main, true, true));
        return row;
    }

    // ------------------------------------------------------------------ crew

    private static Control BuildCrew()
    {
        var col = UiKit.V(8);
        col.AddChild(UiKit.Heading("Crew roster", 18));
        col.AddChild(UiKit.Dim("Ten officers, all uploaded human minds in sleeves. Atlas is the eleventh crew member; the Ark is his body.", 13, wrap: true));
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (var c in CrewRoster.All)
        {
            var (card, body) = UiKit.CardV(pad: 10, sep: 2);
            UiKit.Fill(card);
            var top = UiKit.H(8);
            top.AddChild(UiKit.Fill(UiKit.Text(c.Name, 16, G.Bronze)));
            top.AddChild(UiKit.Text(c.Role, 13, G.ColdGreen));
            body.AddChild(top);
            body.AddChild(UiKit.Dim("Post: " + c.Post, 12));
            body.AddChild(UiKit.Text(c.Note, 13, G.Text, wrap: true));
            grid.AddChild(card);
        }
        col.AddChild(UiKit.Scroll(grid, "crew"));
        return col;
    }

    // ------------------------------------------------------------------ ledgers

    private Control BuildLedgers()
    {
        var col = UiKit.V(8);
        col.AddChild(UiKit.Heading("Resource ledgers", 18));
        var totals = UiKit.H(10);
        totals.AddChild(Total("Knowledge", () => $"{G.Session.Resources.Knowledge:0}", G.ColdGreen));
        totals.AddChild(Total("Life samples", () => G.Session.Resources.LifeSamples.ToString(), G.WarmGreen));
        totals.AddChild(Total("Materials", () => $"{G.Session.Resources.Materials:0}", G.ColdGreen));
        totals.AddChild(Total("Fuel", () => $"{G.Session.Resources.Fuel:0}", G.ColdGreen));
        col.AddChild(totals);

        var (card, body) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 12, sep: 4);
        UiKit.Fill(card, true, true);
        body.AddChild(UiKit.Dim("RECENT CHANGES THIS SESSION (newest first)", 12));
        var head = UiKit.H(8);
        head.AddChild(UiKit.Width(UiKit.Dim("When", 12), 130));
        head.AddChild(UiKit.Fill(UiKit.Dim("What", 12)));
        foreach (var name in new[] { "Knowledge", "Samples", "Materials", "Fuel" }) head.AddChild(UiKit.Width(UiKit.Dim(name, 12), 90));
        body.AddChild(head);
        var list = UiKit.V(3);
        if (SessionLog.Ledger.Count == 0)
            list.AddChild(UiKit.Dim("No changes yet this session. Launches, homecomings, research and the Vault all show here.", 13, wrap: true));
        foreach (var e in SessionLog.Ledger.AsEnumerable().Reverse().Take(80))
        {
            var r = UiKit.H(8);
            r.AddChild(UiKit.Width(UiKit.Dim(e.Date, 12), 130));
            r.AddChild(UiKit.Fill(UiKit.Text(e.Cause, 13, G.Text, wrap: true)));
            r.AddChild(Delta(e.Knowledge));
            r.AddChild(Delta(e.Samples));
            r.AddChild(Delta(e.Materials));
            r.AddChild(Delta(e.Fuel));
            list.AddChild(r);
        }
        body.AddChild(UiKit.Scroll(list, "ledger"));
        col.AddChild(card);
        return col;
    }

    private static Control Delta(double v)
    {
        string text = Math.Abs(v) < 0.5 ? "" : (v > 0 ? "+" : "") + $"{v:0}";
        return UiKit.Width(UiKit.Text(text, 13, v > 0 ? G.ColdGreen : G.Warn), 90);
    }

    private Control Total(string name, Func<string> value, Color colour)
    {
        var (card, body) = UiKit.CardV(pad: 12, sep: 1);
        UiKit.Fill(card);
        body.AddChild(UiKit.Dim(name.ToUpperInvariant(), 11));
        var number = UiKit.Text("", 24, colour);
        body.AddChild(number);
        Live.Add(() => number.Text = value());
        return card;
    }

    // ------------------------------------------------------------------ records

    private static Control BuildRecords()
    {
        var col = UiKit.V(8);
        col.AddChild(UiKit.Heading("Mission records and run history", 18));
        var s = G.Session;
        int worlds = s.MapRecords.Count(r => r.Kind == MapRecordKind.WorldSurveyed);
        col.AddChild(UiKit.Text($"Crossings: {s.RunHistory.Count}.   Worlds surveyed: {worlds}.   Gates closed: {s.ClosedGates.Count}.   Fleets lost: {s.State.LostFleetCount}.", 14, G.ColdGreen));
        var (card, body) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 12, sep: 4);
        UiKit.Fill(card, true, true);
        var log = CommsPanel.MakeLog(14);
        log.Text = RecordText();
        body.AddChild(log);
        col.AddChild(card);
        return col;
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
            lines.Add($"[color=#{dim}]{Clock.FormatDate(m.Month)}[/color]  {what}: {SessionLog.Escape(m.Note)}");
        }
        return string.Join("\n", lines);
    }

    // ------------------------------------------------------------------ Republic of Sol

    private static Control BuildRepublic()
    {
        var col = UiKit.V(8);
        col.AddChild(UiKit.Heading("Letters from the Republic of Sol", 18));
        col.AddChild(UiKit.Dim("The official line. The Republic believes this is a mining survey under Lumen's licence. The quartermaster answers these; nothing here needs you.", 13, wrap: true));
        var list = UiKit.V(8);
        foreach (var (from, text) in RepublicLetters(G.Session).Reverse())
        {
            var (card, body) = UiKit.CardV(G.DriveBlue.Darkened(0.5f), new Color("0d1520"), 12, 3);
            body.AddChild(UiKit.Text(from.ToUpperInvariant(), 11, G.DriveBlue.Darkened(0.15f)));
            body.AddChild(UiKit.Text(text, 14, G.Text, wrap: true));
            list.AddChild(card);
        }
        col.AddChild(UiKit.Scroll(list, "republic"));
        return col;
    }

    // ------------------------------------------------------------------ codex

    private static Control BuildCodex()
    {
        var row = UiKit.H(14);
        var entries = UiKit.Width(UiKit.V(6), 260);
        entries.AddChild(UiKit.Heading("Codex", 18));
        for (int i = 0; i < Codex.Length; i++)
        {
            int index = i;
            var b = UiKit.Fill(UiKit.Btn(Codex[i].Title, () => _entry = index, i == _entry ? G.ColdGreen : null, 14));
            b.Alignment = HorizontalAlignment.Left;
            entries.AddChild(b);
        }
        row.AddChild(entries);
        var (card, body) = UiKit.CardV(pad: 16, sep: 8);
        UiKit.Fill(card, true, true);
        var entry = Codex[Math.Clamp(_entry, 0, Codex.Length - 1)];
        body.AddChild(UiKit.Text(entry.Title, 20, G.ColdGreen));
        body.AddChild(UiKit.Rule());
        body.AddChild(UiKit.Scroll(UiKit.Text(entry.Body, 16, G.Text, wrap: true), "codex"));
        row.AddChild(card);
        return row;
    }
}
