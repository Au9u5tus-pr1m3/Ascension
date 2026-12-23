using Godot;

namespace Ascension;

public partial class Sfx
{
    /// <summary>
    /// A sound that goes on for as long as something moves. Whoever owns it says every frame how loud it should be, 0 to 1, and how high; it follows softly.
    /// Each time it begins somewhere in the middle, so that no beginning is ever recognised. It stops when there is nothing to hear, and it falls silent
    /// by itself when nobody leads it any more: a stop that is out of sight no longer thinks.
    /// </summary>
    public sealed class Lead
    {
        internal string Cue = "", Place = ""; internal Node3D Where = null!; internal AudioStreamPlayer3D? P; internal float Db, Range, Rise, Fall, Want, Level, Pitch = 1, PitchWant = 1, Told, DbSet, PitchSet;
        /// <summary>How loud, 0 to 1 (half is 6 dB less), and how high.</summary>
        public void Set(float level, float pitch = 1) { Want = Mathf.Clamp(level, 0, 1); PitchWant = pitch; Told = 0; }
        /// <summary>How loud it is now.</summary>
        public float Now => Level;
    }
    readonly List<Lead> _leads = new();
    /// <summary>A loop at a place that is led by hand: see <see cref="Lead"/>. rise and fall say how quickly it follows (7 is a sixth of a second). room: the stop it is in, for a thing that hangs under no stop.</summary>
    public Lead Led(string cue, Node3D where, float db = 0, float range = 14, float rise = 7, float fall = 5, string? room = null) { var l = new Lead { Cue = cue, Where = where, Db = db, Range = range, Rise = rise, Fall = fall, Place = room ?? Hearing.Place(where) }; _leads.Add(l); return l; }

    void Follow(float d)
    {
        bool still = GetTree().Paused;
        for (int i = _leads.Count - 1; i >= 0; i--)
        {
            var l = _leads[i]; if (!IsInstanceValid(l.Where) || l.Where.IsQueuedForDeletion()) { _leads.RemoveAt(i); continue; } l.Told += d;
            float want = still || l.Told > 0.35f || !l.Where.IsInsideTree() ? 0 : l.Want * Hearing.Of(l.Place, l.Where.GlobalPosition); l.Level = Mathf.Lerp(l.Level, want, 1 - Mathf.Exp(-d * (want > l.Level ? l.Rise : l.Fall))); l.Pitch = Mathf.Lerp(l.Pitch, l.PitchWant, 1 - Mathf.Exp(-d * 6));
            if (l.Level < 0.003f && want < 0.003f) { l.Level = 0; if (l.P != null && IsInstanceValid(l.P) && l.P.Playing) l.P.Stop(); continue; }
            if (!l.Where.IsInsideTree()) continue;
            if (l.P == null || !IsInstanceValid(l.P)) { if (Find(l.Cue) is not { } f) { _leads.RemoveAt(i); continue; } l.P = Make3D(Round(f), l.Db, l.Pitch, l.Range); l.P.VolumeDb = l.DbSet = -80; l.PitchSet = l.Pitch; l.Where.AddChild(l.P); }
            if (!l.P.Playing) { l.P.Play((float)(_r.NextDouble() * Math.Max(0.01, l.P.Stream.GetLength() - 0.5))); Told?.Invoke(l.Cue, l.Db, "led, begins"); }
            // small steps only: every change of these makes the engine throw something away (see the handover)
            float db = l.Db + Mathf.LinearToDb(Mathf.Max(l.Level, 0.0001f)); if (Mathf.Abs(db - l.DbSet) > 0.2f) l.P.VolumeDb = l.DbSet = db; if (Mathf.Abs(l.Pitch - l.PitchSet) > 0.003f) l.P.PitchScale = l.PitchSet = l.Pitch;
        }
    }
}
