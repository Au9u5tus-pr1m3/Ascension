using Ascension.Core.Survey;

namespace Ascension.Core.Land;

/// <summary>One site = one seed + one type. Every kind of ground is made through here.</summary>
public static class Ground
{
    public static Relief Make(ulong seed, WorldKind kind) => Make(seed, kind, "");
    /// <summary>terrain is the survey's name for the ground (tidal_flat, black_coast, ...). An empty name gives the best-known view of that world.</summary>
    public static Relief Make(ulong seed, WorldKind kind, string terrain) => kind switch { WorldKind.Ice => IceMoon.Make(seed, Ice(terrain)), WorldKind.Ember => EmberWorld.Make(seed, Ember(terrain)), _ => LivingCoast.Make(seed, Coast(terrain)) };

    /// <summary>How each kind of ice differs.</summary>
    public static IceShape Ice(string t) => t switch
    {
        "pressure_ridge" => new() { Ridges = 1.7f, Plate = 54, Gap = 0.8f, Chaos = 1.15f, Frost = 0.45f }, "blue_crevasse" => new() { Gap = 1.7f, Rift = 1.35f, Ridges = 0.8f, Frost = 0.32f }, "brine_pool" => new() { Pools = 6, Breath = 0.8f, Frost = 0.42f, Ridges = 0.8f }, "plume_field" => new() { Breath = 1.3f, Frost = 0.72f, Pools = 2 },
        "polar_shadow" => new() { Frost = 0.85f, Plate = 74, Gap = 0.8f, Ridges = 0.9f }, "broken_ice" => new() { Plate = 40, Gap = 1.35f, Ridges = 1.2f, Rough = 1.35f, Pools = 5, Chaos = 1.3f }, _ => new(),
    };

    /// <summary>How each kind of burnt ground differs.</summary>
    public static EmberShape Ember(string t) => t switch
    {
        "salt_pan" => new() { Thick = 0.6f, Lobe = 34, Ash = 0.72f, Clinker = 0.5f, River = 0.8f }, "ash_plain" => new() { Ash = 0.95f, Thick = 0.7f, Clinker = 0.6f, Shards = 0.7f }, "lava_tube" => new() { Thick = 1.4f, River = 1.15f, Clinker = 1.2f, Ash = 0.35f }, "acid_shore" => new() { River = 1.35f, Thick = 0.8f, Ash = 0.4f },
        "twilight_ridge" => new() { Thick = 1.5f, Hills = 1.4f, Ash = 0.45f }, "vent_field" => new() { Chimneys = 1.35f, Clinker = 1.3f, Ash = 0.6f }, "glass_desert" => new() { Shards = 1.6f, Ash = 0.28f, Clinker = 0.6f, Lobe = 32 }, _ => new(),
    };

    /// <summary>How each kind of coast differs. The bones of the place stay the same; its proportions, water and rock change.</summary>
    public static CoastShape Coast(string t) => t switch
    {
        "tidal_flat" => new() { Shelf = 9, Rise = 2.5f, Head = 34, Ridge = 22, Beach = 62, Pools = 0, Tide = 1.9f, Moor = 4, Hills = 220 }, "reef_shelf" => new() { Shelf = 12, Head = 46, Ridge = 26, Pools = 1, Reef = 1.4f, Tide = 1.7f }, "black_coast" => new() { Shelf = 17, Head = 66, Ridge = 36, Pools = 0, Rough = 1.35f, Hills = 460 }, "reed_marsh" => new() { Shelf = 8, Rise = 3, Head = 30, Ridge = 18, Pools = 1, Moor = 5, Hills = 240 },
        "river_mouth" => new() { Shelf = 10, Rise = 3, Head = 44, Ridge = 26, Beach = 48, Pools = 1 }, "warm_shallows" => new() { Shelf = 10, Head = 38, Ridge = 22, Pools = 1, Reef = 1.5f, Beach = 44 }, "high_moor" => new() { Shelf = 26, Head = 74, Ridge = 38, Pools = 1, Moor = 14, Hills = 520 }, "drifting_mat" => new() { Shelf = 9, Head = 32, Ridge = 20, Pools = 1, Reef = 1.2f, Moor = 6 }, "sea_cave" => new() { Shelf = 18, Head = 70, Ridge = 34, Pools = 1, Rough = 1.2f }, _ => new(),
    };
}
