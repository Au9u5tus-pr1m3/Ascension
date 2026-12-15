using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Game.Ark.Layout;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>
/// Screen-space layer: deck name, objective, the edge arrow to the target, the minimap, room names when zoomed out,
/// the lift/hatch/stair transitions and the tram ride's window view.
/// </summary>
public partial class ArkOverlay : Control
{
    private readonly ArkHub _hub;
    private Font _font = null!;

    public ArkOverlay(ArkHub hub) { _hub = hub; }
    public ArkOverlay() { _hub = null!; }

    public override void _Ready() => _font = ThemeDB.FallbackFont;
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var size = Size;
        float t = _hub.Time;
        if (_hub.Ride != null) { TramView(size, _hub.Ride, t); return; }

        if (_hub.CamZoom < 0.62f) ZoomLabels(size);
        DeckTitle();
        Minimap(new Rect2(16, 84, 340, 104));
        Objective(size, t);
        // controls hint, above the HUD's own hint line
        DrawString(_font, new Vector2(16, size.Y - 36), "Click: walk there   Wheel: zoom   M: ship map", HorizontalAlignment.Left, -1, 12, new Color(G.TextDim, 0.8f));
        if (_hub.Transition != null) TransitionView(size, _hub.Transition);
    }

    private void DeckTitle()
    {
        var d = _hub.Level;
        string title = d.IsSub ? d.Name.ToUpperInvariant() : $"DECK {d.Number}  ·  {d.Name.ToUpperInvariant()}";
        DrawRect(new Rect2(16, 46, 340, 32), new Color(G.PanelBg, 0.85f));
        DrawRect(new Rect2(16, 46, 4, 32), d.Accent);
        DrawString(_font, new Vector2(28, 68), title, HorizontalAlignment.Left, -1, 17, d.Accent.Lightened(0.2f));
        if (_hub.Night > 0.5f) DrawString(_font, new Vector2(280, 68), "night", HorizontalAlignment.Left, -1, 12, G.TextDim);
        if (_hub.Alert) DrawString(_font, new Vector2(250, 68), "RED ALERT", HorizontalAlignment.Left, -1, 13, G.Danger);
    }

    private void Objective(Vector2 size, float t)
    {
        string objective = _hub.Objective();
        if (objective.Length > 0)
        {
            const int Fs = 17;
            var w = _font.GetStringSize(objective, HorizontalAlignment.Left, -1, Fs).X;
            var box = new Rect2(size.X / 2 - w / 2 - 50, 46, w + 74, 34);
            DrawRect(box, new Color(G.PanelBg, 0.88f));
            DrawRect(box, new Color(G.Bronze, 0.7f), false, 1.5f);
            var dot = new Vector2(box.Position.X + 22, box.GetCenter().Y);
            ArkUtil.Glow(this, dot, 14 + 3 * Mathf.Sin(t * 3), ArkUtil.AtlasLight, 1.2f);
            DrawCircle(dot, 4, ArkUtil.AtlasLight);
            DrawString(_font, new Vector2(box.Position.X + 42, box.Position.Y + 23), objective, HorizontalAlignment.Left, -1, Fs, G.Text);
        }
        // guiding arrow at the screen edge when the next goal is off screen
        if (_hub.Target is not { } target || _hub.Busy) return;
        var goal = _hub.LocalGoal(target) * ArkPlan.U;
        var screen = _hub.GetViewport().GetCanvasTransform() * goal;
        var inner = new Rect2(70, 120, size.X - 140, size.Y - 210);
        if (inner.HasPoint(screen)) return;
        var centre = inner.GetCenter();
        var dir = (screen - centre).Normalized();
        float k = Mathf.Min(
            Mathf.Abs(dir.X) > 0.001f ? (inner.Size.X / 2) / Mathf.Abs(dir.X) : float.MaxValue,
            Mathf.Abs(dir.Y) > 0.001f ? (inner.Size.Y / 2) / Mathf.Abs(dir.Y) : float.MaxValue);
        var at = centre + dir * k + dir * (6 * Mathf.Sin(t * 4));
        var side = dir.Orthogonal();
        ArkUtil.Glow(this, at, 30, ArkUtil.AtlasLight, 0.8f);
        DrawColoredPolygon(new[] { at + dir * 18, at - dir * 10 + side * 13, at - dir * 10 - side * 13 }, ArkUtil.AtlasLight);
    }

    private void ZoomLabels(Vector2 size)
    {
        var xf = _hub.GetViewport().GetCanvasTransform();
        float a = Mathf.Clamp((0.62f - _hub.CamZoom) / 0.15f, 0, 1);
        foreach (var r in _hub.Level.Rooms)
        {
            if (r.Round) continue;
            var at = xf * (r.Center * ArkPlan.U);
            if (at.X < -100 || at.Y < -50 || at.X > size.X + 100 || at.Y > size.Y + 50) continue;
            var col = r.IsLocked ? G.Danger : r.IsFiller ? G.TextDim : _hub.Level.Accent.Lightened(0.3f);
            int fs = r.IsPanel ? 15 : 13;
            float w = r.Rect.Size.X * ArkPlan.U * _hub.CamZoom;
            var lines = r.Name;
            var sz = _font.GetMultilineStringSize(lines, HorizontalAlignment.Center, Mathf.Max(60, w - 6), fs);
            DrawRect(new Rect2(at - sz / 2 - new Vector2(4, 2), sz + new Vector2(8, 4)), new Color(0, 0, 0, 0.55f * a));
            DrawMultilineString(_font, at - sz / 2 + new Vector2(0, _font.GetAscent(fs)), lines, HorizontalAlignment.Center, sz.X + 1, fs, -1, new Color(col, a));
        }
    }

    private void Minimap(Rect2 box)
    {
        var d = _hub.Level;
        DrawRect(box, new Color(G.PanelBg, 0.85f));
        DrawRect(box, G.PanelEdge, false, 1.2f);
        var b = d.IsSub ? (d.Id == "crown" ? new Rect2(-20, -20, 40, 40) : new Rect2(d.X0 - 4, -d.HalfWidth - 4, d.X1 - d.X0 + 8, d.HalfWidth * 2 + 8))
            : new Rect2(d.X0 - 6, -d.HalfWidth - 5, d.X1 - d.X0 + d.HalfWidth * 0.6f + 8, d.HalfWidth * 2 + 10);
        float s = Mathf.Min((box.Size.X - 12) / b.Size.X, (box.Size.Y - 10) / b.Size.Y);
        var off = box.GetCenter() - b.GetCenter() * s;
        Vector2 M(Vector2 u) => off + u * s;
        Rect2 MR(Rect2 r) => new(M(r.Position), r.Size * s);
        if (d.Id == "crown") DrawCircle(M(Vector2.Zero), 18 * s, new Color("2a2622"));
        else
        {
            DrawRect(MR(new Rect2(d.X0, -d.HalfWidth, d.X1 - d.X0, d.HalfWidth * 2)), new Color("1a1816"));
            DrawRect(MR(d.Spine), new Color("3a342e"));
        }
        foreach (var r in d.Rooms)
        {
            var col = r.IsLocked ? new Color("5a2420") : r.IsPanel ? d.Accent.Darkened(0.45f) : r.IsFiller ? new Color("23211f") : new Color("3e3a35");
            if (r.Round) { DrawCircle(M(r.Center), r.Rect.Size.X / 2 * s, col); continue; }
            DrawRect(MR(r.Rect.Grow(-0.6f)), col);
            if (_hub.Target is { } tg && tg.Level == d.Id && r.Rect.HasPoint(tg.At)) DrawRect(MR(r.Rect.Grow(-0.6f)), ArkUtil.AtlasLight, false, 1.5f);
        }
        if (d.Tram != null) DrawLine(M(new Vector2(d.Tram.X0, d.Tram.LaneY)), M(new Vector2(d.Tram.X1, d.Tram.LaneY)), d.Accent, 1.5f);
        if (d.HasCore) DrawCircle(M(_hub.Plan.Core), _hub.Plan.CoreRadius * s, new Color("2f6a5e"));
        if (d.Id != "crown")
            foreach (var l in d.Lifts) DrawRect(new Rect2(M(new Vector2(l.X, 0)) - new Vector2(3, 3), new Vector2(6, 6)), G.Bronze);
        foreach (var c in _hub.Crew.Where(c => c.Level == d.Id && !c.InLift))
            DrawCircle(M(c.U), 1.4f, c.Def.Thinker ? G.ColdGreen : new Color(G.TextDim, 0.8f));
        if (_hub.Target is { } target)
        {
            var g = M(_hub.LocalGoal(target));
            DrawArc(g, 4 + Mathf.Sin(_hub.Time * 4), 0, Mathf.Tau, 16, ArkUtil.AtlasLight, 1.5f);
        }
        DrawCircle(M(_hub.PlayerU), 3.2f, Colors.White);
        DrawCircle(M(_hub.PlayerU), 2f, G.Bronze);
    }

    private void TransitionView(Vector2 size, ArkHub.TransitionState tr)
    {
        float p = Mathf.Clamp(tr.T / tr.Duration, 0, 1);
        float close = Mathf.Clamp(Mathf.SmoothStep(0, 1, 1f - Mathf.Abs(p - 0.5f) * 2f) * 1.3f, 0, 1);
        if (tr.Kind == "lift")
        {
            float half = size.X / 2 * close;
            DrawRect(new Rect2(0, 0, half, size.Y), new Color("1a1714"));
            DrawRect(new Rect2(size.X - half, 0, half, size.Y), new Color("1a1714"));
            for (int k = 0; k < 6; k++)
            {
                DrawRect(new Rect2(half - 40 - k * 60, 0, 3, size.Y), new Color("2a2520"));
                DrawRect(new Rect2(size.X - half + 37 + k * 60, 0, 3, size.Y), new Color("2a2520"));
            }
            DrawRect(new Rect2(half - 4, 0, 4, size.Y), G.Bronze);
            DrawRect(new Rect2(size.X - half, 0, 4, size.Y), G.Bronze);
        }
        else DrawRect(new Rect2(Vector2.Zero, size), new Color(0, 0, 0, close));
        if (close > 0.75f)
        {
            float a = (close - 0.75f) / 0.25f;
            string sub = tr.Kind switch { "hatch" => "climbing the crawlway", "stair" => "the stair", _ => "lift" };
            DrawString(_font, new Vector2(0, size.Y / 2 - 16), sub.ToUpperInvariant(), HorizontalAlignment.Center, size.X, 14, new Color(G.TextDim, a));
            DrawString(_font, new Vector2(0, size.Y / 2 + 22), tr.Title, HorizontalAlignment.Center, size.X, 30, new Color(ArkUtil.AtlasLight, a));
        }
    }

    // ------------------------------------------------------------------ the tram ride: a side view out of the window

    private void TramView(Vector2 size, ArkHub.TramRideState ride, float t)
    {
        float p = Mathf.Clamp(ride.T / ride.Duration, 0, 1);
        float k = Mathf.SmoothStep(0, 1, p);
        float x = Mathf.Lerp(ride.FromX, ride.ToX, k);
        float dir = Mathf.Sign(ride.ToX - ride.FromX);
        DrawRect(new Rect2(Vector2.Zero, size), new Color("0c0b0a"));
        var win = new Rect2(60, size.Y * 0.2f, size.X - 120, size.Y * 0.52f);
        DrawRect(win, new Color("0a1214"));
        float pxPerUnit = 28f;
        float cx = win.GetCenter().X;
        float floorY = win.End.Y - 30;
        // far wall: lab windows and ribs (parallax 0.5)
        for (float u = Mathf.Floor((x - 80) / 6) * 6; u < x + 80; u += 6)
        {
            float sx = cx + (u - x) * pxPerUnit * 0.5f * dir;
            if (sx < win.Position.X - 40 || sx > win.End.X + 40) continue;
            DrawRect(new Rect2(sx - 3, win.Position.Y, 6, win.Size.Y), new Color("1c1a18"));
            if (u < 300 && u > 130) DrawRect(new Rect2(sx + 8, win.Position.Y + 40, 50, 60), new Color("2a5a56", 0.5f));
            DrawRect(new Rect2(sx - 1, win.Position.Y + 18, 2, 6), new Color("ffb45c", 0.8f));
        }
        // the Grove: trees in cold green light
        for (int i = 0; i < 40; i++)
        {
            float u = 310 + ArkUtil.Hash(i * 3) * 80;
            float depth = 0.55f + ArkUtil.Hash(i * 3 + 1) * 0.45f;
            float sx = cx + (u - x) * pxPerUnit * depth * dir;
            if (sx < win.Position.X - 80 || sx > win.End.X + 80) continue;
            float h = 90 + 120 * depth;
            var col = new Color(G.ColdGreen, 0.25f + depth * 0.4f);
            DrawLine(new Vector2(sx, floorY), new Vector2(sx, floorY - h * 0.6f), col, 3 * depth);
            for (int b = 0; b < 4; b++)
                DrawLine(new Vector2(sx, floorY - h * (0.3f + b * 0.1f)), new Vector2(sx + (b % 2 == 0 ? 1 : -1) * 30 * depth, floorY - h * (0.45f + b * 0.1f)), col, 2);
            for (int c = 0; c < 5; c++)
                DrawCircle(new Vector2(sx + (ArkUtil.Hash(i * 7 + c) - 0.5f) * 70 * depth, floorY - h * (0.65f + ArkUtil.Hash(i + c) * 0.3f)), 22 * depth, new Color(G.ColdGreen.Darkened(0.3f), 0.18f + depth * 0.12f));
        }
        if (_hub.LifeCount > 0)
            for (int i = 0; i < _hub.LifeCount; i++)
            {
                float u = 316 + i * 6;
                float sx = cx + (u - x) * pxPerUnit * 0.9f * dir;
                DrawCircle(new Vector2(sx, floorY - 10), 14, new Color(G.WarmGreen, 0.7f));
            }
        // the mind core: a tall green column with server rings
        {
            float u = _hub.Plan.Core.X;
            float sx = cx + (u - x) * pxPerUnit * 0.8f * dir;
            if (sx > win.Position.X - 200 && sx < win.End.X + 200)
            {
                ArkUtil.Glow(this, new Vector2(sx, win.GetCenter().Y), 220, new Color("5fe0b0"), 0.6f);
                DrawRect(new Rect2(sx - 70, win.Position.Y, 140, win.Size.Y), new Color("12201e"));
                for (float y = win.Position.Y + 10; y < win.End.Y; y += 22)
                {
                    DrawRect(new Rect2(sx - 70, y, 140, 4), new Color("2c4a44"));
                    for (int l = 0; l < 8; l++)
                        if (Mathf.Sin(t * (2 + l) + y + l) > 0.2f) DrawCircle(new Vector2(sx - 56 + l * 16, y + 11), 2.2f, new Color("bfffe8"));
                }
                DrawString(_font, new Vector2(sx - 70, win.Position.Y - 8), "MIND CORE", HorizontalAlignment.Center, 140, 13, new Color("7fe0c8"));
            }
        }
        // Cradle bay tanks
        for (int i = 0; i < 6; i++)
        {
            float u = 34 + i * 10;
            float sx = cx + (u - x) * pxPerUnit * 0.7f * dir;
            if (sx < win.Position.X - 40 || sx > win.End.X + 40) continue;
            DrawRect(new Rect2(sx - 20, floorY - 140, 40, 140), new Color("163a3a"));
            DrawRect(new Rect2(sx - 16, floorY - 130, 32, 120), new Color("2a6a66", 0.6f));
        }
        // the sealed sample car on the other track, once, mid-ride
        float carU = (ride.FromX + ride.ToX) / 2 + 20 * dir;
        float carX = cx + (carU - x) * pxPerUnit * 1.4f * dir - t * 0;
        if (carX > win.Position.X - 200 && carX < win.End.X + 200)
        {
            DrawRect(new Rect2(carX - 110, floorY - 70, 220, 70), new Color("5a6468"));
            DrawRect(new Rect2(carX - 100, floorY - 40, 200, 12), new Color("d9a03a"));
            DrawString(_font, new Vector2(carX - 110, floorY - 50), "SEALED SAMPLES", HorizontalAlignment.Center, 220, 13, new Color("1a1a1a"));
        }
        // the near tube ribs rush by
        for (float u = Mathf.Floor((x - 40) / 3) * 3; u < x + 40; u += 3)
        {
            float sx = cx + (u - x) * pxPerUnit * 2.2f * dir;
            if (sx < win.Position.X || sx > win.End.X) continue;
            DrawRect(new Rect2(sx - 2, win.Position.Y, 4, win.Size.Y), new Color("9fe8e0", 0.18f));
        }
        DrawRect(new Rect2(win.Position.X, floorY, win.Size.X, win.End.Y - floorY), new Color("1a1816"));
        // cabin frame
        DrawRect(new Rect2(0, 0, size.X, win.Position.Y), new Color("2a2622"));
        DrawRect(new Rect2(0, win.End.Y, size.X, size.Y - win.End.Y), new Color("2a2622"));
        DrawRect(new Rect2(0, 0, win.Position.X, size.Y), new Color("2a2622"));
        DrawRect(new Rect2(win.End.X, 0, size.X - win.End.X, size.Y), new Color("2a2622"));
        DrawRect(win, new Color("6f8fb0"), false, 3);
        for (int i = 0; i < 6; i++) DrawRect(new Rect2(60 + i * (size.X - 120) / 6f, win.End.Y + 40, (size.X - 120) / 6f - 20, 60), new Color("4a3a2c"));
        DrawString(_font, new Vector2(0, win.Position.Y - 40), $"TRAM  ·  to {ride.ToName}", HorizontalAlignment.Center, size.X, 24, G.Bronze);
        DrawRect(new Rect2(size.X / 2 - 200, win.Position.Y - 24, 400, 4), new Color("1a1816"));
        DrawRect(new Rect2(size.X / 2 - 200, win.Position.Y - 24, 400 * p, 4), new Color("5fc4b8"));
        DrawString(_font, new Vector2(0, size.Y - 24), "E, Esc or click: skip", HorizontalAlignment.Right, size.X - 30, 13, G.TextDim);
    }
}

/// <summary>The small choice panel for lifts, tram stops and hatches. Buttons work with mouse, keys (1-6, E, Enter) and a controller.</summary>
public partial class ArkMenu : CenterContainer
{
    private readonly ArkHub _hub;
    private VBoxContainer _list = null!;
    private Label _title = null!;
    private readonly List<Button> _buttons = new();

    public ArkMenu(ArkHub hub) { _hub = hub; }
    public ArkMenu() { _hub = null!; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        var frame = new PanelContainer();
        var style = new StyleBoxFlat { BgColor = new Color(G.PanelBg, 0.97f), BorderColor = G.Bronze };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(4);
        style.SetContentMarginAll(18);
        frame.AddThemeStyleboxOverride("panel", style);
        AddChild(frame);
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(660, 0) };
        col.AddThemeConstantOverride("separation", 10);
        frame.AddChild(col);
        _title = new Label();
        _title.AddThemeFontSizeOverride("font_size", 22);
        _title.AddThemeColorOverride("font_color", G.Bronze);
        col.AddChild(_title);
        _list = new VBoxContainer();
        _list.AddThemeConstantOverride("separation", 6);
        col.AddChild(_list);
        var hint = new Label { Text = "1-6, click or Enter to choose   ·   Esc: cancel" };
        hint.AddThemeFontSizeOverride("font_size", 12);
        hint.AddThemeColorOverride("font_color", G.TextDim);
        col.AddChild(hint);
    }

    public override void _GuiInput(InputEvent e)
    {
        // a click outside the panel closes it
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Close(); AcceptEvent(); }
    }

    private void Begin(string title)
    {
        foreach (var b in _buttons) b.QueueFree();
        _buttons.Clear();
        _title.Text = title;
        Visible = true;
    }

    private void Option(string text, string sub, Color accent, bool enabled, Action pick)
    {
        var b = new Button { Disabled = !enabled, CustomMinimumSize = new Vector2(0, 54) };
        b.Pressed += () => pick();
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.SetAnchorsPreset(LayoutPreset.FullRect);
        box.OffsetLeft = 12; box.OffsetTop = 6; box.OffsetRight = -12;
        box.AddThemeConstantOverride("separation", 0);
        var main = new Label { Text = $"{_buttons.Count + 1}.  {text}", MouseFilter = MouseFilterEnum.Ignore };
        main.AddThemeFontSizeOverride("font_size", 17);
        main.AddThemeColorOverride("font_color", enabled ? accent.Lightened(0.15f) : G.TextDim);
        var small = new Label { Text = sub, MouseFilter = MouseFilterEnum.Ignore, ClipText = true };
        small.AddThemeFontSizeOverride("font_size", 12);
        small.AddThemeColorOverride("font_color", G.TextDim);
        box.AddChild(main);
        box.AddChild(small);
        b.AddChild(box);
        _list.AddChild(b);
        _buttons.Add(b);
    }

    private void Focus()
    {
        var first = _buttons.FirstOrDefault(b => !b.Disabled);
        first?.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void OpenLift(LiftPlan lift)
    {
        Begin(lift.Name + "  ·  choose a deck");
        var plan = _hub.Plan;
        foreach (var d in plan.Decks)
        {
            bool here = d == _hub.Level;
            Option(d.Title + (here ? "   (you are here)" : ""), ArkContent.Summary(d), d.Accent, !here, () => _hub.RideLift(lift, d));
        }
        if (lift.Id == plan.Lifts[0].Id)
        {
            var k = plan.Keel;
            bool here = k == _hub.Level;
            Option(k.Name + (here ? "   (you are here)" : ""), string.Join(" · ", k.Rooms.Select(r => r.Name)), k.Accent, !here, () => _hub.RideLift(lift, k));
        }
        Focus();
    }

    public void OpenTram(TramStation from)
    {
        var lane = _hub.Level.Tram;
        if (lane == null) return;
        Begin($"Tram  ·  {from.Name} stop  ·  where to?");
        foreach (var s in lane.Stations)
        {
            bool here = s == from;
            string near = string.Join(" · ", _hub.Level.Rooms.Where(r => !r.IsFiller && Mathf.Abs(r.Center.X - s.X) < 34).Select(r => r.Name).Take(4));
            Option(s.Name + (here ? "   (you are here)" : ""), near, _hub.Level.Accent, !here, () => _hub.RideTram(from, s));
        }
        Focus();
    }

    public void OpenHatch(float x, int deck)
    {
        Begin("Crawlway hatch");
        var up = _hub.Plan.Deck(deck - 1);
        var down = _hub.Plan.Deck(deck + 1);
        Option($"Climb up to {up.Title}", ArkContent.Summary(up), up.Accent, true, () => { Close(); _hub.Crawl(x, up.Number); });
        Option($"Drop down to {down.Title}", ArkContent.Summary(down), down.Accent, true, () => { Close(); _hub.Crawl(x, down.Number); });
        Focus();
    }

    public void Close() => Visible = false;

    public void PressFocused()
    {
        var f = GetViewport().GuiGetFocusOwner() as Button;
        if (f != null && _buttons.Contains(f) && !f.Disabled) f.EmitSignal(BaseButton.SignalName.Pressed);
    }

    public void PressIndex(int i)
    {
        if (i >= 0 && i < _buttons.Count && !_buttons[i].Disabled) _buttons[i].EmitSignal(BaseButton.SignalName.Pressed);
    }
}

/// <summary>The full ship map on M: all four decks stacked; click a room to set a waypoint.</summary>
public partial class ArkShipMap : Control
{
    private readonly ArkHub _hub;
    private Font _font = null!;
    private RoomPlan? _hover;
    private readonly List<(DeckPlan Deck, Rect2 Box, float Scale, Vector2 Off)> _layout = new();

    public ArkShipMap(ArkHub hub) { _hub = hub; }
    public ArkShipMap() { _hub = null!; }

    public override void _Ready()
    {
        _font = ThemeDB.FallbackFont;
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.All;
    }

    public override void _Process(double delta) { if (Visible) QueueRedraw(); }

    private void Layout()
    {
        _layout.Clear();
        var size = Size;
        float top = 96, bottom = size.Y - 70;
        float colW = (size.X - 80) / 2f, rowH = (bottom - top) / 2f;
        float maxW = _hub.Plan.Decks.Max(d => d.X1 - d.X0 + d.HalfWidth * 0.6f + 10);
        float maxH = _hub.Plan.Decks.Max(d => d.HalfWidth * 2 + 10);
        float s = Mathf.Min((colW - 30) / maxW, (rowH - 50) / maxH);
        for (int i = 0; i < _hub.Plan.Decks.Count; i++)
        {
            var d = _hub.Plan.Decks[i];
            var box = new Rect2(40 + (i % 2) * colW, top + (i / 2) * rowH, colW, rowH);
            var off = new Vector2(box.Position.X + 10 - (d.X0 - 6) * s, box.Position.Y + 36 + maxH / 2 * s);
            _layout.Add((d, box, s, off));
        }
    }

    private Vector2 M((DeckPlan Deck, Rect2 Box, float Scale, Vector2 Off) l, Vector2 u) => l.Off + u * l.Scale;

    public override void _Draw()
    {
        Layout();
        var size = Size;
        DrawRect(new Rect2(Vector2.Zero, size), new Color(0.01f, 0.015f, 0.025f, 0.94f));
        DrawString(_font, new Vector2(40, 70), "THE ARK  ·  SHIP MAP", HorizontalAlignment.Left, -1, 24, G.Bronze);
        DrawString(_font, new Vector2(40, 70), "Click a room to set a waypoint   ·   M or Esc: close", HorizontalAlignment.Right, size.X - 80, 13, G.TextDim);
        foreach (var l in _layout)
        {
            var d = l.Deck;
            bool here = d == _hub.Level || (_hub.Level.IsSub && ((_hub.Level.Id == "crown" && d.Number == 1) || (_hub.Level.Id == "keel" && d.Number == 4)));
            float lx = l.Box.Position.X + 10, ly = l.Box.Position.Y + 18;
            DrawString(_font, new Vector2(lx, ly), $"DECK {d.Number}  ·  {d.Name.ToUpperInvariant()}", HorizontalAlignment.Left, -1, 17, d.Accent);
            if (here) DrawString(_font, new Vector2(lx, ly), _hub.Level.IsSub ? "you are near: " + _hub.Level.Name : "you are here", HorizontalAlignment.Right, l.Box.Size.X - 40, 13, Colors.White);
            var hull = new Rect2(M(l, new Vector2(d.X0, -d.HalfWidth)), new Vector2(d.X1 - d.X0, d.HalfWidth * 2) * l.Scale);
            DrawRect(hull.Grow(3), new Color("2a2622"));
            DrawColoredPolygon(new[] { M(l, new Vector2(d.X1, -d.HalfWidth)), M(l, new Vector2(d.X1 + d.HalfWidth * 0.55f, 0)), M(l, new Vector2(d.X1, d.HalfWidth)) }, new Color("2a2622"));
            DrawRect(hull, new Color("141210"));
            DrawRect(new Rect2(M(l, d.Spine.Position), d.Spine.Size * l.Scale), new Color("38322c"));
            foreach (var r in d.Rooms)
            {
                var rr = new Rect2(M(l, r.Rect.Position), r.Rect.Size * l.Scale).Grow(-1);
                var fill = r.IsLocked ? new Color("4a2220") : r.IsPanel ? d.Accent.Darkened(0.55f) : r.IsFiller ? new Color("1e1c1a") : new Color("35312c");
                if (r == _hover) fill = fill.Lightened(0.25f);
                DrawRect(rr, fill);
                DrawRect(rr, r.IsLocked ? G.Danger : r.IsPanel ? d.Accent : new Color("4a4540"), false, 1);
                if (_hub.Waypoint is { } w && w.Level == d.Id && r.Rect.HasPoint(w.At)) DrawRect(rr.Grow(2), ArkUtil.AtlasLight, false, 2);
                int fs = rr.Size.X > 70 ? 12 : 10;
                var sz = _font.GetMultilineStringSize(r.Name, HorizontalAlignment.Center, rr.Size.X - 4, fs);
                if (sz.Y < rr.Size.Y)
                    DrawMultilineString(_font, new Vector2(rr.Position.X + 2, rr.GetCenter().Y - sz.Y / 2 + _font.GetAscent(fs)), r.Name, HorizontalAlignment.Center, rr.Size.X - 4, fs, -1, r.IsFiller ? G.TextDim : G.Text);
            }
            foreach (var lf in d.Lifts) DrawRect(new Rect2(M(l, new Vector2(lf.X, 0)) - new Vector2(4, 4), new Vector2(8, 8)), G.Bronze);
            DrawArc(M(l, _hub.Plan.Core), _hub.Plan.CoreRadius * l.Scale, 0, Mathf.Tau, 24, new Color("5fe0b0"), 1.5f);
            if (d.Tram != null) DrawLine(M(l, new Vector2(d.Tram.X0, d.Tram.LaneY)), M(l, new Vector2(d.Tram.X1, d.Tram.LaneY)), d.Accent, 2);
            if (d == _hub.Level)
            {
                DrawCircle(M(l, _hub.PlayerU), 5, Colors.White);
                DrawCircle(M(l, _hub.PlayerU), 3, G.Bronze);
            }
        }
        DrawString(_font, new Vector2(40, size.Y - 46), "Sub-levels: observation crown (stair from the bridge) · Grove canopy walk (Deck 2 bow) · keel level (stern lift) · crawlway hatches between decks",
            HorizontalAlignment.Left, size.X - 80, 12, G.TextDim);
    }

    private RoomPlan? RoomAt(Vector2 screen, out DeckPlan? deck)
    {
        deck = null;
        foreach (var l in _layout)
            foreach (var r in l.Deck.Rooms)
            {
                var rr = new Rect2(M(l, r.Rect.Position), r.Rect.Size * l.Scale);
                if (rr.HasPoint(screen)) { deck = l.Deck; return r; }
            }
        return null;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion mm) _hover = RoomAt(mm.Position, out _);
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb)
        {
            var r = RoomAt(mb.Position, out var d);
            if (r != null && d != null)
            {
                _hub.SetWaypoint(d, r, r.IsLocked && _hub.IsLockedForPlayer(r) ? r.DoorPos - r.DoorInward * 2.6f : r.Spot);
                Visible = false;
            }
            AcceptEvent();
        }
    }

    /// <summary>For scripts: set a waypoint by room id, as a click would.</summary>
    public bool Pick(string roomId)
    {
        foreach (var d in _hub.Plan.Decks)
            if (d.Room(roomId) is { } r) { _hub.SetWaypoint(d, r, r.Spot); Visible = false; return true; }
        return false;
    }
}
