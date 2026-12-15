using System;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>One room of the Ark, seen from above: its floor rectangle, deck and interact spot.</summary>
public sealed record ArkRoom(string Id, string Name, string Use, Rect2 Area, bool Upper, Vector2 Spot, Color Tint);

/// <summary>
/// The fixed TOP-DOWN floor plans. Two decks share one coordinate space and one lift room at the origin;
/// only one deck is shown at a time. Bow is +x. Corridors (90 wide) run from the lift room to each room.
/// Upper (command): comms west, map room north, bridge east.
/// Lower (science and life): hangar west, research lab north, Great Grove east, Cradle bay south.
/// </summary>
public static class ArkLayout
{
    public const float Wall = 18f;
    public const float BodyRadius = 14f;
    public const float SpotRadius = 75f;

    public static readonly Rect2 Lift = new(-90, -90, 180, 180);
    public static readonly Vector2 LiftSpot = Vector2.Zero;
    public static readonly Vector2 PlayerStart = new(-195, 490);

    private static readonly Rect2 West = new(-390, -45, 300, 90);
    private static readonly Rect2 East = new(90, -45, 300, 90);
    private static readonly Rect2 North = new(-45, -290, 90, 200);
    private static readonly Rect2 South = new(-45, 90, 90, 200);

    public static readonly Rect2[] UpperCorridors = { West, East, North };
    public static readonly Rect2[] LowerCorridors = { West, East, North, South };

    public static readonly ArkRoom[] Rooms =
    {
        new("comms", "COMMS", "comms", new Rect2(-950, -230, 560, 460), true, new Vector2(-840, 0), new Color("101c2a")),
        new("map", "MAP ROOM", "the map room", new Rect2(-360, -750, 720, 460), true, new Vector2(0, -430), new Color("0f1a2c")),
        new("bridge", "BRIDGE", "the bridge", new Rect2(390, -250, 620, 500), true, new Vector2(850, 0), new Color("161d29")),
        new("hangar", "HANGAR", "the hangar", new Rect2(-1050, -260, 660, 520), false, new Vector2(-670, -115), new Color("15181d")),
        new("lab", "RESEARCH LAB", "the research lab", new Rect2(-330, -720, 660, 430), false, new Vector2(0, -440), new Color("101d26")),
        new("cradle", "CRADLE BAY", "the Cradle bay", new Rect2(-330, 290, 660, 430), false, new Vector2(160, 585), new Color("171a24")),
        new("grove", "THE GREAT GROVE", "the Great Grove", new Rect2(390, -300, 900, 600), false, new Vector2(770, 0), new Color("0b1a1a")),
    };

    /// <summary>Solid furniture, per deck.</summary>
    public static readonly (bool Upper, Rect2 Rect)[] Blockers =
    {
        (true, new Rect2(-930, -120, 50, 240)),    // comms console bank
        (true, new Rect2(-640, -180, 80, 80)),     // comms dish
        (true, new Rect2(-700, 150, 160, 50)),     // comms signal table
        (true, new Rect2(-70, -610, 140, 140)),    // map table
        (true, new Rect2(-300, -740, 200, 36)),    // map chart desks
        (true, new Rect2(100, -740, 200, 36)),
        (true, new Rect2(900, -110, 50, 220)),     // bridge helm
        (true, new Rect2(520, -240, 260, 40)),     // bridge stations
        (true, new Rect2(520, 200, 260, 40)),
        (false, new Rect2(-960, -190, 240, 150)),  // hangar Descender
        (false, new Rect2(-520, 170, 90, 70)),     // hangar crates
        (false, new Rect2(-60, -580, 120, 90)),    // lab analyser
        (false, new Rect2(-300, -710, 220, 40)),   // lab benches
        (false, new Rect2(80, -710, 220, 40)),
        (false, new Rect2(-320, -600, 40, 180)),
        (false, new Rect2(-250, 400, 110, 50)),    // cradle slab
        (false, new Rect2(-300, 630, 600, 80)),    // cradle pods
        (false, new Rect2(820, -20, 40, 40)),      // grove plinth
    };

    public static ArkRoom Room(string id) => Array.Find(Rooms, r => r.Id == id)!;
    public static Rect2[] Corridors(bool upper) => upper ? UpperCorridors : LowerCorridors;

    /// <summary>True if a body of <see cref="BodyRadius"/> may stand at the point on that deck.</summary>
    public static bool Walkable(Vector2 p, bool upper)
    {
        foreach (var b in Blockers)
            if (b.Upper == upper && b.Rect.Grow(BodyRadius - 2).HasPoint(p)) return false;
        if (Lift.Grow(-BodyRadius).HasPoint(p)) return true;
        foreach (var c in Corridors(upper))
        {
            // shrink across the width, extend along the length so it overlaps the rooms it joins
            var pass = c.Size.X > c.Size.Y
                ? new Rect2(c.Position.X - 20, c.Position.Y + BodyRadius, c.Size.X + 40, c.Size.Y - BodyRadius * 2)
                : new Rect2(c.Position.X + BodyRadius, c.Position.Y - 20, c.Size.X - BodyRadius * 2, c.Size.Y + 40);
            if (pass.HasPoint(p)) return true;
        }
        foreach (var r in Rooms)
            if (r.Upper == upper && r.Area.Grow(-BodyRadius).HasPoint(p)) return true;
        return false;
    }

    /// <summary>The room, lift or corridor rectangle the point is in, or null.</summary>
    public static Rect2? AreaAt(Vector2 p, bool upper)
    {
        foreach (var r in Rooms)
            if (r.Upper == upper && r.Area.HasPoint(p)) return r.Area;
        if (Lift.HasPoint(p)) return Lift;
        foreach (var c in Corridors(upper))
            if (c.Grow(Wall).HasPoint(p)) return c;
        return null;
    }

    public static ArkRoom? RoomAt(Vector2 p, bool upper)
    {
        foreach (var r in Rooms)
            if (r.Upper == upper && r.Area.HasPoint(p)) return r;
        return null;
    }
}

/// <summary>Input actions and small drawing helpers shared by the hub and the opening.</summary>
public static class ArkUtil
{
    public static readonly Color AtlasLight = G.Bronze.Lerp(Colors.White, 0.62f);

    public static void EnsureInput()
    {
        Add("ark_left", Key.A, Key.Left);
        Add("ark_right", Key.D, Key.Right);
        Add("ark_up", Key.W, Key.Up);
        Add("ark_down", Key.S, Key.Down);
        Add("ark_interact", Key.E, Key.Enter, Key.KpEnter);
    }

    private static void Add(string name, params Key[] keys)
    {
        if (InputMap.HasAction(name)) return;
        InputMap.AddAction(name);
        foreach (var k in keys)
            InputMap.ActionAddEvent(name, new InputEventKey { PhysicalKeycode = k });
    }

    /// <summary>A soft round glow made of stacked translucent discs.</summary>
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
        try
        {
            var img = node.GetViewport().GetTexture()?.GetImage();
            if (img != null && !img.IsEmpty()) img.SavePng(path);
            else GD.Print("Ark debug shot: no image available (headless?)");
        }
        catch (Exception e)
        {
            GD.Print($"Ark debug shot failed: {e.Message}");
        }
        node.GetTree().Quit();
    }
}
