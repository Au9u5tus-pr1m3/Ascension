using Godot;

namespace Ascension;

/// <summary>
/// The hands of the lab: two remote arms, the turning stage and the lamps. In the ship it drives the lab module
/// (<see cref="LabWindows"/>), which poses its own arms. Without a module it builds a glass-fronted chamber of its own.
/// All bench positions are in bench units, where the stage is about an eighth of a metre in radius; <see cref="Unit"/> scales them to the room.
/// </summary>
public partial class LabRig : Node3D
{
    sealed class Arm
    {
        public readonly Node3D[] Part = new Node3D[3]; public readonly Transform3D[] Rest = new Transform3D[3]; public Vector3 Elbow, TipDir; public float L1, L2, L3; public Vector3 At, Aim = Vector3.Down, Home, HomeAim; public bool Ok;
        public void Learn()
        {
            Ok = Part.All(p => p != null); if (!Ok) return; for (int i = 0; i < 3; i++) Rest[i] = Part[i].GlobalTransform; Vector3 a = Rest[0].Origin, b = Rest[1].Origin, c = Rest[2].Origin, tip = Far(Part[2], c); L1 = Mathf.Max(0.02f, a.DistanceTo(b)); L2 = Mathf.Max(0.02f, b.DistanceTo(c)); L3 = Mathf.Max(0.02f, c.DistanceTo(tip)); TipDir = (tip - c).Normalized(); Elbow = (b - (a + c) * 0.5f).Normalized(); Home = At = tip; HomeAim = Aim = TipDir;
        }
        static Vector3 Far(Node3D n, Vector3 from) { var best = from + Vector3.Down * 0.05f; float d = 0.02f; void Look(Node q) { if (q is MeshInstance3D { Mesh: { } mesh } m) { var bx = mesh.GetAabb(); for (int i = 0; i < 8; i++) { var p = m.GlobalTransform * bx.GetEndpoint(i); float e = p.DistanceTo(from); if (e > d) { d = e; best = p; } } var mid = m.GlobalTransform * bx.GetCenter(); if (best != from) best = from + (mid - from).Normalized() * d; } foreach (var c in q.GetChildren()) Look(c); } Look(n); return best; }
        static Quaternion Turn(Vector3 a, Vector3 b) { a = a.Normalized(); b = b.Normalized(); return a.Dot(b) < -0.9999f ? new Quaternion(Vector3.Up, Mathf.Pi) : new Quaternion(a, b).Normalized(); }
        /// <summary>Put the tip at a point, pointing along a direction, with the elbow kept on its own side.</summary>
        public void Pose()
        {
            if (!Ok) return; var a = Rest[0].Origin; var w = At - Aim * L3; var v = w - a; float d = Mathf.Clamp(v.Length(), Mathf.Abs(L1 - L2) + 0.01f, (L1 + L2) * 0.997f); v = v.Normalized(); w = a + v * d; float x = (L1 * L1 - L2 * L2 + d * d) / (2 * d), h = Mathf.Sqrt(Mathf.Max(0, L1 * L1 - x * x)); var pole = (Elbow - v * Elbow.Dot(v)).Normalized(); if (pole.LengthSquared() < 0.5f) pole = Vector3.Up; var b = a + v * x + pole * h;
            Part[0].GlobalTransform = new Transform3D(new Basis(Turn(Rest[1].Origin - Rest[0].Origin, b - a)) * Rest[0].Basis, a); Part[1].GlobalTransform = new Transform3D(new Basis(Turn(Rest[2].Origin - Rest[1].Origin, w - b)) * Rest[1].Basis, b); Part[2].GlobalTransform = new Transform3D(new Basis(Turn(TipDir, Aim)) * Rest[2].Basis, w); Tip = w + Aim * L3;
        }
        public Vector3 Tip;
    }

    readonly Arm _l = new(), _r = new(); Node3D? _stage; Transform3D _stageRest; readonly List<Light3D> _lamps = new(); readonly Dictionary<Light3D, float> _full = new(); Node3D _tool = null!, _turret = null!; readonly Node3D[] _heads = new Node3D[3]; SpotLight3D _heat = null!, _white = null!; MeshInstance3D _coil = null!, _slit = null!; float _turn; int _head = -1;
    /// <summary>Top of the turning stage, in world space, and which way the glass faces.</summary>
    public Transform3D StageAt { get; private set; }
    /// <summary>Where the right hand's tool should be, and which way it points.</summary>
    public Vector3 Want, WantAim = Vector3.Down; public bool Working;
    /// <summary>How far the stage has sunk (or risen, below 0).</summary>
    public float Sink;
    public float LampLevel = 1, HeatLevel, LightLevel;
    /// <summary>The working end of the tool in the right hand.</summary>
    public Vector3 ToolTip => Hand + _aim * Head * Unit;
    Vector3 Hand => _lab?.Tip(false) ?? (_r.Ok ? _r.Tip : Want - _aim * Head * Unit);
    /// <summary>How much bigger the room is than the bench this was drawn for.</summary>
    public float Unit { get; private set; } = 1;
    /// <summary>From the grip to the working end of a tool.</summary>
    const float Head = 0.069f;
    readonly List<(Light3D l, float was)> _glint = new(); LabWindows? _lab; Vector3 _aim = Vector3.Down, _homeR, _homeL; ArkModule? _module; float _lampWas = -1;
    /// <summary>Set while the bench is open, so the ship keeps its hands off.</summary>
    public bool InUse { set { if (_lab == null) return; _lab.InUse = value; foreach (var (l, was) in _glint) if (IsInstanceValid(l)) l.LightSpecular = value ? was * 0.35f : was; if (!value) { _lab.Release(); _lab.Light(0, 1); _lab.Turn[0] = 5; _lampWas = -1; } } }
    /// <summary>Where a sample goes when it leaves the stage, in world space, or null when there is no port to be seen.</summary>
    public Vector3? Port(Core.Survey.Place where) { string n = where switch { Core.Survey.Place.CradleA => "port_cradle_a", Core.Survey.Place.CradleB => "port_cradle_b", Core.Survey.Place.Archive => "port_archive", _ => "port_furnace" }; return _module?.Mark(n) != null ? _module.At(n).Origin : null; }
    /// <summary>Drop the isolation shutter over the glass, or lift it.</summary>
    public void Seal(bool shut) => _lab?.Seal(0, shut);
    /// <summary>Close the left hand on something, or let go.</summary>
    public void Grip(bool closed) => _lab?.Grip(true, closed ? 0.85f : 0.1f);

    /// <summary>Use the ship's lab.</summary>
    public void Take(LabWindows m)
    {
        _lab = m; _module = m; Unit = 1.9f; var at = m.Mark("sample_stage") != null ? m.At("sample_stage").Origin : m.GlobalPosition + new Vector3(-2.1f, 1.04f, 5); Place(at, m.At("view_lab").Origin); _homeR = m.Tip(false); _homeL = m.Tip(true); Want = _homeR; MakeTools(); foreach (var n in new[] { "spot_cell_1", "omni_cell_1" }) if (m.GetNodeOrNull<Light3D>(n) is { } l) _glint.Add((l, l.LightSpecular));
    }
    void Place(Vector3 stage, Vector3 eye) { var f = eye - stage; f.Y = 0; f = f.LengthSquared() < 0.001f ? Vector3.Back : f.Normalized(); StageAt = new Transform3D(new Basis(Vector3.Up.Cross(f), Vector3.Up, f).Scaled(Vector3.One * Unit), stage); }
    void Lamp(Light3D l) { _lamps.Add(l); _full[l] = l.LightEnergy; }
    void Finish() { if (_stage != null) _stageRest = _stage.GlobalTransform; _l.Learn(); _r.Learn(); _homeR = _r.Ok ? _r.Home : StageAt * new Vector3(0.25f, 0.3f, 0); _homeL = _l.Ok ? _l.Home : StageAt * new Vector3(-0.25f, 0.3f, 0); Want = _homeR; MakeTools(); }

    // ================================================================ the tools on the right hand
    void MakeTools()
    {
        _tool = new Node3D { TopLevel = true }; AddChild(_tool); _turret = new Node3D(); _tool.AddChild(_turret); var hub = new Weave(); hub.Turned(k => Profile(k, (0.0f, -0.013f), (0.013f, -0.013f), (0.015f, -0.011f), (0.015f, -0.004f), (0.0125f, -0.002f), (0.0125f, 0.002f), (0.015f, 0.004f), (0.015f, 0.011f), (0.013f, 0.013f), (0.0f, 0.013f)), 40, 36, _ => 0, 0.3f); Add(_turret, hub, "steel", new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2), Vector3.Zero));
        for (int i = 0; i < 3; i++) { _heads[i] = new Node3D { Rotation = new Vector3(0, 0, i * Mathf.Tau / 3) }; _turret.AddChild(_heads[i]); var neck = new Weave(); neck.Turned(k => Profile(k, (0.0075f, -0.012f), (0.0075f, -0.022f), (0.0095f, -0.023f), (0.0095f, -0.026f), (0.006f, -0.028f), (0.006f, -0.036f)), 24, 20, _ => 0, 0.5f); Add(_heads[i], neck, i == 2 ? "steel" : "dark"); }
        // a warming cup with a coil inside, a slit lamp, and a soft pad on a piston
        var cup = new Weave(); cup.Turned(k => Profile(k, (0.006f, -0.034f), (0.010f, -0.037f), (0.021f, -0.050f), (0.0235f, -0.060f), (0.0225f, -0.0605f), (0.019f, -0.051f), (0.008f, -0.039f), (0.0f, -0.038f)), 40, 40, _ => 0, 0.2f); Add(_heads[0], cup, "copper"); var coil = new Weave(); coil.Tube(Points(150, k => { float a = k * Mathf.Tau * 4.5f, r = 0.0035f + 0.0125f * k; return new Vector3(Mathf.Cos(a) * r, -0.050f - 0.003f * k, Mathf.Sin(a) * r); }), _ => 0.0010f, 7, 0, 0, 0.5f); _coil = Add(_heads[0], coil, "glow_red");
        var barrel = new Weave(); barrel.Turned(k => Profile(k, (0.006f, -0.034f), (0.0125f, -0.036f), (0.0135f, -0.038f), (0.0135f, -0.058f), (0.0155f, -0.060f), (0.0155f, -0.066f), (0.0125f, -0.068f), (0.0f, -0.064f)), 44, 36, _ => 0, 0.7f); Add(_heads[1], barrel, "dark"); var lens = new Weave(); lens.Turned(k => (0.0118f * Mathf.Sin(k * 1.571f) + 0.0002f, -0.0655f - 0.0035f * Mathf.Cos(k * 1.571f)), 12, 30, _ => 0, 0.1f); _slit = Add(_heads[1], lens, "glow_white");
        var rod = new Weave(); rod.Turned(k => Profile(k, (0.0042f, -0.034f), (0.0042f, -0.056f), (0.009f, -0.0575f), (0.0165f, -0.060f), (0.0175f, -0.062f), (0.0175f, -0.064f), (0.0f, -0.064f)), 40, 36, _ => 0, 0.4f); Add(_heads[2], rod, "steel"); var pad = new Weave(); pad.Turned(k => Profile(k, (0.0168f, -0.0635f), (0.0180f, -0.066f), (0.0172f, -0.0705f), (0.012f, -0.0725f), (0.0f, -0.073f)), 24, 36, _ => 0, 0.6f); Add(_heads[2], pad, "rubber");
        _heat = new SpotLight3D { LightColor = new Color(1f, 0.42f, 0.16f), SpotRange = 0.55f, SpotAngle = 52, SpotAttenuation = 1.0f, LightEnergy = 0, ShadowEnabled = true, ShadowBias = 0.01f, ShadowNormalBias = 0.3f, Position = new Vector3(0, -0.046f, 0), RotationDegrees = new Vector3(-90, 0, 0) }; _heads[0].AddChild(_heat);
        _white = new SpotLight3D { LightColor = new Color(1f, 0.95f, 0.88f), SpotRange = 0.7f, SpotAngle = 27, SpotAttenuation = 0.7f, LightSpecular = 0.4f, LightProjector = Slit(), LightEnergy = 0, ShadowEnabled = true, ShadowBias = 0.01f, ShadowNormalBias = 0.3f, Position = new Vector3(0, -0.062f, 0), RotationDegrees = new Vector3(-90, 0, 0), LightVolumetricFogEnergy = 4 }; _heads[1].AddChild(_white); foreach (var l in new[] { _heat, _white }) l.SpotRange *= Unit;
    }
    /// <summary>Straight down, all but a hair: a direction that settles exactly on an axis makes the engine's Slerp throw in the ship's arms.</summary>
    internal static readonly Vector3 Plumb = new Vector3(0.03f, -1, 0.02f).Normalized();
    /// <summary>Turn one direction towards another. (The engine's own Slerp throws when the two are all but the same.)</summary>
    internal static Vector3 Turn(Vector3 a, Vector3 b, float k) { var v = a.Lerp(b, Mathf.Clamp(k, 0, 1)); if (v.LengthSquared() < 1e-4f) v = new Vector3(a.Z, a.X, a.Y); return v.Normalized(); }
    /// <summary>The slit in the lamp: one bright line and the little that leaks past it.</summary>
    static Texture2D Slit()
    {
        const int n = 128; var im = Image.CreateEmpty(n, n, false, Image.Format.Rgb8); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1, line = Mathf.SmoothStep(0.105f, 0.075f, Mathf.Abs(u)) * Mathf.SmoothStep(0.98f, 0.80f, Mathf.Abs(v)), leak = 0.075f * Mathf.SmoothStep(1.0f, 0.2f, Mathf.Sqrt(u * u + v * v)), l = Mathf.Min(1, line + leak); im.SetPixel(x, y, new Color(l, l, l)); } return ImageTexture.CreateFromImage(im);
    }
    static IReadOnlyList<Vector3> Points(int n, Func<float, Vector3> f) { var l = new Vector3[n]; for (int i = 0; i < n; i++) l[i] = f(i / (float)(n - 1)); return l; }
    /// <summary>A profile through given corners, with a point just before and after each so edges stay crisp.</summary>
    internal static (float r, float y) Profile(float k, params (float r, float y)[] p) { float x = k * (p.Length - 1); int i = Math.Min((int)x, p.Length - 2); float f = x - i; f = Mathf.Clamp((f - 0.12f) / 0.76f, 0, 1); return (Mathf.Max(0.0002f, Mathf.Lerp(p[i].r, p[i + 1].r, f)), Mathf.Lerp(p[i].y, p[i + 1].y, f)); }
    static MeshInstance3D Add(Node3D on, Weave w, string mat, Transform3D? at = null) { var m = new MeshInstance3D { Mesh = w.Mesh(true), MaterialOverride = Mats.Get(mat), Transform = at ?? Transform3D.Identity }; if (mat.StartsWith("glow")) m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; on.AddChild(m); return m; }

    /// <summary>Bring a tool round to the front: 0 warmth, 1 light, 2 press, -1 none.</summary>
    public void Choose(int head) => _head = head;
    /// <summary>The left hand's resting place, for when it steadies the stage.</summary>
    public Vector3? LeftWant;

    public override void _Process(double delta)
    {
        if (_tool == null) return; float d = (float)delta, q = 1 - Mathf.Exp(-d * 9); var rest = _lab != null ? new Vector3(StageAt.Basis.X.X * -0.2f, -0.9f, StageAt.Basis.X.Z * -0.2f).Normalized() : _r.Ok ? _r.HomeAim : Vector3.Down; _aim = Turn(_aim, (Working ? WantAim : rest).Normalized(), q); var grip = Working ? Want - _aim * Head * Unit : _homeR;
        if (_lab != null)
        {
            _lab.Reach(false, grip, _aim, Working ? 13 : 4); _lab.Grip(false, 0.8f); if (LeftWant is { } lw) _lab.Reach(true, lw, Plumb, 6); else _lab.Reach(true, _homeL, null, 3); if (_head >= 0) _lab.Tool = _head; _lab.Turn[0] = 0;
            if (Mathf.Abs(_lampWas - LampLevel) > 0.002f) { _lampWas = LampLevel; _lab.Light(0, LampLevel * 0.5f); }
        }
        if (_r.Ok) { _r.At = _r.At.Lerp(grip, q); _r.Aim = _aim; _r.Pose(); }
        if (_l.Ok) { _l.At = _l.At.Lerp(LeftWant ?? _l.Home, 1 - Mathf.Exp(-d * 5)); _l.Pose(); }
        // the tools hang in the right hand, the one in use to the front
        var y = -_aim; var x = y.Cross(StageAt.Basis.Z).Normalized(); if (x.LengthSquared() < 0.5f) x = StageAt.Basis.X.Normalized(); _tool.GlobalTransform = new Transform3D(new Basis(x, y, x.Cross(y)).Scaled(Vector3.One * Unit), Hand);
        float to = _head < 0 ? _turn : -_head * Mathf.Tau / 3; _turn = Mathf.LerpAngle(_turn, to, 1 - Mathf.Exp(-d * 11)); _turret.Rotation = new Vector3(0, 0, _turn); for (int i = 0; i < 3; i++) _heads[i].Scale = Vector3.One * Mathf.Lerp(_heads[i].Scale.X, i == _head ? 1.12f : 0.72f, q);
        _heat.LightEnergy = HeatLevel * 7 * Unit; _white.LightEnergy = LightLevel * 5.5f * Unit; _coil.SetInstanceShaderParameter(Nm.Of("level"), 0.03f + HeatLevel * 3.2f); _slit.SetInstanceShaderParameter(Nm.Of("level"), 0.03f + LightLevel * 1.6f);
        foreach (var l in _lamps) l.LightEnergy = _full[l] * LampLevel; _glow?.SetInstanceShaderParameter(Nm.Of("level"), LampLevel * 0.9f); foreach (var (n, at) in _doors) n.Position = at + new Vector3(-Mathf.Sign(at.X) * 0.30f * (1 - LampLevel), 0, 0);
        if (_stage != null) _stage.GlobalTransform = _stageRest with { Origin = _stageRest.Origin - Vector3.Up * Sink };
    }

    // ================================================================ a chamber of our own
    MeshInstance3D? _glow; readonly List<(Node3D, Vector3)> _doors = new();
    /// <summary>Build a plain chamber at this node, facing +Z, for when the ship's lab is not there.</summary>
    public void BuildOwn()
    {
        var root = this; Node3D N(string name, Vector3 at, Node3D? on = null) { var n = new Node3D { Name = name, Position = at }; (on ?? root).AddChild(n); return n; }
        // the turning stage: a dished plate with a lit rim
        var st = N("mv_stage", Vector3.Zero); var plate = new Weave(); plate.Turned(k => Profile(k, (0.0f, 0.0f), (0.108f, 0.0f), (0.112f, 0.003f), (0.122f, 0.003f), (0.125f, 0.0f), (0.125f, -0.012f), (0.116f, -0.016f), (0.116f, -0.026f), (0.060f, -0.032f), (0.050f, -0.040f), (0.050f, -0.30f)), 90, 120, _ => 0, 0.4f); Add(st, plate, "dark"); var rim = new Weave(); rim.Turned(k => Profile(k, (0.1262f, -0.0035f), (0.1272f, -0.005f), (0.1272f, -0.008f), (0.1262f, -0.0095f)), 12, 120, _ => 0, 0.5f); _glow = Add(st, rim, "glow_amber"); for (int i = 0; i < 24; i++) { var t = new Weave(); t.Turned(k => Profile(k, (0.0f, 0.0042f), (0.0013f, 0.0042f), (0.0017f, 0.0032f), (0.0017f, 0.002f)), 12, 12, _ => 0, 0.5f); float a = i * Mathf.Tau / 24; Add(st, t, i % 6 == 0 ? "brass" : "steel", new Transform3D(Basis.Identity, new Vector3(Mathf.Cos(a) * 0.117f, 0, Mathf.Sin(a) * 0.117f))); } _stage = st;
        // floor with a well, a curved ribbed wall, pipes
        var fl = new Weave(); fl.Turned(k => Profile(k, (0.140f, -0.30f), (0.140f, -0.036f), (0.146f, -0.030f), (0.196f, -0.030f), (0.200f, -0.034f), (0.212f, -0.034f), (0.216f, -0.030f), (0.62f, -0.030f), (0.80f, 0.02f)), 80, 140, _ => 0, 0.2f); Add(root, fl, "graphite");
        for (int i = 0; i < 13; i++) { float a = Mathf.DegToRad(-168 + i * 13); var at = new Vector3(Mathf.Cos(a) * 0.60f, 0, Mathf.Sin(a) * 0.60f); var post = new Weave(); post.Turned(k => Profile(k, (0.052f, -0.05f), (0.052f, 0.10f), (0.046f, 0.106f), (0.046f, 0.118f), (0.052f, 0.124f), (0.052f, 0.40f), (0.044f, 0.41f), (0.044f, 0.43f), (0.056f, 0.44f), (0.056f, 0.90f)), 70, 40, _ => 0, i * 0.13f % 1); Add(root, post, i % 4 == 2 ? "pale" : i % 2 == 0 ? "graphite" : "dark", new Transform3D(Basis.Identity, at)); if (i % 3 == 1) { var pipe = new Weave(); float off = Mathf.DegToRad(6.5f); var p = new Vector3(Mathf.Cos(a + off) * 0.545f, 0, Mathf.Sin(a + off) * 0.545f); pipe.Tube(Points(40, k => p + new Vector3(0, -0.05f + 0.95f * k, 0) + new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a)) * 0.05f * Mathf.Pow(Mathf.Sin(k * Mathf.Pi), 8)), _ => 0.011f, 18, 0, 0, 0.6f); Add(root, pipe, i % 2 == 0 ? "brass" : "copper"); } }
        // two lamps you can see, and the light they give
        foreach (int s in new[] { -1, 1 }) { var tube = new Weave(); var at = new Vector3(s * 0.36f, 0.12f, -0.36f); tube.Turned(k => Profile(k, (0.0f, 0.0f), (0.0065f, 0.001f), (0.0085f, 0.006f), (0.0085f, 0.22f), (0.0065f, 0.225f), (0.0f, 0.226f)), 40, 24, _ => 0, 0.5f); Add(root, tube, "glow_lamp", new Transform3D(Basis.Identity, at)); var cage = new Weave(); cage.Turned(k => Profile(k, (0.016f, -0.022f), (0.016f, 0.004f), (0.011f, 0.008f), (0.011f, 0.012f)), 24, 24, _ => 0, 0.5f); Add(root, cage, "steel", new Transform3D(Basis.Identity, at)); Add(root, cage, "steel", new Transform3D(new Basis(Vector3.Right, Mathf.Pi), at + Vector3.Up * 0.226f)); var o = new OmniLight3D { Position = at + new Vector3(0, 0.12f, 0.03f), LightColor = new Color("#ffb56a"), LightEnergy = 0.45f, OmniRange = 1.1f, OmniAttenuation = 1.2f, ShadowEnabled = true, ShadowBias = 0.02f }; root.AddChild(o); Lamp(o); }
        var hood = new Weave(); hood.Turned(k => Profile(k, (0.0f, 0.72f), (0.05f, 0.72f), (0.06f, 0.70f), (0.115f, 0.63f), (0.120f, 0.615f), (0.112f, 0.613f), (0.105f, 0.622f), (0.045f, 0.69f), (0.0f, 0.695f)), 60, 60, _ => 0, 0.4f); Add(root, hood, "pale", new Transform3D(Basis.Identity, new Vector3(0, 0, -0.10f))); var bulb = new Weave(); bulb.Turned(k => (0.036f * Mathf.Sin(k * Mathf.Pi) + 0.0002f, 0.645f + 0.030f * -Mathf.Cos(k * Mathf.Pi)), 20, 30, _ => 0, 0.3f); Add(root, bulb, "glow_lamp", new Transform3D(Basis.Identity, new Vector3(0, 0, -0.10f)));
        var key = new SpotLight3D { Position = new Vector3(0, 0.655f, -0.10f), LightColor = new Color("#ffd2a0"), LightEnergy = 6.5f, SpotRange = 1.3f, SpotAngle = 34, SpotAngleAttenuation = 0.7f, SpotAttenuation = 0.8f, ShadowEnabled = true, LightSize = 0.03f, ShadowBias = 0.01f, ShadowNormalBias = 0.4f, LightVolumetricFogEnergy = 1.6f }; root.AddChild(key); key.LookAtFromPosition(key.Position, new Vector3(0, 0.03f, 0), Vector3.Right); Lamp(key);
        var back = new SpotLight3D { Position = new Vector3(0.30f, 0.30f, -0.40f), LightColor = new Color("#cfe0ee"), LightEnergy = 2.6f, SpotRange = 1.1f, SpotAngle = 30, SpotAttenuation = 0.8f, ShadowEnabled = true, ShadowBias = 0.01f }; root.AddChild(back); back.LookAtFromPosition(back.Position, new Vector3(0, 0.07f, 0), Vector3.Up); Lamp(back); var port = new Weave(); port.Turned(k => Profile(k, (0.0f, 0.0f), (0.016f, 0.001f), (0.018f, 0.003f), (0.021f, 0.003f), (0.023f, 0.0f), (0.023f, -0.03f)), 24, 30, _ => 0, 0.2f); Add(root, port, "glow_white", new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2) * new Basis(Vector3.Back, 0.6f), new Vector3(0.315f, 0.31f, -0.42f))).SetInstanceShaderParameter(Nm.Of("level"), 0.35f);
        // the arms: shoulder on the side wall, elbow up, wrist over the stage
        foreach (int s in new[] { -1, 1 })
        {
            var arm = s < 0 ? _l : _r; Vector3 a = new(s * 0.52f, 0.30f, 0.05f), b = new(s * 0.36f, 0.50f, 0.03f), c = new(s * 0.21f, 0.27f, 0.05f), tip = new(s * 0.165f, 0.190f, 0.045f); arm.Part[0] = Link($"mv_arm_{(s < 0 ? "l" : "r")}_1", a, b, 0.030f, 0.023f, "pale"); arm.Part[1] = Link($"mv_arm_{(s < 0 ? "l" : "r")}_2", b, c, 0.023f, 0.016f, "graphite"); arm.Part[2] = Link($"mv_arm_{(s < 0 ? "l" : "r")}_3", c, tip, 0.0165f, 0.010f, "steel");
            if (s < 0) { var hand = arm.Part[2]; var dir = (tip - c).Normalized(); for (int f = 0; f < 3; f++) { var fin = new Weave(); float an = f * Mathf.Tau / 3; var u = dir.Cross(Vector3.Forward).Normalized(); var v = dir.Cross(u); var o = u * Mathf.Cos(an) + v * Mathf.Sin(an); fin.Tube(Points(18, k => (tip - c) * 0.72f + dir * 0.052f * k + o * (0.006f + 0.020f * Mathf.Sin(k * 2.5f))), k => 0.0042f * (1 - 0.45f * k), 10, 0, 0, 0.4f); Add(hand, fin, f == 0 ? "amber" : "steel"); } }
        }
        // shutters that slide over the lamps, and the thick glass in front
        foreach (int s in new[] { -1, 1 }) { var door = N("mv_shutter_" + (s < 0 ? 1 : 2), new Vector3(s * 0.62f, 0.35f, -0.28f)); var leaf = new Weave(); leaf.Turned(k => Profile(k, (0.10f, -0.34f), (0.115f, -0.335f), (0.115f, 0.335f), (0.10f, 0.34f)), 30, 40, _ => 0, 0.3f); Add(door, leaf, "dark"); _doors.Add((door, door.Position)); }
        var glass = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.5f, 0.95f, 0.05f) }, MaterialOverride = Mats.Get("glass"), Position = new Vector3(0, 0.25f, 0.40f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; root.AddChild(glass);
        Place(GlobalPosition, GlobalPosition + GlobalBasis.Z); Finish();
    }
    /// <summary>One stretch of an arm: a round joint, a waisted tube with collars, and a cable along it.</summary>
    Node3D Link(string name, Vector3 from, Vector3 to, float r0, float r1, string mat)
    {
        var n = new Node3D { Name = name, Position = from }; AddChild(n); var v = to - from; float len = v.Length(); var y = v / len; var x = y.Cross(Mathf.Abs(y.Z) > 0.9f ? Vector3.Up : Vector3.Back).Normalized(); var turn = new Transform3D(new Basis(x, y, x.Cross(y)), Vector3.Zero);
        var ball = new Weave(); ball.Turned(k => (r0 * 1.18f * Mathf.Sin(k * Mathf.Pi) + 0.0002f, -r0 * 1.18f * Mathf.Cos(k * Mathf.Pi)), 26, 36, _ => 0, 0.2f); Add(n, ball, "steel"); var cap = new Weave(); cap.Turned(k => Profile(k, (0.0f, r0 * 1.32f), (r0 * 0.62f, r0 * 1.32f), (r0 * 0.72f, r0 * 1.24f), (r0 * 0.72f, -r0 * 1.24f), (r0 * 0.62f, -r0 * 1.32f), (0.0f, -r0 * 1.32f)), 40, 36, _ => 0, 0.7f); Add(n, cap, "dark", new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2), Vector3.Zero));
        var tube = new Weave(); tube.Turned(k => Profile(k, (r0 * 0.70f, r0 * 0.8f), (r0 * 0.92f, r0 * 1.1f), (r0 * 0.92f, r0 * 1.7f), (r0 * 0.78f, r0 * 1.8f), (Mathf.Lerp(r0, r1, 0.5f) * 0.80f, len * 0.5f), (r1 * 0.86f, len - r1 * 2.1f), (r1 * 1.02f, len - r1 * 2.0f), (r1 * 1.02f, len - r1 * 1.2f), (r1 * 0.80f, len - r1 * 1.05f), (r1 * 0.72f, len - r1 * 0.2f)), 90, 40, _ => 0, 0.45f); Add(n, tube, mat, turn); var band = new Weave(); band.Turned(k => Profile(k, (r0 * 0.94f, r0 * 1.32f), (r0 * 0.965f, r0 * 1.34f), (r0 * 0.965f, r0 * 1.48f), (r0 * 0.94f, r0 * 1.50f)), 16, 40, _ => 0, 0.5f); Add(n, band, "amber", turn);
        var cable = new Weave(); cable.Tube(Points(40, k => turn * new Vector3(r0 * (0.9f + 0.55f * Mathf.Sin(k * Mathf.Pi)), r0 * 1.4f + (len - r0 * 1.4f - r1 * 1.5f) * k, r0 * 0.4f)), _ => r1 * 0.17f, 9, 0, 0, 0.8f); Add(n, cable, "rubber"); return n;
    }
}
