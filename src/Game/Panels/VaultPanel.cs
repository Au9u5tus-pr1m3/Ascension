using System;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>The Archive Vault: the sleepers of the Long Sleep. Waking a batch costs fuel once and makes research faster.</summary>
public partial class VaultPanel : LivePanel
{
    protected override string Signature()
    {
        var s = G.Session;
        s.CanWakeThinkers(out string reason);
        return $"{s.Thinkers.BatchesWoken}|{reason}";
    }

    private static string Millions(long n) => n >= 1_000_000 ? $"{n / 1_000_000.0:0.##} million" : $"{n:N0}";

    protected override Control Build()
    {
        var s = G.Session;
        var t = s.Thinkers;
        var c = s.Config;
        var row = UiKit.H(16);

        // ---- the sleepers
        var left = UiKit.Fill(UiKit.V(10), true, true);
        left.AddChild(UiKit.Text("Atlas: \"Walk softly in here, Commander. These are the volunteers of the Long Sleep. They gave up thinking so the rest of us could go on. Some of them would like to help again.\"", 16, G.Bronze, wrap: true));

        var counts = UiKit.H(12);
        counts.AddChild(Count("Awake and working", t.BatchesWoken == 0 ? "about 2 million" : "about " + Millions(t.AwakeCount), G.ColdGreen,
            "Thinkers on the research problem, in the server column at the Ark's heart."));
        counts.AddChild(Count("Still dormant", "many millions", G.TextDim,
            "Sleepers held in the Vault since the Energy Crisis. Nobody has counted them all in an age."));
        counts.AddChild(Count("Research speed from the Vault", $"+{t.Bonus * 100:0.#}%", t.Bonus > 0 ? G.ColdGreen : G.TextDim,
            $"Every research clock started from now runs this much faster. The most waking can give is +{c.ThinkerBonusCap * 100:0}%."));
        left.AddChild(counts);

        var (wakeCard, wakeBody) = UiKit.CardV(G.ColdGreen.Darkened(0.3f), pad: 14, sep: 6);
        wakeBody.AddChild(UiKit.Heading("Wake a batch", 18));
        wakeBody.AddChild(UiKit.Dim($"Waking takes power from the reactor core: fuel, paid once. Each batch brings about {Millions(c.ThinkersPerBatch)} more minds to the work. " +
                                    "Every batch helps a little less than the one before; the newest minds need the most teaching.", 13, wrap: true));
        bool can = s.CanWakeThinkers(out string reason);
        if (t.IsCapped)
        {
            wakeBody.AddChild(UiKit.Text("The lab cannot use more minds than this. Research is as fast as waking can make it.", 14, G.ColdGreen, wrap: true));
        }
        else
        {
            var line = UiKit.H(16);
            var wake = UiKit.Btn($"Wake batch {t.BatchesWoken + 1}", () => G.Session.WakeThinkers(), G.ColdGreen, 16);
            wake.CustomMinimumSize = new Vector2(200, 40);
            if (!can) UiKit.Disable(wake, reason);
            line.AddChild(wake);
            var info = UiKit.V(1);
            info.AddChild(UiKit.Text($"Costs {t.NextFuelCost:0} fuel once.", 14, G.Text));
            info.AddChild(UiKit.Text($"Research +{t.NextBonus * 100:0.#}% faster (to +{(t.Bonus + t.NextBonus) * 100:0.#}%).", 14, G.ColdGreen));
            var have = UiKit.Dim("", 12);
            info.AddChild(have);
            Live.Add(() => have.Text = $"Fuel in the stores: {G.Session.Resources.Fuel:0}");
            line.AddChild(info);
            wakeBody.AddChild(line);
            if (!can) wakeBody.AddChild(UiKit.Text(reason, 13, G.Warn, wrap: true));
        }
        left.AddChild(wakeCard);
        left.AddChild(UiKit.Dim("Woken minds speed up research started after they wake. Research already running keeps its clock.", 12, wrap: true));
        row.AddChild(left);

        // ---- batches
        var (tableCard, tableBody) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 12, sep: 3);
        UiKit.Width(tableCard, 420);
        tableBody.AddChild(UiKit.Heading("Batches", 18));
        tableBody.AddChild(UiKit.Dim("What each batch adds to research speed.", 12));
        var list = UiKit.V(2);
        int shown = Math.Max(t.BatchesWoken + 3, 8);
        double running = 0;
        for (int i = 0; i < shown; i++)
        {
            double before = running;
            running = ThinkerSystem.BonusFor(c, i + 1);
            double gain = running - before;
            if (gain <= 1e-9) { list.AddChild(UiKit.Dim("No more batches help: the limit is reached.", 12)); break; }
            bool woken = i < t.BatchesWoken;
            var r = UiKit.H(8);
            r.AddChild(UiKit.Swatch(woken ? G.ColdGreen : G.PanelEdge, 8));
            r.AddChild(UiKit.Width(UiKit.Text($"Batch {i + 1}", 14, woken ? G.Text : G.TextDim), 90));
            r.AddChild(UiKit.Width(UiKit.Text($"+{gain * 100:0.#}%", 14, woken ? G.ColdGreen : G.TextDim), 70));
            r.AddChild(UiKit.Text(woken ? "awake" : i == t.BatchesWoken ? $"next: {c.ThinkerBatchFuelCost + i * c.ThinkerBatchFuelCostStep:0} fuel" : $"{c.ThinkerBatchFuelCost + i * c.ThinkerBatchFuelCostStep:0} fuel", 13, woken ? G.ColdGreen.Darkened(0.2f) : G.TextDim));
            list.AddChild(r);
        }
        tableBody.AddChild(UiKit.Scroll(list, "batches"));
        UiKit.Fill(tableCard, false, true);
        row.AddChild(tableCard);
        return row;
    }

    private static Control Count(string name, string value, Color colour, string note)
    {
        var (card, body) = UiKit.CardV(pad: 12, sep: 2);
        UiKit.Fill(card);
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        body.AddChild(UiKit.Dim(name.ToUpperInvariant(), 11));
        body.AddChild(UiKit.Text(value, 24, colour));
        body.AddChild(UiKit.Dim(note, 12, wrap: true));
        return card;
    }
}
