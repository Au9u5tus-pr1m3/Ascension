using Godot;

namespace Ascension;

/// <summary>Noah's first minutes: eyes, breath and one hand, inside a standing pod.</summary>
public partial class PodEyes : Station
{
    readonly ArkModule _pod; Vector2 _look; float _t, _step; Vector3 _off; bool _auto; Transform3D? _hand; string _held = "";
    /// <summary>He can turn his head once he has found out he has one.</summary>
    public bool FreeLook;
    public static PodEyes? I { get; private set; }
    public PodEyes(ArkModule pod) => _pod = pod;
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    Transform3D EyeAt => Late.Get(_pod, "EyeInPod", _pod.At("eye_pod")); Transform3D OutAt { get { var t = Late.Get(_pod, "StandOutside", _pod.At("stand_pod")); return t with { Origin = t.Origin with { Y = _pod.GlobalPosition.Y } }; } }

    public void Begin() { ViewAt = EyeAt; Locked = true; Open(ViewAt, 60, 0.02f); Input.MouseMode = Input.MouseModeEnum.Captured; _look = new Vector2(0.05f, 0.16f); }
    public override void _Input(InputEvent e) { if (FreeLook && Active && e is InputEventMouseMotion m) _look = new Vector2(Mathf.Clamp(_look.X - m.Relative.X * 0.0017f, -0.85f, 0.85f), Mathf.Clamp(_look.Y - m.Relative.Y * 0.0017f, -0.75f, 0.55f)); }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; var s = Input.GetVector("look_left", "look_right", "look_up", "look_down"); if (FreeLook) _look = new Vector2(Mathf.Clamp(_look.X - s.X * d * 1.6f, -0.85f, 0.85f), Mathf.Clamp(_look.Y - s.Y * d * 1.2f, -0.75f, 0.55f)); else _look = _look.Lerp(new Vector2(0.02f * Mathf.Sin(_t * 0.5f), 0.02f), 1 - Mathf.Exp(-d * 0.35f));
        var b = EyeAt; float breath = Mathf.Sin(_t * 1.15f); ViewAt = new Transform3D(b.Basis * Basis.FromEuler(new Vector3(_look.Y + breath * 0.006f, _look.X, 0.006f * Mathf.Sin(_t * 0.37f))), b.Origin + _off + new Vector3(0, breath * 0.004f, 0) + b.Basis * new Vector3(Mathf.Sin(-_look.X) * 0.05f, 0, 0)); base._Process(delta);
        if (_hand is { } h && Noah.I != null) Noah.I.Hand.Reach(_held == "eye" ? Noah.I.Eye.GlobalTransform * h : h, _pose);
    }
    string _pose = "rest";
    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return (float)(GetProcessDeltaTime() * Say.Haste); }
    async Task Over(float s, Action<float> f) { float t = 0; while (t < 1) { t = Mathf.Min(1, t + await Frame() / s); f(t); } }
    static float Ease(float t) => t * t * (3 - 2 * t);
    public void UseNow() => _auto = true;

    /// <summary>Wait for the player to do one thing.</summary>
    public async Task Offer(string label)
    {
        bool clean = Hud.I.Clean; Hud.I.Clean = false; Hud.I.ShowDot = false; Hud.I.Prompt("E", label); _auto = false; do await Frame(); while (!Input.IsActionJustPressed("use") && !Input.IsActionJustPressed("grab") && !_auto); _auto = false; Hud.I.NoPrompt(); Hud.I.Clean = clean; Hud.I.ShowDot = false;
    }

    /// <summary>The hand comes up into the light, back first, then turns over.</summary>
    public async Task LiftHand()
    {
        _held = "eye"; _pose = "open"; Sfx.I.Play("servo_hand", -4); Sfx.I.Play("cloth", -8); FreeLook = false; var from = new Vector3(0.10f, -0.34f, -0.36f); var to = new Vector3(0.055f, -0.075f, -0.40f);
        Transform3D At(float up, float turn) => new(Basis.FromEuler(new Vector3(Mathf.DegToRad(62), Mathf.DegToRad(12), 0)) * new Basis(Vector3.Back, Mathf.DegToRad(turn)), from.Lerp(to, up));
        await Over(1.7f, k => { _hand = At(Ease(k), 0); _look = _look.Lerp(new Vector2(-0.03f, -0.10f), 0.05f); }); await Over(1.1f, _ => { }); Sfx.I.Play("servo_hand", -4, 0.95f); await Over(1.9f, k => _hand = At(1, 172 * Ease(k))); _pose = "fist"; Sfx.I.Play("servo_hand", -6, 1.1f); await Over(0.9f, _ => { }); _pose = "open"; Sfx.I.Play("servo_hand", -7, 1.05f); await Over(0.9f, _ => { }); FreeLook = true;
    }
    public async void LowerHand() { if (_hand is not { } h) return; await Over(1.2f, k => _hand = h with { Origin = h.Origin + new Vector3(0.05f, -0.30f, 0.08f) * Ease(k) }); _hand = null; Noah.I?.Hand.Rest(); }

    public async Task Wipe()
    {
        var g = _pod.At("hand_glass"); _held = "world"; _pose = "flat"; Sfx.I.Play("cloth", -10); _hand = g; await Over(0.6f, _ => { }); Sfx.I.Play("frost_wipe", 0); var side = g.Basis.X.Normalized(); side = _pod.GlobalBasis.X; _ = Late.Run(_pod, "WipeGlass", 2.2f); await Over(2.2f, k => _hand = g with { Origin = g.Origin + side * 0.15f * Mathf.Sin(k * Mathf.Tau * 1.5f) + Vector3.Up * 0.05f * Mathf.Sin(k * Mathf.Tau) }); Sfx.I.Play("frost_wipe", -4, 0.92f); await Over(0.4f, _ => { }); _hand = null; Noah.I.Hand.Rest();
    }
    public async Task Release()
    {
        _held = "world"; _pose = "grip"; _hand = _pod.At("hand_release"); FreeLook = false; await Over(0.7f, k => _look = _look.Lerp(new Vector2(0.10f, -0.42f), k * 0.25f)); await Over(0.4f, _ => { }); _hand = null; Noah.I.Hand.Rest(); var r = Late.Run(_pod, "ReleasePod"); await Over(0.8f, _ => { }); await Over(1.4f, k => _look = _look.Lerp(Vector2.Zero, k * 0.12f)); FreeLook = true; await r; await Over(0.5f, _ => { });
    }
    /// <summary>Two slow steps down and out, then he is on his feet and free.</summary>
    public async Task StepOut()
    {
        FreeLook = false; var a = EyeAt.Origin; var o = OutAt; var b = o.Origin + new Vector3(0, 1.66f, 0); var l0 = _look; bool s1 = false, s2 = false;
        await Over(3.0f, k => { float e = Ease(k); _off = (b - a) * e + new Vector3(0, -0.05f * Mathf.Sin(k * Mathf.Tau) * (1 - k) - 0.03f * Mathf.Sin(k * Mathf.Pi), 0); _look = l0.Lerp(Vector2.Zero, e); if (k > 0.3f && !s1) { s1 = true; Sfx.I.Play("step_metal", -5, 0.92f); Sfx.I.Play("servo_hand", -10); } if (k > 0.78f && !s2) { s2 = true; Sfx.I.Play("step_metal", -5); } });
        Noah.I.Place(o.Origin + new Vector3(0, 0.02f, 0), Mathf.RadToDeg(EyeAt.Basis.GetEuler().Y), 0); Seconds = 0.05f; Close(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await Over(0.2f, _ => { });
    }
}
