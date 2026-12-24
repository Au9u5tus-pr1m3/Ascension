using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// "--scene scenes/ark.tscn --stage Cruise --clumsy 120 --seed 1": somebody who presses whatever he finds, for two minutes of game time, and then wants to walk on. With "--pad 1" he has a controller in his hands.
/// Says where the game no longer lets him, what he pressed last, and where he fell. In a menu he only moves about and leaves it again, or he would quit the game.
/// </summary>
public partial class Clumsy : Node
{
    static readonly (Key K, int Often)[] Keys = { (Key.E, 9), (Key.Space, 4), (Key.Q, 3), (Key.C, 4), (Key.V, 3), (Key.Tab, 3), (Key.M, 1), (Key.Escape, 3), (Key.F, 1), (Key.G, 1), (Key.P, 1), (Key.R, 1), (Key.X, 1), (Key.Z, 1), (Key.Enter, 1), (Key.Key1, 1), (Key.Key2, 1), (Key.Key3, 1) };
    static readonly Key[] Ways = { Key.W, Key.W, Key.W, Key.S, Key.A, Key.D };
    readonly Queue<string> _did = new(); readonly HashSet<Key> _down = new(); Random _r = new(1); double _t; Vector2 _ptr = new(960, 540);
    static Noah N => Noah.I; static bool InMenu(SceneTree t) => t.Paused;

    void Did(string s) { _did.Enqueue($"{_t:0.0} {s}"); while (_did.Count > 22) _did.Dequeue(); }
    // the same on a controller: every button of it has a key here, and the keys that walk are the left stick
    static readonly Dictionary<Key, JoyButton> OnPad = new()
    {
        [Key.E] = JoyButton.A, [Key.Space] = JoyButton.A, [Key.Enter] = JoyButton.A, [Key.Q] = JoyButton.B, [Key.Key1] = JoyButton.B, [Key.R] = JoyButton.X, [Key.V] = JoyButton.Y, [Key.C] = JoyButton.RightStick, [Key.Key3] = JoyButton.LeftStick, [Key.Shift] = JoyButton.LeftStick,
        [Key.Tab] = JoyButton.Back, [Key.M] = JoyButton.Touchpad, [Key.Escape] = JoyButton.Start, [Key.X] = JoyButton.RightShoulder, [Key.Z] = JoyButton.LeftShoulder, [Key.F] = JoyButton.DpadUp, [Key.G] = JoyButton.DpadDown, [Key.P] = JoyButton.DpadLeft, [Key.Key2] = JoyButton.DpadRight,
    };
    static readonly bool _pad = FakePad.On; static void Still() { if (_pad) FakePad.Right(Vector2.Zero); }
    bool Thumbs(Key k, bool down) { if (!_pad) return false; if (k is Key.W or Key.S or Key.A or Key.D) FakePad.Left(!down ? Vector2.Zero : k switch { Key.W => Vector2.Up, Key.S => Vector2.Down, Key.A => Vector2.Left, _ => Vector2.Right }); else FakePad.Button(OnPad[k], down); return true; }
    void Press(Key k, bool down) { if (down) _down.Add(k); else _down.Remove(k); if (Thumbs(k, down)) return; Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = down }); }
    void Click(MouseButton b, bool down) { if (_pad) FakePad.Triggers(down && b == MouseButton.Right ? 1 : 0, down && b == MouseButton.Left ? 1 : 0); else Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = b, Pressed = down, Position = _ptr, GlobalPosition = _ptr, ButtonMask = down ? (b == MouseButton.Left ? MouseButtonMask.Left : MouseButtonMask.Right) : 0 }); }
    void Turn(Vector2 by) { if (_pad) { FakePad.Right((by / 28).LimitLength(1)); return; } _ptr = (_ptr + by).Clamp(new Vector2(20, 20), new Vector2(1900, 1060)); Input.ParseInputEvent(new InputEventMouseMotion { Relative = by, ScreenRelative = by, Position = _ptr, GlobalPosition = _ptr }); if (_blind && N is { HasControl: true, CanLook: true }) N.Look = new Vector2(N.Look.X - by.X * 0.0022f, Mathf.Clamp(N.Look.Y - by.Y * 0.0022f, -1.4f, 1.4f)); }
    /// <summary>Without a window there is no mouse to hold, so his head is turned by hand.</summary>
    static readonly bool _blind = DisplayServer.GetName() == "headless";
    async Task Wait(double s) { double t = 0; while (t < s) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); double d = GetProcessDeltaTime(); t += d; _t += d; } }
    async Task Tap(Key k, double hold = 0.07) { Press(k, true); await Wait(hold); Press(k, false); await Wait(0.05); }
    Key Any() { int all = Keys.Sum(k => k.Often), at = _r.Next(all); foreach (var (k, n) in Keys) if ((at -= n) < 0) return k; return Key.E; }
    string Where => $"stage {Game.I.Stage}, in {Ark.I?.Here}, at {N?.GlobalPosition}, busy with {typeof(Noah).GetField("_station", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(N)?.GetType().Name ?? "nothing"}, walks {N?.HasControl}, choosing {Choose.IsOpen}, map {ShipMap.I is { Shown: true }}, outside {Outside.I is { On: true }}, asleep {Sleeper.I is { Asleep: true }}";

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; double secs = Shot.F(Shot.I.Arg("clumsy")); int seed = (int)Shot.F(Shot.I.Arg("seed", "1")); _r = new Random(seed); int bad = 0;
        while (Ark.I is not { Here: not "" } || Director.I.Busy) await Wait(0.2); await Wait(3); if (!_blind) Pointer.Mode = Input.MouseModeEnum.Captured; Shot.I.Log($"[clumsy {seed}] begins: {Where}"); var stages = new List<Stage> { Game.I.Stage }; double next = 20, hop = Shot.I.Arg("hop") == "0" ? 1e9 : 12;
        while (_t < secs)
        {
            if (Game.I.Stage != stages[^1]) stages.Add(Game.I.Stage); if (_t > next) { next += 30; if (Below()) { bad++; Shot.I.Log($"PROBLEM: he is outside the ship. {Where}. Last: {string.Join(", ", _did)}"); break; } }
            if (InMenu(GetTree())) { Did("in the menu"); await Tap(_r.Next(2) == 0 ? Key.S : Key.W); if (_r.Next(3) == 0) { await Tap(Key.Escape); await Wait(0.3); } continue; }
            if (_t > hop && N.HasControl && !Director.I.Busy && !Choose.IsOpen && ShipMap.I is not { Shown: true } && Outside.I is not { On: true }) { hop = _t + 14 + _r.NextDouble() * 16; await Hop(); continue; }
            int what = _r.Next(100);
            if (what < 45)
            {
                var k = Ways[_r.Next(Ways.Length)]; bool fast = _r.Next(3) == 0; double hold = 0.3 + _r.NextDouble() * 2.2; Did($"{k}{(fast ? " fast" : "")} {hold:0.0}s"); if (fast) Press(Key.Shift, true); Press(k, true); float yaw = (float)(_r.NextDouble() - 0.5) * 60, pitch = (float)(_r.NextDouble() - 0.5) * 14;
                double t0 = _t; while (_t - t0 < hold) { Turn(new Vector2(yaw, pitch)); if (_r.Next(40) == 0) { yaw = (float)(_r.NextDouble() - 0.5) * 60; pitch = (float)(_r.NextDouble() - 0.5) * 14; } await Wait(0.001); } Still(); Press(k, false); if (fast) Press(Key.Shift, false);
            }
            else if (what < 85) { var k = Any(); double hold = _r.Next(5) == 0 ? 0.6 + _r.NextDouble() * 1.6 : 0.03 + _r.NextDouble() * 0.2; Did($"{k} {hold:0.00}s"); await Tap(k, hold); }
            else { var b = _r.Next(4) == 0 ? MouseButton.Right : MouseButton.Left; double hold = 0.05 + _r.NextDouble() * 1.5; Did($"mouse {b} {hold:0.0}s"); Click(b, true); double t0 = _t; float x = (float)(_r.NextDouble() - 0.5) * 40, y = (float)(_r.NextDouble() - 0.5) * 30; while (_t - t0 < hold) { Turn(new Vector2(x, y)); await Wait(0.001); } Still(); Click(b, false); }
            await Wait(0.04 + _r.NextDouble() * 0.5);
        }
        foreach (var k in _down.ToArray()) Press(k, false); if (_pad) FakePad.Rest();
        // now he has had enough and wants to walk on: leave whatever this is, the way the game says it can be left
        double from = _t; int go = 0; var ask = _pad ? new[] { Key.Q, Key.Space, Key.Q, Key.E, Key.Escape } : new[] { Key.E, Key.Space, Key.Q, Key.E, Key.Escape }; while (_t - from < 240)
        {
            if (InMenu(GetTree())) { await Tap(Key.Escape); await Wait(0.5); continue; } if (ShipMap.I is { Shown: true }) { await Tap(Key.Tab); await Wait(0.5); continue; } if (Outside.I is { On: true }) { await Tap(Key.V); await Wait(0.8); continue; }
            if (N.HasControl && !Director.I.Busy) { if (++go > 3) break; await Wait(0.3); continue; } go = 0; await Tap(ask[(int)((_t - from) / 1.6) % ask.Length]); await Wait(1.5);
        }
        if (!_blind && N.HasControl && Pointer.Mode != Input.MouseModeEnum.Captured) { bad++; Shot.I.Log($"PROBLEM: he walks, but the mouse is loose ({Pointer.Mode}), so he cannot look about. {Where}. Last: {string.Join(", ", _did)}"); }
        double took = _t - from; float best = 0; if (N.HasControl) { for (int i = 0; i < 8 && best < 0.7f; i++) { var a = N.GlobalPosition; var k = Ways[2 + i % 4]; Press(k, true); await Wait(1.1); Press(k, false); best = Mathf.Max(best, a.DistanceTo(N.GlobalPosition)); for (int q = 0; q < 12; q++) { Turn(new Vector2(70, 0)); await Wait(0.01); } Still(); await Wait(0.2); } }
        if (!N.HasControl || best < 0.7f) { bad++; Press(Key.W, true); await Wait(0.3); var held = string.Join(" ", new[] { "fwd", "back", "left", "right", "hurry", "use" }.Where(a => Input.IsActionPressed(a))); var v = N.Velocity; var hits = string.Join("; ", Enumerable.Range(0, N.GetSlideCollisionCount()).Select(i => { var c = N.GetSlideCollision(i); var o = c.GetCollider() as Node; return $"{o?.GetPath()} n {c.GetNormal():0.0} deep {c.GetDepth():0.000}"; })); Press(Key.W, false); Shot.I.Log($"PROBLEM: he cannot walk on (tried {took:0} s, moved {best:0.0} m; with W down the game sees '{held}', speed {v}, may move {N.CanMove}, stopped {GetTree().Paused}, time {Engine.TimeScale}, runs {N.CanProcess()}, steps {N.IsPhysicsProcessing()}, driven {N.Drive}, against [{hits}]). {Where}. Last: {string.Join(", ", _did)}"); } if (Below()) { bad++; Shot.I.Log($"PROBLEM: he is outside the ship. {Where}"); }
        Shot.I.Log($"[clumsy {seed}] DONE after {_t:0} s, {_uses} things used: {(bad == 0 ? "all well" : bad + " problems")}, free again after {took:0} s, stages {string.Join(" ", stages)}. {Where}"); Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
    /// <summary>Puts him in front of something in the ship that offers itself now, and has him use it. What he does there is up to chance again.</summary>
    async Task Hop()
    {
        var all = UsePoint.All.Where(u => IsInstanceValid(u) && u.Available && u.IsVisibleInTree()).ToList(); var ark = Ark.I!; var any = UsePoint.All.Where(u => IsInstanceValid(u) && u.Enabled && (u.When?.Invoke() ?? true) && ark.Places.Values.Any(m => m.IsAncestorOf(u))).ToList(); if (any.Count == 0) return;
        var p = any[_r.Next(any.Count)]; var at = p.GlobalPosition; var place = ark.Places.FirstOrDefault(m => m.Value.IsAncestorOf(p)).Key; Did($"HOP to {place} \"{p.Label}\""); float yaw = Mathf.RadToDeg(p.GlobalBasis.GetEuler().Y); var stand = p.Hand == null ? at + p.GlobalBasis.Z * 0.7f : at;
        N.Place(stand with { Y = at.Y + 0.02f }, yaw); await Wait(1.2); double t = 0; while (N.Aimed != p && t < 1.5) { var v = (p.Hand?.Origin ?? at + new Vector3(0, 1.2f, 0)) - N.Eye.GlobalPosition; N.Look = new Vector2(Mathf.Atan2(-v.X, -v.Z), Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length())); await Wait(0.02); t += 0.02; } if (N.Aimed == p) { _uses++; await Tap(Key.E); await Wait(_r.NextDouble() * 3); }
    }
    int _uses;
    static bool Below() => N == null || !N.GlobalPosition.IsFinite() || N.HasControl && N.GlobalPosition.Y is < -14 or > 24;
}
