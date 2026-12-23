using Ascension.Core.Survey;
using static Ascension.Core.Land.Relief;

namespace Ascension.Core.Land;

/// <summary>A find standing at its place: something real to walk to. Deep ones need the team's drill.</summary>
public sealed class FindSpot { public Find Find = new(); public bool Extra, Gone; public float X, Y, Z, Yaw; public string Place = ""; public int Id; }
/// <summary>A place worth walking to and reading: a landmark with a name, a line of Atlas's and a little knowledge.</summary>
public sealed class LandPlace { public string Id = "", Name = ""; public float X, Y, Z, Round = 14; public double Worth = 1; public Form[] Suits = Array.Empty<Form>(); public bool Shelter; }

/// <summary>Turns the survey's list of finds into things standing in the land: each at a landmark that suits it, the better ones farther off, and small ones along the ways.</summary>
public static class LandFinds
{
    public static (List<FindSpot> finds, List<LandPlace> places) Place(Relief r, LandingOrder o, LandData d, SurveyData sd)
    {
        var g = new Rng(Rng.Mix(o.GroundSeed, "finds")); var places = Places(r, o.World); var finds = new List<FindSpot>(); int id = 0; var taken = new Dictionary<string, int>();
        foreach (var f in o.Site.Finds.OrderByDescending(x => x.Value))
        {
            // the better a thing is, the farther it is allowed to be; a place that suits its kind comes first, and no place takes more than two
            LandPlace? best = null; double score = -1e9; foreach (var p in places) { int n = taken.GetValueOrDefault(p.Id); if (n >= 2) continue; double far = Math.Sqrt(p.X * p.X + p.Z * p.Z) / 300, s = (p.Suits.Contains(f.Form) ? 1.1 : 0) - n * 0.9 - Math.Abs(far - (0.25 + 0.75 * f.Value)) * 0.8 + g.Range(0, 0.25); if (s > score) { score = s; best = p; } }
            if (best == null) break; taken[best.Id] = taken.GetValueOrDefault(best.Id) + 1; if (Stand(r, g, best.X, best.Z, f.Form == Form.Swimmer ? 14 : best.Round, f.Form, f.Nature != Nature.Inert, finds) is { } at) finds.Add(new FindSpot { Find = f, X = at.x, Y = r.Near(at.x, at.z), Z = at.z, Yaw = (float)g.Range(0, 6.28), Place = best.Id, Id = id++ });
        }
        var ground = sd.Terrains.FirstOrDefault(t => t.Id == o.Site.Terrain) ?? sd.Terrains.First(t => t.World == o.Site.World); var main = sd.Kind(o.Site.Kind) ?? sd.Kinds.First(k => k.World == o.Site.World); int extras = g.Int(d.Extras[0], d.Extras[1] + 1); var truth = sd.Truths[o.Site.Truth];
        for (int tries = 0; tries < 400 && extras > 0; tries++)
        {
            var t = r.Paths[g.Int(0, r.Paths.Count)]; var (px, _, pz) = t.At((float)g.Range(0.12, 1) * t.Length); double a = g.Range(0, Math.PI * 2), away = g.Range(4, 17); float x = px + (float)(Math.Cos(a) * away), z = pz + (float)(Math.Sin(a) * away); if (x * x + z * z < 26 * 26 || finds.Any(s => (s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) < 22 * 22)) continue;
            double u = g.Unit(); var nature = u < truth.Mix[0] * 0.7 ? Nature.Useful : u < truth.Mix[0] * 0.7 + truth.Mix[2] * 0.8 ? Nature.Danger : Nature.Inert; var f = SiteMaker.MakeFind(o.Site, ground, main, nature, 0, false, sd, g); f.Deep = false; f.Value = Math.Clamp(f.Value * 0.7, 0.12, 0.55); if (Stand(r, g, x, z, 5, f.Form, f.Nature != Nature.Inert, finds) is not { } at) continue;
            finds.Add(new FindSpot { Find = f, Extra = true, X = at.x, Y = r.Near(at.x, at.z), Z = at.z, Yaw = (float)g.Range(0, 6.28), Place = t.Name, Id = id++ }); extras--;
        }
        return (finds, places);
    }

    /// <summary>Whatever would lie against a stone is moved to the nearest clear ground, so that he can kneel to it. The same for whoever looks: on foot, from the air or from the crawler.</summary>
    public static void Settle(List<FindSpot> finds, IReadOnlyList<Stand> stands, Relief r)
    {
        var near = new List<(float X, float Z, float W)>(); foreach (var f in finds)
        {
            if (f.Find.Deep || f.Find.Form == Form.Swimmer && r.Pool(f.X, f.Z) != null) continue; near.Clear(); foreach (var s in stands) { float w = LandWay.Wide(s); if (w <= 0) continue; float dx = s.X - f.X, dz = s.Z - f.Z; if (dx * dx + dz * dz < (w + 7) * (w + 7)) near.Add((s.X, s.Z, w)); }
            bool Free(float x, float z) { foreach (var (sx, sz, w) in near) { float dx = sx - x, dz = sz - z, m = w * 0.9f + 0.75f; if (dx * dx + dz * dz < m * m) return false; } var (gx, gz) = r.Grade(x, z, 1f); return gx * gx + gz * gz < 0.36f && (r.Pool(x, z) == null || r.Pool(f.X, f.Z) != null) && (r.Sea < -900 || r.Near(x, z) > r.Sea + 0.15f); }
            if (Free(f.X, f.Z)) continue; bool done = false; for (float d = 0.7f; d < 6 && !done; d += 0.6f) for (int i = 0; i < 14; i++) { float a = i * 0.4488f + f.Id * 1.7f, x = f.X + MathF.Cos(a) * d, z = f.Z + MathF.Sin(a) * d; if (!Free(x, z)) continue; f.X = x; f.Z = z; f.Y = r.Near(x, z); done = true; break; }
        }
    }
    /// <summary>A spot near here where he can stand beside the thing: not too steep, dry, or at the water's edge for what swims.</summary>
    static (float x, float z)? Stand(Relief r, Rng g, float x, float z, float round, Form form, bool lives, List<FindSpot> others)
    {
        // what swims and lives is in the nearest water there is, however far; only empty skins may lie where the water has gone
        bool swims = form == Form.Swimmer; if (swims && lives) { float best = 1e9f; (float, float)? at = null; for (float v = z - 260; v < z + 260; v += 2) for (float u = x - 260; u < x + 260; u += 2) { float d = (u - x) * (u - x) + (v - z) * (v - z); if (d > best || Math.Abs(u) > 330 || Math.Abs(v) > 330 || u * u + v * v < 20 * 20 || r.Pool(u, v) is not { } w || w - r.Near(u, v) is < 0.16f or > 0.9f || others.Any(q => (q.X - u) * (q.X - u) + (q.Z - v) * (q.Z - v) < 36)) continue; var (gx, gz) = r.Grade(u, v, 1f); if (gx * gx + gz * gz > 0.36f) continue; best = d * (float)g.Range(0.75, 1); at = (u, v); } if (at != null) return at; }
        for (int i = 0; i < 260; i++)
        {
            double a = g.Range(0, Math.PI * 2), d = Math.Sqrt(g.Unit()) * round * (1 + i / 200.0); float u = x + (float)(Math.Cos(a) * d), v = z + (float)(Math.Sin(a) * d); if (Math.Abs(u) > 440 || Math.Abs(v) > 440) continue; var (gx, gz) = r.Grade(u, v, 1f); if (gx * gx + gz * gz > 0.42f) continue;
            bool pool = r.Pool(u, v) is { } w && w - r.Near(u, v) > 0.12f; if (swims ? !pool && i < 200 : pool || r.Sea > -900 && r.Near(u, v) < r.Sea + 0.15f) continue; return (u, v);
        }
        return null;
    }

    static List<LandPlace> Places(Relief r, WorldKind w)
    {
        var l = new List<LandPlace>(); void P(string mark, string id, string name, float dx, float dz, float round, double worth, bool shelter, params Form[] suits) { if (r.Marks.Find(m => m.What == mark) is not { } m) return; float c = MathF.Cos(m.Yaw), s = MathF.Sin(m.Yaw), x = m.X + dx * c + dz * s, z = m.Z - dx * s + dz * c; l.Add(new LandPlace { Id = id, Name = name, X = x, Y = r.Near(x, z), Z = z, Round = round, Worth = worth, Shelter = shelter, Suits = suits }); }
        if (w == WorldKind.Living)
        {
            P("arch", "arch", "The great arch", 4.5f, 6, 6, 2.2, false, Form.Lantern, Form.Shell, Form.Film); P("pools", "pools", "The stair of pools", 0, 0, 16, 1.4, false, Form.Swimmer, Form.Film, Form.Thread); P("sails", "sails", "The ridge of sails", 0, 22, 12, 1.6, false, Form.Seed, Form.Frond, Form.Spore);
            P("den", "den", "The hollow rock", 0, 4, 8, 1.3, true, Form.Lantern, Form.Thread, Form.Film, Form.Spore); P("bones", "bones", "The field of old shells", 0, 0, 13, 1.6, false, Form.Shell, Form.Seed, Form.Thread); P("lookout", "lookout", "The headland", 0, 0, 10, 2.0, false, Form.Spore, Form.Frond, Form.Seed);
        }
        else foreach (var m in r.Marks) if (m.What.StartsWith("place:")) { var q = m.What[6..].Split('|'); l.Add(new LandPlace { Id = q[0], Name = q[1], X = m.X, Y = m.Y, Z = m.Z, Round = m.Size, Worth = 1.6, Shelter = q.Length > 2 && q[2] == "shelter", Suits = q.Length > 3 ? q[3].Split('+').Select(Enum.Parse<Form>).ToArray() : Array.Empty<Form>() }); }
        return l;
    }
}
