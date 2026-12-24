using System.Text;
using Godot;

namespace Ascension;

/// <summary>
/// Which of the two he has in his hands, a controller or mouse and keys, what its buttons are called, where its sticks are pushed and what it shakes.
/// Every word on the screen that names a key asks here, so that it always names the thing he is holding.
/// </summary>
public partial class Pads : Node
{
    static Pads? _i; static bool _on; static int _device; static Make _make; enum Make { Xbox, Sony, Nintendo }
    /// <summary>The last thing he touched was a controller.</summary>
    public static bool On => _on;
    /// <summary>He changed from one to the other.</summary>
    public static event Action? Changed;
    float _moved; readonly Flicker _any = new(), _one = new();
    /// <summary>Over the line it counts as a flick. It has to come back before the next one, or go clearly another way, or stay over for a while: then it goes on by itself.</summary>
    sealed class Flicker
    {
        Vector2 _held; float _wait;
        public Vector2 Go(Vector2 v, float d)
        {
            float l = v.Length(); if (l < 0.35f) { _held = Vector2.Zero; _wait = 0; return Vector2.Zero; } if (l < 0.55f) return Vector2.Zero;
            if (_held == Vector2.Zero || _held.Dot(v / l) < 0.55f) { _wait = 0.42f; return _held = v / l; } if ((_wait -= d) > 0) return Vector2.Zero; _wait = 0.16f; return _held = v / l;
        }
        public void Clear() => _held = Vector2.Zero;
    }

    public override void _EnterTree()
    {
        _i = this; Name = "Pads"; ProcessMode = ProcessModeEnum.Always; ProcessPriority = -1000;
        Input.IgnoreJoypadOnUnfocusedApplication = true;      // while he is in another window, the controller belongs to that one
    }
    public override void _Input(InputEvent e)
    {
        // in a test his own controller does nothing here; it only says that he is at the PC with it, and wants its graphics card for himself
        if (Pointer.Loose && e is InputEventJoypadButton or InputEventJoypadMotion && e.Device != FakePad.Device) { if (e is InputEventJoypadButton { Pressed: true } || e is InputEventJoypadMotion j && Mathf.Abs(j.AxisValue) > 0.6f) Shot.I.HisPad(); return; }
        ulong now = Time.GetTicksMsec(); switch (e)
        {
            case InputEventJoypadButton b: _pushed = now; if (b.Pressed) Take(true, b.Device); if (b.Device == _device) _heard = now; break;
            case InputEventJoypadMotion m: if (Mathf.Abs(m.AxisValue) > 0.3f) _pushed = now; if (Mathf.Abs(m.AxisValue) > 0.45f) Take(true, m.Device); if (m.Device == _device && Mathf.Abs(m.AxisValue) > 0.3f) _heard = now; break;
            // some helpers on a PC turn a controller into a mouse and keys as well: what comes in the same breath as a push of the stick is no second hand
            case InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true }: if (now - _pushed > 200) Take(false, 0); break;
            // a table that shakes must not take the controller out of his hands: the mouse has to go somewhere first
            case InputEventMouseMotion m: if (now - _pushed < 600) break; _moved += m.Relative.Length(); if (_moved > 28) Take(false, 0); break;
        }
    }
    ulong _pushed; static ulong _heard; static bool _share;
    static Make MakeOf(int device, out string n)
    {
        string s = device == FakePad.Device && Shot.I?.Arg("padname") is { Length: > 0 } a ? a : Input.GetJoyName(device); n = s = s.ToLowerInvariant(); bool Is(params string[] w) => w.Any(s.Contains);      // --padname ps5: what the made-up one calls itself
        return Is("ps3", "ps4", "ps5", "dualsense", "dualshock", "playstation", "sony") ? Make.Sony : Is("nintendo", "switch", "joy-con") ? Make.Nintendo : Make.Xbox;
    }
    static void Take(bool pad, int device)
    {
        if (_i != null) _i._moved = 0; bool other = pad != _on;
        if (pad && (device != _device || !_on))
        {
            // some helpers show a PlayStation controller to the games a second time, as an Xbox one, and every press comes twice. Then the names must not jump to and fro: the one that is really in his hands stays
            var make = MakeOf(device, out var n); if (!_on || make == Make.Sony && _make != Make.Sony || Time.GetTicksMsec() - _heard > 3000)
            {
                _device = device; bool share = n.Contains("ps4") || n.Contains("dualshock"); if (make != _make || share != _share) { _make = make; _share = share; other = true; } if (!_on) GD.Print($"[pads] {(n == "" ? "a controller" : n)}, number {device}");
            }
        }
        if (!other) return; _on = pad; _said.Clear(); if (!pad) Still(); Pointer.Apply(); Changed?.Invoke();
    }

    // ------------------------------------------------ what the buttons are called
    static readonly Dictionary<string, (string key, JoyButton b)> Names = new()
    {
        ["use"] = ("E", JoyButton.A), ["confirm"] = ("Space", JoyButton.A), ["act"] = ("Click", JoyButton.A), ["leave"] = ("E", JoyButton.B), ["cancel"] = ("Q", JoyButton.B), ["alt"] = ("R", JoyButton.X), ["outside"] = ("V", JoyButton.Y),
        ["next"] = ("X", JoyButton.RightShoulder), ["prev"] = ("Z", JoyButton.LeftShoulder), ["map"] = ("Tab", JoyButton.Back), ["menu"] = ("Esc", JoyButton.Start), ["behind"] = ("C", JoyButton.RightStick), ["hurry"] = ("Shift", JoyButton.LeftStick),
        ["faster"] = ("F", JoyButton.DpadUp), ["slower"] = ("G", JoyButton.DpadDown),
    };
    static string Of(JoyButton b) => (b, _make) switch
    {
        (JoyButton.A, Make.Sony) => "Cross", (JoyButton.B, Make.Sony) => "Circle", (JoyButton.X, Make.Sony) => "Square", (JoyButton.Y, Make.Sony) => "Triangle", (JoyButton.LeftShoulder, Make.Sony) => "L1", (JoyButton.RightShoulder, Make.Sony) => "R1", (JoyButton.Back, Make.Sony) => _share ? "Share" : "Create", (JoyButton.Start, Make.Sony) => "Options", (JoyButton.LeftStick, Make.Sony) => "L3", (JoyButton.RightStick, Make.Sony) => "R3",
        (JoyButton.A, Make.Nintendo) => "B", (JoyButton.B, Make.Nintendo) => "A", (JoyButton.X, Make.Nintendo) => "Y", (JoyButton.Y, Make.Nintendo) => "X", (JoyButton.LeftShoulder, Make.Nintendo) => "L", (JoyButton.RightShoulder, Make.Nintendo) => "R", (JoyButton.Back, Make.Nintendo) => "-", (JoyButton.Start, Make.Nintendo) => "+",
        (JoyButton.A, _) => "A", (JoyButton.B, _) => "B", (JoyButton.X, _) => "X", (JoyButton.Y, _) => "Y", (JoyButton.LeftShoulder, _) => "LB", (JoyButton.RightShoulder, _) => "RB", (JoyButton.Back, _) => "View", (JoyButton.Start, _) => "Menu",
        (JoyButton.LeftStick, _) => "Press left stick", (JoyButton.RightStick, _) => "Press right stick", (JoyButton.DpadUp, _) => "D-pad up", (JoyButton.DpadDown, _) => "D-pad down", (JoyButton.DpadLeft, _) => "D-pad left", (JoyButton.DpadRight, _) => "D-pad right", _ => b.ToString(),
    };
    /// <summary>
    /// What is printed on the key or button for this. Besides the game's actions: "act" does the thing he looks at, "grab" is his right hand and "grab_alt" his left (mouse buttons or triggers),
    /// "walk", "look", "turn" and "steer" are the sticks.
    /// </summary>
    public static string Cap(string action) => action switch
    {
        "grab" => On ? _make == Make.Sony ? "R2" : _make == Make.Nintendo ? "ZR" : "RT" : "Click", "grab_alt" => On ? _make == Make.Sony ? "L2" : _make == Make.Nintendo ? "ZL" : "LT" : "Right click",
        "walk" => On ? "Left stick" : "W A S D", "look" => On ? "Right stick" : "Mouse", "turn" => On ? "Left stick" : "A D", "steer" => On ? "Stick" : "Mouse",
        _ => Names.TryGetValue(action, out var n) ? On ? Of(n.b) : n.key : action,
    };
    static readonly Dictionary<string, string> _said = new();
    /// <summary>One sentence for the hand at the mouse and one for the hand at the controller, for anything that goes through <see cref="Fill"/>.</summary>
    public static string Both(string mouse, string pad) => mouse + "\u0001" + pad;
    /// <summary>Put the names of the keys into a sentence: "[use]  get up" reads "E  get up", or "A  get up" with a controller.</summary>
    public static string Fill(string s)
    {
        if (s.IndexOf('[') < 0 && s.IndexOf('\u0001') < 0) return s; if (_said.TryGetValue(s, out var done)) return done; string t = s; int cut = t.IndexOf('\u0001'); if (cut >= 0) t = On ? t[(cut + 1)..] : t[..cut];
        var b = new StringBuilder(); for (int i = 0; i < t.Length; i++) { int end; if (t[i] == '[' && (end = t.IndexOf(']', i)) > i) { b.Append(Cap(t[(i + 1)..end])); i = end; } else b.Append(t[i]); } if (_said.Count > 200) _said.Clear(); return _said[s] = b.ToString();
    }

    // ------------------------------------------------ where the sticks are
    static Vector2 Left => Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")); static Vector2 Right => Input.GetVector(Nm.Of("look_left"), Nm.Of("look_right"), Nm.Of("look_up"), Nm.Of("look_down"));
    static Vector2 Raw { get { var a = Left; var b = Right; return a.LengthSquared() >= b.LengthSquared() ? a : b; } }
    static Vector2 Cross => new((Input.IsActionPressed(Nm.Of("pad_right")) ? 1 : 0) - (Input.IsActionPressed(Nm.Of("pad_left")) ? 1 : 0), (Input.IsActionPressed(Nm.Of("pad_down")) ? 1 : 0) - (Input.IsActionPressed(Nm.Of("pad_up")) ? 1 : 0));
    /// <summary>Fine near the middle, and all there is at the edge.</summary>
    static Vector2 Fine(Vector2 v, float least) { float l = Mathf.Min(1, v.Length()); return l < 0.01f ? Vector2.Zero : v / v.Length() * l * (least + (1 - least) * l); }
    /// <summary>Which way he pushes, from nothing to 1: whichever stick is pushed further. For work with the hands.</summary>
    public static Vector2 Stick => Fine(Raw, 0.35f);
    /// <summary>The right stick, for looking round: as fast as he has set it, and the way round he has set it.</summary>
    public static Vector2 Look { get { var v = Fine(Right, 0.42f) * Settings.Look; return Settings.InvertY ? new Vector2(v.X, -v.Y) : v; } }
    /// <summary>One step from thing to thing: the way a stick was flicked or the cross pressed, on the frame it happened, and again and again while it is held over.</summary>
    public static Vector2 Flick { get; private set; }
    /// <summary>The same from the left stick and the cross alone, where the right stick turns something.</summary>
    public static Vector2 StepLeft { get; private set; }
    /// <summary>The same, but only ever left, right, up or down.</summary>
    public static Vector2I Step => Flick == Vector2.Zero ? Vector2I.Zero : Mathf.Abs(Flick.X) > Mathf.Abs(Flick.Y) ? new Vector2I(Math.Sign(Flick.X), 0) : new Vector2I(0, Math.Sign(Flick.Y));
    /// <summary>One step in a menu, with whatever he holds.</summary>
    public static Vector2I Nav => On ? Step : new((Hit("right") ? 1 : 0) - (Hit("left") ? 1 : 0), (Hit("back") ? 1 : 0) - (Hit("fwd") ? 1 : 0));
    static bool Hit(string a) => Input.IsActionJustPressed(Nm.Of(a)); static bool Down(string a) => Input.IsActionPressed(Nm.Of(a));

    // ------------------------------------------------ one press does one thing
    static readonly string[] Doing = { "use", "confirm", "grab", "leave", "cancel" }; static bool _spent, _jog;
    /// <summary>This press has done its work: until he lets go it does nothing else. A card that was answered must not also open the door behind it.</summary>
    public static void Spend() => _spent = true;
    /// <summary>The press that is still held has already done something.</summary>
    public static bool Spent => _spent;
    /// <summary>He has just pressed it, and it has not done anything yet.</summary>
    public static bool Fresh(string action) => !_spent && Hit(action);
    /// <summary>He is in a hurry: the key held down, or the left stick pressed once and pushed on.</summary>
    public static bool Hurry => On ? _jog : Down("hurry");

    // ------------------------------------------------ what he feels
    float _weak, _strong, _left, _humWeak, _humStrong, _tellW, _tellS, _told;
    /// <summary>What went to his hands since the game began, for the tests: how often, and the strongest of it.</summary>
    public static (int Knocks, float Most) Felt { get; private set; }
    /// <summary>One knock in his hands.</summary>
    public static void Shake(float weak, float strong, float seconds)
    {
        if (_i is not { } p || !_on) return; Felt = (Felt.Knocks + 1, Mathf.Max(Felt.Most, Mathf.Max(weak, strong))); if (p._left <= 0) p._weak = p._strong = 0; p._weak = Mathf.Max(p._weak, weak); p._strong = Mathf.Max(p._strong, strong); p._left = Mathf.Max(p._left, seconds);
    }
    /// <summary>A steady tremble for as long as this is called every frame.</summary>
    public static void Hum(float weak, float strong = 0) { if (_i is { } p && _on) { p._humWeak = Mathf.Max(p._humWeak, weak); p._humStrong = Mathf.Max(p._humStrong, strong); } }
    static void Still() { if (_i is { } p) { p._left = p._humWeak = p._humStrong = p._tellW = p._tellS = 0; Input.StopJoyVibration(_device); } }

    public override void _Process(double delta)
    {
        float d = (float)(delta / Math.Max(0.05, Engine.TimeScale)); _moved = Mathf.Max(0, _moved - d * 60); Flick = StepLeft = Vector2.Zero; if (_spent && !Doing.Any(Down)) _spent = false; if (!_on) { _any.Clear(); _one.Clear(); _jog = false; return; }
        if (Hit("hurry")) _jog = !_jog; if (Left.LengthSquared() < 0.1f) _jog = false;
        var c = Cross.Normalized(); Flick = _any.Go(c != Vector2.Zero ? c : Raw, d); StepLeft = _one.Go(c != Vector2.Zero ? c : Left, d);
        // the ship's own shaking, as his eyes feel it, comes through to his hands
        if (!GetTree().Paused && Noah.I is { } n && IsInstanceValid(n) && n.Tremor > 0.0004f) Hum(Mathf.Min(0.35f, n.Tremor * 45), Mathf.Min(0.55f, Mathf.Max(0, n.Tremor - 0.0012f) * 90));
        _left -= d; float w = _humWeak, s = _humStrong; if (_left > 0) { w = Mathf.Max(w, _weak); s = Mathf.Max(s, _strong); } _humWeak = _humStrong = 0; if (GetTree().Paused || !Settings.Rumble || Pointer.Loose) w = s = 0; _told -= d;      // a test never shakes the real controller on his table
        if (w < 0.02f && s < 0.02f) { if (_tellW > 0 || _tellS > 0) { _tellW = _tellS = 0; Input.StopJoyVibration(_device); } return; }
        if (_told > 0 && Mathf.Abs(w - _tellW) <= 0.08f && Mathf.Abs(s - _tellS) <= 0.08f) return; _tellW = w; _tellS = s; _told = 0.12f; Input.StartJoyVibration(_device, Mathf.Clamp(w, 0, 1), Mathf.Clamp(s, 0, 1), 0.3f);
    }
}
