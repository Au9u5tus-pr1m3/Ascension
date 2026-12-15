using System;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>
/// Research. With no track set it is the Research wing's summary board (five tracks as columns); with
/// <see cref="Only"/> set it is that track's own lab. Research keeps running while the game is closed.
/// </summary>
public partial class LabPanel : LivePanel
{
    /// <summary>Show only this track (a single lab), or null for the summary board.</summary>
    public ResearchTrack? Only { get; set; }

    private static readonly System.Collections.Generic.Dictionary<ResearchTrack, string> Lore = new()
    {
        [ResearchTrack.Science] = "Telescope benches, polarisation rigs and sample scanners. Everything here makes each world we survey give up more of what it knows.",
        [ResearchTrack.Propulsion] = "Engine test cells and the fuel lines from the Harvesters. Faster crossings mean less time noticed on the far side.",
        [ResearchTrack.Defence] = "Shield plating, point-defence mounts and the memory capture racks. This is the lab that brings people home.",
        [ResearchTrack.Contact] = "Envoy sleeves, language engines and, in a locked bay, the troop landers. How we meet a people decides what we learn from them.",
        [ResearchTrack.Mind] = "Quiet rooms, and the long work of the Brain. Every step here needs life we have met, or a people we have talked with.",
    };
    private static readonly (ResearchTrack Track, string Blurb)[] Tracks =
    {
        (ResearchTrack.Science, "Learn more from every world"),
        (ResearchTrack.Propulsion, "Cross faster, supply ourselves"),
        (ResearchTrack.Defence, "Stay unnoticed, get out alive"),
        (ResearchTrack.Contact, "Talk better, or fight cheaper"),
        (ResearchTrack.Mind, "How thinking works"),
    };

    protected override string Signature()
    {
        var s = G.Session;
        var r = s.Resources;
        return string.Join(",", s.State.Research.Completed) + "|" + string.Join(",", s.State.Research.Active.Select(a => a.NodeId)) + "|" +
               string.Join(",", Enum.GetValues<ResearchTrack>().Select(t =>
               {
                   var next = s.Research.NextOn(t);
                   if (next is null) return "-";
                   s.CanStartResearch(next.Id, out string reason);
                   return reason;
               })) + $"|{r.LifePieces.Count}";
    }

    public static string CostText(ResearchNodeDef n)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (n.CostKnowledge > 0) parts.Add($"{n.CostKnowledge:0} knowledge");
        if (n.CostSamples > 0) parts.Add($"{n.CostSamples} life sample{(n.CostSamples == 1 ? "" : "s")}");
        if (n.CostMaterials > 0) parts.Add($"{n.CostMaterials:0} materials");
        if (n.CostFuel > 0) parts.Add($"{n.CostFuel:0} fuel");
        return parts.Count == 0 ? "Free" : string.Join(", ", parts);
    }

    protected override Control Build()
    {
        var s = G.Session;
        var col = UiKit.V(8);

        var top = UiKit.H(16);
        var note = UiKit.Fill(UiKit.V(1));
        note.AddChild(UiKit.Text("One piece of research can run on each track at a time. The clocks keep running while the game is closed.", 14, G.Text, wrap: true));
        if (s.OfflineSecondsApplied > 1)
            note.AddChild(UiKit.Text($"While you were away, the lab worked for {UiKit.Duration(s.OfflineSecondsApplied)}. That progress has been applied.", 13, G.ColdGreen, wrap: true));
        var mods = s.Modifiers;
        double mind = mods.Total(ResearchEffect.ResearchSpeed);
        var faster = new System.Collections.Generic.List<string>();
        if (mind > 0.001) faster.Add($"Mind research makes new research {mind * 100:0}% shorter");
        if (mods.ThinkerBonus > 0.001) faster.Add($"minds woken in the Archive Vault make it {mods.ThinkerBonus * 100:0.#}% faster");
        if (faster.Count > 0) note.AddChild(UiKit.Dim(string.Join("; ", faster) + ".", 12));
        top.AddChild(note);
        var have = UiKit.Text("", 14, G.ColdGreen);
        have.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        top.AddChild(have);
        Live.Add(() =>
        {
            var r = G.Session.Resources;
            have.Text = $"Knowledge {r.Knowledge:0}     Life samples {r.LifeSamples}     Won through diplomacy {r.DiplomacyKnowledge:0}";
        });
        col.AddChild(top);

        if (Only is ResearchTrack only)
        {
            var blurbOf = Tracks.First(t => t.Track == only).Blurb;
            var head = UiKit.V(2);
            head.AddChild(UiKit.Heading($"{only} track: {blurbOf}", 18));
            head.AddChild(UiKit.Dim(Lore[only], 13, wrap: true));
            var active = s.Research.ActiveOn(only);
            head.AddChild(UiKit.Text(active is null ? "Nothing is running on this track." : $"Running: {s.Research.Find(active.NodeId)?.Name}", 13, active is null ? G.TextDim : G.ColdGreen));
            col.AddChild(head);
            var row = new GridContainer { Columns = 5 };
            row.AddThemeConstantOverride("h_separation", 10);
            foreach (var node in s.Research.Track(only))
            {
                var card = NodeCard(s, node);
                card.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
                row.AddChild(card);
            }
            col.AddChild(UiKit.Scroll(row, "lab"));
            var foot = UiKit.H(8);
            foot.AddChild(UiKit.Fill(UiKit.Dim("Every track's board is in the Research wing.", 12)));
            foot.AddChild(UiKit.Btn("Research wing", () => G.OpenPanel("research"), null, 13));
            col.AddChild(foot);
            return col;
        }

        var grid = UiKit.H(8);
        foreach (var (track, blurb) in Tracks)
        {
            var column = UiKit.Fill(UiKit.V(5));
            column.CustomMinimumSize = new Vector2(100, 0);
            var head = UiKit.V(0);
            head.AddChild(UiKit.Heading(track.ToString(), 18));
            head.AddChild(UiKit.Dim(blurb, 12));
            column.AddChild(head);
            foreach (var node in s.Research.Track(track)) column.AddChild(NodeCard(s, node));
            grid.AddChild(column);
        }
        col.AddChild(UiKit.Scroll(grid, "lab"));
        return col;
    }

    private Control NodeCard(GameSession s, ResearchNodeDef node)
    {
        var def = node;
        bool done = s.Research.IsCompleted(def.Id);
        var active = s.Research.ActiveOn(def.Track);
        bool running = active?.NodeId == def.Id;
        bool isNext = s.Research.NextOn(def.Track)?.Id == def.Id;
        bool canStart = s.CanStartResearch(def.Id, out string reason);

        Color edge = done ? G.ColdGreen.Darkened(0.55f) : running ? G.ColdGreen : isNext ? G.PanelEdge.Lightened(0.15f) : G.PanelEdge.Darkened(0.3f);
        var (card, body) = UiKit.CardV(edge, done || !isNext && !running ? UiKit.CardBgDeep : UiKit.CardBg, 8, 2);
        var title = UiKit.H(6);
        title.AddChild(UiKit.Dim(def.Tier.ToString(), 12));
        var name = UiKit.Text(def.Name, 14, done ? G.ColdGreen : isNext || running ? G.Text : G.TextDim, wrap: true);
        title.AddChild(name);
        body.AddChild(title);
        body.AddChild(UiKit.Text(def.Description, 12, G.TextDim, wrap: true));

        if (done)
        {
            body.AddChild(UiKit.Text("Done", 13, G.ColdGreen));
            return card;
        }

        double seconds = def.DurationMinutes * 60 * s.Modifiers.ResearchTimeMultiplier;
        body.AddChild(UiKit.Text($"Cost: {LabPanel.CostText(def)}", 12, G.Text, wrap: true));
        if (def.RequiredLifePieces > 0 || def.RequiredDiplomacyKnowledge > 0)
        {
            var needs = new System.Collections.Generic.List<string>();
            if (def.RequiredLifePieces > 0) needs.Add($"{def.RequiredLifePieces} life piece{(def.RequiredLifePieces == 1 ? "" : "s")}");
            if (def.RequiredDiplomacyKnowledge > 0) needs.Add($"{def.RequiredDiplomacyKnowledge:0} won through diplomacy");
            body.AddChild(UiKit.Text("Needs (not spent): " + string.Join(", ", needs), 12, G.Text, wrap: true));
        }

        if (running && active is not null)
        {
            var bar = UiKit.Fill(UiKit.Bar(G.ColdGreen, 10));
            var left = UiKit.Text("", 13, G.ColdGreen);
            body.AddChild(bar);
            body.AddChild(left);
            Live.Add(() =>
            {
                var a = G.Session.Research.ActiveOn(def.Track);
                if (a is null || a.NodeId != def.Id) return;
                bar.Value = a.TotalSeconds <= 0 ? 1 : 1 - a.RemainingSeconds / a.TotalSeconds;
                left.Text = $"Running: {UiKit.Duration(a.RemainingSeconds)} left";
            });
            return card;
        }

        string takes = $"Takes {UiKit.Duration(seconds)}";
        if (!isNext)
        {
            body.AddChild(UiKit.Dim(takes + ". Locked: earlier steps first.", 12, wrap: true));
            return card;
        }
        body.AddChild(UiKit.Dim(takes, 12));
        if (def.IsShipUpgrade)
        {
            body.AddChild(UiKit.Text(canStart ? "Ship upgrade: ready to fit in the Dry dock." : "Ship upgrade: fitted in the Dry dock. " + reason, 12, G.Bronze, wrap: true));
            return card;
        }
        var start = UiKit.Btn("Start research", () => G.Session.StartResearch(def.Id), G.ColdGreen, 13);
        if (!canStart) UiKit.Disable(start, reason);
        body.AddChild(start);
        if (!canStart) body.AddChild(UiKit.Text(reason, 12, G.Warn, wrap: true));
        return card;
    }
}
