using Godot;

namespace Ascension;

/// <summary>Builds the ship from the map, hides what Noah cannot see, and lights the way for him.</summary>
public partial class Ark : Node3D
{
    public static Ark? I { get; private set; }
    public sealed record Slot(string Key, string Id, Vector3 At, float Yaw, float Length, string[] Next);

    /// <summary>The map in docs/build/PLAN.md. Keys are places, ids are models.</summary>
    public static readonly Slot[] Map =
    {
        new("glass_bridge", "glass_bridge", new(0, 0, -8), 0, 28, ["approach"]),
        new("approach", "approach", new(0, 0, -8), 0, 6, ["glass_bridge", "J1", "crown"]),
        new("crown", "crown", new(0, 5.2f, -5), 0, 6, ["approach"]),
        new("J1", "node", new(0, 0, 0), 0, 4, ["approach", "mind_archive", "bridge_p1", "bridge_s1"]),
        new("mind_archive", "mind_archive", new(0, 0, 2), 0, 22, ["J1", "fibre_arch"]),
        new("fibre_arch", "fibre_arch", new(0, 0, 24), 0, 22, ["mind_archive", "J2"]),
        new("J2", "node", new(0, 0, 48), 0, 4, ["fibre_arch", "gyroscope", "core_p2", "core_s2"]),
        new("gyroscope", "gyroscope", new(0, 0, 50), 0, 14, ["J2", "switchgear"]),
        new("switchgear", "switchgear", new(0, 0, 64), 0, 14, ["gyroscope", "magnetic_spine"]),
        new("magnetic_spine", "magnetic_spine", new(0, 0, 78), 0, 16, ["switchgear", "J3"]),
        new("J3", "node", new(0, 0, 96), 0, 4, ["magnetic_spine", "reactor_shield", "bridge_p3", "fuel_tanks"]),
        new("reactor_shield", "reactor_shield", new(0, 0, 98), 0, 8, ["J3"]),
        new("P1", "node", new(-26, 0, 0), 0, 4, ["bridge_p1", "cabin_passage"]),
        new("cabin_passage", "cabin_passage", new(-26, 0, 2), 0, 14, ["P1", "airlock", "cabin"]),
        new("cabin", "cabin", new(-26, 0, 2), 0, 14, ["cabin_passage"]),
        new("airlock", "airlock", new(-26, 0, 16), 0, 14, ["cabin_passage", "lab_windows"]),
        new("lab_windows", "lab_windows", new(-26, 0, 30), 0, 16, ["airlock", "P2"]),
        new("P2", "node", new(-26, 0, 48), 0, 4, ["lab_windows", "seed_vault", "core_p2"]),
        new("seed_vault", "seed_vault", new(-26, 0, 50), 0, 16, ["P2", "grove"]),
        new("grove", "grove", new(-26, 0, 66), 0, 28, ["seed_vault", "P3"]),
        new("P3", "node", new(-26, 0, 96), 0, 4, ["grove", "bridge_p3"]),
        new("S1", "node", new(26, 0, 0), 0, 4, ["bridge_s1", "fabrication", "waking_pod"]),
        new("waking_pod", "waking_pod", new(26, 0, -2), 0, 5, ["S1"]),
        new("fabrication", "fabrication", new(26, 0, 2), 0, 22, ["S1", "scrap_recovery"]),
        new("scrap_recovery", "scrap_recovery", new(26, 0, 24), 0, 22, ["fabrication", "S2"]),
        new("S2", "node", new(26, 0, 48), 0, 4, ["scrap_recovery", "crawler_bay", "core_s2"]),
        new("crawler_bay", "crawler_bay", new(26, 0, 50), 0, 14, ["S2", "hangar"]),
        new("hangar", "hangar", new(26, 0, 64), 0, 16, ["crawler_bay", "heat_exchange"]),
        new("heat_exchange", "heat_exchange", new(26, 0, 80), 0, 14, ["hangar", "S3"]),
        new("S3", "node", new(26, 0, 96), 0, 4, ["heat_exchange", "fuel_tanks"]),
        new("bridge_p1", "hull_bridge", new(-2, 0, 0), -90, 22, ["J1", "P1"]),
        new("bridge_s1", "hull_bridge", new(2, 0, 0), 90, 22, ["J1", "S1"]),
        new("bridge_p3", "hull_bridge", new(-2, 0, 96), -90, 22, ["J3", "P3"]),
        new("core_p2", "core_bridge", new(-2, 0, 48), -90, 22, ["J2", "P2"]),
        new("core_s2", "core_bridge", new(2, 0, 48), 90, 22, ["J2", "S2"]),
        new("fuel_tanks", "fuel_tanks", new(2, 0, 96), 90, 22, ["J3", "S3"]),
    };

    public readonly Dictionary<string, ArkModule> Places = new();
    static readonly Dictionary<string, Slot> Slots = Map.ToDictionary(s => s.Key);
    /// <summary>Where Noah is now.</summary>
    public string Here { get; private set; } = "";
    /// <summary>Where the lamps should lead, or empty.</summary>
    public string Goal { get; set; } = "";
    /// <summary>Ways that are shut for now, as pairs of places.</summary>
    public static readonly List<(string, string)> ClosedWays = new();
    public List<(string, string)> Closed => ClosedWays;
    public event Action<string>? Entered;
    float _wave;

    public override void _EnterTree() { I = this; ClosedWays.Clear(); }
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        var only = Shot.I.Arg("only") is { Length: > 0 } o ? o.Split(',') : null;
        foreach (var s in Map)
        {
            if (only != null && !only.Contains(s.Key)) continue;
            var m = ArkModule.Create(s.Id); m.Name = s.Key; m.Position = s.At; m.RotationDegrees = new Vector3(0, s.Yaw, 0); AddChild(m); Places[s.Key] = m;
        }
    }

    /// <summary>Which place a point is in.</summary>
    public string Locate(Vector3 p)
    {
        string best = ""; float bd = float.MaxValue;
        foreach (var s in Map)
        {
            var l = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)), s.At).AffineInverse() * p;
            float half = s.Id switch { "glass_bridge" => 8, "grove" => 4, "node" => 2, "crown" => 3, "waking_pod" => 3, _ => 2.2f };
            (float z0, float z1) = s.Id switch { "node" => (-2f, 2f), "glass_bridge" => (-28f, 0f), "waking_pod" => (-6f, 0f), "crown" => (-3f, 3f), _ => (0f, s.Length) };
            float dz = Mathf.Max(0, Mathf.Max(z0 - l.Z, l.Z - z1)), dx = Mathf.Max(0, Mathf.Abs(l.X) - half);
            if (s.Id == "cabin") { dx = l.X < -1.9f ? Mathf.Max(0, -9.5f - l.X) : 99; }
            float dy = Mathf.Abs(l.Y) > 3f ? 50 : 0;
            float dd = dx * dx + dz * dz + dy; if (dd < bd) { bd = dd; best = s.Key; }
        }
        return best;
    }

    public override void _Process(double delta)
    {
        if (Noah.I == null || !IsInstanceValid(Noah.I)) return;
        var here = Locate(Noah.I.GlobalPosition);
        if (here != Here) { Here = here; Reveal(); Entered?.Invoke(here); }
        Lead((float)delta);
    }

    void Reveal()
    {
        var near = new HashSet<string> { Here }; foreach (var n in Slots[Here].Next) near.Add(n);
        var seen = new HashSet<string>(near); foreach (var n in near.ToArray()) foreach (var q in Slots[n].Next) seen.Add(q);
        foreach (var (k, m) in Places) m.SetNear(near.Contains(k), seen.Contains(k));
    }

    /// <summary>Shortest way from one place to another.</summary>
    public static List<string> Route(string from, string to)
    {
        if (!Slots.ContainsKey(from) || !Slots.ContainsKey(to)) return new(); var prev = new Dictionary<string, string> { [from] = "" }; var q = new Queue<string>(); q.Enqueue(from);
        while (q.Count > 0) { var c = q.Dequeue(); if (c == to) break; foreach (var n in Slots[c].Next) if (!ClosedWays.Contains((c, n)) && !ClosedWays.Contains((n, c)) && prev.TryAdd(n, c)) q.Enqueue(n); }
        var r = new List<string>(); if (!prev.ContainsKey(to)) return r;
        for (var c = to; c != ""; c = prev[c]) r.Add(c); r.Reverse(); return r;
    }

    // Lamps ahead of Noah brighten in a slow wave that runs towards the goal.
    void Lead(float d)
    {
        _wave += d;
        foreach (var m in Places.Values) foreach (var l in m.Lamps) l.Beckon = 0;
        if (Goal == "" || Here == "" || Goal == Here) return;
        var route = Route(Here, Goal); int step = 0;
        foreach (var k in route.Take(3))
        {
            if (!Places.TryGetValue(k, out var m)) continue;
            var next = route.Count > route.IndexOf(k) + 1 ? Slots[route[route.IndexOf(k) + 1]].At : Slots[k].At;
            foreach (var l in m.Lamps.OrderByDescending(x => x.GlobalPosition.DistanceTo(next))) { step++; l.Beckon = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(_wave * 3.2f - step * 0.8f), 3f); }
        }
    }
}
