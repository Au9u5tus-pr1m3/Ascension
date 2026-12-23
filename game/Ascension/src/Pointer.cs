using Godot;

namespace Ascension;

/// <summary>
/// Who holds the mouse. The whole game asks here and never the engine. While a test runs the pointer is left alone and only remembered: the tests run on Praj's own PC,
/// and holding the mouse would pull it out of his hand in the middle of whatever he is doing.
/// </summary>
public static class Pointer
{
    static Input.MouseModeEnum _want = Input.MouseModeEnum.Visible;
    /// <summary>A test is running: say what the game would do, and do not touch the real pointer.</summary>
    public static bool Loose;
    public static Input.MouseModeEnum Mode { get => Loose ? _want : Input.MouseMode; set { _want = value; if (!Loose) Input.MouseMode = value; } }
}
