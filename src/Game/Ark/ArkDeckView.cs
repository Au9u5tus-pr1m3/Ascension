using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Game.Ark.Layout;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>
/// The static picture of one level, drawn once into cached canvas items: hull, corridor, one node per room
/// (so Godot can cull rooms off screen), and additive light pools. Nothing here redraws per frame.
/// </summary>
public partial class DeckView : Node2D
{
    public readonly DeckPlan Deck;
    public readonly DeckStyle Style;
    public readonly ArkPlan Plan;

    public DeckView(DeckPlan deck, ArkPlan plan)
    {
        Deck = deck; Plan = plan; Style = DeckStyle.For(deck);
    }
    public DeckView() { Deck = null!; Style = null!; Plan = null!; }

    public override void _Ready()
    {
        if (Deck.Id == "d3")
        {
            var art = new Ascension.Visuals.ArkDeck { Name = "ArkDeck" };
            if (art.LoadLayers())
            {
                AddChild(art);
                AddChild(new SignView(this) { Name = "Signs" });
                return;
            }
            art.Free();
        }
        AddChild(new HullView(this) { Name = "Hull" });
        if (Deck.Id != "crown") AddChild(new SpineView(this) { Name = "Spine" });
        foreach (var r in Deck.Rooms) AddChild(new RoomView(this, r) { Name = "Room_" + r.Id });
        AddChild(new DeckGlow(this) { Name = "Glow", Material = ArkUtil.Additive });
        AddChild(new SignView(this) { Name = "Signs" });
    }

    // ------------------------------------------------------------------ shared geometry

    public Vector2[] HullOutline(float grow)
    {
        var d = Deck;
        if (d.Id == "crown")
        {
            var pts = new Vector2[48];
            for (int i = 0; i < pts.Length; i++) pts[i] = Vector2.FromAngle(i * Mathf.Tau / pts.Length) * (19 + grow);
            return pts;
        }
        float hw = d.HalfWidth + 4 + grow, x0 = d.X0 - 4 - grow, x1 = d.X1;
        float nose = d.HalfWidth * 0.55f + grow;
        return new[]
        {
            new Vector2(x0, -hw), new Vector2(x1 - d.HalfWidth * 0.2f, -hw), new Vector2(x1 + nose * 0.7f, -hw * 0.45f),
            new Vector2(x1 + nose, -hw * 0.12f), new Vector2(x1 + nose, hw * 0.12f), new Vector2(x1 + nose * 0.7f, hw * 0.45f),
            new Vector2(x1 - d.HalfWidth * 0.2f, hw), new Vector2(x0, hw),
        };
    }

    /// <summary>The glassy nose beyond the last bulkhead (bridge window, Grove dome).</summary>
    public Vector2[] NoseGlass()
    {
        var d = Deck;
        float hw = d.HalfWidth - 1, x1 = d.X1;
        float nose = d.HalfWidth * 0.55f - 2.5f;
        return new[]
        {
            new Vector2(x1 - 0.5f, -hw * 0.98f), new Vector2(x1 + nose * 0.62f, -hw * 0.42f), new Vector2(x1 + nose, -hw * 0.1f),
            new Vector2(x1 + nose, hw * 0.1f), new Vector2(x1 + nose * 0.62f, hw * 0.42f), new Vector2(x1 - 0.5f, hw * 0.98f),
        };
    }

    public bool NoseIsGlass => Deck.Rooms.Any(r => r.HullWindow && r.WindowSide == WallSide.Bow);
}

// ====================================================================== hull

public partial class HullView : Node2D
{
    private readonly DeckView _v;
    public HullView(DeckView v) { _v = v; }
    public HullView() { _v = null!; }

    public override void _Draw()
    {
        var p = new Pen(this);
        var d = _v.Deck;
        var st = _v.Style;
        if (d.Id == "crown") { Crown(p, st); return; }

        // engines at the stern
        int engines = Math.Max(3, (int)(d.HalfWidth / 11));
        for (int i = 0; i < engines; i++)
        {
            float y = (i - (engines - 1) / 2f) * (d.HalfWidth * 1.7f / Math.Max(1, engines - 1));
            var r = new Rect2(d.X0 - 14, y - 4.2f, 11, 8.4f);
            p.Rect(r, st.HullDark);
            for (int k = 0; k < 4; k++) p.Rect(new Rect2(r.Position.X + 1 + k * 2.6f, r.Position.Y + 0.4f, 1.4f, r.Size.Y - 0.8f), st.HullLight.Darkened(0.25f));
            p.Rect(new Rect2(d.X0 - 16, y - 3.2f, 2.4f, 6.4f), new Color("1a1d22"));
            p.Rect(new Rect2(d.X0 - 16.4f, y - 2.4f, 0.8f, 4.8f), d.Number == 4 ? new Color("e8483a") : new Color("ffb860"));
        }

        // armour: dark outline, stepped plates, then the hull band
        var outer = _v.HullOutline(1.2f);
        p.Poly(outer, new Color("15130f"));
        p.Poly(_v.HullOutline(0), st.Hull);
        Plates(p, st);
        // seams across the hull band
        for (float x = d.X0 - 2; x < d.X1 - 4; x += 6)
        {
            p.Hair(new Vector2(x, -d.HalfWidth - 4), new Vector2(x, -d.HalfWidth), st.HullDark, 1.5f);
            p.Hair(new Vector2(x, d.HalfWidth), new Vector2(x, d.HalfWidth + 4), st.HullDark, 1.5f);
        }
        // the bow: concentric plate lines
        var nose = _v.HullOutline(0);
        for (int k = 1; k <= 3; k++)
        {
            var inner = _v.HullOutline(-k * 1.2f);
            p.PolyLine(new[] { inner[1], inner[2], inner[3], inner[4], inner[5], inner[6] }, new Color(st.HullDark, 0.6f), 0.12f, false);
        }

        // interior structure between rooms: dark deck plate with service ducts
        var inside = new Rect2(d.X0, -d.HalfWidth, d.X1 - d.X0, d.HalfWidth * 2);
        p.Rect(inside, st.HullDark.Darkened(0.25f));
        for (float y = -d.HalfWidth + 1; y < d.HalfWidth; y += 2.2f)
            p.Hair(new Vector2(d.X0, y), new Vector2(d.X1, y), new Color(0, 0, 0, 0.25f), 1);
        // bow interior and glass
        var bowIn = _v.NoseGlass();
        p.Poly(bowIn, st.HullDark.Darkened(0.25f));
        if (_v.NoseIsGlass) Glass(p, bowIn, true);

        // hull windows beside rooms
        foreach (var r in d.Rooms.Where(r => r.HullWindow && r.WindowSide != WallSide.Bow))
        {
            var w = WindowRect(d, r);
            p.Rect(w.Grow(0.5f), new Color("15130f"));
            Glass(p, Pen.Bevel(w, 0.6f), false);
        }

        // running lights on the outer edge
        for (float x = d.X0 + 2; x < d.X1 - 6; x += 9)
        {
            var c = (int)(x / 9) % 3 == 0 && d.Number == 4 ? st.RunLight : st.Lamp;
            p.Rect(new Rect2(x, -d.HalfWidth - 6.1f, 1.6f, 0.6f), c);
            p.Rect(new Rect2(x, d.HalfWidth + 5.5f, 1.6f, 0.6f), c);
        }
    }

    public static Rect2 WindowRect(DeckPlan d, RoomPlan r)
    {
        var rc = r.Rect;
        return r.WindowSide switch
        {
            WallSide.Port => new Rect2(rc.Position.X + 3, -d.HalfWidth - 3.2f, rc.Size.X - 6, 3.2f + Mathf.Min(1.5f, rc.Position.Y + d.HalfWidth + 0.6f)),
            WallSide.Starboard => new Rect2(rc.Position.X + 3, d.HalfWidth - Mathf.Min(1.5f, d.HalfWidth - rc.End.Y + 0.6f), rc.Size.X - 6, 3.2f + Mathf.Min(1.5f, d.HalfWidth - rc.End.Y + 0.6f)),
            _ => new Rect2(d.X0 - 3, rc.Position.Y + 3, rc.Position.X - d.X0 + 4, rc.Size.Y - 6),
        };
    }

    private void Plates(Pen p, DeckStyle st)
    {
        var d = _v.Deck;
        // stepped armour plates proud of the hull line, with a lit top face
        for (float x = d.X0 + 4; x < d.X1 - d.HalfWidth * 0.3f; x += 26)
        {
            float w = 12 + ArkUtil.Hash((int)x + d.Number * 31) * 9;
            foreach (int s in new[] { -1, 1 })
            {
                float y0 = s * (d.HalfWidth + 4);
                var plate = new Rect2(x, s < 0 ? y0 - 1.6f : y0, w, 1.6f);
                p.Poly(Pen.Bevel(plate.Grow(0.2f), 0.9f), new Color("15130f"));
                p.Poly(Pen.Bevel(plate, 0.8f), st.HullLight);
                p.Rect(new Rect2(plate.Position.X + 1, plate.Position.Y + 0.5f, plate.Size.X - 2, 0.6f), st.Hull);
                if (d.Number == 4) p.Rect(new Rect2(plate.Position.X + w * 0.6f, plate.Position.Y + 0.4f, w * 0.3f, 0.8f), new Color("7a2a22"));
            }
        }
        // plate blocks on the band
        for (float x = d.X0 - 2; x < d.X1 - 6; x += 13)
            foreach (int s in new[] { -1, 1 })
            {
                var r = new Rect2(x + 0.4f, s < 0 ? -d.HalfWidth - 3.6f : d.HalfWidth + 0.6f, 12.2f, 3f);
                p.Poly(Pen.Bevel(r, 0.6f), st.Hull.Lerp(st.HullLight, 0.25f * ArkUtil.Hash((int)(x * 3) + s)));
            }
    }

    public static void Glass(Pen p, Vector2[] poly, bool ribs)
    {
        p.Poly(poly, new Color("0b1626"));
        // a faint star sprinkle and a reflection streak
        var b = Bounds(poly);
        for (int i = 0; i < (int)(b.Size.X * b.Size.Y / 14); i++)
        {
            var at = b.Position + new Vector2(ArkUtil.Hash(i * 7 + (int)b.Position.X) * b.Size.X, ArkUtil.Hash(i * 7 + 3 + (int)b.Position.Y) * b.Size.Y);
            if (Geometry2D.IsPointInPolygon(at, poly)) p.Circle(at, 0.08f + ArkUtil.Hash(i) * 0.08f, new Color(1, 1, 1, 0.35f + ArkUtil.Hash(i + 5) * 0.4f));
        }
        p.PolyLine(poly, new Color("6f8fb0"), 0.22f);
        p.PolyLine(poly, new Color("2b3440"), 0.08f);
        if (ribs && poly.Length >= 6)
        {
            for (int k = 1; k < 5; k++)
            {
                float f = k / 5f;
                p.Line(poly[0].Lerp(poly[5], f), poly[2].Lerp(poly[3], f).Lerp(poly[0].Lerp(poly[5], f), 0.05f), new Color("2b3440"), 0.25f);
            }
        }
    }

    public static Rect2 Bounds(Vector2[] pts)
    {
        var r = new Rect2(pts[0], Vector2.Zero);
        foreach (var v in pts) r = r.Expand(v);
        return r;
    }

    private void Crown(Pen p, DeckStyle st)
    {
        p.Poly(_v.HullOutline(2.5f), new Color("15130f"));
        p.Poly(_v.HullOutline(1.5f), st.Hull);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.Tau / 16;
            p.Line(Vector2.FromAngle(a) * 17.6f, Vector2.FromAngle(a) * 20.2f, st.HullDark, 0.3f);
            p.Rect(new Rect2(Vector2.FromAngle(a + 0.2f) * 20.1f - new Vector2(0.3f, 0.3f), new Vector2(0.6f, 0.6f)), st.Lamp);
        }
        // the dome glass around the floor
        var ring = _v.HullOutline(-0.2f);
        Glass(p, ring, false);
    }
}

// ====================================================================== spine corridor, lifts, hatches, tram, mind core

public partial class SpineView : Node2D
{
    private readonly DeckView _v;
    public SpineView(DeckView v) { _v = v; }
    public SpineView() { _v = null!; }

    public override void _Draw()
    {
        var p = new Pen(this);
        var d = _v.Deck;
        var st = _v.Style;
        var sp = d.Spine;
        p.Rect(sp.Grow(0.3f), st.Wall);
        p.Rect(sp, st.Corridor);
        // centre plate run and seams
        var centre = new Rect2(sp.Position.X, -2.2f, sp.Size.X, 4.4f);
        p.Rect(centre, st.CorridorAlt);
        for (float x = sp.Position.X; x < sp.End.X; x += 2.2f)
            p.Hair(new Vector2(x, sp.Position.Y), new Vector2(x, sp.End.Y), new Color(st.Seam, 0.8f), 1.2f);
        p.Hair(new Vector2(sp.Position.X, -2.2f), new Vector2(sp.End.X, -2.2f), st.Seam, 1.5f);
        p.Hair(new Vector2(sp.Position.X, 2.2f), new Vector2(sp.End.X, 2.2f), st.Seam, 1.5f);
        // edge trims and recessed lamps
        float yTop = -4f + 0.6f, yBot = sp.End.Y - 0.6f;
        if (d.Tram != null) yTop = d.Tram.LaneY1 + 0.6f;
        if (st.Hazard)
        {
            Hazard(p, new Rect2(sp.Position.X, sp.Position.Y, sp.Size.X, 0.7f));
            Hazard(p, new Rect2(sp.Position.X, sp.End.Y - 0.7f, sp.Size.X, 0.7f));
            yTop += 0.5f; yBot -= 0.5f;
        }
        for (float x = sp.Position.X + 1.5f; x < sp.End.X - 1; x += 3.2f)
        {
            p.Rect(new Rect2(x, yTop - 0.18f, 1.1f, 0.36f), st.Lamp);
            p.Rect(new Rect2(x, yBot - 0.18f, 1.1f, 0.36f), st.Lamp);
        }

        if (d.Tram != null) Tram(p, d, st);
        GuideLines(p, d);
        if (d.HasCore) Core(p, st);
        foreach (var l in d.Lifts) Lift(p, l, st);
        if (!d.IsSub) foreach (var x in d.Hatches) Hatch(p, new Vector2(x, HatchY(d)));
        // thresholds where doors meet the corridor
        foreach (var r in d.Rooms.Where(r => r.DoorTo == "spine"))
        {
            var t = r.DoorHorizontal
                ? new Rect2(r.DoorPos.X - r.DoorWidth / 2, r.DoorPos.Y - (r.DoorSide == WallSide.Starboard ? -0.1f : 1.1f), r.DoorWidth, 1f)
                : new Rect2(r.DoorPos.X - (r.DoorSide == WallSide.Stern ? 1.1f : -0.1f), r.DoorPos.Y - r.DoorWidth / 2, 1f, r.DoorWidth);
            p.Rect(t, st.Seam);
            p.Frame(t, st.WallTrim, 0.08f);
        }
        if (d.Id == "keel")
            p.Text(new Vector2(d.SpineX0 + 6, 0), "KEEL", 16, new Color(st.Accent, 0.4f));
    }

    public static float HatchY(DeckPlan d) => d.SpineBottom - 1.7f;

    public static void Hazard(Pen p, Rect2 r)
    {
        p.Rect(r, new Color("1b1a18"));
        bool horiz = r.Size.X >= r.Size.Y;
        float len = horiz ? r.Size.X : r.Size.Y, th = horiz ? r.Size.Y : r.Size.X;
        for (float s = 0; s < len; s += th * 2)
        {
            float a = s, b = Mathf.Min(len, s + th);
            if (horiz) p.Poly(new[] { new Vector2(r.Position.X + a, r.End.Y), new Vector2(r.Position.X + a + th * 0.8f, r.Position.Y), new Vector2(r.Position.X + b + th * 0.8f, r.Position.Y), new Vector2(r.Position.X + b, r.End.Y) }.Select(v => new Vector2(Mathf.Min(v.X, r.End.X), v.Y)).ToArray(), new Color("d9a03a"));
            else p.Rect(new Rect2(r.Position.X, r.Position.Y + a, th, b - a), new Color("d9a03a"));
        }
    }

    private void Tram(Pen p, DeckPlan d, DeckStyle st)
    {
        var t = d.Tram!;
        float x1 = Mathf.Min(t.X1, d.SpineX1);
        var lane = new Rect2(t.X0, t.LaneY0, x1 - t.X0, t.LaneY1 - t.LaneY0);
        p.Rect(lane, new Color("23292a"));
        for (float x = t.X0; x < x1; x += 1.6f) p.Rect(new Rect2(x, t.LaneY0 + 0.6f, 0.5f, lane.Size.Y - 1.2f), new Color("3a3f40"));
        p.Line(new Vector2(t.X0, t.LaneY + 1.2f), new Vector2(x1, t.LaneY + 1.2f), new Color("8a9496"), 0.22f);
        p.Line(new Vector2(t.X0, t.LaneY - 1.2f), new Vector2(x1, t.LaneY - 1.2f), new Color("8a9496"), 0.22f);
        p.Line(new Vector2(t.X0, t.LaneY1), new Vector2(x1, t.LaneY1), d.Accent, 0.25f);
        foreach (var s in t.Stations.Where(s => s.X <= d.SpineX1))
        {
            var plat = new Rect2(s.X - 5, t.LaneY1, 10, 1.4f);
            p.Rect(plat, new Color(d.Accent, 0.35f));
            p.Frame(plat, d.Accent, 0.12f);
            p.Rect(new Rect2(s.X - 1.6f, t.LaneY0 - 0.2f, 3.2f, 0.6f), d.Accent);
        }
    }

    /// <summary>Coloured floor lines toward key areas, with chevrons pointing the way.</summary>
    private void GuideLines(Pen p, DeckPlan d)
    {
        var lines = new List<(string Room, Color Col)>();
        switch (d.Number)
        {
            case 1: lines.Add(("bridge", G.Bronze)); lines.Add(("map", new Color("7fd0a0"))); break;
            case 2: lines.Add(("medical", new Color("e8e2d6"))); lines.Add(("commons", G.Bronze)); break;
            case 3: lines.Add(("grove", G.ColdGreen)); lines.Add(("wing", new Color("5fc4b8"))); break;
            case 4: lines.Add(("hangar-stbd", new Color("e08a3a"))); lines.Add(("reactor", new Color("8fc8ff"))); break;
        }
        float y = d.SpineBottom - 3.4f;
        int k = 0;
        foreach (var (id, col) in lines)
        {
            var r = d.Room(id);
            if (r == null) continue;
            float lane = y - k * 0.7f;
            float tx = r.DoorPos.X;
            float from = tx > (d.SpineX0 + d.SpineX1) / 2 ? d.SpineX0 + 2 : d.SpineX1 - 2;
            p.Line(new Vector2(from, lane), new Vector2(tx, lane), new Color(col, 0.55f), 0.2f);
            float dir = Mathf.Sign(tx - from);
            for (float x = from + dir * 6; dir * (tx - x) > 2; x += dir * 12)
                p.PolyLine(new[] { new Vector2(x - dir * 0.5f, lane - 0.5f), new Vector2(x + dir * 0.2f, lane), new Vector2(x - dir * 0.5f, lane + 0.5f) }, new Color(col, 0.8f), 0.16f, false);
            if (r.DoorTo == "spine" && r.DoorHorizontal)
                p.Line(new Vector2(tx, lane), new Vector2(tx, r.DoorPos.Y), new Color(col, 0.55f), 0.2f);
            k++;
        }
    }

    private void Core(Pen p, DeckStyle st)
    {
        var plan = _v.Plan;
        var c = plan.Core;
        float R = plan.CoreRadius, col = ArkNav.CoreColumn(plan);
        // gangway from the corridor
        var bridge = new Rect2(c.X - 1.8f, _v.Deck.SpineBottom - 0.5f, 3.6f, c.Y - R - _v.Deck.SpineBottom + 1.5f);
        p.Rect(bridge, st.CorridorAlt);
        p.Frame(bridge, st.WallTrim, 0.1f);
        p.Circle(c, R + 0.8f, st.Wall);
        p.Ring(c, R + 0.5f, new Color("4f7471"), 0.25f, 64);
        p.Circle(c, R - 0.3f, st.CorridorAlt.Darkened(0.2f));
        for (int i = 0; i < 24; i++)
        {
            float a = i * Mathf.Tau / 24;
            p.Line(c + Vector2.FromAngle(a) * (col + 0.3f), c + Vector2.FromAngle(a) * (R - 0.4f), new Color(st.Seam, 0.9f), 0.06f);
        }
        p.Ring(c, R - 0.3f, new Color("8a9496"), 0.18f, 64); // rail
        p.Circle(c, col + 0.6f, new Color("1c2422"));
        p.Circle(c, col, new Color("12201e"));
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.Tau / 12;
            p.Rect(new Rect2(c + Vector2.FromAngle(a) * (col - 1.2f) - new Vector2(0.5f, 0.5f), new Vector2(1, 1)), new Color("2c4a44"));
        }
        p.Ring(c, col * 0.55f, new Color("5fe0b0"), 0.25f);
        p.Circle(c, col * 0.4f, new Color("7fe0c8", 0.5f));
    }

    private void Lift(Pen p, LiftPlan l, DeckStyle st)
    {
        float s = _v.Plan.LiftSize;
        var r = new Rect2(l.X - s / 2, -s / 2, s, s);
        p.Rect(r.Grow(0.25f), new Color("15130f"));
        p.Poly(Pen.Bevel(r, 1.2f), new Color("3a332b"));
        p.Poly(Pen.Bevel(r.Grow(-0.9f), 0.8f), new Color("1f1c19"));
        p.Poly(Pen.Bevel(r.Grow(-1.7f), 0.6f), new Color("2a2622"));
        // cross plates and the corner lamps
        p.Line(r.GetCenter() - new Vector2(s / 2 - 2, 0), r.GetCenter() + new Vector2(s / 2 - 2, 0), new Color("15130f"), 0.15f);
        p.Line(r.GetCenter() - new Vector2(0, s / 2 - 2), r.GetCenter() + new Vector2(0, s / 2 - 2), new Color("15130f"), 0.15f);
        foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
            p.Rect(new Rect2(r.GetCenter() + corner * (s / 2 - 1.1f) - new Vector2(0.35f, 0.35f), new Vector2(0.7f, 0.7f)), st.Lamp);
        p.Ring(r.GetCenter(), 1.6f, G.Bronze, 0.2f);
        p.Poly(new[] { r.GetCenter() + new Vector2(0, -1.1f), r.GetCenter() + new Vector2(0.8f, 0), r.GetCenter() + new Vector2(-0.8f, 0) }, new Color(G.Bronze, 0.8f));
        p.Poly(new[] { r.GetCenter() + new Vector2(0, 1.1f), r.GetCenter() + new Vector2(0.8f, 0.15f), r.GetCenter() + new Vector2(-0.8f, 0.15f) }, new Color(G.Bronze, 0.5f));
    }

    private static void Hatch(Pen p, Vector2 c)
    {
        var r = new Rect2(c - new Vector2(1.3f, 1.3f), new Vector2(2.6f, 2.6f));
        Hazard(p, r.Grow(0.3f));
        p.Rect(r, new Color("24221f"));
        p.Frame(r, new Color("6a6258"), 0.1f);
        p.Line(r.Position + new Vector2(0.4f, 0.4f), r.End - new Vector2(0.4f, 0.4f), new Color("6a6258"), 0.12f);
        p.Circle(c + new Vector2(0.7f, -0.7f), 0.25f, new Color("d9a03a"));
    }
}

// ====================================================================== rooms

public partial class RoomView : Node2D
{
    private readonly DeckView _v;
    private readonly RoomPlan _r;
    public RoomView(DeckView v, RoomPlan r) { _v = v; _r = r; }
    public RoomView() { _v = null!; _r = null!; }

    public override void _Ready() => AddChild(new RoomGlow(_v, _r) { Material = ArkUtil.Additive, Name = "Glow" });

    public override void _Draw()
    {
        var p = new Pen(this);
        var st = _v.Style;
        var r = _r;
        if (r.Round) { RoundRoom(p, st); return; }
        var floor = FloorFor(r, st);
        // walls (thick, bevelled), floor, tile seams
        p.Poly(Pen.Bevel(r.Rect.Grow(0.15f), 2.0f), new Color("15130f"));
        p.Poly(Pen.Bevel(r.Rect, 1.9f), st.Wall);
        var inner = r.Inner;
        p.Poly(Pen.Bevel(inner, 1.3f), floor.Base);
        Tiles(p, inner, floor);
        if (r.Id == "grove") Grove(p, false);
        if (r.Id == "canopy") Canopy(p);
        // inner wall trim
        p.PolyLine(Pen.Bevel(inner.Grow(-0.2f), 1.15f), new Color(st.WallTrim, r.IsFiller ? 0.5f : 0.9f), 0.12f);
        p.PolyLine(Pen.Bevel(r.Rect.Grow(-0.35f), 1.6f), new Color(st.HullLight, 0.35f), 0.08f);
        // wall struts (the concept's ribbed frames)
        Struts(p, st);
        // hull window in the outer wall
        if (r.HullWindow && r.WindowSide != WallSide.Bow) WallWindow(p);
        if (r.HullWindow && r.WindowSide == WallSide.Bow && r.Id != "grove" && r.Id != "canopy")
        {
            var w = new Rect2(r.Rect.End.X - 1.05f, r.Rect.Position.Y + 3, 1.1f, r.Rect.Size.Y - 6);
            p.Rect(w, new Color("0b1626"));
            p.Frame(w, new Color("6f8fb0"), 0.12f);
        }
        // door opening through the wall
        Door(p, st, floor.Base);
        // furniture
        foreach (var prop in r.Props) ArkPropArt.Draw(p, prop, st, r);
        if (r.IsLocked) p.Rect(new Rect2(inner.Position, new Vector2(inner.Size.X, 0.3f)), new Color(G.Danger, 0.0f));
    }

    public sealed record FloorLook(Color Base, Color Alt, Color Seam, float Tile, bool Lab);

    public static FloorLook FloorFor(RoomPlan r, DeckStyle st)
    {
        var d = r.Deck.Number;
        if (r.IsFiller) return new FloorLook(st.Floor.Darkened(0.28f), st.FloorAlt.Darkened(0.3f), st.Seam.Darkened(0.2f), 2.4f, false);
        switch (r.Id)
        {
            case "commons": case "quarters": case "office": case "chapel": case "officers":
                return new FloorLook(new Color("7d6650"), new Color("876f57"), new Color("5a4838"), 2.0f, false);
            case "medical":
                return new FloorLook(new Color("a8aba7"), new Color("b4b7b2"), new Color("82867f"), 2.4f, true);
            case "grove":
                return new FloorLook(new Color("2a2620"), new Color("2a2620"), new Color("2a2620"), 50, false);
            case "canopy":
                return new FloorLook(new Color("141a17"), new Color("141a17"), new Color("141a17"), 50, false);
            case "biovault": case "cold":
                return new FloorLook(new Color("8a989e"), new Color("98a6ab"), new Color("6c7a80"), 2.4f, true);
            case "brain": case "xeno":
                return new FloorLook(new Color("50585a"), new Color("5a6264"), new Color("3c4446"), 2.4f, true);
            case "vault":
                return new FloorLook(new Color("3a3d40"), new Color("424549"), new Color("2a2c2e"), 3.4f, false);
        }
        if (d == 3) return new FloorLook(st.Floor, st.FloorAlt, st.Seam, 2.4f, true);
        if (d == 2 && r.Id.StartsWith("view")) return new FloorLook(new Color("5e4f40"), new Color("68584a"), new Color("44382d"), 2.0f, false);
        return new FloorLook(st.Floor, st.FloorAlt, st.Seam, 3f, false);
    }

    private void Tiles(Pen p, Rect2 inner, FloorLook f)
    {
        if (f.Tile > 20) return;
        int i = 0;
        for (float x = inner.Position.X + 0.6f; x < inner.End.X - 0.6f; x += f.Tile)
        {
            int j = 0;
            for (float y = inner.Position.Y + 0.6f; y < inner.End.Y - 0.6f; y += f.Tile, j++)
                if (((i + j) & 1) == 0)
                {
                    var t = new Rect2(x, y, Mathf.Min(f.Tile, inner.End.X - 0.6f - x), Mathf.Min(f.Tile, inner.End.Y - 0.6f - y));
                    p.Rect(t, f.Alt);
                }
            i++;
        }
        for (float x = inner.Position.X + 0.6f; x < inner.End.X - 0.6f; x += f.Tile)
            p.Hair(new Vector2(x, inner.Position.Y + 0.6f), new Vector2(x, inner.End.Y - 0.6f), f.Seam, 1);
        for (float y = inner.Position.Y + 0.6f; y < inner.End.Y - 0.6f; y += f.Tile)
            p.Hair(new Vector2(inner.Position.X + 0.6f, y), new Vector2(inner.End.X - 0.6f, y), f.Seam, 1);
        if (f.Lab)
            p.PolyLine(Pen.Bevel(inner.Grow(-1.1f), 0.8f), new Color(_v.Deck.Number == 3 ? new Color("5fc4b8") : new Color("7c8a8a"), 0.35f), 0.12f);
    }

    private void Struts(Pen p, DeckStyle st)
    {
        var rc = _r.Rect;
        float step = 7.5f;
        for (float x = rc.Position.X + step; x < rc.End.X - 2; x += step)
        {
            if (Mathf.Abs(x - _r.DoorPos.X) < _r.DoorWidth / 2 + 1 && _r.DoorHorizontal) continue;
            p.Rect(new Rect2(x - 0.3f, rc.Position.Y + 0.1f, 0.6f, 0.95f), st.HullLight.Darkened(0.2f));
            p.Rect(new Rect2(x - 0.3f, rc.End.Y - 1.05f, 0.6f, 0.95f), st.HullLight.Darkened(0.2f));
        }
        for (float y = rc.Position.Y + step; y < rc.End.Y - 2; y += step)
        {
            if (Mathf.Abs(y - _r.DoorPos.Y) < _r.DoorWidth / 2 + 1 && !_r.DoorHorizontal) continue;
            p.Rect(new Rect2(rc.Position.X + 0.1f, y - 0.3f, 0.95f, 0.6f), st.HullLight.Darkened(0.2f));
            p.Rect(new Rect2(rc.End.X - 1.05f, y - 0.3f, 0.95f, 0.6f), st.HullLight.Darkened(0.2f));
        }
        // amber wall lamps on the long walls (drawn as small bars; their pools are in RoomGlow)
        foreach (var lamp in RoomGlow.Lamps(_r))
            p.Rect(new Rect2(lamp.Pos - lamp.Half, lamp.Half * 2), st.Lamp);
    }

    private void WallWindow(Pen p)
    {
        var rc = _r.Rect;
        Rect2 w = _r.WindowSide switch
        {
            WallSide.Port => new Rect2(rc.Position.X + 3, rc.Position.Y - 0.05f, rc.Size.X - 6, 1.1f),
            WallSide.Starboard => new Rect2(rc.Position.X + 3, rc.End.Y - 1.05f, rc.Size.X - 6, 1.1f),
            _ => new Rect2(rc.Position.X - 0.05f, rc.Position.Y + 3, 1.1f, rc.Size.Y - 6),
        };
        p.Rect(w, new Color("0e1c2e"));
        p.Frame(w, new Color("6f8fb0"), 0.1f);
        for (float x = w.Position.X + 4; x < w.End.X - 1; x += 5) p.Rect(new Rect2(x, w.Position.Y, 0.3f, w.Size.Y), new Color("2b3440"));
    }

    private void Door(Pen p, DeckStyle st, Color floor)
    {
        var r = _r;
        float half = r.DoorWidth / 2;
        Rect2 gap = r.DoorHorizontal
            ? new Rect2(r.DoorPos.X - half, r.DoorPos.Y - 1.1f, half * 2, 2.2f)
            : new Rect2(r.DoorPos.X - 1.1f, r.DoorPos.Y - half, 2.2f, half * 2);
        p.Rect(gap, floor.Darkened(0.35f));
        // door frame posts
        var c = r.IsLocked ? new Color("8a3a30") : st.WallTrim;
        if (r.DoorHorizontal)
        {
            p.Rect(new Rect2(gap.Position.X - 0.6f, gap.Position.Y - 0.1f, 0.6f, gap.Size.Y + 0.2f), c);
            p.Rect(new Rect2(gap.End.X, gap.Position.Y - 0.1f, 0.6f, gap.Size.Y + 0.2f), c);
        }
        else
        {
            p.Rect(new Rect2(gap.Position.X - 0.1f, gap.Position.Y - 0.6f, gap.Size.X + 0.2f, 0.6f), c);
            p.Rect(new Rect2(gap.Position.X - 0.1f, gap.End.Y, gap.Size.X + 0.2f, 0.6f), c);
        }
    }

    // ------------------------------------------------------------------ the Great Grove (and its view from the canopy)

    public static readonly List<(Vector2 Pos, float R, int Seed)> GroveTrees = new();

    public static List<(Vector2 Pos, float R, int Seed)> TreesFor(RoomPlan grove)
    {
        var list = new List<(Vector2, float, int)>();
        var i = grove.Inner.Grow(-3);
        int n = 0, tries = 0;
        while (n < 26 && tries++ < 600)
        {
            var at = i.Position + new Vector2(ArkUtil.Hash(tries * 13 + 1) * i.Size.X, ArkUtil.Hash(tries * 13 + 2) * i.Size.Y);
            float rad = 3.2f + ArkUtil.Hash(tries * 13 + 3) * 2.6f;
            if (Mathf.Abs(at.Y - (-7)) < rad * 0.6f + 2) continue;       // tram tube
            if (at.X < i.Position.X + 8 && Mathf.Abs(at.Y) < 12) continue; // entrance
            if (Mathf.Abs(at.Y - 8) < 1.8f) continue;                      // main path
            if (list.Any(t => t.Item1.DistanceTo(at) < (t.Item2 + rad) * 0.82f)) continue;
            list.Add((at, rad, tries));
            n++;
        }
        return list;
    }

    private void Grove(Pen p, bool below)
    {
        var r = _r;
        var i = r.Inner;
        // soil beds and stones
        for (int k = 0; k < 40; k++)
        {
            var at = i.Position + new Vector2(ArkUtil.Hash(k * 5) * i.Size.X, ArkUtil.Hash(k * 5 + 1) * i.Size.Y);
            p.Circle(at, 2 + ArkUtil.Hash(k * 5 + 2) * 4, new Color("332d24", 0.8f));
        }
        for (int k = 0; k < 60; k++)
        {
            var at = i.Position + new Vector2(ArkUtil.Hash(k * 9 + 400) * i.Size.X, ArkUtil.Hash(k * 9 + 401) * i.Size.Y);
            p.Circle(at, 0.25f + ArkUtil.Hash(k) * 0.4f, new Color("5a564e"));
        }
        // winding paths
        var path = new Color("6e6a60");
        var mid = i.GetCenter();
        var loop = new List<Vector2>();
        for (int k = 0; k <= 24; k++)
        {
            float a = k * Mathf.Tau / 24;
            loop.Add(mid + new Vector2(Mathf.Cos(a) * i.Size.X * 0.33f, Mathf.Sin(a) * i.Size.Y * 0.36f + Mathf.Sin(a * 3) * 2));
        }
        p.PolyLine(loop.ToArray(), path, 1.5f, false);
        p.Line(new Vector2(i.Position.X, 8), new Vector2(i.End.X - 10, 8), path, 1.6f);
        p.Line(mid + new Vector2(0, -i.Size.Y * 0.36f), new Vector2(mid.X + 6, i.Position.Y + 2), path, 1.2f);
        p.Line(mid + new Vector2(-4, i.Size.Y * 0.36f), new Vector2(mid.X - 10, i.End.Y - 2), path, 1.2f);
        p.Line(new Vector2(i.Position.X, 0), new Vector2(i.Position.X + 8, 8), path, 1.6f);
        // hologram trees: cold green light, branching
        foreach (var (pos, rad, seed) in TreesFor(r.Deck.Number == 3 ? r : r))
            HoloTree(p, pos, rad * (below ? 0.85f : 1f), seed, below ? 0.6f : 1f);
        if (below) return;
        // the glass dome ribs over the bow, and the tram's glass tube
        var c = new Vector2(i.Position.X, 0);
        for (int k = 1; k <= 4; k++) p.Arc(c, i.Size.X * k / 4.2f, -1.25f, 1.25f, new Color("7fd0c8", 0.12f), 0.12f, 40);
        for (int k = -4; k <= 4; k++)
            p.Line(c, c + Vector2.FromAngle(k * 0.28f) * i.Size.X * 1.05f, new Color("7fd0c8", 0.08f), 0.1f);
        var tube = new Rect2(i.Position.X - 1, r.Deck.Tram?.LaneY0 ?? -10, i.Size.X - 2, 6);
        if (r.Deck.Tram != null)
        {
            p.Rect(tube, new Color("9fe8e0", 0.12f));
            p.Line(tube.Position, new Vector2(tube.End.X, tube.Position.Y), new Color("bff0ea", 0.55f), 0.18f);
            p.Line(new Vector2(tube.Position.X, tube.End.Y), tube.End, new Color("bff0ea", 0.55f), 0.18f);
            for (float x = tube.Position.X + 3; x < tube.End.X; x += 6) p.Line(new Vector2(x, tube.Position.Y), new Vector2(x, tube.End.Y), new Color("bff0ea", 0.25f), 0.12f);
            p.Line(new Vector2(tube.Position.X, tube.GetCenter().Y + 1.2f), new Vector2(tube.End.X, tube.GetCenter().Y + 1.2f), new Color("8a9496", 0.7f), 0.18f);
            p.Line(new Vector2(tube.Position.X, tube.GetCenter().Y - 1.2f), new Vector2(tube.End.X, tube.GetCenter().Y - 1.2f), new Color("8a9496", 0.7f), 0.18f);
            foreach (var s in r.Deck.Tram.Stations.Where(s => r.Rect.HasPoint(new Vector2(s.X, 0))))
            {
                var plat = new Rect2(s.X - 5, tube.End.Y, 8, 1.6f);
                p.Rect(plat, new Color(r.Deck.Accent, 0.4f));
                p.Frame(plat, r.Deck.Accent, 0.12f);
            }
        }
    }

    public static void HoloTree(Pen p, Vector2 pos, float rad, int seed, float alpha)
    {
        var cold = G.ColdGreen;
        p.Circle(pos + new Vector2(0.6f, 0.8f), rad * 0.95f, new Color(0, 0, 0, 0.25f * alpha));
        for (int k = 0; k < 7; k++)
        {
            float a = k * Mathf.Tau / 7 + ArkUtil.Hash(seed + k) * 0.6f;
            var c = pos + Vector2.FromAngle(a) * rad * 0.48f;
            p.Circle(c, rad * (0.42f + ArkUtil.Hash(seed * 3 + k) * 0.16f), new Color(cold.Darkened(0.35f), 0.30f * alpha));
        }
        p.Circle(pos, rad * 0.55f, new Color(cold, 0.18f * alpha));
        // branches from the trunk
        for (int k = 0; k < 6; k++)
        {
            float a = k * Mathf.Tau / 6 + ArkUtil.Hash(seed + 30 + k);
            var e = pos + Vector2.FromAngle(a) * rad * 0.8f;
            var m = pos + Vector2.FromAngle(a + 0.3f) * rad * 0.4f;
            p.Line(pos, m, new Color(cold.Lightened(0.4f), 0.7f * alpha), 0.14f);
            p.Line(m, e, new Color(cold.Lightened(0.3f), 0.5f * alpha), 0.1f);
            p.Line(m, m + Vector2.FromAngle(a - 0.6f) * rad * 0.35f, new Color(cold, 0.45f * alpha), 0.08f);
        }
        p.Circle(pos, rad * 0.12f, new Color(cold.Lightened(0.6f), 0.9f * alpha));
    }

    private void Canopy(Pen p)
    {
        // the Grove seen from above, through the open floor; then the catwalks
        var r = _r;
        var i = r.Inner;
        p.Rect(i, new Color("1d1a16"));
        Grove(p, true);
        p.Rect(i, new Color(0.02f, 0.03f, 0.04f, 0.35f));
        float cw = 4f;
        var grate = new Color("3b3a37");
        var walks = new[]
        {
            new Rect2(i.Position.X, i.Position.Y, i.Size.X, cw), new Rect2(i.Position.X, i.End.Y - cw, i.Size.X, cw),
            new Rect2(i.Position.X, i.Position.Y, cw, i.Size.Y), new Rect2(i.End.X - cw - 6, i.Position.Y, cw, i.Size.Y),
            new Rect2(i.Position.X, r.DoorPos.Y - cw / 2, i.Size.X, cw), new Rect2(i.GetCenter().X - cw / 2, i.Position.Y, cw, i.Size.Y),
        };
        foreach (var w in walks) p.Rect(w, grate);
        foreach (var w in walks)
        {
            bool h = w.Size.X > w.Size.Y;
            float len = h ? w.Size.X : w.Size.Y;
            for (float s = 0.6f; s < len; s += 0.9f)
                if (h) p.Hair(new Vector2(w.Position.X + s, w.Position.Y + 0.3f), new Vector2(w.Position.X + s, w.End.Y - 0.3f), new Color("2a2927"), 1);
                else p.Hair(new Vector2(w.Position.X + 0.3f, w.Position.Y + s), new Vector2(w.End.X - 0.3f, w.Position.Y + s), new Color("2a2927"), 1);
        }
        foreach (var w in walks) p.Frame(w, new Color("8a8478"), 0.14f);
        // bow-end seating at the windows
        p.Rect(new Rect2(i.End.X - 6, i.Position.Y, 6, i.Size.Y), new Color("4a4038"));
        for (int k = 0; k < 4; k++) p.Rect(new Rect2(i.End.X - 4.2f, i.Position.Y + 8 + k * (i.Size.Y - 16) / 3f - 2, 2.4f, 4), new Color("7d6650"));
    }

    private void RoundRoom(Pen p, DeckStyle st)
    {
        var r = _r;
        float R = r.Rect.Size.X / 2;
        p.Circle(r.Center, R - 1.8f, new Color("2e2a26"));
        for (int k = 1; k < 5; k++) p.Ring(r.Center, (R - 2) * k / 5f, new Color(st.Seam, 0.9f), 0.06f, 48);
        for (int k = 0; k < 16; k++)
            p.Line(r.Center + Vector2.FromAngle(k * Mathf.Tau / 16) * 2, r.Center + Vector2.FromAngle(k * Mathf.Tau / 16) * (R - 2), new Color(st.Seam, 0.7f), 0.05f);
        p.Ring(r.Center, R - 1.8f, new Color("8a8478"), 0.2f, 64);
        foreach (var prop in r.Props) ArkPropArt.Draw(p, prop, st, r);
    }
}

/// <summary>Additive light for one room: wall-lamp pools, a soft overall wash and glowing furniture.</summary>
public partial class RoomGlow : Node2D
{
    private readonly DeckView _v;
    private readonly RoomPlan _r;
    public RoomGlow(DeckView v, RoomPlan r) { _v = v; _r = r; }
    public RoomGlow() { _v = null!; _r = null!; }

    public readonly record struct Lamp(Vector2 Pos, Vector2 Half, Vector2 Inward);

    public static IEnumerable<Lamp> Lamps(RoomPlan r)
    {
        if (r.Round || r.Id is "grove" or "canopy") yield break;
        var rc = r.Rect;
        float step = 7.5f;
        for (float x = rc.Position.X + step / 2 + 1; x < rc.End.X - 2; x += step)
        {
            if (!(r.DoorHorizontal && Mathf.Abs(x - r.DoorPos.X) < r.DoorWidth / 2 + 1.5f && r.DoorSide == WallSide.Port) && !(r.HullWindow && r.WindowSide == WallSide.Port))
                yield return new Lamp(new Vector2(x, rc.Position.Y + 1.15f), new Vector2(0.6f, 0.15f), new Vector2(0, 1));
            if (!(r.DoorHorizontal && Mathf.Abs(x - r.DoorPos.X) < r.DoorWidth / 2 + 1.5f && r.DoorSide == WallSide.Starboard) && !(r.HullWindow && r.WindowSide == WallSide.Starboard))
                yield return new Lamp(new Vector2(x, rc.End.Y - 1.15f), new Vector2(0.6f, 0.15f), new Vector2(0, -1));
        }
    }

    public override void _Draw()
    {
        var p = new Pen(this);
        var st = _v.Style;
        var r = _r;
        float k = r.IsFiller ? 0.45f : 1f;
        if (!r.Round && r.Id != "canopy")
        {
            var wash = r.Id == "grove" ? new Color(G.ColdGreen, 0.10f) : new Color(st.RoomLight, (r.Deck.Number == 3 ? 0.07f : 0.09f) * k);
            p.GlowRect(r.Inner.Grow(2), wash);
        }
        foreach (var lamp in Lamps(r))
            p.Glow(lamp.Pos + lamp.Inward * 1.2f, 4.2f, new Color(st.Lamp, 0.22f * k));
        if (r.Id == "grove")
            foreach (var (pos, rad, _) in RoomView.TreesFor(r)) p.Glow(pos, rad * 1.7f, new Color(G.ColdGreen, 0.16f));
        if (r.Id == "canopy")
            foreach (var (pos, rad, _) in RoomView.TreesFor(r)) p.Glow(pos, rad * 1.3f, new Color(G.ColdGreen, 0.07f));
        foreach (var prop in r.Props) ArkPropArt.Glow(p, prop, st, r);
    }
}

/// <summary>Deck-wide additive light: corridor lamps, lift pads, engine plumes, the mind core.</summary>
public partial class DeckGlow : Node2D
{
    private readonly DeckView _v;
    public DeckGlow(DeckView v) { _v = v; }
    public DeckGlow() { _v = null!; }

    public override void _Draw()
    {
        var p = new Pen(this);
        var d = _v.Deck;
        var st = _v.Style;
        if (d.Id == "crown") return;
        var sp = d.Spine;
        float yTop = (d.Tram != null ? d.Tram.LaneY1 : -4f) + 0.6f, yBot = sp.End.Y - 0.6f;
        for (float x = sp.Position.X + 2; x < sp.End.X - 1; x += 3.2f)
        {
            p.Glow(new Vector2(x, yTop + 0.8f), 2.6f, new Color(st.Lamp, 0.20f));
            p.Glow(new Vector2(x, yBot - 0.8f), 2.6f, new Color(st.Lamp, 0.20f));
        }
        foreach (var l in d.Lifts) p.Glow(new Vector2(l.X, 0), 6.5f, new Color(st.Lamp, 0.22f));
        if (d.HasCore) p.Glow(_v.Plan.Core, _v.Plan.CoreRadius * 1.5f, new Color("5fe0b0", 0.18f));
        int engines = Math.Max(3, (int)(d.HalfWidth / 11));
        for (int i = 0; i < engines; i++)
        {
            float y = (i - (engines - 1) / 2f) * (d.HalfWidth * 1.7f / Math.Max(1, engines - 1));
            p.Glow(new Vector2(d.X0 - 17, y), 6, new Color(d.Number == 4 ? new Color("ff6a4a") : new Color("ffb860"), 0.3f));
        }
        for (float x = d.X0 + 2; x < d.X1 - 6; x += 9)
        {
            var c = (int)(x / 9) % 3 == 0 && d.Number == 4 ? st.RunLight : st.Lamp;
            p.Glow(new Vector2(x + 0.8f, -d.HalfWidth - 5.8f), 2.2f, new Color(c, 0.35f));
            p.Glow(new Vector2(x + 0.8f, d.HalfWidth + 5.8f), 2.2f, new Color(c, 0.35f));
        }
        if (d.Tram != null)
            foreach (var s in d.Tram.Stations) p.Glow(new Vector2(s.X, d.Tram.LaneY1), 4, new Color(d.Accent, 0.22f));
    }
}

/// <summary>Room-name plaques by each door, lift and hatch labels, and the deck name painted on the floor.</summary>
public partial class SignView : Node2D
{
    private readonly DeckView _v;
    public SignView(DeckView v) { _v = v; }
    public SignView() { _v = null!; }

    public override void _Draw()
    {
        var p = new Pen(this);
        var d = _v.Deck;
        var font = ThemeDB.FallbackFont;
        var placed = new System.Collections.Generic.List<Rect2>();
        foreach (var r in d.Rooms.OrderBy(r => r.IsFiller ? 1 : 0))
        {
            if (r.Round) continue;
            var col = r.IsLocked ? G.Danger : r.IsFiller ? new Color(G.TextDim, 0.8f) : d.Accent.Lightened(0.15f);
            string name = r.Name.ToUpperInvariant();
            int size = 12;
            float w = font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X / Pen.U + 1.2f;
            Vector2 at;
            if (r.DoorTo == "spine" && r.DoorHorizontal)
            {
                float sideY = r.DoorSide == WallSide.Starboard ? r.DoorPos.Y + 1.2f : r.DoorPos.Y - 1.2f;
                at = new Vector2(r.DoorPos.X + r.DoorWidth / 2 + 1 + w / 2, sideY);
                if (at.X + w / 2 > d.SpineX1 - 1 || placed.Any(b => b.Intersects(new Rect2(at.X - w / 2, at.Y - 0.75f, w, 1.5f))))
                    at.X = r.DoorPos.X - r.DoorWidth / 2 - 1 - w / 2;
                if (placed.Any(b => b.Intersects(new Rect2(at.X - w / 2, at.Y - 0.75f, w, 1.5f))))
                    at = new Vector2(r.DoorPos.X, sideY + (r.DoorSide == WallSide.Starboard ? 1.7f : -1.7f));
            }
            else
            {
                // inside the room, just past the door
                at = r.DoorPos + r.DoorInward * 2.6f + (r.DoorHorizontal ? new Vector2(r.DoorWidth / 2 + w / 2 + 0.5f, 0) : new Vector2(0, -r.DoorWidth / 2 - 1.2f));
                if (r.Id is "grove" or "canopy" or "drydock" or "bridge" or "reactor") at = r.DoorPos + r.DoorInward * (w / 2 + 2) + new Vector2(0, r.DoorWidth / 2 + 1.6f);
            }
            var box = new Rect2(at.X - w / 2, at.Y - 0.75f, w, 1.5f);
            placed.Add(box);
            p.Rect(box, new Color("0d0f12", 0.85f));
            p.Frame(box, new Color(col, 0.6f), 0.07f);
            p.Text(at, name, size, col);
            if (r.IsLocked && r.LockedUntil != null)
                p.Text(at + new Vector2(0, 1.5f), "LOCKED", 10, G.Danger);
        }
        if (d.Id == "crown") return;
        foreach (var l in d.Lifts)
        {
            p.Text(new Vector2(l.X, -_v.Plan.LiftSize / 2 - 0.9f + (d.Tram != null ? -0.2f : 0)), l.Name.ToUpperInvariant(), 11, new Color(G.Bronze, 0.9f));
            p.Text(new Vector2(l.X, _v.Plan.LiftSize / 2 + 0.9f), d.IsSub ? d.Name.ToUpperInvariant() : $"DECK {d.Number} · {d.Name.ToUpperInvariant()}", 10, new Color(d.Accent, 0.75f));
        }
        if (!d.IsSub)
            foreach (var x in d.Hatches) p.Text(new Vector2(x - 3.8f, SpineView.HatchY(d)), "CRAWLWAY", 9, new Color("d9a03a", 0.8f));
        if (d.Tram != null)
            foreach (var s in d.Tram.Stations)
            {
                var at = new Vector2(s.X + 9, d.Tram.LaneY);
                p.Rect(new Rect2(at.X - 4.6f, at.Y - 0.8f, 9.2f, 1.6f), new Color("0d0f12", 0.9f));
                p.Frame(new Rect2(at.X - 4.6f, at.Y - 0.8f, 9.2f, 1.6f), d.Accent, 0.08f);
                p.Text(at, "TRAM · " + s.Name.ToUpperInvariant(), 11, d.Accent);
            }
        if (d.HasCore) p.Text(_v.Plan.Core + new Vector2(0, _v.Plan.CoreRadius + 1.6f), "MIND CORE", 11, new Color("7fe0c8"));
    }
}
