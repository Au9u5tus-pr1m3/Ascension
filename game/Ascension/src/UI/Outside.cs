using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>An optional look at the ship from outside. Noah stays where he is; the camera drifts round the hull until the key is pressed again.</summary>
public partial class Outside : Node3D
{
    public static Outside? I { get; private set; } public bool On { get; private set; }
    Camera3D _cam = null!; float _yaw = 0.7f, _pitch = 0.16f, _dist = 325, _want = 295, _idle; Camera3D? _back; bool _busy, _clean;
    public override void _EnterTree() => I = this; public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready() { _cam = new Camera3D { Fov = 48, Near = 0.5f, Far = 120000 }; AddChild(_cam); }
    static bool Can => Game.I.Stage is > Stage.FirstWalk and not (Stage.Launch or Stage.Braking or Stage.Crossing or Stage.ReturnCrossing) || (Game.I.Stage is Stage.Launch or Stage.Braking && !Hud.I.Clean);
    public async void Toggle(bool on)
    {
        if (_busy || on == On) return; _busy = true; await Hud.I.Fade(1, 0.35f); On = on; Sfx.I.Play("ui_select", -14, 0.8f, "Ui"); if (on) { _back = GetViewport().GetCamera3D(); _clean = Hud.I.Clean; Hud.I.Clean = true; Noah.I.CanMove = Noah.I.CanLook = Noah.I.CanUse = false; _idle = 0; Place(0); _cam.MakeCurrent(); } else { _back?.MakeCurrent(); Hud.I.Clean = _clean; Noah.I.CanMove = Noah.I.CanLook = Noah.I.CanUse = true; }
        Shown?.Invoke(on); await Hud.I.Fade(0, 0.5f); _busy = false;
    }
    /// <summary>Raised when the view goes outside or comes back, so the hull can show itself.</summary>
    public static event Action<bool>? Shown;
    public override void _Input(InputEvent e) { if (!On) return; if (e is InputEventMouseMotion m) { _yaw -= m.Relative.X * 0.0022f; _pitch = Mathf.Clamp(_pitch + m.Relative.Y * 0.0018f, -1.1f, 1.2f); _idle = 0; } if (e is InputEventMouseButton { Pressed: true } b) { if (b.ButtonIndex == MouseButton.WheelUp) _want *= 0.88f; if (b.ButtonIndex == MouseButton.WheelDown) _want *= 1.13f; _want = Mathf.Clamp(_want, 120, 900); } }
    void Place(float d)
    {
        _idle += d; if (_idle > 2) _yaw += d * 0.022f * Mathf.Min(1, (_idle - 2) / 3); var s = Input.GetVector("look_left", "look_right", "look_up", "look_down"); _yaw -= s.X * d * 1.4f; _pitch = Mathf.Clamp(_pitch + s.Y * d, -1.1f, 1.2f); _want = Mathf.Clamp(_want * (1 + Input.GetAxis("fwd", "back") * d * 0.8f), 120, 900); _dist = Mathf.Lerp(_dist, _want, 1 - Mathf.Exp(-d * 4));
        var c = new Vector3(0, 0, 98); var dir = new Vector3(Mathf.Sin(_yaw) * Mathf.Cos(_pitch), Mathf.Sin(_pitch), Mathf.Cos(_yaw) * Mathf.Cos(_pitch)); _cam.GlobalPosition = c + dir * _dist; _cam.LookAt(c, Vector3.Up);
    }
    public override void _Process(double delta)
    {
        if (On) Place((float)delta); if (Input.IsActionJustPressed("outside") && !GetTree().Paused && !Choose.IsOpen && ShipMap.I is not { Shown: true }) { if (On) Toggle(false); else if (Can && Noah.I is { } n && (n.HasControl || Helm.I is { Settled: true, Strapped: false })) Toggle(true); } else if (On && Input.IsActionJustPressed("cancel")) Toggle(false);
    }
}
