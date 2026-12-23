using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// Hours in the life of the crawlers, without pictures, as fast as the machine can go. Somebody walks through every stop; every robot he could see is
/// written down five times a second, body and joints, for art/crawl_day.py to hold against the metal of the ship.
///   godot --headless --fixed-fps 15 --path . scenes/test_day.tscn -- --day 3600 --seed 1 --to /tmp/day1.bin
///   ... -- --sweep gyroscope,switchgear --to /tmp/sweep.json     instead: where the moving parts of these stops go in two minutes
/// </summary>
public partial class CrawlDay : Node3D
{
    BinaryWriter? _w, _lids; double _t, _end, _next; readonly List<(Vector3 At, float Stay, string Place)> _tour = new(); int _leg; float _stay; Camera3D _eye = null!; Vector3 _pos; Ark _ark = null!; readonly List<Crawler> _all = new(); readonly Dictionary<string, short> _key = new(); double _scan; long _n;
    int _told; string _here = ""; static readonly HashSet<string> Skip = new() { "chair", "door", "grove_life" };

    public override void _Ready()
    {
        if (Shot.I.Arg("sweep") is { Length: > 0 } s) { _ = Sweep(s.Split(',')); return; }
        GD.Seed((ulong)Shot.F(Shot.I.Arg("seed", "1"))); _eye = new Camera3D(); AddChild(_eye); _eye.MakeCurrent(); _ark = new Ark { Name = "Ark" }; AddChild(_ark); foreach (var m in _ark.Places.Values) m.SetNear(true, true);
        // the way he goes: every stop once, along its path, with a rest in the middle of each
        string at = "glass_bridge"; var left = _ark.Places.Keys.Where(k => k is not ("crown" or "cabin")).ToHashSet(); left.Remove(at);
        while (left.Count > 0) { var to = left.MinBy(k => Way(at, k) is { Count: > 0 } w ? w.Count : 999)!; foreach (var k in Way(at, to)) { if (k != at || _tour.Count == 0) Along(k); at = k; left.Remove(k); } left.Remove(to); }
        for (short i = 0; i < Ark.Map.Length; i++) _key[Ark.Map[i].Key] = i; _end = Shot.F(Shot.I.Arg("day", "600")); _pos = _tour[0].At; _leg = (int)(Shot.F(Shot.I.Arg("seed", "1")) * 37 % _tour.Count);
        AddChild(new CrawlerLife { Name = "Crawlers" }); var to_ = Shot.I.Arg("to", "/tmp/day.bin"); _w = new BinaryWriter(File.Create(to_)); _lids = new BinaryWriter(File.Create(to_ + ".lids"));
        File.WriteAllText(to_ + ".json", JsonSerializer.Serialize(Ark.Map.Select(m => new { m.Key, m.Id, At = new[] { m.At.X, m.At.Y, m.At.Z }, m.Yaw, m.Length }))); GD.Print($"[day] {_tour.Count} places to walk by, {_end} s");
    }
    // the shortest way over the map; not Ark.Route, which leaves out stops whose models are not there, as in the light copy this runs in
    static List<string> Way(string a, string b)
    {
        var prev = new Dictionary<string, string> { [a] = "" }; var q = new Queue<string>(); q.Enqueue(a); while (q.TryDequeue(out var c) && c != b) foreach (var n in Ark.Map.First(s => s.Key == c).Next) if (prev.TryAdd(n, c)) q.Enqueue(n);
        var r = new List<string>(); if (prev.ContainsKey(b)) for (var c = b; c != ""; c = prev[c]) r.Add(c); r.Reverse(); return r;
    }
    void Along(string k)
    {
        var slot = Ark.Map.First(s => s.Key == k); var m = _ark.Places[k]; var pts = m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var v) ? v.EnumerateArray().Select((q, i) => new Vector3((float)q[0].GetDouble(), p.Props.TryGetValue("ys", out var ys) ? (float)ys[i].GetDouble() : 0, (float)q[1].GetDouble())).ToList() : new List<Vector3> { new(0, 0, slot.Id == "node" ? 0 : slot.Id == "glass_bridge" ? -3 : slot.Length * 0.5f) };
        var w = pts.Select(q => m.GlobalTransform * q).ToList(); var last = _tour.Count > 0 ? _tour[^1].At : w[0]; if (w[0].DistanceTo(last) > w[^1].DistanceTo(last)) w.Reverse(); for (int i = 0; i < w.Count; i++) _tour.Add((w[i], i == w.Count / 2 ? 14 : i == w.Count / 5 ? 5 : 0, k));
    }

    public override void _Process(double delta)
    {
        if (_w == null) return; float d = (float)delta; _t += d; if (_stay > 0) _stay -= d;
        else { var to = _tour[_leg]; var v = to.At - _pos; float step = (_leg / 23 % 5 == 2 ? 3.3f : 1.75f) * d; if (v.Length() <= step || v.Length() > 30) { _pos = to.At; _stay = to.Stay; _leg = (_leg + 1) % _tour.Count; } else _pos += v.Normalized() * step; }
        _eye.GlobalPosition = _pos + new Vector3(0, 1.62f, 0); if (_leg < _tour.Count && _stay <= 0 && _tour[_leg].At.DistanceTo(_pos) > 0.05f) _eye.LookAt(new Vector3(_tour[_leg].At.X, _eye.GlobalPosition.Y, _tour[_leg].At.Z)); else if (_stay > 0) _eye.RotateY(d * 0.5f);
        // what is drawn: where he is and what lies next to it, as in the game when the doors open
        var here = _ark.Locate(_pos); if (here != _here) { _here = here; var on = Ark.Map.First(s => s.Key == here).Next.Append(here).ToHashSet(); foreach (var (k, m) in _ark.Places) if (m.Visible != on.Contains(k)) m.SetNear(on.Contains(k), on.Contains(k)); }
        if ((_scan -= d) < 0) { _scan = 3; _all.Clear(); _carts.Clear(); Find(this); }
        if (_t < 4 || (_next -= d) > 0) return; _next = 0.2;
        foreach (var c in _all)
        {
            if (!IsInstanceValid(c) || !c.IsVisibleInTree() || c.Detail > 1 || c.GlobalPosition.DistanceSquaredTo(_pos) > 100) continue; if (c.FindChild("mv_body", true, false) is not Node3D b) continue; var at = b.GlobalTransform; _w.Write((float)_t); _w.Write(c.Room != "" ? _key[c.Room] : Closest(at.Origin)); _w.Write((short)c.Now); _w.Write((float)Id(c)); V(at.Basis.X); V(at.Basis.Y); V(at.Basis.Z); V(at.Origin);
            for (int i = 1; i <= 6; i++) { var p = b.GetNode<Node3D>($"mv_leg{i}_a"); var q = p.GetNode<Node3D>($"mv_leg{i}_b"); var r = q.GetNode<Node3D>($"mv_leg{i}_c").GlobalTransform; V(p.GlobalPosition); V(q.GlobalPosition); V(r.Origin); V(r * new Vector3(0, 0, -0.212f)); }
            var t1 = b.GetNode<Node3D>("mv_tool_1"); var t2 = t1.GetNode<Node3D>("mv_tool_2").GlobalTransform; V(t1.GlobalPosition); V(t2.Origin); V(t2 * new Vector3(0, 0, -0.112f)); _n++;
        }
        if (Shot.I.Arg("lids") != "" && (int)(_t / 4) != (int)((_t - 0.2) / 4) && CrawlerLife.I?.Lids() is { Length: > 0 } l0) GD.Print($"[lids] {_t:0} {l0}");
        if (_told < 40) for (int i = 0; i < _all.Count; i++) for (int j = 0; j < i; j++) if (_all[i].Visible && _all[j].Visible && _all[i].Detail < 2 && _all[j].Detail < 2 && _all[i].Standing.DistanceTo(_all[j].Standing) < 0.5f && _told < 40) { _told++; GD.Print($"[close] {_t:0.0} {CrawlerLife.I?.Tell(_all[i])}  AND  {CrawlerLife.I?.Tell(_all[j])}"); }
        // where he is, lids that are not shut, and the carriers
        _lids!.Write((float)_t); _lids.Write(_key[_here]); _lids.Write((short)-2); _lids.Write(0f); _lids.Write(_pos.X); _lids.Write(_pos.Y); _lids.Write(_pos.Z);
        foreach (var (k, m) in _ark.Places) foreach (var n in m.GetChildren()) if (n is CrawlerPort { Open: > 0.0005f } p && p.GlobalPosition.DistanceSquaredTo(_pos) < 150) { _lids!.Write((float)_t); _lids.Write(_key[k]); _lids.Write((short)int.Parse(p.Name.ToString()[5..])); _lids.Write(p.Open); }
        foreach (var c in _carts) if (IsInstanceValid(c) && c.IsVisibleInTree() && c.Detail < 2) { var g = c.GlobalTransform; _lids!.Write((float)_t); _lids.Write(_key[c.Room]); _lids.Write((short)-1); _lids.Write(0f); foreach (var v in new[] { g.Basis.X, g.Basis.Y, g.Basis.Z, g.Origin }) { _lids.Write(v.X); _lids.Write(v.Y); _lids.Write(v.Z); } }
        if (_t > _end) { GD.Print($"[day] {_n} poses written, {_t:0} s, cost {CrawlerLife.I?.Cost:0.00} ms"); _w.Close(); _w = null; _lids!.Close(); GetTree().Quit(); }
    }
    readonly Dictionary<Crawler, int> _ids = new(); int Id(Crawler c) => _ids.TryGetValue(c, out var i) ? i : _ids[c] = _ids.Count;
    void V(Vector3 v) { _w!.Write(v.X); _w.Write(v.Y); _w.Write(v.Z); }
    short Closest(Vector3 p) => _key[_ark.Locate(p)];
    readonly List<Carrier> _carts = new(); void Find(Node n) { if (n is Crawler c) _all.Add(c); if (n is Carrier k0) _carts.Add(k0); foreach (var k in n.GetChildren()) Find(k); }

    /// <summary>Let the machines of a stop run and note every place their moving parts go through.</summary>
    async Task Sweep(string[] ids)
    {
        var all = new Dictionary<string, Dictionary<string, List<float[]>>>();
        foreach (var id in ids)
        {
            var m = ArkModule.Create(id); AddChild(m); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); var parts = new List<Node3D>(); void Seek(Node n) { if (n is Node3D d && n.Name.ToString().StartsWith("mv_")) parts.Add(d); foreach (var k in n.GetChildren()) Seek(k); } Seek(m); var got = new Dictionary<string, List<float[]>>();
            for (double t = 0; t < 120; t += GetProcessDeltaTime())
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                foreach (var p in parts) { if (!IsInstanceValid(p)) continue; var g = m.GlobalTransform.AffineInverse() * p.GlobalTransform; var f = new[] { g.Basis.X.X, g.Basis.Y.X, g.Basis.Z.X, g.Origin.X, g.Basis.X.Y, g.Basis.Y.Y, g.Basis.Z.Y, g.Origin.Y, g.Basis.X.Z, g.Basis.Y.Z, g.Basis.Z.Z, g.Origin.Z }; if (!got.TryGetValue(p.Name, out var l)) got[p.Name] = l = new(); if (l.Count == 0 || l.Count < 400 && !l.TakeLast(60).Any(q => q.Zip(f, (a, b) => Mathf.Abs(a - b)).Max() < 0.03f)) l.Add(f.Select(x => Mathf.Round(x * 1000) / 1000).ToArray()); }
            }
            all[id] = got; GD.Print($"[sweep] {id}: {parts.Count} parts, {got.Values.Sum(l => l.Count)} places"); m.QueueFree(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        File.WriteAllText(Shot.I.Arg("to", "/tmp/sweep.json"), JsonSerializer.Serialize(all)); GetTree().Quit();
    }
}
