using Godot;

namespace Ascension;

/// <summary>
/// The chair on the glass bridge. Noah sits, it turns to the bow, locks, and glides down its rail to the front glass
/// while the controls fold in around him. Everything the ship does in flight is ordered from here.
/// </summary>
public partial class Helm : Station
{
    public static Helm? I { get; private set; }
    public enum Spot { Back, Moving, Front }
    public Spot Where { get; private set; } = Spot.Back;
    /// <summary>True once Noah is at the glass with the controls in reach.</summary>
    public bool Settled => Active && Where == Spot.Front && !_busy;
    public bool Seated => Active;
    /// <summary>Raised when the chair reaches the glass, and when Noah has stood up again.</summary>
    public event Action? AtGlass, StoodUp;
    /// <summary>Keep Noah in the chair (launch, braking, crossing).</summary>
    public bool Strapped;
    /// <summary>Where Noah is looking, relative to the bow: yaw and pitch in radians.</summary>
    public Vector2 LookNow => _look;
    /// <summary>What the small readout between his knees says.</summary>
    public string Readout { set { if (_read != null) _read.Text = value; } }

    readonly ArkModule _bridge; ArkModule _chair = null!; AnimatableBody3D _block = null!;
    Node3D? _seat, _armL, _armR, _dash, _lever; readonly Node3D?[] _guard = new Node3D?[2], _switch = new Node3D?[2];
    Label3D? _read; float _rail, _turn = 180, _fold; Vector2 _look, _aimAt; float _aimPull; bool _busy; float _leverAt; float[] _guardAt = new float[2], _switchAt = new float[2];
    Vector3 _home, _front, _eye;
    sealed class Ask { public int Which; public string Lift = "", Throw = ""; public bool Lifted, Busy; public TaskCompletionSource Done = new(); }
    Ask? _ask;
    (string label, TaskCompletionSource done)? _press;

    public Helm(ArkModule bridge) { _bridge = bridge; Name = "Helm"; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        _home = _bridge.Mark("chair_home")?.At.Origin ?? new(0, 0, -3.6f); _front = _bridge.Mark("chair_front")?.At.Origin ?? new(0, 0, -23.6f);
        _chair = ArkModule.Create("chair"); AddChild(_chair);
        _seat = _chair.Part("mv_seat"); _armL = _chair.Part("mv_arm_l"); _armR = _chair.Part("mv_arm_r"); _dash = _chair.Part("mv_dash"); _lever = _chair.Part("mv_lever");
        _guard[0] = _chair.Part("mv_guard_a"); _guard[1] = _chair.Part("mv_guard_b"); _switch[0] = _chair.Part("mv_switch_a"); _switch[1] = _chair.Part("mv_switch_b");
        _eye = _chair.Mark("eye")?.At.Origin ?? new(0, 1.33f, 0.1f);
        _block = new AnimatableBody3D { CollisionLayer = 1, SyncToPhysics = false }; _block.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.55f, Height = 1.6f }, Position = new Vector3(0, 0.8f, 0) }); _chair.AddChild(_block);
        if (_dash != null)
        {
            _read = new Label3D { Font = Hud.Mono, FontSize = 40, PixelSize = 0.00042f, Modulate = Hud.Amber, OutlineSize = 0, Text = "", Shaded = false, DoubleSided = false, HorizontalAlignment = HorizontalAlignment.Center, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
            _dash.AddChild(_read); _read.Position = new Vector3(0, 0.420f, -0.242f) ; _read.RotationDegrees = new Vector3(-34, 0, 0);
        }
        Pose();
    }

    void Pose()
    {
        _chair.Position = _home.Lerp(_front, _rail);
        if (_seat != null) _seat.Rotation = new Vector3(0, Mathf.DegToRad(_turn), 0);
        float k = 1 - _fold;
        if (_armL != null) _armL.Rotation = new Vector3(0, Mathf.DegToRad(108 * k), 0);
        if (_armR != null) _armR.Rotation = new Vector3(0, Mathf.DegToRad(-108 * k), 0);
        if (_dash != null) _dash.Rotation = new Vector3(Mathf.DegToRad(-84 * k), 0, 0);
        if (_lever != null) _lever.Rotation = new Vector3(Mathf.DegToRad(-38 * _leverAt), 0, 0);
        for (int i = 0; i < 2; i++) { if (_guard[i] is { } g) g.Rotation = new Vector3(Mathf.DegToRad(-112 * _guardAt[i]), 0, 0); if (_switch[i] is { } s) s.Rotation = new Vector3(Mathf.DegToRad(-46 * _switchAt[i]), 0, 0); }
    }

    /// <summary>Noah's eye in the seat, turned by where he is looking.</summary>
    public Transform3D SeatEye()
    {
        var seat = _chair.GlobalTransform * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(_turn)), new Vector3(0, 0.30f, 0));
        var tr = Noah.I.Tremor > 0.0001f ? Shake() * Noah.I.Tremor : Vector3.Zero;
        // the head leans with the look, so turning to the side brings the view past the headrest
        var lean = new Vector3(-Mathf.Sin(_look.X) * 0.10f, 0, -0.03f + (1 - Mathf.Cos(_look.X)) * 0.04f);
        return seat * new Transform3D(Basis.FromEuler(new Vector3(_look.Y, _look.X, 0)), _eye - new Vector3(0, 0.30f, 0) + lean + tr);
    }
    readonly FastNoiseLite _n = new() { Frequency = 1f };
    Vector3 Shake() { float t = (float)Time.GetTicksMsec() * 0.001f; return new(_n.GetNoise2D(t * 11, 0), _n.GetNoise2D(t * 12, 50) * 1.3f, _n.GetNoise2D(t * 8, 90) * 0.6f); }

    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return (float)GetProcessDeltaTime(); }
    async Task Over(float seconds, Action<float> step)
    {
        float t = 0; while (t < 1) { float d = await Frame(); t = Mathf.Min(1, t + d / seconds * (Input.IsActionPressed("confirm") || Input.IsActionPressed("hurry") ? 3f : 1f) * (float)Say.Haste); step(t); }
    }
    static float Ease(float t) => t * t * t * (t * (t * 6 - 15) + 10);

    /// <summary>Sit down and ride to the front glass.</summary>
    public async void Sit()
    {
        if (_busy || Active) return; _busy = true; Where = Spot.Moving; _look = new Vector2(0, -0.10f); _turn = 180; _rail = 0; _fold = 0; Pose();
        ViewAt = SeatEye(); Locked = true; Open(ViewAt, 66, 1.7f); Input.MouseMode = Input.MouseModeEnum.Captured;
        Sfx.I.Play("chair_sit"); await Over(2.1f, _ => { });
        Sfx.I.Play("chair_turn"); await Over(3.5f, k => { _turn = 180 * (1 - Ease(k)); Pose(); });
        Sfx.I.Play("chair_lock"); await Over(0.8f, _ => { });
        bool arms = false; Sfx.I.Play("chair_glide", 0, 0.82f);
        await Over(6.0f, k => { _rail = Ease(k); if (k > 0.34f && !arms) { arms = true; Sfx.I.Play("chair_arms"); } _fold = Ease(Mathf.Clamp((k - 0.34f) / 0.42f, 0, 1)); Pose(); });
        Sfx.I.Play("chair_stop"); await Over(0.6f, _ => { });
        _busy = false; Where = Spot.Front; AtGlass?.Invoke();
    }

    /// <summary>Put Noah straight into the chair at the glass (loading a save, or a cut).</summary>
    public void SitNow()
    {
        if (Active) return; _turn = 0; _rail = 1; _fold = 1; Pose(); _look = Vector2.Zero; ViewAt = SeatEye(); Locked = true; Open(ViewAt, 66, 0.02f);
        Input.MouseMode = Input.MouseModeEnum.Captured; _busy = false; Where = Spot.Front; AtGlass?.Invoke();
    }

    /// <summary>Fold the controls away, ride back and stand up.</summary>
    public async void Rise()
    {
        if (_busy || !Active || Strapped) return; _busy = true; Where = Spot.Moving; Hud.I.NoPrompt(); Hud.I.Hint("");
        Sfx.I.Play("chair_arms", -2, 1.1f); Sfx.I.Play("chair_glide", 0, 0.95f);
        await Over(4.6f, k => { _rail = 1 - Ease(k); _fold = 1 - Ease(Mathf.Clamp(k / 0.35f, 0, 1)); Pose(); });
        Sfx.I.Play("chair_stop", -2); Sfx.I.Play("chair_turn", 0, 1.15f);
        await Over(2.8f, k => { _turn = 180 * Ease(k); _look = _look.Lerp(new Vector2(0, -0.06f), k * 0.1f); Pose(); });
        Noah.I.Place(_bridge.GlobalTransform * (_home + new Vector3(0, 0.02f, 1.35f)), 180, -3); Sfx.I.Play("chair_sit", -4, 1.1f);
        Where = Spot.Back; _busy = false; Close();
    }
    protected override void Closing() { Seconds = 1.2f; }
    public void Stood() => StoodUp?.Invoke();

    /// <summary>Ask Noah to lift a guard and throw the switch under it. 0 is launch, 1 is crossing. Completes when thrown.</summary>
    public Task Switch(int which, string lift, string thr) { _ask = new Ask { Which = which, Lift = lift, Throw = thr }; return _ask.Done.Task; }
    /// <summary>Offer one plain action on the use key while he is in the chair.</summary>
    public Task Press(string label) { var t = new TaskCompletionSource(); _press = (label, t); return t.Task; }
    public void Withdraw() { _press?.done.TrySetCanceled(); _press = null; _ask = null; if (Active) Hud.I.NoPrompt(); }
    /// <summary>Do whatever the chair is offering (scripted playthroughs).</summary>
    public void UseNow() => _auto = true;
    bool _auto;

    /// <summary>Close every guard and set the switches back.</summary>
    public async void ResetSwitches() { await Over(0.6f, k => { for (int i = 0; i < 2; i++) { _guardAt[i] = Mathf.Min(_guardAt[i], 1 - k); _switchAt[i] = Mathf.Min(_switchAt[i], 1 - k); } Pose(); }); }
    /// <summary>Engine lever, 0 to 1.</summary>
    public float Lever { get => _leverAt; set { _leverAt = value; Pose(); } }

    async void DoAsk(Ask a)
    {
        a.Busy = true; Hud.I.NoPrompt(); int i = a.Which;
        var hand = _chair.At(i == 0 ? "hand_launch" : "hand_cross"); LookTo(hand.Origin, 1f); Noah.I.Hand.Reach(hand, a.Lifted ? "press" : "pinch");
        await Over(0.45f, _ => { });
        if (!a.Lifted) { Sfx.I.Play("switch_guard"); await Over(0.5f, k => { _guardAt[i] = Ease(k); Pose(); }); a.Lifted = true; await Over(0.25f, _ => { }); a.Busy = false; return; }
        Sfx.I.Play("switch_throw"); await Over(0.16f, k => { _switchAt[i] = k; Pose(); });
        await Over(0.7f, _ => { }); Noah.I.Hand.Rest(); LookFree(); if (_ask == a) _ask = null; a.Done.TrySetResult();
    }

    /// <summary>Ease his gaze towards a point. Strength 0 to 1.</summary>
    public void LookTo(Vector3 world, float strength) { var l = (_chair.GlobalTransform * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(_turn)), _eye)).AffineInverse() * world; _aimAt = new Vector2(Mathf.Atan2(-l.X, -l.Z), Mathf.Atan2(l.Y, new Vector2(l.X, l.Z).Length())); _aimPull = strength; }
    public void LookAhead(float strength = 0.6f, float pitch = 0.02f) { _aimAt = new Vector2(0, pitch); _aimPull = strength; }
    public void LookFree() => _aimPull = 0;

    public override void _Input(InputEvent e)
    {
        if (Active && !Suspended && e is InputEventMouseMotion m && Input.MouseMode == Input.MouseModeEnum.Captured && _aimPull < 0.9f)
            _look = new Vector2(Mathf.Clamp(_look.X - m.Relative.X * 0.0019f, -2.5f, 2.5f), Mathf.Clamp(_look.Y - m.Relative.Y * 0.0019f, -1.05f, 1.25f));
    }

    public override void _Process(double delta)
    {
        if (Suspended) return;
        float d = (float)delta;
        if (Active)
        {
            var s = Input.GetVector("look_left", "look_right", "look_up", "look_down"); if (s.LengthSquared() > 0.001f) _look = new Vector2(Mathf.Clamp(_look.X - s.X * d * 2.2f, -2.5f, 2.5f), Mathf.Clamp(_look.Y - s.Y * d * 1.6f, -1.05f, 1.25f));
            if (_aimPull > 0) _look = _look.Lerp(_aimAt, 1 - Mathf.Exp(-d * 5f * _aimPull));
            ViewAt = SeatEye();
        }
        bool was = Active; base._Process(delta);
        if (was && !Active) { Locked = false; Stood(); }
        if (!Active || !Settled) { _auto = false; return; }
        bool use = Input.IsActionJustPressed("use") || _auto; _auto = false;
        if (_ask is { Busy: false } a) { Hud.I.Prompt("E", a.Lifted ? a.Throw : a.Lift); if (use) DoAsk(a); }
        else if (_ask == null && _press is { } p) { Hud.I.Prompt("E", p.label); if (use) { _press = null; Hud.I.NoPrompt(); p.done.TrySetResult(); } }
        else if (_ask == null) Hud.I.NoPrompt();
        if (!Strapped && Input.IsActionJustPressed("cancel")) Rise();
    }
}
