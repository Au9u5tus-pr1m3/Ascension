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
    const float EyeHeight = 1.66f;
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
        Hand = new Hand(); Eye.AddChild(Hand); Lamp = new BodyLamp(); Eye.AddChild(Lamp); Body = new NoahBody { Name = "Body", Visible = false }; AddChild(Body);
        _yaw = Rotation.Y; Rotation = Vector3.Zero;
        if (!Shot.I.Active) Input.MouseMode = Input.MouseModeEnum.Captured;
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
            return new Transform3D(basis, GlobalTransformInterpolatedOrigin + new Vector3(0, EyeHeight + b, 0) + basis.X * s + tr);
        }
    }
    Vector3 GlobalTransformInterpolatedOrigin => IsInsideTree() ? GetGlobalTransformInterpolated().Origin : Position;

    public void Take(Station s) { _station = s; _vel = Vector3.Zero; }
    public void Give(Station s) { if (_station == s) _station = null; }
    public bool HasControl => _station == null && CanMove;

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m && _station == null && CanLook && Input.MouseMode == Input.MouseModeEnum.Captured)
        { float k = _sens * Settings.Look; _yaw -= m.Relative.X * k; _pitch = Mathf.Clamp(_pitch - m.Relative.Y * k * (Settings.InvertY ? -1 : 1), -1.45f, 1.45f); }
    }

    /// <summary>Set by scripted playthroughs to walk without a keyboard.</summary>
    public Vector2? Drive; public bool DriveHurry;

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        var i = HasControl ? Drive ?? Input.GetVector("left", "right", "fwd", "back") : Vector2.Zero;
        bool run = DriveHurry || Input.IsActionPressed("hurry");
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
            if (_stride > stride) { _stride = 0; Step(run); }
        }
        _lean = Mathf.Lerp(_lean, -i.X * 0.008f, 1 - Mathf.Exp(-d * 4));
    }

    /// <summary>What the floor sounds like here; modules set this.</summary>
    public string FloorKind = "metal";
    void Step(bool run) => Sfx.I.Play("step_" + FloorKind, run ? -5 : -9, (float)GD.RandRange(0.94, 1.06));

    public override void _Process(double delta)
    {
        float d = (float)delta;
        var stick = Input.GetVector("look_left", "look_right", "look_up", "look_down");
        if (_station == null && CanLook && stick.LengthSquared() > 0.001f) { _yaw -= stick.X * d * 2.6f; _pitch = Mathf.Clamp(_pitch - stick.Y * d * 1.9f, -1.45f, 1.45f); }
        if (_station == null) { Eye.GlobalTransform = EyeHome; Eye.Fov = Mathf.Lerp(Eye.Fov, BaseFov, 1 - Mathf.Exp(-d * 6)); }
        Aim();
    }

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
            else { Hud.I.Prompt(Input.GetConnectedJoypads().Count > 0 && _pad ? "A" : "E", best.Label); if (best.Hand is { } h) Hand.Reach(h); }
        }
        if (_aim != null && Input.IsActionJustPressed("use")) { var u = _aim; _aim = null; Hud.I.NoPrompt(); u.Used?.Invoke(); }
    }
    bool _pad;
    public override void _Input(InputEvent e) { if (e is InputEventJoypadButton || e is InputEventJoypadMotion { AxisValue: > 0.4f or < -0.4f }) _pad = true; else if (e is InputEventKey) _pad = false; }
    /// <summary>Use whatever Noah is looking at (scripted playthroughs).</summary>
    public bool UseNow() { if (_aim == null) return false; var u = _aim; _aim = null; Hud.I.NoPrompt(); u.Used?.Invoke(); return true; }
    public UsePoint? Aimed => _aim;
}

/// <summary>
/// Noah's right hand: pale plates over dark joints. Rests out of sight and reaches to what he touches.
/// The fingers and forearm belong to <see cref="HandRig"/>; this decides where the hand goes.
/// </summary>
public partial class Hand : Node3D
{
    HandRig _rig = null!; Transform3D? _target; float _reach; Transform3D _shown;
    static readonly Transform3D Hidden = new(Basis.FromEuler(new Vector3(-0.5f, 0.3f, 0.1f)), new Vector3(0.34f, -0.55f, -0.32f));
    static readonly Dictionary<string, string> Also = new() { ["press"] = "point", ["touch"] = "rest_on" };

    public override void _Ready() { _rig = new HandRig(); AddChild(_rig); _shown = Hidden; Transform = Hidden; Visible = false; }
    /// <summary>Reach for a place in the world. The marker's -Z points along the fingers, +Y is the back of the hand.</summary>
    public void Reach(Transform3D world, string pose = "rest_on") { _target = world; Pose(pose); }
    public void Rest() { _target = null; Pose("rest"); }
    public void Pose(string pose) => _rig.Pose(Also.TryGetValue(pose, out var p) ? p : pose);
    /// <summary>A push or squeeze on top of the pose, 0 to 1.</summary>
    public float Press { get => _rig.Press; set => _rig.Press = value; }
    /// <summary>True once the hand has arrived.</summary>
    public bool There => _reach > 0.98f;

    public override void _Process(double delta)
    {
        float d = (float)delta; _reach = Mathf.MoveToward(_reach, _target == null ? 0 : 1, d * 2.6f);
        Visible = _reach > 0.01f; if (!Visible) return;
        float k = _reach * _reach * (3 - 2 * _reach);
        if (_target is { } w) _shown = (GetParentNode3D().GlobalTransform.AffineInverse() * w).Orthonormalized();
        Transform = Hidden.InterpolateWith(_shown, k);
    }
}
