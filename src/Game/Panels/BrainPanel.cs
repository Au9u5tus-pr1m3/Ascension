using System;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>The Brain chamber: the ten-node build, in order, and the hours the last node waits for.</summary>
public partial class BrainPanel : LivePanel
{
    protected override string Signature()
    {
        var s = G.Session;
        var r = s.Resources;
        s.CanBuildNextBrainNode(out string reason);
        return $"{string.Join(",", s.State.Brain.Completed)}|{string.Join(",", s.State.Research.Completed)}|{r.LifePieces.Count}|{r.LifeSamples}|" +
               $"{Math.Floor(r.Knowledge)}|{Math.Floor(r.DiplomacyKnowledge)}|{reason}";
    }

    protected override Control Build()
    {
        var s = G.Session;
        var col = UiKit.V(8);
        var head = UiKit.H(14);
        head.AddChild(UiKit.Heading("The Brain"));
        int total = s.Brain.Nodes.Count;
        var progress = UiKit.Fill(UiKit.Bar(G.Bronze, 14));
        progress.MaxValue = Math.Max(1, total);
        progress.Value = s.Brain.CompletedCount;
        head.AddChild(progress);
        head.AddChild(UiKit.Text($"{s.Brain.CompletedCount} of {total} nodes built", 15, G.Bronze));
        col.AddChild(head);
        col.AddChild(UiKit.Dim(s.Brain.IsComplete
            ? "The Brain is whole."
            : "Ten nodes, built in order. Each needs finished research and a number of different life pieces; four need knowledge won through diplomacy. Building is instant once everything is met.", 13, wrap: true));

        // The last node waits for time with the game open; keep that visible from the start.
        double floor = s.Config.BrainOpenTimeFloorHours;
        var (hoursCard, hoursBody) = UiKit.CardV(G.Bronze.Darkened(0.4f), UiKit.CardBgDeep, 10, 3);
        var hoursRow = UiKit.H(12);
        var hoursText = UiKit.Text("", 15, G.Bronze);
        hoursRow.AddChild(hoursText);
        var hoursBar = UiKit.Fill(UiKit.Bar(G.Bronze, 10));
        hoursBar.MaxValue = Math.Max(0.01, floor);
        hoursRow.AddChild(hoursBar);
        hoursBody.AddChild(hoursRow);
        string lastName = System.Linq.Enumerable.LastOrDefault(s.Brain.Nodes, n => n.RequiresOpenTimeFloor)?.Name ?? "The last node";
        hoursBody.AddChild(UiKit.Dim($"The last node, {lastName}, also needs {floor:0.#} hours with the game open. A mind takes time to settle; it cannot be rushed.", 12, wrap: true));
        Live.Add(() =>
        {
            double h = G.Session.OpenTimeHours;
            hoursText.Text = $"Hours open: {Math.Min(h, floor):0.0} of {floor:0.#}";
            hoursBar.Value = Math.Min(h, floor);
        });
        col.AddChild(hoursCard);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        var next = s.Brain.Next;
        for (int i = 0; i < total; i++) grid.AddChild(NodeCard(s, s.Brain.Nodes[i], i, next));
        col.AddChild(UiKit.Scroll(grid, "brain"));
        return col;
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
