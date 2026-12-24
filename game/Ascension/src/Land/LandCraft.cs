using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>
/// The lander he rides: a cabin with one seat and a great window, a rack for six carriers, and a ramp at the back. The same craft in the hangar, on the way down and on the ground.
/// Its nose is -Z and its ramp +Z; the middle of it, at ground level, is the origin.
/// </summary>
public partial class LandCraft : Node3D
{
    public const float Floor = 1.15f, Back = 3.15f, RampLong = 3.55f; public UsePoint Seat { get; private set; } = null!; Node3D? _ramp, _toe, _model, _dish, _hl, _hr, _stick, _gas; StaticBody3D _solid = null!; CollisionShape3D _rampS = null!; float _open, _want, _belt, _beltTo, _t, _thrust; public bool Moving => Mathf.Abs(_open - _want) > 0.001f; readonly List<(Light3D L, float E)> _lights = new(); readonly List<(MeshInstance3D Disc, MeshInstance3D Cone, ShaderMaterial M, OmniLight3D? L)> _engines = new(); readonly List<Node3D> _slots = new(); public ShaderMaterial Glass { get; private set; } = null!; readonly List<OmniLight3D> _alarm = new();
    /// <summary>Where he sits: the middle of the seat, facing the window. And where his eyes are then.</summary>
    public Transform3D SeatAt => GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, Floor + 0.46f, -1.75f)); public Transform3D EyesAt => GlobalTransform * new Transform3D(Basis.Identity, new Vector3(0, Floor + 1.27f, -1.80f));
    /// <summary>Where his wrist is when he holds the throttle (left) or the stick (right): a fist round an upright grip, the back of the hand outward.</summary>
    public Transform3D Grip(bool left)
    {
        float s = left ? -1 : 1; var n = left ? _gas : _stick; var at = n != null ? n.GlobalTransform * new Vector3(0, 0.088f, 0) : GlobalTransform * new Vector3(s * 0.46f, 1.89f, -2.02f); var b = GlobalBasis.Orthonormalized() * new Basis(Vector3.Up, s * 0.14f) * new Basis(Vector3.Right, -0.10f) * new Basis(Vector3.Back, s * -1.16f);
        return new Transform3D(b, at + b.Z * 0.086f + b.Y * 0.034f);
    }
    public Vector3 Door => GlobalTransform * new Vector3(0, Floor + 0.02f, Back - 0.9f);
    /// <summary>0 shut, 1 down on the ground.</summary>
    public float Ramp { get => _want; set => _want = Mathf.Clamp(value, 0, 1); } public void RampNow(float v) { _want = _open = v; Turn(); } public float RampAt => _open;
    /// <summary>The belts of the seat: 0 open over his shoulders, 1 closed.</summary>
    public bool Belt { set => _beltTo = value ? 1 : 0; }
    /// <summary>How hard the four engines push, 0 to 1.</summary>
    public float Thrust { get; set; }
    /// <summary>Light of the fire outside, thrown into the cabin.</summary>
    public float Blaze { get; set; } OmniLight3D _glow = null!;
    /// <summary>The light on its back: 0 steady and warm, 1 amber and slow, 2 red and quick.</summary>
    public int Beacon { get; set; } OmniLight3D _back = null!; StandardMaterial3D _backM = null!;
    /// <summary>Red light in the cabin, 0 to 1, and how bright the warm lamps are.</summary>
    public float Alarm { get; set; } public float Lamps { get; set; } = 1; public Vector2 Steer { get; set; }

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _model = LandKit.Scene("lander") ?? new Node3D(); AddChild(_model); Mats.Dress(_model); FineMats.Dress(_model, 1.2f, 0.6f, 0.8f); Node3D? P(string n) => _model.FindChild(n, true, false) as Node3D; _ramp = P("mv_ramp"); _toe = P("mv_toe"); _dish = P("mv_dish"); _hl = P("mv_harness_l"); _hr = P("mv_harness_r"); _stick = P("mv_stick"); _gas = P("mv_throttle");
        Glass = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/land/canopy.gdshader") }; if (LandLook.Pic<Texture2D>("noise4.png") is { } nz) Glass.SetShaderParameter(Nm.Of("noise4"), nz); if (ResourceLoader.Exists("res://assets/textures/tex_masks.png")) Glass.SetShaderParameter(Nm.Of("masks"), Keep.Load<Texture2D>("res://assets/textures/tex_masks.png")); LandWorld.I?.Look.Adopt(Glass); if (P("glass_canopy") is MeshInstance3D gc) { gc.MaterialOverride = Glass; gc.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        Seat = new UsePoint { Label = "Strap in and lift off", Reach = 1.7f, Position = new Vector3(0, Floor, -1.2f), Enabled = false }; AddChild(Seat); _solid = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; AddChild(_solid);
        Box(new Vector3(3.0f, 0.2f, 7.0f), new Vector3(0, Floor - 0.1f, -0.35f)); foreach (float s in new[] { -1f, 1f }) { Box(new Vector3(0.2f, 2.6f, 5.5f), new Vector3(s * 1.34f, Floor + 1.3f, 0.40f)); Box(new Vector3(0.8f, 1.5f, 0.9f), new Vector3(s * 0.95f, Floor + 0.6f, -2.9f)); Box(new Vector3(0.55f, 0.7f, 5.2f), new Vector3(s * 1.66f, Floor + 0.4f, 0.4f)); foreach (float z in new[] { -1.55f, 1.55f }) _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.62f, Height = 1.9f }, Position = new Vector3(s * 2.72f, Floor + 1.1f, z) }); foreach (float z in new[] { -2.7f, 2.6f }) _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.36f, Height = 1.6f }, Position = new Vector3(s * 2.1f, 0.6f, z) }); }
        Box(new Vector3(2.2f, 2.4f, 0.2f), new Vector3(0, Floor + 1.2f, -2.75f)); Box(new Vector3(3, 0.2f, 7), new Vector3(0, Floor + 2.45f, -0.3f)); Box(new Vector3(0.72f, 1.3f, 0.8f), new Vector3(0, Floor + 0.6f, -1.75f)); Box(new Vector3(0.18f, 0.7f, 2.0f), new Vector3(-1.14f, Floor + 0.9f, 0.77f)); Box(new Vector3(0.45f, 0.6f, 1.6f), new Vector3(1.05f, Floor + 0.3f, 1.35f));
        _rampS = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.92f, 0.12f, RampLong + 0.35f) } }; _solid.AddChild(_rampS); foreach (float s in new[] { -1f, 1f }) { var r = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.08f, 0.34f, RampLong - 0.3f) } }; _solid.AddChild(r); _rails.Add((r, s)); }
        void L(Light3D l, float e) { AddChild(l); l.LightEnergy = e; _lights.Add((l, e)); } L(new OmniLight3D { LightColor = new Color("#ffb878"), OmniRange = 4.2f, OmniAttenuation = 1.2f, Position = new Vector3(0, Floor + 1.9f, 1.3f) }, 1.1f); L(new OmniLight3D { LightColor = new Color("#ffb06a"), OmniRange = 3.4f, Position = new Vector3(0, Floor + 1.95f, -0.7f) }, 0.55f); L(new SpotLight3D { LightColor = new Color("#ffd9ac"), SpotRange = 15, SpotAngle = 46, SpotAttenuation = 1.1f, Position = new Vector3(0, Floor + 2.25f, Back + 0.1f), RotationDegrees = new Vector3(-40, 180, 0), ShadowEnabled = true }, 4);
        _glow = new OmniLight3D { LightColor = new Color("#ff8a3a"), LightEnergy = 0, OmniRange = 6, Position = new Vector3(0, Floor + 1.5f, -3.4f), ShadowEnabled = false }; AddChild(_glow); var al = new OmniLight3D { LightColor = new Color("#ff3a18"), LightEnergy = 0, OmniRange = 4, Position = new Vector3(0, Floor + 2.0f, -1.3f) }; AddChild(al); _alarm.Add(al);
        var noise = LandLook.Pic<Texture2D>("noise4.png"); for (int i = 1; i <= 4; i++) if (P($"glow_pod_{i}") is MeshInstance3D g) { var at = g.Position + new Vector3(0, -0.45f, 0); var m = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/land/plume.gdshader") }; if (noise != null) m.SetShaderParameter(Nm.Of("noise4"), noise); var cone = new MeshInstance3D { Mesh = Cone(0.34f, 0.10f, 3.2f), MaterialOverride = m, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; AddChild(cone); var l = i % 2 == 0 ? new OmniLight3D { LightColor = new Color("#a9c4ff"), LightEnergy = 0, OmniRange = 11, Position = at + new Vector3(0, -0.6f, 0) } : null; if (l != null) AddChild(l); _engines.Add((g, cone, m, l)); g.Visible = false; }
        if (Godot.FileAccess.FileExists("res://assets/models/land/lander.json")) { using var j = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/models/land/lander.json")); foreach (var k in j.RootElement.GetProperty("markers").EnumerateArray()) if (k.GetProperty("name").GetString()!.StartsWith("slot_")) { var a = k.GetProperty("pos"); var c = LandKit.Scene("carrier"); if (c == null) break; Mats.Dress(c); FineMats.Dress(c, 6, 0.3f, 0.8f); c.Position = new Vector3((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble()); AddChild(c); _slots.Add(c); } }
        _backM = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(3, 2, 1.1f) }; AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.055f, Height = 0.24f, RadialSegments = 12, Rings = 4 }, MaterialOverride = _backM, Position = new Vector3(0, Floor + 2.86f, 0.2f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); _back = new OmniLight3D { LightEnergy = 0, OmniRange = 16, OmniAttenuation = 1.2f, Position = new Vector3(0, Floor + 3.1f, 0.2f), LightVolumetricFogEnergy = 0 }; AddChild(_back); Turn(); Held(0);
    }
    readonly List<(CollisionShape3D S, float Side)> _rails = new();
    static ArrayMesh Cone(float r0, float r1, float len) { var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int A = 22, B = 10; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float t = j / (float)B, a = i * Mathf.Tau / A, r = Mathf.Lerp(r0, r1, t) * (1 + 0.35f * Mathf.Sin(t * 3)); st.SetUV(new Vector2(i / (float)A, t)); st.SetNormal(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); st.AddVertex(new Vector3(Mathf.Cos(a) * r, -t * len, Mathf.Sin(a) * r)); } for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int a = j * (A + 1) + i; foreach (int k in new[] { a, a + 1, a + A + 1, a + 1, a + A + 2, a + A + 1 }) st.AddIndex(k); } return st.Commit(); }
    void Box(Vector3 size, Vector3 at) => _solid.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = at });
    /// <summary>The craft can be touched, or is only a picture (while it flies).</summary>
    public bool Solid { set => _solid.CollisionLayer = value ? 1u : 0u; } bool Solid_ => _solid.CollisionLayer != 0;
    /// <summary>How many of the six carriers in the rack hold something.</summary>
    public void Held(int n) { for (int i = 0; i < _slots.Count; i++) if (_slots[i].FindChild("glow_ring", true, false) is Node3D g) g.Visible = i < n; }
    float _tilt; void Turn()
    {
        float k = Mathf.SmoothStep(0, 1, Mathf.Clamp(_open / 0.82f, 0, 1)), t = Mathf.SmoothStep(0, 1, Mathf.Clamp((_open - 0.45f) / 0.55f, 0, 1)); _tilt = Mathf.Lerp(Mathf.DegToRad(-90), Mathf.Asin(Mathf.Clamp((Floor - 0.03f) / RampLong, -1, 1)), k); if (_ramp != null) _ramp.Rotation = new Vector3(_tilt, 0, 0); if (_toe != null) _toe.Rotation = new Vector3(Mathf.Lerp(Mathf.DegToRad(178), 0, t), 0, 0);
        var b = new Basis(Vector3.Right, _tilt); _rampS.Transform = new Transform3D(b, new Vector3(0, Floor - 0.055f, Back) + b * new Vector3(0, -0.01f, RampLong / 2 + 0.05f)); foreach (var (r, s) in _rails) { r.Transform = new Transform3D(b, new Vector3(s * 0.96f, Floor - 0.04f, Back) + b * new Vector3(0, 0.12f, RampLong / 2)); r.Disabled = _open < 0.98f; }
    }
    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; if (Moving) { _open = Mathf.MoveToward(_open, _want, d / 4.2f); Turn(); } _belt = Mathf.MoveToward(_belt, _beltTo, d / 1.1f); float bk = Mathf.SmoothStep(0, 1, _belt); if (_hl != null) _hl.Rotation = new Vector3(Mathf.Lerp(-2.0f, 0, bk), 0, Mathf.Lerp(-0.25f, 0, bk)); if (_hr != null) _hr.Rotation = new Vector3(Mathf.Lerp(-2.0f, 0, bk), 0, Mathf.Lerp(0.25f, 0, bk)); if (_dish != null) _dish.Rotation = new Vector3(0, _t * 0.35f, 0);
        if (_stick != null) _stick.Rotation = new Vector3(Steer.Y * 0.4f, 0, -Steer.X * 0.4f); if (_gas != null) _gas.Rotation = new Vector3(0.34f - 0.76f * _thrust, 0, 0); _thrust = Mathf.Lerp(_thrust, Thrust, 1 - Mathf.Exp(-d * 7)); foreach (var (g, c, m, l) in _engines) { bool on = _thrust > 0.01f; g.Visible = c.Visible = on; if (!on) { if (l != null) l.LightEnergy = 0; continue; } float f = _thrust * (0.94f + 0.06f * Mathf.Sin(_t * 43 + g.Position.Z * 9)); m.SetShaderParameter(Nm.Of("power"), f); if (l != null) l.LightEnergy = 5 * f; }
        { var bc = Beacon switch { 2 => new Color(1, 0.16f, 0.06f), 1 => new Color(1, 0.55f, 0.16f), _ => new Color(1, 0.80f, 0.55f) }; float b = Beacon switch { 2 => 0.12f + 0.88f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(_t * 7)), 2), 1 => 0.25f + 0.75f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(_t * 2.6f)), 2), _ => 0.55f }; _backM.AlbedoColor = new Color(bc.R * (0.6f + 6 * b), bc.G * (0.6f + 6 * b), bc.B * (0.6f + 6 * b)); _back.LightColor = bc; _back.LightEnergy = Visible && Solid_ ? b * (Beacon == 0 ? 0.35f : 1.6f) : 0; }
        foreach (var (l, e) in _lights) l.LightEnergy = e * Lamps; _glow.LightEnergy = Blaze * (5.5f + 1.6f * Mathf.Sin(_t * 37) * Mathf.Sin(_t * 23 + 1)); foreach (var l in _alarm) l.LightEnergy = Alarm * (0.6f + 0.9f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(_t * 4.4f)), 2));
    }
    /// <summary>True when he is inside, past the ramp.</summary>
    public bool Aboard(Vector3 p) { var q = GlobalTransform.AffineInverse() * p; return Mathf.Abs(q.X) < 1.5f && q.Z > -2.8f && q.Z < Back + 0.25f && q.Y > Floor - 0.5f && q.Y < Floor + 2.4f; }
}

/// <summary>The scanner: a grip, a dish that opens, and a small screen that fills as it reads.</summary>
public partial class LandTool : Node3D
{
    Node3D? _dish, _set; ShaderMaterial? _screen; float _open, _flash, _hum; AudioStreamPlayer? _s; OmniLight3D _l = null!;
    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _set = LandKit.Scene("scanner"); if (_set != null) { AddChild(_set); Mats.Dress(_set); FineMats.Dress(_set, 5, 0.3f, 0.6f); _dish = _set.FindChild("mv_dish", true, false) as Node3D; } else AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.09f, 0.05f, 0.20f) }, MaterialOverride = Mats.Get("hull") }); _l = new OmniLight3D { LightColor = new Color("#ffae5e"), LightEnergy = 0, OmniRange = 1.4f, Position = new Vector3(0, 0.03f, -0.14f) }; AddChild(_l); }
    public void Flash() => _flash = 1; public void Hum(float level) { if (level > 0.01f && (_s == null || !IsInstanceValid(_s))) { _s = Sfx.I.Bed("land_scan_hum", -40, "Fx"); } if (_s != null && IsInstanceValid(_s)) { _s.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.001f, level * 0.35f)); _s.PitchScale = 0.9f + 0.35f * level; if (level <= 0.01f) { _s.QueueFree(); _s = null; } } }
    public void Step(float d, bool up, float read, bool on) { _open = Mathf.MoveToward(_open, up ? 1 : 0, d * 4); _flash = Mathf.MoveToward(_flash, 0, d * 2); _l.LightEnergy = up ? 0.25f + 0.5f * read + 1.6f * _flash + (on ? 0.12f * Mathf.Sin((float)Time.GetTicksMsec() * 0.02f) : 0) : 0; if (_dish != null) _dish.Rotation = new Vector3(0, 0, (float)Time.GetTicksMsec() * 0.001f * (on ? 5 : 1.4f)); }
    public override void _ExitTree() { if (_s != null && IsInstanceValid(_s)) _s.QueueFree(); }
}
