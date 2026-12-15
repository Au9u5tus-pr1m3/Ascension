using System;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>The Cradle bay: life samples, named life pieces, and the ten-node Brain build.</summary>
public partial class CradlePanel : LivePanel
{
    protected override string Signature()
    {
        var s = G.Session;
        var r = s.Resources;
        s.CanBuildNextBrainNode(out string reason);
        // Hours are shown to one decimal, so the layout only needs to follow that.
        return $"{string.Join(",", s.State.Brain.Completed)}|{string.Join(",", s.State.Research.Completed)}|{string.Join(",", r.LifePieces)}|{r.LifeSamples}|" +
               $"{Math.Floor(r.Knowledge)}|{Math.Floor(r.DiplomacyKnowledge)}|{reason}";
    }

    protected override Control Build()
    {
        var s = G.Session;
        var r = s.Resources;
        var row = UiKit.H(16);

        // ---- life
        var left = UiKit.Width(UiKit.V(8), 360);
        left.AddChild(UiKit.Heading("Life aboard"));
        var (sampleCard, sampleBody) = UiKit.CardV(pad: 12, sep: 2);
        var sampleTop = UiKit.H(8);
        sampleTop.AddChild(UiKit.Fill(UiKit.Text("Life samples", 17)));
        sampleTop.AddChild(UiKit.Text(r.LifeSamples.ToString(), 24, G.WarmGreen));
        sampleBody.AddChild(sampleTop);
        sampleBody.AddChild(UiKit.Dim("Living material kept by the Cradles. Spent on research and on Brain nodes.", 12, wrap: true));
        left.AddChild(sampleCard);

        var (pieceCard, pieceBody) = UiKit.CardV(pad: 12, sep: 3);
        UiKit.Fill(pieceCard, true, true);
        var pieceTop = UiKit.H(8);
        pieceTop.AddChild(UiKit.Fill(UiKit.Text("Life pieces", 17)));
        pieceTop.AddChild(UiKit.Text($"{r.LifePieces.Count}", 24, G.WarmGreen));
        pieceBody.AddChild(pieceTop);
        pieceBody.AddChild(UiKit.Dim("Each is a different kind of living thing, named when it came aboard. They are never spent: the Brain needs to have met them.", 12, wrap: true));
        var list = UiKit.V(2);
        var origins = GrovePanel.Origins();
        if (r.LifePieces.Count == 0)
            list.AddChild(UiKit.Text("None yet. Take samples on a living world, or win a people's trust.", 13, G.ColdGreen, wrap: true));
        foreach (var piece in r.LifePieces)
        {
            var line = UiKit.H(8);
            line.AddChild(UiKit.Swatch(G.WarmGreen, 8));
            line.AddChild(UiKit.Fill(UiKit.Text(piece, 14, G.WarmGreen)));
            line.AddChild(UiKit.Dim(origins.TryGetValue(piece, out var w) ? w : "", 12));
            list.AddChild(line);
        }
        pieceBody.AddChild(UiKit.Scroll(list, "pieces"));
        left.AddChild(pieceCard);
        row.AddChild(left);

        // ---- brain
        var right = UiKit.Fill(UiKit.V(8), true, true);
        var head = UiKit.H(14);
        head.AddChild(UiKit.Heading("The Brain"));
        int total = s.Brain.Nodes.Count;
        var progress = UiKit.Fill(UiKit.Bar(G.Bronze, 14));
        progress.MaxValue = Math.Max(1, total);
        progress.Value = s.Brain.CompletedCount;
        head.AddChild(progress);
        head.AddChild(UiKit.Text($"{s.Brain.CompletedCount} of {total} nodes built", 15, G.Bronze));
        right.AddChild(head);
        right.AddChild(UiKit.Dim(s.Brain.IsComplete
            ? "The Brain is whole."
            : "Ten nodes, built in order. Each needs finished research and a number of different life pieces; four need knowledge won through diplomacy. Building is instant once everything is met.", 13, wrap: true));

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        var next = s.Brain.Next;
        for (int i = 0; i < total; i++) grid.AddChild(NodeCard(s, s.Brain.Nodes[i], i, next));
        right.AddChild(UiKit.Scroll(grid, "brain"));
        row.AddChild(right);
        return row;
    }

    private Control NodeCard(GameSession s, BrainNodeDef node, int index, BrainNodeDef? next)
    {
        var r = s.Resources;
        bool done = s.State.Brain.Completed.Contains(node.Id);
        bool isNext = next?.Id == node.Id;
        var (card, body) = UiKit.CardV(done ? G.Bronze.Darkened(0.4f) : isNext ? G.Bronze : G.PanelEdge.Darkened(0.2f), isNext ? UiKit.CardBg : UiKit.CardBgDeep, 10, 3, isNext ? 2 : 1);
        UiKit.Fill(card);
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;

        var top = UiKit.H(8);
        top.AddChild(UiKit.Dim($"{index + 1}", 13));
        top.AddChild(UiKit.Fill(UiKit.Text(node.Name, 16, done ? G.Bronze : isNext ? G.Text : G.TextDim)));
        top.AddChild(UiKit.Text(done ? "Built" : isNext ? "Next to build" : "Later", 13, done ? G.Bronze : isNext ? G.ColdGreen : G.TextDim));
        body.AddChild(top);
        if (done) return card;

        foreach (var id in node.RequiredResearch)
            body.AddChild(UiKit.Requirement("Research: " + (s.Research.Find(id)?.Name ?? id), s.Research.IsCompleted(id)));
        if (node.RequiredLifePieces > 0)
            body.AddChild(UiKit.Requirement($"{node.RequiredLifePieces} different life piece{(node.RequiredLifePieces == 1 ? "" : "s")} (have {r.LifePieces.Count})", r.LifePieces.Count >= node.RequiredLifePieces));
        if (node.RequiredDiplomacyKnowledge > 0)
            body.AddChild(UiKit.Requirement($"{node.RequiredDiplomacyKnowledge:0} knowledge won through diplomacy (have {r.DiplomacyKnowledge:0})", r.DiplomacyKnowledge >= node.RequiredDiplomacyKnowledge));
        if (node.CostKnowledge > 0)
            body.AddChild(UiKit.Requirement($"Cost: {node.CostKnowledge:0} knowledge (have {r.Knowledge:0})", r.Knowledge >= node.CostKnowledge));
        if (node.CostSamples > 0)
            body.AddChild(UiKit.Requirement($"Cost: {node.CostSamples} life sample{(node.CostSamples == 1 ? "" : "s")} (have {r.LifeSamples})", r.LifeSamples >= node.CostSamples));
        if (node.RequiresOpenTimeFloor)
        {
            double floor = s.Config.BrainOpenTimeFloorHours;
            var line = UiKit.H(6);
            var mark = UiKit.Swatch(G.Warn, 8);
            var text = UiKit.Text("", 13, G.Text, wrap: true);
            var state = UiKit.Text("", 13, G.Warn);
            line.AddChild(mark); line.AddChild(text); line.AddChild(state);
            body.AddChild(line);
            Live.Add(() =>
            {
                double hours = G.Session.OpenTimeHours;
                bool met = hours >= floor;
                text.Text = $"Hours with the game open: {Math.Min(hours, floor):0.0} of {floor:0.#}";
                state.Text = met ? "met" : "not yet";
                mark.Color = met ? G.ColdGreen : G.Warn;
                UiKit.Colour(state, met ? G.ColdGreen : G.Warn);
            });
        }

        if (isNext)
        {
            bool can = s.CanBuildNextBrainNode(out string reason);
            var build = UiKit.Btn(node.RequiresOpenTimeFloor ? "Build the last node" : "Build this node", () => G.Session.BuildNextBrainNode(), G.Bronze, 15);
            if (!can) UiKit.Disable(build, reason);
            body.AddChild(build);
            // The last node also waits on open time, which changes without a rebuild.
            if (node.RequiresOpenTimeFloor)
                Live.Add(() => build.Disabled = !G.Session.CanBuildNextBrainNode(out _));
        }
        return card;
    }
}
