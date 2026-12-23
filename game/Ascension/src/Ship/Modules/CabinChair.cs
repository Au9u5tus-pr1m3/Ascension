using Godot;

namespace Ascension;

/// <summary>
/// The reading chair. He sits down, the chair turns where he wants to look, and the radio on its arm plays.
/// Seen from beside the chair while he sits down, then out of his own eyes. E sits and E stands.
/// </summary>
public partial class CabinChair : Station
{
    public Cabin Room = null!;
    Vector2 _look; float _in, _spin; bool _aimed; string _said = "";
    static NoahBody? Body => NoahBody.Real ? NoahBody.I : null;
    static float Soft(float t) => t * t * (3 - 2 * t);
    async Task Hold(double s) { double t = 0; while (t < s) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!GetTree().Paused) t += GetProcessDeltaTime(); } }
    async Task Over(float s, Action<float> f) { double t = 0; while (t < 1) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (GetTree().Paused) continue; t = Math.Min(1, t + GetProcessDeltaTime() / s); f((float)t); } }

    /// <summary>Where his eyes are when he sits, looking the way the chair faces.</summary>
    Transform3D Eyes => Body is { } b && b.Stance != "" ? b.Head : Room.Seat * new Transform3D(Basis.Identity, new Vector3(0, 0.78f, -0.06f));

    public async void Sit()
    {
        if (Active) return; Locked = true; _look = Vector2.Zero; _spin = 0; _in = Body != null ? 0 : 1; Hud.I.NoPrompt(); Open(Body != null ? Room.At("view_chair_side") : Eyes, Body != null ? 46 : 62, 1.3f); Input.MouseMode = Input.MouseModeEnum.Captured; Sfx.I.Play("cloth", -8);
        try
        {
            if (Body is { } b) { b.Take("sit", Room.Seat, 1.6f); await Hold(1.1); Sfx.I.Play("chair_sit", -10); await Hold(1.5); await Over(1.8f, k => _in = Soft(k)); } else { await Hold(0.7); Sfx.I.Play("chair_sit", -10); await Hold(0.6); }
            Locked = false; Say();
        }
        catch (ObjectDisposedException) { }
    }
    void Say() { string s = _aimed ? $"Click  {(Room.Station < 0 ? "radio on" : "next piece")}     A D  turn     E  stand" : "A D  turn the chair     E  stand"; if (s != _said) Hud.I.Hint(_said = s); }

    public override void _Input(InputEvent e)
    {
        if (!Active || Leaving || _in < 0.9f) return;
        if (e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured) { float k = 0.0019f * Settings.Look; _look = new Vector2(Mathf.Clamp(_look.X - m.Relative.X * k, -1.35f, 1.35f), Mathf.Clamp(_look.Y - m.Relative.Y * k * (Settings.InvertY ? -1 : 1), -0.95f, 0.85f)); }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && _aimed && !Locked) { Room.Tune(); _said = ""; Say(); }
    }

    public override void _Process(double delta)
    {
        if (Active && !Leaving)
        {
            var home = Eyes; var eyes = new Transform3D(home.Basis * Basis.FromEuler(new Vector3(_look.Y, _look.X, 0)), home.Origin); var side = Room.At("view_chair_side"); ViewAt = _in <= 0 ? side : _in >= 1 ? eyes : side.InterpolateWith(eyes, _in); ViewFov = Mathf.Lerp(46, 62, _in);
            if (Body is { } b) { b.Whole = Cam.GlobalPosition.DistanceTo(b.Head.Origin) > 0.34f; b.Carry(Room.Seat); if (_in > 0.98f) b.LookAt(eyes.Origin - eyes.Basis.Z * 3); }
        }
        base._Process(delta);
    }

    protected override void Work(float d)
    {
        if (Locked || Leaving) return; float want = -Input.GetAxis(Nm.Of("left"), Nm.Of("right")) * 0.95f; var stick = Input.GetVector(Nm.Of("look_left"), Nm.Of("look_right"), Nm.Of("look_up"), Nm.Of("look_down")); _look = new Vector2(Mathf.Clamp(_look.X - stick.X * d * 1.6f, -1.35f, 1.35f), Mathf.Clamp(_look.Y - stick.Y * d * 1.2f, -0.95f, 0.85f));
        // a long look to one side takes the chair along, slowly
        if (want == 0 && Mathf.Abs(_look.X) > 0.75f) want = Mathf.Sign(_look.X) * (Mathf.Abs(_look.X) - 0.75f) * 0.9f; bool was = Mathf.Abs(_spin) > 0.06f; _spin = Mathf.Lerp(_spin, want, 1 - Mathf.Exp(-d * 2.4f)); if (Mathf.Abs(_spin) > 0.002f) { Room.ChairTurn += _spin * d; if (Mathf.Abs(_look.X) > 0.75f && Mathf.Sign(_spin) == Mathf.Sign(_look.X)) _look.X -= _spin * d; }
        if (!was && Mathf.Abs(_spin) > 0.06f) Sfx.I.At("chair_turn", Room, -22, 0.85f, 6);
        var r = Room.At("radio").Origin; var c = Cam.GlobalTransform; _aimed = (r - c.Origin).Normalized().Dot(-c.Basis.Z) > 0.985f; Say();
    }

    protected override void Closing() { Hud.I.Hint(""); _said = ""; Sfx.I.Play("cloth", -8); if (Body is { } b) { b.LookAt(null); b.Whole = false; b.Free(0.9f); } var at = Room.StandUp; Noah.I.Place(at.Origin, Mathf.RadToDeg(at.Basis.GetEuler().Y), 0); }
}
