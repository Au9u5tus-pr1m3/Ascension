using System;
using System.Collections.Generic;
using System.Linq;

namespace Ascension.Core;

public enum WorldType { Rocky, Ocean, Desert, Lava, Ice, GasGiant, IceGiant }
public enum Climate { Scorching, Hot, Temperate, Cold, Frozen }

/// <summary>A world the fleet surveys. Generated once per run and stored in saves and map records.</summary>
public sealed class World
{
    public string Name { get; set; } = "";
    public string DestinationId { get; set; } = "";
    public string HostStar { get; set; } = "";
    public string GalaxyName { get; set; } = "";
    public bool IsRealPlanet { get; set; }
    public WorldType Type { get; set; }
    public double RadiusEarth { get; set; }
    /// <summary>Surface (or cloud-top) gravity in Earth g.</summary>
    public double GravityG { get; set; }
    public double EquilibriumTempK { get; set; }
    public Climate Climate { get; set; }
    public string StarSpectralType { get; set; } = "";
    /// <summary>Hex colour of the star's light, e.g. "#ffd2a1".</summary>
    public string StarLightColour { get; set; } = "#fff4ea";
    /// <summary>Hex colour local life would most likely take under that light.</summary>
    public string LifeColour { get; set; } = "#4caf50";
    /// <summary>1-3 named life pieces this world can yield if it has life.</summary>
    public List<string> LifePieces { get; set; } = new();
    public double? DistancePc { get; set; }
}

/// <summary>Deterministic world builder: same destination, seed and visit number always give the same world.</summary>
public static class WorldGenerator
{
    public static List<string> DefaultLifePieces() => new()
    {
        "Nerve Net", "Ion Channel", "Synapse", "Myelin Sheath", "Light-Sensing Cell", "Chemical Signalling",
        "Memory Trace", "Sleep Rhythm", "Dream State", "Pain Reflex", "Fear Circuit", "Reward Loop",
        "Spatial Map", "Mirror Response", "Song Learning", "Play Behaviour", "Social Bond", "Tool Use",
        "Swarm Sense", "Quorum Sensing", "Root Network", "Regeneration", "Magnetic Sense", "Echo Sense",
    };

    /// <summary>FNV-1a. string.GetHashCode is randomised per process, so it cannot be used for seeds.</summary>
    public static int StableHash(string text)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (char c in text) { h ^= c; h *= 16777619; }
            return (int)h;
        }
    }

    /// <param name="destination">Where the gate leads.</param>
    /// <param name="seed">The save's seed.</param>
    /// <param name="visitIndex">0 = first run through this gate. For a real exoplanet, visit 0 is the planet itself; later visits are procedural neighbours in the same system.</param>
    /// <param name="lifePiecePool">Names to draw life pieces from; null = default pool.</param>
    public static World Generate(Destination destination, int seed, int visitIndex = 0, IReadOnlyList<string>? lifePiecePool = null)
    {
        var rng = new Random(unchecked(StableHash(destination.Id) * 31 + seed * 17 + visitIndex * 7919));
        var planet = destination.Planet;
        bool real = planet is not null && visitIndex == 0;

        string spec = planet?.SpectralType ?? RandomSpectralType(rng);
        char cls = SpectralClass(spec);

        double radius, mass, temp;
        if (real)
        {
            radius = planet!.RadiusEarth ?? (planet.MassEarth is double m0 ? RadiusFromMass(m0) : Range(rng, 0.6, 2.4));
            mass = planet.MassEarth ?? MassFromRadius(radius);
            temp = planet.EquilibriumTempK ?? Range(rng, 150, 420);
        }
        else
        {
            // Mostly small worlds, a few giants.
            double roll = rng.NextDouble();
            radius = roll < 0.75 ? Range(rng, 0.5, 2.2) : roll < 0.9 ? Range(rng, 2.2, 5.0) : Range(rng, 6.0, 13.0);
            mass = MassFromRadius(radius) * Range(rng, 0.85, 1.15);
            temp = Range(rng, 90, 700);
        }
        radius = Math.Clamp(radius, 0.1, 30);
        mass = Math.Clamp(mass, 0.01, 5000);

        var type = Classify(radius, temp, rng);
        var pool = lifePiecePool is { Count: > 0 } ? lifePiecePool : DefaultLifePieces();
        int pieceCount = Math.Min(pool.Count, 1 + rng.Next(3));
        var pieces = pool.OrderBy(_ => rng.Next()).Take(pieceCount).ToList();

        string host = planet?.HostStar ?? ProceduralStarName(rng);
        return new World
        {
            Name = real ? planet!.Name : ProceduralName(destination, host, visitIndex, rng),
            DestinationId = destination.Id,
            HostStar = host,
            GalaxyName = destination.GalaxyName,
            IsRealPlanet = real,
            Type = type,
            RadiusEarth = Math.Round(radius, 2),
            GravityG = Math.Round(Math.Clamp(mass / (radius * radius), 0.05, 12), 2),
            EquilibriumTempK = Math.Round(temp),
            Climate = ClimateFor(temp),
            StarSpectralType = spec,
            StarLightColour = StarColour(cls),
            LifeColour = LifeColourFor(cls, rng),
            LifePieces = pieces,
            DistancePc = planet?.DistancePc ?? (destination.Galaxy?.DistanceMpc is double mpc ? mpc * 1_000_000 : null),
        };
    }

    public static Climate ClimateFor(double tempK) =>
        tempK >= 700 ? Climate.Scorching : tempK >= 330 ? Climate.Hot : tempK >= 240 ? Climate.Temperate : tempK >= 150 ? Climate.Cold : Climate.Frozen;

    private static WorldType Classify(double radius, double temp, Random rng)
    {
        if (radius >= 6) return WorldType.GasGiant;
        if (radius >= 3) return WorldType.IceGiant;
        if (temp >= 900) return WorldType.Lava;
        if (temp >= 330) return WorldType.Desert;
        if (temp >= 240) return rng.NextDouble() < 0.5 ? WorldType.Ocean : WorldType.Rocky;
        if (temp >= 150) return rng.NextDouble() < 0.5 ? WorldType.Ice : WorldType.Rocky;
        return WorldType.Ice;
    }

    // Rough mass-radius relations (rocky below ~1.6 Earth radii, puffier above).
    private static double MassFromRadius(double r) => r < 1.6 ? Math.Pow(r, 3.7) : r < 6 ? 2.7 * Math.Pow(r, 1.3) : 318 * Math.Pow(r / 11.2, 1.0);
    private static double RadiusFromMass(double m) => m < 5.7 ? Math.Pow(m, 1 / 3.7) : m < 100 ? Math.Pow(m / 2.7, 1 / 1.3) : Math.Min(13, 11.2 * m / 318);

    private static double Range(Random rng, double lo, double hi) => lo + rng.NextDouble() * (hi - lo);

    private static string RandomSpectralType(Random rng)
    {
        double r = rng.NextDouble();
        string c = r < 0.55 ? "M" : r < 0.75 ? "K" : r < 0.9 ? "G" : r < 0.97 ? "F" : "A";
        return $"{c}{rng.Next(10)} V";
    }

    private static char SpectralClass(string? spec)
    {
        foreach (char c in (spec ?? "").ToUpperInvariant())
            if ("OBAFGKM".Contains(c)) return c;
        return 'G';
    }

    public static string StarColour(char cls) => cls switch
    {
        'O' => "#9bb0ff", 'B' => "#aabfff", 'A' => "#cad7ff", 'F' => "#f8f7ff",
        'G' => "#fff4ea", 'K' => "#ffd2a1", 'M' => "#ffb56c", _ => "#fff4ea"
    };

    // Speculative pigment colours: life under dim red stars absorbs everything it can (dark), under hot stars it reflects blue.
    private static string LifeColourFor(char cls, Random rng)
    {
        string[] options = cls switch
        {
            'M' => new[] { "#3a1f2b", "#4a2a1a", "#2b2b33" },
            'K' => new[] { "#8a3d2e", "#a0522d", "#6b8e23" },
            'G' => new[] { "#4caf50", "#6fbf4a", "#3f9b5f" },
            'F' => new[] { "#2e9e8f", "#3aa6c4", "#5fb89a" },
            _ => new[] { "#3f6fd1", "#5a7fe0", "#7a5fd0" },
        };
        return options[rng.Next(options.Length)];
    }

    private static readonly string[] Syl = { "ve", "ra", "ko", "lu", "tha", "mi", "or", "an", "dus", "sel", "ix", "ny", "ar", "el", "os", "ta", "ri", "um", "ka", "zen" };

    private static string ProceduralStarName(Random rng)
    {
        int n = 2 + rng.Next(2);
        var s = string.Concat(Enumerable.Range(0, n).Select(_ => Syl[rng.Next(Syl.Length)]));
        return char.ToUpperInvariant(s[0]) + s[1..];
    }

    private static string ProceduralName(Destination d, string host, int visitIndex, Random rng)
    {
        // In a real system: an uncatalogued neighbour of the known planet. In a far galaxy: a numbered world of a new star.
        if (d.Planet is not null) return $"{host} {(char)('m' + (visitIndex - 1) % 12)} (uncatalogued)";
        return $"{host}-{1 + rng.Next(9)}";
    }
}
