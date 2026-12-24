using Godot;

namespace Ascension;

/// <summary>
/// The ship's sliding door. Three pins draw back, two leaves part along a zigzag seam, and they close again behind him.
/// It opens by itself as Noah comes near, and only once the place behind it is lit and drawn, so there is never a dark hole in it.
/// The line of light in the seam runs when this is the way to go, and is red when the way is shut.
/// Ark puts one at every opening (see <see cref="Ark.Gates"/>). To use one by hand: new Door { Way = ("cabin", "cabin"), Transform = ... };
/// its place is the middle of the opening on the floor, with Z through the doorway. Set Auto to false to drive it with Want.
/// </summary>
public partial class Door : Node3D
{
    /// <summary>What stands round the opening on one face of the door.</summary>
    [Flags] public enum Side { None = 0, Frame = 1, Wall = 2, Lining = 4 }
    public static readonly List<Door> All = new();

    /// <summary>The two places it joins. The first lies towards -Z.</summary>
    public (string A, string B) Way;
    public Side Minus = Side.Frame, Plus = Side.Frame;
    /// <summary>Opens by itself as he comes near. When false, <see cref="Want"/> says what it does.</summary>
    public bool Auto = true;
    public bool Want;
    /// <summary>Kept shut by the story, without the red light.</summary>
    public bool Held;
    /// <summary>How far the leaves stand apart: 0 shut, 1 open.</summary>
    public float Open { get; private set; }
    /// <summary>It is open, or about to be: what lies behind it has to be drawn.</summary>
    public bool Asks => _want || _k > 0;
    /// <summary>The way to the goal goes through here.</summary>
    public bool Ahead;
    /// <summary>Shut for now by the story (red).</summary>
    public bool Shut => Ark.ClosedWays.Contains((Way.A, Way.B)) || Ark.ClosedWays.Contains((Way.B, Way.A));
    /// <summary>Raised when it starts to open (true) or to close (false).</summary>
    public event Action<bool>? Moved;
    public float Volume = -9;
    /// <summary>Every door has a height of its own, a little above or below the others, and keeps it.</summary>
    float Tone { get { if (_tone <= 0) { int h = 17; foreach (char c in Way.A + Way.B) h = (h * 31 + c) % 9973; _tone = 0.92f + 0.17f * h / 9973f; } return _tone; } } float _tone;

    // the model's own measures, as in art/mod_doors.py
    const float Travel = 0.892f, Pin = 0.075f, Opens = 0.60f, Closes = 0.95f;
    static readonly StringName Level = "level", Run = "run", Red = "shut"; static ShaderMaterial? _line, _halo;
    Node3D? _l, _r, _pins; Vector3 _l0, _r0, _p0, _slide = new(Travel, 0, 0); readonly List<GeometryInstance3D> _lines = new(), _near = new(), _far = new(); SpotLight3D? _washA, _washB; CollisionShape3D? _block;
    bool _want, _own = true; float _k, _linger, _run, _red, _lit = 0.3f, _shown = -1; bool _seenA = true, _seenB = true;

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);

    /// <summary>Use leaves that belong to another model in place of the ship's own. They slide apart along X by this much.</summary>
    public void Take(Node3D left, Node3D right, float travel, params GeometryInstance3D?[] lines) { _own = false; _l = left; _r = right; _l0 = left.Position; _r0 = right.Position; _slide = new Vector3(travel, 0, 0); foreach (var g in lines) if (g != null) _lines.Add(g); }

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        if (_own && ResourceLoader.Exists("res://assets/models/ark/door.glb") && Keep.Load<PackedScene>("res://assets/models/ark/door.glb") is { } p) Build(p.Instantiate<Node3D>());
        foreach (var g in _lines) Lined(g);
        var body = new StaticBody3D { Name = "stop", CollisionLayer = 1, CollisionMask = 0 }; _block = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.70f, 2.3f, 0.12f) }, Position = new Vector3(0, 1.15f, 0) }; body.AddChild(_block); AddChild(body);
        Pose();
    }
    /// <summary>Give the line of light in a seam, and the light it throws, their own skins. The great door of the launch bay has the same.</summary>
    public static void Lined(GeometryInstance3D g)
    {
        _line ??= new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ship/door_line.gdshader") }; if (_halo == null) { _halo = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ship/door_line.gdshader") }; _halo.SetShaderParameter(Nm.Of("soft"), 1f); } g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        if (g is MeshInstance3D m && m.Mesh != null) for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) m.SetSurfaceOverrideMaterial(i, (m.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? "").Contains("halo") ? _halo : _line);
    }
    void Build(Node3D model)
    {
        Mats.Dress(model); AddChild(model); Node3D? P(string n) => model.FindChild(n, true, false) as Node3D;
        _l = P("mv_leaf_l"); _r = P("mv_leaf_r"); _pins = P("mv_pins"); if (_l != null) _l0 = _l.Position; if (_r != null) _r0 = _r.Position; if (_pins != null) _p0 = _pins.Position;
        foreach (var n in new[] { "line_l", "line_r" }) if (P(n) is GeometryInstance3D g) _lines.Add(g);
        // each face gets what stands round it; the -Z one is the same mesh turned about
        void Face(string part, Side what, List<GeometryInstance3D>? extra = null)
        {
            if (P(part) is not MeshInstance3D m) return; if (Minus.HasFlag(what)) { var c = new MeshInstance3D { Name = part + "_back", Mesh = m.Mesh, RotationDegrees = new Vector3(0, 180, 0) }; for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) c.SetSurfaceOverrideMaterial(i, m.GetSurfaceOverrideMaterial(i)); model.AddChild(c); _near.Add(c); extra?.Add(c); }
            if (Plus.HasFlag(what)) { _far.Add(m); extra?.Add(m); } else m.Free();
        }
        Face("line_frame", Side.Frame, _lines); Face("frame", Side.Frame); Face("wall", Side.Wall); Face("node", Side.Lining);
        foreach (var g in _near.Concat(_far)) g.GIMode = GeometryInstance3D.GIModeEnum.Static; if (_pins is GeometryInstance3D pg) pg.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        SpotLight3D Wash(float z) { var s = new SpotLight3D { Position = new Vector3(0, 2.21f, z), RotationDegrees = new Vector3(z > 0 ? -82 : -98, 0, 0), SpotRange = 2.7f, SpotAngle = 58, SpotAngleAttenuation = 0.7f, SpotAttenuation = 1.1f, LightColor = new Color("#ffb873"), LightEnergy = 0.7f, LightSpecular = 0.7f, LightVolumetricFogEnergy = 0.5f, ShadowEnabled = false }; AddChild(s); return s; }
        if (Plus.HasFlag(Side.Frame)) _washB = Wash(0.42f); if (Minus.HasFlag(Side.Frame)) _washA = Wash(-0.42f); Casters.Give(model, "ark_door");
    }

    /// <summary>Draw only the faces that can be seen: which of its two places are drawn now.</summary>
    public void Show(bool a, bool b)
    {
        Visible = a || b; if (a != _seenA) { _seenA = a; foreach (var g in _near) g.Visible = a; } if (b != _seenB) { _seenB = b; foreach (var g in _far) g.Visible = b; }
        if (_washA != null) _washA.Visible = a; if (_washB != null) _washB.Visible = b;
    }

    // ------------------------------------------------ when to open
    /// <summary>Is he coming through? Judged by where he is, how fast he comes, and where the camera stands.</summary>
    bool Near()
    {
        if (Noah.I is not { } n || !IsInstanceValid(n) || !n.IsInsideTree() || n.GlobalPosition.DistanceSquaredTo(GlobalPosition) > 64) return false; var g = GlobalTransform; var p = g.AffineInverse() * n.GlobalPosition; if (Mathf.Abs(p.Y) > 1.8f) return false; float z = Mathf.Abs(p.Z), x = Mathf.Abs(p.X);
        var v = g.Basis.Inverse() * n.Velocity; float to = -Mathf.Sign(p.Z) * v.Z; bool open = _want || _k > 0; if (_k == 0) _haste = Mathf.Clamp(v.Length() / 2.4f, 1, 1.35f);
        if (z < (open ? 1.45f : 1.15f) && x < (open ? 1.35f : 1.05f)) return true;
        // the leaves take 0.6 s: start as soon as he is that far away, and a step more
        if (to > 0.35f && z < 1.1f + to * 0.80f) { float t = z / to; if (Mathf.Abs(p.X + v.X * t) < 1.05f) return true; }
        // turning about in a junction: he looks at a door before he walks to it, and the one on his way opens as soon as he is in reach of it
        if (z < 2.5f && x < 1.3f && v.Length() > 0.6f) { var look = g.Basis.Inverse() * new Vector3(-Mathf.Sin(n.Look.X), 0, -Mathf.Cos(n.Look.X)); if (-Mathf.Sign(p.Z) * look.Z > 0.75f || Ahead && (Minus | Plus).HasFlag(Side.Lining)) return true; }
        // the camera may trail behind him: never shut a door on it, or between the two
        if (open && GetViewport()?.GetCamera3D() is { } c && c.GlobalPosition.DistanceTo(n.GlobalPosition) < 8) { var q = g.AffineInverse() * c.GlobalPosition; if (Mathf.Abs(q.Y) < 3.2f && Mathf.Abs(q.X) < 1.3f && (Mathf.Abs(q.Z) < 0.75f || q.Z * p.Z < 0 && x < 1.6f && z < 6)) return true; }
        return false;
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; bool shut = Shut, want = (Auto ? Near() : Want) && !Held && !shut;
        // wait a moment before closing, so that it does not flutter while he stands about
        if (want) _linger = 0.35f; else if (_want && !shut && !Held) { _linger -= d; if (_linger > 0) want = true; }
        if (want != _want) { _want = want; if (!want) { Moved?.Invoke(false); if (IsVisibleInTree()) Sfx.I.At("door_close", this, Volume - 1, Tone, 11); } else _heard = false; }
        if (_want) { if (_k > 0 || Ark.I == null || Ark.I.Awake(Way.A) && Ark.I.Awake(Way.B)) { if (!_heard) { _heard = true; Moved?.Invoke(true); if (IsVisibleInTree()) Sfx.I.At("door_open", this, Volume, Tone * (1 + (_haste - 1) * 0.4f), 11); } _k = Mathf.Min(1, _k + d / Opens * _haste); } }
        else _k = Mathf.Max(0, _k - d / Closes);
        Pose(); Light(d, shut);
    }
    bool _heard; float _haste = 1;      // someone in a hurry gets it a little faster

    void Pose()
    {
        if (_k == _shown) return; _shown = _k; float pin = Mathf.Clamp(_k / 0.16f, 0, 1), q = Mathf.Clamp((_k - 0.12f) / 0.88f, 0, 1); pin *= pin * (3 - 2 * pin); q = q * q * q * (q * (q * 6 - 15) + 10); Open = q;
        if (_l != null) _l.Position = _l0 - _slide * q; if (_r != null) _r.Position = _r0 + _slide * q; if (_pins != null) _pins.Position = _p0 - new Vector3(Pin * pin, 0, 0);
        // he may be in the way of a shut door, never of a moving one
        if (_block != null) _block.Disabled = _k > 0;
    }

    /// <summary>The line in the seam: dim, running, or red.</summary>
    void Light(float d, bool shut)
    {
        if (!Visible) return; float run = Ahead && !shut ? 1 : 0, red = shut ? 1 : 0, lit = shut ? 1.0f : Ahead ? 0.80f : Asks ? 0.60f : 0.18f;
        if (Mathf.Abs(run - _run) + Mathf.Abs(red - _red) + Mathf.Abs(lit - _lit) < 0.001f && _set) return; _set = true;
        _run = Mathf.MoveToward(_run, run, d * 2); _red = Mathf.MoveToward(_red, red, d * 3); _lit = Mathf.MoveToward(_lit, lit, d * 2);
        foreach (var g in _lines) { g.SetInstanceShaderParameter(Level, _lit); g.SetInstanceShaderParameter(Run, _run); g.SetInstanceShaderParameter(Red, _red); }
        var c = new Color("#ffb873").Lerp(new Color("#ff4a26"), _red); float e = 0.55f + 0.5f * _run + 0.35f * _red; if (_washA != null) { _washA.LightColor = c; _washA.LightEnergy = e; } if (_washB != null) { _washB.LightColor = c; _washB.LightEnergy = e; }
    }
    bool _set;
}
