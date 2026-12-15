using System;
using System.Collections.Generic;
using Ascension.Game.Panels;
using Godot;

namespace Ascension.Game.Ui;

/// <summary>Shows one room panel at a time in a framed overlay. Esc or the close button closes it.</summary>
public partial class PanelHost : CanvasLayer
{
    private static readonly Dictionary<string, (string Title, Func<Control> Make)> Panels = new()
    {
        ["bridge"] = ("Bridge", () => new BridgePanel()),
        ["map"] = ("Map room", () => new MapPanel()),
        ["comms"] = ("Comms", () => new CommsPanel()),
        ["lab"] = ("Research lab", () => new LabPanel()),
        ["cradle"] = ("Cradle bay", () => new CradlePanel()),
        ["grove"] = ("The Great Grove", () => new GrovePanel()),
        ["hangar"] = ("Hangar", () => new HangarPanel()),
    };

    private Control _root = null!;
    private Label _title = null!;
    private MarginContainer _body = null!;
    private Control? _current;

    public override void _Ready()
    {
        Layer = 10;
        _root = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        var dim = new ColorRect { Color = new Color(0, 0, 0, 0.6f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(dim);

        var frame = new PanelContainer();
        frame.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        frame.OffsetLeft = 40; frame.OffsetTop = 40; frame.OffsetRight = -40; frame.OffsetBottom = -40;
        var style = new StyleBoxFlat { BgColor = G.PanelBg, BorderColor = G.PanelEdge };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(6);
        frame.AddThemeStyleboxOverride("panel", style);
        _root.AddChild(frame);

        var column = new VBoxContainer();
        frame.AddChild(column);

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
        var close = new Button { Text = "Close (Esc)" };
        close.Pressed += Close;
        header.AddChild(close);

        _body = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        foreach (var side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" })
            _body.AddThemeConstantOverride(side, 16);
        column.AddChild(_body);

        G.PanelRequested += Open;
        G.PanelCloseRequested += Close;
    }

    public override void _ExitTree()
    {
        G.PanelRequested -= Open;
        G.PanelCloseRequested -= Close;
    }

    private void Open(string roomId)
    {
        if (!Panels.TryGetValue(roomId, out var entry)) return;
        _current?.QueueFree();
        _current = entry.Make();
        _current.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _current.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        _body.AddChild(_current);
        _title.Text = entry.Title;
        _root.Visible = true;
        G.NotifyPanelChanged(roomId);
    }

    private void Close()
    {
        if (!_root.Visible) return;
        _current?.QueueFree();
        _current = null;
        _root.Visible = false;
        G.NotifyPanelChanged(null);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_root.Visible && e.IsActionPressed("ui_cancel"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }
}
