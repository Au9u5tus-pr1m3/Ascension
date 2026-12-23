using Godot;

namespace Ascension;

public partial class Sfx
{
    sealed class Room { public AudioStreamPlayer P = null!; public string Cue = ""; public float K; }
    readonly List<Room> _air = new(); string _airNow = ""; float _airLean; const float AirTime = 1.6f;
    /// <summary>1 lets the air fall back by six decibels, behind something he bends over.</summary>
    public float AirLean;

    /// <summary>
    /// The air of the place he is in; an empty name for none. One gives way to the next while he walks through the door, crossed by power, so that it never sinks in between.
    /// (Crossed in decibels it left a hole of a second in every such doorway, as if the ship had been switched off.) Turning back in the doorway turns the crossing back too.
    /// </summary>
    public void Air(string cue, string bus = "Ship")
    {
        if (_airNow == cue) return; _airNow = cue; if (cue == "" || _air.Exists(a => a.Cue == cue)) return; if (Bed(cue, -80, bus) is { } p) _air.Add(new Room { P = p, Cue = cue });
    }

    /// <summary>
    /// The ship is left behind, for the title or for a new beginning: whatever still goes on for it fades out, the engines, the gate, a torch, a job half done. They hang under this node and not under the ship,
    /// so nobody else would ever stop them. The music goes its own way, and the beat in the dark between two scenes belongs to the Director.
    /// </summary>
    public void LeaveShip()
    {
        Air(""); AirLean = 0; Mix.LetGo(); foreach (var c in GetChildren()) if (c is AudioStreamPlayer p && p != _musicA && p != _musicB && !p.IsQueuedForDeletion() && (p.Bus != "Ui" || _goes.Contains(p)) && !_air.Exists(a => a.P == p)) Fade(p, 1.2f);
    }
    readonly HashSet<AudioStreamPlayer> _goes = new();

    // while somebody speaks, the engines and the music make room, and come back slowly
    float _speech; void MakeRoom(float d) { float to = Say.I is { Speaking: true } ? 1 : 0; if (to == _speech) return; _speech = Mathf.MoveToward(_speech, to, d / (to > _speech ? 0.25f : 1.4f)); Mix.Down("Ship", "a voice", -6 * _speech); Mix.Down("Music", "a voice", -5 * _speech); }

    void Breathe(float d)
    {
        MakeRoom(d);
        if (GetTree().Paused) return; _airLean = Mathf.MoveToward(_airLean, AirLean, d * 0.7f);
        for (int i = _air.Count - 1; i >= 0; i--)
        {
            var a = _air[i]; bool here = a.Cue == _airNow; a.K = Mathf.MoveToward(a.K, here ? 1 : 0, d / AirTime); if (!here && a.K <= 0) { a.P.QueueFree(); _air.RemoveAt(i); continue; }
            float db = Mathf.LinearToDb(Mathf.Max(0.0001f, Mathf.Sin(a.K * Mathf.Pi / 2))) - 6 * _airLean; if (Mathf.Abs(db - a.P.VolumeDb) > 0.02f) a.P.VolumeDb = db;
        }
    }
}
