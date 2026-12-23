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
    LandLook _l = null!; Relief _r = null!; readonly Dictionary<string, ShaderMaterial> _m = new(); StaticBody3D _solid = null!; public ShaderMaterial? BellSkin;
    /// <summary>How finely each kind is gathered (metres a square), how readily it is drawn more simply, and how far from the eye it still casts a shadow.</summary>
    static readonly Dictionary<string, (float Square, float Lod, float Cast)> Thrift = new() { ["sail_small"] = (40, 0.7f, 70), ["frond"] = (20, 0.6f, 48), ["shelf"] = (40, 0.6f, 55), ["shells"] = (32, 0.6f, 0), ["mid"] = (32, 0.45f, 62), ["sail"] = (0, 0.8f, 190), ["big"] = (0, 0.42f, 130), ["columns"] = (0, 0.42f, 150), ["wall"] = (0, 0.42f, 190), ["berg"] = (0, 0.42f, 130), ["chunk"] = (32, 0.45f, 62), ["plate"] = (0, 0.42f, 150), ["tooth"] = (16, 0.6f, 120), ["choir"] = (0, 0.6f, 120), ["flower"] = (16, 1f, 24), ["husk"] = (16, 0.6f, 40), ["shard"] = (0, 0.55f, 170) };
    readonly List<(GeometryInstance3D N, Vector3 At, float Reach)> _casts = new(); int _castAt;
    /// <summary>Shadows only from what is near enough for them to be seen. A few are looked at each frame.</summary>
    public void Look(Vector3 eye) { for (int i = 0; i < 40 && _casts.Count > 0; i++) { _castAt = (_castAt + 1) % _casts.Count; var (n, at, r) = _casts[_castAt]; float d = at.DistanceTo(eye); bool on = n.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off; if (on ? d > r + 8 : d < r) n.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On; } }
    static readonly Dictionary<string, (string File, string Name, int Takes, string Skin, float Far, bool Shadow)> Kinds = new()
    {
        ["sail"] = ("sails", "sail_", 3, "sail", 0, true), ["sail_small"] = ("sails", "sail_small_", 2, "sail", 230, true), ["frond"] = ("fronds", "frond_", 3, "frond", 150, true), ["shelf"] = ("shelves", "shelf_", 3, "shelf", 210, true), ["shells"] = ("shells", "shells_", 2, "shell", 90, false),
        ["big"] = ("boulders", "big_", 6, "rock", 0, true), ["mid"] = ("boulders", "mid_", 4, "rock_small", 260, true), ["columns"] = ("columns", "columns_", 3, "columns", 0, true), ["wall"] = ("walls", "wall_", 3, "wall", 0, true),
        ["berg"] = ("ice", "big_", 5, "ice_block", 0, true), ["chunk"] = ("ice", "mid_", 4, "ice_small", 260, true), ["plate"] = ("ice", "plate_", 3, "ice_plate", 0, true), ["tooth"] = ("ice", "tooth_", 4, "ice_tooth", 420, true), ["choir"] = ("ice", "choir_", 3, "ice_choir", 0, true), ["flower"] = ("", "", 3, "rime", 70, true), ["husk"] = ("finds", "pod", 1, "husk_", 110, true), ["shard"] = ("shards", "shard_", 5, "ice_tooth", 0, true),
    };
    readonly Dictionary<GeometryInstance3D, GeometryInstance3D.ShadowCastingSetting> _cast = new(); public void CastNone(bool none) { foreach (var c in GetChildren()) if (c is GeometryInstance3D g) { if (none) { _cast[g] = g.CastShadow; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } else if (_cast.TryGetValue(g, out var was)) g.CastShadow = was; } if (!none) _cast.Clear(); }
    public void Solid_(bool on) => _solid.CollisionLayer = on ? 1u : 0u;
    public async Task Build(LandDress dress, LandLook look, Relief r, Func<Task> beat)
    {
        _l = look; _r = r; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _solid = new StaticBody3D { CollisionLayer = 1, CollisionMask = 0 }; AddChild(_solid); var gather = new Dictionary<(string, int, int, int), List<Transform3D>>();
        LandWorld.Piece = "shapes"; await Shapes(dress); LandWorld.I?.Fresh_(); int n_ = 0; foreach (var s in dress.All)
        {
            if (++n_ % 6 == 0) await beat(); LandWorld.Piece = s.What; var k = Kinds[s.What]; int take = s.Take % k.Takes; var b = Basis.FromEuler(new Vector3(s.TiltX, 0, s.TiltZ)) * new Basis(Vector3.Up, s.Yaw); var t = new Transform3D(b.Scaled(new Vector3(1, 1, 1) * s.Size), new Vector3(s.X, s.Y, s.Z)); t.Basis = b * Basis.FromScale(s.Wide == 1 ? Vector3.One * s.Size : new Vector3(s.Size * s.Wide, s.Size, s.Size * (2.1f - s.Wide)));
            if (k.Far == 0) One(k, take, t, s); else { float Square = Thrift[s.What].Square; var key = (s.What, take, (int)MathF.Floor(s.X / Square), (int)MathF.Floor(s.Z / Square)); if (!gather.TryGetValue(key, out var l)) gather[key] = l = new(); l.Add(t); }
            if (s.What is "mid" or "chunk" && s.Size > 0.34f) Solid(k, take, t); else if (s.What == "tooth") Stem(t.Origin, 0.17f * s.Size, 0.7f * s.Size); else if (s.What == "sail_small" && s.Size > 1.1f) Stem(t.Origin, 0.10f * s.Size, 0.7f * s.Size); else if (s.What == "frond" && s.Size > 1.5f) Stem(t.Origin, 0.08f * s.Size, 0.5f * s.Size);
        }
        foreach (var ((what, take, i, j), l) in gather)
        {
            await beat(); LandWorld.Piece = "many " + what; var k = Kinds[what]; var (sq, lod, cast) = Thrift[what]; if ((what == "flower" ? LandIceSkin.Flower(take) : LandKit.Get(k.File, what == "husk" ? k.Name : k.Name + (take + 1))) is not { } mesh) continue; var mid = Vector3.Zero; foreach (var t in l) mid += t.Origin; mid /= l.Count;
            MultiMeshInstance3D Lay(Mesh m, float from, float to) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = l.Count }; for (int q = 0; q < l.Count; q++) mm.SetInstanceTransform(q, l[q]); var n = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Skin(k.Skin, k.Far), VisibilityRangeBegin = from, VisibilityRangeEnd = to, LodBias = lod, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); return n; }
            if (what == "frond" && LandKit.Get("fronds", "frond_far") is { } plain) { var near = Lay(mesh, 0, 38); _casts.Add((near, mid, cast)); var far = Lay(plain, 38, k.Far + sq); _casts.Add((far, mid, cast + 14)); } else { var n = Lay(mesh, 0, k.Far + sq * 0.75f); if (k.Shadow && cast > 0) _casts.Add((n, mid, cast + sq * 0.5f)); }
        }
    }
    public ShaderMaterial Skin(string s, float far = 0)
    {
        if (_m.TryGetValue(s, out var m)) return m; if (s.StartsWith("ice") || s == "glass_tunnel") return _m[s] = LandWorld.I!.Burning ? Glassy(s, far) : Icy(s, far); if (s == "husk_") { m = _l.Make("find"); m.SetShaderParameter(Nm.Of("nature"), 1); m.SetShaderParameter(Nm.Of("form"), 1); return _m[s] = m; } string file = s switch { "rock_small" or "columns" or "wall" => "rock", "shelf" => "shelf", _ => s }; m = _l.Make(file); _m[s] = m; if (file == "rock") Stone(m); if (far > 0) m.SetShaderParameter(Nm.Of("far_out"), far);
        if (s == "sail" && LandLook.Pic<Texture2D>("web.png") is { } w) m.SetShaderParameter(Nm.Of("web"), w); if (s == "columns") { m.SetShaderParameter(Nm.Of("beds"), 0f); m.SetShaderParameter(Nm.Of("columns"), 1f); m.SetShaderParameter(Nm.Of("size"), 0.7f); m.SetShaderParameter(Nm.Of("alive"), 0.5f); } if (s == "rock_small") { m.SetShaderParameter(Nm.Of("beds"), 0f); m.SetShaderParameter(Nm.Of("size"), 0.42f); } if (s == "rock") { m.SetShaderParameter(Nm.Of("beds"), 0f); m.SetShaderParameter(Nm.Of("size"), 0.8f); } if (s == "wall") m.SetShaderParameter(Nm.Of("size"), 0.9f); return m;
    }
    ShaderMaterial Glassy(string s, float far)
    {
        var m = _l.Make("glassblock"); LandGlassSkin.Give(m); var (size, glassy, dust, thin, stony) = s switch { "ice_small" => (0.20f, 0.70f, 0.8f, 0.20f, 0f), "ice_plate" => (0.55f, 0.80f, 1f, 0.42f, 0f), "ice_tooth" => (0.62f, 1.0f, 0.15f, 1.35f, 0f), "ice_choir" => (0.40f, 1.0f, 0.2f, 1.1f, 0f), "glass_tunnel" => (0.46f, 0.3f, 1f, 0.3f, 1f), _ => (0.42f, 0.62f, 1f, 0.30f, 0f) }; m.SetShaderParameter(Nm.Of("size"), size); m.SetShaderParameter(Nm.Of("glassy"), glassy); m.SetShaderParameter(Nm.Of("dust"), dust); m.SetShaderParameter(Nm.Of("thin"), thin); m.SetShaderParameter(Nm.Of("stony"), stony); if (far > 0) m.SetShaderParameter(Nm.Of("far_out"), far); return m;
    }
    ShaderMaterial Icy(string s, float far)
    {
        var m = _l.Make("iceblock"); LandIceSkin.Give(m, LandWorld.I!); var (size, glassy, rime, beds, thin) = s switch { "ice_small" => (0.16f, 0.50f, 0.8f, 0, 1f), "ice_plate" => (0.42f, 0.78f, 0.9f, 0, 1.25f), "ice_tooth" => (0.30f, 0.62f, 0.25f, 0, 1.35f), "ice_choir" => (0.22f, 1.0f, 0.10f, 0, 1.5f), "iceslab" => (0.62f, 0.60f, 1f, 1, 0.9f), _ => (0.34f, 0.45f, 1f, 0, 0.9f) }; m.SetShaderParameter(Nm.Of("size"), size); m.SetShaderParameter(Nm.Of("glassy"), glassy); m.SetShaderParameter(Nm.Of("rime"), rime); m.SetShaderParameter(Nm.Of("beds"), (float)beds); m.SetShaderParameter(Nm.Of("thin"), thin); if (far > 0) m.SetShaderParameter(Nm.Of("far_out"), far); return m;
    }
    /// <summary>The choir wakes, 0 to 1.</summary>
    public void Sing(float k) { if (_m.TryGetValue("ice_choir", out var m)) m.SetShaderParameter(Nm.Of("sing"), k); }
    public static void Stone(ShaderMaterial m)
    {
        m.SetShaderParameter(Nm.Of("tex_a"), LandLook.Pic<CompressedTexture2DArray>("living_a.jpg")!); m.SetShaderParameter(Nm.Of("tex_n"), LandLook.Pic<CompressedTexture2DArray>("living_n.jpg")!); m.SetShaderParameter(Nm.Of("tile"), new float[] { 4f, 6f, 1.8f, 2.4f, 2.6f, 1.8f, 2.2f }); m.SetShaderParameter(Nm.Of("rough_of"), new float[] { 0.80f, 0.82f, 0.62f, 0.86f, 0.95f, 0.85f, 0.5f });
    }
    void One((string File, string Name, int Takes, string Skin, float Far, bool Shadow) k, int take, Transform3D t, Stand s)
    {
        if (LandKit.Get(k.File, k.Name + (take + 1)) is not { } mesh) return; var one = new MeshInstance3D { Mesh = mesh, Transform = t, MaterialOverride = Skin(k.Skin), CastShadow = GeometryInstance3D.ShadowCastingSetting.On, LodBias = Thrift[s.What].Lod }; AddChild(one); _casts.Add((one, t.Origin, Thrift[s.What].Cast + s.Size * 3)); if (s.What is "big" or "berg" or "shard") Solid(k, take, t); else if (s.What == "choir") _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.20f * s.Size, Height = 0.9f * s.Size }, Transform = new Transform3D(t.Basis.Orthonormalized(), t.Origin + t.Basis.Y.Normalized() * 0.45f * s.Size) }); else if (s.What is "columns" or "wall" or "plate") Rough(k.File, k.Name + (take + 1), t); else if (s.What == "sail") _solid.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.085f * s.Size, Height = 0.5f * s.Size }, Position = t.Origin + new Vector3(0, 0.25f * s.Size, 0) });
    }
    readonly Dictionary<int, Shape3D> _stems = new(); void Stem(Vector3 at, float r, float high) { int k = Mathf.RoundToInt(r * 20); if (!_stems.TryGetValue(k, out var s)) _stems[k] = s = new CylinderShape3D { Radius = k / 20f, Height = 1.6f }; _solid.AddChild(new CollisionShape3D { Shape = s, Position = at + new Vector3(0, 0.6f, 0) }); }
    readonly Dictionary<string, Shape3D> _shapes = new(); static readonly Dictionary<string, Vector3[]> _hull = new();
    /// <summary>The outer points of every kind of rock, worked out once on other threads.</summary>
    static async Task Shapes(LandDress dress)
    {
        var want = dress.All.Where(s => s.What is "big" or "berg" or "shard" || s.What is "mid" or "chunk" && s.Size > 0.34f).Select(s => { var k = Kinds[s.What]; return (k.File, Name: k.Name + (s.Take % k.Takes + 1)); }).Distinct().Where(x => !_hull.ContainsKey(x.File + "/" + x.Name)).ToList(); var faces = new List<(string Key, Vector3[] F)>(); foreach (var (f, n) in want) if (LandKit.Get(f, n) is { } m) faces.Add((f + "/" + n, (Vector3[])m.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex]));
        if (faces.Count == 0) return; var o = new Vector3[faces.Count][]; await Task.Run(() => Parallel.For(0, faces.Count, i => o[i] = Hull(faces[i].F, 1 / 0.96f))); for (int i = 0; i < o.Length; i++) _hull[faces[i].Key] = o[i];
    }
    void Solid((string File, string Name, int Takes, string Skin, float Far, bool Shadow) k, int take, Transform3D t, bool rough = false)
    {
        string name = k.Name + (take + 1); float size = t.Basis.X.Length(); if (_hull.TryGetValue(k.File + "/" + name, out var pts) && !rough) { string q = $"{k.File}/{name}/{Mathf.Round(size * 10) / 10:0.0}"; if (!_shapes.TryGetValue(q, out var hs)) { float z = Mathf.Round(size * 10) / 10 * 0.96f; _shapes[q] = hs = new ConvexPolygonShape3D { Points = pts.Select(p => p * z).ToArray() }; } _solid.AddChild(new CollisionShape3D { Shape = hs, Transform = new Transform3D(t.Basis.Orthonormalized(), t.Origin) }); return; }
        string key = rough ? $"{k.File}/{name}/{size:0.00}" : $"{k.File}/{name}/{Mathf.Round(size * 10) / 10:0.0}"; if (!_shapes.TryGetValue(key, out var sh)) { if (LandKit.Get(k.File, name) is not { } mesh) return; if (rough) { var f = mesh.GetFaces(); for (int i = 0; i < f.Length; i++) f[i] *= size; sh = new ConcavePolygonShape3D { Data = f }; } else { var f = mesh.GetFaces(); var p = Hull(f, Mathf.Round(size * 10) / 10); sh = new ConvexPolygonShape3D { Points = p }; } _shapes[key] = sh; } _solid.AddChild(new CollisionShape3D { Shape = sh, Transform = new Transform3D(t.Basis.Orthonormalized(), t.Origin) });
    }
    readonly Dictionary<string, List<Shape3D>> _rough = new();
    /// <summary>Its rough twin (name_col) is what one can touch: shared by all that stand like it, in pieces small enough not to stop the picture.</summary>
    void Rough(string file, string name, Transform3D t)
    {
        if (!_rough.TryGetValue(name, out var l)) { _rough[name] = l = new(); if (LandKit.Get(file, name + "_col") is { } m) { var all = m.GetFaces(); _later.Enqueue((name + " parts", async () => { var parts = await Task.Run(() => Pieces(all).ToList()); LandWorld.I?.Fresh_(); foreach (var f in parts) _next.Enqueue((name + " touch", () => l.Add(new ConcavePolygonShape3D { Data = f, BackfaceCollision = true }))); })); } }
        _later.Enqueue((name + " stands", () => { foreach (var sh in l) _next.Enqueue((name + " put", () => _solid.AddChild(new CollisionShape3D { Shape = sh, Transform = t }))); return Task.CompletedTask; }));
    }
    readonly Queue<(string, Func<Task>)> _later = new(); readonly Queue<(string, Action)> _next = new();
    /// <summary>What one can touch of the great things, one small piece in a frame: made last, long before he stands up.</summary>
    public async Task Later(Func<Task> beat) { while (_later.TryDequeue(out var a)) { LandWorld.Piece = a.Item1; await a.Item2(); while (_next.TryDequeue(out var b)) { LandWorld.Piece = b.Item1; b.Item2(); await beat(); } } }
    static IEnumerable<Vector3[]> Pieces(Vector3[] f, int most = 5400) { if (f.Length <= most) { yield return f; yield break; } var c = new List<(Vector3 M, int I)>(); Vector3 lo = Vector3.Inf, hi = -Vector3.Inf; for (int i = 0; i < f.Length; i += 3) { var m = (f[i] + f[i + 1] + f[i + 2]) / 3; c.Add((m, i)); lo = lo.Min(m); hi = hi.Max(m); } var d = hi - lo; int a = d.X > d.Y && d.X > d.Z ? 0 : d.Y > d.Z ? 1 : 2; c.Sort((p, q) => p.M[a].CompareTo(q.M[a])); int half = c.Count / 2; foreach (var part in new[] { c.Take(half), c.Skip(half) }) { var o = part.SelectMany(x => new[] { f[x.I], f[x.I + 1], f[x.I + 2] }).ToArray(); foreach (var r in Pieces(o, most)) yield return r; } }
    /// <summary>The few outermost points of a rock: enough for feet, cheap to stand on.</summary>
    static Vector3[] Hull(Vector3[] f, float size) { var o = new List<Vector3>(); for (int i = 0; i < 42; i++) { float y = 1 - 2 * (i + 0.5f) / 42, r = MathF.Sqrt(1 - y * y), a = i * 2.39996f; var d = new Vector3(r * MathF.Cos(a), y, r * MathF.Sin(a)); float best = -1e9f; Vector3 p = default; foreach (var v in f) { float e = v.Dot(d); if (e > best) { best = e; p = v; } } p *= size * 0.96f; if (!o.Any(q => q.DistanceSquaredTo(p) < 0.0004f)) o.Add(p); } return o.ToArray(); }

    /// <summary>A model that stands once: the arch, a stack, the hollow. Its rough twin (name_col) is what one can touch.</summary>
    public MeshInstance3D? Great(string file, string name, Transform3D t, float grain, bool solid = true, string? of = null)
    {
        if (LandKit.Get(file, name) is not { } mesh) return null; string skin = of ?? "great" + grain; if (of != null) Skin(of); if (!_m.TryGetValue(skin, out var m)) { m = _l.Make("rock"); Stone(m); m.SetShaderParameter(Nm.Of("size"), grain); _m[skin] = m; } var rough = LandKit.Get(file, name + "_col"); var n = new MeshInstance3D { Name = name, Mesh = mesh, Transform = t, MaterialOverride = m, LodBias = 0.55f, CastShadow = rough != null ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On }; AddChild(n); if (rough != null) AddChild(new MeshInstance3D { Mesh = rough, Transform = t.ScaledLocal(Vector3.One * 0.995f), CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly });
if (solid) Rough(file, name, t); return n;
    }
}
