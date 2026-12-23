using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// What art/ext_crawl_fit.py worked out for one stop: places where a crawler can stand, and ways between them over floor, wall and ceiling with every
/// footfall on real metal and the whole robot tried against every triangle. The game only plays it, so it cannot touch anything. All in the stop's own space.
/// </summary>
public sealed class CrawlNet
{
    /// <summary>A spot of metal and which way is off it. The round foot has its middle Ball above it.</summary>
    public struct Foot { public Vector3 At, Up; public readonly Vector3 Middle => At + Up * Ball; }
    /// <summary>Where a leg goes next: a spot, or, when there is nothing to stand on, held up against the body.</summary>
    public struct Fall { public int Tuck; public float Lift; public Foot To; }
    public struct Pose { public Vector3 P, U, F; public float Ride, Wide; }
    /// <summary>One way of standing at a place. Low: how far it can sit down. Loose: how much of its usual fidgeting there is room for. Taps: feet that can be lifted.</summary>
    public sealed class Stand { public Place Of = null!; public int Head, Taps; public Vector3 Fwd; public Foot[] Feet = null!; public float Low, Loose; public bool Job; public Vector3 At, Normal, Along; public Pose Pose => new() { P = Of.At, U = Of.Up, F = Fwd, Ride = Ride, Wide = 1 }; }
    /// <summary>Clear: how far a robot there is from the room Noah needs on his way.</summary>
    public sealed class Place { public int Id, Part, Seen; public Vector3 At, Up; public float Clear; public readonly Stand?[] Heads = new Stand?[8]; public readonly List<Way> Out = new(); }
    public sealed class Port { public Transform3D At; public Place? Front; public int Head; public Way? Exit; public HashSet<Way> OnOpen = new(), OnSweep = new(); public HashSet<(int, int)> StandOpen = new(), StandSweep = new(); }

    public const float Ride = 0.205f, Ball = 0.0145f, Go = 0.10f, Down = 0.80f;      // a foot is on its way during the middle of each half stride: the same numbers as in art/crawl_geo.c
    static readonly (float Out, float Up)[] Tucks = { (0.86f, 0.055f), (0.80f, 0.10f), (0.72f, 0.07f), (0.95f, 0.09f), (0.70f, 0.13f) };
    static readonly Vector3[] Homes = MakeHomes();
    static Vector3[] MakeHomes()
    {
        float[] yaw = { 58, 90, 124, -58, -90, -124 }, z = { -0.118f, 0.002f, 0.122f }; var h = new Vector3[6];
        for (int i = 0; i < 6; i++) { float s = i < 3 ? -1 : 1, a = Mathf.DegToRad(yaw[i]); h[i] = new Vector3((s * 0.118f * 0.86f - Mathf.Sin(a) * 0.253f) * 0.86f, 0, (z[i % 3] - Mathf.Cos(a) * 0.253f) * 0.944f); }
        return h;
    }

    /// <summary>One way from a place to another, or a turn on the spot. q is how far along it the body is.</summary>
    public sealed class Way
    {
        public int Id; public Stand From = null!, To = null!; public float Clear, Air, Length, Show; public bool Turn; public float[] Ev = null!; public Vector3[] Near = null!;
        internal float[] S = null!; internal Vector3[] P = null!, U = null!, F = null!; internal float[]? Low, Wide; internal Fall[] T = null!; internal Foot[] A = null!;
        public int Strides => Ev.Length - 1;
        public int Stride(float q) { int a = 0, b = Ev.Length - 1; while (b - a > 1) { int m = (a + b) / 2; if (Ev[m] < q) a = m; else b = m; } return a; }
        public Pose At(float q)
        {
            int a = 0, b = S.Length - 1; while (b - a > 1) { int m = (a + b) / 2; if (S[m] <= q) a = m; else b = m; }
            float t = Mathf.Clamp((q - S[a]) / (S[a + 1] - S[a] + 1e-9f), 0, 1); var u = U[a].Lerp(U[a + 1], t).Normalized(); var f = F[a].Lerp(F[a + 1], t); f = (f - u * f.Dot(u)).Normalized();
            return new Pose { P = P[a].Lerp(P[a + 1], t), U = u, F = f, Ride = Low == null ? CrawlNet.Ride : Mathf.Lerp(Low[a], Low[a + 1], t), Wide = Wide == null ? 1 : Mathf.Lerp(Wide[a], Wide[a + 1], t) };
        }
        /// <summary>The middle of all six feet when the body is at q. moving: which set of three is on its way, or -1; part: how far that half stride is, 0 to 1.</summary>
        public void Feet(float q, in Pose now, Vector3[] feet, out int moving, out float part)
        {
            int j = Stride(q); float e0 = Ev[j], len = Mathf.Max(Ev[j + 1] - e0, 1e-6f), u = (q - e0) / len, k = Mathf.Clamp((u - Go) / (Down - Go), 0, 1); part = u; moving = k is > 0 and < 1 ? j % 2 : -1; Pose a = default, z = default; if (moving >= 0) { a = At(e0 + Go * len); z = At(e0 + Down * len); }
            for (int i = 0; i < 6; i++)
            {
                int set = i % 2, last = j % 2 == set ? j : j - 1; var to = last >= 0 ? T[last * 3 + i / 2] : new Fall { To = A[i] };
                if (last != j || k >= 1) { feet[i] = Put(to, now, i); continue; }
                var from = j - 2 >= 0 ? T[(j - 2) * 3 + i / 2] : new Fall { To = A[i] }; if (k <= 0) { feet[i] = Put(from, now, i); continue; }
                Vector3 f0 = Put(from, a, i), f1 = Put(to, z, i), n0 = from.Tuck > 0 ? a.U : from.To.Up, n1 = to.Tuck > 0 ? z.U : to.To.Up; float e = k * k * (3 - 2 * k); feet[i] = f0.Lerp(f1, e) + n0.Lerp(n1, e).Normalized() * (to.Lift * Mathf.Sin(Mathf.Pi * Mathf.Pow(k, 0.85f)));
            }
        }
        static Vector3 Put(in Fall f, in Pose b, int i)
        {
            if (f.Tuck <= 0) return f.To.Middle; var (o, up) = Tucks[Math.Min(f.Tuck, Tucks.Length) - 1]; float e = o * b.Wide; return b.P + b.F.Cross(b.U) * (Homes[i].X * e) + b.U * (up - b.Ride) - b.F * (Homes[i].Z * e);
        }
    }

    public Place[] Places = []; public readonly List<Way> Ways = new(); public readonly List<Port> Ports = new(); public readonly Dictionary<string, Stand> Docks = new(); public readonly List<Vector3[]> Lanes = new();

    // ------------------------------------------------ reading
    static JsonElement? _all; static readonly Dictionary<string, CrawlNet?> _nets = new();
    /// <summary>The net of a stop, or null when no robots live there.</summary>
    public static CrawlNet? Of(string id)
    {
        if (_nets.TryGetValue(id, out var had)) return had;
        if (_all == null) { const string path = "res://assets/models/props/crawler_ways.json"; _all = Godot.FileAccess.FileExists(path) ? JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path)).RootElement : default(JsonElement); }
        CrawlNet? n = null; if (_all is { ValueKind: JsonValueKind.Object } a && a.TryGetProperty("stops", out var s) && s.TryGetProperty(id, out var e)) n = new CrawlNet(e);
        // a stop that was built again has no holes until it has been measured again: then no ports either
        if (n is { Ports.Count: > 0 } && !Godot.FileAccess.GetFileAsString($"res://assets/models/ark/{id}.json").Contains("\"bored\"")) n.Ports.Clear();
        return _nets[id] = n;
    }
    static int[] I(JsonElement e) { var r = new int[e.GetArrayLength()]; int i = 0; foreach (var v in e.EnumerateArray()) r[i++] = v.GetInt32(); return r; }
    static Vector3 Mm(int[] a, int i) => new(a[i] * 1e-4f, a[i + 1] * 1e-4f, a[i + 2] * 1e-4f);
    static Vector3 Th(int[] a, int i) => new Vector3(a[i], a[i + 1], a[i + 2]).Normalized();
    static Vector3[] All(int[] a, bool dir) { var r = new Vector3[a.Length / 3]; for (int i = 0; i < r.Length; i++) r[i] = dir ? Th(a, i * 3) : Mm(a, i * 3); return r; }
    static Foot[] Six(int[] a) { var r = new Foot[6]; for (int i = 0; i < 6; i++) r[i] = new Foot { At = Mm(a, i * 6), Up = Th(a, i * 6 + 3) }; return r; }

    CrawlNet(JsonElement e)
    {
        if (e.TryGetProperty("n", out var ns)) Places = ns.EnumerateArray().Select((n, k) =>
        {
            var p = new Place { Id = k, Part = n.GetProperty("c").GetInt32(), Seen = n.GetProperty("v").GetInt32(), At = Mm(I(n.GetProperty("p")), 0), Up = Th(I(n.GetProperty("u")), 0), Clear = n.GetProperty("y").GetInt32() / 1000f };
            foreach (var h in n.GetProperty("h").EnumerateObject())
            {
                int d = int.Parse(h.Name); var v = h.Value; var s = p.Heads[d] = new Stand { Of = p, Head = d, Fwd = Th(I(v.GetProperty("f")), 0), Feet = Six(I(v.GetProperty("t"))), Low = v.GetProperty("l").GetInt32() / 1000f, Loose = v.GetProperty("g").GetInt32() / 100f, Taps = v.GetProperty("k").GetInt32() };
                if (v.TryGetProperty("w", out var w)) { var q = I(w); s.Job = true; s.At = Mm(q, 0); s.Normal = Th(q, 3); s.Along = Th(q, 6); }
            }
            return p;
        }).ToArray();
        if (e.TryGetProperty("e", out var es)) foreach (var v in es.EnumerateArray())
        {
            var w = Read(v); w.Id = Ways.Count; w.Clear = v.GetProperty("y").GetInt32() / 1000f; w.Air = v.GetProperty("r").GetInt32() / 1e4f; w.From = Places[v.GetProperty("a").GetInt32()].Heads[v.GetProperty("g").GetInt32()]!; w.To = Places[v.GetProperty("b").GetInt32()].Heads[v.GetProperty("h").GetInt32()]!; w.A = w.From.Feet; w.Turn = w.From.Of == w.To.Of; Ways.Add(w); w.From.Of.Out.Add(w);
        }
        if (e.TryGetProperty("q", out var qs)) foreach (var v in qs.EnumerateArray())
        {
            var o = Set(v); o.Front = Places[v.GetProperty("n").GetInt32()]; o.Head = v.GetProperty("h").GetInt32(); var w = Read(v); w.A = Six(I(v.GetProperty("a"))); w.To = o.Front.Heads[o.Head]!; w.From = w.To; w.Air = 0.003f; var l = I(v.GetProperty("l")); w.Low = new float[l.Length / 2]; w.Wide = new float[l.Length / 2]; for (int i = 0; i < w.Low.Length; i++) { w.Low[i] = l[2 * i] / 1000f; w.Wide[i] = l[2 * i + 1] / 1000f; } o.Exit = w;
            foreach (int k in I(v.GetProperty("ko"))) o.OnOpen.Add(Ways[k]); foreach (int k in I(v.GetProperty("ks"))) o.OnSweep.Add(Ways[k]); foreach (var k in v.GetProperty("so").EnumerateArray()) o.StandOpen.Add((k[0].GetInt32(), k[1].GetInt32())); foreach (var k in v.GetProperty("ss").EnumerateArray()) o.StandSweep.Add((k[0].GetInt32(), k[1].GetInt32())); Ports.Add(o);
        }
        if (e.TryGetProperty("z", out var zs)) foreach (var v in zs.EnumerateArray()) Ports.Add(Set(v));
        if (e.TryGetProperty("d", out var ds)) foreach (var v in ds.EnumerateObject()) Docks[v.Name] = new Stand { Of = new Place { Id = -1, At = Mm(I(v.Value.GetProperty("p")), 0), Up = Th(I(v.Value.GetProperty("u")), 0) }, Fwd = Th(I(v.Value.GetProperty("f")), 0), Feet = Six(I(v.Value.GetProperty("t"))), Low = v.Value.GetProperty("l").GetInt32() / 1000f };
        if (e.TryGetProperty("r", out var rs)) foreach (var v in rs.EnumerateArray()) Lanes.Add(All(I(v), false));
    }
    static Port Set(JsonElement v) { var o = Mm(I(v.GetProperty("o")), 0); var x = I(v.GetProperty("x")); return new Port { At = new Transform3D(new Basis(Th(x, 0), Th(x, 3), Th(x, 6)), o) }; }
    static Way Read(JsonElement v)
    {
        var w = new Way { S = I(v.GetProperty("s")).Select(x => x * 1e-4f).ToArray(), P = All(I(v.GetProperty("p")), false), U = All(I(v.GetProperty("u")), true), F = All(I(v.GetProperty("f")), true), Ev = I(v.GetProperty("e")).Select(x => x * 1e-4f).ToArray() }; w.Length = w.S[^1]; w.Ev[^1] = w.Length;
        var t = I(v.GetProperty("t")); w.T = new Fall[w.Strides * 3];
        for (int i = 0, k = 0; k < w.T.Length; k++) { var f = new Fall { Tuck = t[i + 1], Lift = t[i + 2] / 1000f }; int leg = t[i]; i += 3; if (f.Tuck == 0) { f.To = new Foot { At = Mm(t, i), Up = Th(t, i + 3) }; i += 6; } w.T[k / 3 * 3 + leg / 2] = f; }
        // something to keep apart by, and how much there is to see: every change of direction from floor to wall to ceiling
        var near = new List<Vector3>(); float last = -1; for (int i = 0; i < w.S.Length; i++) if (w.S[i] - last > 0.14f || i == w.S.Length - 1) { near.Add(w.P[i]); last = w.S[i]; } w.Near = near.ToArray(); for (int i = 1; i < w.U.Length; i++) w.Show += w.U[i].DistanceTo(w.U[i - 1]); return w;
    }

    // ------------------------------------------------ finding the way
    readonly PriorityQueue<Stand, float> _q = new(); readonly Dictionary<Stand, (float Cost, Way? By)> _got = new();
    /// <summary>Everything that can be reached from here, and by which way. The result is used again by the next call. block: ways that cannot be taken now.</summary>
    public Dictionary<Stand, (float Cost, Way? By)> Reach(Stand from, float most, Func<Way, bool>? block = null)
    {
        _got.Clear(); _q.Clear(); _got[from] = (0, null); _q.Enqueue(from, 0);
        while (_q.TryDequeue(out var s, out var c))
        {
            if (c > _got[s].Cost + 1e-4f) continue;
            foreach (var w in s.Of.Out) { if (w.From != s || block != null && block(w)) continue; float k = c + (w.Turn ? 0.30f : w.Length + 0.05f); if (k < most && (!_got.TryGetValue(w.To, out var o) || k < o.Cost)) { _got[w.To] = (k, w); _q.Enqueue(w.To, k); } }
        }
        return _got;
    }
    public static List<Way> Trace(Dictionary<Stand, (float Cost, Way? By)> got, Stand to) { var l = new List<Way>(); while (got[to].By is { } w) { l.Add(w); to = w.From; } l.Reverse(); return l; }
}
