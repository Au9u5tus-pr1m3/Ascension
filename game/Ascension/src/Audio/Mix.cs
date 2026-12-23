using Godot;

namespace Ascension;

/// <summary>
/// How loud each bus is. Three things decide it and none of them may overwrite another: the game's own balance (audio_buses.tres), what the player asks for in the settings,
/// and whatever holds a bus down for a while (his room, the ground, the radio). Nothing else in the game sets a bus volume.
/// </summary>
public static class Mix
{
    sealed class Bus { public int At; public float Own, User; public bool Mute; public readonly Dictionary<string, float> Down = new(); }
    static readonly Dictionary<string, Bus> All = new();
    static Bus? Of(string bus) { if (All.TryGetValue(bus, out var b)) return b; int i = AudioServer.GetBusIndex(bus); return i < 0 ? null : All[bus] = new Bus { At = i, Own = AudioServer.GetBusVolumeDb(i) }; }
    static void Set(Bus b) { float db = b.Own + b.User; foreach (var v in b.Down.Values) db += v; AudioServer.SetBusVolumeDb(b.At, Mathf.Max(db, -80)); AudioServer.SetBusMute(b.At, b.Mute); }
    /// <summary>What the player has asked for, 0 to 1.</summary>
    public static void User(string bus, float share) { if (Of(bus) is not { } b) return; b.User = Mathf.LinearToDb(Mathf.Max(0.0001f, share)); b.Mute = share < 0.01f; Set(b); }
    /// <summary>Hold a bus down by this many decibels (a number below 0) for a reason. 0 lets go of it.</summary>
    public static void Down(string bus, string why, float db) { if (Of(bus) is not { } b) return; if (db > -0.01f) { if (!b.Down.Remove(why)) return; } else { if (b.Down.TryGetValue(why, out var had) && Mathf.Abs(had - db) < 0.05f) return; b.Down[why] = db; } Set(b); }
    /// <summary>Nobody holds anything down any more: the ship is left behind, perhaps while he stood on the ground or sat by his radio.</summary>
    public static void LetGo() { foreach (var b in All.Values) { b.Down.Clear(); Set(b); } }
    public static float Now(string bus) => Of(bus) is { } b ? AudioServer.GetBusVolumeDb(b.At) : 0;
}
