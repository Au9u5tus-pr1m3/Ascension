using System;
using System.Linq;
using Ascension.Game.Ui;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>Settings: how rooms are reached, and the test speed. Stored in user://settings.json.</summary>
public partial class SettingsPanel : LivePanel
{
    protected override string Signature() => $"{GameSettings.AccessMode}|{GameSettings.TestSpeed}|{G.Session.Config.DebugTimeScale}|{GameSettings.Visited.Count}";

    protected override Control Build()
    {
        var col = UiKit.V(10);
        col.AddChild(UiKit.Heading("Reaching rooms", 18));
        col.AddChild(ModeChoices(compact: false));
        col.AddChild(UiKit.Dim($"Rooms you have used so far: {GameSettings.Visited.Count} of {PanelHost.Rooms.Length}.", 12));
        col.AddChild(UiKit.Rule());

        col.AddChild(UiKit.Heading("Test speed", 18));
        col.AddChild(UiKit.Dim("For testing only: makes every clock in the game run faster, the lab and gates included. F9 also cycles it.", 13, wrap: true));
        var speeds = UiKit.H(8);
        foreach (double speed in GameSettings.TestSpeeds)
        {
            double sp = speed;
            bool on = Math.Abs(G.Session.Config.DebugTimeScale - sp) < 0.01;
            var b = UiKit.Btn(sp == 1 ? "Normal (×1)" : $"×{sp:0}", () => GameSettings.SetTestSpeed(sp), on ? G.ColdGreen : null, 15);
            b.CustomMinimumSize = new Vector2(140, 34);
            speeds.AddChild(b);
        }
        col.AddChild(speeds);
        return col;
    }

    /// <summary>The three access modes as a column of choice cards. Shared with Atlas's question.</summary>
    public static Control ModeChoices(bool compact, Action? after = null)
    {
        var list = UiKit.V(6);
        foreach (var mode in Enum.GetValues<PanelAccessMode>())
        {
            var m = mode;
            bool on = GameSettings.ModeChosen && GameSettings.AccessMode == m || !GameSettings.ModeChosen && !compact && GameSettings.AccessMode == m;
            var (card, body) = UiKit.CardV(on ? G.ColdGreen : G.PanelEdge, on ? UiKit.CardBg : UiKit.CardBgDeep, 10, 2, on ? 2 : 1);
            var row = UiKit.H(12);
            var words = UiKit.Fill(UiKit.V(1));
            words.AddChild(UiKit.Text(GameSettings.ModeName(m), 16, on ? G.ColdGreen : G.Text));
            words.AddChild(UiKit.Dim(GameSettings.ModeBlurb(m), 13, wrap: true));
            row.AddChild(words);
            var pick = UiKit.Btn(on ? "In use" : "Use this", () => { GameSettings.SetAccessMode(m); after?.Invoke(); }, on ? G.ColdGreen : G.Bronze, 14);
            pick.CustomMinimumSize = new Vector2(120, 32);
            pick.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            row.AddChild(pick);
            body.AddChild(row);
            list.AddChild(card);
        }
        return list;
    }
}

/// <summary>Tab: every room (menu mode) or the rooms already used (wrist console), by deck.</summary>
public partial class RoomMenuPanel : LivePanel
{
    protected override string Signature() => $"{GameSettings.AccessMode}|{GameSettings.Visited.Count}";

    protected override Control Build()
    {
        bool wrist = GameSettings.AccessMode == PanelAccessMode.WristConsole;
        var col = UiKit.V(8);
        col.AddChild(UiKit.Dim(wrist
            ? "Wrist console: the rooms you have already used in person. Walk to a new room once to add it here."
            : "Every room on the Ark. Tab closes this list.", 13, wrap: true));

        var list = UiKit.V(10);
        foreach (var deck in PanelHost.Rooms.GroupBy(r => r.Deck))
        {
            var rooms = deck.Where(r => !wrist || GameSettings.HasVisited(r.Id)).ToList();
            list.AddChild(UiKit.Text(deck.Key, 15, G.Bronze));
            var grid = new GridContainer { Columns = 4 };
            grid.AddThemeConstantOverride("h_separation", 8);
            grid.AddThemeConstantOverride("v_separation", 6);
            if (rooms.Count == 0) list.AddChild(UiKit.Dim("No rooms used on this deck yet.", 12));
            foreach (var r in rooms)
            {
                string id = r.Id;
                var b = UiKit.Fill(UiKit.Btn(r.Title, () => G.OpenPanel(id), id == "bridge" ? G.Bronze : null, 14));
                b.CustomMinimumSize = new Vector2(210, 34);
                grid.AddChild(b);
            }
            list.AddChild(grid);
        }
        col.AddChild(UiKit.Scroll(list, "rooms"));
        var foot = UiKit.H(8);
        foot.AddChild(UiKit.Fill(UiKit.Dim("Mode: " + GameSettings.ModeName(GameSettings.AccessMode), 12)));
        foot.AddChild(UiKit.Btn("Settings", () => G.OpenPanel("settings"), null, 13));
        col.AddChild(foot);
        return col;
    }
}

/// <summary>Atlas asks once, after the first finished crossing, how the player prefers to reach rooms.</summary>
public partial class ModePromptPanel : LivePanel
{
    protected override string Signature() => GameSettings.ModeChosen.ToString();

    protected override Control Build()
    {
        var col = UiKit.V(10);
        col.AddChild(UiKit.Text("Atlas: \"The fleet is home, Commander, and you have walked a good part of me now. " +
                                "Tell me how you would like to work. I can keep the old way, or lend you a console on your wrist.\"", 16, G.Bronze, wrap: true));
        col.AddChild(SettingsPanel.ModeChoices(compact: true, after: () => G.ClosePanel()));
        col.AddChild(UiKit.Dim("You can change this any time in Settings (Esc).", 12));
        return col;
    }
}
