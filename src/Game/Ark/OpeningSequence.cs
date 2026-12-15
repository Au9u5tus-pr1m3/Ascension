using System;
using Ascension.Core;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>
/// The wake-up cutscene for a new game: darkness, a bronze-white light, waking on the slab, Atlas's greeting,
/// then naming the fleet. Enter or click advances, Esc skips to the naming. The Ark is not nameable: it is Atlas.
/// </summary>
public partial class OpeningSequence : Control
{
    public event Action? Finished;

    private sealed record Beat(int Scene, bool Atlas, string Text);

    private const string DefaultFleetName = "First Light";
    private const float CharsPerSecond = 42f;
    private const float FadeSeconds = 0.45f;

    private Beat[] _beats = Array.Empty<Beat>();
    private int _beat;
    private float _typed;
    private float _beatTime;
    private float _fade = 1f;        // 1 = black
    private int _pendingBeat = -1;   // beat to switch to once faded out
    private bool _naming, _closing, _done;

    private OpeningStage _stage = null!;
    private Label _speaker = null!, _text = null!, _hint = null!;
    private Control _namePanel = null!;
    private LineEdit _nameEdit = null!;
    private ColorRect _black = null!;
    private string? _shotPath;
    private float _shotAt = 2f;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        ArkUtil.EnsureInput();

        if (OS.GetEnvironment("ASC_SKIP_OPENING") == "1")
        {
            CallDeferred(nameof(FinishNow));
            return;
        }

        string wake = G.Atlas(AtlasEvent.Wake) ?? "There you are. I am Atlas. I will be your ship and, I hope, your friend.";
        _beats = new[]
        {
            new Beat(0, false, "Nothing. No weight, no warmth, no time passing."),
            new Beat(1, false, "Then a light. Bronze at its edges, white at its heart. It seems to be waiting for you."),
            new Beat(2, false, "You wake on a slab in the Cradle bay. The hands you lift are new. They are yours."),
            new Beat(3, true, wake),
            new Beat(3, true, "The crew you will meet were sleepers too, woken into working bodies for this fleet. They are tired. Be kind to them."),
            new Beat(4, true, "One thing before we begin. I have a name already, and I am attached to it. The fleet that follows us has none. That is yours to give."),
        };

        // above the HUD and panels, so the cutscene owns the screen
        var layer = new CanvasLayer { Name = "OpeningLayer", Layer = 50 };
        AddChild(layer);
        var root = new Control { MouseFilter = MouseFilterEnum.Stop };
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        layer.AddChild(root);

        var bg = new ColorRect { Color = G.Bg, MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(bg);

        _stage = new OpeningStage { MouseFilter = MouseFilterEnum.Ignore };
        _stage.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(_stage);

        _black = new ColorRect { Color = Colors.Black, MouseFilter = MouseFilterEnum.Ignore };
        _black.SetAnchorsPreset(LayoutPreset.FullRect);
        root.AddChild(_black);

        _speaker = MakeLabel(20, G.Bronze);
        _speaker.Text = "ATLAS";
        Place(_speaker, 0.2f, 0.8f, -232, -204);
        root.AddChild(_speaker);

        _text = MakeLabel(24, G.Text);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.VerticalAlignment = VerticalAlignment.Top;
        Place(_text, 0.2f, 0.8f, -196, -70);
        root.AddChild(_text);

        _hint = MakeLabel(15, G.TextDim);
        _hint.Text = "Enter: continue      Esc: skip";
        _hint.HorizontalAlignment = HorizontalAlignment.Right;
        Place(_hint, 0.5f, 1f, -48, -20);
        _hint.OffsetRight = -32;
        root.AddChild(_hint);

        BuildNamePanel(root);

        _shotPath = OS.GetEnvironment("ASC_DEBUG_SHOT");
        if (string.IsNullOrEmpty(_shotPath)) _shotPath = null;
        if (_shotPath != null && int.TryParse(OS.GetEnvironment("ASC_DEBUG_BEAT"), out var b))
        {
            if (b >= _beats.Length) { _naming = true; _beat = _beats.Length - 1; }
            else _beat = Math.Clamp(b, 0, _beats.Length - 1);
            _typed = 9999;
            _beatTime = 3f;
        }
        ShowBeat();
        if (_naming) ShowNaming();
    }

    private static Label MakeLabel(int size, Color color)
    {
        var l = new Label { MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        return l;
    }

    private static void Place(Control c, float left, float right, float top, float bottom)
    {
        c.AnchorLeft = left; c.AnchorRight = right; c.AnchorTop = 1; c.AnchorBottom = 1;
        c.OffsetLeft = 0; c.OffsetRight = 0; c.OffsetTop = top; c.OffsetBottom = bottom;
    }

    private void BuildNamePanel(Control root)
    {
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        centre.SetAnchorsPreset(LayoutPreset.FullRect);
        centre.OffsetTop = 330;
        root.AddChild(centre);
        _namePanel = centre;

        var frame = new PanelContainer();
        var style = new StyleBoxFlat { BgColor = new Color(G.PanelBg, 0.94f), BorderColor = G.Bronze };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(6);
        style.SetContentMarginAll(26);
        frame.AddThemeStyleboxOverride("panel", style);
        centre.AddChild(frame);

        var col = new VBoxContainer { CustomMinimumSize = new Vector2(520, 0) };
        col.AddThemeConstantOverride("separation", 14);
        frame.AddChild(col);

        var title = MakeLabel(26, G.Bronze);
        title.Text = "Name the fleet";
        col.AddChild(title);

        var sub = MakeLabel(16, G.TextDim);
        sub.Text = "The Ark is Atlas, and stays Atlas. Every other ship will fly under the name you choose.";
        sub.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(sub);

        _nameEdit = new LineEdit { Text = DefaultFleetName, MaxLength = 28, PlaceholderText = DefaultFleetName };
        _nameEdit.AddThemeFontSizeOverride("font_size", 24);
        _nameEdit.TextSubmitted += _ => ConfirmName();
        col.AddChild(_nameEdit);

        var ok = new Button { Text = "Begin (Enter)" };
        ok.AddThemeFontSizeOverride("font_size", 18);
        ok.Pressed += ConfirmName;
        col.AddChild(ok);
    }

    private void FinishNow()
    {
        if (_done) return;
        _done = true;
        Finished?.Invoke();
    }

    private void ShowBeat()
    {
        var b = _beats[_beat];
        _stage.Scene = b.Scene;
        _stage.SceneTime = _beatTime;
        _speaker.Visible = b.Atlas && !_naming;
        _text.AddThemeColorOverride("font_color", b.Atlas ? G.Text : G.TextDim);
        _text.Text = b.Text;
        _text.VisibleCharacters = (int)_typed;
    }

    private void ShowNaming()
    {
        _naming = true;
        _stage.Scene = 5;
        _stage.SceneTime = 0;
        _speaker.Visible = false;
        _text.Visible = false;
        _hint.Text = "Enter: begin";
        _namePanel.Visible = true;
        _nameEdit.GrabFocus();
        _nameEdit.SelectAll();
    }

    private void ConfirmName()
    {
        if (_closing || !_naming) return;
        var name = _nameEdit.Text.Trim();
        if (name.Length == 0) name = DefaultFleetName;
        G.Session.RenameFleet(name);
        _closing = true;
        _nameEdit.Editable = false;
    }

    private void Advance()
    {
        if (_naming || _closing || _pendingBeat >= 0) return;
        var b = _beats[_beat];
        if (_typed < b.Text.Length) { _typed = b.Text.Length; return; }
        _pendingBeat = _beat + 1; // beyond the last beat means the naming screen
    }

    private void Skip()
    {
        if (_naming || _closing) return;
        _pendingBeat = _beats.Length;
    }

    public override void _Input(InputEvent e)
    {
        if (_done || _beats.Length == 0 || _naming) return;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.Escape) Skip();
            else if (key.Keycode is Key.Enter or Key.KpEnter or Key.Space or Key.E) Advance();
            else return;
            GetViewport().SetInputAsHandled();
        }
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Advance();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (_done || _beats.Length == 0) return;
        float dt = (float)delta;
        _beatTime += dt;
        _stage.SceneTime = _beatTime;

        bool wantBlack = _pendingBeat >= 0 || _closing;
        _fade = Mathf.MoveToward(_fade, wantBlack ? 1f : 0f, dt / FadeSeconds);
        _black.Color = new Color(0, 0, 0, _fade);

        if (_fade >= 1f)
        {
            if (_closing) { FinishNow(); return; }
            if (_pendingBeat >= 0)
            {
                int next = _pendingBeat;
                _pendingBeat = -1;
                _beatTime = 0;
                _typed = 0;
                if (next >= _beats.Length) ShowNaming();
                else
                {
                    bool sameScene = _beats[next].Scene == _beats[_beat].Scene;
                    _beat = next;
                    ShowBeat();
                    if (sameScene) _fade = 0.5f;
                }
            }
        }

        if (!_naming)
        {
            var b = _beats[_beat];
            if (_fade < 0.6f && _typed < b.Text.Length) _typed += dt * CharsPerSecond;
            _text.VisibleCharacters = (int)Mathf.Min(_typed, b.Text.Length);
            _stage.Speaking = b.Atlas && _typed < b.Text.Length;
            _hint.Modulate = new Color(1, 1, 1, _typed >= b.Text.Length ? 0.6f + 0.4f * Mathf.Sin(_beatTime * 4f) : 0.45f);
        }
        else _stage.Speaking = false;

        if (_shotPath != null && (_shotAt -= dt) <= 0)
        {
            var path = _shotPath;
            _shotPath = null;
            ArkUtil.ShootAndQuit(this, path);
        }
    }
}

/// <summary>The drawn stills behind the opening text.</summary>
public partial class OpeningStage : Control
{
    public int Scene;
    public float SceneTime;
    public bool Speaking;
    private float _t;

    public override void _Process(double delta)
    {
        _t += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Size;
        var c = new Vector2(size.X / 2, size.Y * 0.4f);
        switch (Scene)
        {
            case 0: Darkness(size); break;
            case 1: Light(c, Mathf.Clamp(SceneTime / 3.5f, 0, 1)); break;
            case 2: Slab(c, Mathf.Clamp(SceneTime / 2.5f, 0, 1), false); break;
            case 3: Slab(c, 1f, true); break;
            case 4: Slab(c, 1f, true); break;
            default: Fleet(size); break;
        }
    }

    private void Darkness(Vector2 size)
    {
        for (int i = 0; i < 26; i++)
        {
            var p = new Vector2(ArkUtil.Hash(i * 3) * size.X, Mathf.PosMod(ArkUtil.Hash(i * 3 + 1) * size.Y - _t * (3 + i % 5), size.Y));
            DrawCircle(p, 1.2f, new Color(G.TextDim, 0.10f + 0.08f * Mathf.Sin(_t * 0.7f + i)));
        }
    }

    private void AtlasLight(Vector2 at, float k, float width)
    {
        float pulse = Speaking ? 1.1f + 0.35f * Mathf.Sin(_t * 9f) * Mathf.Sin(_t * 2.3f + 1f) : 0.92f + 0.08f * Mathf.Sin(_t * 1.4f);
        ArkUtil.Glow(this, at, 300 * k * pulse, G.Bronze, 0.7f * k);
        ArkUtil.Glow(this, at, 130 * k * pulse, ArkUtil.AtlasLight, 1.1f * k);
        DrawLine(at - new Vector2(width * k * pulse, 0), at + new Vector2(width * k * pulse, 0), new Color(ArkUtil.AtlasLight, k), 8, true);
        DrawLine(at - new Vector2(width * 0.45f * k * pulse, 0), at + new Vector2(width * 0.45f * k * pulse, 0), new Color(1, 1, 1, k), 4, true);
        if (Speaking)
        {
            for (int i = 0; i < 2; i++)
            {
                float q = Mathf.PosMod(_t * 1.1f + i * 0.5f, 1f);
                DrawArc(at, 40 + q * 180, 0, Mathf.Tau, 48, new Color(ArkUtil.AtlasLight, (1 - q) * 0.35f * k), 2, true);
            }
        }
    }

    private void Light(Vector2 c, float k)
    {
        AtlasLight(c, 0.15f + 0.85f * k * k, 120);
    }

    // The Cradle bay from above: the slab, the new body on it, Atlas's light in the wall beyond.
    private void Slab(Vector2 c, float wake, bool sitting)
    {
        var floor = new Rect2(c.X - 520, c.Y - 230, 1040, 500);
        DrawRect(floor, new Color("131720"));
        for (float x = floor.Position.X + 80; x < floor.End.X; x += 80)
            DrawLine(new Vector2(x, floor.Position.Y), new Vector2(x, floor.End.Y), new Color(1, 1, 1, 0.03f), 1);
        for (float y = floor.Position.Y + 80; y < floor.End.Y; y += 80)
            DrawLine(new Vector2(floor.Position.X, y), new Vector2(floor.End.X, y), new Color(1, 1, 1, 0.03f), 1);
        DrawRect(new Rect2(floor.Position.X, floor.Position.Y - 26, floor.Size.X, 26), new Color("2b3848"));
        // sleeper pods along the far wall
        for (int i = 0; i < 9; i++)
        {
            if (i >= 3 && i <= 5) continue;
            var p = new Rect2(floor.Position.X + 30 + i * 110, floor.Position.Y + 14, 90, 60);
            DrawRect(p, new Color("222c38"));
            DrawRect(p.Grow(-10), new Color(G.DriveBlue, 0.14f + 0.05f * Mathf.Sin(_t * 0.9f + i)));
        }
        AtlasLight(new Vector2(c.X, floor.Position.Y - 13), 0.55f + 0.45f * wake, 150);

        // slab
        var slab = new Rect2(c.X - 210, c.Y - 10, 420, 150);
        DrawRect(new Rect2(slab.Position + new Vector2(10, 14), slab.Size), new Color(0, 0, 0, 0.4f));
        DrawRect(slab, new Color("46505c"));
        DrawRect(slab.Grow(-10), new Color("9aa6b3"));
        ArkUtil.Glow(this, slab.GetCenter(), 260, ArkUtil.AtlasLight, 0.22f * wake);

        // the new body, lying head to the left; the hands rise as you wake
        var skin = new Color("cfd6de");
        var dark = new Color("56616e");
        var mid = slab.GetCenter();
        float lift = sitting ? 1f : wake;
        float breathe = Mathf.Sin(_t * 1.6f) * 2f;
        // legs
        DrawLine(mid + new Vector2(40, -20), mid + new Vector2(170, -24), dark, 22, true);
        DrawLine(mid + new Vector2(40, 20), mid + new Vector2(170, 24), dark, 22, true);
        DrawCircle(mid + new Vector2(176, -24), 13, dark);
        DrawCircle(mid + new Vector2(176, 24), 13, dark);
        // torso
        DrawRect(new Rect2(mid.X - 80, mid.Y - 38 - breathe * 0.5f, 130, 76 + breathe), skin);
        DrawRect(new Rect2(mid.X + 30, mid.Y - 38, 20, 76), dark);
        DrawCircle(mid + new Vector2(-40, 0), 8, G.Bronze);
        ArkUtil.Glow(this, mid + new Vector2(-40, 0), 26, G.Bronze, 0.6f * wake);
        // arms: at the sides, then lifted in front of the face
        foreach (int side in new[] { -1, 1 })
        {
            var shoulder = mid + new Vector2(-66, side * 46);
            var restHand = mid + new Vector2(40, side * 58);
            var upHand = mid + new Vector2(-150 + Mathf.Sin(_t * 1.3f + side) * 6, side * 62);
            var hand = restHand.Lerp(upHand, Mathf.SmoothStep(0, 1, lift));
            var elbow = shoulder.Lerp(hand, 0.5f) + new Vector2(0, side * 18 * lift);
            DrawLine(shoulder, elbow, dark, 16, true);
            DrawLine(elbow, hand, dark, 14, true);
            DrawCircle(hand, 12, skin);
            for (int f = 0; f < 3; f++)
                DrawLine(hand, hand + Vector2.FromAngle(Mathf.Pi + (f - 1) * 0.5f * (0.4f + lift)) * 20, skin, 5, true);
        }
        // head
        DrawCircle(mid + new Vector2(-112, 0), 32, new Color("e6ebf0"));
        DrawArc(mid + new Vector2(-112, 0), 22, Mathf.Pi - 0.9f, Mathf.Pi + 0.9f, 14, new Color("1c2530"), 9, true);
        float eye = Mathf.Clamp(wake * 1.5f, 0, 1);
        DrawCircle(mid + new Vector2(-132, -9), 3, new Color(G.DriveBlue, eye));
        DrawCircle(mid + new Vector2(-132, 9), 3, new Color(G.DriveBlue, eye));
    }

    // The fleet waiting for its name: Atlas large, the others in his wake.
    private void Fleet(Vector2 size)
    {
        for (int i = 0; i < 120; i++)
        {
            var p = new Vector2(Mathf.PosMod(ArkUtil.Hash(i * 3) * size.X - _t * (2 + i % 4), size.X), ArkUtil.Hash(i * 3 + 1) * size.Y);
            DrawCircle(p, 0.8f + (i % 3) * 0.5f, new Color(G.Text, 0.2f + 0.3f * ArkUtil.Hash(i)));
        }
        var c = new Vector2(size.X / 2 + 60, 190);
        Ship(c, 3.2f, new Color("3a4656"), true);
        for (int i = 0; i < 9; i++)
        {
            var o = new Vector2(-240 - (i / 3) * 150 - (i % 3 == 1 ? 40 : 0), (i % 3 - 1) * 78 + Mathf.Sin(_t * 0.6f + i) * 3);
            Ship(c + o, 0.7f + ArkUtil.Hash(i + 9) * 0.5f, new Color("2c3644"), false);
        }
    }

    private void Ship(Vector2 at, float s, Color col, bool atlas)
    {
        ArkUtil.Glow(this, at + new Vector2(-64 * s, 0), 26 * s, G.DriveBlue, 0.8f);
        DrawColoredPolygon(new[]
        {
            at + new Vector2(-60, -16) * s, at + new Vector2(20, -20) * s, at + new Vector2(70, 0) * s,
            at + new Vector2(20, 20) * s, at + new Vector2(-60, 16) * s, at + new Vector2(-50, 0) * s,
        }, col);
        DrawLine(at + new Vector2(-40, 0) * s, at + new Vector2(40, 0) * s, new Color(G.PanelEdge, 0.8f), 1.5f);
        if (atlas)
        {
            ArkUtil.Glow(this, at + new Vector2(30, 0) * s, 16 * s, ArkUtil.AtlasLight, 1f + 0.2f * Mathf.Sin(_t * 1.4f));
            DrawCircle(at + new Vector2(30, 0) * s, 2.2f * s, ArkUtil.AtlasLight);
        }
    }
}
