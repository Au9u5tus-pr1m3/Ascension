using Ascension.Core.Survey;

namespace Ascension.Core.Land;

/// <summary>One site = one seed + one type. Every kind of ground is made through here.</summary>
public static class Ground
{
    public static Relief Make(ulong seed, WorldKind kind) => Make(seed, kind, "");
    /// <summary>terrain is the survey's name for the ground (tidal_flat, black_coast, ...). An empty name gives the best-known view of that world.</summary>
    public static Relief Make(ulong seed, WorldKind kind, string terrain) => kind switch { _ => LivingCoast.Make(seed, Coast(terrain)) };

    /// <summary>How each kind of coast differs. The bones of the place stay the same; its proportions, water and rock change.</summary>
    public static CoastShape Coast(string t) => t switch
    {
        "tidal_flat" => new() { Shelf = 9, Rise = 2.5f, Head = 34, Ridge = 22, Beach = 62, Pools = 0, Tide = 1.9f, Moor = 4, Hills = 220 }, "reef_shelf" => new() { Shelf = 12, Head = 46, Ridge = 26, Pools = 1, Reef = 1.4f, Tide = 1.7f }, "black_coast" => new() { Shelf = 17, Head = 66, Ridge = 36, Pools = 0, Rough = 1.35f, Hills = 460 }, "reed_marsh" => new() { Shelf = 8, Rise = 3, Head = 30, Ridge = 18, Pools = 1, Moor = 5, Hills = 240 },
        "river_mouth" => new() { Shelf = 10, Rise = 3, Head = 44, Ridge = 26, Beach = 48, Pools = 1 }, "warm_shallows" => new() { Shelf = 10, Head = 38, Ridge = 22, Pools = 1, Reef = 1.5f, Beach = 44 }, "high_moor" => new() { Shelf = 26, Head = 74, Ridge = 38, Pools = 1, Moor = 14, Hills = 520 }, "drifting_mat" => new() { Shelf = 9, Head = 32, Ridge = 20, Pools = 1, Reef = 1.2f, Moor = 6 }, "sea_cave" => new() { Shelf = 18, Head = 70, Ridge = 34, Pools = 1, Rough = 1.2f }, _ => new(),
    };
}
