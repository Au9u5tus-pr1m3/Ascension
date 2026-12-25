using Godot;

namespace Ascension;

/// <summary>
/// The drawn part of the film: the two at the window, the broadcast, the shadow theatre. Three finished pieces of picture without sound (how they are made: docs/build/FILM.md).
/// The mix stays the clock. A piece runs a little faster or slower to keep step with it, and jumps only when the film itself was moved to another place.
/// </summary>
internal sealed partial class ProReel : Node
{
    /// <summary>In and Out: where the piece belongs in the film. First: the film's time at its first picture (pictures sit on whole twenty-fourths).</summary>
    internal sealed record Piece(double In, double Out, double First, string File);
    public static readonly Piece[] Pieces = { new(12.8, 35.2, 308 / 24.0, "window.ogv"), new(35.2, 73.1, 845 / 24.0, "broadcast.ogv"), new(73.1, 120.4, 1755 / 24.0, "shadows.ogv") };
    public static bool Has(double t) => t >= Pieces[0].In && t < Pieces[^1].Out;
    readonly VideoStreamPlayer?[] _p = new VideoStreamPlayer?[3]; int _on = -1; public int Jumps { get; private set; } public double Off { get; private set; }

    /// <summary>In the project, or in a folder "film" beside a finished game.</summary>
    static string Find(string file) { var p = "res://assets/video/prologue/" + file; if (Godot.FileAccess.FileExists(p)) return p; p = OS.GetExecutablePath().GetBaseDir() + "/film/" + file; return Godot.FileAccess.FileExists(p) ? p : ""; }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        for (int i = 0; i < Pieces.Length; i++)
        {
            var f = Find(Pieces[i].File); if (f == "") { GD.PushWarning($"[prologue] the film piece {Pieces[i].File} is missing"); continue; }
            var v = _p[i] = new VideoStreamPlayer { Stream = new VideoStreamTheora { File = f }, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; AddChild(v);
        }
    }

    /// <summary>The picture for this moment. hold: the film stands still. exact: a review picture, so the very frame.</summary>
    public Texture2D? At(double t, bool hold, bool exact)
    {
        int i = Array.FindIndex(Pieces, q => t >= q.In && t < q.Out);
        if (i != _on) { if (_on >= 0) _p[_on]?.Stop(); _on = i; }
        if (i < 0 || _p[i] is not { } v) return null;
        double want = Math.Max(0, t - Pieces[i].First), end = Pieces[i].Out - Pieces[i].First - 0.05; if (!v.IsPlaying()) { if (want >= end) return v.GetVideoTexture(); v.Play(); if (want > 0.06) v.StreamPosition = want; }
        double e = Off = want - v.StreamPosition; if (Math.Abs(e) > (exact ? 0.02 : 0.14)) { v.StreamPosition = want; e = 0; Jumps++; }
        v.Paused = hold; v.SpeedScale = (float)Math.Clamp(1 + e * 2.5, 0.75, 1.3); return v.GetVideoTexture();
    }
    public void Halt() { if (_on >= 0) _p[_on]?.Stop(); _on = -1; }
}
