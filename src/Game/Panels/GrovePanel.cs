using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>The Great Grove: a calm list of every life piece. Holograms are cold green; only real life is warm.</summary>
public partial class GrovePanel : LivePanel
{
    protected override string Signature() => string.Join(",", G.Session.Resources.LifePieces);

    /// <summary>Which world each life piece came from, read from the permanent map records.</summary>
    public static Dictionary<string, string> Origins()
    {
        var origins = new Dictionary<string, string>();
        foreach (var record in G.Session.MapRecords.Where(r => r.Kind == MapRecordKind.WorldSurveyed))
            foreach (var piece in record.LifePieces)
                origins.TryAdd(piece, record.World?.Name ?? "an unnamed world");
        return origins;
    }

    protected override Control Build()
    {
        var s = G.Session;
        var have = s.Resources.LifePieces;
        var origins = Origins();
        int total = Math.Max(s.Config.LifePiecePool.Count, have.Count);

        var col = UiKit.V(10);
        var top = UiKit.H(16);
        var words = UiKit.Fill(UiKit.V(2));
        // A quiet line in Atlas's own words; picked by how full the Grove is so it changes slowly.
        var lines = AtlasLines.For(AtlasEvent.GroveIntro);
        string line = have.Count == 0
            ? (lines.Count > 0 ? lines[Math.Min(2, lines.Count - 1)] : "")
            : have.Count >= total
                ? "Every place is filled. I did not think I would see the day. Walk slowly, Commander."
                : $"{have.Count} of them are real now. I check on them more often than I need to.";
        words.AddChild(UiKit.Text("Atlas: \"" + UiKit.Clean(line) + "\"", 16, G.Bronze, wrap: true));
        words.AddChild(UiKit.Dim("Cold green trees are holograms holding a place. Warm green ones are alive, grown from life pieces the fleet brought home.", 13, wrap: true));
        top.AddChild(words);
        var count = UiKit.V(0);
        count.AddChild(UiKit.Text($"{have.Count} of {total}", 28, have.Count > 0 ? G.WarmGreen : G.ColdGreen));
        count.AddChild(UiKit.Dim("places hold real life", 12));
        top.AddChild(count);
        col.AddChild(top);

        var grid = new GridContainer { Columns = 6 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        for (int i = 0; i < total; i++)
        {
            bool real = i < have.Count;
            var (card, body) = UiKit.CardV(real ? G.WarmGreen.Darkened(0.45f) : G.ColdGreen.Darkened(0.72f), real ? new Color("101c12") : UiKit.CardBgDeep, 8, 1);
            UiKit.Fill(card);
            card.CustomMinimumSize = new Vector2(0, 150);
            var glyph = new TreeGlyph { Alive = real, Variant = i };
            glyph.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            body.AddChild(glyph);
            if (real)
            {
                var name = UiKit.Text(have[i], 15, G.WarmGreen);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                name.ClipText = true;
                body.AddChild(name);
                var from = UiKit.Text("from " + (origins.TryGetValue(have[i], out var w) ? w : "a far world"), 12, G.Text);
                from.HorizontalAlignment = HorizontalAlignment.Center;
                from.ClipText = true;
                body.AddChild(from);
            }
            else
            {
                var name = UiKit.Text("Empty place", 14, G.ColdGreen.Darkened(0.25f));
                name.HorizontalAlignment = HorizontalAlignment.Center;
                body.AddChild(name);
                var from = UiKit.Text("hologram", 12, G.ColdGreen.Darkened(0.5f));
                from.HorizontalAlignment = HorizontalAlignment.Center;
                body.AddChild(from);
            }
            grid.AddChild(card);
        }
        col.AddChild(UiKit.Scroll(grid, "grove"));
        return col;
    }
}
