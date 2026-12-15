using System;
using System.Collections.Generic;
using Godot;

namespace Ascension.Game.Ark.Layout;

public enum PropKind
{
    Console, Desk, Chair, HoloTable, LongTable, RoundTable, WallScreen, Pod, Cradle, Tank, SphereTank, Crate, Container,
    Shelf, Lander, ReactorDisc, Pipe, Bench, Plant, Bed, Sofa, Arm, Hazard, HelixRack, ShipFrame, Dish, RingDevice,
    Alcove, Locker, Pump, Gantry, Rack, Seat, Stair, Piano, PoolTable, Rug, LightPillar, Engine, Gyro, Frost, Drawers,
    Rail, Pad, Lectern, CommandChair, Counter, BodyFrame, AlgaeTank, WeaponRack, Grate, Capsule,
}

/// <summary>One piece of furniture, in units. Rot is the facing (0 = +x); Block makes it solid for walking.</summary>
public sealed record Prop(PropKind Kind, Rect2 R, float Rot = 0, bool Block = false, bool Thinker = false, int Seed = 0)
{
    public Vector2 C => R.GetCenter();
}

/// <summary>
/// Furniture per room, generated from the room's id and rectangle (so it follows the JSON if a room moves or resizes).
/// Each generator keeps an aisle from the door to the interact spot. Unknown room ids get generic dressing by deck.
/// </summary>
public static class ArkProps
{
    public static List<Prop> For(RoomPlan room)
    {
        var b = new B(room);
        try { Build(b); }
        catch (Exception e) { GD.PushWarning($"Ark props for {room.Id}: {e.Message}"); }
        return b.Props;
    }

    private const float Up = -Mathf.Pi / 2, Down = Mathf.Pi / 2, Right = 0, Left = Mathf.Pi;

    /// <summary>Builder with room-relative helpers. I is the usable interior (inside the walls).</summary>
    private sealed class B
    {
        public readonly RoomPlan Room;
        public readonly Rect2 I;
        public readonly List<Prop> Props = new();
        private int _seed;
        public B(RoomPlan r) { Room = r; I = r.Inner.Grow(-0.4f); _seed = r.Id.GetHashCode() & 0xffff; }
        public float X0 => I.Position.X; public float X1 => I.End.X; public float Y0 => I.Position.Y; public float Y1 => I.End.Y;
        public float W => I.Size.X; public float H => I.Size.Y; public Vector2 Mid => I.GetCenter();
        /// <summary>Wall farthest from the door (the "back" of the room) as a facing toward the door.</summary>
        public float FaceDoor => Room.DoorSide switch { WallSide.Port => Up, WallSide.Starboard => Down, WallSide.Stern => Left, _ => Right };
        public float FaceBack => FaceDoor + Mathf.Pi;
        public bool DoorTop => Room.DoorSide == WallSide.Port;    // door in the top (port) wall
        public bool DoorBottom => Room.DoorSide == WallSide.Starboard;
        public float BackY => DoorBottom ? Y0 : Y1;           // y of the wall opposite a top/bottom door
        public float FrontY => DoorBottom ? Y1 : Y0;
        public float Dir => DoorBottom ? 1 : -1;              // from the door into the room along y

        public Prop Add(PropKind k, float cx, float cy, float w, float h, float rot = 0, bool block = false, bool thinker = false)
        {
            var p = new Prop(k, new Rect2(cx - w / 2, cy - h / 2, w, h), rot, block, thinker, _seed++);
            Props.Add(p);
            return p;
        }
        public void Spot(float x, float y) => Room.Spot = new Vector2(x, y);
        public void Spot(Vector2 v) => Room.Spot = v;
    }

    private static void Build(B b)
    {
        var r = b.Room;
        switch (r.Id)
        {
            // ---------------------------------------------------------------- Deck 1: Command
            case "bridge": Bridge(b); break;
            case "fleet": Fleet(b); break;
            case "security": Security(b); break;
            case "map": MapRoom(b); break;
            case "comms": Comms(b); break;
            case "lumen": Lumen(b); break;
            case "admin": Desks(b, 3, 2, true); b.Add(PropKind.WallScreen, b.Mid.X, b.BackY + b.Dir * -0.5f, b.W * 0.5f, 0.8f, b.FaceDoor); break;
            case "office": Office(b); break;
            case "briefing": Briefing(b); break;
            case "records": Shelves(b, 3); break;
            case "utility1": case "utility2": Utility(b); break;
            case "signal": Signal(b); break;
            case "officers": Lounge(b); break;
            // ---------------------------------------------------------------- Deck 2: Habitat
            case "canopy": Canopy(b); break;
            case "medical": Medical(b); break;
            case "quarters": Quarters(b); break;
            case "view-cmd": case "view-stbd": case "view-port": Viewing(b); break;
            case "commons": Commons(b); break;
            case "alcoves": Alcoves(b); break;
            case "chapel": Chapel(b); break;
            case "vault": Vault(b); break;
            case "workshop": Workshop(b); break;
            case "lockers": Lockers(b); break;
            case "store2": case "parts": case "tools": Store(b); break;
            case "spares": Spares(b); break;
            // ---------------------------------------------------------------- Deck 3: Science & Life
            case "grove": Grove(b); break;
            case "brain": Brain(b); break;
            case "lab-sci": Lab(b, PropKind.Tank); break;
            case "lab-prop": Lab(b, PropKind.Engine); break;
            case "lab-def": Lab(b, PropKind.RingDevice); break;
            case "lab-con": Lab(b, PropKind.Dish); break;
            case "lab-mind": Lab(b, PropKind.HoloTable); break;
            case "wing": Wing(b); break;
            case "cradle": Cradle(b); break;
            case "biovault": Biovault(b); break;
            case "dna": Dna(b); break;
            case "xeno": Xeno(b); break;
            case "prep": Prep(b); break;
            case "cold": Cold(b); break;
            case "specimen": Specimen(b); break;
            case "instr": Instruments(b); break;
            // ---------------------------------------------------------------- Deck 4: Engineering & Hangars
            case "reactor": Reactor(b); break;
            case "engineering": Engineering(b); break;
            case "lifesupport": LifeSupport(b); break;
            case "coolant": Coolant(b); break;
            case "fuel": Fuel(b); break;
            case "armoury": Armoury(b); break;
            case "fab": Fab(b); break;
            case "cargo": Cargo(b); break;
            case "hangar-port": case "hangar-stbd": Hangar(b); break;
            case "drydock": DryDock(b); break;
            case "tenders": Tenders(b); break;
            // ---------------------------------------------------------------- sub-levels
            case "crown": Crown(b); break;
            case "keel-core": KeelCore(b); break;
            case "keel-evac": KeelEvac(b); break;
            case "keel-ballast": Ballast(b); break;
            default: Generic(b); break;
        }
    }

    // ==================================================================== Deck 1

    private static void Bridge(B b)
    {
        float cx = b.Mid.X, w = b.W;
        // console rows in arcs, port and starboard
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = b.X0 + 9 + i * 8.5f;
                float y = side * (b.H / 2 - 4.5f - i * 1.4f);
                b.Add(PropKind.Console, x, y, 6.2f, 2.4f, side < 0 ? Up : Down, true, i % 2 == 0);
            }
            for (int i = 0; i < 3; i++)
                b.Add(PropKind.Console, b.X0 + 13 + i * 8.5f, side * (b.H / 2 - 10f - i * 1.2f), 5.5f, 2.2f, side < 0 ? Up : Down, true);
        }
        // helm crescent at the bow facing the window, navigator's console beside it
        b.Add(PropKind.Console, b.X1 - 5, -6, 2.4f, 6f, Right, true, true);
        b.Add(PropKind.Console, b.X1 - 5, 6, 2.4f, 6f, Right, true);
        b.Add(PropKind.Console, b.X1 - 8, 0, 2.6f, 4.5f, Right, true);
        b.Add(PropKind.CommandChair, cx + 8, 0, 4, 4, Right, true);
        b.Add(PropKind.Rug, cx + 6, 0, 16, 12);
        b.Add(PropKind.Stair, b.X0 + 4, b.Y1 - 4.5f, 6, 6, Right, false);
        b.Spot(cx + 3, 0);
    }

    private static void Fleet(B b)
    {
        b.Add(PropKind.WallScreen, b.Mid.X, b.Y0 + 0.6f, b.W - 4, 1.2f, Down);
        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 3; col++)
            {
                if (col == 1 && row == 1) continue;
                b.Add(PropKind.Console, b.X0 + 5 + col * (b.W - 10) / 2f, b.Y0 + 7 + row * 7, 6, 2.4f, Up, true, true);
            }
        b.Spot(b.Mid.X, b.Y1 - 5);
    }

    private static void Security(B b)
    {
        for (int i = 0; i < 4; i++) b.Add(PropKind.WeaponRack, b.X0 + 3 + i * (b.W - 6) / 3f, b.Y1 - 1.2f, 3.4f, 2, Up, true);
        b.Add(PropKind.Desk, b.X1 - 4, b.Mid.Y - 1, 3, 6, Left, true, true);
        b.Add(PropKind.Locker, b.X0 + 1.4f, b.Mid.Y - 2, 2, 6, Right, true);
        b.Spot(b.Mid.X - 1, b.Mid.Y - 2);
    }

    private static void MapRoom(B b)
    {
        var c = b.Mid + new Vector2(0, -2);
        b.Add(PropKind.HoloTable, c.X, c.Y, 13, 13, 0, true);
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.Pi * 0.25f + i * Mathf.Pi * 0.5f;
            var p = c + Vector2.FromAngle(a) * 9.5f;
            b.Add(PropKind.Console, p.X, p.Y, 4.5f, 2, a + Mathf.Pi, true, true);
        }
        b.Add(PropKind.Shelf, b.X0 + 1, b.Mid.Y, 1.6f, b.H - 6, Right, true);
        b.Add(PropKind.Shelf, b.X1 - 1, b.Mid.Y, 1.6f, b.H - 6, Left, true);
        b.Spot(c.X, c.Y + 8.6f);
    }

    private static void Comms(B b)
    {
        b.Add(PropKind.WallScreen, b.X0 + b.W * 0.3f, b.Y1 - 0.6f, b.W * 0.45f, 1.2f, Up);
        b.Add(PropKind.WallScreen, b.X0 + b.W * 0.78f, b.Y1 - 0.6f, b.W * 0.32f, 1.2f, Up);
        for (int i = 0; i < 3; i++) b.Add(PropKind.Console, b.X0 + 6 + i * (b.W - 12) / 2f, b.Y1 - 6, 6, 2.4f, Down, true, true);
        b.Add(PropKind.Dish, b.X0 + 5, b.Y0 + 9, 6, 6, Right, true);
        b.Add(PropKind.Console, b.X1 - 3, b.Y0 + 8, 2.4f, 6, Left, true, true);
        b.Spot(b.Mid.X + 2, b.Y0 + 9);
    }

    private static void Lumen(B b)
    {
        b.Add(PropKind.LightPillar, b.Mid.X, b.Mid.Y + 4, 6, 6, 0, true);
        b.Add(PropKind.Seat, b.Mid.X, b.Mid.Y - 4, 3, 3, Down);
        b.Spot(b.Mid.X, b.Mid.Y - 6);
    }

    private static void Desks(B b, int cols, int rows, bool thinkers)
    {
        float gx = (b.W - 8) / Math.Max(1, cols - 1);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                if (cols % 2 == 1 && c == cols / 2 && r == rows - 1) continue; // aisle to the spot
                float x = b.X0 + 4 + c * gx;
                float y = b.FrontY - b.Dir * 0 + (b.DoorBottom ? -(8 + r * 7) : 8 + r * 7);
                y = b.DoorBottom ? b.Y0 + 6 + r * 7 : b.Y1 - 6 - r * 7;
                b.Add(PropKind.Desk, x, y, 6, 2.6f, b.FaceDoor + Mathf.Pi, true, thinkers && (r + c) % 2 == 0);
                b.Add(PropKind.Chair, x, y - b.Dir * 2.2f, 1.6f, 1.6f, b.FaceDoor);
            }
        b.Spot(b.Mid.X, b.DoorBottom ? b.Y1 - 4 : b.Y0 + 4);
    }

    private static void Office(B b)
    {
        b.Add(PropKind.Rug, b.Mid.X, b.Mid.Y, b.W * 0.7f, b.H * 0.6f);
        b.Add(PropKind.Desk, b.X0 + 6, b.Mid.Y + 1, 5, 3.4f, Right, true, true);
        b.Add(PropKind.Chair, b.X0 + 3, b.Mid.Y + 1, 1.8f, 1.8f, Right);
        b.Add(PropKind.Sofa, b.X1 - 3, b.Mid.Y + 2, 2.6f, 7, Left, true);
        b.Add(PropKind.Plant, b.X1 - 2, b.Y1 - 2, 2.2f, 2.2f);
        b.Add(PropKind.Plant, b.X0 + 2, b.Y1 - 2, 2, 2);
        b.Add(PropKind.Shelf, b.Mid.X, b.Y1 - 1, 8, 1.4f, Up, true);
        b.Spot(b.Mid.X, b.Mid.Y - 2);
    }

    private static void Briefing(B b)
    {
        var c = b.Mid + new Vector2(0, -1.5f);
        b.Add(PropKind.LongTable, c.X, c.Y, b.W * 0.55f, 6, 0, true);
        for (int i = 0; i < 5; i++)
        {
            float x = c.X - b.W * 0.22f + i * b.W * 0.11f;
            b.Add(PropKind.Chair, x, c.Y - 4.3f, 1.7f, 1.7f, Down);
            b.Add(PropKind.Chair, x, c.Y + 4.3f, 1.7f, 1.7f, Up);
        }
        b.Add(PropKind.WallScreen, b.Mid.X, b.Y0 + 0.6f, b.W * 0.4f, 1.1f, Down);
        b.Spot(b.Mid.X, b.Y1 - 3);
    }

    private static void Shelves(B b, int n)
    {
        bool vertical = b.H > b.W;
        for (int i = 0; i < n; i++)
        {
            if (vertical) b.Add(PropKind.Shelf, b.X0 + 2 + i * (b.W - 4) / Math.Max(1, n - 1), b.Mid.Y + b.Dir * -1, 1.8f, b.H - 7, Up, true);
            else b.Add(PropKind.Shelf, b.Mid.X, b.BackY - b.Dir * -1 + (b.DoorBottom ? 1.2f + i * 4 : -1.2f - i * 4), b.W - 6, 1.8f, b.FaceDoor, true);
        }
    }

    private static void Utility(B b)
    {
        b.Add(PropKind.Pipe, b.X0 + 1, b.Mid.Y, 1.2f, b.H, Down);
        b.Add(PropKind.Pipe, b.X0 + 2.6f, b.Mid.Y, 0.8f, b.H, Down);
        b.Add(PropKind.Pump, b.X1 - 4, b.BackY + (b.DoorBottom ? 4 : -4), 5, 5, 0, true);
        b.Add(PropKind.Crate, b.X1 - 3, b.Mid.Y, 3.5f, 3.5f, 0, true);
        b.Add(PropKind.Crate, b.X0 + 6, b.BackY + (b.DoorBottom ? 2.5f : -2.5f), 3, 3, 0.2f, true);
        b.Add(PropKind.Grate, b.Mid.X, b.Mid.Y, 6, 6);
    }

    private static void Signal(B b)
    {
        for (int i = 0; i < 3; i++)
        {
            float x = b.X0 + 5 + i * (b.W - 10) / 2f;
            b.Add(PropKind.WallScreen, x, b.Y1 - 0.6f, 8, 1.1f, Up);
            b.Add(PropKind.Console, x, b.Y1 - 4.5f, 6.5f, 2.3f, Down, true, true);
        }
        b.Add(PropKind.Rack, b.X1 - 1.5f, b.Mid.Y - 2, 2, 7, Left, true);
    }

    private static void Lounge(B b)
    {
        b.Add(PropKind.Rug, b.Mid.X + 4, b.Mid.Y + 1, b.W * 0.4f, b.H * 0.55f);
        b.Add(PropKind.Sofa, b.Mid.X + 4, b.Y1 - 2.5f, 10, 2.6f, Up, true);
        b.Add(PropKind.RoundTable, b.Mid.X + 4, b.Mid.Y + 2, 3.6f, 3.6f, 0, true);
        b.Add(PropKind.RoundTable, b.X0 + 5, b.Mid.Y, 3.4f, 3.4f, 0, true);
        b.Add(PropKind.Chair, b.X0 + 5, b.Mid.Y - 3, 1.6f, 1.6f, Down);
        b.Add(PropKind.Chair, b.X0 + 5, b.Mid.Y + 3, 1.6f, 1.6f, Up);
        b.Add(PropKind.Plant, b.X1 - 2, b.Y0 + 2, 2.2f, 2.2f);
        b.Add(PropKind.Plant, b.X0 + 2, b.Y1 - 2, 2.2f, 2.2f);
        b.Add(PropKind.Counter, b.X1 - 1.5f, b.Mid.Y, 2, 7, Left, true);
        b.Spot(b.Mid.X - 4, b.Mid.Y - 2);
    }

    // ==================================================================== Deck 2

    private static void Canopy(B b)
    {
        // catwalks over the open Grove; the voids between them block walking
        float cx = b.Mid.X, cy = b.Mid.Y;
        b.Add(PropKind.Rail, cx, cy, b.W, b.H); // drawn: railings + void; nav handled in ArkNav
        b.Spot(cx + 6, cy);
    }

    private static void Medical(B b)
    {
        for (int row = 0; row < 2; row++)
            for (int i = 0; i < 3; i++)
            {
                float x = b.X0 + 5 + i * (b.W - 10) / 2f;
                float y = b.Y0 + 6 + row * 11;
                b.Add(PropKind.Cradle, x, y, 4.2f, 8, Down, true);
            }
        b.Add(PropKind.Console, b.X1 - 1.8f, b.Y1 - 9, 2.4f, 6, Left, true, true);
        b.Add(PropKind.Console, b.X0 + 1.8f, b.Y1 - 9, 2.4f, 6, Right, true, true);
        b.Add(PropKind.Shelf, b.Mid.X, b.Y0 + 0.9f, b.W - 6, 1.4f, Down, true);
        b.Spot(b.Mid.X, b.Y1 - 6);
    }

    private static void Quarters(B b)
    {
        b.Add(PropKind.Bed, b.X1 - 6, b.Y1 - 5, 8, 6, Left, true);
        b.Add(PropKind.Desk, b.X0 + 4.5f, b.Y1 - 3, 6, 2.6f, Up, true, true);
        b.Add(PropKind.Rug, b.Mid.X, b.Mid.Y, 10, 8);
        b.Add(PropKind.Sofa, b.X0 + 2, b.Mid.Y - 2, 2.4f, 6, Right, true);
        b.Add(PropKind.Plant, b.X1 - 2, b.Y0 + 2.5f, 2, 2);
        b.Spot(b.Mid.X, b.Mid.Y - 2);
    }

    private static void Viewing(B b)
    {
        var r = b.Room;
        bool topWin = r.WindowSide == WallSide.Port;
        float wy = topWin ? b.Y0 : b.Y1;
        float d = topWin ? 1 : -1;
        if (b.W >= b.H)
        {
            b.Add(PropKind.Bench, b.Mid.X - 5, wy + d * 4, 7, 2, topWin ? Up : Down, true);
            b.Add(PropKind.Bench, b.Mid.X + 6, wy + d * 4, 7, 2, topWin ? Up : Down, true);
            b.Add(PropKind.Plant, b.X0 + 2, wy + d * 2, 2.2f, 2.2f);
            b.Add(PropKind.Plant, b.X1 - 2, wy + d * 2, 2.2f, 2.2f);
            b.Spot(b.Mid.X, wy + d * 7.5f);
        }
        else
        {
            b.Add(PropKind.Bench, b.Mid.X, wy + d * 6, b.W - 8, 2, topWin ? Up : Down, true);
            b.Add(PropKind.Bench, b.Mid.X, wy + d * 13, b.W - 8, 2, topWin ? Up : Down, true);
            b.Add(PropKind.Plant, b.X0 + 2, wy + d * 2.5f, 2.2f, 2.2f);
            b.Add(PropKind.Plant, b.X1 - 2, wy + d * 2.5f, 2.2f, 2.2f);
            b.Add(PropKind.Plant, b.X1 - 2, b.Mid.Y, 2, 2);
            b.Spot(b.Mid.X, wy + d * 3.2f);
        }
    }

    private static void Commons(B b)
    {
        b.Add(PropKind.Counter, b.Mid.X - 6, b.Y0 + 1.6f, 22, 2.2f, Down, true);
        b.Add(PropKind.Rug, b.Mid.X, b.Mid.Y + 1, 18, 12);
        b.Add(PropKind.Sofa, b.Mid.X, b.Mid.Y - 1, 10, 2.6f, Down, true);
        b.Add(PropKind.Sofa, b.Mid.X + 6, b.Mid.Y + 3, 2.6f, 7, Left, true);
        b.Add(PropKind.RoundTable, b.Mid.X - 1, b.Mid.Y + 3, 3.2f, 3.2f, 0, true);
        float[] tx = { b.X0 + 5, b.X0 + 12, b.X1 - 12, b.X1 - 5 };
        for (int i = 0; i < 4; i++)
            for (int row = 0; row < 2; row++)
            {
                if (i >= 2 && row == 0) continue;
                float y = b.Y0 + 9 + row * 12;
                b.Add(PropKind.RoundTable, tx[i], y, 3.4f, 3.4f, 0, true);
                b.Add(PropKind.Chair, tx[i] - 2.8f, y, 1.5f, 1.5f, Right);
                b.Add(PropKind.Chair, tx[i] + 2.8f, y, 1.5f, 1.5f, Left);
            }
        b.Add(PropKind.Piano, b.X1 - 6, b.Y0 + 6, 6, 4, Down, true);
        b.Add(PropKind.PoolTable, b.X1 - 8, b.Mid.Y + 4, 7, 4, 0, true);
        b.Add(PropKind.Plant, b.X0 + 2, b.Y0 + 2, 2.4f, 2.4f);
        b.Add(PropKind.Plant, b.X1 - 2, b.Y1 - 2, 2.4f, 2.4f);
        b.Add(PropKind.Plant, b.X0 + 2, b.Y1 - 2, 2.2f, 2.2f);
        b.Spot(b.Mid.X - 6, b.Y1 - 4);
    }

    private static void Alcoves(B b)
    {
        int n = (int)((b.H - 4) / 4.2f);
        for (int i = 0; i < n; i++)
        {
            float y = b.Y0 + 6 + i * 4.2f;
            b.Add(PropKind.Alcove, b.X0 + 2, y, 3.6f, 3.8f, Right, true);
            b.Add(PropKind.Alcove, b.X1 - 2, y, 3.6f, 3.8f, Left, true);
            if (i < n - 1)
            {
                b.Add(PropKind.Alcove, b.Mid.X - 2.2f, y + 2, 3.6f, 3.8f, Left, true);
                b.Add(PropKind.Alcove, b.Mid.X + 2.2f, y + 2, 3.6f, 3.8f, Right, true);
            }
        }
        b.Spot(b.X0 + 7, b.Y0 + 3);
    }

    private static void Chapel(B b)
    {
        b.Add(PropKind.LightPillar, b.Mid.X, b.Y1 - 3.5f, 4, 4, 0, true);
        b.Add(PropKind.Lectern, b.Mid.X, b.Y1 - 8, 3, 1.6f, Up, true);
        for (int row = 0; row < 3; row++)
        {
            float y = b.Y0 + 5 + row * 4;
            b.Add(PropKind.Bench, b.X0 + b.W * 0.25f, y, b.W * 0.32f, 1.6f, Down, true);
            b.Add(PropKind.Bench, b.X1 - b.W * 0.25f, y, b.W * 0.32f, 1.6f, Down, true);
        }
        b.Add(PropKind.Plant, b.X0 + 2, b.Y1 - 2, 2, 2);
        b.Add(PropKind.Plant, b.X1 - 2, b.Y1 - 2, 2, 2);
        b.Spot(b.Mid.X, b.Y1 - 11);
    }

    private static void Vault(B b)
    {
        // rows of sleeper pods: the dormant millions
        int cols = Math.Max(2, (int)((b.W - 6) / 9f));
        int rows = Math.Max(2, (int)((b.H - 8) / 3.4f));
        for (int c = 0; c < cols; c++)
        {
            float x = b.X0 + 4 + c * (b.W - 8) / Math.Max(1, cols - 1);
            if (Mathf.Abs(x - b.Mid.X) < 4) continue;
            for (int r = 0; r < rows; r++)
                b.Add(PropKind.Pod, x, b.Y0 + 3 + r * 3.4f, 7, 2.6f, Right, true);
        }
        b.Add(PropKind.Console, b.Mid.X, b.Y1 - 5, 5, 2.4f, Down, true, true);
        b.Spot(b.Mid.X, b.Y1 - 2);
    }

    private static void Workshop(B b)
    {
        for (int i = 0; i < 3; i++) b.Add(PropKind.BodyFrame, b.X0 + 3 + i * 3.6f, b.Y1 - 4, 2.8f, 6, Up, true);
        b.Add(PropKind.Desk, b.X1 - 6, b.Mid.Y + 2, 7, 3, Up, true, true);
        b.Add(PropKind.Arm, b.X1 - 6, b.Mid.Y - 2, 3, 3, Down);
        b.Add(PropKind.Arm, b.X1 - 2, b.Y1 - 3, 3, 3, Left);
        b.Add(PropKind.Shelf, b.X0 + 1, b.Y0 + 6, 1.6f, 7, Right, true);
        b.Spot(b.Mid.X, b.Y0 + 6);
    }

    private static void Lockers(B b)
    {
        for (int i = 0; i < 6; i++)
        {
            float y = b.Y0 + 3 + i * (b.H - 10) / 5f;
            b.Add(PropKind.Locker, b.X0 + 1.4f, y, 2.2f, 3.2f, Right, true);
            b.Add(PropKind.Locker, b.X1 - 1.4f, y, 2.2f, 3.2f, Left, true);
        }
        b.Add(PropKind.Bench, b.Mid.X, b.Mid.Y - 4, 2, 10, 0, true);
    }

    private static void Store(B b)
    {
        bool vertical = b.H > b.W;
        if (vertical)
        {
            b.Add(PropKind.Shelf, b.X0 + 1.4f, b.Mid.Y, 2, b.H - 4, Right, true);
            b.Add(PropKind.Shelf, b.X1 - 1.4f, b.Mid.Y, 2, b.H - 4, Left, true);
            b.Add(PropKind.Shelf, b.Mid.X, b.Mid.Y - b.Dir * -2, 2, b.H * 0.45f, Right, true);
        }
        else
        {
            b.Add(PropKind.Shelf, b.Mid.X, b.BackY - b.Dir * -1.2f, b.W - 4, 2, b.FaceDoor, true);
            b.Add(PropKind.Crate, b.X0 + 3, b.Mid.Y, 3.2f, 3.2f, 0.1f, true);
            b.Add(PropKind.Crate, b.X0 + 6.5f, b.Mid.Y + 0.4f, 3f, 3f, -0.2f, true);
            b.Add(PropKind.Crate, b.X1 - 4, b.Mid.Y, 3.4f, 3.4f, 0, true);
        }
    }

    private static void Spares(B b)
    {
        for (int r = 0; r < 2; r++)
            for (int i = 0; i < 5; i++)
                b.Add(PropKind.Capsule, b.X0 + 3 + i * (b.W - 6) / 4f, b.Y1 - 4 - r * 8, 2.6f, 5.4f, Up, true);
    }

    // ==================================================================== Deck 3

    private static void Grove(B b)
    {
        // trees are drawn from a seeded scatter in ArkDraw; a keeper's terminal by the entrance
        b.Add(PropKind.Console, b.X0 + 4, b.Mid.Y + 9, 2.4f, 5, Right, true, true);
        b.Spot(b.X0 + 7.5f, b.Mid.Y + 9);
    }

    private static void Brain(B b)
    {
        b.Add(PropKind.Rail, b.Mid.X, b.Mid.Y + 2, 20, 20); // the Brain itself (drawn live), ringed by a rail
        b.Add(PropKind.Console, b.X0 + 2, b.Y1 - 5, 2.4f, 6, Right, true, true);
        b.Add(PropKind.Console, b.X1 - 2, b.Y1 - 5, 2.4f, 6, Left, true, true);
        b.Spot(b.Mid.X, b.Y0 + 5);
    }

    private static void Lab(B b, PropKind device)
    {
        // benches along both side walls with thinkers; the track's device at the back
        int n = Math.Max(2, (int)((b.H - 8) / 7));
        for (int i = 0; i < n; i++)
        {
            float y = b.FrontY + b.Dir * -(5 + i * 7) * -1;
            y = b.DoorBottom ? b.Y1 - 5 - i * 7 : b.Y0 + 5 + i * 7;
            b.Add(PropKind.Desk, b.X0 + 1.8f, y, 2.6f, 5, Right, true, true);
            b.Add(PropKind.Desk, b.X1 - 1.8f, y, 2.6f, 5, Left, true, i % 2 == 0);
        }
        float dy = b.DoorBottom ? b.Y0 + 7 : b.Y1 - 7;
        b.Add(device, b.Mid.X, dy, 9, 9, b.FaceDoor, true);
        b.Add(PropKind.Hazard, b.Mid.X, dy, 12, 12);
        b.Spot(b.Mid.X, dy + (b.DoorBottom ? 8 : -8));
    }

    private static void Wing(B b)
    {
        b.Add(PropKind.WallScreen, b.Mid.X, b.Y0 + 0.6f, b.W - 3, 1.2f, Down);
        for (int r = 0; r < 3; r++)
        {
            b.Add(PropKind.Desk, b.X0 + 4, b.Y0 + 6 + r * 6, 5, 2.4f, Up, true, true);
            b.Add(PropKind.Desk, b.X1 - 4, b.Y0 + 6 + r * 6, 5, 2.4f, Up, true, true);
        }
        b.Spot(b.Mid.X, b.Y0 + 9);
    }

    private static void Cradle(B b)
    {
        for (int i = 0; i < 4; i++)
        {
            b.Add(PropKind.Tank, b.X0 + 4, b.Y0 + 5 + i * 6.5f, 4.5f, 4.5f, 0, true);
            b.Add(PropKind.Tank, b.X1 - 4, b.Y0 + 5 + i * 6.5f, 4.5f, 4.5f, 0, true);
        }
        b.Add(PropKind.Console, b.Mid.X, b.Mid.Y - 4, 10, 4, Down, true, true);
        b.Add(PropKind.Hazard, b.Room.DoorPos.X, b.Y1 - 2, 6, 3);
        b.Add(PropKind.Tank, b.X0 + 14, b.Y0 + 4, 3.5f, 3.5f, 0, true);
        b.Add(PropKind.Tank, b.X1 - 14, b.Y0 + 4, 3.5f, 3.5f, 0, true);
        b.Spot(b.Mid.X, b.Mid.Y + 2);
    }

    private static void Biovault(B b)
    {
        for (int c = 0; c < 2; c++)
            for (int r = 0; r < 5; r++)
                b.Add(PropKind.Drawers, b.X0 + 6 + c * (b.W - 12), b.Y0 + 6 + r * 5.6f, 9, 4.4f, Up, true);
        b.Spot(b.Mid.X, b.Y0 + 5);
    }

    private static void Dna(B b)
    {
        for (int c = 0; c < 2; c++)
            for (int r = 0; r < 2; r++)
                b.Add(PropKind.HelixRack, b.X0 + 7 + c * (b.W - 14), b.Y0 + 10 + r * 13, 7, 10, Up, true);
        b.Spot(b.Mid.X, b.Y0 + 5);
    }

    private static void Xeno(B b)
    {
        b.Add(PropKind.Tank, b.Mid.X, b.Mid.Y - 3, 10, 10, 1, true);
        b.Add(PropKind.Desk, b.X0 + 2, b.Mid.Y + 6, 2.6f, 6, Right, true, true);
        b.Add(PropKind.Tank, b.X1 - 3.5f, b.Y0 + 4, 3.4f, 3.4f, 0, true);
        b.Add(PropKind.Tank, b.X1 - 3.5f, b.Y0 + 9, 3.4f, 3.4f, 0, true);
        b.Spot(b.Mid.X, b.Y1 - 4);
    }

    private static void Prep(B b)
    {
        b.Add(PropKind.Pad, b.Mid.X, b.Mid.Y + 3, 18, 18);
        b.Add(PropKind.Capsule, b.Mid.X, b.Mid.Y + 3, 9, 9, Up, true);
        b.Add(PropKind.Gantry, b.X0 + 2, b.Mid.Y + 3, 2, 16, 0, true);
        b.Add(PropKind.Gantry, b.X1 - 2, b.Mid.Y + 3, 2, 16, 0, true);
        b.Spot(b.Mid.X, b.Y0 + 4);
    }

    private static void Cold(B b)
    {
        b.Add(PropKind.Frost, b.Mid.X, b.Mid.Y, b.W, b.H);
        b.Add(PropKind.Drawers, b.X0 + 5, b.Y1 - 3, 8, 3.6f, Up, true);
        b.Add(PropKind.Drawers, b.X1 - 5, b.Y0 + 6, 8, 3.6f, Up, true);
    }

    private static void Specimen(B b)
    {
        b.Add(PropKind.Desk, b.X0 + 6, b.Y1 - 2.5f, 8, 2.6f, Up, true, true);
        b.Add(PropKind.Desk, b.X1 - 6, b.Y1 - 2.5f, 8, 2.6f, Up, true);
    }

    private static void Instruments(B b)
    {
        b.Add(PropKind.Gyro, b.Mid.X + 4, b.Mid.Y - 2, 14, 14, 0, true);
        b.Add(PropKind.Gantry, b.Mid.X - 5, b.Mid.Y - 2, 2, 14, 0, true);
        b.Add(PropKind.Crate, b.X0 + 4, b.Y0 + 4, 3.4f, 3.4f, 0, true);
        b.Add(PropKind.Crate, b.X0 + 4, b.Y0 + 8.4f, 3.4f, 3.4f, 0.1f, true);
        b.Add(PropKind.Shelf, b.X1 - 1.4f, b.Mid.Y, 2, b.H - 6, Left, true);
    }

    // ==================================================================== Deck 4

    private static void Reactor(B b)
    {
        float x = b.Mid.X - 3;
        b.Add(PropKind.ReactorDisc, x, b.Y0 + b.H * 0.24f, 21, 21, 0, true);
        b.Add(PropKind.ReactorDisc, x, b.Y1 - b.H * 0.24f, 21, 21, 0, true);
        b.Add(PropKind.Pipe, b.X0 + 1.2f, b.Mid.Y, 1.2f, b.H - 2, Down);
        b.Add(PropKind.Pipe, b.Mid.X, b.Y0 + 1.2f, b.W - 4, 1.0f, Right);
        b.Add(PropKind.Pipe, b.Mid.X, b.Y1 - 1.2f, b.W - 4, 1.0f, Right);
        b.Add(PropKind.Console, b.X1 - 3, b.Mid.Y - 6, 2.4f, 5, Left, true, true);
        b.Add(PropKind.Hazard, x, b.Mid.Y, b.W - 6, 6);
        b.Spot(b.X1 - 6, b.Mid.Y);
    }

    private static void Engineering(B b)
    {
        // a console horseshoe around a status table; green screens on the back wall
        b.Add(PropKind.WallScreen, b.Mid.X, b.Y0 + 0.6f, b.W - 8, 1.2f, Down);
        b.Add(PropKind.Console, b.Mid.X, b.Y0 + 5, 14, 2.6f, Up, true, true);
        b.Add(PropKind.Console, b.X0 + 4, b.Y0 + 11, 2.6f, 9, Left + Mathf.Pi, true, true);
        b.Add(PropKind.Console, b.X1 - 4, b.Y0 + 11, 2.6f, 9, Left, true);
        b.Add(PropKind.Desk, b.Mid.X, b.Mid.Y + 2, 9, 5, 0, true, true);
        b.Add(PropKind.Hazard, b.Mid.X, b.Y1 - 2.5f, b.W - 4, 2);
        b.Add(PropKind.Shelf, b.X0 + 1.4f, b.Y1 - 9, 2, 10, Right, true);
        b.Spot(b.Mid.X, b.Mid.Y + 8);
    }

    private static void LifeSupport(B b)
    {
        for (int i = 0; i < 3; i++) b.Add(PropKind.WallScreen, b.X0 + 7 + i * (b.W - 14) / 2f, b.Y0 + 0.6f, 9, 1.2f, Down);
        b.Add(PropKind.Console, b.Mid.X, b.Y0 + 6, b.W - 14, 2.6f, Up, true, true);
        b.Add(PropKind.AlgaeTank, b.Mid.X, b.Y1 - 3, b.W - 10, 4, 0, true);
        b.Add(PropKind.Pipe, b.X1 - 1.2f, b.Mid.Y, 1.1f, b.H - 4, Down);
        b.Spot(b.Mid.X, b.Mid.Y + 1);
    }

    private static void Coolant(B b)
    {
        for (int r = 0; r < 2; r++)
            for (int c = 0; c < 2; c++)
                b.Add(PropKind.Pump, b.X0 + 6 + c * (b.W - 12), b.Y0 + 8 + r * 13, 6, 6, 0, true);
        b.Add(PropKind.Pipe, b.Mid.X, b.Y0 + 8, b.W - 12, 1.2f, Right);
        b.Add(PropKind.Pipe, b.Mid.X, b.Y0 + 21, b.W - 12, 1.2f, Right);
    }

    private static void Fuel(B b)
    {
        float gx = (b.W - 10) / 2f;
        for (int r = 0; r < 2; r++)
            for (int c = 0; c < 3; c++)
                b.Add(PropKind.SphereTank, b.X0 + 5 + c * gx, b.Y0 + 8.5f + r * 15, 12, 12, 0, true);
        b.Add(PropKind.Pipe, b.Mid.X, b.Y0 + 1.4f, b.W - 4, 1.2f, Right);
        b.Add(PropKind.Pipe, b.X1 - 1.4f, b.Mid.Y, 1.2f, b.H - 4, Down);
        b.Add(PropKind.Pipe, b.Mid.X, b.Y0 + 16, b.W - 8, 0.9f, Right);
        b.Spot(b.Mid.X, b.Y1 - 3.5f);
    }

    private static void Armoury(B b)
    {
        for (int c = 0; c < 3; c++)
            for (int r = 0; r < 2; r++)
                b.Add(PropKind.WeaponRack, b.X0 + 5 + c * (b.W - 10) / 2f, b.Y0 + 12 + r * 11, 6, 6, 0.785f, true);
        b.Add(PropKind.Locker, b.X1 - 1.4f, b.Y1 - 6, 2.2f, 8, Left, true);
        b.Add(PropKind.Desk, b.X0 + 2, b.Y0 + 4, 2.6f, 5, Right, true, true);
        b.Spot(b.Mid.X, b.Y0 + 4);
    }

    private static void Fab(B b)
    {
        var c = b.Mid + new Vector2(0, -4);
        b.Add(PropKind.Pad, c.X, c.Y, 22, 16);
        b.Add(PropKind.ShipFrame, c.X, c.Y, 14, 7, Right, true);
        b.Add(PropKind.Arm, c.X - 10, c.Y - 7, 5, 5, 0.6f, true);
        b.Add(PropKind.Arm, c.X + 10, c.Y - 7, 5, 5, 2.5f, true);
        b.Add(PropKind.Arm, c.X - 10, c.Y + 7, 5, 5, -0.6f, true);
        b.Add(PropKind.Arm, c.X + 10, c.Y + 7, 5, 5, -2.5f, true);
        b.Add(PropKind.Console, b.X0 + 2, b.Y1 - 6, 2.6f, 6, Right, true, true);
        b.Add(PropKind.Shelf, b.X1 - 1.4f, b.Mid.Y, 2, b.H - 6, Left, true);
        b.Spot(c.X, b.Y1 - 3.5f);
    }

    private static void Cargo(B b)
    {
        float aisle = b.Room.DoorPos.X;
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 4; c++)
            {
                float x = b.X0 + 4 + c * (b.W - 8) / 3f;
                if (Mathf.Abs(x - aisle) < 6) x += x < aisle ? -3 : 3;
                b.Add(PropKind.Container, x, b.Y0 + 7 + r * 10, 9, 4.4f, 0, true);
            }
        b.Spot(aisle, b.Y0 + 4);
    }

    private static void Hangar(B b)
    {
        bool port = b.Room.Id == "hangar-port";
        float hullY = port ? b.Y0 : b.Y1;
        float d = port ? 1 : -1;
        b.Add(PropKind.Hazard, b.Mid.X, hullY + d * 1.2f, b.W - 4, 1.8f);
        for (int i = 0; i < 4; i++)
        {
            float x = b.X0 + 9 + i * (b.W - 18) / 3f;
            b.Add(PropKind.Pad, x, hullY + d * 10, 13, 13);
            b.Add(PropKind.Lander, x, hullY + d * 10, 9, 10, port ? Up : Down, true);
            if (i == 1 || i == 2) continue;
            b.Add(PropKind.Crate, x, hullY + d * 21, 4, 3.4f, 0, true);
        }
        b.Add(PropKind.Console, b.X1 - 3, hullY + d * 22, 2.6f, 5, Left, true, true);
        b.Spot(b.Room.DoorPos.X, hullY + d * 20);
    }

    private static void DryDock(B b)
    {
        b.Add(PropKind.Pad, b.Mid.X + 2, b.Mid.Y, b.W - 6, 20);
        b.Add(PropKind.ShipFrame, b.Mid.X + 3, b.Mid.Y, b.W - 10, 14, Right, true);
        b.Add(PropKind.Gantry, b.Mid.X - 6, b.Mid.Y, 2, 26, 0, true);
        b.Add(PropKind.Gantry, b.Mid.X + 10, b.Mid.Y, 2, 26, 0, true);
        b.Add(PropKind.Hazard, b.Mid.X + 2, b.Y0 + 3, b.W - 4, 2);
        b.Add(PropKind.Hazard, b.Mid.X + 2, b.Y1 - 3, b.W - 4, 2);
        b.Add(PropKind.Console, b.X0 + 2, b.Y0 + 8, 2.6f, 6, Right, true, true);
        b.Spot(b.X0 + 6, b.Y0 + 8);
    }

    private static void Tenders(B b)
    {
        b.Add(PropKind.Pad, b.Mid.X, b.Mid.Y, 14, 14);
        b.Add(PropKind.Lander, b.Mid.X - 1, b.Mid.Y + 1, 7, 7, Left, true);
        b.Add(PropKind.Shelf, b.X0 + 1.4f, b.Mid.Y, 2, b.H - 6, Right, true);
    }

    // ==================================================================== sub-levels

    private static void Crown(B b)
    {
        b.Add(PropKind.Seat, 4, 0, 4, 4, Right, true);
        b.Add(PropKind.Rug, 2, 0, 12, 12);
        b.Add(PropKind.Stair, -12, 0, 5, 5, Left);
        b.Spot(0.5f, 0);
    }

    private static void KeelCore(B b)
    {
        b.Add(PropKind.ReactorDisc, b.Mid.X + 6, b.Mid.Y, 11, 11, 0, true);
        b.Add(PropKind.Pipe, b.Mid.X, b.Y0 + 1, b.W - 4, 1, Right);
        b.Add(PropKind.Console, b.X0 + 3, b.Mid.Y, 2.6f, 5, Right, true, true);
        b.Spot(b.X0 + 8, b.Mid.Y);
    }

    private static void KeelEvac(B b)
    {
        b.Add(PropKind.Pad, b.Mid.X + 6, b.Mid.Y, 30, 12);
        b.Add(PropKind.ShipFrame, b.Mid.X + 6, b.Mid.Y, 24, 8, Right, true);
        b.Add(PropKind.Hazard, b.Mid.X + 6, b.Y1 - 1, 30, 1.6f);
        b.Spot(b.X0 + 8, b.Mid.Y);
    }

    private static void Ballast(B b)
    {
        for (int i = 0; i < 3; i++) b.Add(PropKind.Gantry, b.X0 + 5 + i * 9, b.Mid.Y, 2, b.H - 2, 0, true);
        b.Add(PropKind.Container, b.X1 - 5, b.Mid.Y, 6, 6, 0, true);
        b.Spot(b.X0 + 9.5f, b.Mid.Y);
    }

    private static void Generic(B b)
    {
        switch (b.Room.Deck.Number)
        {
            case 4: Store(b); break;
            case 3: Specimen(b); break;
            default: Utility(b); break;
        }
    }
}
