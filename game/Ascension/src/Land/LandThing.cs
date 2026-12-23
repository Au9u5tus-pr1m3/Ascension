using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>A find as it stands in the land: a thing with a shape of its own, that shows by its light how it is, and that he can kneel to and take.</summary>
public partial class LandThing : Node3D
{
    public FindSpot Spot = null!; public UsePoint Use = null!; ShaderMaterial _m = null!; float _t, _gone; public float Tall = 0.6f; GpuParticles3D? _dust; readonly List<(MeshInstance3D n, float a, float r, float v)> _swim = new(); float _shy; float _water, _ph, _near, _rate = 1, _bright, _answer, _drawn; bool _held; Vector3 _home;
    /// <summary>How awake it is, 0 to 1; whether it beats at all; and whether it rests just now, so that a hand can close on it.</summary>
    public float Pulse { get; private set; } public bool Lively => Spot.Find.Nature != Nature.Inert; public bool Resting => !Lively || Pulse < (Spot.Find.Nature == Nature.Danger ? 0.24f : 0.36f) && _bright <= 0;
    static readonly Dictionary<Form, (string File, string Mesh, float Size, float Tall)> Shapes = new() { [Form.Lantern] = ("finds", "stalk", 1.0f, 1.2f), [Form.Seed] = ("finds", "pod", 1.25f, 0.4f), [Form.Film] = ("finds", "skin", 1.0f, 0.15f), [Form.Spore] = ("finds", "puff", 1.5f, 0.3f), [Form.Thread] = ("finds", "knot", 1.1f, 0.3f), [Form.Crystal] = ("finds", "crystal", 1.2f, 0.5f), [Form.Swimmer] = ("finds", "swimmer", 1.0f, 0.1f), [Form.Shell] = ("finds", "shell", 1.7f, 0.25f), [Form.Frond] = ("fronds", "frond_2", 1.7f, 1.3f) };

    public static LandThing Make(FindSpot s, LandLook look, Relief land)
    {
        var (file, name, size, tall) = Shapes[s.Find.Form]; var r = new RandomNumberGenerator { Seed = s.Find.Look }; float k = size * r.RandfRange(0.9f, 1.2f); var t = new LandThing { Name = $"Find{s.Id}", Spot = s, Tall = tall * k, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; t._m = look.Make("find"); t._m.SetShaderParameter(Nm.Of("nature"), (int)s.Find.Nature); t._m.SetShaderParameter(Nm.Of("form"), (int)s.Find.Form); t._ph = r.Randf() * 6.28f; t._m.SetShaderParameter(Nm.Of("beat"), t._ph / 6.28f);
        t.Position = new Vector3(s.X, s.Y + (s.Find.Form == Form.Shell ? 0.03f : 0), s.Z); var (gx, gz) = land.Grade(s.X, s.Z, 0.5f); float lean = s.Find.Form is Form.Film or Form.Shell or Form.Thread ? 1 : 0.3f; t.Basis = Basis.FromEuler(new Vector3(lean * Mathf.Atan(gz), 0, -lean * Mathf.Atan(gx))) * new Basis(Vector3.Up, s.Yaw);
        if (LandKit.Get(file, name) is { } mesh)
        {
            if (s.Find.Form == Form.Swimmer && land.Pool(s.X, s.Z) == null) { /* out of the water they lie where they dropped */ for (int i = 0; i < 4; i++) { float a = i * 1.57f + r.Randf(), d = r.RandfRange(0.06f, 0.42f), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d, y = land.Near(s.X + x, s.Z + z) - s.Y; t.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = t._m, Transform = new Transform3D(t.Basis.Inverse(), Vector3.Zero) * new Transform3D(Basis.FromEuler(new Vector3(r.RandfRange(-0.12f, 0.12f), r.Randf() * 6.28f, r.RandfRange(-0.22f, 0.22f))).Scaled(Vector3.One * k * r.RandfRange(0.7f, 1.2f)), new Vector3(x, y + 0.035f, z)) }); } } else if (s.Find.Form == Form.Swimmer) { t._water = (land.Pool(s.X, s.Z) ?? s.Y + 0.3f) - s.Y - 0.10f; for (int i = 0; i < 5; i++) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = t._m, Scale = Vector3.One * k * r.RandfRange(0.7f, 1.2f) }; t.AddChild(n); t._swim.Add((n, r.Randf() * Mathf.Tau, r.RandfRange(0.25f, 0.95f), r.RandfRange(0.25f, 0.6f))); } }
            else t.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = t._m, Scale = Vector3.One * k });
        }
        if (s.Find.Form == Form.Spore) { var pm = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.25f, Direction = Vector3.Up, Spread = 40, InitialVelocityMin = 0.05f, InitialVelocityMax = 0.22f, Gravity = new Vector3(look.WindWay.X, 0.06f, look.WindWay.Y) * 0.12f, ScaleMin = 0.4f, ScaleMax = 1.4f, TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.35f, TurbulenceNoiseScale = 2.2f }; t._dust = new GpuParticles3D { Amount = 70, Lifetime = 7, Preprocess = 6, ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = Vector2.One * 0.028f, Material = look.Make("mote") }, Position = new Vector3(0, 0.35f, 0), VisibilityAabb = new Aabb(new Vector3(-4, -1, -4), new Vector3(8, 5, 8)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; t.AddChild(t._dust); }
        t.Use = new UsePoint { Reach = s.Find.Form == Form.Swimmer ? 2.6f : 2.1f, Label = "Take it" }; t.AddChild(t.Use); return t;
    }
    void Beat(float d)
    {
        _rate = Mathf.MoveToward(_rate, _held ? 1 : 0, d * 2); _bright = Mathf.MoveToward(_bright, 0, d / 1.1f); _answer = Mathf.MoveToward(_answer, 0, d * 0.7f); bool hot = Spot.Find.Nature == Nature.Danger; _ph += d * Mathf.Lerp(hot ? 3.1f : 1.15f, hot ? 3.4f : 2.7f, _rate); float a = 0.5f + 0.5f * Mathf.Sin(_ph); if (hot) a = Mathf.Clamp(0.5f + 0.5f * Mathf.Sin(_ph) * Mathf.Cos(_ph * 0.37f + 1) + 0.25f * Mathf.Sin(_ph * 2.3f), 0, 1); a = Mathf.Max(a, _bright); Pulse = Mathf.MoveToward(Pulse, a, d * 7); _m.SetShaderParameter(Nm.Of("puls_"), Lively ? Pulse : 0); _m.SetShaderParameter(Nm.Of("answer"), _answer);
    }
    /// <summary>Where the hand goes, in the world.</summary>
    public Vector3 Grip => GlobalPosition + new Vector3(0, Mathf.Clamp(Spot.Find.Form == Form.Lantern ? 0.95f : Tall * 0.6f, 0.05f, 1.1f), 0);
    public Vector3 Heart => GlobalPosition + new Vector3(0, Mathf.Max(0.25f, Tall * 0.6f), 0);
    /// <summary>He has read it: it is drawn with a faint edge of light from then on.</summary>
    public void Lit(float amount) => _m.SetShaderParameter(Nm.Of("read"), amount);
    /// <summary>The scanner's call has reached it: it shows itself for a moment.</summary>
    public void Answer() => _answer = 1;
    /// <summary>His hand is at it: its beat quickens.</summary>
    public void Near(bool on) => _held = on;
    /// <summary>He closed his hand too soon: it starts, and needs a moment to settle.</summary>
    public void Flinch() => _bright = 1;
    /// <summary>It comes away from the ground with his hand, 0 to 1.</summary>
    public void Drawn(float k) { if (_drawn == 0) _home = Position; _drawn = k; if (Noah.I is { } n) { var to = (n.GlobalPosition - GlobalPosition) with { Y = 0 }; Position = _home + to.Normalized() * 0.30f * k + new Vector3(0, 0.34f * k, 0); Scale = Vector3.One * (1 - 0.35f * k); } }
    /// <summary>Taken: what is left folds away.</summary>
    public void Leave() { Use.Enabled = false; _gone = 0.001f; if (_dust != null) _dust.Emitting = false; }
    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; Beat(d); if (_gone > 0) { _gone += d / 1.1f; _m.SetShaderParameter(Nm.Of("gone"), Mathf.Min(1, _gone)); if (_gone > 1.4f) { Visible = false; SetProcess(false); } return; }
        if (_swim.Count == 0) return; var feet = Noah.I != null && IsInstanceValid(Noah.I) ? Noah.I.GlobalPosition : new Vector3(0, -99, 0); float near = feet.DistanceTo(GlobalPosition), fright = Noah.I != null && near < 5 && new Vector2(Noah.I.Velocity.X, Noah.I.Velocity.Z).Length() > 2.6f ? 1 : 0; _shy = Mathf.MoveToward(_shy, fright, d * (fright > 0 ? 3f : 0.25f));
        for (int i = 0; i < _swim.Count; i++) { var (n, a, r, v) = _swim[i]; a += d * v * (1 + 5 * _shy); _swim[i] = (n, a, r, v); float R = r * (1 + 0.9f * _shy); var p = new Vector3(Mathf.Cos(a) * R, Mathf.Max(0.03f, _water * (0.45f + 0.4f * Mathf.Sin(a * 1.7f + i))), Mathf.Sin(a * 1.3f + i) * R); var q = p - n.Position; n.Position = p; if (q.LengthSquared() > 1e-7f) n.Basis = Basis.LookingAt(-q.Normalized(), Vector3.Up).Scaled(n.Scale); }
    }
}
