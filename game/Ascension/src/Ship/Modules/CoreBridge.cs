using Godot;

namespace Ascension;

/// <summary>
/// The open bridge across the Stacks, amidships. It serves both sides of the ship: the rail towards the bow has a gap for the walk,
/// the other is closed. Seen from far away its lamps are off and the light baked into it takes over.
/// </summary>
[Module("core_bridge")]
public partial class CoreBridge : ArkModule
{
    protected override void Built()
    {
        Stacks.Air(Model); StackLook.Far(Model, false); string open = Name == "core_s2" ? "r" : "l"; foreach (var s in new[] { "l", "r" }) { bool o = s == open; if (Part($"mv_side_{s}_open") is { } a) a.Visible = o; if (Part($"mv_side_{s}_shut") is { } b) b.Visible = !o; StackLook.Solid(this, $"stop_{s}", !o); }
    }
    public override void SetNear(bool near, bool visible) { base.SetNear(near, visible); StackLook.Far(Model, !near); }
}

/// <summary>What the stops in the hollows share.</summary>
static class StackLook
{
    /// <summary>Most lamps here only glow, and their light is baked into the model. Turn it up when the few real lamps are off.</summary>
    public static void Far(Node? n, bool far) { if (n is MeshInstance3D m) m.SetInstanceShaderParameter(Nm.Of("far_lamps"), far ? 1.15f : 0.62f); if (n != null) foreach (var c in n.GetChildren()) Far(c, far); }
    /// <summary>Switch the colliders of one named body on or off.</summary>
    public static void Solid(Node n, string name, bool on, uint layer = 1) { foreach (var c in n.GetChildren()) { if (c is StaticBody3D b && (b.Name.ToString().StartsWith(name) || n.Name.ToString().StartsWith(name))) b.CollisionLayer = on ? layer : 0u; Solid(c, name, on, layer); } }
}
