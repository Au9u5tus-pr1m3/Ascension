using System;
using System.Collections.Generic;
using Ascension.Game.Ark.Layout;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>Shared helpers: input actions, glows, hashing and the debug screenshot.</summary>
public static class ArkUtil
{
    public static readonly Color AtlasLight = G.Bronze.Lerp(Colors.White, 0.62f);

    /// <summary>Defines every Ark input action in code (keyboard, mouse is handled directly, controller).</summary>
    public static void EnsureInput()
    {
        Add("ark_left", 0.25f, Keys(Key.A, Key.Left), Axis(JoyAxis.LeftX, -1), Btn(JoyButton.DpadLeft));
        Add("ark_right", 0.25f, Keys(Key.D, Key.Right), Axis(JoyAxis.LeftX, 1), Btn(JoyButton.DpadRight));
        Add("ark_up", 0.25f, Keys(Key.W, Key.Up), Axis(JoyAxis.LeftY, -1), Btn(JoyButton.DpadUp));
        Add("ark_down", 0.25f, Keys(Key.S, Key.Down), Axis(JoyAxis.LeftY, 1), Btn(JoyButton.DpadDown));
        Add("ark_interact", 0.5f, Keys(Key.E, Key.Enter, Key.KpEnter), Btn(JoyButton.A));
        Add("ark_back", 0.5f, Keys(Key.Escape), Btn(JoyButton.B));
        Add("ark_map", 0.5f, Keys(Key.M), Btn(JoyButton.Back));
        Add("ark_zoom_in", 0.3f, Keys(Key.Equal, Key.KpAdd), Axis(JoyAxis.RightY, -1), Axis(JoyAxis.TriggerRight, 1));
        Add("ark_zoom_out", 0.3f, Keys(Key.Minus, Key.KpSubtract), Axis(JoyAxis.RightY, 1), Axis(JoyAxis.TriggerLeft, 1));
    }

    private static InputEvent[] Keys(params Key[] keys) => Array.ConvertAll(keys, k => (InputEvent)new InputEventKey { PhysicalKeycode = k });
    private static InputEvent[] Axis(JoyAxis axis, float v) => new InputEvent[] { new InputEventJoypadMotion { Axis = axis, AxisValue = v } };
    private static InputEvent[] Btn(JoyButton b) => new InputEvent[] { new InputEventJoypadButton { ButtonIndex = b } };

    private static void Add(string name, float deadzone, params InputEvent[][] groups)
    {
        if (InputMap.HasAction(name)) return;
        InputMap.AddAction(name, deadzone);
        foreach (var g in groups)
            foreach (var e in g)
                InputMap.ActionAddEvent(name, e);
    }

    /// <summary>A soft round glow made of stacked translucent discs (used by the opening stills).</summary>
    public static void Glow(CanvasItem c, Vector2 at, float radius, Color col, float strength = 1f)
    {
        const int Steps = 7;
        for (int i = 0; i < Steps; i++)
        {
            float f = 1f - i / (float)Steps;
            c.DrawCircle(at, radius * f, new Color(col, 0.055f * strength * (1.2f + i * 0.5f)));
        }
    }

    public static float Hash(int n)
    {
        unchecked
        {
            uint x = (uint)n * 747796405u + 2891336453u;
            x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u;
            x ^= x >> 22;
            return (x & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>Saves the viewport to a PNG and quits. Used by the ASC_DEBUG_SHOT hook.</summary>
    public static void ShootAndQuit(Node node, string path)
    {
        Shoot(node, path);
        node.GetTree().Quit();
    }

    public static void Shoot(Node node, string path)
    {
        try
        {
            var img = node.GetViewport().GetTexture()?.GetImage();
            if (img != null && !img.IsEmpty()) { img.SavePng(path); GD.Print($"Ark debug shot saved: {path}"); }
            else GD.Print("Ark debug shot: no image available (headless?)");
        }
        catch (Exception e)
        {
            GD.Print($"Ark debug shot failed: {e.Message}");
        }
    }

    private static Texture2D? _glow;
    /// <summary>A white radial falloff, drawn tinted for light pools.</summary>
    public static Texture2D GlowTex
    {
        get
        {
            if (_glow != null) return _glow;
            var g = new Gradient();
            g.Offsets = new[] { 0f, 0.35f, 1f };
            g.Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0) };
            _glow = new GradientTexture2D
            {
                Gradient = g, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
            };
            return _glow;
        }
    }

    private static Material? _add;
    public static Material Additive => _add ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
}

/// <summary>Per-deck colours, picked to match the concept art (Command bronze, Habitat warm, Science teal, Engineering copper-red).</summary>
public sealed record DeckStyle(
    Color Floor, Color FloorAlt, Color Seam, Color Wall, Color WallTrim, Color Corridor, Color CorridorAlt,
    Color Hull, Color HullDark, Color HullLight, Color Accent, Color Lamp, Color RunLight, Color RoomLight, bool Hazard)
{
    public static DeckStyle For(DeckPlan d) => d.Number switch
    {
        1 => new(new("3b342c"), new("443b31"), new("241f1a"), new("26221e"), new("6a543a"), new("2e2924"), new("38312a"),
            new("4a433b"), new("2a2622"), new("625a50"), d.Accent, new("ffb45c"), new("ffae4a"), new("ffcf8f"), false),
        2 => new(new("6a5844"), new("76634d"), new("4a3d30"), new("2a2622"), new("8c7a62"), new("39332c"), new("443c33"),
            new("4d473f"), new("2c2824"), new("6a6258"), d.Accent, new("ffc27a"), new("ffb860"), new("ffe2b8"), false),
        3 => new(new("848c8f"), new("98a0a2"), new("646c6f"), new("2a2e30"), new("4f7471"), new("3a3c3c"), new("444646"),
            new("464a4c"), new("282b2d"), new("62686b"), d.Accent, new("ffd08a"), new("ffb860"), new("d8fff6"), false),
        4 => new(new("312d29"), new("39342f"), new("1d1b19"), new("23201e"), new("7a3e2a"), new("2c2926"), new("35302b"),
            new("3e3935"), new("252220"), new("5a524b"), d.Accent, new("ffb04a"), new("e8483a"), new("ffc070"), true),
        0 => new(new("2c2925"), new("35302a"), new("1e1b18"), new("26221e"), new("6a543a"), new("2e2924"), new("38312a"),
            new("4a433b"), new("2a2622"), new("625a50"), d.Accent, new("ffb45c"), new("ffae4a"), new("ffd6a0"), false),
        _ => new(new("2e2a27"), new("35302c"), new("1d1b19"), new("221f1d"), new("6a3a2a"), new("2a2724"), new("322d29"),
            new("3a3632"), new("221f1d"), new("57504a"), d.Accent, new("ffa848"), new("e8483a"), new("ffb870"), true),
    };
}

/// <summary>Drawing in units: every call multiplies by <see cref="ArkPlan.U"/>.</summary>
public readonly struct Pen
{
    public const float U = ArkPlan.U;
    public readonly CanvasItem C;
    public Pen(CanvasItem c) { C = c; }

    public static Vector2 P(Vector2 u) => u * U;
    public static Vector2 P(float x, float y) => new(x * U, y * U);
    public static Rect2 P(Rect2 r) => new(r.Position * U, r.Size * U);

    public void Rect(Rect2 r, Color c) => C.DrawRect(P(r), c);
    public void Frame(Rect2 r, Color c, float w) => C.DrawRect(P(r), c, false, w * U);
    public void Line(Vector2 a, Vector2 b, Color c, float w) => C.DrawLine(P(a), P(b), c, w * U, true);
    public void Hair(Vector2 a, Vector2 b, Color c, float px = 1f) => C.DrawLine(P(a), P(b), c, px);
    public void Circle(Vector2 p, float r, Color c) => C.DrawCircle(P(p), r * U, c);
    public void Ring(Vector2 p, float r, Color c, float w, int seg = 40) => C.DrawArc(P(p), r * U, 0, Mathf.Tau, seg, c, w * U, true);
    public void Arc(Vector2 p, float r, float a0, float a1, Color c, float w, int seg = 24) => C.DrawArc(P(p), r * U, a0, a1, seg, c, w * U, true);
    public void Poly(Vector2[] pts, Color c)
    {
        var q = new Vector2[pts.Length];
        for (int i = 0; i < pts.Length; i++) q[i] = pts[i] * U;
        C.DrawColoredPolygon(q, c);
    }
    public void PolyLine(Vector2[] pts, Color c, float w, bool closed = true)
    {
        int n = pts.Length + (closed ? 1 : 0);
        var q = new Vector2[n];
        for (int i = 0; i < n; i++) q[i] = pts[i % pts.Length] * U;
        C.DrawPolyline(q, c, w * U, true);
    }
    /// <summary>A soft light pool (best on an additive canvas item).</summary>
    public void Glow(Vector2 p, float r, Color c) =>
        C.DrawTextureRect(ArkUtil.GlowTex, new Rect2((p.X - r) * U, (p.Y - r) * U, r * 2 * U, r * 2 * U), false, c);
    public void GlowRect(Rect2 r, Color c) => C.DrawTextureRect(ArkUtil.GlowTex, P(r), false, c);

    public void Text(Vector2 p, string s, int size, Color c, HorizontalAlignment align = HorizontalAlignment.Center, float width = -1)
    {
        var f = ThemeDB.FallbackFont;
        float w = width > 0 ? width * U : f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X + 4;
        var at = P(p) + new Vector2(align == HorizontalAlignment.Center ? -w / 2 : 0, size * 0.35f);
        C.DrawString(f, at, s, align, w, size, c);
    }

    /// <summary>The rectangle with its corners cut (the bevelled boxes of the concept art).</summary>
    public static Vector2[] Bevel(Rect2 r, float cut)
    {
        cut = Mathf.Min(cut, Mathf.Min(r.Size.X, r.Size.Y) / 2.2f);
        float x0 = r.Position.X, y0 = r.Position.Y, x1 = r.End.X, y1 = r.End.Y;
        return new[]
        {
            new Vector2(x0 + cut, y0), new Vector2(x1 - cut, y0), new Vector2(x1, y0 + cut), new Vector2(x1, y1 - cut),
            new Vector2(x1 - cut, y1), new Vector2(x0 + cut, y1), new Vector2(x0, y1 - cut), new Vector2(x0, y0 + cut),
        };
    }

    public void SetXf(Vector2 originUnits, float rot) => C.DrawSetTransform(P(originUnits), rot, Vector2.One);
    public void ResetXf() => C.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
}

/// <summary>Slow parallax stars outside the hull.</summary>
public partial class Starfield : Node2D
{
    public Vector2 CamCenter;
    public float ViewScale = 1f;
    private float _t;

    public override void _Process(double delta)
    {
        _t += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var tile = new Vector2(2400, 1500) * ViewScale;
        for (int layer = 0; layer < 3; layer++)
        {
            float factor = 0.05f + layer * 0.07f;
            float drift = _t * (1.5f + layer * 2f);
            int count = 110 - layer * 25;
            for (int i = 0; i < count; i++)
            {
                int k = layer * 1000 + i * 3;
                float x = ArkUtil.Hash(k) * tile.X - CamCenter.X * factor - drift;
                float y = ArkUtil.Hash(k + 1) * tile.Y - CamCenter.Y * factor;
                x = Mathf.PosMod(x, tile.X) - tile.X / 2;
                y = Mathf.PosMod(y, tile.Y) - tile.Y / 2;
                float tw = 0.55f + 0.45f * Mathf.Sin(_t * (0.6f + ArkUtil.Hash(k + 2) * 2f) + i);
                var col = ArkUtil.Hash(k + 2) > 0.85f ? G.DriveBlue : ArkUtil.Hash(k + 2) < 0.08f ? G.Bronze : G.Text;
                DrawCircle(CamCenter + new Vector2(x, y), (0.8f + layer * 0.5f) * Mathf.Max(1, ViewScale * 0.7f), new Color(col, (0.25f + layer * 0.2f) * tw));
            }
        }
    }
}
