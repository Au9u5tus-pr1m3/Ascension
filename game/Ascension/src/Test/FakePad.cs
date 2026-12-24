using Godot;

namespace Ascension;

/// <summary>
/// A controller made of events, for the tests ("--pad 1"). What it sends is what a real one sends, and the game cannot tell the two apart. Like a real one it never quite comes to rest in the middle,
/// and it is number 3, because the one in his hands need not be the first that Windows counts either.
/// </summary>
public static class FakePad
{
    /// <summary>Its number. In a test no other controller counts, because the real one may be in his hands for something else.</summary>
    public const int Device = 3; static readonly Dictionary<JoyAxis, float> _ax = new(); static readonly HashSet<JoyButton> _down = new(); static readonly RandomNumberGenerator _r = new() { Seed = 5 };
    /// <summary>The scripts play with a controller.</summary>
    public static bool On => Shot.I.Arg("pad") != "";
    static void Axis(JoyAxis a, float v) { v = Mathf.Clamp(v, -1, 1); if (_ax.TryGetValue(a, out var w) && Mathf.Abs(w - v) < 0.004f) return; _ax[a] = v; Input.ParseInputEvent(new InputEventJoypadMotion { Axis = a, AxisValue = v, Device = Device }); }
    // at rest a stick stands a little beside the middle, and no thumb pushes quite straight
    static Vector2 Real(Vector2 v) => v.Length() < 0.02f ? new Vector2(0.05f, -0.04f) : v.Rotated(_r.RandfRange(-0.06f, 0.06f));
    public static void Left(Vector2 v) { v = Real(v); Axis(JoyAxis.LeftX, v.X); Axis(JoyAxis.LeftY, v.Y); }
    public static void Right(Vector2 v) { v = Real(v); Axis(JoyAxis.RightX, v.X); Axis(JoyAxis.RightY, v.Y); }
    public static void Triggers(float left, float right) { Axis(JoyAxis.TriggerLeft, left); Axis(JoyAxis.TriggerRight, right); }
    public static void Button(JoyButton b, bool on) { if (on ? !_down.Add(b) : !_down.Remove(b)) return; Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = on, Pressure = on ? 1 : 0, Device = Device }); }
    /// <summary>Real seconds; without a picture, where a frame is always a sixtieth of a second however fast they come, that many frames.</summary>
    public static async Task Pause(Node n, double s) { if (DisplayServer.GetName() != "headless") { await Drive.Wait(n, s); return; } for (int i = 0; i < Mathf.CeilToInt(s * 60); i++) await Drive.Frame(n); }
    public static async Task Tap(Node n, JoyButton b, double hold = 0.09) { Button(b, true); await Pause(n, hold); Button(b, false); await Pause(n, 0.08); }
    /// <summary>One quick push of the left stick and back.</summary>
    public static async Task Flick(Node n, Vector2 way) { Left(way.Normalized()); await Pause(n, 0.10); Left(Vector2.Zero); await Pause(n, 0.09); }
    public static void Rest() { Left(Vector2.Zero); Right(Vector2.Zero); Triggers(0, 0); foreach (var b in _down.ToArray()) Button(b, false); }

    /// <summary>Turn his head towards a direction with the right stick. How far off it still is, in radians.</summary>
    public static float Turn(float yaw, float pitch, float d)
    {
        var n = Noah.I; float a = Mathf.AngleDifference(n.Look.X, yaw), b = pitch - n.Look.Y, step = Mathf.Max(d, 0.012f); Right(new Vector2(Need(-a / (2.6f * step) * 0.55f), Need(-b / (1.9f * step) * 0.55f))); return Mathf.Abs(a) + Mathf.Abs(b);
    }
    /// <summary>The same towards a place.</summary>
    public static float LookAt(Vector3 at, float d) { var v = at - Noah.I.Eye.GlobalPosition; return Turn(Mathf.Atan2(-v.X, -v.Z), Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), d); }
    /// <summary>How far to push a stick for this share of its full speed: further than it seems near the middle, where it is fine.</summary>
    public static float Need(float share) { float s = Mathf.Min(1, Mathf.Abs(share)); if (s < 0.004f) return 0; float l = (-0.42f + Mathf.Sqrt(0.1764f + 2.32f * s)) / 1.16f; return Mathf.Sign(share) * (0.2f + 0.8f * Mathf.Min(1, l)); }
    static async Task<float> Frame(Node n) { await Drive.Frame(n); return n.IsInsideTree() ? (float)n.GetProcessDeltaTime() : throw new OperationCanceledException(); }
    /// <summary>Press one button and wait until something can have come of it.</summary>
    public static async Task Press(Node n, JoyButton b) { Button(b, true); await Pause(n, 0.07); await Frame(n); Button(b, false); await Pause(n, 0.05); await Frame(n); }
    /// <summary>Straight there with the left stick, his eyes on the way.</summary>
    public static async Task<bool> Go(Node n, Vector3 to, float near, double most = 9)
    {
        while (most > 0) { float d = await Frame(n); most -= d; var v = (to - Noah.I.GlobalPosition) with { Y = 0 }; if (v.Length() < near) { Rest(); return true; } Turn(Mathf.Atan2(-v.X, -v.Z), -0.06f, d); var rel = new Basis(Vector3.Up, -Noah.I.Look.X) * v.Normalized(); Left(new Vector2(rel.X, rel.Z) * Mathf.Clamp(v.Length(), 0.45f, 1)); } Rest(); return false;
    }
    /// <summary>Look at something he can use and press A. False when it does not come under his eyes or A does nothing.</summary>
    public static async Task<bool> Use(Node n, UsePoint u, double most = 8)
    {
        for (int i = 0; i < 5; i++) { while (Noah.I.Aimed != u) { float d = await Frame(n); if ((most -= d) < 0) { Rest(); return false; } LookAt(u.Hand?.Origin ?? u.GlobalPosition + new Vector3(0, 1.2f, 0), d); } Rest(); int was = Noah.I.Uses; await Press(n, JoyButton.A); if (Noah.I.Uses > was) return true; } return false;
    }

    /// <summary>Step to a thing on a table, a bench or a card with the left stick, as somebody does who sees where it is, and press A. Empty when it went well, else what was wrong.</summary>
    public static async Task<string> Pick(Node n, Instrument s, string id, double hold = 0.09, bool press = true)
    {
        for (int i = 0; i < 30; i++) { if (s.Focus == id) { if (press) await Tap(n, JoyButton.A, hold); await Pause(n, 0.12); return ""; } if (!s.Offers(id)) return $"{id} is not there, only {string.Join(' ', s.Offered)}"; if (!s.Ways().TryGetValue(id, out var way) || way == Vector2.Zero) { await Pause(n, 0.1); if (i > 3) return $"no way to {id} from {s.Focus}"; continue; } await Flick(n, way); await Pause(n, 0.05); } return $"after 30 pushes on {s.Focus} and not on {id}";
    }

    /// <summary>The button an action has on a controller, as the game itself has bound it. None is a fault: then he cannot do it with one.</summary>
    public static JoyButton? Of(string action) => InputMap.ActionGetEvents(action).OfType<InputEventJoypadButton>().FirstOrDefault()?.ButtonIndex;
    public static async Task Tap(Node n, string action, double hold = 0.09)
    {
        Vector2? way = action switch { "fwd" => Vector2.Up, "back" => Vector2.Down, "left" => Vector2.Left, "right" => Vector2.Right, _ => null }; if (way is { } w) { await Flick(n, w); return; } if (Of(action) is not { } b) { Drive.Log($"PROBLEM: '{action}' has no button on a controller"); return; } await Tap(n, b, hold);
    }
}

/// <summary>Works a job with the made-up controller at the speed of a person: it flicks, waits to see what happened, presses, holds and pushes.</summary>
public sealed class PadJob
{
    /// <summary>What to do next. Flick: step that way once. Tap: press A and let go. Else the stick, A and X as they are to be held.</summary>
    public readonly record struct Next(Vector2 Flick = default, bool Tap = false, Vector2 Stick = default, bool A = false, bool X = false);
    float _busy, _t; Vector2 _stick; bool _out, _tapped; public int Flicks, Presses;
    public void Step(float d, Next n)
    {
        _t += d; if (_busy > 0) { _busy -= d; if (_busy > 0) return; if (_out) { _out = false; _stick = Vector2.Zero; FakePad.Left(Vector2.Zero); _busy = 0.13f; return; } if (_tapped) { _tapped = false; FakePad.Button(JoyButton.A, false); _busy = 0.28f; return; } }
        if (n.Flick != Vector2.Zero || n.Tap) { FakePad.Button(JoyButton.X, false); if (_held) { _held = false; FakePad.Button(JoyButton.A, false); _busy = 0.12f; return; } }
        if (n.Flick != Vector2.Zero) { Flicks++; _out = true; _busy = 0.11f; FakePad.Left(n.Flick.Normalized() * 0.95f); return; }
        if (n.Tap) { Presses++; _tapped = true; _busy = 0.10f; FakePad.Left(Vector2.Zero); FakePad.Button(JoyButton.A, true); return; }
        if (n.A && !_held) Presses++; _held = n.A; FakePad.Button(JoyButton.A, n.A); FakePad.Button(JoyButton.X, n.X); _stick = _stick.Lerp(n.Stick.LimitLength(1), 1 - Mathf.Exp(-d * 11)); FakePad.Left(_stick.Length() < 0.05f ? Vector2.Zero : _stick);
    }
    bool _held;
}
