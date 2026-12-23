using Godot;

namespace Ascension;

/// <summary>
/// Works a job with a pointer the way a person would: it looks, crosses the picture at hand speed, presses, drags and lets go,
/// with a little shake. Used to prove that each job can really be done by hand.
/// </summary>
public sealed class TestHands
{
    public enum Act { Move, Click, Drag, Hold, HoldAlt, Key }
    /// <summary>What a person would do next: go here and do this. For a drag, take hold at At and carry it to To.</summary>
    public readonly record struct Next(Act Act, Vector2 At, Vector2 To = default, string Key = "");
    public Vector2 At = new(960, 700); public bool Down, Alt, Pressed; float _t, _wait = 0.4f; readonly RandomNumberGenerator _r = new() { Seed = 11 }; Vector2 _shake; Act _last; Vector2 _was; public int Clicks;
    static float Speed => 1150;

    /// <summary>Move on by one frame. Returns true on the frame a button goes down.</summary>
    public void Step(float d, Next? n)
    {
        Pressed = false; _t += d; _shake = _shake.Lerp(new Vector2(_r.RandfRange(-3, 3), _r.RandfRange(-3, 3)), 1 - Mathf.Exp(-d * 6)); if (n is not { } w) { Down = Alt = false; return; }
        bool holds = w.Act is Act.Hold or Act.HoldAlt; if (w.Act != _last || holds && w.At.DistanceTo(_was) > 60) { _last = w.Act; Down = Alt = false; _wait = Mathf.Max(_wait, 0.18f); } _was = w.At;
        if (_wait > 0) { _wait -= d; if (w.Act != Act.Drag && w.Act != Act.Hold && w.Act != Act.HoldAlt) Down = Alt = false; return; }
        bool Go(Vector2 to, float speed) { var v = to + _shake - At; float s = Mathf.Min(speed, v.Length() * 9 + 40); At += v.LimitLength(s * d); return (to - At).Length() < 9; }
        switch (w.Act)
        {
            case Act.Move: Down = Alt = false; Go(w.At, Speed); break;
            case Act.Click: if (Go(w.At, Speed)) { Down = Pressed = true; Clicks++; _wait = 0.22f; } break;
            case Act.Drag: if (!Down) { if (Go(w.At, Speed)) { Down = Pressed = true; Clicks++; _wait = 0.12f; } } else Go(w.To, Speed * 0.42f); break;
            case Act.Hold: Alt = false; if (!Down) { if (Go(w.At, Speed)) { Down = Pressed = true; Clicks++; } } else Go(w.At, Speed); break;
            case Act.HoldAlt: Down = false; if (!Alt) { if (Go(w.At, Speed)) { Alt = true; Clicks++; } } else Go(w.At, Speed); break;
            case Act.Key: Down = Alt = false; if (Shot.I.GetTree() is { } tree) _ = Drive.Tap(Shot.I, w.Key); _wait = 0.45f; break;
        }
    }
    public void LetGo() { Down = Alt = false; _wait = 0.25f; }
}
