using System;
using Ascension.Game.Ark.Layout;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>Furniture seen from above, drawn in units. Draw is the base pass, Glow the additive light pass.</summary>
public static class ArkPropArt
{
    private static readonly Color Ink = new("15130f");
    private static readonly Color MetalDark = new("2a2a29");
    private static readonly Color Metal = new("4a4844");
    private static readonly Color MetalLight = new("6e6a63");
    private static readonly Color ScreenBg = new("0a1314");
    private static readonly Color Amber = new("ffb45c");
    private static readonly Color Leaf = new("4e6e5c");  // muted: warm green is only for real life in the Grove
    private static readonly Color Yellow = new("d9a03a");
    private static readonly Color Teal = new("5fc4b8");
    private static readonly Color Blue = new("8fc8ff");

    private static Color ScreenCol(RoomPlan r) => r.Deck.Number switch
    {
        3 => Teal,
        4 => new Color("7fd0a0"),
        2 => new Color("9ad4e8"),
        _ => r.Id is "map" or "fleet" or "engineering" ? new Color("7fd0a0") : Amber,
    };

    private static Color Body(RoomPlan r) => r.Deck.Number == 3 || r.Id == "medical" ? new Color("b9c0c2") : r.Deck.Number == 2 ? new Color("6a5a4a") : Metal;

    public static void Draw(Pen p, Prop pr, DeckStyle st, RoomPlan room)
    {
        var R = pr.R;
        var c = pr.C;
        switch (pr.Kind)
        {
            case PropKind.Console: Console(p, pr, room, true); break;
            case PropKind.Desk: Console(p, pr, room, false); break;
            case PropKind.Chair: Chair(p, c, R.Size.X / 2, pr.Rot, room); break;
            case PropKind.CommandChair:
                p.Circle(c, R.Size.X / 2, Ink);
                p.Circle(c, R.Size.X / 2 - 0.3f, new Color("4a3a2a"));
                p.Arc(c, R.Size.X / 2 - 0.4f, pr.Rot + 1.2f, pr.Rot + 5.1f, G.Bronze, 0.5f);
                p.Rect(new Rect2(c + Vector2.FromAngle(pr.Rot) * 1.6f - new Vector2(0.4f, 1.4f), new Vector2(0.8f, 2.8f)), MetalDark);
                break;
            case PropKind.HoloTable:
            {
                float rad = R.Size.X / 2;
                p.Circle(c + new Vector2(0.4f, 0.5f), rad, new Color(0, 0, 0, 0.35f));
                p.Circle(c, rad, Ink);
                p.Circle(c, rad - 0.3f, MetalDark);
                p.Circle(c, rad - 1.1f, new Color("0b1a14"));
                var g = room.Id == "lab-mind" ? new Color("b8a0ff") : new Color("5fe0a0");
                for (int k = 1; k <= 4; k++) p.Ring(c, (rad - 1.1f) * k / 4.4f, new Color(g, 0.55f), 0.07f, 48);
                for (int k = 0; k < 8; k++) p.Line(c, c + Vector2.FromAngle(k * Mathf.Tau / 8) * (rad - 1.2f), new Color(g, 0.3f), 0.05f);
                for (int k = 0; k < 9; k++)
                {
                    var at = c + Vector2.FromAngle(ArkUtil.Hash(pr.Seed + k) * Mathf.Tau) * ArkUtil.Hash(pr.Seed + k + 50) * (rad - 2);
                    p.Circle(at, 0.18f, new Color(g, 0.9f));
                }
                p.Ring(c, rad - 0.7f, new Color(Amber, 0.6f), 0.12f, 48);
                break;
            }
            case PropKind.LongTable:
                p.Poly(Pen.Bevel(R.Grow(0.15f), R.Size.Y / 2.2f), Ink);
                p.Poly(Pen.Bevel(R, R.Size.Y / 2.3f), new Color("5a4030"));
                p.Poly(Pen.Bevel(R.Grow(-0.5f), R.Size.Y / 2.6f), new Color("6e4e38"));
                p.Rect(new Rect2(R.Position.X + 2, c.Y - 0.25f, R.Size.X - 4, 0.5f), Amber);
                break;
            case PropKind.RoundTable:
                p.Circle(c + new Vector2(0.2f, 0.3f), R.Size.X / 2, new Color(0, 0, 0, 0.3f));
                p.Circle(c, R.Size.X / 2, Ink);
                p.Circle(c, R.Size.X / 2 - 0.2f, room.Deck.Number == 2 ? new Color("8a7058") : MetalLight);
                p.Circle(c, R.Size.X / 4, room.Deck.Number == 2 ? new Color("9a7e64") : Metal);
                break;
            case PropKind.WallScreen:
                p.Rect(R.Grow(0.15f), Ink);
                p.Rect(R, ScreenBg);
                Squiggle(p, R.Grow(-0.2f), ScreenCol(room), pr.Seed, room);
                break;
            case PropKind.Pod: Pod(p, R, new Color("8fc8ff"), false); break;
            case PropKind.Cradle: Pod(p, R, new Color("bfe8ff"), true); break;
            case PropKind.Capsule: Capsule(p, R, room); break;
            case PropKind.Tank:
            {
                float rad = R.Size.X / 2;
                p.Circle(c + new Vector2(0.3f, 0.4f), rad, new Color(0, 0, 0, 0.35f));
                p.Circle(c, rad, Ink);
                p.Circle(c, rad - 0.15f, MetalLight);
                p.Circle(c, rad - 0.6f, new Color("163a3a"));
                p.Circle(c, rad - 0.8f, new Color("2a6a66", 0.9f));
                if (pr.Rot == 1) // xeno specimen: a strange plant in its tank
                {
                    for (int k = 0; k < 7; k++)
                        p.Line(c, c + Vector2.FromAngle(k * 0.9f + 0.3f) * (rad - 1.4f) * (0.6f + ArkUtil.Hash(k) * 0.4f), new Color("6fb0a0"), 0.25f);
                    p.Circle(c, 0.8f, new Color("a0d0c0"));
                }
                else p.Circle(c + new Vector2(-0.2f, 0.1f), rad * 0.3f, new Color("6fc0b0", 0.8f));
                p.Arc(c, rad - 0.9f, 3.6f, 4.8f, new Color(1, 1, 1, 0.5f), 0.15f);
                break;
            }
            case PropKind.SphereTank:
            {
                float rad = R.Size.X / 2;
                p.Circle(c + new Vector2(0.6f, 0.8f), rad, new Color(0, 0, 0, 0.4f));
                p.Circle(c, rad, Ink);
                p.Circle(c, rad - 0.2f, new Color("6a5e56"));
                p.Circle(c + new Vector2(-rad * 0.15f, -rad * 0.15f), rad * 0.75f, new Color("857870"));
                p.Circle(c + new Vector2(-rad * 0.3f, -rad * 0.3f), rad * 0.35f, new Color("a09288"));
                p.Line(c - new Vector2(rad - 0.3f, 0), c + new Vector2(rad - 0.3f, 0), new Color("8a2a22"), 0.4f);
                p.Line(c - new Vector2(0, rad - 0.3f), c + new Vector2(0, rad - 0.3f), new Color("8a2a22"), 0.4f);
                p.Circle(c, 1, MetalDark);
                break;
            }
            case PropKind.Crate:
                p.SetXf(c, pr.Rot);
                var cr = new Rect2(-R.Size / 2, R.Size);
                p.Rect(cr.Grow(0.12f), Ink);
                p.Rect(cr, new Color("5a4e3e"));
                p.Rect(cr.Grow(-0.3f), new Color("6a5c48"));
                p.Line(cr.Position, cr.End, new Color("4a3e30"), 0.2f);
                p.Line(new Vector2(cr.Position.X, cr.End.Y), new Vector2(cr.End.X, cr.Position.Y), new Color("4a3e30"), 0.2f);
                p.ResetXf();
                break;
            case PropKind.Container:
            {
                var cols = new[] { new Color("7a3a2a"), new Color("3e5568"), new Color("5a5e3a"), new Color("6a4a2a"), new Color("4a4a4e") };
                var col = cols[(int)(ArkUtil.Hash(pr.Seed) * cols.Length) % cols.Length];
                p.Rect(R.Grow(0.12f), Ink);
                p.Rect(R, col.Darkened(0.2f));
                for (float x = R.Position.X + 0.4f; x < R.End.X - 0.3f; x += 0.7f) p.Rect(new Rect2(x, R.Position.Y + 0.25f, 0.35f, R.Size.Y - 0.5f), col);
                p.Rect(new Rect2(R.End.X - 0.7f, R.Position.Y + 0.2f, 0.4f, R.Size.Y - 0.4f), MetalLight);
                break;
            }
            case PropKind.Shelf:
            case PropKind.Rack:
            {
                p.Rect(R.Grow(0.1f), Ink);
                p.Rect(R, MetalDark);
                bool h = R.Size.X > R.Size.Y;
                float len = h ? R.Size.X : R.Size.Y;
                for (float s = 0.3f; s < len - 0.4f; s += 0.75f)
                {
                    var col = new Color(ArkUtil.Hash(pr.Seed + (int)(s * 10)) > 0.5f ? "8a7a62" : "5a6a72");
                    if (h) p.Rect(new Rect2(R.Position.X + s, R.Position.Y + 0.2f, 0.55f, R.Size.Y - 0.4f), col);
                    else p.Rect(new Rect2(R.Position.X + 0.2f, R.Position.Y + s, R.Size.X - 0.4f, 0.55f), col);
                }
                break;
            }
            case PropKind.Lander: Lander(p, c, R.Size.Y, pr.Rot); break;
            case PropKind.ReactorDisc:
            {
                float rad = R.Size.X / 2;
                p.Circle(c, rad + 0.4f, Ink);
                p.Circle(c, rad, new Color("3a3633"));
                p.Ring(c, rad - 0.8f, new Color("8a2a22"), 0.5f, 64);
                for (int k = 0; k < 12; k++)
                {
                    float a = k * Mathf.Tau / 12;
                    p.Line(c + Vector2.FromAngle(a) * rad * 0.3f, c + Vector2.FromAngle(a) * (rad - 1.4f), new Color("5a5450"), 0.9f);
                    p.Line(c + Vector2.FromAngle(a) * rad * 0.3f, c + Vector2.FromAngle(a) * (rad - 1.4f), new Color("1c1a18"), 0.15f);
                }
                p.Circle(c, rad * 0.42f, new Color("1a2638"));
                p.Circle(c, rad * 0.32f, new Color("4a90d8"));
                p.Circle(c, rad * 0.2f, new Color("cfe8ff"));
                p.Circle(c, rad * 0.08f, new Color("3a3633"));
                break;
            }
            case PropKind.Pipe:
            {
                bool h = R.Size.X > R.Size.Y;
                float th = h ? R.Size.Y : R.Size.X;
                var col = room.Deck.Number == 4 ? new Color("7a3a2a") : MetalLight;
                p.Rect(R.Grow(0.08f), Ink);
                p.Rect(R, col);
                if (h) p.Rect(new Rect2(R.Position.X, R.Position.Y + th * 0.2f, R.Size.X, th * 0.25f), col.Lightened(0.2f));
                else p.Rect(new Rect2(R.Position.X + th * 0.2f, R.Position.Y, th * 0.25f, R.Size.Y), col.Lightened(0.2f));
                float len = h ? R.Size.X : R.Size.Y;
                for (float s = 2; s < len - 1; s += 5)
                    if (h) p.Rect(new Rect2(R.Position.X + s, R.Position.Y - 0.15f, 0.5f, th + 0.3f), MetalDark);
                    else p.Rect(new Rect2(R.Position.X - 0.15f, R.Position.Y + s, th + 0.3f, 0.5f), MetalDark);
                break;
            }
            case PropKind.Bench:
                p.Poly(Pen.Bevel(R.Grow(0.1f), 0.4f), Ink);
                p.Poly(Pen.Bevel(R, 0.4f), room.Deck.Number == 2 ? new Color("6a5040") : Metal);
                p.Poly(Pen.Bevel(R.Grow(-0.3f), 0.3f), room.Deck.Number == 2 ? new Color("8a6a50") : MetalLight);
                break;
            case PropKind.Plant: Plant(p, c, R.Size.X / 2, pr.Seed); break;
            case PropKind.Bed:
                p.Rect(R.Grow(0.15f), Ink);
                p.Rect(R, new Color("4a3a2c"));
                p.Rect(R.Grow(-0.4f), new Color("c8c0b0"));
                p.Rect(new Rect2(R.Position.X + 0.4f, R.Position.Y + 0.4f, R.Size.X * 0.55f, R.Size.Y - 0.8f), new Color("6a5a7a"));
                p.Rect(new Rect2(R.End.X - 2, R.Position.Y + 0.8f, 1.4f, R.Size.Y - 1.6f), new Color("e8e2d6"));
                break;
            case PropKind.Sofa:
                p.Poly(Pen.Bevel(R.Grow(0.15f), 0.6f), Ink);
                p.Poly(Pen.Bevel(R, 0.6f), new Color("6a3e2a"));
                p.Poly(Pen.Bevel(R.Grow(-0.6f), 0.4f), new Color("8a5a3e"));
                break;
            case PropKind.Rug:
                if (room.Round) { p.Circle(c, R.Size.X / 2, new Color("4a3424", 0.7f)); p.Ring(c, R.Size.X / 2 - 0.5f, new Color(G.Bronze, 0.35f), 0.1f); break; }
                p.Poly(Pen.Bevel(R, 0.8f), room.Deck.Number == 2 ? new Color("6a4a3a", 0.8f) : new Color("4a3424", 0.7f));
                p.PolyLine(Pen.Bevel(R.Grow(-0.5f), 0.6f), new Color(G.Bronze, 0.35f), 0.1f);
                break;
            case PropKind.Arm:
            {
                var a = c;
                var e = a + Vector2.FromAngle(pr.Rot) * R.Size.X * 0.6f;
                var h = e + Vector2.FromAngle(pr.Rot + 0.9f) * R.Size.X * 0.45f;
                p.Circle(a, 1.1f, Ink);
                p.Circle(a, 0.9f, MetalDark);
                p.Line(a, e, Ink, 0.9f);
                p.Line(a, e, Yellow, 0.6f);
                p.Line(e, h, Ink, 0.7f);
                p.Line(e, h, Yellow.Darkened(0.15f), 0.45f);
                p.Circle(e, 0.45f, MetalDark);
                p.Line(h, h + Vector2.FromAngle(pr.Rot + 0.4f) * 0.7f, MetalLight, 0.2f);
                p.Line(h, h + Vector2.FromAngle(pr.Rot + 1.4f) * 0.7f, MetalLight, 0.2f);
                break;
            }
            case PropKind.Hazard:
            {
                if (R.Size.X < 3 || R.Size.Y < 3) { SpineView.Hazard(p, R); break; }
                float t = 0.6f;
                SpineView.Hazard(p, new Rect2(R.Position.X, R.Position.Y, R.Size.X, t));
                SpineView.Hazard(p, new Rect2(R.Position.X, R.End.Y - t, R.Size.X, t));
                SpineView.Hazard(p, new Rect2(R.Position.X, R.Position.Y, t, R.Size.Y));
                SpineView.Hazard(p, new Rect2(R.End.X - t, R.Position.Y, t, R.Size.Y));
                break;
            }
            case PropKind.HelixRack:
            {
                p.Rect(R.Grow(0.15f), Ink);
                p.Rect(R, new Color("1c2426"));
                int cols = Math.Max(2, (int)(R.Size.X / 1.6f));
                for (int k = 0; k < cols; k++)
                {
                    float x = R.Position.X + 0.8f + k * (R.Size.X - 1.6f) / (cols - 1);
                    for (float y = R.Position.Y + 0.5f; y < R.End.Y - 0.5f; y += 0.25f)
                    {
                        float s = Mathf.Sin(y * 2.4f + k);
                        p.Circle(new Vector2(x + s * 0.45f, y), 0.08f, new Color(Teal, 0.9f));
                        p.Circle(new Vector2(x - s * 0.45f, y), 0.08f, new Color("2f7a74"));
                    }
                }
                break;
            }
            case PropKind.ShipFrame: ShipFrame(p, R, pr.Rot); break;
            case PropKind.Dish:
            {
                float rad = R.Size.X / 2;
                p.Circle(c + new Vector2(0.4f, 0.5f), rad, new Color(0, 0, 0, 0.35f));
                p.Circle(c, rad, Ink);
                p.Circle(c, rad - 0.2f, new Color("c8ccc8"));
                p.Circle(c, rad * 0.75f, new Color("dadcd8"));
                for (int k = 0; k < 3; k++) p.Line(c + Vector2.FromAngle(k * 2.09f) * rad * 0.9f, c, MetalDark, 0.18f);
                p.Circle(c, 0.6f, MetalDark);
                break;
            }
            case PropKind.RingDevice:
            {
                float rad = R.Size.X / 2;
                p.Ring(c, rad - 0.8f, Ink, 1.8f, 48);
                p.Ring(c, rad - 0.8f, new Color("8a8478"), 1.3f, 48);
                p.Ring(c, rad - 0.8f, new Color(Teal, 0.8f), 0.25f, 48);
                for (int k = 0; k < 4; k++) p.Rect(new Rect2(c + Vector2.FromAngle(k * Mathf.Pi / 2 + 0.785f) * rad - new Vector2(0.7f, 0.7f), new Vector2(1.4f, 1.4f)), Yellow);
                p.Circle(c, 1.2f, MetalDark);
                break;
            }
            case PropKind.Alcove:
            {
                p.Rect(R.Grow(0.12f), Ink);
                p.Rect(R, new Color("3a3029"));
                var inner = R.Grow(-0.45f);
                p.Rect(inner, new Color("1f1b17"));
                var back = c - Vector2.FromAngle(pr.Rot) * (R.Size.X / 2 - 0.6f);
                p.Rect(new Rect2(back - new Vector2(0.15f, 1.1f), new Vector2(0.3f, 2.2f)), Amber);
                p.Circle(c + new Vector2(0.2f, 0.9f), 0.3f, new Color(ArkUtil.Hash(pr.Seed) > 0.5f ? "c8a070" : "8aa0b8"));
                break;
            }
            case PropKind.Locker:
                p.Rect(R.Grow(0.1f), Ink);
                p.Rect(R, new Color("4e5458"));
                bool tall = R.Size.Y > R.Size.X;
                for (float s = 0.9f; s < (tall ? R.Size.Y : R.Size.X); s += 0.9f)
                    if (tall) p.Hair(new Vector2(R.Position.X, R.Position.Y + s), new Vector2(R.End.X, R.Position.Y + s), Ink, 1);
                    else p.Hair(new Vector2(R.Position.X + s, R.Position.Y), new Vector2(R.Position.X + s, R.End.Y), Ink, 1);
                break;
            case PropKind.Pump:
            {
                float rad = R.Size.X / 2;
                p.Circle(c, rad, Ink);
                p.Circle(c, rad - 0.2f, new Color("3e4c58"));
                p.Circle(c, rad * 0.62f, new Color("56687a"));
                p.Ring(c, rad * 0.62f, MetalDark, 0.15f);
                for (int k = 0; k < 6; k++) p.Circle(c + Vector2.FromAngle(k * 1.047f) * rad * 0.8f, 0.2f, MetalDark);
                p.Circle(c, 0.6f, Ink);
                break;
            }
            case PropKind.Gantry:
            {
                p.Rect(R.Grow(0.12f), Ink);
                p.Rect(R, Yellow.Darkened(0.2f));
                bool v = R.Size.Y > R.Size.X;
                float len = v ? R.Size.Y : R.Size.X, th = v ? R.Size.X : R.Size.Y;
                for (float s = 0; s < len - th; s += th)
                    if (v) p.Line(new Vector2(R.Position.X, R.Position.Y + s), new Vector2(R.End.X, R.Position.Y + s + th), Ink, 0.12f);
                    else p.Line(new Vector2(R.Position.X + s, R.Position.Y), new Vector2(R.Position.X + s + th, R.End.Y), Ink, 0.12f);
                break;
            }
            case PropKind.Seat:
                p.Circle(c, R.Size.X / 2, Ink);
                p.Circle(c, R.Size.X / 2 - 0.25f, new Color("5a4030"));
                p.Arc(c, R.Size.X / 2 - 0.45f, pr.Rot + 1.6f, pr.Rot + 4.7f, new Color("7a5a40"), 0.6f);
                break;
            case PropKind.Stair:
            {
                p.Rect(R.Grow(0.15f), Ink);
                p.Rect(R, new Color("3a3632"));
                for (float s = 0.5f; s < R.Size.X; s += 0.7f) p.Rect(new Rect2(R.Position.X + s, R.Position.Y + 0.3f, 0.35f, R.Size.Y - 0.6f), new Color("5a554e"));
                p.Frame(R, G.Bronze, 0.12f);
                break;
            }
            case PropKind.Piano:
                p.Poly(Pen.Bevel(R, 1.2f), new Color("101010"));
                p.Rect(new Rect2(R.Position.X + 0.4f, R.End.Y - 1, R.Size.X - 0.8f, 0.6f), new Color("e8e2d6"));
                break;
            case PropKind.PoolTable:
                p.Rect(R.Grow(0.2f), new Color("4a2e1e"));
                p.Rect(R.Grow(-0.4f), new Color("2a4e46"));
                break;
            case PropKind.LightPillar:
                p.Circle(c, R.Size.X / 2, Ink);
                p.Circle(c, R.Size.X / 2 - 0.3f, new Color("3a332b"));
                p.Circle(c, R.Size.X / 2 - 1, ArkUtil.AtlasLight.Darkened(0.2f));
                p.Circle(c, R.Size.X / 5, Colors.White);
                break;
            case PropKind.Engine:
            {
                var r2 = new Rect2(c.X - R.Size.X / 2, c.Y - R.Size.Y * 0.28f, R.Size.X, R.Size.Y * 0.56f);
                p.Rect(r2.Grow(0.3f), Yellow.Darkened(0.3f));
                p.Rect(r2, MetalDark);
                for (float x = r2.Position.X + 0.6f; x < r2.End.X; x += 1.1f) p.Rect(new Rect2(x, r2.Position.Y + 0.2f, 0.6f, r2.Size.Y - 0.4f), MetalLight);
                p.Circle(new Vector2(r2.End.X, c.Y), r2.Size.Y * 0.45f, Metal);
                p.Circle(new Vector2(r2.End.X, c.Y), r2.Size.Y * 0.28f, new Color("2a3a4a"));
                break;
            }
            case PropKind.Gyro:
            {
                float rad = R.Size.X / 2;
                p.Ring(c, rad - 0.5f, new Color("8a8478"), 0.6f, 48);
                p.SetXf(c, 0.5f);
                p.C.DrawSetTransform(Pen.P(c), 0.5f, new Vector2(1, 0.45f));
                p.Ring(Vector2.Zero, rad - 1.6f, new Color("a8a294"), 0.6f, 48);
                p.C.DrawSetTransform(Pen.P(c), -0.9f, new Vector2(1, 0.4f));
                p.Ring(Vector2.Zero, rad - 2.4f, new Color("c8c0b0"), 0.5f, 48);
                p.ResetXf();
                p.Circle(c, 1, MetalDark);
                break;
            }
            case PropKind.Frost:
                p.Rect(R, new Color(0.75f, 0.88f, 1f, 0.12f));
                for (int k = 0; k < 30; k++)
                    p.Circle(R.Position + new Vector2(ArkUtil.Hash(pr.Seed + k) * R.Size.X, ArkUtil.Hash(pr.Seed + k + 99) * R.Size.Y), 0.12f, new Color(1, 1, 1, 0.35f));
                break;
            case PropKind.Drawers:
                p.Rect(R.Grow(0.12f), Ink);
                p.Rect(R, new Color("8a98a0"));
                for (float x = R.Position.X + 0.3f; x < R.End.X - 0.4f; x += 1.4f)
                    for (float y = R.Position.Y + 0.3f; y < R.End.Y - 0.4f; y += 1.3f)
                    {
                        p.Rect(new Rect2(x, y, 1.2f, 1.1f), new Color("b8c6cc"));
                        p.Rect(new Rect2(x + 0.4f, y + 0.45f, 0.4f, 0.15f), new Color("5a6a72"));
                    }
                break;
            case PropKind.Pad:
                p.Rect(R, new Color(0, 0, 0, 0.18f));
                p.Frame(R.Grow(-0.3f), new Color(Yellow, 0.7f), 0.15f);
                p.Ring(c, Mathf.Min(R.Size.X, R.Size.Y) * 0.38f, new Color(Yellow, 0.4f), 0.12f, 40);
                foreach (var corner in new[] { R.Position, new Vector2(R.End.X, R.Position.Y), R.End, new Vector2(R.Position.X, R.End.Y) })
                    p.Circle(corner + (c - corner).Normalized() * 0.9f, 0.25f, Amber);
                break;
            case PropKind.Lectern:
                p.Rect(R.Grow(0.1f), Ink);
                p.Rect(R, new Color("6a5040"));
                break;
            case PropKind.Counter:
                p.Rect(R.Grow(0.15f), Ink);
                p.Rect(R, new Color("4a3628"));
                p.Rect(R.Grow(-0.35f), new Color("6e5038"));
                bool hz = R.Size.X > R.Size.Y;
                if (hz) for (float x = R.Position.X + 1; x < R.End.X - 0.5f; x += 2.2f) p.Circle(new Vector2(x, R.GetCenter().Y), 0.3f, new Color("c8a070"));
                break;
            case PropKind.BodyFrame:
                p.Rect(R.Grow(0.1f), Ink);
                p.Rect(R, MetalDark);
                p.Circle(new Vector2(c.X, R.Position.Y + 1), 0.6f, new Color("c8ccd0"));
                p.Line(new Vector2(c.X, R.Position.Y + 1.6f), new Vector2(c.X, R.End.Y - 1.6f), new Color("c8ccd0"), 0.7f);
                p.Line(new Vector2(c.X - 0.9f, R.Position.Y + 2.2f), new Vector2(c.X + 0.9f, R.Position.Y + 2.2f), new Color("a8acb0"), 0.3f);
                break;
            case PropKind.AlgaeTank:
                p.Rect(R.Grow(0.15f), Ink);
                p.Rect(R, MetalDark);
                p.Rect(R.Grow(-0.4f), new Color("1a3a3a"));
                for (int k = 0; k < 12; k++)
                    p.Circle(R.Position + new Vector2(0.6f + ArkUtil.Hash(pr.Seed + k) * (R.Size.X - 1.2f), 0.6f + ArkUtil.Hash(pr.Seed + k + 7) * (R.Size.Y - 1.2f)), 0.3f, new Color("3a7a72"));
                break;
            case PropKind.WeaponRack:
                p.SetXf(c, pr.Rot);
                p.Rect(new Rect2(-R.Size / 2, R.Size).Grow(0.1f), Ink);
                p.Rect(new Rect2(-R.Size / 2, R.Size), MetalDark);
                for (float x = -R.Size.X / 2 + 0.5f; x < R.Size.X / 2 - 0.3f; x += 0.8f)
                    p.Rect(new Rect2(x, -R.Size.Y / 2 + 0.3f, 0.35f, R.Size.Y - 0.6f), MetalLight);
                p.ResetXf();
                break;
            case PropKind.Grate:
                p.Rect(R, new Color(0, 0, 0, 0.25f));
                for (float x = R.Position.X + 0.4f; x < R.End.X; x += 0.6f) p.Hair(new Vector2(x, R.Position.Y), new Vector2(x, R.End.Y), new Color(0, 0, 0, 0.4f), 1);
                break;
            case PropKind.Rail:
                if (room.Id == "brain")
                {
                    p.Circle(c, R.Size.X / 2, new Color("1a2024"));
                    p.Ring(c, R.Size.X / 2, new Color("8a9496"), 0.2f, 48);
                    p.Ring(c, R.Size.X / 2 - 1.2f, new Color("4f7471"), 0.1f, 48);
                }
                break;
        }
    }

    public static void Glow(Pen p, Prop pr, DeckStyle st, RoomPlan room)
    {
        var c = pr.C;
        switch (pr.Kind)
        {
            case PropKind.Console:
            case PropKind.Desk:
                p.Glow(c + Vector2.FromAngle(pr.Rot) * 0.6f, Mathf.Max(pr.R.Size.X, pr.R.Size.Y) * 0.6f, new Color(ScreenCol(room), 0.16f));
                break;
            case PropKind.WallScreen:
                p.GlowRect(pr.R.Grow(2.2f), new Color(ScreenCol(room), 0.22f));
                break;
            case PropKind.HoloTable:
                p.Glow(c, pr.R.Size.X * 0.85f, new Color(room.Id == "lab-mind" ? new Color("b8a0ff") : new Color("5fe0a0"), 0.35f));
                break;
            case PropKind.Pod:
            case PropKind.Cradle:
                p.Glow(c, Mathf.Max(pr.R.Size.X, pr.R.Size.Y) * 0.4f, new Color(Blue, 0.13f));
                break;
            case PropKind.Tank:
                p.Glow(c, pr.R.Size.X * 0.8f, new Color(Teal, 0.22f));
                break;
            case PropKind.ReactorDisc:
                p.Glow(c, pr.R.Size.X * 0.75f, new Color("4a90ff", 0.45f));
                p.Glow(c, pr.R.Size.X * 0.3f, new Color("cfe8ff", 0.5f));
                break;
            case PropKind.LightPillar:
                p.Glow(c, pr.R.Size.X * 2.2f, new Color(ArkUtil.AtlasLight, 0.45f));
                break;
            case PropKind.Alcove:
                p.Glow(c, 2.2f, new Color(Amber, 0.18f));
                break;
            case PropKind.LongTable:
            case PropKind.Counter:
                p.GlowRect(pr.R.Grow(1.5f), new Color(Amber, 0.14f));
                break;
            case PropKind.HelixRack:
            case PropKind.AlgaeTank:
                p.GlowRect(pr.R.Grow(1.5f), new Color(Teal, 0.12f));
                break;
            case PropKind.Drawers:
            case PropKind.Frost:
                p.GlowRect(pr.R.Grow(1f), new Color(0.7f, 0.85f, 1f, 0.06f));
                break;
            case PropKind.RingDevice:
            case PropKind.Dish:
                p.Glow(c, pr.R.Size.X * 0.8f, new Color(Teal, 0.12f));
                break;
        }
    }

    // ------------------------------------------------------------------ pieces

    private static void Console(Pen p, Prop pr, RoomPlan room, bool chair)
    {
        var R = pr.R;
        var c = pr.C;
        var dir = Vector2.FromAngle(pr.Rot);
        bool alongX = R.Size.X >= R.Size.Y;
        p.Rect(new Rect2(R.Position + new Vector2(0.25f, 0.35f), R.Size), new Color(0, 0, 0, 0.35f));
        p.Poly(Pen.Bevel(R.Grow(0.12f), 0.5f), Ink);
        var body = Body(room);
        p.Poly(Pen.Bevel(R, 0.45f), body.Darkened(0.25f));
        p.Poly(Pen.Bevel(R.Grow(-0.25f), 0.35f), body);
        // the screen strip on the facing side
        Rect2 scr;
        float t = (alongX ? R.Size.Y : R.Size.X) * 0.38f;
        if (alongX)
            scr = Mathf.Sign(dir.Y) < 0 ? new Rect2(R.Position.X + 0.4f, R.Position.Y + 0.3f, R.Size.X - 0.8f, t) : new Rect2(R.Position.X + 0.4f, R.End.Y - 0.3f - t, R.Size.X - 0.8f, t);
        else
            scr = Mathf.Sign(dir.X) < 0 ? new Rect2(R.Position.X + 0.3f, R.Position.Y + 0.4f, t, R.Size.Y - 0.8f) : new Rect2(R.End.X - 0.3f - t, R.Position.Y + 0.4f, t, R.Size.Y - 0.8f);
        if (Mathf.Abs(dir.X) < 0.3f && !alongX || Mathf.Abs(dir.Y) < 0.3f && alongX) scr = new Rect2(c - new Vector2(R.Size.X * 0.35f, R.Size.Y * 0.3f), new Vector2(R.Size.X * 0.7f, R.Size.Y * 0.6f));
        p.Rect(scr, ScreenBg);
        Squiggle(p, scr.Grow(-0.08f), ScreenCol(room), pr.Seed, room);
        // little keys
        for (int k = 0; k < 3; k++)
        {
            var kp = c - dir * (alongX ? R.Size.Y : R.Size.X) * 0.15f + (alongX ? new Vector2((k - 1) * 1.1f, 0) : new Vector2(0, (k - 1) * 1.1f));
            p.Rect(new Rect2(kp - new Vector2(0.25f, 0.12f), new Vector2(0.5f, 0.24f)), new Color(Amber, 0.8f));
        }
        if (chair)
        {
            var away = c - dir * ((alongX ? R.Size.Y : R.Size.X) / 2 + 1.0f);
            if (Mathf.Abs(dir.X) < 0.3f && !alongX || Mathf.Abs(dir.Y) < 0.3f && alongX) away = c - dir * 2f;
            Chair(p, away, 0.75f, pr.Rot, room);
        }
    }

    private static void Chair(Pen p, Vector2 c, float r, float facing, RoomPlan room)
    {
        p.Circle(c, r + 0.12f, Ink);
        p.Circle(c, r, room.Deck.Number == 2 ? new Color("7a5a40") : room.Deck.Number == 3 ? new Color("8a9294") : new Color("4a3a2c"));
        p.Arc(c, r - 0.15f, facing + Mathf.Pi - 1.1f, facing + Mathf.Pi + 1.1f, Ink, 0.22f, 10);
    }

    private static void Squiggle(Pen p, Rect2 r, Color col, int seed, RoomPlan room)
    {
        if (r.Size.X < 0.3f || r.Size.Y < 0.2f) return;
        bool h = r.Size.X >= r.Size.Y;
        int n = Math.Max(3, (int)((h ? r.Size.X : r.Size.Y) / 0.5f));
        Vector2 prev = r.Position;
        for (int i = 0; i <= n; i++)
        {
            float f = i / (float)n;
            float wob = ArkUtil.Hash(seed * 17 + i) * 0.8f + 0.1f;
            var v = h ? new Vector2(r.Position.X + f * r.Size.X, r.End.Y - wob * r.Size.Y) : new Vector2(r.End.X - wob * r.Size.X, r.Position.Y + f * r.Size.Y);
            if (i > 0) p.Line(prev, v, new Color(col, 0.85f), 0.07f);
            prev = v;
        }
        if (r.Size.X > 6 && r.Size.Y > 0.9f && room.Id == "fleet")
            for (int k = 0; k < 5; k++) MiniShip(p, r.Position + new Vector2(2 + k * (r.Size.X - 3) / 5f, r.Size.Y * 0.5f), 0.5f, new Color(col, 0.9f));
    }

    private static void MiniShip(Pen p, Vector2 at, float s, Color col) =>
        p.Poly(new[] { at + new Vector2(1.2f, 0) * s, at + new Vector2(-0.8f, -0.6f) * s, at + new Vector2(-0.5f, 0) * s, at + new Vector2(-0.8f, 0.6f) * s }, col);

    private static void Pod(Pen p, Rect2 R, Color light, bool cradle)
    {
        var shape = Pen.Bevel(R, Mathf.Min(R.Size.X, R.Size.Y) * 0.45f);
        p.Poly(Pen.Bevel(R.Grow(0.12f), Mathf.Min(R.Size.X, R.Size.Y) * 0.45f), Ink);
        p.Poly(shape, cradle ? new Color("c8ccd0") : new Color("8a9094"));
        var glass = R.Grow(-Mathf.Min(R.Size.X, R.Size.Y) * 0.2f);
        p.Poly(Pen.Bevel(glass, Mathf.Min(glass.Size.X, glass.Size.Y) * 0.45f), new Color("1a2a38"));
        p.Poly(Pen.Bevel(glass.Grow(-0.15f), Mathf.Min(glass.Size.X, glass.Size.Y) * 0.4f), new Color(light, 0.35f));
        bool h = R.Size.X > R.Size.Y;
        var lamp = h ? new Vector2(R.End.X - 0.6f, R.GetCenter().Y) : new Vector2(R.GetCenter().X, R.Position.Y + 0.6f);
        p.Circle(lamp, 0.22f, light);
        if (cradle)
        {
            // a frame of fitting arms either side
            for (int k = 0; k < 3; k++)
            {
                float t = (k + 1) / 4f;
                var a = h ? new Vector2(R.Position.X + t * R.Size.X, R.Position.Y) : new Vector2(R.Position.X, R.Position.Y + t * R.Size.Y);
                var b2 = h ? new Vector2(R.Position.X + t * R.Size.X, R.End.Y) : new Vector2(R.End.X, R.Position.Y + t * R.Size.Y);
                p.Line(a, a + (h ? new Vector2(0, -0.6f) : new Vector2(-0.6f, 0)), MetalLight, 0.25f);
                p.Line(b2, b2 + (h ? new Vector2(0, 0.6f) : new Vector2(0.6f, 0)), MetalLight, 0.25f);
            }
        }
    }

    private static void Capsule(Pen p, Rect2 R, RoomPlan room)
    {
        var c = R.GetCenter();
        if (room.Id == "prep")
        {
            // a descender lander on its cradle, seen from above
            float rad = R.Size.X / 2;
            p.Circle(c + new Vector2(0.5f, 0.6f), rad, new Color(0, 0, 0, 0.35f));
            for (int k = 0; k < 4; k++)
            {
                var a = Vector2.FromAngle(0.785f + k * Mathf.Pi / 2);
                p.Line(c + a * rad * 0.6f, c + a * rad * 1.15f, MetalDark, 0.5f);
                p.Circle(c + a * rad * 1.15f, 0.5f, MetalLight);
            }
            p.Circle(c, rad, Ink);
            p.Circle(c, rad - 0.2f, new Color("c8ccd0"));
            p.Circle(c, rad * 0.6f, new Color("a8aeb2"));
            p.Circle(c, rad * 0.3f, new Color("2a3a4a"));
            p.Rect(new Rect2(c.X - 0.4f, c.Y - rad + 0.3f, 0.8f, rad * 0.3f), Yellow);
            return;
        }
        p.Poly(Pen.Bevel(R.Grow(0.1f), R.Size.X * 0.45f), Ink);
        p.Poly(Pen.Bevel(R, R.Size.X * 0.45f), new Color("6a7074"));
        p.Poly(Pen.Bevel(R.Grow(-0.4f), R.Size.X * 0.4f), new Color("2a3238"));
        p.Line(new Vector2(c.X, R.Position.Y + 1), new Vector2(c.X, R.End.Y - 1), new Color("c8ccd0", 0.6f), 0.5f);
        p.Circle(new Vector2(c.X, R.Position.Y + 1), 0.45f, new Color("c8ccd0", 0.7f));
    }

    public static void Lander(Pen p, Vector2 c, float len, float rot)
    {
        p.SetXf(c, rot + Mathf.Pi / 2 + Mathf.Pi);
        float s = len / 10f;
        var shadow = new[] { new Vector2(0.4f, -5 * s + 0.5f), new Vector2(4.4f * s + 0.4f, 4 * s + 0.5f), new Vector2(0.4f, 2.6f * s + 0.5f), new Vector2(-4.4f * s + 0.4f, 4 * s + 0.5f) };
        p.Poly(shadow, new Color(0, 0, 0, 0.35f));
        var hull = new[] { new Vector2(0, -5 * s), new Vector2(4.4f * s, 4 * s), new Vector2(0, 2.6f * s), new Vector2(-4.4f * s, 4 * s) };
        p.Poly(hull, Ink);
        var inner = new[] { new Vector2(0, -4.4f * s), new Vector2(3.8f * s, 3.5f * s), new Vector2(0, 2.2f * s), new Vector2(-3.8f * s, 3.5f * s) };
        p.Poly(inner, new Color("b8bcbc"));
        p.Poly(new[] { new Vector2(0, -4.4f * s), new Vector2(1.6f * s, 1.5f * s), new Vector2(0, 2.2f * s), new Vector2(-1.6f * s, 1.5f * s) }, new Color("d8dcdc"));
        p.Poly(new[] { new Vector2(0, -3.2f * s), new Vector2(0.7f * s, -1.2f * s), new Vector2(-0.7f * s, -1.2f * s) }, new Color("2a3a4a"));
        p.Line(new Vector2(-3 * s, 3 * s), new Vector2(3 * s, 3 * s), new Color("8a2a22"), 0.25f * s * 2);
        p.ResetXf();
    }

    private static void ShipFrame(Pen p, Rect2 R, float rot)
    {
        var c = R.GetCenter();
        float hl = R.Size.X / 2, hw = R.Size.Y / 2;
        var outline = new[]
        {
            c + new Vector2(-hl, -hw * 0.5f), c + new Vector2(-hl * 0.4f, -hw), c + new Vector2(hl * 0.5f, -hw * 0.8f),
            c + new Vector2(hl, 0), c + new Vector2(hl * 0.5f, hw * 0.8f), c + new Vector2(-hl * 0.4f, hw), c + new Vector2(-hl, hw * 0.5f),
        };
        p.Poly(outline, new Color(0, 0, 0, 0.3f));
        p.Line(c - new Vector2(hl, 0), c + new Vector2(hl, 0), new Color("a8a294"), 0.4f);
        for (int k = 1; k < 9; k++)
        {
            float t = k / 9f;
            var top = outline[0].Lerp(outline[1], 0).Lerp(c + new Vector2(-hl + t * 2 * hl, 0), 0);
            float x = -hl + t * 2 * hl;
            float w = x < -hl * 0.4f ? Mathf.Lerp(hw * 0.5f, hw, (x + hl) / (hl * 0.6f)) : x < hl * 0.5f ? Mathf.Lerp(hw, hw * 0.8f, (x + hl * 0.4f) / (hl * 0.9f)) : Mathf.Lerp(hw * 0.8f, 0.2f, (x - hl * 0.5f) / (hl * 0.5f));
            p.Line(c + new Vector2(x, -w), c + new Vector2(x, w), new Color("8a8478"), 0.25f);
        }
        p.PolyLine(outline, new Color("c8c0b0"), 0.22f);
        p.PolyLine(new[] { outline[1], outline[2], outline[3] }, new Color("6a6258"), 0.12f, false);
    }

    private static void Plant(Pen p, Vector2 c, float r, int seed)
    {
        p.Circle(c, r * 0.65f, new Color("3a3028"));
        for (int k = 0; k < 7; k++)
        {
            float a = k * 0.9f + ArkUtil.Hash(seed + k);
            p.Circle(c + Vector2.FromAngle(a) * r * 0.45f, r * 0.42f, Leaf.Darkened(ArkUtil.Hash(seed + k + 3) * 0.3f));
        }
        p.Circle(c, r * 0.3f, Leaf.Lightened(0.1f));
    }
}
