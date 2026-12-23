using Godot;

namespace Ascension;

/// <summary>
/// A glazed crossing. Forward the stars lie on its bow side and the Stacks behind glass on the other, with a door to the walk in the middle.
/// The aft one, to port, has the Stacks on both sides and no walk. Each side of the model is made twice, as glass and with the door.
/// </summary>
[Module("hull_bridge")]
public partial class HullBridge : ArkModule
{
    static readonly Dictionary<string, (string door, string halls)> Plan = new() { ["bridge_p1"] = ("r", "r"), ["bridge_s1"] = ("l", "l"), ["bridge_p3"] = ("", "lr") };
    protected override void Built()
    {
        var (door, halls) = Plan.TryGetValue(Name, out var p) ? p : ("", ""); foreach (var s in new[] { "l", "r" })
        {
            bool d = door == s; Put($"side_{s}_door", d); Put($"side_{s}_glass", !d); Put($"side_{s}_glass_pane", !d); Put($"side_{s}_hall", halls.Contains(s)); StackLook.Solid(this, $"stop_{s}", !d); if (GetNodeOrNull<Light3D>($"omni_door_{s}") is { } l && !d) l.LightEnergy = 0;
            if (Part($"side_{s}_hall") is { } h) { Stacks.Air(h); StackLook.Far(h, true); }
        }
    }
    void Put(string part, bool on) { if (Part(part) is { } n) n.Visible = on; }
}
