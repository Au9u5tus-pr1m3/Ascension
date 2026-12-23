using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>Meshes of the landing's models by name, each loaded once.</summary>
public static class LandKit
{
    static readonly Dictionary<string, Dictionary<string, Mesh>> _all = new();
    public static Dictionary<string, Mesh> Set(string file)
    {
        if (_all.TryGetValue(file, out var had)) return had; var d = new Dictionary<string, Mesh>(); var p = $"res://assets/models/land/{file}.glb"; if (ResourceLoader.Exists(p) && Keep.Load<PackedScene>(p) is { } s) { var n = s.Instantiate(); void Walk(Node k) { if (k is MeshInstance3D m && m.Mesh != null) d[m.Name.ToString()] = m.Mesh; foreach (var c in k.GetChildren()) Walk(c); } Walk(n); n.Free(); } else GD.PushWarning($"[land] no model {file}"); return _all[file] = d;
    }
    /// <summary>A whole model with its moving parts, or null when it is not made yet.</summary>
    public static Node3D? Scene(string file) { var p = $"res://assets/models/land/{file}.glb"; return ResourceLoader.Exists(p) && Keep.Load<PackedScene>(p) is { } s ? s.Instantiate<Node3D>() : null; }
    public static Mesh? Get(string file, string name) => Set(file).TryGetValue(name, out var m) ? m : null;
}

/// <summary>Stands everything that LandDress has decided on: great things one by one, the rest gathered by the square.</summary>
public partial class LandDressing : Node3D
{
    const float Square = 96; LandLook _l = null!; Relief _r = null!; readonly Dictionary<string, ShaderMaterial> _m = new(); StaticBody3D _solid = null!; public ShaderMaterial? BellSkin;
    static readonly Dictionary<string, (string File, string Name, int Takes, string Skin, float Far, bool Shadow)> Kinds = new()
    {
        ["sail"] = ("sails", "sail_", 3, "sail", 0, true), ["sail_small"] = ("sails", "sail_small_", 2, "sail", 230, true), ["frond"] = ("fronds", "frond_", 3, "frond", 150, true), ["shelf"] = ("shelves", "shelf_", 3, "shelf", 210, true), ["shells"] = ("shells", "shells_", 2, "shell", 90, false),
        ["big"] = ("boulders", "big_", 6, "rock", 0, true), ["mid"] = ("boulders", "mid_", 4, "rock_small", 260, true), ["columns"] = ("columns", "columns_", 3, "columns", 0, true), ["wall"] = ("walls", "wall_", 3, "wall", 0, true),
    };
    readonly Dictionary<GeometryInstance3D, GeometryInstance3D.ShadowCastingSetting> _cast = new(); public void CastNone(bool none) { foreach (var c in GetChildren()) if (c is GeometryInstance3D g) { if (none) { _cast[g] = g.CastShadow; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } else if (_cast.TryGetValue(g, out var was)) g.CastShadow = was; } if (!none) _cast.Clear(); }
    public void Solid_(bool on) => _solid.CollisionLayer = on ? 1u : 0u;
    public async Task Build(LandDress dress, LandLook look, Relief r, Func<Task> beat)
    {
        _l = look; _r = r; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _solid = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; AddChild(_solid); var gather = new Dictionary<(string, int, int, int), List<Transform3D>>();
        await Shapes(dress); int n_ = 0; foreach (var s in dress.All)
        {
            if (++n_ % 6 == 0) await beat(); var k = Kinds[s.What]; int take = s.Take % k.Takes; var b = Basis.FromEuler(new Vector3(s.TiltX, 0, s.TiltZ)) * new Basis(Vector3.Up, s.Yaw); var t = new Transform3D(b.Scaled(new Vector3(1, 1, 1) * s.Size), new Vector3(s.X, s.Y, s.Z)); t.Basis = b * Basis.FromScale(Vector3.One * s.Size);
            if (k.Far == 0) One(k, take, t, s); else { var key = (s.What, take, (int)MathF.Floor(s.X / Square), (int)MathF.Floor(s.Z / Square)); if (!gather.TryGetValue(key, out var l)) gather[key] = l = new(); l.Add(t); }
            if (s.What == "mid" && s.Size > 0.34f) Solid(k, take, t);
        }
        foreach (var ((what, take, i, j), l) in gather) { await beat(); var k = Kinds[what]; if (LandKit.Get(k.File, k.Name + (take + 1)) is not { } mesh) continue; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = l.Count }; for (int q = 0; q < l.Count; q++) mm.SetInstanceTransform(q, l[q]); AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Skin(k.Skin, k.Far), VisibilityRangeEnd = k.Far + Square * 0.75f, CastShadow = k.Shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }); }
    }
    public ShaderMaterial Skin(string s, float far = 0)
    {
        if (_m.TryGetValue(s, out var m)) return m; string file = s switch { "rock_small" or "columns" or "wall" => "rock", "shelf" => "shelf", _ => s }; m = _l.Make(file); _m[s] = m; if (file == "rock") Stone(m); if (far > 0) m.SetShaderParameter("far_out", far);
        if (s == "sail" && LandLook.Pic<Texture2D>("web.png") is { } w) m.SetShaderParameter("web", w); if (s == "columns") { m.SetShaderParameter("beds", 0f); m.SetShaderParameter("columns", 1f); m.SetShaderParameter("size", 0.7f); m.SetShaderParameter("alive", 0.5f); } if (s == "rock_small") { m.SetShaderParameter("beds", 0f); m.SetShaderParameter("size", 0.42f); } if (s == "rock") { m.SetShaderParameter("beds", 0f); m.SetShaderParameter("size", 0.8f); } if (s == "wall") m.SetShaderParameter("size", 0.9f); return m;
    }
    public static void Stone(ShaderMaterial m)
    {
        m.SetShaderParameter("tex_a", LandLook.Pic<CompressedTexture2DArray>("living_a.jpg")!); m.SetShaderParameter("tex_n", LandLook.Pic<CompressedTexture2DArray>("living_n.jpg")!); m.SetShaderParameter("tile", new float[] { 4f, 6f, 1.8f, 2.4f, 2.6f, 1.8f, 2.2f }); m.SetShaderParameter("rough_of", new float[] { 0.80f, 0.82f, 0.62f, 0.86f, 0.95f, 0.85f, 0.5f });
    }
    void One((string File, string Name, int Takes, string Skin, float Far, bool Shadow) k, int take, Transform3D t, Stand s)
    {
        if (LandKit.Get(k.File, k.Name + (take + 1)) is not { } mesh) return; AddChild(new MeshInstance3D { Mesh = mesh, Transform = t, MaterialOverride = Skin(k.Skin), CastShadow = GeometryInstance3D.ShadowCastingSetting.On, LodBias = 0.8f }); if (s.What is "big" or "wall") Solid(k, take, t); else if (s.What == "columns") Solid(k, take, t, true); else if (s.What == "sail") _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.05f * s.Size, Height = 0.5f * s.Size }, Position = t.Origin + new Vector3(0, 0.25f * s.Size, 0) });
    }
    readonly Dictionary<string, Shape3D> _shapes = new(); static readonly Dictionary<string, Vector3[]> _hull = new();
    /// <summary>The outer points of every kind of rock, worked out once on other threads.</summary>
    static async Task Shapes(LandDress dress)
    {
        var want = dress.All.Where(s => s.What == "big" || s.What == "mid" && s.Size > 0.34f).Select(s => { var k = Kinds[s.What]; return (k.File, Name: k.Name + (s.Take % k.Takes + 1)); }).Distinct().Where(x => !_hull.ContainsKey(x.File + "/" + x.Name)).ToList(); var faces = new List<(string Key, Vector3[] F)>(); foreach (var (f, n) in want) if (LandKit.Get(f, n) is { } m) faces.Add((f + "/" + n, (Vector3[])m.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex]));
        if (faces.Count == 0) return; var o = new Vector3[faces.Count][]; await Task.Run(() => Parallel.For(0, faces.Count, i => o[i] = Hull(faces[i].F, 1 / 0.96f))); for (int i = 0; i < o.Length; i++) _hull[faces[i].Key] = o[i];
    }
    void Solid((string File, string Name, int Takes, string Skin, float Far, bool Shadow) k, int take, Transform3D t, bool rough = false)
    {
        string name = k.Name + (take + 1); float size = t.Basis.X.Length(); if (_hull.TryGetValue(k.File + "/" + name, out var pts) && !rough && k.File != "walls") { string q = $"{k.File}/{name}/{Mathf.Round(size * 10) / 10:0.0}"; if (!_shapes.TryGetValue(q, out var hs)) { float z = Mathf.Round(size * 10) / 10 * 0.96f; _shapes[q] = hs = new ConvexPolygonShape3D { Points = pts.Select(p => p * z).ToArray() }; } _solid.AddChild(new CollisionShape3D { Shape = hs, Transform = new Transform3D(t.Basis.Orthonormalized(), t.Origin) }); return; }
        string key = rough || k.File == "walls" ? $"{k.File}/{name}/{size:0.00}" : $"{k.File}/{name}/{Mathf.Round(size * 10) / 10:0.0}"; if (!_shapes.TryGetValue(key, out var sh)) { if (LandKit.Get(k.File, name) is not { } mesh) return; if (rough || k.File == "walls") { var f = mesh.GetFaces(); for (int i = 0; i < f.Length; i++) f[i] *= size; sh = new ConcavePolygonShape3D { Data = f }; } else { var f = mesh.GetFaces(); var p = Hull(f, Mathf.Round(size * 10) / 10); sh = new ConvexPolygonShape3D { Points = p }; } _shapes[key] = sh; } _solid.AddChild(new CollisionShape3D { Shape = sh, Transform = new Transform3D(t.Basis.Orthonormalized(), t.Origin) });
    }
    /// <summary>The few outermost points of a rock: enough for feet, cheap to stand on.</summary>
    static Vector3[] Hull(Vector3[] f, float size) { var o = new List<Vector3>(); for (int i = 0; i < 42; i++) { float y = 1 - 2 * (i + 0.5f) / 42, r = MathF.Sqrt(1 - y * y), a = i * 2.39996f; var d = new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a)); float best = -1e9f; Vector3 p = default; foreach (var v in f) { float e = v.Dot(d); if (e > best) { best = e; p = v; } } p *= size * 0.96f; if (!o.Any(q => q.DistanceSquaredTo(p) < 0.0004f)) o.Add(p); } return o.ToArray(); }

    /// <summary>A model that stands once: the arch, a stack, the hollow. Its rough twin (name_col) is what one can touch.</summary>
    public MeshInstance3D? Great(string file, string name, Transform3D t, float grain, bool solid = true)
    {
        if (LandKit.Get(file, name) is not { } mesh) return null; string skin = "great" + grain; if (!_m.TryGetValue(skin, out var m)) { m = _l.Make("rock"); Stone(m); m.SetShaderParameter("size", grain); _m[skin] = m; } var n = new MeshInstance3D { Name = name, Mesh = mesh, Transform = t, MaterialOverride = m }; AddChild(n);
        if (solid) { float k = t.Basis.X.Length(); var f = (LandKit.Get(file, name + "_col") ?? mesh).GetFaces(); for (int i = 0; i < f.Length; i++) f[i] *= k; _solid.AddChild(new CollisionShape3D { Shape = new ConcavePolygonShape3D { Data = f, BackfaceCollision = true }, Transform = new Transform3D(t.Basis.Orthonormalized(), t.Origin) }); } return n;
    }
}
