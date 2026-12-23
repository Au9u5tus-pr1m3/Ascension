using Godot;

namespace Ascension;

/// <summary>The glass bow. Holds the chair and hushes the ship's noise.</summary>
[Module("glass_bridge")]
public partial class GlassBridge : ArkModule
{
    public static GlassBridge? I { get; private set; }
    public Helm Helm { get; private set; } = null!;
    public UsePoint? Seat { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    protected override void Built()
    {
        Helm = new Helm(this); AddChild(Helm); AddChild(new BowMirror(this));
        foreach (var n in new[] { "zone_rail", "zone_posts", "mv_keel" }) if (Part(n) is MeshInstance3D thin) thin.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;     // too fine for their shadows to be missed
        Seat = AddUse("chair", "Take the chair", Helm.Sit, 2.4f); if (Seat != null) Seat.When = () => { Seat.Label = Helm.Offer; return !Helm.Active && Helm.Where != Helm.Spot.Moving; };
    }
    public override void SetNear(bool near, bool visible) { base.SetNear(near, visible); }
}

/// <summary>The short way to the bridge, with the lift up to the crown. The doors to the glass are moved by <see cref="Door"/>.</summary>
[Module("approach")]
public partial class Approach : ArkModule
{
    public static Approach? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    protected override void Built() => BuildLift();       // Lift.cs
}

/// <summary>The observatory above the approach, and the ear Noah turns to the gates.</summary>
[Module("crown")]
public partial class Crown : ArkModule
{
    public static Crown? I { get; private set; }
    public Node3D? Yoke, Ear; public UsePoint? Use; public ListenStation Station { get; private set; } = null!;
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    protected override void Built()
    {
        Yoke = Part("mv_yoke"); Ear = Part("mv_ear"); Station = new ListenStation(this); AddChild(Station);
        if (AddUse("lift", "Go down", () => Approach.I?.Ride(false), 1.5f) is { } down) down.When = () => Approach.I is { } a && a.Offer(down, false); BuildGate();
        Use = AddUse("ear", "Listen", Station.Begin, 1.6f); if (Use != null) Use.When = () => !Station.Active && Station.Allowed;
    }
}
