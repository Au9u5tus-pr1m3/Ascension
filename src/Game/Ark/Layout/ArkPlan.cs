using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Ascension.Game.Ark.Layout;

/// <summary>Which wall of a room something sits on. Port is -y (screen top), bow is +x (screen right).</summary>
public enum WallSide { Port, Starboard, Stern, Bow }

/// <summary>One room, read from data/ark_layout.json (all values in units; 1 unit is about one step).</summary>
public sealed class RoomPlan
{
    public const float Wall = 1f;

    public string Id = "", Name = "", Kind = "filler";
    public string? Panel, LockedUntil, Notes;
    public bool HullWindow;
    public Rect2 Rect;
    public DeckPlan Deck = null!;

    // derived by ArkPlan
    public Vector2 DoorPos;
    public WallSide DoorSide;          // which wall of THIS room the door is in
    public float DoorWidth = 3f;
    public string DoorTo = "spine"; // "spine" or a neighbour room id
    public Vector2 Spot;            // interact spot (panel console, place centre)
    public WallSide WindowSide;
    public bool Round;              // crown
    public List<Prop> Props = new();

    public Rect2 Inner => Rect.Grow(-Wall);
    public Vector2 Center => Rect.GetCenter();
    public bool IsPanel => Kind == "panel" || (Kind == "locked" && Panel != null);
    public bool IsLocked => Kind == "locked";
    public bool IsFiller => Kind == "filler";
    /// <summary>Unit vector from the door into the room.</summary>
    public Vector2 DoorInward => DoorSide switch
    {
        WallSide.Port => new Vector2(0, 1),
        WallSide.Starboard => new Vector2(0, -1),
        WallSide.Stern => new Vector2(1, 0),
        _ => new Vector2(-1, 0),
    };
    public bool DoorHorizontal => DoorSide is WallSide.Port or WallSide.Starboard; // the door lies along x
}

public sealed record TramStation(string Id, string Name, float X);

public sealed class TramPlan
{
    public float LaneY0, LaneY1, X0, X1;
    public List<TramStation> Stations = new();
    public float LaneY => (LaneY0 + LaneY1) / 2f;
}

public sealed record LiftPlan(string Id, string Name, float X);

/// <summary>A walkable level: one of the four decks, or a sub-level (crown, keel).</summary>
public sealed class DeckPlan
{
    public string Id = "";
    public int Number;           // 1-4 for decks; 0 crown, 5 keel
    public string Name = "";
    public Color Accent;
    public float X0, X1, HalfWidth;
    public List<RoomPlan> Rooms = new();
    public float SpineX0, SpineX1, SpineTop, SpineBottom;
    public TramPlan? Tram;
    public bool IsSub;
    public List<LiftPlan> Lifts = new();
    public bool HasCore = true;
    public float[] Hatches = Array.Empty<float>();

    public string Title => IsSub ? Name : $"Deck {Number}: {Name}";
    public Rect2 Spine => new(SpineX0, SpineTop, SpineX1 - SpineX0, SpineBottom - SpineTop);
    public Rect2 Bounds => new(X0 - 14, -HalfWidth - 6, X1 - X0 + 40, HalfWidth * 2 + 12);
    public RoomPlan? Room(string id) => Rooms.FirstOrDefault(r => r.Id == id);
    public RoomPlan? RoomAt(Vector2 p) => Rooms.FirstOrDefault(r => r.Round ? p.DistanceTo(r.Center) <= r.Rect.Size.X / 2 : r.Rect.HasPoint(p));
}

/// <summary>
/// The whole ship, built at runtime from data/ark_layout.json (the single source of truth: edit the file to change the ship).
/// Doors, spine extents and interact spots are derived here; furniture comes from <see cref="ArkProps"/>.
/// </summary>
public sealed class ArkPlan
{
    public const float U = 10f; // pixels per unit at zoom 1

    public float SpineHalf = 4f;
    public float WalkSpeed = 5f;
    public float LiftSize = 8f;
    public List<LiftPlan> Lifts = new();
    public Vector2 Core = new(190, 14);
    public float CoreRadius = 9f;
    public float[] Hatches = Array.Empty<float>();
    public List<DeckPlan> Decks = new();
    public DeckPlan Crown = null!, Keel = null!;
    public List<string> KeelRooms = new();
    public string CrownNotes = "", CanopyReach = "";

    public IEnumerable<DeckPlan> AllLevels => Decks.Append(Crown).Append(Keel);
    public DeckPlan Deck(int number) => Decks.First(d => d.Number == number);
    public DeckPlan? Level(string id) => AllLevels.FirstOrDefault(d => d.Id == id);

    private static ArkPlan? _cached;
    public static ArkPlan Get() => _cached ??= Load(G.ReadText("res://data/ark_layout.json"));

    public static ArkPlan Load(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) throw new InvalidOperationException("data/ark_layout.json is missing");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var plan = new ArkPlan();
        if (root.TryGetProperty("spine", out var spine)) plan.SpineHalf = F(spine, "half_width", 4);
        plan.WalkSpeed = F(root, "walk_speed_units_per_s", 5);
        plan.LiftSize = F(root, "lift_size", 8);
        if (root.TryGetProperty("lifts", out var lifts))
            foreach (var l in lifts.EnumerateArray())
                plan.Lifts.Add(new LiftPlan(S(l, "id"), S(l, "name"), F(l, "x", 0)));
        if (root.TryGetProperty("mind_core", out var core))
        {
            plan.Core = new Vector2(F(core, "x", 190), F(core, "y", 14));
            plan.CoreRadius = F(core, "radius", 9);
        }
        if (root.TryGetProperty("sub_levels", out var subs))
            foreach (var s in subs.EnumerateArray())
            {
                var id = S(s, "id");
                if (id == "crawlways" && s.TryGetProperty("hatches_x", out var hx))
                    plan.Hatches = hx.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray();
                if (id == "keel" && s.TryGetProperty("rooms", out var kr))
                    plan.KeelRooms = kr.EnumerateArray().Select(v => v.GetString() ?? "").ToList();
                if (id == "crown") plan.CrownNotes = S(s, "notes");
                if (id == "canopy") plan.CanopyReach = S(s, "reached_by");
            }

        foreach (var d in root.GetProperty("decks").EnumerateArray())
        {
            var deck = new DeckPlan
            {
                Id = S(d, "id"),
                Number = (int)F(d, "number", 1),
                Name = S(d, "name"),
                Accent = new Color(S(d, "accent", "#c08a4a")),
                Lifts = plan.Lifts,
                Hatches = plan.Hatches,
            };
            var hull = d.GetProperty("hull");
            deck.X0 = F(hull, "x0", 0); deck.X1 = F(hull, "x1", 400); deck.HalfWidth = F(hull, "half_width", 40);
            foreach (var r in d.GetProperty("rooms").EnumerateArray())
            {
                deck.Rooms.Add(new RoomPlan
                {
                    Id = S(r, "id"),
                    Name = S(r, "name"),
                    Kind = S(r, "kind", "filler"),
                    Panel = r.TryGetProperty("panel", out var p) ? p.GetString() : null,
                    LockedUntil = r.TryGetProperty("locked_until", out var lu) ? lu.GetString() : null,
                    Notes = r.TryGetProperty("notes", out var n) ? n.GetString() : null,
                    HullWindow = r.TryGetProperty("hull_window", out var hw) && hw.ValueKind == JsonValueKind.True,
                    Rect = new Rect2(F(r, "x", 0), F(r, "y", 0), F(r, "w", 10), F(r, "h", 10)),
                    Deck = deck,
                });
            }
            if (d.TryGetProperty("tram", out var tram))
            {
                var lane = tram.GetProperty("lane");
                deck.Tram = new TramPlan
                {
                    LaneY0 = F(lane, "y0", -10), LaneY1 = F(lane, "y1", -4),
                    X0 = F(tram, "x0", deck.X0), X1 = F(tram, "x1", deck.X1),
                    Stations = tram.GetProperty("stations").EnumerateArray()
                        .Select(s => new TramStation(S(s, "id"), S(s, "name"), F(s, "x", 0))).ToList(),
                };
            }
            plan.Derive(deck);
            plan.Decks.Add(deck);
        }
        plan.Decks.Sort((a, b) => a.Number.CompareTo(b.Number));
        plan.BuildCrown();
        plan.BuildKeel();
        foreach (var level in plan.AllLevels)
            foreach (var r in level.Rooms)
                r.Props = ArkProps.For(r);
        return plan;
    }

    private static float F(JsonElement e, string name, float fallback)
    {
        if (!e.TryGetProperty(name, out var v)) return fallback;
        return v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble()
            : float.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : fallback;
    }

    private static string S(JsonElement e, string name, string fallback = "") =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? fallback : fallback;

    /// <summary>Spine extents, doors, windows and spots for one deck.</summary>
    private void Derive(DeckPlan deck)
    {
        float h = SpineHalf;
        deck.SpineTop = -h;
        deck.SpineBottom = h;
        if (deck.Tram != null)
        {
            deck.SpineTop = Mathf.Min(deck.SpineTop, deck.Tram.LaneY0);
            deck.SpineBottom = Mathf.Max(deck.SpineBottom, deck.Tram.LaneY1);
        }
        float mid = (deck.X0 + deck.X1) / 2f;
        deck.SpineX0 = deck.X0 + 2;
        deck.SpineX1 = deck.X1 - 2;
        foreach (var r in deck.Rooms.Where(Spans))
        {
            if (r.Center.X > mid) deck.SpineX1 = Mathf.Min(deck.SpineX1, r.Rect.Position.X);
            else deck.SpineX0 = Mathf.Max(deck.SpineX0, r.Rect.End.X);
        }

        foreach (var r in deck.Rooms)
        {
            var rc = r.Rect;
            r.DoorWidth = Mathf.Clamp(Mathf.Min(rc.Size.X, rc.Size.Y) * 0.22f, 3f, 5f);
            if (Spans(r))
            {
                bool bowSide = r.Center.X > mid;
                r.DoorSide = bowSide ? WallSide.Stern : WallSide.Bow;
                r.DoorPos = new Vector2(bowSide ? rc.Position.X : rc.End.X, 0);
                r.DoorWidth = Mathf.Min(6f, deck.SpineBottom - deck.SpineTop - 1);
                r.DoorPos.Y = (deck.SpineTop + deck.SpineBottom) / 2f;
            }
            else if (Mathf.Abs(rc.End.Y - deck.SpineTop) < 0.6f)
            {
                r.DoorSide = WallSide.Starboard;
                r.DoorPos = new Vector2(DoorX(deck, rc), rc.End.Y);
            }
            else if (Mathf.Abs(rc.Position.Y - deck.SpineBottom) < 0.6f)
            {
                r.DoorSide = WallSide.Port;
                r.DoorPos = new Vector2(DoorX(deck, rc), rc.Position.Y);
            }
            else
            {
                // reached through a neighbour that shares a wall
                RoomPlan? best = null;
                float bestOverlap = 0;
                WallSide side = WallSide.Port;
                Vector2 pos = rc.GetCenter();
                foreach (var o in deck.Rooms)
                {
                    if (o == r) continue;
                    var oc = o.Rect;
                    float ox = Mathf.Min(rc.End.X, oc.End.X) - Mathf.Max(rc.Position.X, oc.Position.X);
                    float oy = Mathf.Min(rc.End.Y, oc.End.Y) - Mathf.Max(rc.Position.Y, oc.Position.Y);
                    void Try(float overlap, WallSide s, Vector2 p)
                    {
                        if (overlap > bestOverlap + 0.01f) { bestOverlap = overlap; best = o; side = s; pos = p; }
                    }
                    float cx = (Mathf.Max(rc.Position.X, oc.Position.X) + Mathf.Min(rc.End.X, oc.End.X)) / 2;
                    float cy = (Mathf.Max(rc.Position.Y, oc.Position.Y) + Mathf.Min(rc.End.Y, oc.End.Y)) / 2;
                    if (Mathf.Abs(oc.End.Y - rc.Position.Y) < 0.6f && ox > 3) Try(ox, WallSide.Port, new Vector2(cx, rc.Position.Y));
                    if (Mathf.Abs(oc.Position.Y - rc.End.Y) < 0.6f && ox > 3) Try(ox, WallSide.Starboard, new Vector2(cx, rc.End.Y));
                    if (Mathf.Abs(oc.End.X - rc.Position.X) < 0.6f && oy > 3) Try(oy, WallSide.Stern, new Vector2(rc.Position.X, cy));
                    if (Mathf.Abs(oc.Position.X - rc.End.X) < 0.6f && oy > 3) Try(oy, WallSide.Bow, new Vector2(rc.End.X, cy));
                }
                r.DoorSide = side;
                r.DoorPos = pos;
                r.DoorTo = best?.Id ?? "spine";
            }

            // window side: the room edge closest to the hull
            float dPort = rc.Position.Y + deck.HalfWidth;
            float dStbd = deck.HalfWidth - rc.End.Y;
            float dBow = deck.X1 - rc.End.X;
            float dStern = rc.Position.X - deck.X0;
            float m = Mathf.Min(Mathf.Min(dPort, dStbd), Mathf.Min(dBow, dStern));
            r.WindowSide = Spans(r) ? (r.Center.X > mid ? WallSide.Bow : WallSide.Stern) : m == dBow ? WallSide.Bow : m == dPort ? WallSide.Port : m == dStbd ? WallSide.Starboard : WallSide.Stern;
            r.Spot = r.Center;
        }
    }

    private bool Spans(RoomPlan r) => r.Rect.Position.Y < -SpineHalf + 0.1f && r.Rect.End.Y > SpineHalf - 0.1f;

    /// <summary>Door x for a spine-side room: its centre, nudged off lift pads and hatches.</summary>
    private float DoorX(DeckPlan deck, Rect2 rc)
    {
        float x = rc.GetCenter().X;
        return Mathf.Clamp(x, rc.Position.X + 3, rc.End.X - 3);
    }

    private void BuildCrown()
    {
        Crown = new DeckPlan
        {
            Id = "crown", Number = 0, Name = "Observation crown", Accent = new Color("c08a4a"), IsSub = true,
            X0 = -20, X1 = 20, HalfWidth = 20, HasCore = false,
            SpineX0 = -16, SpineX1 = -10, SpineTop = -2, SpineBottom = 2,
        };
        Crown.Rooms.Add(new RoomPlan
        {
            Id = "crown", Name = "Observation crown", Kind = "place", Notes = CrownNotes, Rect = new Rect2(-17, -17, 34, 34),
            Deck = Crown, Round = true, HullWindow = true, DoorSide = WallSide.Stern, DoorPos = new Vector2(-17, 0), Spot = new Vector2(3, 0),
        });
    }

    private void BuildKeel()
    {
        Keel = new DeckPlan
        {
            Id = "keel", Number = 5, Name = "Keel level", Accent = new Color("c0603a"), IsSub = true,
            X0 = 36, X1 = 160, HalfWidth = 22, HasCore = false,
            Lifts = new List<LiftPlan> { Lifts.FirstOrDefault() ?? new LiftPlan("lift-stern", "Stern lift", 60) },
        };
        var names = KeelRooms.Count >= 3 ? KeelRooms : new List<string> { "Reactor core access", "Emergency evacuation ship bay", "Ballast and structural spine" };
        Keel.Rooms.Add(new RoomPlan { Id = "keel-core", Name = names[0], Kind = "place", Rect = new Rect2(72, -20, 40, 16), Deck = Keel });
        Keel.Rooms.Add(new RoomPlan { Id = "keel-evac", Name = names[1], Kind = "place", Rect = new Rect2(72, 4, 76, 16), Deck = Keel, HullWindow = true });
        Keel.Rooms.Add(new RoomPlan { Id = "keel-ballast", Name = names[2], Kind = "place", Rect = new Rect2(114, -20, 34, 16), Deck = Keel });
        Derive(Keel);
        Keel.SpineX1 = 150;
    }
}
