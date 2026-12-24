using Godot;

namespace Ascension;

/// <summary>
/// The player: Noah, in first person. Walks, looks, uses things. Weight comes from sound, a slight
/// sway and slow starts and stops, never from a shaking camera.
/// </summary>
public partial class Noah : CharacterBody3D
{
    public static Noah I { get; private set; } = null!;
    public Camera3D Eye { get; private set; } = null!;
    public Hand Hand { get; private set; } = null!;
    /// <summary>His whole body: stances, both hands, head and eyes.</summary>
    public NoahBody Body { get; private set; } = null!;
    /// <summary>Third person: the camera follows over his right shoulder. Key C.</summary>
    public bool Behind { get; set; }
    public BodyLamp Lamp { get; private set; } = null!;
    public float BaseFov = 64;
    public bool CanMove = true, CanLook = true;
    /// <summary>Lets story code stop Noah using things.</summary>
    public bool CanUse = true;
    /// <summary>Camera shake in metres, set by engines and the gate.</summary>
    public float Tremor;
    const float EyeHeight = NoahBody.EyeHeight;
    /// <summary>The place he is walking on: pull in m/s², and how fast he goes. A landing changes these on the way down and puts them back.</summary>
    public float Gravity = 9.8f, WalkSpeed = 1.75f, HurrySpeed = 3.3f;
    /// <summary>How far down he still finds the floor without leaving it, in metres.</summary>
    public float StepSnap { get => FloorSnapLength; set => FloorSnapLength = value; }
    /// <summary>Acceleration on top of gravity, in m/s², every physics step: a jet upwards, a wind from the side.</summary>
    public Vector3 Push;
    /// <summary>True while neither foot has ground under it. A bump in the floor does not count.</summary>
    public bool Airborne => _air > 0.12f;
    float _air;
    float _yaw, _pitch, _bob, _stride, _lean; Vector3 _vel; Station? _station; UsePoint? _aim; Node3D _head = null!; readonly FastNoiseLite _n = new() { Frequency = 1.1f };
    /// <summary>Metres walked, for tests.</summary>
    public float Walked { get; private set; }
    float _sens = 0.0021f;

    public override void _EnterTree() => I = this;

    public override void _Ready()
    {
        CollisionLayer = 2; CollisionMask = 1; FloorSnapLength = 0.3f; FloorMaxAngle = Mathf.DegToRad(50);
        AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = 0.24f, Height = 1.72f }, Position = new Vector3(0, 0.87f, 0) });
        _head = new Node3D { Position = new Vector3(0, EyeHeight, 0) }; AddChild(_head);
        Eye = new Camera3D { Fov = BaseFov, Near = 0.035f, Far = 120000f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(Eye); Eye.TopLevel = true; Eye.MakeCurrent();
        Eye.AddChild(new AudioListener3D());
        Hand = new Hand(); Eye.AddChild(Hand); Lamp = new BodyLamp(); Eye.AddChild(Lamp); Body = new NoahBody { Name = "Body", Visible = false }; AddChild(Body); Eye.CullMask &= ~BowMirror.Seen;      // what only the floor of the bridge may show, such as his own head
        Body.Stepped += (left, at, hard) => { if (NoahBody.Real && Body.Stance == "") Step(hard > 0.8f, hard); }; if (!InputMap.HasAction("behind")) { InputMap.AddAction("behind"); InputMap.ActionAddEvent("behind", new InputEventKey { PhysicalKeycode = Key.C }); InputMap.ActionAddEvent("behind", new InputEventJoypadButton { ButtonIndex = JoyButton.RightStick }); }
        if (Shot.I.Arg("over") != "") AddChild(new OverTour { Name = "OverTour" }); if (Shot.I.Arg("ashore") != "") AddChild(new NoahAshore { Name = "Ashore" }); Behind = Shot.I.Arg("behind") != "";      // --behind 1 starts with the camera over his shoulder
        _yaw = Rotation.Y; Rotation = Vector3.Zero;
        if (!Shot.I.Active) Pointer.Mode = Input.MouseModeEnum.Captured;
    }

    /// <summary>Put Noah somewhere, facing along a yaw in degrees (0 is the bow).</summary>
    public void Place(Vector3 at, float yawDeg, float pitchDeg = 0) { GlobalPosition = at; _yaw = Mathf.DegToRad(yawDeg); _pitch = Mathf.DegToRad(pitchDeg); _vel = Vector3.Zero; ResetPhysicsInterpolation(); }
    public Vector2 Look { get => new(_yaw, _pitch); set { _yaw = value.X; _pitch = Mathf.Clamp(value.Y, -1.45f, 1.45f); } }

    /// <summary>Where the eye rests when Noah has control.</summary>
    public Transform3D EyeHome
    {
        get
        {
            var basis = Basis.FromEuler(new Vector3(_pitch, _yaw, _lean));
            float b = Mathf.Sin(_bob * Mathf.Tau) * 0.012f, s = Mathf.Sin(_bob * Mathf.Pi) * 0.010f;
            float t = (float)Time.GetTicksMsec() * 0.001f; var tr = Tremor > 0.0001f ? new Vector3(_n.GetNoise2D(t * 9, 0), _n.GetNoise2D(t * 9, 50), _n.GetNoise2D(t * 7, 90)) * Tremor : Vector3.Zero;
            // a neck, not a pole: looking down brings the eyes forward and lower
            var nod = new Basis(Vector3.Up, _yaw) * Nod(_pitch); var own = new Transform3D(basis, GlobalTransformInterpolatedOrigin + new Vector3(0, EyeHeight + b, 0) + basis.X * s + nod + tr); return _outside <= 0.001f ? own : own.InterpolateWith(Outside(basis, tr), _outside * _outside * (3 - 2 * _outside));
        }
    }
    /// <summary>How far his eyes travel when he bows or lifts his head: they turn about the root of his neck, a hand's breadth behind and below them.</summary>
    public static Vector3 Nod(float pitch) { float a = pitch < 0 ? -pitch * 0.82f : -pitch * 0.35f, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector3(0, 0.155f * c - 0.095f * s - 0.155f, -(0.095f * c + 0.155f * s - 0.095f)); }
    float _outside, _room = 1, _aside = 1; readonly SphereShape3D _ball = new() { Radius = 0.13f }, _bead = new() { Radius = 0.085f };
    /// <summary>The camera behind him: over his right shoulder, and as far back as the room lets it.</summary>
    Transform3D Outside(Basis look, Vector3 shake) { var head = GlobalTransformInterpolatedOrigin + new Vector3(0, 1.60f, 0); var side = new Basis(Vector3.Up, _yaw).X; var pivot = head + side * (Aside * _aside) + new Vector3(0, 0.07f, 0); return new Transform3D(look, pivot + look.Z * (Off * _room) + shake); }
    const float Aside = 0.42f;
    /// <summary>How far the camera stands behind him. In the ship close at his shoulder, as Praj asked on 24 Dec 2026 ("can we have this angle inside the ship"): his back fills the left third and he looks past his own ear.
    /// On the ground it stands off twice as far, so that the land is seen and not only the man.</summary>
    public float Off = Near; public const float Near = 0.84f, Far = 1.85f;
    void Room(float d)
    {
        // how far the way is free: first out past the shoulder, then back. It comes in at once and goes out slowly
        _outside = Mathf.MoveToward(_outside, Behind ? 1 : 0, d / 0.45f); if (_outside <= 0 || !IsInsideTree()) { _room = _aside = 1; return; } float Free(Vector3 from, Vector3 way) { var q = new PhysicsShapeQueryParameters3D { Shape = _ball, Transform = new Transform3D(Basis.Identity, from), Motion = way, CollisionMask = 1, Exclude = [GetRid()] }; var o = GetWorld3D().DirectSpaceState.CastMotion(q); return o.Length > 0 ? o[0] : 1; }
        var head = GlobalTransformInterpolatedOrigin + new Vector3(0, 1.67f, 0); var side = new Basis(Vector3.Up, _yaw).X; float a = Free(head, side * Aside); _aside = a < _aside ? a : Mathf.Lerp(_aside, a, 1 - Mathf.Exp(-d * 4)); float r = Free(head + side * (Aside * _aside), Basis.FromEuler(new Vector3(_pitch, _yaw, 0)).Z * Off); _room = r < _room ? r : Mathf.Lerp(_room, r, 1 - Mathf.Exp(-d * 3.5f));
        // a cast does not see what it begins in, a closing gate or a turning ring: so look once more at the place itself, and come nearer until it is free
        for (int i = 0; i < 6 && _room > 0.05f; i++) { var q = new PhysicsShapeQueryParameters3D { Shape = _bead, Transform = new Transform3D(Basis.Identity, Outside(Basis.FromEuler(new Vector3(_pitch, _yaw, 0)), Vector3.Zero).Origin), CollisionMask = 1, Exclude = [GetRid()] }; if (GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count == 0) break; _room *= 0.7f; }
    }
    Vector3 GlobalTransformInterpolatedOrigin => IsInsideTree() ? GetGlobalTransformInterpolated().Origin : Position;

    public void Take(Station s) { _station = s; _vel = Vector3.Zero; }
    public void Give(Station s) { if (_station == s) _station = null; }
    public bool HasControl => _station == null && CanMove;
    /// <summary>True while a job, a chair or a table has his eyes.</summary>
    public bool AtStation => _station != null;

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m && _station == null && CanLook && Pointer.Mode == Input.MouseModeEnum.Captured)
        { float k = _sens * Settings.Look; _yaw -= m.Relative.X * k; _pitch = Mathf.Clamp(_pitch - m.Relative.Y * k * (Settings.InvertY ? -1 : 1), -1.45f, 1.45f); }
    }

    /// <summary>Set by scripted playthroughs to walk without a keyboard.</summary>
    public Vector2? Drive; public bool DriveHurry;

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        var i = HasControl ? Drive ?? Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")) : Vector2.Zero;
        bool run = DriveHurry || Input.IsActionPressed(Nm.Of("hurry"));
        var want = new Basis(Vector3.Up, _yaw) * new Vector3(i.X, 0, i.Y) * (run ? HurrySpeed : WalkSpeed);
        // in the air his legs have nothing to push against, so he keeps most of the way he had
        float k = 1 - Mathf.Exp(-d * (Airborne ? 0.8f : want.LengthSquared() > _vel.LengthSquared() ? 7f : 10f));
        _vel = _vel.Lerp(want, k) + new Vector3(Push.X, 0, Push.Z) * d;
        bool lift = Push.Y > Gravity; float fall = IsOnFloor() && !lift ? -0.5f : (IsOnFloor() ? 0 : Velocity.Y) + (Push.Y - Gravity) * d;
        Velocity = new Vector3(_vel.X, fall, _vel.Z); _air = IsOnFloor() && !lift ? 0 : _air + d;
        var before = GlobalPosition; MoveAndSlide();
        float moved = new Vector2(GlobalPosition.X - before.X, GlobalPosition.Z - before.Z).Length(); Walked += moved;
        if (moved > 0.0005f && !Airborne)
        {
            float stride = run ? 1.05f : 0.78f; _stride += moved; _bob += moved / (stride * 2);
            if (_stride > stride) { _stride = 0; if (!NoahBody.Real) Step(run); }
        }
        _lean = Mathf.Lerp(_lean, -i.X * 0.008f, 1 - Mathf.Exp(-d * 4));
    }

    /// <summary>What the floor sounds like here; modules set this.</summary>
    public string FloorKind = "metal";
    void Step(bool run, float hard = 0.5f) => Sfx.I.Play("step_" + FloorKind, run ? -7.5f : Mathf.Lerp(-17, -10.5f, Mathf.Clamp(hard * 1.6f, 0, 1)), (float)GD.RandRange(0.94, 1.06));

    public override void _Process(double delta)
    {
        float d = (float)delta;
        var stick = Input.GetVector(Nm.Of("look_left"), Nm.Of("look_right"), Nm.Of("look_up"), Nm.Of("look_down"));
        if (_station == null && CanLook && stick.LengthSquared() > 0.001f) { _yaw -= stick.X * d * 2.6f; _pitch = Mathf.Clamp(_pitch - stick.Y * d * 1.9f, -1.45f, 1.45f); }
        if (HasControl && Input.IsActionJustPressed(Nm.Of("behind"))) Behind = !Behind; Room(d); _busy = _station == null ? 0 : _busy + d;
        if (_station == null) { Eye.GlobalTransform = EyeHome; Eye.Fov = Mathf.Lerp(Eye.Fov, BaseFov, 1 - Mathf.Exp(-d * 6)); }
        // from outside he is seen whole; at a job, once the camera has come in, only the arm that works
        // pressed against a wall, the camera looks past him and not through him: he fades as it comes close, and comes back as it draws off
        float near = Eye.GlobalPosition.DistanceTo(Body.Head.Origin); Body.Veil = _outside <= 0.001f || _station != null ? 0 : near < 0.34f ? 1 : Mathf.MoveToward(Body.Veil, 1 - Mathf.SmoothStep(0.40f, 0.68f, near), d * 6);
        if (NoahBody.Real && Body.Stance is "" or "stand") Body.Whole = Body.Stance == "stand" ? Body.Whole : _outside > 0 && _busy < 0.4f && Eye.GlobalPosition.DistanceTo(Body.Head.Origin) > 0.36f; Lamp.At = NoahBody.Real && _outside > 0.5f && _station == null ? new Transform3D(Basis.FromEuler(new Vector3(_pitch * 0.6f, _yaw, 0)), Body.Head.Origin) : null;
        Aim();
    }
    float _busy;

    void Aim()
    {
        if (_station != null || !CanUse) { if (_aim != null) { _aim = null; Hud.I.NoPrompt(); Hand.Rest(); } return; }
        UsePoint? best = null; float score = 0;
        var o = Eye.GlobalPosition; var f = -Eye.GlobalBasis.Z;
        foreach (var u in UsePoint.All)
        {
            if (!u.Available) continue;
            var target = u.Hand?.Origin ?? u.GlobalPosition + new Vector3(0, 1.2f, 0);
            float flat = new Vector2(u.GlobalPosition.X - GlobalPosition.X, u.GlobalPosition.Z - GlobalPosition.Z).Length();
            if (flat > u.Reach || Mathf.Abs(u.GlobalPosition.Y - GlobalPosition.Y) > 1.4f) continue;
            float dot = f.Dot((target - o).Normalized()); if (dot < 0.62f) continue;
            float s = dot - flat * 0.12f; if (s > score) { score = s; best = u; }
        }
        if (best != _aim)
        {
            _aim = best;
            if (best == null) { Hud.I.NoPrompt(); Hand.Rest(); }
            else { Hud.I.Prompt(Input.GetConnectedJoypads().Count > 0 && _pad ? "A" : "E", best.Label); if (best.Hand is { } h && !HandsFull && !(best.Label.StartsWith("Look") || best.Label.StartsWith("Watch"))) Hand.Reach(Fingertips(h)); else Hand.Rest(); }      // what he only looks at he does not put a hand in front of
        }
        if (_aim != null && Input.IsActionJustPressed(Nm.Of("use"))) { var u = _aim; _aim = null; Hud.I.NoPrompt(); u.Used?.Invoke(); }
    }
    /// <summary>His right hand carries something, so it does not reach for what he could use.</summary>
    public bool HandsFull;
    /// <summary>He reaches out to what he could use, and his fingertips stop at it. The marker lies on the thing; what a hand is told is where its wrist goes, a hand's length back. Told the marker itself, his fingers went through the wall.</summary>
    Transform3D Fingertips(Transform3D at)
    {
        var b = at.Basis.Orthonormalized(); var way = (at.Origin - Eye.GlobalPosition) with { Y = 0 }; if ((-b.Z).Dot(way) < -0.3f * way.Length()) b = new Basis(Vector3.Up, Mathf.Pi) * b;      // a marker laid the wrong way round would have him point at himself
        return new Transform3D(b, at.Origin + b.Z * 0.172f + b.Y * 0.030f);
    }
    bool _pad;
    public override void _Input(InputEvent e) { if (e is InputEventJoypadButton || e is InputEventJoypadMotion { AxisValue: > 0.4f or < -0.4f }) _pad = true; else if (e is InputEventKey) _pad = false; }
    /// <summary>Use whatever Noah is looking at (scripted playthroughs).</summary>
    public bool UseNow() { if (_aim == null) return false; var u = _aim; _aim = null; Hud.I.NoPrompt(); u.Used?.Invoke(); return true; }
    public UsePoint? Aimed => _aim;
}

/// <summary>
/// Noah's right hand, for jobs and stations: the calls are the same as ever, the arm is his own (<see cref="NoahBody"/>).
/// Until his body is there the old hand (<see cref="HandRig"/>) stands in.
/// </summary>
public partial class Hand : Node3D
{
    HandRig? _rig; Transform3D? _target; float _reach; Transform3D _shown = Hidden; static NoahBody? Body => NoahBody.Real ? Noah.I?.Body : null;
    static readonly Transform3D Hidden = new(Basis.FromEuler(new Vector3(-0.5f, 0.3f, 0.1f)), new Vector3(0.34f, -0.55f, -0.32f));
    static readonly Dictionary<string, string> Also = new() { ["press"] = "point", ["touch"] = "rest_on" };

    public override void _Ready() { Transform = Hidden; Visible = false; }
    HandRig Old { get { if (_rig == null) AddChild(_rig = new HandRig()); return _rig; } }
    /// <summary>Reach for a place in the world. The marker's -Z points along the fingers, +Y is the back of the hand.</summary>
    public void Reach(Transform3D world, string pose = "rest_on")
    {
        _target = world; if (Body is not { } b) { Pose(pose); return; } float x = (Noah.I.Eye.GlobalTransform.AffineInverse() * world.Origin).X; bool left = _left ? x < -0.02f : x < -0.20f; if (b.Stance != "") left = false; if (left != _left) { b.HandTo(_left, null, "rest", 0.4f); _left = left; } b.HandTo(_left, world, pose, 0.42f);
    }
    /// <summary>The same with the hand of your choice.</summary>
    public void With(bool left, Transform3D world, string pose, float seconds = 0.34f) { _target = world; if (Body is not { } b) { Pose(pose); return; } if (b.Stance != "") left = false; if (left != _left) { b.HandTo(_left, null, "rest", 0.2f); _left = left; } b.HandTo(_left, world, pose, seconds); }      // the hand he does not need any more is down before he leans over with the other one
    bool _left;
    public void Rest() { _target = null; if (Body is { } b) b.HandTo(_left, null, "rest", 0.45f); else if (_rig != null) Pose("rest"); }
    public void Pose(string pose) { if (Body is { } b) b.HandPose(_left, pose); else Old.Pose(Also.TryGetValue(pose, out var p) ? p : pose); }
    /// <summary>A push or squeeze on top of the pose, 0 to 1.</summary>
    public float Press { get => _press; set { _press = value; if (Body is { } b) b.HandPress(_left, value); else if (_rig != null) _rig.Press = value; } }
    float _press;
    /// <summary>True once the hand has arrived.</summary>
    public bool There => Body is { } b ? b.HandThere(_left) : _reach > 0.98f;

    public override void _Process(double delta)
    {
        if (Body != null) { Visible = false; return; }
        float d = (float)delta; _reach = Mathf.MoveToward(_reach, _target == null ? 0 : 1, d * 2.6f);
        Visible = _reach > 0.01f; if (!Visible) return;
        float k = _reach * _reach * (3 - 2 * _reach);
        if (_target is { } w) _shown = (GetParentNode3D().GlobalTransform.AffineInverse() * w).Orthonormalized();
        Transform = Hidden.InterpolateWith(_shown, k);
    }
}
