using System;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>The Cradle bay: life samples, named life pieces and the worlds they came from. The Brain has its own chamber.</summary>
public partial class CradlePanel : LivePanel
{
    protected override string Signature()
    {
        var s = G.Session;
        var r = s.Resources;
        return $"{string.Join(",", r.LifePieces)}|{r.LifeSamples}|{s.RunHistory.Count}";
    }

    protected override Control Build()
    {
        var s = G.Session;
        var r = s.Resources;
        var row = UiKit.H(16);

        // ---- life
        var left = UiKit.Width(UiKit.V(8), 460);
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

        // ---- where life came from
        var right = UiKit.Fill(UiKit.V(8), true, true);
        var head = UiKit.H(12);
        head.AddChild(UiKit.Fill(UiKit.Heading("Where it came from")));
        head.AddChild(UiKit.Btn("Brain chamber", () => G.OpenPanel("brain"), G.Bronze, 13));
        right.AddChild(head);
        right.AddChild(UiKit.Dim("Every crossing that brought life home. Samples are spent; life pieces stay aboard for good and grow in the Great Grove.", 13, wrap: true));
        var runs = UiKit.V(6);
        var living = s.RunHistory.Where(x => x.SamplesBanked > 0 || x.LifePiecesBanked.Count > 0).Reverse().ToList();
        if (living.Count == 0)
            runs.AddChild(UiKit.Text("No life has come home yet. The Cradles are cold and waiting.", 14, G.ColdGreen, wrap: true));
        foreach (var run in living)
        {
            var (card, body) = UiKit.CardV(G.WarmGreen.Darkened(0.55f), UiKit.CardBgDeep, 10, 2);
            var top = UiKit.H(8);
            top.AddChild(UiKit.Fill(UiKit.Text($"Run {run.Number}: {run.WorldName}", 15, G.Text)));
            top.AddChild(UiKit.Dim(Clock.FormatDate(run.EndedMonth), 12));
            body.AddChild(top);
            body.AddChild(UiKit.Text($"{SessionLog.EncounterName(run.Encounter)}. {run.SamplesBanked} sample{(run.SamplesBanked == 1 ? "" : "s")} banked.", 13, G.WarmGreen));
            if (run.LifePiecesBanked.Count > 0)
                body.AddChild(UiKit.Text("Life pieces: " + string.Join(", ", run.LifePiecesBanked), 13, G.WarmGreen, wrap: true));
            runs.AddChild(card);
        }
        right.AddChild(UiKit.Scroll(runs, "cradle-runs"));
        row.AddChild(right);
        return row;
    }

}
