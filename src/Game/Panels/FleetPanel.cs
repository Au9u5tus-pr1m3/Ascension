using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>Fleet coordination: every ship class as a live status board, the crossing order, and the fleet's name.</summary>
public partial class FleetPanel : LivePanel
{
    /// <summary>The order ships thread a gate. Descenders and Tenders cross inside the carriers.</summary>
    public static readonly ShipClass[] CrossingOrder =
    {
        ShipClass.Lantern, ShipClass.Warden, ShipClass.Seedrunner,
        ShipClass.Ark, ShipClass.Forge, ShipClass.Harvester, ShipClass.Cradle,
    };

    /// <summary>Which ships each ship-upgrade research is fitted to.</summary>
    public static readonly Dictionary<string, ShipClass[]> UpgradeShips = new()
    {
        ["science-5"] = new[] { ShipClass.Descender, ShipClass.Cradle },
        ["propulsion-2"] = new[] { ShipClass.Seedrunner, ShipClass.Tender, ShipClass.Lantern },
        ["propulsion-3"] = new[] { ShipClass.Forge, ShipClass.Harvester },
        ["propulsion-5"] = new[] { ShipClass.Ark, ShipClass.Warden, ShipClass.Cradle },
        ["defence-1"] = new[] { ShipClass.Ark, ShipClass.Warden, ShipClass.Lantern },
        ["defence-2"] = new[] { ShipClass.Warden },
        ["defence-5"] = new[] { ShipClass.Ark },
        ["contact-3"] = new[] { ShipClass.Descender },
    };

    public static string ClassName(ShipClass c) => c switch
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

    private bool _renaming;
    private LineEdit? _nameEdit;

    protected override string Signature()
    {
        var s = G.Session;
        var e = s.Expedition;
        return $"{s.Fleet.Name}|{_renaming}|{string.Join(",", s.Fleet.Ships.Select(x => $"{x.Class}{x.Count}{x.Status}"))}|" +
               $"{string.Join(",", s.State.Research.Completed)}|{e?.Phase}|{e?.Stage}|{s.Fleet.IsLost}";
    }

    /// <summary>What a class is doing right now, from the run's phase.</summary>
    private static (string Text, Color Colour) Activity(GameSession s, ShipGroup ship)
    {
        if (ship.Status == ShipStatus.Lost) return ("Lost", G.Danger);
        var e = s.Expedition;
        if (e is null || ship.Status == ShipStatus.Ready) return ("Ready at the gate line", G.ColdGreen);
        if (e.Phase == ExpeditionPhase.Crossing) return ("Threading the gate", G.Warn);
        if (e.Phase == ExpeditionPhase.Return) return ("Crossing home", G.Warn);
        return ship.Class switch
        {
            ShipClass.Ark => ("Holding station beyond the gate", G.Warn),
            ShipClass.Forge => ("Mining asteroids", G.ColdGreen),
            ShipClass.Harvester => ("Skimming a gas giant", G.ColdGreen),
            ShipClass.Lantern => ("Watching the far sky", G.ColdGreen),
            ShipClass.Seedrunner => e.Phase == ExpeditionPhase.Scouting ? ("Scouting the system", G.ColdGreen) : ("Relaying from orbit", G.ColdGreen),
            ShipClass.Descender => e.Phase is ExpeditionPhase.Survey or ExpeditionPhase.Encounter ? ("On the ground", G.Warn) : ("Aboard the carriers", G.TextDim),
            ShipClass.Cradle => e.Phase == ExpeditionPhase.Encounter ? ("Taking in samples", G.WarmGreen) : ("Waiting for samples", G.TextDim),
            ShipClass.Warden => e.Stage == EncounterStage.War ? ("At war", G.Danger) : ("Escorting the fleet", G.Warn),
            _ => ("Running repairs and shuttles", G.ColdGreen),
        };
    }

    protected override Control Build()
    {
        _nameEdit = null;
        var s = G.Session;
        var col = UiKit.V(10);

        // ---- name and crossing order
        var top = UiKit.H(20);
        var nameCol = UiKit.Width(UiKit.V(4), 420);
        nameCol.AddChild(UiKit.Dim("FLEET", 12));
        if (_renaming)
        {
            var edit = new LineEdit { Text = s.Fleet.Name, MaxLength = 28, SelectAllOnFocus = true };
            _nameEdit = edit;
            edit.TextSubmitted += _ => CommitRename();
            nameCol.AddChild(edit);
            var buttons = UiKit.H(8);
            buttons.AddChild(UiKit.Btn("Save name", CommitRename, G.ColdGreen, 14));
            buttons.AddChild(UiKit.Btn("Cancel", () => _renaming = false, null, 14));
            nameCol.AddChild(buttons);
            edit.CallDeferred(Control.MethodName.GrabFocus);
        }
        else
        {
            var nameRow = UiKit.H(8);
            var name = UiKit.Text(s.Fleet.Name, 26, G.Bronze);
            name.ClipText = true;
            nameRow.AddChild(UiKit.Fill(name));
            nameRow.AddChild(UiKit.Btn("Rename", () => _renaming = true, null, 13));
            nameCol.AddChild(nameRow);
        }
        nameCol.AddChild(UiKit.Dim("You name the fleet. The Ark names himself: Atlas.", 12));
        int total = s.Fleet.Ships.Sum(x => x.Count);
        nameCol.AddChild(UiKit.Text($"{total} ships in {s.Fleet.Ships.Count} classes. Fleets lost so far: {s.State.LostFleetCount}.", 13, G.Text));
        top.AddChild(nameCol);

        var (orderCard, orderBody) = UiKit.CardV(bg: UiKit.CardBgDeep, pad: 12, sep: 6);
        UiKit.Fill(orderCard);
        orderBody.AddChild(UiKit.Dim("CROSSING ORDER", 12));
        var order = UiKit.H(6);
        for (int i = 0; i < CrossingOrder.Length; i++)
        {
            var c = CrossingOrder[i];
            bool first = i < 3;
            var chip = UiKit.Card(first ? G.ColdGreen.Darkened(0.3f) : G.Bronze.Darkened(0.3f), UiKit.CardBg, 8);
            var chipBody = UiKit.V(0);
            chipBody.AddChild(UiKit.Dim($"{i + 1}", 11));
            chipBody.AddChild(UiKit.Text(c == ShipClass.Ark ? "Atlas" : ClassName(c), 14, first ? G.ColdGreen : G.Bronze));
            chip.AddChild(chipBody);
            order.AddChild(chip);
            if (i < CrossingOrder.Length - 1) order.AddChild(UiKit.Text(i == 2 ? "  then  " : ">", 14, G.TextDim));
        }
        orderBody.AddChild(order);
        orderBody.AddChild(UiKit.Dim("Lanterns, Wardens and Seedrunners go first to see and guard the far side. Then Atlas, the Forges, the Harvesters and the Cradles. Descenders and Tenders cross inside the carriers.", 12, wrap: true));
        top.AddChild(orderCard);
        col.AddChild(top);

        // ---- status board
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        var ordered = s.Fleet.Ships.OrderBy(x => { int i = System.Array.IndexOf(CrossingOrder, x.Class); return i < 0 ? 99 : i; }).ToList();
        foreach (var ship in ordered) grid.AddChild(ShipCard(s, ship));
        col.AddChild(UiKit.Scroll(grid, "fleet"));
        return col;
    }

    private Control ShipCard(GameSession s, ShipGroup ship)
    {
        bool ark = ship.Class == ShipClass.Ark;
        var (card, body) = UiKit.CardV(ark ? G.Bronze.Darkened(0.2f) : G.PanelEdge, pad: 12, sep: 3);
        UiKit.Fill(card);
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        var top = UiKit.H(8);
        top.AddChild(UiKit.Fill(UiKit.Text(ClassName(ship.Class), 17, ark ? G.Bronze : G.Text)));
        top.AddChild(UiKit.Text(ark ? "1 ship" : $"× {ship.Count}", 17, G.ColdGreen));
        body.AddChild(top);
        body.AddChild(UiKit.Dim(ship.Role, 12, wrap: true));
        var (status, colour) = Activity(s, ship);
        var line = UiKit.H(6);
        line.AddChild(UiKit.Swatch(colour, 8));
        line.AddChild(UiKit.Text(status, 14, colour));
        body.AddChild(line);
        var fitted = UpgradeShips.Where(kv => kv.Value.Contains(ship.Class) && s.Research.IsCompleted(kv.Key))
                                 .Select(kv => s.Research.Find(kv.Key)?.Name ?? kv.Key).ToList();
        int possible = UpgradeShips.Count(kv => kv.Value.Contains(ship.Class));
        body.AddChild(UiKit.Text(possible == 0 ? "No refits for this class."
            : fitted.Count == 0 ? $"Upgrades fitted: none of {possible}" : $"Upgrades fitted ({fitted.Count} of {possible}): " + string.Join(", ", fitted),
            12, fitted.Count > 0 ? G.ColdGreen : G.TextDim, wrap: true));
        return card;
    }

    private void CommitRename()
    {
        if (_nameEdit is not null) G.Session.RenameFleet(_nameEdit.Text);
        _renaming = false;
    }
}
