using Godot;

namespace Ascension;

/// <summary>Builds the ship from the map, puts a door at every opening, draws only what he can see, and lights the way for him.</summary>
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
        new("P2", "node", new(-26, 0, 48), 0, 4, ["lab_windows", "seed_vault", "core_p2", "gallery_p"]),
        new("seed_vault", "seed_vault", new(-26, 0, 50), 0, 16, ["P2", "grove"]),
        new("grove", "grove", new(-26, 0, 66), 0, 28, ["seed_vault", "P3"]),
        new("P3", "node", new(-26, 0, 96), 0, 4, ["grove", "bridge_p3"]),
        new("S1", "node", new(26, 0, 0), 0, 4, ["bridge_s1", "fabrication", "waking_pod"]),
        new("waking_pod", "waking_pod", new(26, 0, -2), 0, 5, ["S1"]),
        new("fabrication", "fabrication", new(26, 0, 2), 0, 22, ["S1", "scrap_recovery"]),
        new("scrap_recovery", "scrap_recovery", new(26, 0, 24), 0, 22, ["fabrication", "S2"]),
        new("S2", "node", new(26, 0, 48), 0, 4, ["scrap_recovery", "crawler_bay", "core_s2", "gallery_s"]),
        new("crawler_bay", "crawler_bay", new(26, 0, 50), 0, 14, ["S2", "hangar"]),
        new("hangar", "hangar", new(26, 0, 64), 0, 16, ["crawler_bay", "heat_exchange"]),
        new("heat_exchange", "heat_exchange", new(26, 0, 80), 0, 14, ["hangar", "S3"]),
        new("S3", "node", new(26, 0, 96), 0, 4, ["heat_exchange", "fuel_tanks"]),
        new("bridge_p1", "hull_bridge", new(-2, 0, 0), -90, 22, ["J1", "P1", "stacks_p"]),
        new("bridge_s1", "hull_bridge", new(2, 0, 0), 90, 22, ["J1", "S1", "stacks_s"]),
        new("bridge_p3", "hull_bridge", new(-2, 0, 96), -90, 22, ["J3", "P3"]),
        new("core_p2", "core_bridge", new(-2, 0, 48), -90, 22, ["J2", "P2", "stacks_p"]),
        new("core_s2", "core_bridge", new(2, 0, 48), 90, 22, ["J2", "S2", "stacks_s"]),
        new("fuel_tanks", "fuel_tanks", new(2, 0, 96), 90, 22, ["J3", "S3"]),
        new("stacks_p", "stack_walk", new(-13, 0, 2), 0, 44, ["bridge_p1", "core_p2"]),
        new("stacks_s", "stack_walk", new(13, 0, 46), 180, 44, ["core_s2", "bridge_s1"]),
        new("gallery_p", "gallery", new(-28, 0, 48), -90, 8, ["P2"]),
        new("gallery_s", "gallery", new(28, 0, 48), 90, 8, ["S2"]),
    };

    public readonly Dictionary<string, ArkModule> Places = new();
    static readonly Dictionary<string, Slot> Slots = Map.ToDictionary(s => s.Key);
    /// <summary>Where Noah is now.</summary>
    public string Here { get; private set; } = "";
    /// <summary>Where the lamps should lead, or empty.</summary>
    public string Goal { get; set; } = "";
    /// <summary>While this names a place he counts as being there, wherever he is: the ride to the ground goes out of the launch bay and comes back into it.</summary>
    public string Hold { get; set; } = "";
    /// <summary>Ways that are shut for now, as pairs of places.</summary>
    public static readonly List<(string, string)> ClosedWays = new();
    public List<(string, string)> Closed => ClosedWays;
    public event Action<string>? Entered;
    float _wave;

    public override void _EnterTree() { I = this; ClosedWays.Clear(); Hearing.Gap = Between; }
    public override void _ExitTree() { if (I == this) { I = null; Hearing.Gap = null; } }

    public override void _Ready()
    {
        var only = Shot.I.Arg("only") is { Length: > 0 } o ? o.Split(',') : null;
        foreach (var s in Map)
        {
            if (only != null && !only.Contains(s.Key)) continue;
            var m = ArkModule.Create(s.Id); m.Name = s.Key; m.Position = s.At; m.RotationDegrees = new Vector3(0, s.Yaw, 0); AddChild(m); Places[s.Key] = m;
        }
        AddChild(new Ahead { Name = "Ahead" }); Shot.Doing = "hanging the doors"; if (!Bare) foreach (var g in Gates) if (Places.ContainsKey(g.A) && Places.ContainsKey(g.B)) Hang(g);
    }

    // ------------------------------------------------ doors
    /// <summary>An opening with a door in it. A lies towards -Z of At.</summary>
    public sealed record Gateway(string A, string B, Transform3D At, Door.Side Minus, Door.Side Plus);
    /// <summary>Every opening that has a door, worked out from the map. Neighbours that are not in this list stand open to each other.</summary>
    public static readonly Gateway[] Gates = FindGates();
    readonly Dictionary<(string, string), Door> _doors = new();
    /// <summary>The door between two neighbours, or null when there is none.</summary>
    public Door? Gate(string a, string b) => _doors.TryGetValue((a, b), out var d) ? d : _doors.TryGetValue((b, a), out d) ? d : null;
    /// <summary>How far the way between two neighbours stands open, 0 to 1.</summary>
    public float Between(string a, string b) => Gate(a, b)?.Open ?? 1;

    /// <summary>Where a stop can be left: the middle of the opening and the way out through it.</summary>
    static IEnumerable<(Vector3 At, Vector3 Out)> Ports(Slot s)
    {
        var b = new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)); (Vector3, Vector3) P(float x, float z, float ox, float oz) => (s.At + b * new Vector3(x, 0, z), b * new Vector3(ox, 0, oz));
        switch (s.Id)
        {
            case "node": yield return P(2, 0, 1, 0); yield return P(-2, 0, -1, 0); yield return P(0, 2, 0, 1); yield return P(0, -2, 0, -1); yield break;
            case "glass_bridge": case "waking_pod": yield return P(0, 0, 0, 1); yield break;
            case "cabin": yield return P(-1.7f, 7, 1, 0); yield break;
            case "crown": yield break;
        }
        yield return P(0, 0, 0, -1); yield return P(0, s.Length, 0, 1);
        if (s.Id == "cabin_passage") yield return P(-1.7f, 7, -1, 0); if (s.Id == "hull_bridge") { yield return P(2, 11, 1, 0); yield return P(-2, 11, -1, 0); }
    }
    static Gateway[] FindGates()
    {
        // glazed crossings, the walks and the rooms bring their own walls; a stop between bulkheads gets one with the door
        static Door.Side Round(string id, string beyond) => id is "node" or "waking_pod" ? Door.Side.Lining : id is "glass_bridge" || beyond == "glass_bridge" ? Door.Side.None : id is "hull_bridge" or "stack_walk" or "cabin" || beyond == "cabin" ? Door.Side.Frame : Door.Side.Frame | Door.Side.Wall;
        var l = new List<Gateway>();
        foreach (var s in Map) foreach (var k in s.Next)
        {
            var t = Slots[k]; if (string.CompareOrdinal(s.Key, k) > 0 && t.Next.Contains(s.Key)) continue; var (a, b) = t.Id == "node" ? (t, s) : (s, t);          // the junction, if there is one, lies towards -Z
            foreach (var p in Ports(a)) foreach (var q in Ports(b))
            {
                if (p.At.DistanceTo(q.At) > 0.3f || p.Out.Dot(q.Out) > -0.9f) continue; var at = p.At; if (a.Id == "node") at -= p.Out * 0.06f; if (b.Id == "glass_bridge" || a.Id == "glass_bridge") at += (a.Id == "glass_bridge" ? p.Out : -p.Out) * 0.16f;
                l.Add(new(a.Key, b.Key, new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(p.Out.X, p.Out.Z)), at), Round(a.Id, b.Id), Round(b.Id, a.Id)));
            }
        }
        return l.ToArray();
    }
    void Hang(Gateway g)
    {
        var d = new Door { Name = $"door_{g.A}_{g.B}", Way = (g.A, g.B), Minus = g.Minus, Plus = g.Plus, Transform = g.At };
        // the tall doors to the glass belong to the bow and keep their own leaves
        if (g.A == "glass_bridge" || g.B == "glass_bridge") { var m = Places["approach"]; if (m.Part("mv_door_l") is { } dl && m.Part("mv_door_r") is { } dr) d.Take(dl, dr, 0.82f); }
        if (g.A == "waking_pod" || g.B == "waking_pod") (Places["waking_pod"] as WakingPod)!.RoomDoor = d;
        d.Held = !Stands(g.A) || !Stands(g.B); _doors[(g.A, g.B)] = d; AddChild(d);
    }

    // ------------------------------------------------ where he is
    static readonly (Slot S, Transform3D In)[] Homes = Map.Select(s => (s, new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)), s.At).AffineInverse())).ToArray();
    /// <summary>Which place a point is in. Where two overlap (a doorway, the thickness of a wall) it stays with the one he was in, so a room can never vanish round him.</summary>
    public string Locate(Vector3 p, string keep = "")
    {
        string best = ""; float bd = float.MaxValue;
        foreach (var (s, into) in Homes)
        {
            var l = into * p; float half = s.Id switch { "glass_bridge" => 8, "grove" => 4, "node" => 2, "crown" => 3, "waking_pod" => 3, "stack_walk" => 5.5f, "gallery" => 4.5f, _ => 2.2f };
            (float z0, float z1) = s.Id switch { "node" => (-2f, 2f), "glass_bridge" => (-28f, 0f), "waking_pod" => (-6f, 0f), "crown" => (-3f, 3f), "cabin" => (0.6f, 13.4f), _ => (0f, s.Length) };
            (float y0, float y1) = s.Id switch { "stack_walk" => (-4.6f, 3f), "cabin" => (-1f, 4.2f), _ => (-3f, 3f) };
            float dz = Mathf.Max(0, Mathf.Max(z0 - l.Z, l.Z - z1)), dx = s.Id == "cabin" ? Mathf.Max(0, Mathf.Max(l.X + 1.75f, -13f - l.X)) : s.Id == "cabin_passage" ? Mathf.Max(0, Mathf.Max(l.X - 2.2f, -1.75f - l.X)) : s.Id == "lab_windows" ? Mathf.Max(0, Mathf.Max(l.X - 2.2f, -9.7f - l.X)) : Mathf.Max(0, Mathf.Abs(l.X) - half);
            float dd = dx * dx + dz * dz + (l.Y < y0 || l.Y > y1 ? 50 : 0); if (dd < bd || dd == bd && s.Key == keep) { bd = dd; best = s.Key; }
        }
        return best;
    }

    public override void _Process(double delta)
    {
        if (Noah.I == null || !IsInstanceValid(Noah.I)) return;
        var here = Hold != "" ? Hold : Locate(Noah.I.GlobalPosition, Here); bool moved = here != Here; Here = here; var t = Time.GetTicksUsec(); Draw(moved); Took = (Time.GetTicksUsec() - t) / 1000.0; if (moved) Entered?.Invoke(here);
        Lead((float)delta);
    }

    /// <summary>Milliseconds spent this frame on deciding and changing what is drawn, for tests.</summary>
    public double Took { get; private set; }

    // ------------------------------------------------ what is drawn
    // seen through glass from there, with no door in between: drawn, but without their lamps
    static readonly Dictionary<string, string[]> Glass = new() { ["glass_bridge"] = ["approach", "crown", "bridge_p1", "bridge_s1"], ["approach"] = ["glass_bridge"], ["crown"] = ["glass_bridge", "bridge_p1", "bridge_s1"], ["bridge_p1"] = ["glass_bridge", "crown", "bridge_s1"], ["bridge_s1"] = ["glass_bridge", "crown", "bridge_p1"] };
    static readonly string[] FromOutside = { "glass_bridge", "crown", "bridge_p1", "bridge_s1", "bridge_p3" };
    readonly HashSet<string> _lit = new(), _seen = new(), _was = new(); readonly HashSet<string> _litWas = new();
    /// <summary>Every place that is drawn at this moment. Only to be read.</summary>
    public HashSet<string> Drawn => _was;
    /// <summary>This place is drawn and all its lamps are burning: a door to it may open.</summary>
    public bool Awake(string place) => !Places.TryGetValue(place, out var m) || m.Warm;

    /// <summary>"--nodoors 1" draws the ship as it was before the doors, to compare what a frame costs.</summary>
    static bool Bare => Shot.I.Arg("nodoors") != "";
    void Flood(string p) { if (!_lit.Add(p)) return; foreach (var n in Slots[p].Next) if (Gate(p, n) is { } d ? d.Asks : n != "crown" || Approach.I is not { Closed: true }) Flood(n); }        // the only way without a door that can be shut is the iris over the lift
    void Draw(bool now)
    {
        _lit.Clear(); _seen.Clear(); bool outside = Outside.I is { On: true };
        if (Bare) { if (!now) return; _lit.Add(Here); _lit.UnionWith(Slots[Here].Next); foreach (var k in _lit) { _seen.Add(k); _seen.UnionWith(Slots[k].Next); } foreach (var (k, m) in Places) { m.SetNear(_lit.Contains(k), _seen.Contains(k)); m.Kindle(999); } return; }
        Flood(Here);
        // a camera behind his shoulder, or at a station, may stand in the stop before
        string eye = Here; if (!outside && Hold == "" && GetViewport()?.GetCamera3D() is { } c && c.GlobalPosition.DistanceTo(Noah.I.GlobalPosition) < 12) Flood(eye = Locate(c.GlobalPosition, Here));
        foreach (var k in _lit) { _seen.Add(k); if ((k == Here || k == eye || k == "approach" || k.StartsWith("bridge_")) && Glass.TryGetValue(k, out var l)) _seen.UnionWith(l); _seen.UnionWith(Stacks.Across(k)); } if (outside) _seen.UnionWith(FromOutside);
        if (now || !_seen.SetEquals(_was) || !_lit.SetEquals(_litWas))
        {
            foreach (var (k, m) in Places) { bool on = _seen.Contains(k), lit = _lit.Contains(k); if (now || on != _was.Contains(k) || lit != _litWas.Contains(k)) m.SetNear(lit, on); }
            foreach (var d in _doors.Values) d.Show(_seen.Contains(d.Way.A), _seen.Contains(d.Way.B)); Stacks.Show(_seen); _was.Clear(); _was.UnionWith(_seen); _litWas.Clear(); _litWas.UnionWith(_lit);
        }
        // the stop he stands in is lit at once; one behind a door that is about to open comes up over a few frames, so nothing stutters
        foreach (var k in _lit) if (Places.TryGetValue(k, out var m)) m.Kindle(k == Here && now && Gate(_last, k) == null ? 999 : 4); if (now) _last = Here;
    }
    string _last = "";

    /// <summary>Shortest way from one place to another, by metres walked.</summary>
    public static List<string> Route(string from, string to)
    {
        var r = new List<string>(); if (!Slots.ContainsKey(from) || !Slots.ContainsKey(to)) return r; var prev = new Dictionary<string, string> { [from] = "" }; var far = new Dictionary<string, float> { [from] = 0 }; var q = new PriorityQueue<string, float>(); q.Enqueue(from, 0);
        while (q.TryDequeue(out var c, out var d))
        {
            if (c == to) break; if (d > far[c]) continue;
            foreach (var n in Slots[c].Next) { if (ClosedWays.Contains((c, n)) || ClosedWays.Contains((n, c)) || !Stands(n)) continue; float e = d + Stretch(c, n) / 2 + Stretch(n, c) / 2; if (!far.TryGetValue(n, out var had) || e < had) { far[n] = e; prev[n] = c; q.Enqueue(n, e); } }
        }
        if (!prev.ContainsKey(to)) return r; for (var c = to; c != ""; c = prev[c]) r.Add(c); r.Reverse(); return r;
    }
    static readonly Dictionary<string, bool> _stands = new();
    /// <summary>Is there a floor to walk on? A place whose model has not been built yet is on no route, and its doors stay shut.</summary>
    public static bool Stands(string k) => _stands.TryGetValue(k, out var y) ? y : _stands[k] = ResourceLoader.Exists($"res://assets/models/ark/{Slots[k].Id}.glb");
    /// <summary>How long a place is, seen from its middle towards a neighbour. The walks through the Stacks leave a crossing at its middle, and the cabin the passage, so there is nothing left to walk there.</summary>
    static float Stretch(string k, string towards) => (Slots[k].Id, Slots[towards].Id) switch { ("hull_bridge" or "core_bridge", "stack_walk") or ("cabin_passage", "cabin") => 0, ("crown" or "waking_pod" or "cabin", _) => 6, _ => Slots[k].Length };

    // Lamps ahead of Noah brighten in a slow wave that runs towards the goal, and the doors on the way show it
    List<string> _route = new(); (string, string, int) _asked; readonly List<FloorLamp> _along = new();
    void Lead(float d)
    {
        _wave += d; if (_asked != (Here, Goal, ClosedWays.Count))
        {
            _asked = (Here, Goal, ClosedWays.Count); _route = Goal == "" || Here == "" || Goal == Here ? new() : Route(Here, Goal); foreach (var m in Places.Values) foreach (var l in m.Lamps) l.Beckon = 0;
            foreach (var x in _doors.Values) x.Ahead = false; for (int i = 1; i < _route.Count; i++) if (Gate(_route[i - 1], _route[i]) is { } x) x.Ahead = true;
            _along.Clear(); for (int i = 0; i < Math.Min(3, _route.Count); i++) if (Places.TryGetValue(_route[i], out var m)) { var next = Slots[_route[Math.Min(i + 1, _route.Count - 1)]].At; _along.AddRange(m.Lamps.OrderByDescending(x => x.GlobalPosition.DistanceTo(next))); }
        }
        for (int i = 0; i < _along.Count; i++) _along[i].Beckon = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(_wave * 3.2f - (i + 1) * 0.8f), 3f);
    }
}
