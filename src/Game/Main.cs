using Godot;

namespace Ascension.Game;

/// <summary>Entry point. Builds the whole game tree in code.</summary>
public partial class Main : Node
{
    public override void _Ready()
    {
        GD.Print("Ascension booting");
    }
}
