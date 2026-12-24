using Godot;

namespace Ascension;

/// <summary>
/// Autoload. The thin layer over the view: prompt, objective, captions, clock, fades, film bars.
/// Everything is small and keeps out of the middle of the picture.
/// </summary>
public partial class Hud : CanvasLayer
{
    public static Hud I { get; private set; } = null!;
    public static readonly Color Amber = new("#ffb765"), Pale = new("#d9d2c6"), Dim = new("#8f877b"), Alert = new("#ff6a3a");
    public static Font Sans = null!, SansBold = null!, Mono = null!;

    Control _root = null!;
    ColorRect _fade = null!, _barTop = null!, _barBottom = null!;
    Label _dot = null!, _promptKey = null!, _promptText = null!, _objective = null!, _objectiveSub = null!, _speaker = null!, _caption = null!, _toast = null!, _clock = null!, _clockSub = null!, _hint = null!;
    HBoxContainer _prompt = null!;
    VBoxContainer _objBox = null!, _clockBox = null!; TextureRect _objShade = null!, _clockShade = null!;
    float _bars, _barsTo, _toastTime, _lift;
    /// <summary>Moves captions up by this much (at 1080 lines), to clear something drawn low in the picture.</summary>
    public float Lift { get; set; }

    /// <summary>Hides everything except fades and captions.</summary>
    public bool Clean { get; set; }
    /// <summary>The same, while the picture is taken from outside the ship. Kept apart from Clean, which belongs to the story.</summary>
    public bool Veil { get; set; }
    public bool ShowClock { get; set; }
    public bool ShowDot { get; set; } = true;

    public override void _EnterTree()
    {
        I = this; Layer = 50; ProcessMode = ProcessModeEnum.Always;
        Sans = Keep.Load<Font>("res://assets/fonts/Barlow-Medium.ttf");
        SansBold = Keep.Load<Font>("res://assets/fonts/BarlowSemiCondensed-SemiBold.ttf");
        Mono = Keep.Load<Font>("res://assets/fonts/IBMPlexMono-Medium.ttf");
        _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore }; _root.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(_root);

        _barTop = Rect(Colors.Black); _barBottom = Rect(Colors.Black);
        _dot = Text("·", Sans, 30, Pale with { A = 0.55f }); Place(_dot, 0.5f, 0.5f, -10, -24, 20, 40, HorizontalAlignment.Center);

        _prompt = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; _prompt.AddThemeConstantOverride("separation", 10); _root.AddChild(_prompt);
        _prompt.AnchorLeft = _prompt.AnchorRight = _prompt.AnchorTop = _prompt.AnchorBottom = 0.5f; _prompt.OffsetLeft = 30; _prompt.OffsetTop = 24; _prompt.OffsetRight = 630; _prompt.OffsetBottom = 56;
        _promptKey = Text("E", SansBold, 20, new Color("#1a120a"), _prompt);
        var key = new StyleBoxFlat { BgColor = Amber, ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 1, ContentMarginBottom = 2 }; key.SetCornerRadiusAll(4);
        _promptKey.AddThemeStyleboxOverride("normal", key);
        _promptText = Text("", Sans, 21, Pale, _prompt); _prompt.Visible = false;

        _objShade = Corner(false); _clockShade = Corner(true);
        _objBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; _root.AddChild(_objBox); _objBox.Position = new Vector2(56, 48);
        _objective = Text("", SansBold, 24, Pale, _objBox); _objectiveSub = Text("", Sans, 18, Pale with { A = 0.80f }, _objBox); _objBox.Modulate = Colors.Transparent;

        _clockBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; _root.AddChild(_clockBox);
        _clockBox.AnchorLeft = _clockBox.AnchorRight = 1; _clockBox.OffsetLeft = -656; _clockBox.OffsetRight = -56; _clockBox.OffsetTop = 46; _clockBox.OffsetBottom = 200;
        _clock = Text("", Mono, 18, Pale, _clockBox); _clockSub = Text("", Mono, 15, Pale with { A = 0.76f }, _clockBox);
        _clock.HorizontalAlignment = _clockSub.HorizontalAlignment = HorizontalAlignment.Right;

        _speaker = Text("", SansBold, 17, Amber); Place(_speaker, 0.5f, 1f, -560, -176, 1120, 26, HorizontalAlignment.Center);
        _caption = Text("", Sans, 27, new Color("#f2ece2")); Place(_caption, 0.5f, 1f, -560, -150, 1120, 100, HorizontalAlignment.Center);
        _caption.AutowrapMode = TextServer.AutowrapMode.WordSmart; _caption.VerticalAlignment = VerticalAlignment.Top;
        _toast = Text("", Sans, 20, Amber); Place(_toast, 0.5f, 0f, -400, 96, 800, 30, HorizontalAlignment.Center);

        _hint = Text("", Sans, 16, Dim); Place(_hint, 1f, 1f, -760, -58, 704, 24, HorizontalAlignment.Right);

        _fade = Rect(Colors.Black); _fade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _fade.Modulate = Colors.Transparent; Pads.Changed += Relabel;
    }

    ColorRect Rect(Color c) { var r = new ColorRect { Color = c, MouseFilter = Control.MouseFilterEnum.Ignore }; _root.AddChild(r); return r; }

    public static Label Text(string s, Font f, int size, Color c, Node? parent = null)
    {
        var l = new Label { Text = s, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontOverride("font", f); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.75f)); l.AddThemeConstantOverride("shadow_offset_y", 1); l.AddThemeConstantOverride("shadow_outline_size", 5);
        (parent ?? I._root).AddChild(l); return l;
    }

    static void Place(Control c, float ax, float ay, float x, float y, float w, float h, HorizontalAlignment al)
    {
        c.AnchorLeft = c.AnchorRight = ax; c.AnchorTop = c.AnchorBottom = ay;
        c.OffsetLeft = x; c.OffsetTop = y; c.OffsetRight = x + w; c.OffsetBottom = y + h;
        if (c is Label l) l.HorizontalAlignment = al;
    }

    static GradientTexture2D? _shadeX, _shadeY;
    static GradientTexture2D Shade(bool down) { var g = new Gradient { InterpolationMode = Gradient.InterpolationModeEnum.Cubic, Offsets = new[] { 0f, 0.35f, 0.7f, 1f }, Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.80f), new Color(1, 1, 1, 0.26f), new Color(1, 1, 1, 0) } }; return new GradientTexture2D { Gradient = g, Width = down ? 4 : 256, Height = down ? 256 : 4, FillFrom = Vector2.Zero, FillTo = down ? new Vector2(0, 1) : new Vector2(1, 0) }; }
    /// <summary>A soft dark corner behind the task and behind the clock, so that both can be read before white panels.</summary>
    TextureRect Corner(bool right)
    {
        var g = new Gradient { InterpolationMode = Gradient.InterpolationModeEnum.Cubic, Offsets = new[] { 0f, 0.5f, 1f }, Colors = new[] { new Color(0.008f, 0.007f, 0.006f, 1), new Color(0.008f, 0.007f, 0.006f, 0.84f), new Color(0.008f, 0.007f, 0.006f, 0) } };
        var t = new TextureRect { MouseFilter = Control.MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, Texture = new GradientTexture2D { Gradient = g, Width = 256, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(right ? 1 : 0, 0), FillTo = new Vector2(right ? 0 : 1, 0) } };
        _root.AddChild(t); t.AnchorLeft = t.AnchorRight = right ? 1 : 0; t.OffsetLeft = right ? -620 : 0; t.OffsetRight = right ? 0 : 660; t.OffsetTop = 0; t.OffsetBottom = 220; return t;
    }
    /// <summary>A smooth dark edge behind writing, from the left side or from the top.</summary>
    public static void ShadeLeft(Control c, float width, float a) { _shadeX ??= Shade(false); c.DrawTextureRect(_shadeX, new Rect2(0, 0, width, c.Size.Y), false, new Color(0.008f, 0.007f, 0.006f, a)); }
    public static void ShadeTop(Control c, float height, float a) { _shadeY ??= Shade(true); c.DrawTextureRect(_shadeY, new Rect2(0, 0, c.Size.X, height), false, new Color(0, 0, 0, a)); }

    // ---- prompts and text ----
    // Words that name a key hold its action in brackets ("[use]  get up"). What stands there is what he holds, and it changes with it (see Pads)
    /// <summary>The key for doing the thing at hand: the left mouse button, or the controller's first button.</summary>
    public const string Click = "[act]";
    string _keyRaw = "[use]", _promptRaw = "", _hintRaw = "", _toastRaw = "";
    void Relabel() { _promptKey.Text = Pads.Fill(_keyRaw); _promptText.Text = Pads.Fill(_promptRaw); _hint.Text = Pads.Fill(_hintRaw); _toast.Text = Pads.Fill(_toastRaw); }
    public void Prompt(string key, string text) { if (_keyRaw != key || _promptRaw != text) { _keyRaw = key; _promptRaw = text; _promptKey.Text = Pads.Fill(key); _promptText.Text = Pads.Fill(text); } _prompt.Visible = !Clean && text != ""; }
    public void NoPrompt() => _prompt.Visible = false;

    public string ObjectiveNow { get; private set; } = "";
    public void Objective(string text, string sub = "")
    {
        ObjectiveNow = text;
        if (_objective.Text == text && _objectiveSub.Text == sub) return;
        var t = CreateTween();
        t.TweenProperty(_objBox, "modulate:a", 0f, 0.25);
        t.TweenCallback(Callable.From(() => { _objective.Text = text; _objectiveSub.Text = sub; _objectiveSub.Visible = sub != ""; if (text != "") Sfx.I.Play("ui_objective", -10, 1f, "Ui"); }));
        if (text != "") t.TweenProperty(_objBox, "modulate:a", 1f, 0.5);
    }

    public void Caption(string speaker, string text)
    {
        _speaker.Text = speaker; _caption.Text = text;
        _speaker.AddThemeColorOverride("font_color", speaker switch { "NOAH" => new Color("#9fc4d8"), _ => Amber });
    }

    public void Toast(string text, float seconds = 3.5f) { _toastRaw = text; _toast.Text = Pads.Fill(text); _toastTime = seconds; }

    /// <summary>Small reminder of what the keys do here, bottom right.</summary>
    public void Hint(string text) { if (_hintRaw == text) return; _hintRaw = text; _hint.Text = Pads.Fill(text); }

    public void ClockText(string main, string sub) { _clock.Text = main; _clockSub.Text = sub; }

    /// <summary>Film bars for cinematics: 0 none, 1 wide-screen.</summary>
    public void Bars(float amount) => _barsTo = amount;

    public async Task Fade(float to, float seconds, Color? color = null)
    {
        if (color is { } c) _fade.Color = c;
        var t = CreateTween(); t.TweenProperty(_fade, "modulate:a", to, Math.Max(0.01, seconds)).SetTrans(Tween.TransitionType.Sine);
        await ToSignal(t, Tween.SignalName.Finished);
    }
    public void FadeNow(float a, Color? color = null) { if (color is { } c) _fade.Color = c; _fade.Modulate = new Color(1, 1, 1, a); }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        _bars = Mathf.MoveToward(_bars, _barsTo, d * 0.8f); float up = Mathf.Max(Lift, Choose.IsOpen ? 560 : 0); if (_lift != up) { _lift = Mathf.MoveToward(_lift, up, d * 900); _speaker.OffsetTop = -176 - _lift; _speaker.OffsetBottom = -150 - _lift; _caption.OffsetTop = -150 - _lift; _caption.OffsetBottom = -50 - _lift; }
        var size = GetViewport().GetVisibleRect().Size;
        float h = Mathf.SmoothStep(0, 1, _bars) * Mathf.Max(0, (size.Y - size.X / 2.39f) * 0.5f);
        _barTop.Position = Vector2.Zero; _barTop.Size = new Vector2(size.X, h);
        _barBottom.Position = new Vector2(0, size.Y - h); _barBottom.Size = new Vector2(size.X, h);
        _toastTime -= d; _toast.Modulate = new Color(1, 1, 1, Mathf.Clamp(_toastTime, 0, 1));
        bool bare = Clean || Veil; _dot.Visible = ShowDot && !bare; _objBox.Visible = !bare; _clockBox.Visible = ShowClock && !bare; _objShade.Visible = !bare; _objShade.Modulate = new Color(1, 1, 1, 0.72f * _objBox.Modulate.A); _clockShade.Visible = _clockBox.Visible; _clockShade.Modulate = new Color(1, 1, 1, 0.58f * _clockBox.Modulate.A); _hint.Visible = !bare;
        if (bare) _prompt.Visible = false;
    }
}
