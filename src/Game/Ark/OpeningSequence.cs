using System;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>Placeholder; replaced by the wake-up cutscene and fleet naming.</summary>
public partial class OpeningSequence : Control
{
    public event Action? Finished;

    public override void _Ready() => CallDeferred(nameof(Done));

    private void Done() => Finished?.Invoke();
}
