using Ascension.Core;
using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>What moves, burns and sounds on the ember world: the river of rock, the lake at the edge of the day, the chimneys. It knows nothing of rules.</summary>
public partial class LandEmber : Node3D
{
    public LandWorld World = null!; LandLook L => World.Look; Relief R => World.Land; readonly RandomNumberGenerator _r = new(); float _t; /// <summary>The ground was shaken from somewhere: how hard it is felt where he stands.</summary>
    public Action<float>? Felt; readonly List<(OmniLight3D L, float E, float Ph)> _fires = new(); sealed class Stack { public Vector3 Top; public float Next, Blow = 9; public GpuParticles3D Sparks = null!, Smoke = null!; public OmniLight3D Light = null!; public float Hot; } readonly List<Stack> _s = new(); AudioStreamPlayer3D? _hum; float _boom = 11;

    public async Task Start(Func<Task> beat) { _r.Seed = World.Seed ^ 717; var g = await World.Aside(() => Surface(R)); River(g); await beat(); LandWorld.Piece = "river sound"; Voice(); await beat(); LandWorld.Piece = "lake"; Lake(); await beat(); LandWorld.Piece = "mountain"; Mountain(); await beat(); await Cracks(beat); foreach (var k in R.Marks.Where(m => m.What == "chimney")) { LandWorld.Piece = "chimney"; Chimney(k); await beat(); } }

    // ------------------------------------------------ the river
    /// <summary>The surface of the river: every wet corner of the map once, with where it lies along the river and how far from its middle, so that the skin can drift down it.</summary>
    static (Vector3[] V, Vector2[] Uv, Vector2[] U2, int[] Ix) Surface(Relief R)
    {
        int M = Relief.M; float c = Relief.Cell, w = Relief.Wing; var at = new Dictionary<int, int>(); var v = new List<Vector3>(); var uv = new List<Vector2>(); var u2 = new List<Vector2>(); var ix = new List<int>(); var rv = R.River; int V(int i, int j, float y) { int k = j * M + i; if (at.TryGetValue(k, out int o)) { if (y > v[o].Y) v[o] = v[o] with { Y = y }; return o; } float x = i * c - w, z = j * c - w; var (a, d) = Along(rv, x, z); at[k] = o = v.Count; v.Add(new Vector3(x, y, z)); uv.Add(new Vector2(a, d)); u2.Add(new Vector2(1, 0)); return o; }
        for (int j = 1; j < M - 1; j++) for (int i = 1; i < M - 1; i++) { float y = R.Water[j * M + i]; if (y < -900) continue; int p = V(i, j, y), q = V(i + 1, j, y), r = V(i + 1, j + 1, y), s = V(i, j + 1, y); ix.AddRange(new[] { p, q, r, p, r, s }); } return (v.ToArray(), uv.ToArray(), u2.ToArray(), ix.ToArray());
    }
    void River((Vector3[] V, Vector2[] Uv, Vector2[] U2, int[] Ix) g)
    {
        if (g.V.Length == 0) return; var rv = R.River; var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = g.V; arr[(int)Mesh.ArrayType.Normal] = Enumerable.Repeat(Vector3.Up, g.V.Length).ToArray(); arr[(int)Mesh.ArrayType.TexUV] = g.Uv; arr[(int)Mesh.ArrayType.TexUV2] = g.U2; arr[(int)Mesh.ArrayType.Index] = g.Ix; var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); var m = L.Make("lava"); LandGlassSkin.Give(m); AddChild(new MeshInstance3D { Name = "River", Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // its light on whoever walks beside it; the ground works out its own
        float len = 0; for (int i = 0; i < rv.Length - 1; i++) { var a = new Vector2(rv[i].X, rv[i].Z); var b = new Vector2(rv[i + 1].X, rv[i + 1].Z); float l = a.DistanceTo(b); for (float t = 0; t < l; t += 17) { var p = a.Lerp(b, t / l); if (p.Length() > 230 || R.Pool(p.X, p.Y) is not { } y) continue; var o = new OmniLight3D { LightColor = new Color(1, 0.42f, 0.13f), LightEnergy = 2.4f, OmniRange = 19, OmniAttenuation = 1.1f, ShadowEnabled = false, LightSpecular = 0.4f, DistanceFadeEnabled = true, DistanceFadeBegin = 90, DistanceFadeLength = 30, Position = new Vector3(p.X, y + 1.1f, p.Y) }; AddChild(o); _fires.Add((o, 2.4f, _r.Randf() * 6.28f)); } len += l; }
    }
    void Voice()
    {
        if (Sfx.I.Find("land_lava") is { } s_) { if (s_ is AudioStreamOggVorbis ov) ov.Loop = true; _hum = new AudioStreamPlayer3D { Stream = s_, UnitSize = 9, MaxDistance = 190, VolumeDb = 0, Bus = "Fx", AttenuationFilterCutoffHz = 6000 }; AddChild(_hum); _hum.Play(); }
    }
    static (float A, float D) Along((float X, float Z)[] p, float x, float z) { float best = 1e9f, len = 0, a = 0, d = 0; for (int i = 0; i < p.Length - 1; i++) { float ux = p[i + 1].X - p[i].X, uz = p[i + 1].Z - p[i].Z, l = MathF.Sqrt(ux * ux + uz * uz), q = Relief.Clamp01(((x - p[i].X) * ux + (z - p[i].Z) * uz) / (l * l)), dx = x - p[i].X - ux * q, dz = z - p[i].Z - uz * q, e = dx * dx + dz * dz; if (e < best) { best = e; a = len + q * l; d = MathF.Sqrt(e) * MathF.Sign(ux * dz - uz * dx); } len += l; } return (a, d); }
    /// <summary>The point of the river nearest to him.</summary>
    Vector3 Nearest(Vector3 e) { float best = 1e9f; var o = Vector3.Zero; var p = R.River; for (int i = 0; i < p.Length - 1; i++) { float ux = p[i + 1].X - p[i].X, uz = p[i + 1].Z - p[i].Z, q = Relief.Clamp01(((e.X - p[i].X) * ux + (e.Z - p[i].Z) * uz) / (ux * ux + uz * uz)), x = p[i].X + ux * q, z = p[i].Z + uz * q, d = (x - e.X) * (x - e.X) + (z - e.Z) * (z - e.Z); if (d < best) { best = d; o = new Vector3(x, R.Near(x, z), z); } } return o; }

    /// <summary>Where the ground ends in front, the rock lies open under the day: a thin bright line from the ramp, a sea of it from the hill.</summary>
    void Lake() { var m = L.Make("lava"); LandGlassSkin.Give(m); m.SetShaderParameter(Nm.Of("bright"), 1.25f); AddChild(new MeshInstance3D { Name = "Lake", Mesh = new PlaneMesh { Size = Vector2.One * 118000, SubdivideDepth = 48, SubdivideWidth = 48 }, MaterialOverride = m, Position = new Vector3(0, R.Sea, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }

    // ------------------------------------------------ the mountain that burns
    Vector3 _top; bool _burns; GpuParticles3D? _jet; ShaderMaterial? _smoke; float _burst = 4, _since = 99; readonly List<float> _late = new();
    /// <summary>It stands in the lake left of the star, and is the first thing he sees: rock running down it in threads, a fountain at its lip that comes and goes, and a column of smoke lit from under. Too far off to walk to, and just as well.</summary>
    void Mountain()
    {
        if (R.Marks.Find(m => m.What == "fire") is not { } m) return; _burns = true; _top = new Vector3(m.X, m.Y, m.Z); var way = (Vector3.Up + new Vector3(L.WindWay.X, 0, L.WindWay.Y) * 0.34f).Normalized();
        var sm = LandFx.Cloud(L, 96, 84, 135, 620, 9, 14, 5, way, -0.03f, 0.02f, new Color(0.082f, 0.062f, 0.058f), 0.42f, false, 16, new Vector3(0.42f, 0.085f, 0.012f), 60); sm.Preprocess = 84; AddChild(sm); sm.Position = _top + new Vector3(0, 18, 0); sm.VisibilityAabb = new Aabb(new Vector3(-1300, -80, -1300), new Vector3(2600, 1900, 2600)); _smoke = (sm.DrawPass1 as QuadMesh)?.Material as ShaderMaterial;
        var pm = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 9, Direction = Vector3.Up, Spread = 13, InitialVelocityMin = 26, InitialVelocityMax = 66, Gravity = new Vector3(0, -10.3f, 0), ScaleMin = 0.5f, ScaleMax = 1.7f };
        _jet = new GpuParticles3D { Amount = 170, Lifetime = 10, Preprocess = 6, ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = Vector2.One * 0.42f, Material = L.Make("cinder") }, Position = _top, VisibilityAabb = new Aabb(new Vector3(-320, -160, -320), new Vector3(640, 480, 640)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, AmountRatio = 0.2f }; AddChild(_jet);
    }
    void Burning_(float d, Vector3 eye)
    {
        if (!_burns) return; _burst -= d; _since += d; float far = eye.DistanceTo(_top); if (_burst < 0) { _burst = _r.RandfRange(13, 27); _since = 0; _late.Add(far / 340); }
        float up = Relief.Ease(0, 1.1f, _since) * Mathf.Exp(-Mathf.Max(0, _since - 4) * 0.45f); if (_jet != null) _jet.AmountRatio = 0.10f + 0.90f * up; _smoke?.SetShaderParameter(Nm.Of("glow"), new Vector3(0.42f, 0.085f, 0.012f) * (0.7f + 1.6f * up) * (1 - 0.45f * L.Storm));
        // the sound of it takes its time
        for (int i = _late.Count - 1; i >= 0; i--) if ((_late[i] -= d) < 0) { _late.RemoveAt(i); LandEar.At("land_under", this, eye + (_top - eye).Normalized() * 130, -3, _r.RandfRange(0.58f, 0.70f), 60, 900); Felt?.Invoke(0.0025f); }
    }

    // ------------------------------------------------ cracks beside the ways
    readonly List<(OmniLight3D L, float E, float Ph)> _small = new();
    /// <summary>Small old cracks a step or two off the worn ways, with a little of the deep still showing in them: enough to light the sand he walks on.</summary>
    async Task Cracks(Func<Task> beat)
    {
        var mat = L.Make("patch"); foreach (var f in new[] { "arcs", "crack", "crack_e", "scorch" }) if (LandLook.Pic<Texture2D>(f + ".png") is { } t) mat.SetShaderParameter(f, t); mat.SetShaderParameter(Nm.Of("kind"), 1); mat.SetShaderParameter(Nm.Of("t"), 0.9f); mat.SetShaderParameter(Nm.Of("power"), 0.15f); mat.SetShaderParameter(Nm.Of("hot"), new Vector3(1.0f, 0.17f, 0.022f)); var mesh = LandFx.Disc();
        foreach (var way in R.Paths)
        {
            if (way.Name == "crossing") continue; float s = _r.RandfRange(9, 18), side = _r.Randf() < 0.5f ? 1 : -1; while (s < way.Length - 4)
            {
                var (x, _, z) = way.At(s); var (xa, _, za) = way.At(Mathf.Min(way.Length, s + 1)); var w = new Vector2(xa - x, za - z).Normalized(); side = -side; var p = new Vector2(x, z) + new Vector2(-w.Y, w.X) * side * _r.RandfRange(2.5f, 4.8f); s += _r.RandfRange(14, 26); if (p.Length() < 14 || R.Pool(p.X, p.Y) != null) continue; var (gx, gz) = R.Grade(p.X, p.Y, 1.2f); if (gx * gx + gz * gz > 0.3f) continue; bool hot = false; for (int i = 0; i < 6 && !hot; i++) hot = R.Pool(p.X + 7 * Mathf.Cos(i * 1.047f), p.Y + 7 * Mathf.Sin(i * 1.047f)) != null; if (hot) continue;
                float r = _r.RandfRange(0.9f, 1.8f); var at = new Vector3(p.X, R.Near(p.X, p.Y), p.Y); AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = at, Basis = new Basis(Vector3.Up, _r.Randf() * 6.28f) * Basis.FromScale(new Vector3(r, 1, r)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-1.2f, -4, -1.2f), new Vector3(2.4f, 8, 2.4f)), VisibilityRangeEnd = 120, SortingOffset = -0.5f });
                var o = new OmniLight3D { LightColor = new Color(1, 0.38f, 0.12f), LightEnergy = 1.5f, OmniRange = 5.2f + 1.3f * r, OmniAttenuation = 0.9f, ShadowEnabled = false, LightSpecular = 0.5f, LightVolumetricFogEnergy = 0, DistanceFadeEnabled = true, DistanceFadeBegin = 80, DistanceFadeLength = 25, Position = at + new Vector3(0, 0.55f, 0) }; AddChild(o); _small.Add((o, 0.55f + 0.38f * r, _r.Randf() * 6.28f));
            }
            await beat();
        }
    }

    // ------------------------------------------------ the chimneys
    void Chimney(Mark k)
    {
        {
            var top = new Vector3(k.X, k.Y, k.Z); var c = new Stack { Top = top, Next = _r.RandfRange(2, 16) }; var pm = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.35f, Direction = Vector3.Up, Spread = 16, InitialVelocityMin = 3.5f, InitialVelocityMax = 10.5f, Gravity = new Vector3(L.WindWay.X * 1.2f, -5.4f, L.WindWay.Y * 1.2f), DampingMin = 0.2f, DampingMax = 0.9f, ScaleMin = 0.5f, ScaleMax = 1.7f, TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.35f, TurbulenceNoiseScale = 2.5f }; var mat = L.Make("cinder");
            c.Sparks = new GpuParticles3D { Amount = 90, Lifetime = 2.6f, Preprocess = 2, ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = Vector2.One * 0.10f, Material = mat }, Position = top, VisibilityAabb = new Aabb(new Vector3(-9, -9, -9), new Vector3(18, 26, 18)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, AmountRatio = 0.10f }; AddChild(c.Sparks);
            c.Light = new OmniLight3D { LightColor = new Color(1, 0.44f, 0.14f), LightEnergy = 1.2f, OmniRange = 9 + k.Size * 1.6f, ShadowEnabled = false, Position = top + new Vector3(0, 0.8f, 0), DistanceFadeEnabled = true, DistanceFadeBegin = 190, DistanceFadeLength = 40 }; AddChild(c.Light); _s.Add(c);
            if (k.Seed < 4 && LandFx.Cloud(L, 34, 9, 0.8f + 0.12f * k.Size, 5.5f + 0.7f * k.Size, 1.4f, 3.0f, 9, Vector3.Up, -0.25f, 0.12f, new Color(0.115f, 0.095f, 0.085f), 0.30f, false, 0.3f, new Vector3(0.20f, 0.045f, 0.006f), 1.2f) is { } sm) { c.Smoke = sm; sm.Preprocess = 9; AddChild(sm); sm.Position = top + new Vector3(0, 0.2f, 0); sm.VisibilityAabb = new Aabb(new Vector3(-30, -4, -30), new Vector3(60, 60, 60)); }
        }
    }

    public void Step(float d, Vector3 eye, Vector3 feet, bool there)
    {
        _t += d; Burning_(d, eye); foreach (var (l, e, ph) in _small) l.LightEnergy = e * (0.86f + 0.14f * Mathf.Sin(_t * 1.1f + ph) * Mathf.Sin(_t * 0.7f + ph * 3)); foreach (var (l, e, ph) in _fires) l.LightEnergy = e * (0.88f + 0.12f * Mathf.Sin(_t * 2.1f + ph) * Mathf.Sin(_t * 1.3f + ph * 2)); if (_hum != null) { var p = Nearest(eye); _hum.GlobalPosition = p; _hum.VolumeDb = -1 + 4 * World.Worry; }
        foreach (var c in _s)
        {
            c.Next -= d; c.Blow += d; if (c.Next < 0) { c.Next = _r.RandfRange(7, 26) * (1 - 0.5f * World.Worry); c.Blow = 0; float near = eye.DistanceTo(c.Top); if (near < 260) LandEar.At("land_spit", this, c.Top, 0, _r.RandfRange(0.85f, 1.15f), 17, 380); Felt?.Invoke(0.010f * Mathf.Pow(Mathf.Clamp(1 - near / 70, 0, 1), 2)); }
            float up = Relief.Ease(0, 0.25f, c.Blow) * Mathf.Exp(-Mathf.Max(0, c.Blow - 0.7f) * 0.9f); c.Sparks.AmountRatio = Mathf.Clamp(0.08f + 0.9f * up, 0.05f, 1); c.Sparks.SpeedScale = 0.8f + 0.5f * up; c.Light.LightEnergy = 0.9f + 0.4f * Mathf.Sin(_t * 3 + c.Top.X) + 7 * up;
        }
        // the ground talks here too: a long way down, and never quite asleep
        if ((_boom -= d) < 0) { float w = World.Worry; _boom = _r.RandfRange(9, 24) * Mathf.Lerp(1.3f, 0.4f, w); float a = _r.Randf() * Mathf.Tau, r = _r.RandfRange(90, 260); LandEar.At("land_under", this, feet + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), Mathf.Lerp(-6, 3, w), _r.RandfRange(0.85f, 1.15f), 40, 900); if (w > 0.35f) Felt?.Invoke(0.004f + 0.009f * w * _r.Randf()); }
    }
}

/// <summary>Pictures and numbers that everything made of black glass needs.</summary>
public static class LandGlassSkin
{
    static readonly float[] Tile = { 5, 6, 2.4f, 2.6f, 3.2f, 2.2f }, High = { 0.156f, 0.489f, 0.1935f, 0.0389f, 0.0896f, 0.0439f }, Rough = { 0.17f, 0.60f, 0.46f, 0.90f, 0.48f, 0.50f };
    public static void Give(ShaderMaterial m) { if (LandLook.Pic<Texture>("ember_a.jpg") is { } a) m.SetShaderParameter(Nm.Of("tex_a"), a); if (LandLook.Pic<Texture>("ember_n.jpg") is { } n) m.SetShaderParameter(Nm.Of("tex_n"), n); m.SetShaderParameter(Nm.Of("tile"), Tile); m.SetShaderParameter(Nm.Of("high"), High); m.SetShaderParameter(Nm.Of("rough_of"), Rough); }
}
