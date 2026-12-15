using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Xunit;

namespace Ascension.Core.Tests;

public class WorldAndAtlasTests
{
    [Fact]
    public void Worlds_are_deterministic()
    {
        var cat = DestinationCatalog.BuiltIn();
        foreach (var d in cat.All)
            for (int visit = 0; visit < 3; visit++)
            {
                var a = WorldGenerator.Generate(d, 77, visit);
                var b = WorldGenerator.Generate(d, 77, visit);
                Assert.Equal(System.Text.Json.JsonSerializer.Serialize(a), System.Text.Json.JsonSerializer.Serialize(b));
                Assert.InRange(a.LifePieces.Count, 1, 3);
                Assert.Equal(a.LifePieces.Count, a.LifePieces.Distinct().Count());
                Assert.InRange(a.GravityG, 0.05, 12);
                Assert.Matches("^#[0-9a-f]{6}$", a.StarLightColour);
                Assert.Matches("^#[0-9a-f]{6}$", a.LifeColour);
                Assert.False(string.IsNullOrWhiteSpace(a.Name));
                Assert.Equal(d.GalaxyName, a.GalaxyName);
            }
        var first = cat.All[0];
        Assert.NotEqual(WorldGenerator.Generate(first, 1, 1).Name, WorldGenerator.Generate(first, 1, 2).Name);
        Assert.Equal(WorldGenerator.StableHash("exo:Kepler-22 b"), WorldGenerator.StableHash("exo:Kepler-22 b"));
    }

    [Fact]
    public void Real_planet_data_drives_the_world()
    {
        var hot = DestinationCatalog.FromPlanet(new PlanetRecord { Name = "55 Cnc e", HostStar = "55 Cnc", RadiusEarth = 1.88, MassEarth = 8.0, EquilibriumTempK = 1958, SpectralType = "G8 V", DistancePc = 12.6 });
        var w = WorldGenerator.Generate(hot, 1);
        Assert.Equal("55 Cnc e", w.Name);
        Assert.True(w.IsRealPlanet);
        Assert.Equal(WorldType.Lava, w.Type);
        Assert.Equal(Climate.Scorching, w.Climate);
        Assert.Equal(2.26, w.GravityG, 2); // 8.0 / 1.88^2
        Assert.Equal("#fff4ea", w.StarLightColour);
        Assert.Equal(12.6, w.DistancePc);

        var giant = WorldGenerator.Generate(DestinationCatalog.FromPlanet(new PlanetRecord { Name = "51 Peg b", HostStar = "51 Peg", RadiusEarth = 14.3, MassEarth = 146, SpectralType = "G2 IV" }), 1);
        Assert.Equal(WorldType.GasGiant, giant.Type);

        var dim = WorldGenerator.Generate(DestinationCatalog.FromPlanet(new PlanetRecord { Name = "TRAPPIST-1 e", HostStar = "TRAPPIST-1", RadiusEarth = 0.92, MassEarth = 0.69, EquilibriumTempK = 250, SpectralType = "M8 V" }), 1);
        Assert.Equal("#ffb56c", dim.StarLightColour);
        Assert.Equal(Climate.Temperate, dim.Climate);

        // A later visit to the same system surveys a procedural neighbour, not the real planet again.
        var neighbour = WorldGenerator.Generate(hot, 1, visitIndex: 1);
        Assert.False(neighbour.IsRealPlanet);
        Assert.Equal("55 Cnc", neighbour.HostStar);
        Assert.NotEqual("55 Cnc e", neighbour.Name);

        // Nothing but a name still works.
        var bare = WorldGenerator.Generate(DestinationCatalog.FromPlanet(new PlanetRecord { Name = "Mystery b" }), 1);
        Assert.True(bare.GravityG > 0);
    }

    [Fact]
    public void Far_galaxy_worlds_are_procedural_inside_a_real_galaxy()
    {
        var d = DestinationCatalog.FromGalaxy(new GalaxyRecord { Name = "Andromeda (M31)", DistanceMpc = 0.77 });
        var w = WorldGenerator.Generate(d, 5);
        Assert.False(w.IsRealPlanet);
        Assert.Equal("Andromeda (M31)", w.GalaxyName);
        Assert.StartsWith(w.HostStar, w.Name);
        Assert.Equal(770_000, w.DistancePc!.Value, 3);
    }

    [Fact]
    public void Catalogue_reads_pipeline_json_and_tolerates_gaps()
    {
        const string planets = """
        [
          {"name":"Alpha b","host":"Alpha","ra":10.5,"dec":-3.2,"dist_pc":12.5,"radius_e":1.1,"mass_e":1.3,"eq_temp_k":280,"st_spectype":"K2 V","x":1,"y":2,"z":3},
          {"name":"Beta c","host":"Beta","radius_e":null,"mass_e":"4.5","eq_temp_k":"n/a"},
          {"name":"Gamma d"},
          {"host":"Nameless"},
          42
        ]
        """;
        const string galaxies = """[{"name":"NGC 1","ra":1,"dec":2,"dist_mpc":3.5,"type":"Spiral","x":0,"y":0,"z":0},{"name":"NGC 2"},{"dist_mpc":9}]""";
        var cat = DestinationCatalog.FromJson(planets, galaxies);
        Assert.Equal(3, cat.Planets.Count);
        Assert.Equal(2, cat.Galaxies.Count);
        Assert.Equal(5, cat.All.Count);
        var alpha = cat.Find("exo:Alpha b");
        Assert.Equal(12.5, alpha.Planet!.DistancePc);
        Assert.Equal("K2 V", alpha.Planet.SpectralType);
        Assert.Equal(3, alpha.Planet.Z);
        var beta = cat.Find("exo:Beta c").Planet!;
        Assert.Null(beta.RadiusEarth);
        Assert.Equal(4.5, beta.MassEarth);
        Assert.Null(beta.EquilibriumTempK);
        Assert.Equal("Gamma d", cat.Find("exo:Gamma d").Planet!.HostStar);
        Assert.True(cat.Find("gal:NGC 1").IsFarGalaxy);
        Assert.All(cat.All, d => WorldGenerator.Generate(d, 1));

        // Unknown ids (data changed after a save) still resolve.
        Assert.Equal("Gone b", cat.Find("exo:Gone b").Name);
        Assert.True(cat.Find("gal:Lost Galaxy").IsFarGalaxy);

        // A session runs on the supplied data.
        var s = GameSession.NewGame("Data", 3, catalog: cat);
        Assert.All(s.Gates, g => Assert.Contains(cat.All, d => d.Id == g.DestinationId));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "   ")]
    [InlineData("{broken", "[]")]
    [InlineData("{\"rows\":[]}", "\"text\"")]
    public void Catalogue_falls_back_to_the_built_in_list(string? planets, string? galaxies)
    {
        var cat = DestinationCatalog.FromJson(planets, galaxies);
        Assert.True(cat.Planets.Count >= 10);
        Assert.True(cat.Galaxies.Count >= 8);
        var used = new List<string>();
        var rng = new Random(1);
        for (int i = 0; i < cat.All.Count; i++) used.Add(cat.Pick(rng, used).Id);
        Assert.Equal(cat.All.Count, used.Distinct().Count()); // no repeats until the list runs out
        Assert.NotNull(cat.Pick(rng, used));
    }

    [Fact]
    public void Fleet_has_the_listed_classes_and_the_ark_is_atlas()
    {
        var s = GameSession.NewGame("  Dawn Chorus ", 1);
        Assert.Equal("Dawn Chorus", s.Fleet.Name);
        var expected = new Dictionary<ShipClass, int>
        {
            [ShipClass.Ark] = 1, [ShipClass.Forge] = 2, [ShipClass.Harvester] = 4, [ShipClass.Cradle] = 2, [ShipClass.Warden] = 6,
            [ShipClass.Seedrunner] = 12, [ShipClass.Lantern] = 4, [ShipClass.Descender] = 24, [ShipClass.Tender] = 100,
        };
        Assert.Equal(expected, s.Fleet.Ships.ToDictionary(g => g.Class, g => g.Count));
        Assert.All(s.Fleet.Ships, g => Assert.Equal(ShipStatus.Ready, g.Status));
        Assert.Equal("Atlas", FleetCatalog.ArkName);
        s.RenameFleet("Second Wind");
        Assert.Equal("Second Wind", s.Fleet.Name);
        s.RenameFleet("  ");
        Assert.Equal("Second Wind", s.Fleet.Name);
    }

    [Fact]
    public void Atlas_has_two_to_four_lines_per_event_and_never_says_the_banned_word()
    {
        foreach (var evt in Enum.GetValues<AtlasEvent>())
        {
            var lines = AtlasLines.For(evt);
            Assert.True(lines.Count >= 2, evt.ToString());
            if (evt != AtlasEvent.RandomHistory) Assert.True(lines.Count <= 4, evt.ToString());
            Assert.All(lines, l => Assert.DoesNotContain("wormhole", l, StringComparison.OrdinalIgnoreCase));
        }
        string all = string.Join(" ", AtlasLines.All.Values.SelectMany(v => v));
        foreach (var word in new[] { "the Bloom", "the Merge", "the Upload", "Energy Crisis", "volunteers", "Long Sleep", "Dyson Swarm", "Silence of Earth", "the Ceiling", "Republic of Sol", "Lumen", "The First", "Every mind aboard is a human mind" })
            Assert.Contains(word, all, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Atlas_never_repeats_a_line_until_all_are_used()
    {
        var memory = new AtlasMemory();
        var voice = new AtlasVoice(memory, new Random(3));
        int n = AtlasLines.For(AtlasEvent.RandomHistory).Count;
        string? last = null;
        for (int round = 0; round < 5; round++)
        {
            var heard = Enumerable.Range(0, n).Select(_ => voice.Next(AtlasEvent.RandomHistory)!).ToList();
            Assert.Equal(n, heard.Distinct().Count());
            Assert.NotEqual(last, heard[0]);
            last = heard[^1];
        }
        // The "used" memory lives in the save, so the rule survives a reload.
        var voice2 = new AtlasVoice(memory, new Random(99));
        var a = voice.Next(AtlasEvent.Wake);
        var b = voice2.Next(AtlasEvent.Wake);
        var c = voice2.Next(AtlasEvent.Wake);
        Assert.Equal(3, new[] { a, b, c }.Distinct().Count());
    }

    [Fact]
    public void Atlas_speaks_rarely_on_routine_events()
    {
        var voice = new AtlasVoice(new AtlasMemory(), new Random(5));
        int spoken = Enumerable.Range(0, 1000).Count(_ => voice.Maybe(AtlasEvent.ResearchDone, 0.3) is not null);
        Assert.InRange(spoken, 230, 370);
        Assert.Null(voice.Maybe(AtlasEvent.ResearchDone, 0));

        var s = GameSession.NewGame("Quiet", 1);
        Assert.NotNull(s.RequestAtlasLine(AtlasEvent.Wake));
        Assert.Contains(s.DrainEvents(), e => e is AtlasLine { Event: AtlasEvent.Wake });
        // Ambient history: at most one line per ten open minutes, and not every time.
        s.Tick(1);
        for (int i = 0; i < 600; i++) s.Tick(60);
        int history = s.DrainEvents().Count(e => e is AtlasLine { Event: AtlasEvent.RandomHistory });
        Assert.InRange(history, 5, 30);
    }
}
