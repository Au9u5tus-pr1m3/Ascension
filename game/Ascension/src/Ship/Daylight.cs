using Godot;

namespace Ascension;

/// <summary>
/// Where daylight can get into the ship. The Sun is the dearest lamp on board: every stop that is drawn goes into its shadows again each frame, and every point
/// of the picture asks them. But it comes in by windows only, and a window lets it in only while the Sun stands on that side of the ship. When it cannot get into
/// any place that is on show, it goes on lighting the hull and the ships outside, and nothing within: the picture is the same, a tenth sooner.
/// </summary>
public static class Daylight
{
    // the way out through the glass of each stop, in the ship's space. Rooms that are glass on many sides always count
    static readonly Vector3[] Port = [Vector3.Left], Star = [Vector3.Right];
    static readonly Dictionary<string, Vector3[]> Panes = new()
    {
        ["cabin_passage"] = Port, ["airlock"] = Port, ["seed_vault"] = Port, ["P1"] = [Vector3.Left, Vector3.Forward], ["P3"] = [Vector3.Left, Vector3.Back], ["gallery_p"] = Port,
        ["fabrication"] = Star, ["scrap_recovery"] = Star, ["hangar"] = Star, ["heat_exchange"] = Star, ["waking_pod"] = Star, ["S1"] = Star, ["S3"] = [Vector3.Right, Vector3.Back], ["gallery_s"] = Star,
    };
    static readonly HashSet<string> Glass = new() { "glass_bridge", "crown", "bridge_p1", "bridge_s1", "bridge_p3", "cabin", "lab_windows" };

    /// <summary>Can it fall into any of these places while it stands that way from the ship? A pane that leans, or bulges a little, still gets it when it stands just behind the edge.</summary>
    public static bool Enters(HashSet<string> drawn, Vector3 toSun)
    {
        foreach (var k in drawn) { if (Glass.Contains(k)) return true; if (Panes.TryGetValue(k, out var l)) foreach (var n in l) if (n.Dot(toSun) > -0.06f) return true; }
        return false;
    }

    /// <summary>For tests: true lets it shine into every stop with a window, as it did before.</summary>
    public static bool Always;
    /// <summary>Let it in or keep it out. The hollows never get any (<see cref="Stacks.Deep"/>).</summary>
    public static void Rule(DirectionalLight3D sun, bool inside)
    {
        inside |= Always; if (sun.ShadowEnabled == inside) return; sun.ShadowEnabled = inside; sun.LightCullMask = inside ? 0xFFFFFFFF & ~Stacks.Deep : Exterior.Skin;
    }
}
