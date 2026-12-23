using Godot;

namespace Ascension;

/// <summary>
/// The reflection in the bridge's glass floor. A second camera sits as far under the floor as the eye is above it and draws
/// only the bridge, the chair and the sky, at half size and without shadows or air; the floor glass shows that picture upside down.
/// It also tells the polished frames where the light of the world outside comes from. Runs only while the eye is on the bridge
/// or in the approach, and is drawn only while some of the floor is in the picture.
/// </summary>
public partial class BowMirror : Node
{
    /// <summary>Extra drawing layer for what the floor may show.</summary>
    public const uint Seen = 1u << 12;
    /// <summary>The floor glass has a layer to itself: reflection probes must not draw it, because they are drawn before the mirror picture of that frame exists.</summary>
    public const uint FloorOnly = 1u << 13; int _warm;
    readonly ArkModule _bridge; SubViewport _view = null!; Camera3D _cam = null!; ShaderMaterial? _floor, _chrome; OmniLight3D _shine = null!; bool _on, _drawn; float _look;
    /// <summary>For tests: draw it also while nobody can see it, as it was before.</summary>
    public static bool Always;

    public BowMirror(ArkModule bridge) { _bridge = bridge; Name = "Mirror"; }

    public override void _Ready()
    {
        ProcessPriority = 900;      // after the eye and the sky have moved
        _floor = Mats.Get("glass_floor") as ShaderMaterial; _chrome = Mats.Get("chrome") as ShaderMaterial;
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.50f, 0.45f, 0.40f), AmbientLightEnergy = 0.05f, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Linear, TonemapExposure = 1f,
        };
        _view = new SubViewport
        {
            Name = "View", Size = new Vector2I(960, 540), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, UseHdr2D = true, PositionalShadowAtlasSize = 0, HandleInputLocally = false, GuiDisableInput = true,
            Msaa3D = Viewport.Msaa.Disabled, ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa, MeshLodThreshold = 3f,
        };
        _cam = new Camera3D { Name = "Eye", CullMask = Seen, Environment = env, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        _view.AddChild(_cam); AddChild(_view); _cam.MakeCurrent();
        // a soft wash of the world's own colour over the desks and frames, from its side of the glass
        _shine = new OmniLight3D { Name = "WorldShine", OmniRange = 22, OmniAttenuation = 0.6f, LightEnergy = 0, LightSpecular = 0.2f, LightVolumetricFogEnergy = 0, ShadowEnabled = false, Visible = false, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(_shine);
        _floor?.SetShaderParameter(Nm.Of("mirror"), _view.GetTexture()); _floor?.SetShaderParameter(Nm.Of("mirror_on"), 0f);
        CallDeferred(nameof(Mark));
    }

    /// <summary>Choose what the floor shows: everything on the bridge but the glass and what lies under it, and the sky.</summary>
    void Mark()
    {
        if (_bridge.Model != null) { Tag(_bridge.Model); foreach (var f in _bridge.Model.FindChildren("mv_floor_glass*", "VisualInstance3D", true, false).OfType<VisualInstance3D>()) f.Layers = FloorOnly; }
        if (_bridge is GlassBridge { Helm: { } h }) Tag(h);
        if (SpaceView.I?.GetNodeOrNull<VisualInstance3D>("Sky") is { } sky) sky.Layers |= Seen;
    }
    static void Tag(Node n)
    {
        string name = n.Name; if (name.StartsWith("mv_floor_glass") || name.StartsWith("mv_glass") || name.StartsWith("mv_keel")) return;
        if (n is VisualInstance3D v and not Light3D) v.Layers |= Seen;
        foreach (var c in n.GetChildren()) Tag(c);
    }

    public override void _Process(double delta)
    {
        var eye = GetViewport()?.GetCamera3D(); bool on = false;
        if (eye != null && Gfx.Quality != Gfx.Level.Low && _bridge.IsVisibleInTree())
        {
            var l = _bridge.GlobalTransform.AffineInverse() * eye.GlobalPosition; on = l.Y > 0.02f && l.Y < 6f && Mathf.Abs(l.X) < 7.5f && l.Z > -28f && l.Z < 6f;
        }
        if (on != _on) { _on = on; _look = 0; } bool drawn = on && (_warm < 6 || Always || Sees(eye!)); if (drawn != _drawn) { _drawn = drawn; _view.RenderTargetUpdateMode = drawn ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; }
        _warm = !on ? 0 : drawn ? _warm + 1 : _warm; _look = Mathf.MoveToward(_look, on && _warm > 4 ? 1 : 0, (float)delta * 6f); _floor?.SetShaderParameter(Nm.Of("mirror_on"), _look);
        World();
        if (!drawn || eye == null) return;
        var full = GetViewport().GetVisibleRect().Size; float k = 0.5f; var size = new Vector2I(Mathf.Max(64, (int)(full.X * k)), Mathf.Max(36, (int)(full.Y * k))); if (_view.Size != size) { _view.Size = size; _warm = 0; _look = 0; _floor?.SetShaderParameter(Nm.Of("mirror_on"), 0f); }
        var t = eye.GetCameraTransform(); float floor = _bridge.GlobalPosition.Y; static Vector3 Flip(Vector3 v) => new(v.X, -v.Y, v.Z);
        _cam.GlobalTransform = new Transform3D(new Basis(Flip(t.Basis.X), -Flip(t.Basis.Y), Flip(t.Basis.Z)), new Vector3(t.Origin.X, 2 * floor - t.Origin.Y, t.Origin.Z));
        _cam.Fov = eye.Fov; _cam.Near = Mathf.Max(0.02f, eye.Near); _cam.Far = eye.Far;
    }

    /// <summary>
    /// Is any of the glass floor in the picture, or nearly? Nobody misses a reflection that is behind his back. From the approach only what the
    /// doorway lets through counts. The plate is laid before the eye and cut with the edges of the picture; what is left over is what can be seen.
    /// </summary>
    bool Sees(Camera3D eye)
    {
        const float half = 5.6f, far = -28, door = 0.95f; var full = GetViewport().GetVisibleRect().Size; var at = _bridge.GlobalTransform.AffineInverse() * eye.GlobalPosition;
        float ty = Mathf.Tan(Mathf.DegToRad(Mathf.Min(150, eye.Fov) * 0.5f)), tx = ty * full.X / Mathf.Max(1, full.Y); ty = ty * 1.12f + 0.08f; tx = tx * 1.12f + 0.08f;       // a little more than the picture, for a quick turn
        Span<Vector3> a = stackalloc Vector3[12], b = stackalloc Vector3[12]; int n = 4;
        if (at.Z < 0.5f) { a[0] = new(-half, 0, 0); a[1] = new(half, 0, 0); a[2] = new(half, 0, far); a[3] = new(-half, 0, far); }
        else { float X(float side, float z) => at.X + (side * door - at.X) * (at.Z - z) / (at.Z - 0.3f); a[0] = new(X(-1, 0), 0, 0); a[1] = new(X(1, 0), 0, 0); a[2] = new(X(1, far), 0, far); a[3] = new(X(-1, far), 0, far); }
        var into = eye.GetCameraTransform().AffineInverse() * _bridge.GlobalTransform; for (int i = 0; i < 4; i++) a[i] = into * a[i];
        float Off(int plane, Vector3 v) => plane switch { 0 => -v.Z - 0.02f, 1 => -v.Z * tx - v.X, 2 => -v.Z * tx + v.X, 3 => -v.Z * ty - v.Y, _ => -v.Z * ty + v.Y };
        for (int p = 0; p < 5; p++)
        {
            int m = 0; for (int i = 0; i < n; i++) { var u = a[i]; var v = a[(i + 1) % n]; float du = Off(p, u), dv = Off(p, v); if (du >= 0) b[m++] = u; if (du >= 0 != dv >= 0) b[m++] = u.Lerp(v, du / (du - dv)); }
            if (m == 0) return false; n = m; b[..m].CopyTo(a);
        }
        return true;
    }

    /// <summary>Colour of the world outside, on the frames and over the room.</summary>
    void World()
    {
        if (SpaceView.I is not { } sv) return;
        var c = sv.WorldShine; float e = Mathf.Max(c.R, Mathf.Max(c.G, c.B)); var d = sv.WorldDirection.Normalized();
        _chrome?.SetShaderParameter(Nm.Of("world_dir"), d); _chrome?.SetShaderParameter(Nm.Of("world_shine"), new Vector3(c.R, c.G, c.B) * Mathf.Min(1f, 2.6f));
        _shine.Visible = _on && e > 0.004f; if (!_shine.Visible) return;
        _shine.LightColor = new Color(c.R / e, c.G / e, c.B / e).Lerp(Colors.White, 0.18f); _shine.LightEnergy = Mathf.Min(1.1f, 2.4f * e);
        _shine.GlobalPosition = _bridge.GlobalTransform * new Vector3(0, 1.2f, -13f) + new Vector3(d.X, d.Y * 0.8f, d.Z) * 13f;
    }
}
