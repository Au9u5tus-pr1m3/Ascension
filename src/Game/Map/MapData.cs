using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Ascension.Game.Map;

public sealed class StarRec
{
    public string Name = "";
    public string Spec = "";
    public Vector3 Pos;          // compressed map position (Godot axes)
    public double DistPc;
    public double Mag;
}

public sealed class HostRec
{
    public string Name = "";
    public string Spec = "";
    public Vector3 Pos;
    public double DistPc;
    public int Planets;
}

public sealed class GalaxyRec
{
    public string Name = "";
    public string? Common;
    public string Type = "";
    public Vector3 Pos;
    public double DistMpc;
    public double? Mag;
    public string Display => Common is { Length: > 0 } ? $"{Common} ({Name})" : Name;
}

public sealed class ClusterRec
{
    public string Name = "";
    public string Kind = "";
    public Vector3 Pos;
    public double DistMpc;
}

/// <summary>
/// Scale rules of the map. Directions are always the real catalogued ones; only the radius is compressed,
/// so near and far things keep their relative order and both stay visible.
/// Data frame: Sun-centred galactic Cartesian (+x Galactic Centre, +y l=90, +z north galactic pole).
/// Godot frame: galactic x -> X, galactic z -> Y (up), galactic y -> -Z.
/// </summary>
public static class MapScale
{
    /// <summary>Galaxy level: map radius = 10 * log10(1 + parsecs / 2).</summary>
    public const float GalaxyR0Pc = 2f;
    /// <summary>Universe level: map radius = 10 * log10(1 + megaparsecs / 0.3).</summary>
    public const float UniverseR0Mpc = 0.3f;
    public const float K = 10f;

    public static Vector3 ToGodot(double x, double y, double z) => new((float)x, (float)z, (float)-y);

    public static Vector3 Compress(Vector3 p, float r0)
    {
        float r = p.Length();
        if (r < 1e-9f) return Vector3.Zero;
        return p / r * (K * MathF.Log10(1f + r / r0));
    }

    public static Vector3 GalaxyPos(double xPc, double yPc, double zPc) => Compress(ToGodot(xPc, yPc, zPc), GalaxyR0Pc);
    public static Vector3 UniversePos(double xMpc, double yMpc, double zMpc) => Compress(ToGodot(xMpc, yMpc, zMpc), UniverseR0Mpc);
}

/// <summary>The pipeline catalogues, parsed once and kept for the life of the program.</summary>
public sealed class MapData
{
    public readonly List<StarRec> Stars = new();
    public readonly List<HostRec> Hosts = new();
    public readonly List<GalaxyRec> Galaxies = new();
    public readonly List<ClusterRec> Clusters = new();
    /// <summary>The Sun's path ahead, already compressed to galaxy-level map positions.</summary>
    public readonly List<Vector3> SunPath = new();
    /// <summary>Running length along SunPath in map units.</summary>
    public readonly List<float> SunPathLength = new();

    private static MapData? _cached;
    public static MapData Get() => _cached ??= Load();

    private static double? Num(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

    private static string? Str(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static IEnumerable<JsonElement> Rows(string file)
    {
        var list = new List<JsonElement>();
        try
        {
            var text = G.ReadText("res://data/" + file);
            if (string.IsNullOrWhiteSpace(text)) return list;
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return list;
            foreach (var e in doc.RootElement.EnumerateArray()) list.Add(e.Clone());
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Map: could not read {file}: {ex.Message}");
        }
        return list;
    }

    private static MapData Load()
    {
        var d = new MapData();

        foreach (var e in Rows("stars.json"))
        {
            double? x = Num(e, "x"), y = Num(e, "y"), z = Num(e, "z");
            var name = Str(e, "name") ?? Str(e, "alt");
            if (x is null || y is null || z is null || string.IsNullOrEmpty(name)) continue;
            d.Stars.Add(new StarRec
            {
                Name = name!, Spec = Str(e, "spectype") ?? "", Pos = MapScale.GalaxyPos(x.Value, y.Value, z.Value),
                DistPc = Num(e, "dist_pc") ?? Math.Sqrt(x.Value * x.Value + y.Value * y.Value + z.Value * z.Value), Mag = Num(e, "mag") ?? 6
            });
        }

        foreach (var e in Rows("host_systems.json"))
        {
            double? x = Num(e, "x"), y = Num(e, "y"), z = Num(e, "z");
            var name = Str(e, "host");
            if (x is null || y is null || z is null || string.IsNullOrEmpty(name)) continue;
            d.Hosts.Add(new HostRec
            {
                Name = name!, Spec = Str(e, "st_spectype") ?? "", Pos = MapScale.GalaxyPos(x.Value, y.Value, z.Value),
                DistPc = Num(e, "dist_pc") ?? 0, Planets = (int)(Num(e, "planet_count") ?? 1)
            });
        }

        foreach (var e in Rows("galaxies.json"))
        {
            double? x = Num(e, "x"), y = Num(e, "y"), z = Num(e, "z");
            var name = Str(e, "name");
            if (x is null || y is null || z is null || string.IsNullOrEmpty(name)) continue;
            d.Galaxies.Add(new GalaxyRec
            {
                Name = name!, Common = Str(e, "common"), Type = Str(e, "type") ?? "", Pos = MapScale.UniversePos(x.Value, y.Value, z.Value),
                DistMpc = Num(e, "dist_mpc") ?? 0, Mag = Num(e, "mag")
            });
        }

        foreach (var e in Rows("clusters.json"))
        {
            double? x = Num(e, "x"), y = Num(e, "y"), z = Num(e, "z");
            var name = Str(e, "name");
            if (x is null || y is null || z is null || string.IsNullOrEmpty(name)) continue;
            d.Clusters.Add(new ClusterRec
            {
                Name = name!, Kind = Str(e, "kind") ?? "cluster", Pos = MapScale.UniversePos(x.Value, y.Value, z.Value), DistMpc = Num(e, "dist_mpc") ?? 0
            });
        }

        try
        {
            var text = G.ReadText("res://data/sun_path.json");
            if (!string.IsNullOrWhiteSpace(text))
            {
                using var doc = JsonDocument.Parse(text);
                if (doc.RootElement.TryGetProperty("coarse", out var coarse) && coarse.TryGetProperty("points", out var pts) && pts.ValueKind == JsonValueKind.Array)
                    foreach (var p in pts.EnumerateArray())
                    {
                        double? x = Num(p, "x"), y = Num(p, "y"), z = Num(p, "z");
                        if (x is null || y is null || z is null) continue;
                        d.SunPath.Add(MapScale.GalaxyPos(x.Value, y.Value, z.Value));
                    }
            }
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Map: could not read sun_path.json: {ex.Message}");
        }
        if (d.SunPath.Count < 2)
        {
            // Fallback: straight ahead toward l=90 (the direction of galactic rotation).
            d.SunPath.Clear();
            for (int i = 0; i <= 20; i++) d.SunPath.Add(MapScale.GalaxyPos(0, i * 25.0, 0));
        }
        float run = 0;
        for (int i = 0; i < d.SunPath.Count; i++)
        {
            if (i > 0) run += d.SunPath[i].DistanceTo(d.SunPath[i - 1]);
            d.SunPathLength.Add(run);
        }
        return d;
    }

    /// <summary>Point on the drawn Sun path at a map distance from Sol. Negative values lie behind the Sun.</summary>
    public Vector3 PathPoint(float distance)
    {
        var dir0 = (SunPath[1] - SunPath[0]).Normalized();
        if (distance <= 0) return SunPath[0] + dir0 * distance;
        for (int i = 1; i < SunPath.Count; i++)
        {
            if (distance > SunPathLength[i]) continue;
            float seg = SunPathLength[i] - SunPathLength[i - 1];
            float t = seg <= 1e-6f ? 0 : (distance - SunPathLength[i - 1]) / seg;
            return SunPath[i - 1].Lerp(SunPath[i], t);
        }
        return SunPath[^1];
    }

    public Vector3 PathTangent(float distance)
    {
        var v = PathPoint(distance + 0.05f) - PathPoint(distance - 0.05f);
        return v.LengthSquared() < 1e-10f ? new Vector3(0, 0, -1) : v.Normalized();
    }

    public float PathTotalLength => SunPathLength[^1];

    /// <summary>Display colour for a spectral type string such as "G2V", "sdM4" or "K0 III".</summary>
    public static Color SpectralColour(string? spec)
    {
        if (!string.IsNullOrEmpty(spec))
            foreach (char c in spec)
                switch (c)
                {
                    case 'O': return new Color("9bb0ff");
                    case 'B': return new Color("aabfff");
                    case 'A': return new Color("cad7ff");
                    case 'F': return new Color("f8f7ff");
                    case 'G': return new Color("fff1dc");
                    case 'K': return new Color("ffd2a1");
                    case 'M': return new Color("ffb070");
                    case 'W': return new Color("9bb0ff");
                }
        return new Color("e6e6ee");
    }
}
