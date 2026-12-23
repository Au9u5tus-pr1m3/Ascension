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

    /// <summary>The floor under him, for the place his eyes are at.</summary>
    static Transform3D Under(Transform3D eye) { var b = new Basis(Vector3.Up, eye.Basis.GetEuler().Y); return new Transform3D(b, eye.Origin + b * new Vector3(0, -1.733f, 0.097f)); }
    public void Begin() { NoahBody.Fill = 0.55f; if (NoahBody.Real) Noah.I.Body.Take("pod", Under(EyeAt), 0.01f); ViewAt = EyeAt; Locked = true; Open(ViewAt, 60, 0.02f); Input.MouseMode = Input.MouseModeEnum.Captured; _look = new Vector2(0.05f, 0.16f); }
    public override void _Input(InputEvent e) { if (FreeLook && Active && e is InputEventMouseMotion m) _look = new Vector2(Mathf.Clamp(_look.X - m.Relative.X * 0.0017f, -0.85f, 0.85f), Mathf.Clamp(_look.Y - m.Relative.Y * 0.0017f, -0.75f, 0.55f)); }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; var s = Input.GetVector(Nm.Of("look_left"), Nm.Of("look_right"), Nm.Of("look_up"), Nm.Of("look_down")); if (FreeLook) _look = new Vector2(Mathf.Clamp(_look.X - s.X * d * 1.6f, -0.85f, 0.85f), Mathf.Clamp(_look.Y - s.Y * d * 1.2f, -0.75f, 0.55f)); else _look = _look.Lerp(new Vector2(0.02f * Mathf.Sin(_t * 0.5f), 0.02f), 1 - Mathf.Exp(-d * 0.35f));
        var b = EyeAt; float breath = Mathf.Sin(_t * 1.15f); ViewAt = new Transform3D(b.Basis * Basis.FromEuler(new Vector3(_look.Y + breath * 0.006f, _look.X, 0.006f * Mathf.Sin(_t * 0.37f))), b.Origin + _off + new Vector3(0, breath * 0.004f, 0) + b.Basis * new Vector3(Mathf.Sin(-_look.X) * 0.05f, 0, 0)); base._Process(delta);
        Living(d); if (_hand is { } h && Noah.I != null) Noah.I.Hand.Reach(_held == "eye" ? b * h : h, _pose);
    }
    string _pose = "rest";
    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return (float)(GetProcessDeltaTime() * Say.Pace); }
    async Task Over(float s, Action<float> f) { float t = 0; while (t < 1) { t = Mathf.Min(1, t + await Frame() / s); f(t); } }
    static float Ease(float t) => t * t * (3 - 2 * t);
    public void UseNow() => _auto = true;

    /// <summary>Wait for the player to do one thing.</summary>
    public async Task Offer(string label)
    {
        bool clean = Hud.I.Clean; Hud.I.Clean = false; Hud.I.ShowDot = false; Hud.I.Prompt("E", label); _auto = false; do await Frame(); while (!Input.IsActionJustPressed(Nm.Of("use")) && !Input.IsActionJustPressed(Nm.Of("grab")) && !_auto); _auto = false; Hud.I.NoPrompt(); Hud.I.Clean = clean; Hud.I.ShowDot = false;
    }

    // ---- his hand: held a forearm's length before his eyes, on this side of the glass
    readonly float[] _curl = { 0.40f, 0.40f, 0.46f, 0.50f, 0.54f }, _shown = { 0.40f, 0.40f, 0.46f, 0.50f, 0.54f }; float _up, _turned, _shiver = 1, _wave = -1; bool _raised;
    static readonly Vector3 Low = new(0.15f, -0.47f, -0.22f), High = new(0.045f, -0.130f, -0.275f);
    /// <summary>The hand before his eyes: how far up it is, and how far it has turned from its back to its palm, in degrees. His right wrist turns with the thumb passing on his own side.</summary>
    Transform3D HandAt(float up, float turn) => new(Basis.FromEuler(new Vector3(Mathf.DegToRad(Mathf.Lerp(38, 81, up)), Mathf.DegToRad(Mathf.Lerp(20, 7, up)), 0)) * new Basis(Vector3.Forward, Mathf.DegToRad(turn)), Low.Lerp(High, up));
    void Living(float d)
    {
        if (!_raised) return; float turn = _turned; float slow = Mathf.Sin(_t * 0.55f), fine = Mathf.Sin(_t * 11.3f) * Mathf.Sin(_t * 3.1f) * _shiver; turn += slow * 9 * Mathf.Clamp(_turned / 160, 0, 1) + fine * 1.1f;
        // while he listens he goes on trying his fingers, one slow wave after another
        if (_wave >= 0) { _wave += d; if (_wave > 7.5f) _wave = 0; } for (int i = 0; i < 5; i++) { float w = _wave < 0 ? 0 : Mathf.Max(0, Mathf.Sin(Mathf.Clamp((_wave - 2.2f - i * 0.34f) / 2.6f, 0, 1) * Mathf.Pi)) * 0.42f; _shown[i] = Mathf.Lerp(_shown[i], Mathf.Clamp(_curl[i] + w + 0.022f * Mathf.Sin(_t * 0.9f + i * 1.7f) + fine * 0.012f * (1 + i * 0.3f), 0, 1), 1 - Mathf.Exp(-d * 14)); }
        var h = HandAt(_up, turn); h.Origin += new Vector3(Mathf.Sin(_t * 0.6f) * 0.003f + fine * 0.0008f, Mathf.Sin(_t * 1.15f) * 0.003f, 0); _hand = h; Noah.I?.Body?.Curl(false, _shown);
    }
    /// <summary>Each finger to its own place, one after another, the index first and the thumb last.</summary>
    async Task Move(float to, float each, float gap, float thumb = 1) { var from = (float[])_curl.Clone(); float all = each + gap * 4; await Over(all, k => { for (int i = 0; i < 5; i++) { int turn = i == 0 ? 4 : i - 1; _curl[i] = Mathf.Lerp(from[i], i == 0 ? to * thumb : to, Ease(Mathf.Clamp((k * all - turn * gap) / each, 0, 1))); } }); }
    /// <summary>The hand comes up into the light, back first. He turns it over, tries his fingers one by one, small and unsure, and then closes it and opens it as if he had always had it.</summary>
    public async Task LiftHand()
    {
        _held = "eye"; _pose = "open"; _raised = true; _up = _turned = 0; _shiver = 1; Sfx.I.Play("servo_hand", -11); Sfx.I.Play("cloth", -8); FreeLook = false;
        await Over(2.0f, k => { _up = Ease(k); _look = _look.Lerp(new Vector2(-0.02f, -0.07f), 0.04f); }); await Over(0.5f, _ => { }); _ = Move(0.20f, 1.1f, 0.12f, 0.6f);
        Sfx.I.Play("servo_hand", -12, 0.95f); await Over(2.7f, k => _turned = 166 * Ease(k)); await Over(0.4f, _ => { });
        Sfx.I.Play("servo_hand", -18, 1.18f); await Move(0.44f, 0.55f, 0.24f, 0.7f); await Over(0.15f, _ => { }); await Move(0.12f, 0.6f, 0.13f, 0.5f); _shiver = 0.35f; await Over(0.35f, _ => { });
        Sfx.I.Play("servo_hand", -13, 1.08f); await Move(1, 0.42f, 0.13f); await Over(0.5f, _ => { }); Sfx.I.Play("servo_hand", -14, 1.02f); await Move(0.0f, 0.46f, 0.10f, 0.2f); await Over(0.4f, _ => { }); _shiver = 0.1f; await Move(0.13f, 0.7f, 0.05f, 0.6f); _wave = 0; FreeLook = true;
    }
    public async void LowerHand() { if (_hand == null) return; _wave = -1; float u = _up; _ = Move(0.4f, 0.7f, 0.05f); await Over(1.2f, k => _up = u * (1 - Ease(k))); if (!_raised) return; _raised = false; _hand = null; Noah.I?.Body?.Curl(false, null); Noah.I?.Hand.Rest(); }

    public async Task Wipe()
    {
        var g = _pod.At("hand_glass"); _raised = false; Noah.I.Body.Curl(false, null); _held = "world"; _pose = "flat"; Sfx.I.Play("cloth", -10); _hand = g; await Over(0.6f, _ => { }); Sfx.I.Play("frost_wipe", 0); var side = g.Basis.X.Normalized(); side = _pod.GlobalBasis.X; _ = Late.Run(_pod, "WipeGlass", 2.2f); await Over(2.2f, k => _hand = g with { Origin = g.Origin + side * 0.15f * Mathf.Sin(k * Mathf.Tau * 1.5f) + Vector3.Up * 0.05f * Mathf.Sin(k * Mathf.Tau) }); Sfx.I.Play("frost_wipe", -4, 0.92f); await Over(0.4f, _ => { }); _hand = null; Noah.I.Hand.Rest();
    }
    /// <summary>He looks down to it, closes his hand round the bar, pulls it down and lets go; what follows he watches.</summary>
    public async Task Release()
    {
        // the marker lies on the bar. What is told is where the wrist goes: a palm's length behind it, and the thickness of a palm above
        static Transform3D Wrist(Transform3D bar) => bar with { Origin = bar.Origin + bar.Basis.Z.Normalized() * 0.088f + bar.Basis.Y.Normalized() * 0.036f };
        var bar = _pod.At("hand_release"); _held = "world"; _pose = "grip"; _hand = Wrist(bar); FreeLook = false; await Over(1.0f, k => _look = _look.Lerp(new Vector2(-0.86f, -0.90f), k * 0.14f)); await Over(0.25f, _ => { });
        var r = Late.Run(_pod, "ReleasePod"); if (_pod.Part("mv_pod_handle") is { } h) { var on = h.GlobalTransform.AffineInverse() * bar; await Over(0.55f, _ => { var b = h.GlobalTransform * on; _hand = Wrist(new Transform3D(new Basis(bar.Basis.GetRotationQuaternion().Slerp(b.Basis.GetRotationQuaternion(), 0.55f)), b.Origin)); }); } else await Over(0.5f, _ => { });
        await Over(0.35f, _ => { }); _hand = null; Noah.I.Hand.Rest(); await Over(1.3f, k => _look = _look.Lerp(new Vector2(0, 0.06f), k * 0.14f)); FreeLook = true; await r; await Over(0.5f, _ => { });
    }
    /// <summary>Two slow steps down and out, then he is on his feet and free.</summary>
    public async Task StepOut()
    {
        FreeLook = false; var a = EyeAt.Origin; var o = OutAt; var b = o.Origin + new Vector3(0, NoahBody.EyeHeight, 0); if (NoahBody.Real) Noah.I.Body.Take("stand", new Transform3D(new Basis(Vector3.Up, EyeAt.Basis.GetEuler().Y), o.Origin), 3.0f / Mathf.Max(0.1f, (float)Say.Pace)); var l0 = _look; bool s1 = false, s2 = false;
        await Over(3.0f, k => { float e = Ease(k); _off = (b - a) * e + new Vector3(0, -0.05f * Mathf.Sin(k * Mathf.Tau) * (1 - k) - 0.03f * Mathf.Sin(k * Mathf.Pi), 0); _look = l0.Lerp(Vector2.Zero, e); if (k > 0.3f && !s1) { s1 = true; Sfx.I.Play("step_metal", -5, 0.92f); Sfx.I.Play("servo_hand", -17); } if (k > 0.78f && !s2) { s2 = true; Sfx.I.Play("step_metal", -5); } });
        Noah.I.Place(o.Origin + new Vector3(0, 0.02f, 0), Mathf.RadToDeg(EyeAt.Basis.GetEuler().Y), 0); NoahBody.Fill = 1; Noah.I.Body.Free(0.2f); Seconds = 0.05f; Close(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await Over(0.2f, _ => { });
    }
}
