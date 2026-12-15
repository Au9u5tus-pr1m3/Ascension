using System.Collections.Generic;
using System.Linq;

namespace Ascension.Core;

public enum ShipClass { Ark, Forge, Harvester, Cradle, Warden, Seedrunner, Lantern, Descender, Tender }
public enum ShipStatus { Ready, Deployed, Lost }

public sealed record ShipClassDef(ShipClass Class, int Count, string Role);

public sealed class ShipGroup
{
    public ShipClass Class { get; set; }
    public int Count { get; set; }
    public ShipStatus Status { get; set; }
    public string Role { get; set; } = "";
}

public sealed class FleetState
{
    /// <summary>Player-chosen fleet name. The Ark itself is Atlas and cannot be renamed.</summary>
    public string Name { get; set; } = "";
    public List<ShipGroup> Ships { get; set; } = new();

    public int CountOf(ShipClass c) => Ships.Where(s => s.Class == c).Sum(s => s.Count);
    public bool IsReady => Ships.Count > 0 && Ships.All(s => s.Status == ShipStatus.Ready);
    public bool IsLost => Ships.Any(s => s.Status == ShipStatus.Lost);
    public void SetStatus(ShipStatus status) { foreach (var s in Ships) s.Status = status; }
}

public static class FleetCatalog
{
    /// <summary>The Ark is a person: a human mind in a ship body.</summary>
    public const string ArkName = "Atlas";

    public static List<ShipClassDef> DefaultClasses() => new()
    {
        new(ShipClass.Ark, 1, "Atlas. Command, research and the Great Grove"),
        new(ShipClass.Forge, 2, "Mines asteroids for materials"),
        new(ShipClass.Harvester, 4, "Skims gas giants for fuel"),
        new(ShipClass.Cradle, 2, "Keeps and studies life samples"),
        new(ShipClass.Warden, 6, "Escort and defence"),
        new(ShipClass.Seedrunner, 12, "Fast scouts"),
        new(ShipClass.Lantern, 4, "Long-range telescopes and relays"),
        new(ShipClass.Descender, 24, "Landers"),
        new(ShipClass.Tender, 100, "Tugs, shuttles and repair craft"),
    };

    public static FleetState Create(string name, GameConfig config) => new()
    {
        Name = string.IsNullOrWhiteSpace(name) ? "Unnamed Fleet" : name.Trim(),
        Ships = config.FleetClasses.Select(d => new ShipGroup { Class = d.Class, Count = d.Count, Role = d.Role, Status = ShipStatus.Ready }).ToList()
    };
}
