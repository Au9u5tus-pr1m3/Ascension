using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;

namespace Ascension.Game.Ui;

/// <summary>Shared look for every panel and the HUD: styled labels, buttons, bars and cards, all built in code.</summary>
public static class UiKit
{
    private static Theme? _theme;

    public static readonly Color CardBg = new("101a26");
    public static readonly Color CardBgDeep = new("0a1018");
    public static readonly Color ButtonBg = new("16222f");

    /// <summary>One theme for all our controls. Set it on the root control of a panel.</summary>
    public static Theme Theme => _theme ??= MakeTheme();

    private static StyleBoxFlat Box(Color bg, Color edge, int border = 1, int radius = 4, int padX = 10, int padY = 5)
    {
        var s = new StyleBoxFlat { BgColor = bg, BorderColor = edge };
        s.SetBorderWidthAll(border);
        s.SetCornerRadiusAll(radius);
        s.ContentMarginLeft = padX; s.ContentMarginRight = padX;
        s.ContentMarginTop = padY; s.ContentMarginBottom = padY;
        return s;
    }

    private static Theme MakeTheme()
    {
        var t = new Theme { DefaultFontSize = 15 };
        t.SetColor("font_color", "Label", G.Text);
        t.SetStylebox("normal", "Button", Box(ButtonBg, G.PanelEdge));
        t.SetStylebox("hover", "Button", Box(new Color("1d2e3f"), G.ColdGreen));
        t.SetStylebox("pressed", "Button", Box(new Color("0e1822"), G.ColdGreen));
        t.SetStylebox("disabled", "Button", Box(new Color("0d141c"), new Color("1c2733")));
        t.SetStylebox("focus", "Button", new StyleBoxEmpty());
        t.SetColor("font_color", "Button", G.Text);
        t.SetColor("font_hover_color", "Button", Colors.White);
        t.SetColor("font_pressed_color", "Button", G.ColdGreen);
        t.SetColor("font_disabled_color", "Button", new Color("6c7885"));
        t.SetStylebox("normal", "LineEdit", Box(CardBgDeep, G.PanelEdge));
        t.SetStylebox("focus", "LineEdit", Box(CardBgDeep, G.ColdGreen));
        t.SetColor("font_color", "LineEdit", G.Text);
        t.SetStylebox("normal", "RichTextLabel", new StyleBoxEmpty());
        t.SetColor("default_color", "RichTextLabel", G.Text);
        return t;
    }

    // ------------------------------------------------------------------ text

    public static Label Text(string text, int size = 15, Color? colour = null, bool wrap = false)
    {
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", colour ?? G.Text);
        if (wrap)
        {
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
        return l;
    }

    public static Label Dim(string text, int size = 13, bool wrap = false) => Text(text, size, G.TextDim, wrap);
    public static Label Heading(string text, int size = 19) => Text(text, size, G.Bronze);

    public static void Colour(Label l, Color c) => l.AddThemeColorOverride("font_color", c);

    // ------------------------------------------------------------------ buttons

    /// <summary>A button that never takes keyboard focus, so Space and Enter cannot press it by accident.</summary>
    public static Button Btn(string text, Action onPress, Color? accent = null, int size = 15)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size", size);
        if (accent is Color a)
        {
            b.AddThemeStyleboxOverride("normal", Box(a.Darkened(0.78f), a.Darkened(0.25f)));
            b.AddThemeStyleboxOverride("hover", Box(a.Darkened(0.66f), a));
            b.AddThemeStyleboxOverride("pressed", Box(a.Darkened(0.84f), a));
            b.AddThemeColorOverride("font_color", a.Lightened(0.35f));
        }
        b.Pressed += onPress;
        return b;
    }

    /// <summary>Greys a button out and shows why underneath or beside it via the tooltip.</summary>
    public static void Disable(Button b, string reason)
    {
        b.Disabled = true;
        b.TooltipText = reason;
    }

    // ------------------------------------------------------------------ bars

    public static ProgressBar Bar(Color fill, float height = 12, float minWidth = 0)
    {
        var p = new ProgressBar { MinValue = 0, MaxValue = 1, Value = 0, ShowPercentage = false, Step = 0.0001 };
        p.CustomMinimumSize = new Vector2(minWidth, height);
        p.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var bg = new StyleBoxFlat { BgColor = new Color("060a10"), BorderColor = G.PanelEdge };
        bg.SetBorderWidthAll(1);
        bg.SetCornerRadiusAll(2);
        p.AddThemeStyleboxOverride("background", bg);
        SetBarColour(p, fill);
        return p;
    }

    public static void SetBarColour(ProgressBar p, Color fill)
    {
        if (p.HasMeta("fill") && p.GetMeta("fill").AsColor() == fill) return;
        p.SetMeta("fill", fill);
        var fg = new StyleBoxFlat { BgColor = fill };
        fg.SetCornerRadiusAll(2);
        p.AddThemeStyleboxOverride("fill", fg);
    }

    // ------------------------------------------------------------------ containers

    public static VBoxContainer V(int sep = 6)
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", sep);
        return v;
    }

    public static HBoxContainer H(int sep = 8)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", sep);
        return h;
    }

    public static T Fill<T>(T c, bool horizontal = true, bool vertical = false) where T : Control
    {
        if (horizontal) c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (vertical) c.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        return c;
    }

    public static T Width<T>(T c, float w) where T : Control
    {
        c.CustomMinimumSize = new Vector2(w, c.CustomMinimumSize.Y);
        return c;
    }

    public static Control Spacer(float w = 0, float h = 0, bool expand = false)
    {
        var c = new Control { CustomMinimumSize = new Vector2(w, h), MouseFilter = Control.MouseFilterEnum.Ignore };
        if (expand) c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return c;
    }

    /// <summary>A framed box. Add one child (usually a V or H).</summary>
    public static PanelContainer Card(Color? edge = null, Color? bg = null, int pad = 10, int border = 1)
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", Box(bg ?? CardBg, edge ?? G.PanelEdge, border, 4, pad, pad - 2));
        return p;
    }

    public static void Restyle(PanelContainer card, Color edge, Color? bg = null, int pad = 10, int border = 1) =>
        card.AddThemeStyleboxOverride("panel", Box(bg ?? CardBg, edge, border, 4, pad, pad - 2));

    /// <summary>A card with a V inside; returns both.</summary>
    public static (PanelContainer Card, VBoxContainer Body) CardV(Color? edge = null, Color? bg = null, int pad = 10, int sep = 5, int border = 1)
    {
        var card = Card(edge, bg, pad, border);
        var v = V(sep);
        card.AddChild(v);
        return (card, v);
    }

    /// <summary>A vertical scroller. The name is used to keep the scroll position across rebuilds.</summary>
    public static ScrollContainer Scroll(Control child, string name)
    {
        var s = new ScrollContainer
        {
            Name = name,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        child.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        s.AddChild(child);
        return s;
    }

    public static ColorRect Rule(Color? colour = null, float height = 1)
    {
        return new ColorRect
        {
            Color = colour ?? G.PanelEdge,
            CustomMinimumSize = new Vector2(0, height),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    /// <summary>A small coloured square used as a met / not met mark or a colour swatch.</summary>
    public static ColorRect Swatch(Color colour, float size = 10)
    {
        return new ColorRect
        {
            Color = colour,
            CustomMinimumSize = new Vector2(size, size),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
    }

    /// <summary>One requirement line: a mark, the text, and "met" or "not yet".</summary>
    public static HBoxContainer Requirement(string text, bool met, int size = 13)
    {
        var h = H(6);
        h.AddChild(Swatch(met ? G.ColdGreen : G.Warn, 8));
        h.AddChild(Text(text, size, met ? G.Text : G.TextDim, wrap: true));
        h.AddChild(Text(met ? "met" : "not yet", size, met ? G.ColdGreen : G.Warn));
        return h;
    }

    // ------------------------------------------------------------------ words and numbers

    /// <summary>"45 s", "3 m 20 s", "2 h 05 m".</summary>
    public static string Duration(double seconds)
    {
        if (seconds < 0) seconds = 0;
        int s = (int)Math.Ceiling(seconds);
        if (s < 60) return $"{s} s";
        if (s < 3600) return s % 60 == 0 ? $"{s / 60} min" : $"{s / 60} m {s % 60:00} s";
        return s % 3600 < 60 ? $"{s / 3600} h" : $"{s / 3600} h {s % 3600 / 60:00} m";
    }

    public static string Minutes(double minutes) => minutes < 60 ? $"{minutes:0.#} min" : $"{minutes / 60:0.#} h";

    public static string Num(double v) => v >= 10000 ? $"{v / 1000:0.#}k" : $"{Math.Floor(v):0}";

    /// <summary>"PushDeeper" becomes "Push deeper".</summary>
    public static string Words(string pascal)
    {
        string spaced = Regex.Replace(pascal, "(?<=[a-z])(?=[A-Z])", " ");
        return spaced.Length == 0 ? spaced : spaced[..1] + spaced[1..].ToLowerInvariant();
    }

    /// <summary>Keeps one word out of anything we show; the story's own term is "machine minds".</summary>
    public static string Clean(string text)
    {
        text = text.Replace("There is no AI now.", "No machine minds remain now.");
        return Regex.Replace(text, @"\bAIs?\b", "machine minds");
    }

    public static Color Hex(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try { return new Color(hex); } catch { return fallback; }
    }
}

/// <summary>
/// Base for room panels. A panel rebuilds its whole tree whenever <see cref="Signature"/> changes and runs the
/// <see cref="Live"/> actions every frame for countdowns and bars. Nothing is cached between openings.
/// </summary>
public abstract partial class LivePanel : Control
{
    protected readonly List<Action> Live = new();
    private string? _signature;
    private Control? _content;
    private Dictionary<string, int>? _restoreScroll;

    /// <summary>Everything that changes the layout (not the numbers) as one string.</summary>
    protected abstract string Signature();

    /// <summary>Builds the whole panel from G.Session.</summary>
    protected abstract Control Build();

    protected void Invalidate() => _signature = null;

    public override void _Ready()
    {
        Theme = UiKit.Theme;
        OnOpen();
        Refresh();
    }

    protected virtual void OnOpen() { }

    public override void _Process(double delta) => Refresh();

    private void Refresh()
    {
        if (_restoreScroll is not null && _content is not null)
        {
            foreach (var s in FindScrolls(_content))
                if (_restoreScroll.TryGetValue(s.Name, out int v)) s.ScrollVertical = v;
            _restoreScroll = null;
        }

        string sig = Signature();
        if (sig != _signature)
        {
            _signature = sig;
            if (_content is not null)
            {
                _restoreScroll = new Dictionary<string, int>();
                foreach (var s in FindScrolls(_content)) _restoreScroll[s.Name] = s.ScrollVertical;
                RemoveChild(_content);
                _content.QueueFree();
            }
            Live.Clear();
            _content = Build();
            _content.SetAnchorsPreset(LayoutPreset.FullRect);
            AddChild(_content);
        }
        foreach (var a in Live) a();
    }

    private static IEnumerable<ScrollContainer> FindScrolls(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is ScrollContainer s) yield return s;
            foreach (var deeper in FindScrolls(child)) yield return deeper;
        }
    }
}

/// <summary>A small drawn tree: a hologram outline (cold green) or a living one (warm green).</summary>
public partial class TreeGlyph : Control
{
    public bool Alive { get; set; }
    public int Variant { get; set; }

    public TreeGlyph()
    {
        CustomMinimumSize = new Vector2(56, 60);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var size = Size;
        float cx = size.X / 2, ground = size.Y - 4;
        var colour = Alive ? G.WarmGreen : new Color(G.ColdGreen, 0.45f);
        var trunk = Alive ? G.Copper : new Color(G.ColdGreen, 0.35f);
        float lean = (Variant % 3 - 1) * 3f;
        float top = 10 + Variant % 4 * 2;
        DrawLine(new Vector2(cx, ground), new Vector2(cx + lean, top + 18), trunk, Alive ? 3 : 1.5f, true);
        DrawLine(new Vector2(cx - 14, ground), new Vector2(cx + 14, ground), trunk, 1, true);
        var crowns = new[]
        {
            (new Vector2(cx + lean, top + 8), 11f),
            (new Vector2(cx + lean - 9, top + 16), 8f),
            (new Vector2(cx + lean + 9, top + 16), 8f),
        };
        foreach (var (centre, radius) in crowns)
        {
            if (Alive) DrawCircle(centre, radius, new Color(colour, 0.85f));
            else DrawArc(centre, radius, 0, Mathf.Tau, 20, colour, 1.2f, true);
        }
        if (!Alive)
            for (float y = top; y < ground; y += 6)
                DrawLine(new Vector2(cx - 20, y), new Vector2(cx + 20, y), new Color(G.ColdGreen, 0.06f), 1);
    }
}
