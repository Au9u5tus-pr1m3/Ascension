using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Where they are now: written over the glass for a few seconds after the jump. The star and its worlds are pointed out where they really stand.</summary>
public sealed partial class SystemCard : Control
{
    float _t; const float Hold = 13f;
    /// <summary>The way back: home is named instead of the far star.</summary>
    public bool Home;
    static readonly string[] Small = { "Unsurveyed. Air, by the look of the edge", "Its moon. Ice", "Close to the star. Hot", "Far out. Ringed" };
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d) { if (GetTree().Paused) return; _t += (float)d; QueueRedraw(); if (_t > Hold + 1.6f) QueueFree(); }

    static float Up(float t, float at, float len = 0.9f) { float x = Mathf.Clamp((t - at) / len, 0, 1); return x * x * (3 - 2 * x); }

    public override void _Draw()
    {
        if (SpaceView.I is not { } v || GetViewport().GetCamera3D() is not { } cam || Outside.I is { On: true }) return; float u = Size.Y / 1080f, gone = 1 - Up(_t, Hold, 1.4f);
        // the name of the place
        float a = Up(_t, 0.4f, 1.6f) * gone; var o = new Vector2(120, 828) * u; float w = 560 * u * Up(_t, 0.2f, 1.8f);
        DrawLine(o + new Vector2(0, -52 * u), o + new Vector2(w, -52 * u), Hud.Amber with { A = 0.55f * gone }, 1.4f * u, true); Word(Hud.SansBold, o, Home ? "Home" : Gate4System.StarName, 46 * u, Hud.Pale, a); Word(Hud.Sans, o + new Vector2(0, 36 * u), Home ? "The Sun, 245 astronomical units away" : $"{Gate4System.DistanceLy:0} light years from the Sun", 24 * u, Hud.Pale, Up(_t, 1.3f) * gone); Word(Hud.Sans, o + new Vector2(0, 66 * u), Home ? "Neptune is four months from here" : "An orange star and four worlds. Nobody has been here before", 20 * u, Hud.Dim, Up(_t, 2.2f) * gone);
        if (Home) { Mark(cam, v.StarDirection, "The Sun", "Still the brightest star in this sky", Up(_t, 2.6f) * gone, u, 26); return; }
        // and what there is to see from here
        Mark(cam, v.StarDirection, Gate4System.StarName, "Orange dwarf", Up(_t, 2.6f) * gone, u, 26); for (int i = 0; i < 4; i++) Mark(cam, v.Bodies[i], Gate4System.Worlds[i].Name, Small[i], Up(_t, 3.4f + i * 0.5f) * gone, u, i == 0 ? 0 : 15);
    }
    void Word(Font f, Vector2 at, string s, float size, Color c, float a) { if (a <= 0.01f) return; DrawStringOutline(f, at, s, HorizontalAlignment.Left, -1, (int)size, (int)(size * 0.35f), new Color(0, 0, 0, 0.5f * a)); DrawString(f, at, s, HorizontalAlignment.Left, -1, (int)size, c with { A = a }); }
    void Mark(Camera3D cam, Vector3 dir, string name, string sub, float a, float u, float ring)
    {
        var p = cam.GlobalPosition + dir * 1000; if (a <= 0.01f || cam.IsPositionBehind(p)) return; var s = cam.UnprojectPosition(p); if (s.X < 40 * u || s.X > Size.X - 60 * u || s.Y < 190 * u || s.Y > Size.Y - 160 * u) return;
        if (ring > 0) DrawArc(s, ring * u, 0, Mathf.Tau, 40, Hud.Amber with { A = 0.7f * a }, 1.4f * u, true); bool left = s.X > Size.X - 420 * u; float dx = left ? -1 : 1; var from = s + new Vector2(dx * 0.72f, -0.70f) * Mathf.Max(ring, 4) * u; var knee = s + new Vector2(dx * 46, -44) * u; var end = knee + new Vector2(dx * 30, 0) * u;
        DrawPolyline(new[] { from, knee, end }, Hud.Amber with { A = 0.6f * a }, 1.3f * u, true); float wide = Mathf.Max(Hud.SansBold.GetStringSize(name, HorizontalAlignment.Left, -1, (int)(22 * u)).X, Hud.Sans.GetStringSize(sub, HorizontalAlignment.Left, -1, (int)(17 * u)).X); var at = end + new Vector2(left ? -wide - 8 * u : 8 * u, 6 * u);
        Word(Hud.SansBold, at, name, 22 * u, Hud.Pale, a); Word(Hud.Sans, at + new Vector2(0, 22 * u), sub, 17 * u, Hud.Dim, a);
    }
}
