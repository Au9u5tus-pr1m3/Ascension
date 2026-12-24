using Godot;

namespace Ascension;

/// <summary>
/// The chair on the glass bridge. Noah sits, it turns to the bow, locks, and glides down its rail to the front glass
/// while the controls fold in around him. Everything the ship does in flight is ordered from here.
/// E sits and stands. A click works what the chair offers. The chair always carries him back before he stands, and comes when it is called.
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
    public string Readout { set { if (_read != null) { _read.Text = value; _read.Visible = value != ""; } } }
    /// <summary>Pushed back into the seat by the engines, or thrown forward by the jets: metres, + is back.</summary>
    public float Press { get; set; }

    readonly ArkModule _bridge; ArkModule _chair = null!; AnimatableBody3D _block = null!;
    Node3D? _seat, _armL, _armR, _dash, _lever; readonly Node3D?[] _guard = new Node3D?[2], _switch = new Node3D?[2];
    Label3D? _read; float _rail, _turn = 180, _fold; Vector2 _look, _aimAt; float _aimPull; bool _busy, _alone; float _leverAt; readonly float[] _guardAt = new float[2], _switchAt = new float[2]; readonly Basis[] _guard0 = { Basis.Identity, Basis.Identity }, _switch0 = { Basis.Identity, Basis.Identity };
    Vector3 _home, _front, _eye; float _out, _pressed; bool _hands;
    sealed class Ask { public int Which; public string Lift = "", Throw = ""; public bool Lifted, Busy; public TaskCompletionSource Done = new(); }
    Ask? _ask;
    (string label, TaskCompletionSource done)? _press;
    static NoahBody? Body => NoahBody.Real ? NoahBody.I : null;

    public Helm(ArkModule bridge) { _bridge = bridge; Name = "Helm"; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        _home = _bridge.Mark("chair_home")?.At.Origin ?? new(0, 0, -3.6f); _front = _bridge.Mark("chair_front")?.At.Origin ?? new(0, 0, -23.6f);
        _chair = ArkModule.Create("chair"); AddChild(_chair);
        _seat = _chair.Part("mv_seat"); _armL = _chair.Part("mv_arm_l"); _armR = _chair.Part("mv_arm_r"); _dash = _chair.Part("mv_dash"); _lever = _chair.Part("mv_lever");
        _guard[0] = _chair.Part("mv_guard_a"); _guard[1] = _chair.Part("mv_guard_b"); _switch[0] = _chair.Part("mv_switch_a"); _switch[1] = _chair.Part("mv_switch_b");
        for (int i = 0; i < 2; i++) { if (_guard[i] is { } g) _guard0[i] = g.Basis; if (_switch[i] is { } s) _switch0[i] = s.Basis; }
        _eye = _chair.Mark("eye")?.At.Origin ?? new(0, 1.33f, 0.1f);
        _block = new AnimatableBody3D { CollisionLayer = 1, SyncToPhysics = false }; _block.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.55f, Height = 1.6f }, Position = new Vector3(0, 0.8f, 0) }); _chair.AddChild(_block);
        if (_dash != null)
        {
            _read = new Label3D { Font = Hud.Mono, FontSize = 40, PixelSize = 0.00042f, Modulate = Hud.Amber, OutlineSize = 0, Text = "", Shaded = false, DoubleSided = false, HorizontalAlignment = HorizontalAlignment.Center, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
            _dash.AddChild(_read); _read.Visible = false; _read.PixelSize = 0.00056f; _read.Position = new Vector3(0, 0.389f, -0.207f); _read.RotationDegrees = new Vector3(-34, 0, 0);      // on a small plate that hangs in front of the bar of the screens, where he can read it
            var plate = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.30f, 0.036f, 0.006f) }, MaterialOverride = Mats.Get("screen"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, 0, -0.0048f) }; _read.AddChild(plate);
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
        for (int i = 0; i < 2; i++) { if (_guard[i] is { } g) g.Basis = _guard0[i] * new Basis(Vector3.Right, Mathf.DegToRad(-Lid * _guardAt[i])); if (_switch[i] is { } s) s.Basis = _switch0[i] * new Basis(Vector3.Right, Mathf.DegToRad(-46 * _switchAt[i])); }
        if (Active && Body is { Stance: "ride" } b) b.Carry(SeatAt);
    }

    Transform3D Frame0 => _chair.GlobalTransform * new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(_turn)), Vector3.Zero);
    /// <summary>The middle of the cushion, facing the way the seat faces.</summary>
    Transform3D SeatAt => Frame0 * new Transform3D(Basis.Identity, new Vector3(0, 0.53f, 0.02f));
    /// <summary>On his feet just in front of the seat, his back to it.</summary>
    Transform3D FeetAt => Frame0 * new Transform3D(Basis.Identity, new Vector3(0, 0.02f, -0.92f));
    /// <summary>A camera beside the rail that sees him sit down and stand up, with the stars behind.</summary>
    Transform3D SideAt { get { var at = _bridge.GlobalTransform * (_home + new Vector3(1.75f, 1.42f, 1.95f)); var to = _bridge.GlobalTransform * (_home + new Vector3(-0.05f, 0.96f, 0)); return new Transform3D(Basis.LookingAt(to - at, Vector3.Up), at); } }

    /// <summary>A wrist on the front end of an arm rest, the forearm along the leather behind it, the fingers over the round joint. side: -1 left, 1 right.</summary>
    Transform3D Leather(float side) => Frame0 * new Transform3D(new Basis(Vector3.Up, side * 0.10f) * new Basis(Vector3.Right, -0.16f) * new Basis(Vector3.Back, side * -0.10f), new Vector3(side * 0.422f, 0.866f, -0.165f));
    /// <summary>From one place for a hand to another, a little above both on the way, so that it does not drag over what lies between.</summary>
    static Transform3D Over(Transform3D a, Transform3D b, float k) { var t = a.Orthonormalized().InterpolateWith(b.Orthonormalized(), k); t.Origin.Y += 0.05f * Mathf.Sin(k * Mathf.Pi); return t; }

    /// <summary>Between his eyes and the camera beside the rail: out past his right temple and round the side of the chair. The straight way would lead through the back of the seat.</summary>
    Transform3D Round(float o) { var a = SeatEye(); var b = SideAt; var c = _bridge.GlobalTransform * (_home + new Vector3(1.35f, 1.62f, -1.25f)); float u = 1 - o; return new Transform3D(a.Basis.Orthonormalized().Slerp(b.Basis.Orthonormalized(), o), a.Origin * (u * u) + c * (2 * u * o) + b.Origin * (o * o)); }

    /// <summary>Noah's eye in the seat, turned by where he is looking.</summary>
    public Transform3D SeatEye()
    {
        var tr = Noah.I.Tremor > 0.0001f ? Shake() * Noah.I.Tremor : Vector3.Zero;
        // the head leans with the look, so turning to the side brings the view past the headrest
        var lean = new Vector3(-Mathf.Sin(_look.X) * 0.10f, 0, -0.03f + (1 - Mathf.Cos(_look.X)) * 0.04f + _pressed);
        return Frame0 * new Transform3D(Basis.FromEuler(new Vector3(_look.Y, _look.X, 0)), _eye + lean + tr);
    }
    readonly FastNoiseLite _n = new() { Frequency = 1f };
    Vector3 Shake() { float t = (float)Time.GetTicksMsec() * 0.001f; return new(_n.GetNoise2D(t * 11, 0), _n.GetNoise2D(t * 12, 50) * 1.3f, _n.GetNoise2D(t * 8, 90) * 0.6f); }

    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return (float)GetProcessDeltaTime(); }
    async Task Over(float seconds, Action<float> step)
    {
        float t = 0; while (t < 1) { float d = await Frame(); t = Mathf.Min(1, t + d / seconds * (Input.IsActionPressed(Nm.Of("confirm")) || Input.IsActionPressed(Nm.Of("hurry")) ? 3f : 1f) * (float)Say.Pace); step(t); }
    }
    static float Ease(float t) => t * t * t * (t * (t * 6 - 15) + 10);
    static float Soft(float t) => t * t * (3 - 2 * t);
    static float Part(float k, float a, float b) => Mathf.Clamp((k - a) / (b - a), 0, 1);

    /// <summary>Sit down and ride to the front glass. If the chair was left at the glass, it comes for him first.</summary>
    public async void Sit()
    {
        if (_busy || Active) return; if (_rail > 0.01f) { await Come(); if (Active || _busy) return; }
        _busy = true; Where = Spot.Moving; _look = new Vector2(0, -0.10f); _turn = 180; _rail = 0; _fold = 0; Pose(); Hud.I.NoPrompt();
        if (Body is { } b)
        {
            // seen from beside the rail: he turns his back to the seat, lets himself down, and is swung round to face the stars
            _out = 1; ViewAt = SideAt; Locked = true; Open(SideAt, 50, 1.5f); Pointer.Mode = Input.MouseModeEnum.Captured; b.Take("stand", FeetAt, 1.0f); await Over(1.15f, _ => { });
            b.Take("ride", SeatAt, 1.5f); await Over(0.55f, _ => { }); Hands(true); await Over(0.20f, _ => { }); Sfx.I.Play("chair_sit"); await Over(0.95f, _ => { });
            Sfx.I.Play("chair_turn"); const float Turn = 3.4f, In = 2.6f, There = 4.3f;      // the camera starts in while the chair is still coming round, so that he meets the stars with his own eyes
            await Over(Turn, k => { _turn = 180 * (1 - Ease(k)); _out = 1 - Soft(Part(k * Turn, In, There)); Pose(); }); Sfx.I.Play("chair_lock"); await Over(There - Turn, k => _out = 1 - Soft(Part(Turn + k * (There - Turn), In, There)));
        }
        else
        {
            _out = 0; ViewAt = SeatEye(); Locked = true; Open(ViewAt, 66, 1.7f); Pointer.Mode = Input.MouseModeEnum.Captured; Sfx.I.Play("chair_sit"); await Over(2.1f, _ => { });
            Sfx.I.Play("chair_turn"); await Over(3.5f, k => { _turn = 180 * (1 - Ease(k)); Pose(); }); Sfx.I.Play("chair_lock"); await Over(0.8f, _ => { });
        }
        _out = 0; bool arms = false; Sfx.I.Play("chair_glide", 0, 0.82f);
        await Over(5.6f, k => { _rail = Ease(k); if (k > 0.34f && !arms) { arms = true; Sfx.I.Play("chair_arms"); } _fold = Ease(Part(k, 0.34f, 0.76f)); Pose(); });
        Sfx.I.Play("chair_stop"); await Over(0.5f, _ => { });
        _busy = false; Where = Spot.Front; AtGlass?.Invoke();
    }

    /// <summary>Put Noah straight into the chair at the glass (loading a save, or a cut).</summary>
    public void SitNow()
    {
        if (Active) return; _turn = 0; _rail = 1; _fold = 1; _out = 0; Pose(); _look = Vector2.Zero; ViewAt = SeatEye(); Locked = true; Open(ViewAt, 66, 0.02f); Body?.Take("ride", SeatAt, 0.02f); Hands(true);
        Pointer.Mode = Input.MouseModeEnum.Captured; _busy = false; Where = Spot.Front; AtGlass?.Invoke();
    }

    /// <summary>Fold the controls away, ride back, turn, and only then stand up.</summary>
    public async void Rise()
    {
        if (_busy || !Active || Strapped) return; _busy = true; Where = Spot.Moving; Hud.I.NoPrompt(); Hud.I.Hint(""); LookFree();
        Sfx.I.Play("chair_arms", -2, 1.1f); Sfx.I.Play("chair_glide", 0, 0.95f);
        await Over(4.8f, k => { _rail = 1 - Ease(k); _fold = 1 - Ease(Part(k, 0, 0.35f)); Pose(); });
        Sfx.I.Play("chair_stop", -2); Sfx.I.Play("chair_turn", 0, 1.15f); var b = Body;
        await Over(3.0f, k => { _turn = 180 * Ease(k); if (b != null) _out = Soft(Part(k, 0.05f, 0.55f)); else _look = _look.Lerp(new Vector2(0, -0.06f), k * 0.1f); Pose(); });
        Sfx.I.Play("chair_sit", -4, 1.1f);
        if (b != null) { b.Take("stand", FeetAt, 1.5f); await Over(0.45f, _ => { }); Hands(false); await Over(1.15f, _ => { }); } else Hands(false);
        Noah.I.Place(_bridge.GlobalTransform * (_home + new Vector3(0, 0.02f, 0.94f)), 180, -3);
        Where = Spot.Back; _busy = false; Close();
    }
    protected override void Closing() { Seconds = Body != null ? 1.0f : 1.2f; }
    public void Stood() { Body?.Free(0.3f); StoodUp?.Invoke(); }

    /// <summary>The empty chair comes back along its rail to where he can sit.</summary>
    async Task Come()
    {
        if (_alone) return; _alone = true; Where = Spot.Moving; Hud.I.NoPrompt(); float r = _rail, f = _fold, t = _turn; Sfx.I.At("chair_glide", _chair, 0, 1.1f);
        await Over(Mathf.Max(1f, 4.2f * r), k => { _rail = r * (1 - Ease(k)); _fold = f * (1 - Ease(Part(k, 0, 0.4f))); _turn = Mathf.Lerp(t, 180, Ease(Part(k, 0.45f, 1))); Pose(); }); Sfx.I.At("chair_stop", _chair); Where = Spot.Back; _alone = false;
    }
    /// <summary>What the chair offers to a man standing near it.</summary>
    public string Offer => _rail > 0.01f ? "Call the chair" : "Take the chair";
    /// <summary>Send the empty chair to the glass, as if it had been left there (tests).</summary>
    public void Leave() { if (Active) return; _rail = 1; _turn = 0; _fold = 1; Where = Spot.Front; Pose(); }

    void Hands(bool on) { _hands = on; if (!on && Body is { } b) { b.HandTo(true, null); b.HandTo(false, null); } }

    /// <summary>Ask Noah to lift a guard and throw the switch under it. 0 is launch, 1 is crossing. Completes when thrown.</summary>
    public Task Switch(int which, string lift, string thr) { _ask = new Ask { Which = which, Lift = lift, Throw = thr }; return _ask.Done.Task; }
    /// <summary>Offer one plain action while he is in the chair.</summary>
    public Task Offered(string label) { var t = new TaskCompletionSource(); _press = (label, t); return t.Task; }
    public void Withdraw() { _press?.done.TrySetCanceled(); _press = null; _ask = null; if (Active) Hud.I.NoPrompt(); }
    /// <summary>Do whatever the chair is offering (scripted playthroughs).</summary>
    public void UseNow() => _auto = true;
    bool _auto;

    /// <summary>Close every guard and set the switches back.</summary>
    public async void ResetSwitches() { await Over(0.6f, k => { for (int i = 0; i < 2; i++) { _guardAt[i] = Mathf.Min(_guardAt[i], 1 - k); _switchAt[i] = Mathf.Min(_switchAt[i], 1 - k); } Pose(); }); }
    /// <summary>Engine lever, 0 to 1.</summary>
    public float Lever { get => _leverAt; set { _leverAt = value; Pose(); } }

    /// <summary>Hands are placed by the wrist, but what touches a thing is the palm or a fingertip. at is the thing (fingers along -Z), tip the spot on it, down how far the fingers point down,
    /// along and back how far that part of the hand lies from the wrist: towards the fingers, and below the back of the hand.</summary>
    static Transform3D Tips(Transform3D at, Vector3 tip, float down, float along, float back) { var b = at.Basis.Orthonormalized() * new Basis(Vector3.Right, -down); return new Transform3D(b, at * tip + b.Z * along + b.Y * back); }
    /// <summary>How far a cover opens, in degrees, and where on that way its spring takes it out of his fingers.</summary>
    const float Lid = 106, Over_ = 0.56f;
    /// <summary>The way the panel under the switches lies: turned in to him and tilted up.</summary>
    static readonly Basis Panel = new Basis(Vector3.Up, Mathf.DegToRad(8)) * new Basis(Vector3.Right, Mathf.DegToRad(16));
    /// <summary>A sprung lid: past its middle it goes over by itself, strikes its stop and shivers once.</summary>
    static float Spring(float k) => 1 - Mathf.Exp(-5.2f * k) * Mathf.Cos(k * 9.4f);
    /// <summary>His forefinger over a switch, about to push it.</summary>
    Transform3D Ready(int i) => Tips(_chair.At(i == 0 ? "hand_launch" : "hand_cross"), Panel * new Vector3(0, 0.020f, 0.030f), 0.46f, 0.186f, 0.012f);
    async void DoAsk(Ask a)
    {
        a.Busy = true; Hud.I.NoPrompt(); int i = a.Which;
        var hand = _chair.At(i == 0 ? "hand_launch" : "hand_cross"); LookTo(hand.Origin, 1f);
        // finger and thumb take the lip at the near edge of the cover and lift it; past the middle the spring has it. Then the forefinger pushes the switch and stays on it as it goes
        var edge = Panel * new Vector3(0, -0.042f, 0.052f); var knob = Panel * new Vector3(0, -0.012f, 0.016f);
        Vector3 Swung(Node3D? about, Vector3 at, float deg) { if (about == null) return at; var o = hand.AffineInverse() * about.GlobalPosition; return o + new Basis(Panel.X.Normalized(), Mathf.DegToRad(deg)) * (at - o); }
        void Lift(float k) => Noah.I.Hand.Reach(Tips(hand, Swung(_guard[i], edge, -Lid * k), 0.42f - 0.30f * k, 0.116f, 0.078f), "pinch");
        void Push(float k) => Noah.I.Hand.Reach(Tips(hand, Swung(_switch[i], knob, -46 * k), 0.50f, 0.186f, 0.012f), "press");
        if (a.Lifted) Push(0); else Lift(0); await Over(0.45f, _ => { });
        if (!a.Lifted)
        {
            await Over(0.40f, k => { _guardAt[i] = Over_ * Soft(k); Pose(); Lift(_guardAt[i]); }); Sfx.I.Play("switch_guard"); a.Lifted = true; var from = Tips(hand, Swung(_guard[i], edge, -Lid * Over_), 0.42f - 0.30f * Over_, 0.116f, 0.078f);
            await Over(0.42f, k => { _guardAt[i] = Over_ + (1 - Over_) * Spring(k); Pose(); Noah.I.Hand.Reach(Over(from, Ready(i), Soft(k)), "press"); }); a.Busy = false; return;
        }
        Sfx.I.Play("switch_throw"); await Over(0.16f, k => { _switchAt[i] = k; Pose(); Push(k); });
        await Over(0.7f, _ => { }); Noah.I.Hand.Rest(); LookFree(); if (_ask == a) _ask = null; a.Done.TrySetResult();
    }

    /// <summary>Ease his gaze towards a point. Strength 0 to 1.</summary>
    public void LookTo(Vector3 world, float strength) { var l = (Frame0 * new Transform3D(Basis.Identity, _eye)).AffineInverse() * world; _aimAt = new Vector2(Mathf.Atan2(-l.X, -l.Z), Mathf.Atan2(l.Y, new Vector2(l.X, l.Z).Length())); _aimPull = strength; }
    public void LookAhead(float strength = 0.6f, float pitch = 0.02f) { _aimAt = new Vector2(0, pitch); _aimPull = strength; }
    public void LookFree() => _aimPull = 0;

    public override void _Input(InputEvent e)
    {
        if (Active && !Suspended && _out < 0.5f && e is InputEventMouseMotion m && Pointer.Mode == Input.MouseModeEnum.Captured && _aimPull < 0.9f)
            _look = new Vector2(Mathf.Clamp(_look.X - m.Relative.X * 0.0019f * Settings.Look, -2.5f, 2.5f), Mathf.Clamp(_look.Y - m.Relative.Y * 0.0019f * Settings.Look * (Settings.InvertY ? -1 : 1), -1.05f, 1.25f));
    }

    public override void _Process(double delta)
    {
        if (Suspended) return;
        float d = (float)delta; _pressed = Mathf.Lerp(_pressed, Press, 1 - Mathf.Exp(-d * 2.2f));
        if (Active)
        {
            var s = Pads.Look; if (s.LengthSquared() > 0.0001f && Outside.I is not { On: true }) _look = new Vector2(Mathf.Clamp(_look.X - s.X * d * 2.2f, -2.5f, 2.5f), Mathf.Clamp(_look.Y - s.Y * d * 1.6f, -1.05f, 1.25f));
            if (_aimPull > 0) _look = _look.Lerp(_aimAt, 1 - Mathf.Exp(-d * 5f * _aimPull));
            float o = Mathf.Clamp(_out, 0, 1); ViewAt = o <= 0 ? SeatEye() : o >= 1 ? SideAt : Round(o); ViewFov = Mathf.Lerp(66 + Wide, 50, o);
            if (_hands && Body is { } hb)
            {
                // his arms lie on the leather. The controls stand folded out beside the chair at first, the lever beside and behind his hip: reaching for it there took his arm through his own side
                float near = Soft(Part(_fold, 0.62f, 0.98f)); hb.HandTo(true, Over(Leather(-1), Tips(_chair.At("hand_lever"), new Vector3(0, -0.004f, -0.006f), 0.20f, 0.080f, 0.034f), near), near > 0.55f ? "lever" : "rest_on", 0.62f);
                if (_ask is { Lifted: true, Busy: false } open) hb.HandTo(false, Ready(open.Which), "press", 0.5f);      // the cover is up and he waits with a finger over the switch
                else if (_ask is not { Busy: true }) hb.HandTo(false, Over(Leather(1), Frame0 * new Transform3D(new Basis(Vector3.Up, 0.06f), new Vector3(0.345f, 0.862f, -0.20f)), near), "rest_on", 0.62f);
            }
        }
        bool was = Active; base._Process(delta);
        if (Active && Body is { } bo) bo.Whole = Cam.GlobalPosition.DistanceTo(bo.Head.Origin) > 0.34f;
        if (was && !Active) { Locked = false; Stood(); }
        if (!Active || !Settled) { _auto = false; return; }
        // while he looks at the ship from outside, his hands and feet stay where they are
        bool here = Outside.I is not { On: true } && !Choose.IsOpen, act = here && (Pads.Fresh("grab") || Pads.Fresh("confirm")) || _auto, stand = here && Pads.Fresh("leave"); _auto = false;
        if (_ask is { Busy: false } a) { Hud.I.Prompt(Hud.Click, a.Lifted ? a.Throw : a.Lift); if (act) DoAsk(a); }
        else if (_ask == null && _press is { } p) { Hud.I.Prompt(Hud.Click, p.label); if (act) { _press = null; Hud.I.NoPrompt(); Pads.Spend(); p.done.TrySetResult(); } }
        else if (_ask == null) Hud.I.NoPrompt();
        Hud.I.Hint(Strapped || _ask is { Busy: true } ? "" : "[leave]  stand up");
        if (stand && !Strapped && _ask is not { Busy: true }) Rise();
    }
    /// <summary>Extra width of view while the ship leaps, in degrees.</summary>
    public float Wide { get; set; }
}
