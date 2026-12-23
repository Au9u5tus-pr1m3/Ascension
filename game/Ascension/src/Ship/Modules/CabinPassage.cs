using Godot;

namespace Ascension;

/// <summary>The way to Noah's door. The bellows opposite breathe; the door knows him.</summary>
[Module("cabin_passage")]
public partial class CabinPassage : ArkModule
{
    /// <summary>Hold the door shut for a story beat.</summary>
    public bool Locked { get; set; }
    /// <summary>0 shut, 1 open.</summary>
    public float DoorOpen { get; private set; }
    public event Action<bool>? DoorMoved;
    Node3D? _door; Vector3 _home, _at; bool _want; float _t; readonly Node3D?[] _lung = new Node3D?[3], _head = new Node3D?[3]; readonly Vector3[] _headAt = new Vector3[3];
    const float Lung = 0.46f, Travel = 1.02f;

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model != null) PortSide.Reskin(Model, PortSide.Pane);
        _door = Part("mv_cabin_door"); if (_door != null) _home = _door.Position; _at = Mark("door")?.At.Origin ?? new Vector3(-1.7f, 0, 7);
        for (int i = 0; i < 3; i++) { _lung[i] = Part($"mv_lung_{i + 1}"); _head[i] = Part($"mv_head_{i + 1}"); if (_head[i] is { } h) _headAt[i] = h.Position; }
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        for (int i = 0; i < 3; i++)
        {
            if (_lung[i] is not { } l || _head[i] is not { } h) continue;
            float b = Breath(_t * 0.115f + i * 0.21f), s = 0.62f + 0.42f * b; l.Scale = new Vector3(1 + (1 - s) * 0.10f, s, 1 + (1 - s) * 0.10f); h.Position = _headAt[i] + new Vector3(0, Lung * (s - 1), 0);
        }
        if (_door == null) return;
        var e = PortSide.Eye(this); bool near = e is { } p && new Vector2(p.X - _at.X, (p.Z - _at.Z) * 1.15f).Length() < (_want ? 2.1f : 1.75f) && Mathf.Abs(p.Y) < 3; near &= !Locked;
        if (near != _want) { _want = near; DoorMoved?.Invoke(near); if (IsVisibleInTree()) Sfx.I.At(near ? "door_open" : "door_close", _door, -9, 1.12f, 9); }
        DoorOpen = Mathf.MoveToward(DoorOpen, _want ? 1 : 0, d * (_want ? 1.15f : 0.8f)); _door.Position = _home + new Vector3(0, 0, Travel * PortSide.Ease(DoorOpen));
    }

    /// <summary>In for two counts, held for one, out for three.</summary>
    static float Breath(float t) { t = Mathf.PosMod(t, 1); return t < 0.34f ? PortSide.Ease(t / 0.34f) : t < 0.5f ? 1 : 1 - PortSide.Ease((t - 0.5f) / 0.5f); }
}

/// <summary>Small helpers shared by the stops on the port side.</summary>
static class PortSide
{
    public static float Ease(float t) { t = Mathf.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>Where the player's eye is, in this module's own space.</summary>
    public static Vector3? Eye(Node3D n) => n.IsInsideTree() && n.GetViewport()?.GetCamera3D() is { } c ? n.GlobalTransform.AffineInverse() * c.GlobalPosition : null;
    /// <summary>Is Noah's body in this module's space, inside a box?</summary>
    public static bool Inside(Node3D n, Vector3 lo, Vector3 hi) => Eye(n) is { } p && p.X > lo.X && p.X < hi.X && p.Y > lo.Y && p.Y < hi.Y && p.Z > lo.Z && p.Z < hi.Z;
    public static Texture2D? Tex(string f) { var p = $"res://assets/textures/{f}.png"; return ResourceLoader.Exists(p) ? Keep.Load<Texture2D>(p) : null; }
    public static ShaderMaterial? Shade(string file, params (string, Variant)[] set)
    {
        var p = $"res://shaders/ship/{file}.gdshader"; if (!ResourceLoader.Exists(p)) { GD.Print($"[ark] no shader {file}"); return null; }
        var m = new ShaderMaterial { Shader = Keep.Load<Shader>(p) }; foreach (var (k, v) in set) m.SetShaderParameter(k, v);
        foreach (var (slot, tex) in new[] { ("tex_masks", "tex_masks"), ("tex_cloth_n", "pat_cloth_n"), ("tex_cast_n", "pat_cast_n"), ("tex_scratch_n", "tex_scratch_n") }) if (Tex(tex) is { } t) m.SetShaderParameter(slot, t);
        return m;
    }
    /// <summary>Give surfaces their own material by the full name used in the model, such as wood.desk.</summary>
    public static void Reskin(Node root, Func<string, Material?> pick)
    {
        if (root is MeshInstance3D mi && mi.Mesh != null) for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++) { var n = mi.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; if (n == "" && mi.Mesh is ArrayMesh a) n = a.SurfaceGetName(i); if (pick(n) is { } m) mi.SetSurfaceOverrideMaterial(i, m); }
        foreach (var c in root.GetChildren()) Reskin(c, pick);
    }
    static ShaderMaterial? _pane, _amberPane;
    /// <summary>Quiet glass for real windows, and amber glass for the shielded ones.</summary>
    public static Material? Pane(string n) => n switch { "glass" => _pane ??= Shade("cabin_pane"), "glass_warm" => _amberPane ??= Shade("cabin_pane", ("tint", new Color(1f, 0.80f, 0.50f)), ("body", 0.55f), ("haze", 0.014f)), _ => null };
    public static void Level(Node3D? n, float v) { if (n is GeometryInstance3D g) g.SetInstanceShaderParameter("level", v); }

    static QuadMesh? _puff; static ShaderMaterial? _mist;
    /// <summary>Cold breath that spills and sinks. Nothing solid, cheap, and it fades where it meets a surface.</summary>
    public static GpuParticles3D Mist(Node3D parent, Transform3D at, Vector3 box, int count = 26, float life = 3.4f, float size = 0.5f, Vector3? drift = null, float strength = 0.10f, Color? tint = null)
    {
        _mist ??= Shade("grove_mist"); _puff ??= new QuadMesh { Size = Vector2.One };
        var p = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box, Direction = (drift ?? new Vector3(0, -0.4f, -1)).Normalized(), Spread = 24, InitialVelocityMin = (drift ?? new Vector3(0, -.05f, -.12f)).Length() * 0.6f, InitialVelocityMax = (drift ?? new Vector3(0, -.05f, -.12f)).Length() * 1.4f, Gravity = new Vector3(0, -0.035f, 0), ScaleMin = size * 0.6f, ScaleMax = size * 1.4f, AngleMin = -180, AngleMax = 180, AngularVelocityMin = -14, AngularVelocityMax = 14, DampingMin = 0.02f, DampingMax = 0.06f, Color = (tint ?? new Color(0.86f, 0.92f, 1f)) with { A = strength } };
        var grow = new CurveTexture { Curve = new Curve() }; grow.Curve.AddPoint(new Vector2(0, 0.35f)); grow.Curve.AddPoint(new Vector2(1, 1f)); p.ScaleCurve = grow;
        var fade = new GradientTexture1D { Gradient = new Gradient { Offsets = [0f, 0.22f, 0.6f, 1f], Colors = [new Color(1, 1, 1, 0), new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0)] } }; p.ColorRamp = fade;
        var g = new GpuParticles3D { Amount = count, Lifetime = life, Preprocess = life, ProcessMaterial = p, DrawPass1 = _puff, Transform = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-2, -2, -2), new Vector3(4, 4, 4)), LocalCoords = false, Emitting = true };
        if (_mist != null) g.MaterialOverride = _mist; parent.AddChild(g); return g;
    }
}
