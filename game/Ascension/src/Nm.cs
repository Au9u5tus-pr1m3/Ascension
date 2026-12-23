using Godot;

namespace Ascension;

/// <summary>
/// Names the engine knows things by. Handing it a plain text makes two small objects that have to be cleaned up one by one; a few hundred a frame, and the
/// collector stops the game for a fiftieth of a second every few seconds. A name is made once here and used for ever.
/// </summary>
public static class Nm
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, StringName> _made = new();
    public static StringName Of(string name) => _made.TryGetValue(name, out var n) ? n : _made.GetOrAdd(name, static s => new StringName(s));
}
