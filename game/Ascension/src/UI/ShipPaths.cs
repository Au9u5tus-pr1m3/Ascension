using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>The walkable lines of the ship in world space, and the way along them from where he stands to where he is wanted. Both maps draw from here.</summary>
public static class ShipPaths
{
    static readonly Dictionary<string, Vector2[]> _lines = new(); static Ark? _of; static int _count;
    /// <summary>What each place is called on the maps. Junctions have no name of their own.</summary>
    public static readonly Dictionary<string, string> Names = new()
    {
        ["glass_bridge"] = "Bridge", ["crown"] = "Crown", ["mind_archive"] = "Mind archive", ["fibre_arch"] = "Fibre arch", ["gyroscope"] = "Gyroscope", ["switchgear"] = "Switchgear", ["magnetic_spine"] = "Magnetic spine", ["reactor_shield"] = "Reactor shield", ["cabin"] = "Your cabin", ["airlock"] = "Airlock", ["lab_windows"] = "Lab",
        ["seed_vault"] = "Seed vault", ["grove"] = "Grove", ["waking_pod"] = "Pod", ["fabrication"] = "Fabrication", ["scrap_recovery"] = "Scrap recovery", ["crawler_bay"] = "Crawler bay", ["hangar"] = "Hangar", ["heat_exchange"] = "Heat exchange", ["fuel_tanks"] = "Fuel tanks", ["stacks_p"] = "Stacks", ["stacks_s"] = "Stacks", ["gallery_p"] = "Port gallery", ["gallery_s"] = "Starboard gallery",
    };
    /// <summary>A name for anywhere he can stand, for the line under the small map.</summary>
    public static string Called(string key) => Names.TryGetValue(key, out var n) ? n : key switch { "approach" => "Way to the bridge", "cabin_passage" => "Cabin passage", "J1" => "Forward junction", "J2" => "Middle junction", "J3" => "After junction", "P1" => "Port side, forward", "P2" => "Port side, middle", "P3" => "Port side, aft", "S1" => "Starboard side, forward", "S2" => "Starboard side, middle", "S3" => "Starboard side, aft", _ when key.StartsWith("bridge_") => "Hull crossing", _ when key.StartsWith("core_") => "Core crossing", _ => "" };

    static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    /// <summary>The middle line of one place, in world x and z, from its near end to its far end.</summary>
    public static Vector2[] Line(string key)
    {
        if (Ark.I is not { } ark) return []; if (_of != ark || _count != ark.Places.Count) { _of = ark; _count = ark.Places.Count; _lines.Clear(); }
        return _lines.TryGetValue(key, out var hit) ? hit : ark.Places.TryGetValue(key, out var m) ? _lines[key] = Make(m) : [];
    }
    // apart from Line, which is asked a hundred times a frame and must leave nothing behind for the garbage collector
    static Vector2[] Make(ArkModule m)
    {
        var g = m.GlobalTransform; Vector2[] pts;
        if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var v) && v.ValueKind == JsonValueKind.Array) pts = v.EnumerateArray().Select(q => Flat(g * new Vector3((float)q[0].GetDouble(), 0, (float)q[1].GetDouble()))).ToArray();
        else pts = m.Id switch
        {
            "glass_bridge" => new[] { Flat(g.Origin), Flat(g * new Vector3(0, 0, -25)) }, "node" => new[] { Flat(g.Origin) }, "crown" => new[] { Flat(g.Origin) },
            "cabin" => new[] { Flat(g * new Vector3(0, 0, 7)), Flat(g * new Vector3(-4.5f, 0, 7)) }, "waking_pod" => new[] { Flat(g.Origin), Flat(g * new Vector3(0, 0, -4)) }, _ => new[] { Flat(g.Origin), Flat(g * new Vector3(0, 0, Mathf.Max(m.Length, 4))) },
        };
        return pts;
    }
    /// <summary>Where in a place he is wanted: the thing to use there, or its middle.</summary>
    public static Vector2 Goal(string key)
    {
        if (Ark.I is not { } ark || !ark.Places.TryGetValue(key, out var m)) return Vector2.Zero; foreach (var u in key switch { "cabin" => new[] { "use_bunk" }, "glass_bridge" => new[] { "use_chair" }, "crown" => new[] { "use_ear" }, "lab_windows" => new[] { "use_table", "use_lab" }, "fibre_arch" => new[] { "use_fibre" }, "gyroscope" => new[] { "use_gyro" }, "heat_exchange" => new[] { "use_heat" }, _ => new[] { "use_" + key, "use_plant" } }) if (m.Mark(u) != null) return Flat(m.At(u).Origin);
        var l = Line(key); return l.Length == 0 ? Flat(m.GlobalPosition) : l[l.Length / 2];
    }

    /// <summary>The way from a point to a place, following the paths. Empty when there is none.</summary>
    public static List<Vector2> Way(Vector3 from, string goal)
    {
        var way = new List<Vector2> { Flat(from) }; if (Ark.I is not { } ark || goal == "" || ark.Here == "") return new(); var stops = Ark.Route(ark.Here, goal); if (stops.Count == 0) return new();
        for (int i = 0; i < stops.Count; i++)
        {
            var l = Line(stops[i]); if (l.Length == 0) continue; bool last = i == stops.Count - 1; Vector2 aim = last ? Goal(goal) : Near(Line(stops[i + 1]), way[^1], l);
            int a = Closest(l, way[^1]), b = Closest(l, aim); if (i == 0 && l.Length > 1) a = b > a ? Math.Min(a + 1, b) : b < a ? Math.Max(a - 1, b) : a;
            for (int k = a; ; k += Math.Sign(b - a)) { way.Add(l[k]); if (k == b) break; }
            if (last && aim.DistanceTo(way[^1]) > 0.3f) way.Add(aim);
        }
        return way;
    }
    // the end of the next stretch that touches this one
    static Vector2 Near(Vector2[] next, Vector2 fallback, Vector2[] mine) { if (next.Length == 0) return fallback; Vector2 best = next[0]; float bd = float.MaxValue; foreach (var n in new[] { next[0], next[^1], next[next.Length / 2] }) foreach (var m in mine) { float d = n.DistanceTo(m); if (d < bd) { bd = d; best = n; } } return best; }
    static int Closest(Vector2[] l, Vector2 p) { int b = 0; for (int i = 1; i < l.Length; i++) if (l[i].DistanceSquaredTo(p) < l[b].DistanceSquaredTo(p)) b = i; return b; }
    public static float Length(List<Vector2> w) { float s = 0; for (int i = 1; i < w.Count; i++) s += w[i].DistanceTo(w[i - 1]); return s; }
}
