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
    static ShaderMaterial? _satin;
    protected override void Built()
    {
        // polished as on the bridge, but satin: here they are close to him and to his own lamp, which must not burn a hole in the picture
        if (Model != null) PortSide.Reskin(Model, n => n == "chrome" ? _satin ??= PortSide.Shade("bow_chrome", ("rough", 0.30f), ("studio", 0.40f), ("base", new Color(0.40f, 0.41f, 0.44f))) : null);
        var (door, halls) = Plan.TryGetValue(Name, out var p) ? p : ("", ""); foreach (var s in new[] { "l", "r" })
        {
            bool d = door == s; Put($"mv_side_{s}_door", d); Put($"mv_side_{s}_glass", !d); Put($"mv_side_{s}_glass_pane", !d); Put($"mv_side_{s}_hall", halls.Contains(s)); StackLook.Solid(this, $"stop_{s}", !d); if (GetNodeOrNull<Light3D>($"omni_door_{s}") is { } l && !d) l.LightEnergy = 0;
            if (Part($"mv_side_{s}_hall") is { } h) { Stacks.Air(h); StackLook.Far(h, true); }
        }
    }
    void Put(string part, bool on) { if (Part(part) is { } n) n.Visible = on; }
}
