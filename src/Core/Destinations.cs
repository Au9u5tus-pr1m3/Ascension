using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace Ascension.Core;

/// <summary>A real exoplanet row (NASA Exoplanet Archive). Any numeric field may be missing.</summary>
public sealed record PlanetRecord
{
    public string Name { get; init; } = "";
    public string HostStar { get; init; } = "";
    public double? Ra { get; init; }
    public double? Dec { get; init; }
    public double? DistancePc { get; init; }
    public double? RadiusEarth { get; init; }
    public double? MassEarth { get; init; }
    public double? EquilibriumTempK { get; init; }
    public string? SpectralType { get; init; }
    public string GalaxyName { get; init; } = "Milky Way";
    public double? X { get; init; }
    public double? Y { get; init; }
    public double? Z { get; init; }
}

/// <summary>A real catalogued galaxy. Worlds inside it are procedural.</summary>
public sealed record GalaxyRecord
{
    public string Name { get; init; } = "";
    public double? Ra { get; init; }
    public double? Dec { get; init; }
    public double? DistanceMpc { get; init; }
    public string? Type { get; init; }
    public double? X { get; init; }
    public double? Y { get; init; }
    public double? Z { get; init; }
}

/// <summary>Where a gate leads: a real exoplanet system in the Milky Way, or a real far galaxy.</summary>
public sealed record Destination
{
    /// <summary>"exo:&lt;planet name&gt;" or "gal:&lt;galaxy name&gt;".</summary>
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string GalaxyName { get; init; } = "Milky Way";
    public PlanetRecord? Planet { get; init; }
    public GalaxyRecord? Galaxy { get; init; }
    public bool IsFarGalaxy => Planet is null;
}

/// <summary>Loads the data pipeline's JSON (text passed in; no file IO here) and hands out gate destinations.</summary>
public sealed class DestinationCatalog
{
    public IReadOnlyList<PlanetRecord> Planets { get; }
    public IReadOnlyList<GalaxyRecord> Galaxies { get; }
    public IReadOnlyList<Destination> All { get; }
    private readonly Dictionary<string, Destination> _byId;

    public DestinationCatalog(IEnumerable<PlanetRecord>? planets = null, IEnumerable<GalaxyRecord>? galaxies = null)
    {
        var p = (planets ?? Array.Empty<PlanetRecord>()).Where(x => x.Name.Length > 0).ToList();
        var g = (galaxies ?? Array.Empty<GalaxyRecord>()).Where(x => x.Name.Length > 0).ToList();
        if (p.Count == 0) p = FallbackPlanets();
        if (g.Count == 0) g = FallbackGalaxies();
        Planets = p;
        Galaxies = g;
        var all = new List<Destination>();
        _byId = new Dictionary<string, Destination>();
        foreach (var d in p.Select(FromPlanet).Concat(g.Select(FromGalaxy)))
            if (_byId.TryAdd(d.Id, d)) all.Add(d);
        All = all;
    }

    /// <summary>Builds a catalogue from the text of data/exoplanets.json and data/galaxies.json. Null, empty or broken text falls back to the built-in list.</summary>
    public static DestinationCatalog FromJson(string? exoplanetsJson, string? galaxiesJson) =>
        new(ParsePlanets(exoplanetsJson), ParseGalaxies(galaxiesJson));

    public static DestinationCatalog BuiltIn() => new();

    public static Destination FromPlanet(PlanetRecord p) =>
        new() { Id = "exo:" + p.Name, Name = p.Name, GalaxyName = p.GalaxyName, Planet = p };

    public static Destination FromGalaxy(GalaxyRecord g) =>
        new() { Id = "gal:" + g.Name, Name = g.Name, GalaxyName = g.Name, Galaxy = g };

    /// <summary>Finds a destination by id. Unknown ids (data changed since the save) come back as a procedural stand-in so old saves keep working.</summary>
    public Destination Find(string id)
    {
        if (_byId.TryGetValue(id, out var d)) return d;
        var name = id.Contains(':') ? id[(id.IndexOf(':') + 1)..] : id;
        return id.StartsWith("exo:", StringComparison.Ordinal)
            ? FromPlanet(new PlanetRecord { Name = name, HostStar = name })
            : FromGalaxy(new GalaxyRecord { Name = name });
    }

    /// <summary>Picks a destination not in <paramref name="usedIds"/> where possible. Half Milky Way, half far galaxies.</summary>
    public Destination Pick(Random rng, ICollection<string> usedIds, bool? farGalaxy = null)
    {
        bool far = farGalaxy ?? rng.NextDouble() < 0.5;
        var pool = All.Where(d => d.IsFarGalaxy == far && !usedIds.Contains(d.Id)).ToList();
        if (pool.Count == 0) pool = All.Where(d => !usedIds.Contains(d.Id)).ToList();
        if (pool.Count == 0) pool = All.ToList();
        return pool[rng.Next(pool.Count)];
    }

    /// <summary>
    /// A plausibly habitable real planet for the guided first run: equilibrium temperature and radius inside the
    /// given ranges, picked with <paramref name="rng"/> (so it follows the seed). If no planet qualifies, the one
    /// closest to the ranges is used. Falls back to <see cref="Pick"/> only if there are no planets at all.
    /// </summary>
    public Destination PickHabitable(Random rng, ICollection<string> usedIds, double minTempK = 200, double maxTempK = 320,
                                     double minRadius = 0.7, double maxRadius = 1.8)
    {
        var planets = All.Where(d => d.Planet is not null && !usedIds.Contains(d.Id)).ToList();
        if (planets.Count == 0) return Pick(rng, usedIds, false);
        var fits = planets.Where(d => HabitabilityMiss(d.Planet!, minTempK, maxTempK, minRadius, maxRadius) == 0)
                          .OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
        if (fits.Count > 0) return fits[rng.Next(fits.Count)];
        return planets.OrderBy(d => HabitabilityMiss(d.Planet!, minTempK, maxTempK, minRadius, maxRadius))
                      .ThenBy(d => d.Id, StringComparer.Ordinal).First();
    }

    /// <summary>0 when a planet sits inside both ranges; otherwise how far outside it is (missing data counts as far).</summary>
    public static double HabitabilityMiss(PlanetRecord p, double minTempK, double maxTempK, double minRadius, double maxRadius)
    {
        static double Outside(double? v, double lo, double hi, double scale) =>
            v is not double x || !double.IsFinite(x) ? 10 : x < lo ? (lo - x) / scale : x > hi ? (x - hi) / scale : 0;
        return Outside(p.EquilibriumTempK, minTempK, maxTempK, 100) + Outside(p.RadiusEarth, minRadius, maxRadius, 1);
    }

    // ---------- parsing ----------

    public static List<PlanetRecord> ParsePlanets(string? json)
    {
        var list = new List<PlanetRecord>();
        foreach (var e in Rows(json))
        {
            var name = Str(e, "name") ?? Str(e, "pl_name");
            if (string.IsNullOrWhiteSpace(name)) continue;
            list.Add(new PlanetRecord
            {
                Name = name!,
                HostStar = Str(e, "host") ?? Str(e, "hostname") ?? name!,
                Ra = Num(e, "ra"), Dec = Num(e, "dec"),
                DistancePc = Num(e, "dist_pc"),
                RadiusEarth = Num(e, "radius_e"),
                MassEarth = Num(e, "mass_e"),
                EquilibriumTempK = Num(e, "eq_temp_k"),
                SpectralType = Str(e, "st_spectype"),
                GalaxyName = Str(e, "galaxy") ?? "Milky Way",
                X = Num(e, "x"), Y = Num(e, "y"), Z = Num(e, "z"),
            });
        }
        return list;
    }

    public static List<GalaxyRecord> ParseGalaxies(string? json)
    {
        var list = new List<GalaxyRecord>();
        foreach (var e in Rows(json))
        {
            var name = Str(e, "name");
            if (string.IsNullOrWhiteSpace(name)) continue;
            list.Add(new GalaxyRecord
            {
                Name = name!,
                Ra = Num(e, "ra"), Dec = Num(e, "dec"),
                DistanceMpc = Num(e, "dist_mpc"),
                Type = Str(e, "type"),
                X = Num(e, "x"), Y = Num(e, "y"), Z = Num(e, "z"),
            });
        }
        return list;
    }

    private static List<JsonElement> Rows(string? json)
    {
        var rows = new List<JsonElement>();
        if (string.IsNullOrWhiteSpace(json)) return rows;
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                // Tolerate { "items": [...] } style wrappers: take the first array property.
                foreach (var prop in root.EnumerateObject())
                    if (prop.Value.ValueKind == JsonValueKind.Array) { root = prop.Value; break; }
            }
            if (root.ValueKind != JsonValueKind.Array) return rows;
            foreach (var e in root.EnumerateArray())
                if (e.ValueKind == JsonValueKind.Object) rows.Add(e.Clone());
        }
        catch (JsonException) { }
        return rows;
    }

    private static string? Str(JsonElement e, string key)
    {
        if (!e.TryGetProperty(key, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.String => string.IsNullOrWhiteSpace(v.GetString()) ? null : v.GetString()!.Trim(),
            JsonValueKind.Number => v.GetRawText(),
            _ => null
        };
    }

    private static double? Num(JsonElement e, string key)
    {
        if (!e.TryGetProperty(key, out var v)) return null;
        double d;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out d)) { }
        else if (v.ValueKind == JsonValueKind.String &&
                 double.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) { }
        else return null;
        return double.IsFinite(d) ? d : null;
    }

    // ---------- built-in fallback (real objects, rounded values) ----------

    private static List<PlanetRecord> FallbackPlanets() => new()
    {
        new() { Name = "Proxima Cen b", HostStar = "Proxima Cen", DistancePc = 1.30, RadiusEarth = 1.03, MassEarth = 1.07, EquilibriumTempK = 234, SpectralType = "M5.5 V" },
        new() { Name = "TRAPPIST-1 e", HostStar = "TRAPPIST-1", DistancePc = 12.4, RadiusEarth = 0.92, MassEarth = 0.69, EquilibriumTempK = 250, SpectralType = "M8 V" },
        new() { Name = "Kepler-452 b", HostStar = "Kepler-452", DistancePc = 552, RadiusEarth = 1.63, EquilibriumTempK = 265, SpectralType = "G2 V" },
        new() { Name = "Kepler-186 f", HostStar = "Kepler-186", DistancePc = 177.5, RadiusEarth = 1.17, EquilibriumTempK = 188, SpectralType = "M1 V" },
        new() { Name = "LHS 1140 b", HostStar = "LHS 1140", DistancePc = 15.0, RadiusEarth = 1.73, MassEarth = 5.6, EquilibriumTempK = 226, SpectralType = "M4.5 V" },
        new() { Name = "K2-18 b", HostStar = "K2-18", DistancePc = 38.0, RadiusEarth = 2.61, MassEarth = 8.6, EquilibriumTempK = 255, SpectralType = "M2.5 V" },
        new() { Name = "55 Cnc e", HostStar = "55 Cnc", DistancePc = 12.6, RadiusEarth = 1.88, MassEarth = 8.0, EquilibriumTempK = 1958, SpectralType = "G8 V" },
        new() { Name = "51 Peg b", HostStar = "51 Peg", DistancePc = 15.5, RadiusEarth = 14.3, MassEarth = 146, EquilibriumTempK = 1260, SpectralType = "G2 IV" },
        new() { Name = "GJ 1214 b", HostStar = "GJ 1214", DistancePc = 14.6, RadiusEarth = 2.74, MassEarth = 8.2, EquilibriumTempK = 596, SpectralType = "M4.5 V" },
        new() { Name = "Kepler-22 b", HostStar = "Kepler-22", DistancePc = 195, RadiusEarth = 2.1, EquilibriumTempK = 279, SpectralType = "G5 V" },
        new() { Name = "tau Cet e", HostStar = "tau Cet", DistancePc = 3.65, MassEarth = 3.9, SpectralType = "G8 V" },
        new() { Name = "Teegarden's Star b", HostStar = "Teegarden's Star", DistancePc = 3.83, MassEarth = 1.16, EquilibriumTempK = 277, SpectralType = "M7 V" },
    };

    private static List<GalaxyRecord> FallbackGalaxies() => new()
    {
        new() { Name = "Andromeda (M31)", DistanceMpc = 0.77, Type = "Spiral" },
        new() { Name = "Triangulum (M33)", DistanceMpc = 0.86, Type = "Spiral" },
        new() { Name = "Large Magellanic Cloud", DistanceMpc = 0.05, Type = "Irregular" },
        new() { Name = "Small Magellanic Cloud", DistanceMpc = 0.062, Type = "Irregular" },
        new() { Name = "Whirlpool (M51)", DistanceMpc = 8.6, Type = "Spiral" },
        new() { Name = "Sombrero (M104)", DistanceMpc = 9.6, Type = "Spiral" },
        new() { Name = "Messier 87", DistanceMpc = 16.4, Type = "Elliptical" },
        new() { Name = "Centaurus A", DistanceMpc = 3.8, Type = "Lenticular" },
        new() { Name = "Pinwheel (M101)", DistanceMpc = 6.4, Type = "Spiral" },
        new() { Name = "Sculptor (NGC 253)", DistanceMpc = 3.5, Type = "Spiral" },
    };
}
