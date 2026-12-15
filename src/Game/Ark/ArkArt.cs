using System;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>Slow parallax stars outside the hull.</summary>
public partial class Starfield : Node2D
{
    public Vector2 CamCenter;
    private float _t;

    public override void _Process(double delta)
    {
        _t += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var tile = new Vector2(2200, 1400);
        for (int layer = 0; layer < 3; layer++)
        {
            float factor = 0.05f + layer * 0.07f;
            float drift = _t * (1.5f + layer * 2f);
            int count = 90 - layer * 20;
            for (int i = 0; i < count; i++)
            {
                int k = layer * 1000 + i * 3;
                float x = ArkUtil.Hash(k) * tile.X - CamCenter.X * factor - drift;
                float y = ArkUtil.Hash(k + 1) * tile.Y - CamCenter.Y * factor;
                x = Mathf.PosMod(x, tile.X) - tile.X / 2;
                y = Mathf.PosMod(y, tile.Y) - tile.Y / 2;
                float tw = 0.55f + 0.45f * Mathf.Sin(_t * (0.6f + ArkUtil.Hash(k + 2) * 2f) + i);
                var col = ArkUtil.Hash(k + 2) > 0.85f ? G.DriveBlue : ArkUtil.Hash(k + 2) < 0.08f ? G.Bronze : G.Text;
                DrawCircle(CamCenter + new Vector2(x, y), 0.8f + layer * 0.5f, new Color(col, (0.25f + layer * 0.2f) * tw));
            }
        }
    }
}

/// <summary>Draws the shown deck from above: hull, rooms, furniture, the Grove, the lift room and Atlas's light.</summary>
public partial class ArkArt : Node2D
{
    private static readonly Color HullFill = new("0a1018");
    private static readonly Color HullEdge = new("3a4a5e");
    private static readonly Color WallCol = new("2b3848");
    private static readonly Color CorridorFloor = new("131b26");
    private static readonly Color Metal = new("4a5868");
    private static readonly Color MetalDark = new("222c38");
    private static readonly Color ScreenBg = new("06090d");

    private readonly ArkHub _hub;
    private Font _font = null!;
    private float T => _hub.Time;

    public ArkArt(ArkHub hub) { _hub = hub; }
    public ArkArt() { _hub = null!; }

    public override void _Ready() => _font = ThemeDB.FallbackFont;
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        bool up = _hub.Upper;
        DrawHull(up);
        DrawFloors(up);
        DrawLiftRoom(up);
        if (up) { DrawComms(); DrawMap(); DrawBridge(); }
        else { DrawHangar(); DrawLab(); DrawCradle(); DrawGrove(); }
        DrawSpots(up);
        DrawAtlas();
    }

    private static Vector2[] Bow(bool up, float grow) => up
        ? new[] { new Vector2(1060, -310 - grow), new Vector2(1330 + grow * 1.6f, 0), new Vector2(1060, 310 + grow) }
        : new[] { new Vector2(1340, -360 - grow), new Vector2(1640 + grow * 1.6f, 0), new Vector2(1340, 360 + grow) };

    private void HullLayer(bool up, float grow, Color col)
    {
        // core block around the lift, so the hull has no notches between the corridors
        DrawRect(new Rect2(-390, -290, 780, up ? 440 : 580).Grow(grow), col);
        foreach (var c in ArkLayout.Corridors(up)) DrawRect(c.Grow(grow), col);
        foreach (var r in ArkLayout.Rooms)
            if (r.Upper == up) DrawRect(r.Area.Grow(grow), col);
        DrawColoredPolygon(Bow(up, grow - 60), col);
    }

    private void DrawHull(bool up)
    {
        // the wider lower deck shows faintly beneath the command deck
        if (up) HullLayer(false, 60, new Color("070b11"));

        // engines at the stern (-x)
        float ex = up ? -1010 : -1110;
        int engines = up ? 2 : 3;
        for (int i = 0; i < engines; i++)
        {
            var e = new Vector2(ex, (i - (engines - 1) / 2f) * 150);
            float f = 0.8f + 0.2f * Mathf.Sin(T * 3f + i);
            ArkUtil.Glow(this, e + new Vector2(-70, 0), 95 * f, G.DriveBlue, 0.8f);
            DrawRect(new Rect2(e.X - 50, e.Y - 34, 60, 68), HullEdge);
            DrawRect(new Rect2(e.X - 46, e.Y - 30, 56, 60), MetalDark);
        }
        HullLayer(up, 64, HullEdge);
        HullLayer(up, 60, HullFill);
        // plating seams on the bow
        var bow = Bow(up, 0);
        for (int i = 1; i < 4; i++)
        {
            float f = i / 4f;
            DrawLine(bow[0].Lerp(bow[1], f), bow[2].Lerp(bow[1], f), new Color(HullEdge, 0.35f), 2);
        }
    }

    private void DrawFloors(bool up)
    {
        DrawRect(ArkLayout.Lift.Grow(ArkLayout.Wall), WallCol);
        foreach (var c in ArkLayout.Corridors(up)) DrawRect(c.Grow(ArkLayout.Wall), WallCol);
        foreach (var r in ArkLayout.Rooms)
            if (r.Upper == up) DrawRect(r.Area.Grow(ArkLayout.Wall), WallCol);

        foreach (var r in ArkLayout.Rooms)
        {
            if (r.Upper != up) continue;
            var a = r.Area;
            DrawRect(a, r.Tint);
            for (float x = a.Position.X + 60; x < a.End.X; x += 60)
                DrawLine(new Vector2(x, a.Position.Y), new Vector2(x, a.End.Y), new Color(1, 1, 1, 0.028f), 1);
            for (float y = a.Position.Y + 60; y < a.End.Y; y += 60)
                DrawLine(new Vector2(a.Position.X, y), new Vector2(a.End.X, y), new Color(1, 1, 1, 0.028f), 1);
            // room lights: pools of light on the floor and lamps in the corners
            var lightCol = r.Id == "grove" ? G.ColdGreen : r.Id == "bridge" ? G.Bronze : G.DriveBlue;
            float f = 0.85f + 0.15f * Mathf.Sin(T * 1.3f + a.Position.X * 0.01f);
            ArkUtil.Glow(this, a.GetCenter(), Mathf.Min(a.Size.X, a.Size.Y) * 0.62f, lightCol, 0.16f * f);
            foreach (var corner in new[] { a.Position, new Vector2(a.End.X, a.Position.Y), a.End, new Vector2(a.Position.X, a.End.Y) })
            {
                var inward = corner + (a.GetCenter() - corner).Normalized() * 16;
                ArkUtil.Glow(this, inward, 46, lightCol, 0.3f * f);
                DrawCircle(inward, 4, new Color(lightCol, 0.8f));
            }
            DrawString(_font, new Vector2(a.Position.X + 26, a.Position.Y + 62), r.Name, HorizontalAlignment.Left, -1, 22, new Color(G.Text, 0.55f));
        }

        foreach (var c in ArkLayout.Corridors(up))
        {
            bool horiz = c.Size.X > c.Size.Y;
            DrawRect(c, CorridorFloor);
            if (horiz)
            {
                for (float x = c.Position.X + 30; x < c.End.X; x += 60)
                    DrawLine(new Vector2(x, c.Position.Y), new Vector2(x, c.End.Y), new Color(0, 0, 0, 0.3f), 2);
                DrawLine(new Vector2(c.Position.X, c.GetCenter().Y), new Vector2(c.End.X, c.GetCenter().Y), new Color(G.Bronze, 0.2f), 2);
            }
            else
            {
                for (float y = c.Position.Y + 30; y < c.End.Y; y += 60)
                    DrawLine(new Vector2(c.Position.X, y), new Vector2(c.End.X, y), new Color(0, 0, 0, 0.3f), 2);
                DrawLine(new Vector2(c.GetCenter().X, c.Position.Y), new Vector2(c.GetCenter().X, c.End.Y), new Color(G.Bronze, 0.2f), 2);
            }
            // door frames at both ends
            foreach (bool start in new[] { true, false })
            {
                if (horiz)
                {
                    float x = start ? c.Position.X : c.End.X;
                    DrawRect(new Rect2(x - 5, c.Position.Y - 10, 10, 10), G.Bronze);
                    DrawRect(new Rect2(x - 5, c.End.Y, 10, 10), G.Bronze);
                    DrawLine(new Vector2(x, c.Position.Y), new Vector2(x, c.End.Y), new Color(G.Bronze, 0.45f), 2);
                }
                else
                {
                    float y = start ? c.Position.Y : c.End.Y;
                    DrawRect(new Rect2(c.Position.X - 10, y - 5, 10, 10), G.Bronze);
                    DrawRect(new Rect2(c.End.X, y - 5, 10, 10), G.Bronze);
                    DrawLine(new Vector2(c.Position.X, y), new Vector2(c.End.X, y), new Color(G.Bronze, 0.45f), 2);
                }
            }
        }
    }

    private void DrawLiftRoom(bool up)
    {
        var l = ArkLayout.Lift;
        DrawRect(l, new Color("18212d"));
        var pad = l.Grow(-34);
        DrawRect(pad, new Color(G.Bronze, 0.10f));
        DrawRect(pad, new Color(G.Bronze, _hub.NearLift ? 0.95f : 0.55f), false, 3);
        for (int i = 0; i < 4; i++)
        {
            var corner = new Vector2(i % 2 == 0 ? pad.Position.X : pad.End.X, i < 2 ? pad.Position.Y : pad.End.Y);
            DrawLine(corner, corner + (l.GetCenter() - corner) * 0.28f, new Color(G.Bronze, 0.5f), 2);
        }
        // deck pips: upper above, lower below
        float blink = _hub.Riding ? 0.5f + 0.5f * Mathf.Sin(T * 14f) : 1f;
        DrawColoredPolygon(new[] { new Vector2(0, -34), new Vector2(15, -10), new Vector2(-15, -10) }, up ? new Color(ArkUtil.AtlasLight, blink) : new Color(Metal, 0.7f));
        DrawColoredPolygon(new[] { new Vector2(0, 34), new Vector2(15, 10), new Vector2(-15, 10) }, !up ? new Color(ArkUtil.AtlasLight, blink) : new Color(Metal, 0.7f));
        DrawString(_font, new Vector2(-80, -66), "LIFT", HorizontalAlignment.Center, 160, 14, new Color(G.Bronze, 0.9f));
        DrawString(_font, new Vector2(-80, 80), up ? "UPPER DECK" : "LOWER DECK", HorizontalAlignment.Center, 160, 12, new Color(G.TextDim, 0.9f));
    }

    private void Screen(Rect2 r, Color c, float seed)
    {
        DrawRect(r, ScreenBg);
        DrawRect(r.Grow(-2), new Color(c, 0.2f + 0.07f * Mathf.Sin(T * 2f + seed)));
        bool wide = r.Size.X >= r.Size.Y;
        for (int i = 0; i < 3; i++)
        {
            float k = 0.35f + 0.6f * ArkUtil.Hash((int)(seed * 31) + i + (int)(T * 0.7f + seed));
            if (wide) DrawRect(new Rect2(r.Position.X + 5, r.Position.Y + 5 + i * (r.Size.Y - 8) / 3f, (r.Size.X - 10) * k, 2), new Color(c, 0.8f));
            else DrawRect(new Rect2(r.Position.X + 5 + i * (r.Size.X - 8) / 3f, r.Position.Y + 5, 2, (r.Size.Y - 10) * k), new Color(c, 0.8f));
        }
    }

    private void Desk(Rect2 r)
    {
        DrawRect(new Rect2(r.Position + new Vector2(4, 5), r.Size), new Color(0, 0, 0, 0.3f));
        DrawRect(r, Metal);
        DrawRect(r, MetalDark, false, 2);
    }

    private void Seat(Vector2 at)
    {
        DrawCircle(at, 11, MetalDark);
        DrawArc(at, 11, 0, Mathf.Tau, 16, new Color(G.Bronze, 0.6f), 1.5f, true);
    }

    private void DrawComms()
    {
        var bank = new Rect2(-930, -120, 50, 240);
        Desk(bank);
        for (int i = 0; i < 4; i++) Screen(new Rect2(bank.Position.X + 8, bank.Position.Y + 10 + i * 57, 34, 48), i == 1 ? G.Bronze : G.DriveBlue, i + 1);
        Seat(new Vector2(-862, -70)); Seat(new Vector2(-862, 70));
        // listening dish seen from above, with spreading signal rings
        var d = new Vector2(-600, -140);
        DrawRect(new Rect2(d.X - 40, d.Y - 40, 80, 80), MetalDark);
        DrawCircle(d, 36, new Color("8794a3"));
        DrawCircle(d, 30, new Color("a9b4c0"));
        DrawArc(d, 20, 0, Mathf.Tau, 24, Metal, 1.5f, true);
        for (int i = 0; i < 3; i++) DrawLine(d + Vector2.FromAngle(i * 2.094f + 0.5f) * 30, d, Metal, 2);
        DrawCircle(d, 5, G.Bronze);
        for (int i = 0; i < 3; i++)
        {
            float p = Mathf.PosMod(T * 0.4f + i / 3f, 1f);
            DrawArc(d, 40 + p * 90, 0, Mathf.Tau, 40, new Color(G.DriveBlue, (1 - p) * 0.5f), 2, true);
        }
        // signal table with a live waveform
        var t = new Rect2(-700, 150, 160, 50);
        Desk(t);
        DrawRect(t.Grow(-6), ScreenBg);
        var wave = new Vector2[36];
        for (int i = 0; i < wave.Length; i++)
            wave[i] = new Vector2(t.Position.X + 10 + i * 4f, t.GetCenter().Y + Mathf.Sin(i * 0.6f + T * 3f) * 13f * Mathf.Sin(i * 0.21f + T * 0.5f));
        DrawPolyline(wave, G.ColdGreen, 1.5f, true);
        // relay racks on the north wall
        for (int i = 0; i < 5; i++)
        {
            var r = new Rect2(-900 + i * 46, -226, 38, 26);
            DrawRect(r, MetalDark);
            DrawCircle(r.GetCenter(), 3, ArkUtil.Hash(i + (int)(T * 2)) > 0.4f ? G.ColdGreen : G.Warn);
        }
    }

    private void DrawMap()
    {
        var c = new Vector2(0, -540);
        DrawCircle(c + new Vector2(4, 6), 72, new Color(0, 0, 0, 0.3f));
        DrawCircle(c, 70, MetalDark);
        DrawArc(c, 68, 0, Mathf.Tau, 48, G.Bronze, 3, true);
        DrawCircle(c, 60, new Color("081220"));
        ArkUtil.Glow(this, c, 150, G.DriveBlue, 0.45f);
        for (int i = 0; i < 90; i++)
        {
            float r = 6 + ArkUtil.Hash(i * 7) * 50;
            float ang = (i % 2) * Mathf.Pi + r * 0.07f + T * 0.12f + ArkUtil.Hash(i * 7 + 1) * 0.5f;
            DrawCircle(c + Vector2.FromAngle(ang) * r, 1.4f, new Color(G.DriveBlue, 0.5f + 0.5f * ArkUtil.Hash(i)));
        }
        DrawCircle(c, 4, G.Text);
        // the Sun's path and the gates ahead on it
        DrawArc(c + new Vector2(0, 40), 60, -2.4f, -0.75f, 24, new Color(G.Bronze, 0.6f), 1.5f, true);
        for (int i = 0; i < 3; i++)
        {
            var g = c + new Vector2(0, 40) + Vector2.FromAngle(-1.9f + i * 0.4f) * 60;
            DrawArc(g, 4.5f + Mathf.Sin(T * 3 + i), 0, Mathf.Tau, 12, G.Warn, 1.6f, true);
        }
        foreach (float x in new[] { -300f, 100f })
        {
            var d = new Rect2(x, -740, 200, 36);
            Desk(d);
            for (int i = 0; i < 3; i++) Screen(new Rect2(x + 8 + i * 64, -734, 56, 24), i == 1 ? G.Bronze : G.DriveBlue, 10 + i + x);
        }
        Seat(new Vector2(-200, -686)); Seat(new Vector2(200, -686));
        // floor ring around the table
        DrawArc(c, 110, 0, Mathf.Tau, 48, new Color(G.Bronze, 0.22f), 2, true);
    }

    private void DrawBridge()
    {
        // forward windows in the bow wall
        for (int i = 0; i < 4; i++)
        {
            var w = new Rect2(1010, -220 + i * 115, ArkLayout.Wall, 95);
            DrawRect(w, ScreenBg);
            DrawRect(w.Grow(-3), new Color(G.DriveBlue, 0.4f + 0.1f * Mathf.Sin(T + i)));
        }
        ArkUtil.Glow(this, new Vector2(1000, 0), 190, G.DriveBlue, 0.22f);
        var h = new Rect2(900, -110, 50, 220);
        Desk(h);
        for (int i = 0; i < 4; i++) Screen(new Rect2(h.Position.X + 8, h.Position.Y + 8 + i * 52, 34, 44), i == 1 || i == 2 ? G.Bronze : G.DriveBlue, 20 + i);
        // command chair
        DrawRect(new Rect2(826, -20, 44, 40), new Color("3b3026"));
        DrawRect(new Rect2(826, -20, 44, 40), G.Bronze, false, 2);
        DrawRect(new Rect2(820, -22, 10, 44), MetalDark);
        DrawArc(new Vector2(850, 0), 120, Mathf.Pi * 0.5f, Mathf.Pi * 1.5f, 32, new Color(G.Bronze, 0.3f), 2, true);
        foreach (float y in new[] { -240f, 200f })
        {
            var s = new Rect2(520, y, 260, 40);
            Desk(s);
            for (int i = 0; i < 4; i++) Screen(new Rect2(528 + i * 62, y + 6, 56, 28), i % 2 == 0 ? G.DriveBlue : G.ColdGreen, 30 + i + y);
            Seat(new Vector2(590, y < 0 ? -180 : 180)); Seat(new Vector2(710, y < 0 ? -180 : 180));
        }
    }

    private void DrawHangar()
    {
        // bay door in the stern wall
        var door = new Rect2(-1068, -150, ArkLayout.Wall, 300);
        DrawRect(door, MetalDark);
        for (int i = 0; i < 10; i++)
            DrawRect(new Rect2(door.Position.X, door.Position.Y + i * 30, ArkLayout.Wall, 15), new Color(G.Warn, 0.7f));
        // two landing pads; one is occupied
        foreach (var pad in new[] { new Rect2(-990, -220, 300, 210), new Rect2(-990, 30, 300, 200) })
        {
            DrawRect(pad, new Color(0, 0, 0, 0.18f));
            for (float x = pad.Position.X; x < pad.End.X; x += 30)
            {
                DrawRect(new Rect2(x, pad.Position.Y, 15, 3), new Color(G.Warn, 0.6f));
                DrawRect(new Rect2(x, pad.End.Y - 3, 15, 3), new Color(G.Warn, 0.6f));
            }
            DrawArc(pad.GetCenter(), 50, 0, Mathf.Tau, 32, new Color(G.Warn, 0.25f), 2, true);
        }
        // a Descender from above, nose to the bow
        var o = new Vector2(-960, -115);
        DrawColoredPolygon(new[] { o + new Vector2(6, -62), o + new Vector2(120, -70), o + new Vector2(246, 8), o + new Vector2(120, 84), o + new Vector2(6, 76), o + new Vector2(26, 7) }, new Color(0, 0, 0, 0.3f));
        DrawColoredPolygon(new[] { o + new Vector2(0, -70), o + new Vector2(115, -75), o + new Vector2(240, 0), o + new Vector2(115, 75), o + new Vector2(0, 70), o + new Vector2(20, 0) }, new Color("56657a"));
        DrawColoredPolygon(new[] { o + new Vector2(40, -28), o + new Vector2(130, -36), o + new Vector2(200, 0), o + new Vector2(130, 36), o + new Vector2(40, 28) }, new Color("3c4a5c"));
        DrawColoredPolygon(new[] { o + new Vector2(150, -16), o + new Vector2(204, 0), o + new Vector2(150, 16) }, new Color(G.DriveBlue, 0.7f));
        DrawRect(new Rect2(o.X - 2, o.Y - 46, 16, 26), new Color(G.DriveBlue, 0.5f + 0.2f * Mathf.Sin(T * 2)));
        DrawRect(new Rect2(o.X - 2, o.Y + 20, 16, 26), new Color(G.DriveBlue, 0.5f + 0.2f * Mathf.Sin(T * 2 + 1)));
        DrawLine(o + new Vector2(40, 0), o + new Vector2(140, 0), new Color("2a3442"), 2);
        // crates
        Desk(new Rect2(-520, 170, 46, 70));
        Desk(new Rect2(-472, 186, 42, 54));
        DrawLine(new Vector2(-520, 170), new Vector2(-474, 240), MetalDark, 2);
        DrawLine(new Vector2(-474, 170), new Vector2(-520, 240), MetalDark, 2);
        // fuel cells racked on the north wall
        for (int i = 0; i < 6; i++)
        {
            var p = new Vector2(-620 + i * 34, -236);
            DrawCircle(p, 13, Metal);
            DrawCircle(p, 7, G.Copper);
        }
        Screen(new Rect2(-650, -170, 44, 26), G.Warn, 41);
    }

    private void DrawLab()
    {
        var a = new Rect2(-60, -580, 120, 90);
        Desk(a);
        var core = a.GetCenter();
        DrawCircle(core, 30, ScreenBg);
        float lvl = 0.6f + 0.3f * Mathf.Sin(T * 0.8f);
        DrawCircle(core, 26 * lvl, new Color(G.ColdGreen, 0.5f));
        for (int i = 0; i < 5; i++)
            DrawCircle(core + Vector2.FromAngle(T * 0.9f + i * 1.256f) * 14 * lvl, 2, new Color(G.Text, 0.7f));
        DrawArc(core, 30, 0, Mathf.Tau, 24, G.Text, 1.5f, true);
        ArkUtil.Glow(this, core, 90, G.ColdGreen, 0.3f);
        foreach (var b in new[] { new Rect2(-300, -710, 220, 40), new Rect2(80, -710, 220, 40), new Rect2(-320, -600, 40, 180) })
        {
            Desk(b);
            bool wide = b.Size.X > b.Size.Y;
            for (int i = 0; i < 5; i++)
            {
                var p = wide ? new Vector2(b.Position.X + 22 + i * (b.Size.X - 44) / 4f, b.GetCenter().Y)
                             : new Vector2(b.GetCenter().X, b.Position.Y + 22 + i * (b.Size.Y - 44) / 4f);
                var col = i % 3 == 0 ? G.ColdGreen : i % 3 == 1 ? G.DriveBlue : G.Copper;
                DrawCircle(p, 8, new Color(col, 0.4f));
                DrawArc(p, 8, 0, Mathf.Tau, 12, new Color(G.Text, 0.55f), 1, true);
                DrawCircle(p, 2.5f, new Color(G.Text, 0.5f));
            }
        }
        Screen(new Rect2(250, -560, 60, 120), G.ColdGreen, 55);
        Seat(new Vector2(-190, -650)); Seat(new Vector2(190, -650));
    }

    private void DrawCradle()
    {
        // the slab the commander woke on
        var s = new Rect2(-250, 400, 110, 50);
        Desk(s);
        DrawRect(s.Grow(-6), new Color("9aa6b3"));
        DrawRect(new Rect2(s.Position.X + 8, s.Position.Y + 9, 20, s.Size.Y - 18), new Color("c4ccd5"));
        ArkUtil.Glow(this, s.GetCenter(), 80, ArkUtil.AtlasLight, 0.2f);
        // sleeper pods from above
        for (int i = 0; i < 8; i++)
        {
            var p = new Rect2(-296 + i * 75, 634, 66, 74);
            DrawRect(p, MetalDark);
            DrawRect(p, Metal, false, 2);
            bool occupied = i != 2 && i != 5;
            float f = 0.5f + 0.2f * Mathf.Sin(T * 0.9f + i * 1.3f);
            DrawRect(new Rect2(p.Position.X + 12, p.Position.Y + 8, 42, 50), new Color(G.DriveBlue, occupied ? 0.3f * f + 0.1f : 0.05f));
            if (occupied) DrawRect(new Rect2(p.Position.X + 25, p.Position.Y + 14, 16, 36), new Color(G.Text, 0.16f));
            DrawCircle(new Vector2(p.GetCenter().X, p.End.Y - 8), 3, occupied ? G.ColdGreen : new Color(Metal, 0.8f));
        }
        // body assembly frame
        var fr = new Rect2(220, 320, 80, 110);
        DrawRect(fr, new Color(0, 0, 0, 0.2f));
        DrawRect(fr, Metal, false, 3);
        DrawLine(new Vector2(260, 320), new Vector2(260 + Mathf.Sin(T * 0.8f) * 20, 375), Metal, 3);
        DrawCircle(new Vector2(260 + Mathf.Sin(T * 0.8f) * 20, 375), 5, G.Bronze);
        Screen(new Rect2(-320, 520, 30, 90), G.DriveBlue, 61);
    }

    private void DrawGrove()
    {
        var a = ArkLayout.Room("grove").Area;
        int n = 0;
        for (int row = 0; row < 5; row++)
        {
            float y = a.Position.Y + 70 + row * 115;
            // planting rows
            DrawRect(new Rect2(a.Position.X + 40, y - 20, a.Size.X - 80, 40), new Color(G.ColdGreen, 0.035f));
            for (float x = a.Position.X + 80 + (row % 2) * 50; x < a.End.X - 50; x += 100)
            {
                n++;
                var c = new Vector2(x, y);
                if (c.DistanceTo(new Vector2(840, 0)) < 150 || (Mathf.Abs(c.Y) < 60 && c.X < 840)) continue; // clearing and path
                float flick = 0.42f + 0.12f * Mathf.Sin(T * 2.3f + n * 1.9f);
                if (ArkUtil.Hash(n * 13 + (int)(T * 9f)) > 0.965f) flick *= 0.25f; // glitch
                float r = 30 + ArkUtil.Hash(n) * 14;
                // projector ring on the floor
                DrawArc(c, 8, 0, Mathf.Tau, 12, new Color(G.ColdGreen, 0.5f), 1.5f, true);
                // canopy from above: translucent lobes and a wireframe
                for (int k = 0; k < 5; k++)
                {
                    var o = Vector2.FromAngle(k * 1.2566f + n) * r * 0.42f;
                    DrawCircle(c + o, r * 0.55f, new Color(G.ColdGreen, flick * 0.2f));
                }
                DrawArc(c, r, 0, Mathf.Tau, 24, new Color(G.ColdGreen, flick * 0.8f), 1.2f, true);
                DrawArc(c, r * 0.55f, 0, Mathf.Tau, 16, new Color(G.ColdGreen, flick * 0.5f), 1, true);
                for (int k = 0; k < 6; k++)
                    DrawLine(c, c + Vector2.FromAngle(k * 1.047f + n * 0.7f) * r, new Color(G.ColdGreen, flick * 0.35f), 1);
                // scanline sweeping across
                float scan = Mathf.PosMod(T * 26f + n * 9, r * 2) - r;
                float half = Mathf.Sqrt(Mathf.Max(0, r * r - scan * scan));
                DrawLine(c + new Vector2(-half, scan), c + new Vector2(half, scan), new Color(G.Text, flick * 0.4f), 1);
            }
        }

        // the clearing Atlas kept, and the plinth
        var centre = new Vector2(840, 0);
        DrawCircle(centre, 118, new Color("14110d"));
        DrawArc(centre, 118, 0, Mathf.Tau, 48, new Color(G.Bronze, 0.45f), 2, true);
        var plinth = new Rect2(820, -20, 40, 40);
        Desk(plinth);
        DrawRect(plinth.Grow(-6), new Color("2c2219"));
        DrawRect(plinth, G.Bronze, false, 2);

        int life = _hub.LifeCount;
        if (life <= 0)
        {
            DrawArc(centre, 6, 0, Mathf.Tau, 12, new Color(G.Bronze, 0.4f + 0.2f * Mathf.Sin(T * 2)), 1, true);
            return;
        }
        for (int i = 0; i < life; i++)
        {
            Vector2 p = centre;
            if (i > 0)
            {
                // ring of soil beds around the plinth, leaving the west side (the path) open
                float ang = -2.45f + (i - 1) * (4.9f / 10f);
                p = centre + Vector2.FromAngle(ang) * 84;
                DrawCircle(p, 13, new Color("2c2219"));
                DrawArc(p, 13, 0, Mathf.Tau, 16, new Color(G.Bronze, 0.6f), 1, true);
            }
            float size = 0.85f + ArkUtil.Hash(i + 400) * 0.45f;
            ArkUtil.Glow(this, p, 34, G.WarmGreen, 0.75f + 0.15f * Mathf.Sin(T * 1.6f + i));
            int leaves = 4 + (int)(ArkUtil.Hash(i + 77) * 3);
            for (int k = 0; k < leaves; k++)
            {
                float la = k * Mathf.Tau / leaves + i + Mathf.Sin(T * 1.1f + i * 1.7f + k) * 0.08f;
                var dir = Vector2.FromAngle(la);
                var side = dir.Orthogonal();
                float len = 10 * size;
                DrawColoredPolygon(new[] { p, p + dir * len * 0.5f + side * len * 0.32f, p + dir * len, p + dir * len * 0.5f - side * len * 0.32f }, G.WarmGreen);
                DrawLine(p, p + dir * len * 0.9f, new Color("5f9a3c"), 1);
            }
            DrawCircle(p, 2.2f, new Color("d9f5b8"));
        }
    }

    private void DrawSpots(bool up)
    {
        foreach (var r in ArkLayout.Rooms)
        {
            if (r.Upper != up) continue;
            bool near = _hub.NearRoom == r;
            var col = near ? G.Bronze : new Color(G.Bronze, 0.45f);
            DrawArc(r.Spot, 20, 0, Mathf.Tau, 24, col, near ? 2.5f : 1.5f, true);
            DrawArc(r.Spot, 26, T, T + 1.2f, 8, col, 1.5f, true);
            DrawArc(r.Spot, 26, T + Mathf.Pi, T + Mathf.Pi + 1.2f, 8, col, 1.5f, true);
            DrawCircle(r.Spot, 3, col);
        }
        foreach (var m in _hub.Markers)
        {
            for (int i = 0; i < 2; i++)
            {
                float p = Mathf.PosMod(T * 0.8f + i * 0.5f, 1f);
                DrawArc(m, 22 + p * 56, 0, Mathf.Tau, 36, new Color(ArkUtil.AtlasLight, (1 - p) * 0.9f), 3, true);
            }
            float bounce = Mathf.Sin(T * 4f) * 6f;
            var tip = m + new Vector2(0, -44 + bounce);
            DrawColoredPolygon(new[] { tip, tip + new Vector2(-12, -18), tip + new Vector2(12, -18) }, ArkUtil.AtlasLight);
        }
    }

    // Atlas has no body. He is a bronze-white light in the wall nearest the commander.
    private void DrawAtlas()
    {
        float a = _hub.AtlasAlpha;
        if (a <= 0.01f) return;
        var p = _hub.AtlasPos;
        float speak = _hub.AtlasSpeaking;
        float pulse = speak > 0 ? 1.15f + 0.45f * Mathf.Sin(T * 9f) * Mathf.Sin(T * 2.3f + 1f) : 0.85f + 0.1f * Mathf.Sin(T * 1.4f);
        ArkUtil.Glow(this, p, 120 * pulse, G.Bronze, 0.55f * a * pulse);
        ArkUtil.Glow(this, p, 55 * pulse, ArkUtil.AtlasLight, 0.9f * a);
        var half = _hub.AtlasHorizontal ? new Vector2(46 * pulse, 0) : new Vector2(0, 46 * pulse);
        DrawLine(p - half, p + half, new Color(ArkUtil.AtlasLight, 0.9f * a), 6, true);
        DrawLine(p - half * 0.45f, p + half * 0.45f, new Color(1, 1, 1, 0.95f * a), 3, true);
        if (speak > 0)
        {
            for (int i = 0; i < 2; i++)
            {
                float q = Mathf.PosMod(T * 1.2f + i * 0.5f, 1f);
                DrawArc(p, 20 + q * 70, 0, Mathf.Tau, 32, new Color(ArkUtil.AtlasLight, (1 - q) * 0.5f * a), 2, true);
            }
        }
    }
}
