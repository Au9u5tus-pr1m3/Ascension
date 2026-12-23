using Godot;

namespace Ascension;

/// <summary>
/// Loads a file once and keeps it for as long as the game runs (files of the prologue only until the film is over).
/// It saves loading things twice, but the real reason is safety. When C# lets go of a loaded scene, the clean-up runs on another
/// thread; if its meshes and materials are being handed out again at that moment, the two meet and the whole game closes without a word.
/// That happened about once in ten times on the way from the prologue into the ship. What is never let go of cannot be cleaned up.
/// </summary>
public static class Keep
{
    static readonly Dictionary<string, Resource> _all = new();
    // held by the engine as well as by C#, so the count never falls to one and the engine never has to change who owns what
    static readonly Godot.Collections.Array _ship = new(), _film = new();

    public static T? Load<T>(string path) where T : class
    {
        if (_all.TryGetValue(path, out var had) && GodotObject.IsInstanceValid(had)) return had as T;
        var was = Shot.Doing; Shot.Doing = "reading " + path; var got = GD.Load<Resource>(path); Shot.Doing = was; if (got is not { } r) return null;
        _all[path] = r; (path.Contains("/prologue/") ? _film : _ship).Add(r); return r as T;
    }

    /// <summary>The film is over: let its files go. Call Sweep after this, before anything else is loaded.</summary>
    public static void DropFilm() { foreach (var k in _all.Keys.Where(k => k.Contains("/prologue/")).ToList()) _all.Remove(k); _film.Clear(); Early.DropFilm(); }

    /// <summary>Wait, a few frames at most, until everything the last scene held has been cleaned away.</summary>
    public static async Task Sweep(Node n)
    {
        for (int k = 0; k < 2; k++)
        {
            Shot.Doing = "sweeping " + k; Broom.Done = false; Broom.Drop(); GC.Collect(); Shot.Doing = "waiting for the broom " + k; var t = Time.GetTicksMsec();
            do await n.ToSignal(n.GetTree(), SceneTree.SignalName.ProcessFrame); while (!Broom.Done && Time.GetTicksMsec() - t < 1500);
        }
    }
    sealed class Broom
    {
        public static volatile bool Done; ~Broom() => Done = true;
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] public static void Drop() => _ = new Broom();
    }
}
