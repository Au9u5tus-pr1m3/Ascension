using System.Linq;
using Ascension.Core;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>
/// Fabrication: what the fleet holds, how fast it gathers, and ship upgrades paid in materials and fuel.
/// With <see cref="Drydock"/> set it is the Dry dock: the same refits, focused on the ships they change.
/// </summary>
public partial class HangarPanel : LivePanel
{
    /// <summary>True for the Dry dock view: ship upgrades only, with the ships each one is fitted to.</summary>
    public bool Drydock { get; set; }

    protected override string Signature()
    {
        var s = G.Session;
        return string.Join(",", s.State.Research.Completed) + "|" + string.Join(",", s.State.Research.Active.Select(a => a.NodeId)) + "|" +
               string.Join(",", s.Research.Nodes.Where(n => n.IsShipUpgrade).Select(n => { s.CanStartResearch(n.Id, out string r); return r; })) +
               $"|{s.Expedition?.OnFarSide}|{s.Fleet.IsLost}";
    }

    protected override Control Build()
    {
        var s = G.Session;
        if (Drydock) return BuildDrydock(s);
        var row = UiKit.H(16);

        // ---- resources
        var left = UiKit.Width(UiKit.V(8), 400);
        left.AddChild(UiKit.Heading("Stores"));
        bool gathering = s.Expedition is { OnFarSide: true };
        var c = s.Config;
        var m = s.Modifiers;
        double matRate = s.Fleet.CountOf(ShipClass.Forge) * c.ForgeMaterialsPerMinute * m.SupplyMultiplier;
        double fuelRate = s.Fleet.CountOf(ShipClass.Harvester) * c.HarvesterFuelPerMinute * m.SupplyMultiplier;

        left.AddChild(Store("Knowledge", () => $"{G.Session.Resources.Knowledge:0}", G.ColdGreen,
            "Gathered by scouting, surveys, observing and talks. Banked when the fleet comes home. Spent in the Lab and on the Brain."));
        left.AddChild(Store("Life samples", () => G.Session.Resources.LifeSamples.ToString(), G.WarmGreen,
            "Living material kept in the Cradles. Banked when the fleet comes home. Spent in the Lab and on the Brain."));
        left.AddChild(Store("Materials", () => $"{G.Session.Resources.Materials:0}", G.ColdGreen,
            $"{s.Fleet.CountOf(ShipClass.Forge)} Forges mine {matRate:0.##} a minute while the fleet is on the far side of a gate. " +
            (gathering ? "Gathering now." : "Not gathering: the fleet is on this side."), gathering));
        left.AddChild(Store("Fuel", () => $"{G.Session.Resources.Fuel:0}", G.ColdGreen,
            $"{s.Fleet.CountOf(ShipClass.Harvester)} Harvesters skim {fuelRate:0.##} a minute while the fleet is on the far side of a gate. " +
            (gathering ? "Gathering now." : "Not gathering: the fleet is on this side."), gathering));
        left.AddChild(UiKit.Dim($"War against a Type I civilization would cost {s.Expeditions.WarMaterialsCost:0} materials and {s.Expeditions.WarFuelCost:0} fuel. " +
                                "If a fleet is lost, half of the materials and fuel are lost with it.", 12, wrap: true));
        row.AddChild(left);

        // ---- upgrades
        var right = UiKit.Fill(UiKit.V(8), true, true);
        right.AddChild(UiKit.Heading("Ship upgrades"));
        right.AddChild(UiKit.Dim("Refits are paid in materials and fuel and take time in the yards, like research. Each belongs to a research track, so the earlier steps of that track come first (see the labs on Deck 3).", 13, wrap: true));
        var grid = new GridContainer { Columns = 3 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (var node in s.Research.Nodes.Where(n => n.IsShipUpgrade)) grid.AddChild(UpgradeCard(s, node));
        right.AddChild(UiKit.Scroll(grid, "upgrades"));
        row.AddChild(right);
        return row;
    }

    private Control BuildDrydock(GameSession s)
    {
        var col = UiKit.V(8);
        var head = UiKit.H(16);
        var words = UiKit.Fill(UiKit.V(2));
        words.AddChild(UiKit.Heading("Fleet refits"));
        words.AddChild(UiKit.Dim("The yards fit upgrades to the fleet's ships. Each is paid in materials and fuel and takes time, like research, and belongs to a research track: the earlier steps of that track come first.", 13, wrap: true));
        head.AddChild(words);
        var stock = UiKit.Text("", 15, G.ColdGreen);
        stock.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        head.AddChild(stock);
        Live.Add(() => stock.Text = $"Materials {G.Session.Resources.Materials:0}     Fuel {G.Session.Resources.Fuel:0}");
        col.AddChild(head);
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (var node in s.Research.Nodes.Where(n => n.IsShipUpgrade)) grid.AddChild(UpgradeCard(s, node));
        col.AddChild(UiKit.Scroll(grid, "drydock"));
        return col;
    }

    private Control Store(string name, System.Func<string> value, Color colour, string note, bool highlight = false)
    {
        var (card, body) = UiKit.CardV(highlight ? G.ColdGreen.Darkened(0.3f) : G.PanelEdge, pad: 12, sep: 2);
        var top = UiKit.H(8);
        top.AddChild(UiKit.Fill(UiKit.Text(name, 17, G.Text)));
        var number = UiKit.Text("", 24, colour);
        top.AddChild(number);
        body.AddChild(top);
        body.AddChild(UiKit.Dim(note, 12, wrap: true));
        Live.Add(() => number.Text = value());
        return card;
    }

    private Control UpgradeCard(GameSession s, ResearchNodeDef node)
    {
        var def = node;
        bool done = s.Research.IsCompleted(def.Id);
        var active = s.Research.ActiveOn(def.Track);
        bool running = active?.NodeId == def.Id;
        bool canStart = s.CanStartResearch(def.Id, out string reason);

        var (card, body) = UiKit.CardV(done ? G.ColdGreen.Darkened(0.55f) : running ? G.ColdGreen : G.PanelEdge, done ? UiKit.CardBgDeep : UiKit.CardBg, 12, 3);
        UiKit.Fill(card);
        card.CustomMinimumSize = new Vector2(0, 190);
        body.AddChild(UiKit.Dim($"{def.Track.ToString().ToUpperInvariant()} TRACK, STEP {def.Tier}", 11));
        body.AddChild(UiKit.Text(def.Name, 16, done ? G.ColdGreen : G.Bronze, wrap: true));
        body.AddChild(UiKit.Text(def.Description, 13, G.TextDim, wrap: true));
        if (FleetPanel.UpgradeShips.TryGetValue(def.Id, out var ships))
            body.AddChild(UiKit.Text("Fitted to: " + string.Join(", ", ships.Select(FleetPanel.ClassName)), 12, G.ColdGreen.Darkened(0.15f), wrap: true));

        if (done)
        {
            body.AddChild(UiKit.Text("Fitted to the fleet", 13, G.ColdGreen));
            return card;
        }
        body.AddChild(UiKit.Text($"Cost: {LabPanel.CostText(def)}", 13, G.Text, wrap: true));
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
                left.Text = $"In the yards: {UiKit.Duration(a.RemainingSeconds)} left";
            });
            return card;
        }
        body.AddChild(UiKit.Dim($"Takes {UiKit.Duration(def.DurationMinutes * 60 * s.Modifiers.ResearchTimeMultiplier)}", 12));
        var buy = UiKit.Btn("Fit this upgrade", () => G.Session.StartResearch(def.Id), G.Bronze, 14);
        if (!canStart) UiKit.Disable(buy, reason);
        body.AddChild(buy);
        if (!canStart) body.AddChild(UiKit.Text(reason, 12, G.Warn, wrap: true));
        return card;
    }
}
