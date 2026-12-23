using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Puts the six hands-on jobs at their stops and opens them when they are wanted.</summary>
public partial class Jobs : Node3D
{
    public static Jobs? I { get; private set; }
    public readonly Dictionary<Job, JobStation> All = new();
    public override void _EnterTree() => I = this; public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready() { }
}

/// <summary>A job done with the hands. Holds the clock while it runs and reports how well it went.</summary>
public abstract partial class JobStation : Station
{
    public abstract Job Kind { get; }
}
