using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>Sound on open ground: carries far, with nothing between.</summary>
public static class LandEar
{
    public static AudioStreamPlayer3D? At(string cue, Node3D parent, Vector3 at, float db = 0, float pitch = 1, float size = 14, float far = 600) { if (!parent.IsInsideTree() || Sfx.I.Find(cue) is not { } s) return null; var p = new AudioStreamPlayer3D { Stream = s, VolumeDb = db, PitchScale = pitch, UnitSize = size, MaxDistance = far, Bus = "Fx", AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance, AttenuationFilterCutoffHz = 9000 }; parent.AddChild(p); p.GlobalPosition = at; p.Finished += p.QueueFree; p.Play(); return p; }
}

/// <summary>Everything that happens in the air and on the ground while he is out: weather near the eye, what strikes and how it is announced, jets, dust, and what harm does to his sight.</summary>
public partial class LandFx : Node3D
{
    public static LandFx? I { get; private set; } public const float PulseSpeed = 36; public ILandOne? Visit; public LandWorld World = null!; public float Shake { get; private set; }
    sealed class Blow { public Strike K = null!; public MeshInstance3D? Patch; public ShaderMaterial? Skin; public GpuParticles3D? Warn; public OmniLight3D? Light; public AudioStreamPlayer3D? Hum; public LandStrider? Beast; public float Age; public bool Hit; }
    readonly List<Blow> _b = new(); readonly List<(Node3D n, float left)> _gone = new(); ColorRect _hurt = null!; ShaderMaterial _hurtM = null!; CanvasLayer _over = null!; float _fresh, _flash, _out, _shake, _pr = -1, _pfar, _t, _far = 6; bool _dying; GpuParticles3D _rain = null!, _grit = null!, _jet = null!; OmniLight3D _jetL = null!; AudioStreamPlayer? _jetS; readonly RandomNumberGenerator _r = new(); LandLook L => World.Look;

    public override void _EnterTree() => I = this; public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _over = new CanvasLayer { Layer = 40 }; AddChild(_over); _hurtM = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/land/hurt.gdshader") }; _hurt = new ColorRect { Material = _hurtM, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false }; _hurt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _over.AddChild(_hurt);
        _rain = Streaks(3600, 0.62f, new Vector3(15, 1, 15), new Vector3(0, -1, 0), 17, 0.55f, new Vector3(0.75f, 0.80f, 0.86f), 0.55f, 0.0035f); _grit = Streaks(520, 1.5f, new Vector3(16, 3, 16), new Vector3(1, 0, 0), 11, 0.42f, new Vector3(0.9f, 0.8f, 0.66f), 0.30f, 0.004f); AddChild(_rain); AddChild(_grit); _rain.Emitting = _grit.Emitting = false;
        _jet = Puffs(46, 0.5f, 0.10f, 0.9f, 5, 9, 12, Vector3.Down, 0, 3, new Color(0.72f, 0.70f, 0.68f), 0.35f, false, 0.12f, new Vector3(0.9f, 0.42f, 0.12f)); AddChild(_jet); _jet.Emitting = false; _jetL = new OmniLight3D { LightColor = new Color("#ffb070"), LightEnergy = 0, OmniRange = 5 }; AddChild(_jetL);
    }

    // ------------------------------------------------ makers
    static Curve Line(params (float x, float y)[] p) { var c = new Curve(); foreach (var (x, y) in p) c.AddPoint(new Vector2(x, y)); return c; }
    /// <summary>A cloud of soft lumps: how many, how long they last, from what size to what size, how fast, how wide, which way.</summary>
    public GpuParticles3D Puffs(int n, float life, float s0, float s1, float v0, float v1, float spread, Vector3 dir, float fall, float damp, Color tint, float dense, bool once, float round = 0.3f, Vector3? glow = null, float soft = 0.4f, float ring = 0) => Cloud(L, n, life, s0, s1, v0, v1, spread, dir, fall, damp, tint, dense, once, round, glow, soft, ring);
    public static GpuParticles3D Cloud(LandLook L, int n, float life, float s0, float s1, float v0, float v1, float spread, Vector3 dir, float fall, float damp, Color tint, float dense, bool once, float round = 0.3f, Vector3? glow = null, float soft = 0.4f, float ring = 0)
    {
        var m = L.Make("smoke"); if (LandLook.Pic<Texture2D>("puff.png") is { } pf) m.SetShaderParameter(Nm.Of("puff"), pf); if (LandWorld.I is { Airless: true }) m.SetShaderParameter(Nm.Of("lit_"), 1.8f); m.SetShaderParameter(Nm.Of("tint"), tint); m.SetShaderParameter(Nm.Of("dense"), dense); m.SetShaderParameter(Nm.Of("soft"), soft); if (glow is { } g) m.SetShaderParameter(Nm.Of("glow"), g);
        var p = new ParticleProcessMaterial { EmissionShape = ring > 0 ? ParticleProcessMaterial.EmissionShapeEnum.Ring : ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = round, EmissionRingRadius = ring, EmissionRingInnerRadius = ring * 0.7f, EmissionRingHeight = 0.2f, EmissionRingAxis = Vector3.Up, Direction = dir, Spread = spread, InitialVelocityMin = v0, InitialVelocityMax = v1, Gravity = new Vector3(L.WindWay.X, 0, L.WindWay.Y) * 1.2f * L.Wind + new Vector3(0, -fall, 0), DampingMin = damp * 0.8f, DampingMax = damp * 1.2f, AngleMin = 0, AngleMax = 360, AngularVelocityMin = -22, AngularVelocityMax = 22, ScaleMin = 0.75f, ScaleMax = 1.3f, ScaleCurve = new CurveTexture { Curve = Line((0, s0 / s1), (0.25f, 0.55f + 0.45f * s0 / s1), (1, 1)) }, AlphaCurve = new CurveTexture { Curve = Line((0, 0), (0.08f, 1), (0.45f, 0.62f), (1, 0)) } };
        return new GpuParticles3D { Amount = n, Lifetime = life, OneShot = once, Explosiveness = once ? 0.9f : 0, Randomness = 0.4f, ProcessMaterial = p, DrawPass1 = new QuadMesh { Size = Vector2.One * s1, Material = m }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-20, -6, -20), new Vector3(40, 60, 40)), Emitting = !once, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
    }
    GpuParticles3D Streaks(int n, float life, Vector3 box, Vector3 dir, float v, float len, Vector3 tint, float strength, float thin)
    {
        var m = L.Make("streak"); m.SetShaderParameter(Nm.Of("tint"), tint); m.SetShaderParameter(Nm.Of("strength"), strength); m.SetShaderParameter(Nm.Of("thin"), thin); var p = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box, Direction = dir, Spread = 3, InitialVelocityMin = v * 0.85f, InitialVelocityMax = v * 1.15f, Gravity = Vector3.Zero, ParticleFlagAlignY = true };
        return new GpuParticles3D { Amount = n, Lifetime = life, Preprocess = life, ProcessMaterial = p, DrawPass1 = new QuadMesh { Size = new Vector2(1, len), Material = m }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-40, -30, -40), new Vector3(80, 60, 80)), LocalCoords = false, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
    }
    static ArrayMesh? _disc; public static ArrayMesh Disc()
    {
        if (_disc != null) return _disc; const int N = 28; var v = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); for (int j = 0; j <= N; j++) for (int i = 0; i <= N; i++) { v.Add(new(i * 2f / N - 1, 0, j * 2f / N - 1)); uv.Add(new(i / (float)N, j / (float)N)); } for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int a = j * (N + 1) + i; ix.AddRange(new[] { a, a + 1, a + N + 2, a, a + N + 2, a + N + 1 }); }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); _disc = new ArrayMesh(); _disc.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return _disc;
    }
    /// <summary>A round piece of marked ground. kind: 0 crawling sparks, 1 a glowing crack, 2 cracked ice, 3 a burn, 4 a shadow.</summary>
    public (MeshInstance3D, ShaderMaterial) Patch(Vector3 at, float r, int kind) { var m = L.Make("patch"); foreach (var f in new[] { "arcs", "crack", "crack_e", "scorch" }) if (LandLook.Pic<Texture2D>(f + ".png") is { } t) m.SetShaderParameter(f, t); m.SetShaderParameter(Nm.Of("kind"), kind); var n = new MeshInstance3D { Mesh = Disc(), MaterialOverride = m, Position = at, Basis = new Basis(Vector3.Up, _r.Randf() * 6.28f) * Basis.FromScale(new Vector3(r, 1, r)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-1.2f, -6, -1.2f), new Vector3(2.4f, 12, 2.4f)), SortingOffset = 0.5f }; AddChild(n); return (n, m); }
    /// <summary>Marked ground that stays: where something dangerous lives, as it shows from the air. The same kinds as Patch.</summary>
    public void Lasting(Vector3 at, float r, int kind, float hot = 1) { var (_, m) = Patch(On(at.X, at.Z), r, kind); m.SetShaderParameter(Nm.Of("t"), kind == 3 ? 0.3f : 0.8f); m.SetShaderParameter(Nm.Of("power"), 1f); if (kind == 1 && hot < 1) m.SetShaderParameter(Nm.Of("hot"), new Vector3(0.10f, 0.07f, 0.04f) * hot * 6); }
    /// <summary>A plume that never stops.</summary>
    public void Steam(Vector3 at, Color tint, float r) { var p = Puffs(46, 5.5f, r * 0.14f, r * 0.85f, 1.2f, 3.4f, 20, Vector3.Up, -0.35f, 0.25f, tint, 0.34f, false, r * 0.25f, null, 0.8f); AddChild(p); p.GlobalPosition = On(at.X, at.Z, 0.3f); }
    /// <summary>Set something off at a place, and clear it away when it is over.</summary>
    void Once(GpuParticles3D p, Vector3 at, float keep = 0) { AddChild(p); p.GlobalPosition = at; if (p.OneShot) p.Restart(); _gone.Add((p, keep > 0 ? keep : (float)p.Lifetime * 1.6f + 0.5f)); }
    Vector3 On(float x, float z, float up = 0) => new(x, World.Land.Near(x, z) + up, z);
    Color Dirt => World.Kind switch { WorldKind.Ice => new Color(0.62f, 0.70f, 0.76f), WorldKind.Ember => new Color(0.12f, 0.105f, 0.10f), _ => new Color(0.24f, 0.205f, 0.165f) };

    // ------------------------------------------------ small things he does
    public void Pulse(Vector3 at, float far) { _pr = 0; _pfar = far; L.Pulse = new Vector4(at.X, at.Z, 0, 1); }
    public void Jet(bool on) { _jet.Emitting = on; if (on) { _jetS = Sfx.I.Play("land_jet", -7, _r.RandfRange(0.95f, 1.05f)); Once(Puffs(16, 0.9f, 0.5f, 1.9f, 1.5f, 3.4f, 85, Vector3.Up, 0.6f, 2.5f, Dirt, 0.34f, true, 0.3f, ring: 0.6f), Visit!.Feet + new Vector3(0, 0.1f, 0)); } else if (_jetS != null && IsInstanceValid(_jetS)) Sfx.I.Fade(_jetS, 0.15f); }
    public void Land(float speed) { Once(Puffs(18, 1.0f, 0.4f, 1.5f, 1, 1 + speed * 0.22f, 80, Vector3.Up, 0.8f, 2.4f, Dirt, Mathf.Clamp(speed * 0.05f, 0.15f, 0.5f), true, 0.2f, ring: 0.5f), Visit!.Feet + new Vector3(0, 0.08f, 0)); Sfx.I.Play("land_thud", Mathf.Clamp(-16 + speed, -14, 0)); _shake = Mathf.Max(_shake, speed * 0.0016f); }
    public void Took(Vector3 at, bool alive) => Once(Puffs(9, 1.3f, 0.05f, 0.34f, 0.15f, 0.5f, 70, Vector3.Up, -0.12f, 0.8f, alive ? new Color(0.42f, 0.46f, 0.14f) : new Color(0.40f, 0.36f, 0.30f), 0.4f, true, 0.06f, alive ? new Vector3(0.18f, 0.28f, 0.03f) : null, 0.1f), at);
    public void Hurt(float harm) { _fresh = Mathf.Max(_fresh, Mathf.Clamp(0.35f + harm * 2.2f, 0, 1)); _shake = Mathf.Max(_shake, 0.012f + harm * 0.05f); Sfx.I.Play("land_hurt", -4 + harm * 10, _r.RandfRange(0.94f, 1.06f)); }
    public void Body(int stage) { Sfx.I.Play("land_body_" + stage, -3); _fresh = Mathf.Max(_fresh, 0.5f); }
    public void Fall() { _dying = true; Sfx.I.Play("land_fall", 0); }

    // ------------------------------------------------ what strikes
    public void Coming(Strike k)
    {
        var at = On(k.X, k.Z); var b = new Blow { K = k }; int kind = k.Look switch { "bolt" => 0, "vent" => 1, "crack" => 2, "fall" => 1, "beast" => 4, _ => -1 }; if (kind >= 0) { (b.Patch, b.Skin) = Patch(at, k.Radius * (kind == 4 ? 1.5f : 1.05f), kind); if (k.Look == "fall") b.Skin.SetShaderParameter(Nm.Of("hot"), new Vector3(0.10f, 0.07f, 0.04f)); else if (World.Airless) b.Skin.SetShaderParameter(Nm.Of("hot"), new Vector3(0.10f, 0.34f, 0.46f)); }
        b.Hum = LandEar.At("land_warn_" + k.Look, this, at + Vector3.Up, 2, _r.RandfRange(0.95f, 1.05f), 12);
        switch (k.Look)
        {
            case "vent": b.Warn = Puffs(26, 1.5f, 0.2f, 1.7f, 0.8f, 2.4f, 24, Vector3.Up, -0.4f, 0.5f, new Color(0.70f, 0.70f, 0.70f), 0.4f, false, k.Radius * 0.4f); break; case "fall": b.Warn = Puffs(30, 1.2f, 0.2f, 1.2f, 0.4f, 1.6f, 60, Vector3.Up, 0.4f, 0.8f, Dirt, 0.4f, false, k.Radius * 0.7f); _shake = Mathf.Max(_shake, 0.010f); break;
            case "cloud": b.Warn = Puffs(40, 5, 1.2f, k.Radius * 0.85f, 0.4f, 1.3f, 80, Vector3.Up, 0.05f, 0.25f, new Color(0.33f, 0.31f, 0.10f), 0.30f, false, k.Radius * 0.45f, new Vector3(0.05f, 0.06f, 0.008f), 1.4f); break; case "beast": b.Beast = LandStrider.Charge(World, Visit!.Feet, at, k.At - (float)k.Born); AddChild(b.Beast); break;
        }
        if (b.Warn != null) { AddChild(b.Warn); b.Warn.GlobalPosition = at + new Vector3(0, 0.15f, 0); } _b.Add(b);
    }
    public void Strike(Strike k)
    {
        if (_b.Find(x => x.K.Id == k.Id) is not { } b) return; b.Hit = true; b.Age = 0; var at = On(k.X, k.Z); float away = Visit!.Feet.DistanceTo(at), near = Mathf.Clamp(1 - away / 40, 0, 1); LandEar.At("land_hit_" + k.Look, this, at + Vector3.Up, 4, _r.RandfRange(0.94f, 1.05f), 26); _shake = Mathf.Max(_shake, 0.05f * near * near);
        switch (k.Look)
        {
            case "bolt": Bolt(at, 1); if (b.Skin != null) { b.Skin.SetShaderParameter(Nm.Of("kind"), 3); b.Skin.SetShaderParameter(Nm.Of("t"), 0f); } Once(Puffs(26, 1.4f, 0.5f, 2.6f, 2, 6, 75, Vector3.Up, 1.5f, 2.6f, Dirt, 0.6f, true, 0.4f, new Vector3(1.2f, 0.55f, 0.2f)), at); Stones(at, 26, 9); break;
            case "vent": Once(Puffs(150, 1.7f, 0.5f, 3.4f, 9, 17, 7, Vector3.Up, 3, 2.2f, World.Kind == WorldKind.Ember ? new Color(0.34f, 0.28f, 0.25f) : new Color(0.80f, 0.80f, 0.80f), 0.7f, false, 0.5f, World.Kind == WorldKind.Ember ? new Vector3(1.4f, 0.45f, 0.08f) : null), at, 3.4f); _ = Cut(_gone[^1].n as GpuParticles3D, 1.5f); Stones(at, 20, 11); break;
            case "fall": Once(Puffs(60, 1.9f, 0.6f, 3.0f, 2, 6, 65, Vector3.Up, 2, 2.2f, Dirt, 0.65f, true, k.Radius * 0.4f, ring: k.Radius * 0.6f), at); Stones(at, 60, 7); _shake = Mathf.Max(_shake, 0.03f); break; case "crack": Once(Puffs(50, 1.6f, 0.4f, 2.2f, 3, 8, 35, Vector3.Up, 3, 1.6f, new Color(0.75f, 0.82f, 0.88f), 0.6f, true, k.Radius * 0.4f), at); Stones(at, 40, 7); b.Skin?.SetShaderParameter(Nm.Of("t"), 1f); break;
        }
    }
    async Task Cut(GpuParticles3D? p, float after) { await ToSignal(GetTree().CreateTimer(after, false), SceneTreeTimer.SignalName.Timeout); if (p != null && IsInstanceValid(p)) p.Emitting = false; }
    void Stones(Vector3 at, int n, float v)
    {
        bool glass = World.Kind == WorldKind.Ember; if (LandKit.Get(World.Airless || glass ? "ice" : "boulders", "pebble_1") is not { } mesh) return; var m = L.Make(World.Airless ? "iceblock" : glass ? "glassblock" : "rock"); if (glass) { LandGlassSkin.Give(m); m.SetShaderParameter(Nm.Of("size"), 0.08f); m.SetShaderParameter(Nm.Of("dust"), 0.2f); } else if (World.Airless) { LandIceSkin.Give(m, World); m.SetShaderParameter(Nm.Of("size"), 0.06f); m.SetShaderParameter(Nm.Of("rime"), 0.2f); } else { LandDressing.Stone(m); m.SetShaderParameter(Nm.Of("beds"), 0f); m.SetShaderParameter(Nm.Of("size"), 0.16f); m.SetShaderParameter(Nm.Of("alive"), 0f); }
        var p = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.6f, Direction = Vector3.Up, Spread = 48, InitialVelocityMin = v * 0.4f, InitialVelocityMax = v, Gravity = new Vector3(0, -(Visit?.Run.W.Gravity ?? 9.8f), 0), ScaleMin = 0.03f, ScaleMax = 0.16f, ParticleFlagRotateY = true, AngleMax = 360 }; var g = new GpuParticles3D { Amount = n, Lifetime = 2.4f, OneShot = true, Explosiveness = 0.96f, ProcessMaterial = p, DrawPass1 = mesh, MaterialOverride = m, VisibilityAabb = new Aabb(new Vector3(-20, -10, -20), new Vector3(40, 30, 40)) }; Once(g, at + new Vector3(0, 0.1f, 0));
    }
    /// <summary>Lightning to a place, and what it does to the light all round.</summary>
    public void Bolt(Vector3 at, float power, float high = 420)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var ix = new List<int>(); var cam = GetViewport().GetCamera3D(); var eye = cam?.GlobalPosition ?? at; float wide = Mathf.Max(1.1f, eye.DistanceTo(at) * 0.012f);
        void Way(Vector3 a, Vector3 b, float jag, float str, int depth) { var p = new List<Vector3> { a, b }; float j = jag; for (int k = 0; k < 7; k++) { var o = new List<Vector3>(); for (int i = 0; i < p.Count - 1; i++) { o.Add(p[i]); var d = p[i + 1] - p[i]; var s = new Vector3(_r.Randfn(), _r.Randfn() * 0.35f, _r.Randfn()); o.Add((p[i] + p[i + 1]) / 2 + s * j * 0.5f); } o.Add(p[^1]); p = o; j *= 0.52f; if (k == 3 && depth < 2) for (int i = 2; i < p.Count - 2; i++) if (_r.Randf() < (depth == 0 ? 0.34f : 0.14f)) { var d = (p[i + 1] - p[i]).Normalized(); var e = p[i] + (d * 0.6f + new Vector3(_r.Randfn(), -0.25f, _r.Randfn()) * 0.6f) * _r.RandfRange(0.10f, 0.30f) * a.DistanceTo(b); e.Y = Mathf.Max(e.Y, at.Y + 12); Way(p[i], e, jag * 0.35f, str * _r.RandfRange(0.25f, 0.55f), depth + 1); } }
            for (int i = 0; i < p.Count; i++) { var d = (p[Math.Min(i + 1, p.Count - 1)] - p[Math.Max(i - 1, 0)]).Normalized(); var side = d.Cross((eye - p[i]).Normalized()).Normalized() * wide * (0.35f + 0.65f * str); float a0 = str * (depth == 0 ? 1 : 1 - i / (float)p.Count); int k = v.Count; v.Add(p[i] - side); v.Add(p[i] + side); uv.Add(new(0, i)); uv.Add(new(1, i)); col.Add(new Color(1, 1, 1, a0)); col.Add(new Color(1, 1, 1, a0)); if (i > 0) ix.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k }); } }
        Way(at + new Vector3(_r.RandfRange(-60, 60), high, _r.RandfRange(-60, 60)), at, high * 0.16f, 1, 0); var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.Color] = col.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        var m = L.Make("bolt"); var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 200 }; AddChild(n); var light = new OmniLight3D { LightColor = new Color(1, 0.93f, 0.86f), LightEnergy = 0, OmniRange = 190, OmniAttenuation = 0.8f, Position = at + new Vector3(0, 16, 0) }; AddChild(light); _ = Flash(n, m, light, power, eye.DistanceTo(at));
    }
    async Task Flash(MeshInstance3D n, ShaderMaterial m, OmniLight3D light, float power, float away) { float t = 0; float[] beats = { 0, 0.07f, 0.16f, 0.24f }; while (t < 0.62f && IsInsideTree()) { t += LandTime.Of(this); float k = 0; for (int i = 0; i < 4; i++) if (t > beats[i]) k = Mathf.Max(k, Mathf.Exp(-(t - beats[i]) * (i == 3 ? 9 : 24)) * (i == 0 ? 1 : 0.55f + 0.15f * i)); m.SetShaderParameter(Nm.Of("power"), k * power); light.LightEnergy = 60 * k * power; _flash = Mathf.Max(_flash, k * power * Mathf.Clamp(1.15f - away / 2600, 0.12f, 1)); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } if (IsInstanceValid(n)) n.QueueFree(); if (IsInstanceValid(light)) light.QueueFree(); }

    // ------------------------------------------------ each frame
    public void Step(float d, Vector3 feet)
    {
        _t += d; if (_pr >= 0) { _pr += d * PulseSpeed; float k = 1 - _pr / _pfar; if (k <= 0) { _pr = -1; L.Pulse = default; } else L.Pulse = new Vector4(L.Pulse.X, L.Pulse.Y, _pr, Mathf.Min(1, k * 1.6f) * (World.Burning ? 0.6f : 1) * Mathf.Clamp(1.1f * Gfx.Brightness / Mathf.Max(0.1f, World.Env.TonemapExposure), 0.3f, 1)); } /* in the dark his eyes are open: the ring is then as much fainter as they are wider */
        _shake = Mathf.MoveToward(_shake, 0, d * (0.012f + _shake * 1.6f)); if (World.Ice is { Felt: null } ice) ice.Felt = k => _shake = Mathf.Max(_shake, k); if (World.Fire is { Felt: null } fire) fire.Felt = k => _shake = Mathf.Max(_shake, k); Shake = _shake + 0.0016f * Mathf.Max(0, L.Wind - 0.7f); _flash = Mathf.MoveToward(_flash, 0, d * 5); L.Flash = _flash; var eye = GetViewport().GetCamera3D()?.GlobalPosition ?? feet;
        // rain and grit go with the eye
        bool roof = Visit != null && Visit.Covered; Rain_(_rain, L.Rain * (roof ? 0 : 1), eye + new Vector3(0, 7, 0), new Vector3(L.WindWay.X * L.Wind * 0.42f, -1, L.WindWay.Y * L.Wind * 0.42f)); Rain_(_grit, World.Airless ? L.Murk * 0.6f : Mathf.Clamp((L.Wind - 0.45f) * 1.4f + L.Murk * 0.5f, 0, 1) * (roof ? 0.3f : 1), eye - new Vector3(L.WindWay.X, 0, L.WindWay.Y) * 7, new Vector3(L.WindWay.X, 0.02f, L.WindWay.Y));
        _jet.GlobalPosition = feet + new Vector3(0, 0.25f, 0); _jetL.GlobalPosition = feet + new Vector3(0, 0.2f, 0); _jetL.LightEnergy = Mathf.MoveToward(_jetL.LightEnergy, _jet.Emitting ? 3 : 0, d * 24);
        for (int i = _b.Count - 1; i >= 0; i--)
        {
            var b = _b[i]; b.Age += d; float now = (float)(Visit?.Run.Time ?? 0), t = Mathf.Clamp((now - (float)b.K.Born) / Mathf.Max(0.1f, b.K.At - (float)b.K.Born), 0, 1); if (!b.Hit) b.Skin?.SetShaderParameter(Nm.Of("t"), t); else if (b.K.Look is "bolt") { b.Skin?.SetShaderParameter(Nm.Of("t"), Mathf.Clamp(b.Age / 3, 0, 1)); b.Skin?.SetShaderParameter(Nm.Of("power"), Mathf.Clamp(1 - (b.Age - 20) / 8, 0, 1)); } else if (b.K.Look is not "crack") b.Skin?.SetShaderParameter(Nm.Of("power"), Mathf.Clamp(1 - b.Age / 3, 0, 1));
            if (b.Hit && b.Warn != null && b.Age > b.K.Lasts) b.Warn.Emitting = false; if (b.K.Look == "beast" && !b.Hit) b.Skin?.SetShaderParameter(Nm.Of("power"), t * 0.9f); if (b.Hit && b.Age > (b.K.Look is "bolt" or "crack" ? 28 : b.K.Lasts + 6)) { b.Patch?.QueueFree(); b.Warn?.QueueFree(); b.Beast?.QueueFree(); _b.RemoveAt(i); }
        }
        for (int i = _gone.Count - 1; i >= 0; i--) { var (n, left) = _gone[i]; left -= d; if (left < 0) { if (IsInstanceValid(n)) n.QueueFree(); _gone.RemoveAt(i); } else _gone[i] = (n, left); }
        // lightning far out over the sea, long before it is over him
        if (World.Kind == WorldKind.Living && L.Storm > 0.22f && (_far -= d) < 0) { _far = _r.RandfRange(4, 15) * Mathf.Lerp(1.6f, 0.6f, L.Storm); float a = Mathf.Atan2(L.Star.X, L.Star.Z) + _r.RandfRange(-0.9f, 0.9f), r = _r.RandfRange(Mathf.Lerp(3600, 700, L.Storm), Mathf.Lerp(4600, 2200, L.Storm)); var at = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); Bolt(at, 0.8f, 700); _ = Rumble(at, r); }
        float sight = Visit?.Run.Sight ?? 0; _fresh = Mathf.MoveToward(_fresh, 0, d * 1.5f); if (_dying) _out = Mathf.MoveToward(_out, 1, d / 3.4f); bool show = sight > 0.01f || _fresh > 0.01f || _out > 0 || L.Chill > 0.45f; _hurt.Visible = show; if (show) { _hurtM.SetShaderParameter(Nm.Of("sight"), sight); _hurtM.SetShaderParameter(Nm.Of("fresh"), _fresh); _hurtM.SetShaderParameter(Nm.Of("out_"), _out); _hurtM.SetShaderParameter(Nm.Of("frost"), Mathf.Clamp((L.Chill - 0.45f) / 0.55f, 0, 1) * (roof ? 0.4f : 1)); _hurtM.SetShaderParameter(Nm.Of("clock"), _t); }
    }
    static void Rain_(GpuParticles3D p, float much, Vector3 at, Vector3 way) { p.GlobalPosition = at; bool on = much > 0.03f; if (p.Emitting != on) p.Emitting = on; if (!on) return; p.AmountRatio = Mathf.Clamp(much, 0.03f, 1); ((ParticleProcessMaterial)p.ProcessMaterial).Direction = way.Normalized(); }
    async Task Rumble(Vector3 at, float away) { await ToSignal(GetTree().CreateTimer(Mathf.Min(9, away / 340), false), SceneTreeTimer.SignalName.Timeout); if (IsInsideTree()) Sfx.I.Play("land_thunder_far", Mathf.Clamp(-4 - away / 400, -20, 0), _r.RandfRange(0.85f, 1.1f)); }
}
