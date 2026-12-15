using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Panels;
using Godot;

namespace Ascension.Game.Ui;

/// <summary>
/// Shows one panel at a time in a framed overlay. Esc or the close button closes it; Esc with nothing open opens
/// Settings; Tab opens the room list (menu mode) or the wrist console (rooms already used), depending on Settings.
/// Every panel id in data/ark_layout.json opens something here, plus "crown" and the old ids "lab" and "hangar".
/// </summary>
public partial class PanelHost : CanvasLayer
{
    /// <summary>Top edge of a full panel frame. The HUD uses the strip above it for toasts and the bridge call.</summary>
    public const float FrameTop = 82;

    private sealed record Entry(string Title, Func<Control> Make, Vector2? Size = null);

    private static readonly Dictionary<string, Entry> Panels = new()
    {
        ["bridge"] = new("Bridge", () => new BridgePanel()),
        ["fleet"] = new("Fleet coordination", () => new FleetPanel()),
        ["map"] = new("Map room", () => new MapPanel()),
        ["comms"] = new("Comms", () => new CommsPanel()),
        ["admin"] = new("Administration", () => new AdminPanel()),
        ["crown"] = new("Observation crown", () => new CrownPanel()),
        ["vault"] = new("Archive Vault", () => new VaultPanel()),
        ["grove"] = new("The Great Grove", () => new GrovePanel()),
        ["brain"] = new("Brain chamber", () => new BrainPanel()),
        ["research"] = new("Research wing", () => new LabPanel()),
        ["lab-science"] = new("Science lab", () => new LabPanel { Only = ResearchTrack.Science }),
        ["lab-propulsion"] = new("Propulsion lab", () => new LabPanel { Only = ResearchTrack.Propulsion }),
        ["lab-defence"] = new("Defence lab", () => new LabPanel { Only = ResearchTrack.Defence }),
        ["lab-contact"] = new("Contact lab", () => new LabPanel { Only = ResearchTrack.Contact }),
        ["lab-mind"] = new("Mind lab", () => new LabPanel { Only = ResearchTrack.Mind }),
        ["cradle"] = new("Cradle bay", () => new CradlePanel()),
        ["fabrication"] = new("Fabrication", () => new HangarPanel()),
        ["drydock"] = new("Dry dock", () => new HangarPanel { Drydock = true }),
        // Not rooms: overlays reached by keys and buttons.
        ["settings"] = new("Settings", () => new SettingsPanel(), new Vector2(820, 560)),
        ["rooms"] = new("Rooms", () => new RoomMenuPanel(), new Vector2(980, 640)),
        ["atlas-asks"] = new("Atlas has a question", () => new ModePromptPanel(), new Vector2(860, 440)),
    };

    /// <summary>Old ids that still work.</summary>
    private static readonly Dictionary<string, string> Aliases = new()
    {
        ["lab"] = "research",
        ["hangar"] = "fabrication",
    };

    /// <summary>Every room panel, by deck, in the order the room list shows them.</summary>
    public static readonly (string Deck, string Id, string Title)[] Rooms =
    {
        ("Deck 1: Command", "bridge", "Bridge"),
        ("Deck 1: Command", "fleet", "Fleet coordination"),
        ("Deck 1: Command", "map", "Map room"),
        ("Deck 1: Command", "comms", "Comms"),
        ("Deck 1: Command", "admin", "Administration"),
        ("Deck 1: Command", "crown", "Observation crown"),
        ("Deck 2: Habitat", "vault", "Archive Vault"),
        ("Deck 3: Science and Life", "grove", "The Great Grove"),
        ("Deck 3: Science and Life", "brain", "Brain chamber"),
        ("Deck 3: Science and Life", "research", "Research wing"),
        ("Deck 3: Science and Life", "lab-science", "Science lab"),
        ("Deck 3: Science and Life", "lab-propulsion", "Propulsion lab"),
        ("Deck 3: Science and Life", "lab-defence", "Defence lab"),
        ("Deck 3: Science and Life", "lab-contact", "Contact lab"),
        ("Deck 3: Science and Life", "lab-mind", "Mind lab"),
        ("Deck 3: Science and Life", "cradle", "Cradle bay"),
        ("Deck 4: Engineering and Hangars", "fabrication", "Fabrication"),
        ("Deck 4: Engineering and Hangars", "drydock", "Dry dock"),
    };

    private static readonly HashSet<string> Overlays = new() { "settings", "rooms", "atlas-asks" };

    /// <summary>The panel id an id opens (resolves aliases), or null if nothing opens for it.</summary>
    public static string? Resolve(string id)
    {
        if (Aliases.TryGetValue(id, out var real)) id = real;
        return Panels.ContainsKey(id) ? id : null;
    }

    public static bool IsRoom(string id) => Rooms.Any(r => r.Id == id);

    private Control _root = null!;
    private PanelContainer _frame = null!;
    private Label _title = null!;
    private MarginContainer _body = null!;
    private Control? _current;
    private string? _currentId;
    private bool _promptPending;
    private double _promptDelay;

    public override void _Ready()
    {
        Layer = 10;
        GameSettings.Apply();

        _root = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop, Theme = UiKit.Theme };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(dim);

        _frame = new PanelContainer();
        var style = new StyleBoxFlat { BgColor = G.PanelBg, BorderColor = G.PanelEdge };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(6);
        _frame.AddThemeStyleboxOverride("panel", style);
        _root.AddChild(_frame);

        var column = new VBoxContainer();
        _frame.AddChild(column);

        var header = new HBoxContainer();
        column.AddChild(header);
        _title = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _title.AddThemeColorOverride("font_color", G.Bronze);
        _title.AddThemeFontSizeOverride("font_size", 24);
        var pad = new MarginContainer();
        pad.AddThemeConstantOverride("margin_left", 16);
        pad.AddThemeConstantOverride("margin_top", 8);
        pad.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        pad.AddChild(_title);
        header.AddChild(pad);
        var close = UiKit.Btn("Close (Esc)", Close, null, 15);
        header.AddChild(close);

        _body = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        foreach (var side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
            _body.AddThemeConstantOverride(side, 16);
        column.AddChild(_body);

        G.PanelRequested += Open;
        G.PanelCloseRequested += Close;
        G.CoreEvent += OnCoreEvent;
    }

    public override void _ExitTree()
    {
        G.PanelRequested -= Open;
        G.PanelCloseRequested -= Close;
        G.CoreEvent -= OnCoreEvent;
    }

    private void Layout(Vector2? size)
    {
        if (size is Vector2 s)
        {
            _frame.SetAnchorsPreset(Control.LayoutPreset.Center);
            _frame.OffsetLeft = -s.X / 2; _frame.OffsetRight = s.X / 2;
            _frame.OffsetTop = -s.Y / 2; _frame.OffsetBottom = s.Y / 2;
        }
        else
        {
            _frame.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            _frame.OffsetLeft = 40; _frame.OffsetTop = FrameTop; _frame.OffsetRight = -40; _frame.OffsetBottom = -40;
        }
    }

    private void Open(string requested)
    {
        var id = Resolve(requested);
        if (id is null)
        {
            GD.PushWarning($"No panel for id '{requested}'.");
            return;
        }
        var entry = Panels[id];
        _current?.QueueFree();
        _current = entry.Make();
        _currentId = id;
        _current.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _current.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _body.AddChild(_current);
        _title.Text = entry.Title;
        Layout(entry.Size);
        _root.Visible = true;
        if (!Overlays.Contains(id)) GameSettings.MarkVisited(id);
        // The requested id is passed on, so listeners that know the old ids still recognise them.
        G.NotifyPanelChanged(requested);
    }

    private void Close()
    {
        if (!_root.Visible) return;
        _current?.QueueFree();
        _current = null;
        _currentId = null;
        _root.Visible = false;
        G.NotifyPanelChanged(null);
    }

    // ------------------------------------------------------------------ keys

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel"))
        {
            if (_root.Visible) Close();
            else if (G.Ui.OpeningDone) Open("settings");
            else return;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Tab } && G.Ui.OpeningDone)
        {
            GetViewport().SetInputAsHandled();
            if (_currentId == "rooms") { Close(); return; }
            if (GameSettings.AccessMode == PanelAccessMode.Walk)
            {
                Hud.Instance?.Toast("Rooms are used in person: walk to a console and press E. Settings (Esc) can change this.", G.TextDim);
                return;
            }
            Open("rooms");
        }
    }

    // ------------------------------------------------------------------ Atlas's one-time question

    private void OnCoreEvent(GameEvent e)
    {
        if (e is ExpeditionReturned or FleetLost && !GameSettings.ModeChosen && !GameSettings.ModePromptShown)
        {
            _promptPending = true;
            _promptDelay = 4;
        }
    }

    public override void _Process(double delta)
    {
        if (!_promptPending) return;
        // Wait until the player has closed whatever they were looking at.
        if (_root.Visible) { _promptDelay = Math.Max(_promptDelay, 1.5); return; }
        _promptDelay -= delta;
        if (_promptDelay > 0) return;
        _promptPending = false;
        GameSettings.MarkPromptShown();
        Open("atlas-asks");
    }
}
