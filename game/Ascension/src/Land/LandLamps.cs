using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>
/// How he finds his way back without a word: small warm lamps the team has pushed into the ground along every way, and a light that stands on the lander.
/// They burn quietly while all is well. When it is time to go they light one after another, always towards the lander.
/// </summary>
public partial class LandLamps : Node3D
{
    public LandWorld World = null!; readonly List<(Vector3 At, float Along)> _l = new(); ShaderMaterial _bulb = null!, _point = null!, _beam = null!; readonly List<OmniLight3D> _near = new(); readonly List<int> _on = new(); float _t, _look, _call; const float Every = 8.4f, Tall = 0.685f;
    /// <summary>How strongly they lead home, 0 to 1.</summary>
    public float Calling { get; set; } public int Count => _l.Count; public IReadOnlyList<(Vector3 At, float Along)> All => _l;

    public async Task Build(Func<Task> beat)
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; var R = World.Land; var L = World.Look; float sea = R.Sea > -900 ? R.Sea + R.Tide + 0.25f : -1000; var sets = new List<(Vector3 At, float Along)>();
        foreach (var t in R.Paths)
        {
            // a way that starts from another way goes on counting from there
            var (x0, _, z0) = t.At(0); float from = 0; if (x0 * x0 + z0 * z0 > 12 * 12 && _l.Count > 0) { var b = _l.OrderBy(q => (q.At.X - x0) * (q.At.X - x0) + (q.At.Z - z0) * (q.At.Z - z0)).First(); from = b.Along + new Vector2(b.At.X - x0, b.At.Z - z0).Length(); }
            int side = 1; for (float s = from > 0 ? 5 : 9; s < t.Length; s += Every)
            {
                var (x, _, z) = t.At(s); var (xa, _, za) = t.At(Mathf.Min(t.Length, s + 1)); var way = new Vector2(xa - x, za - z).Normalized(); if (way.LengthSquared() < 0.5f) continue; side = -side; var p = new Vector2(x, z) + new Vector2(-way.Y, way.X) * side * 1.35f; float y = R.Near(p.X, p.Y); if (y < sea || R.Pool(p.X, p.Y) != null) { p = new Vector2(x, z) - new Vector2(-way.Y, way.X) * side * 1.35f; y = R.Near(p.X, p.Y); if (y < sea || R.Pool(p.X, p.Y) != null) continue; } if (_l.Any(q => new Vector2(q.At.X - p.X, q.At.Z - p.Y).LengthSquared() < 16)) continue; _l.Add((new Vector3(p.X, y, p.Y), from + s));
            }
        }
        _bulb = L.Make("bulb"); _point = L.Make("waylight"); _beam = L.Make("beam"); if (_l.Count == 0) return; var g = new RandomNumberGenerator { Seed = 5 }; var stood = new List<Transform3D>();
        foreach (var (at, _) in _l) stood.Add(new Transform3D(new Basis(Vector3.Up, g.Randf() * 6.28f) * new Basis(Vector3.Right, g.RandfRange(-0.09f, 0.09f)), at));
        // the lamps themselves, gathered by the square
        LandWorld.Piece = "lamp read"; await beat(); if (LandKit.Scene("waylamp") is { } one)
        {
            await beat(); LandWorld.Piece = "lamp dress"; Mats.Dress(one); await beat(); LandWorld.Piece = "lamp grain"; FineMats.Dress(one, 8, 0.3f, 0.8f); await beat(); LandWorld.Piece = "lamp mesh"; Mesh? lamp = null; void Take(Node n) { if (n is MeshInstance3D m && m.Mesh is ArrayMesh am && !m.Name.ToString().StartsWith("glow")) { var c = (ArrayMesh)am.Duplicate(); for (int i = 0; i < c.GetSurfaceCount(); i++) c.SurfaceSetMaterial(i, m.GetSurfaceOverrideMaterial(i) ?? am.SurfaceGetMaterial(i)); lamp = c; } foreach (var c in n.GetChildren()) Take(c); } Take(one); one.Free();
            LandWorld.Piece = "lamps"; if (lamp != null) foreach (var q in stood.GroupBy(t => ((int)MathF.Floor(t.Origin.X / 36), (int)MathF.Floor(t.Origin.Z / 36)))) { await beat(); var l = q.ToList(); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = lamp, InstanceCount = l.Count }; for (int i = 0; i < l.Count; i++) mm.SetInstanceTransform(i, l[i]); AddChild(new MultiMeshInstance3D { Multimesh = mm, VisibilityRangeEnd = 84, LodBias = 0.6f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
        }
        MultiMesh Lay(Mesh mesh, ShaderMaterial m, Func<int, Transform3D> at, float cull) { var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = _l.Count }; for (int i = 0; i < _l.Count; i++) { mm.SetInstanceTransform(i, at(i)); mm.SetInstanceCustomData(i, new Color(_l[i].Along, 0, 0)); } AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = cull }); return mm; }
        if (LandKit.Get("waylamp", "glow_bulb") is { } bm) Lay(bm, _bulb, i => stood[i] * new Transform3D(Basis.Identity, new Vector3(0, Tall, 0)), 1); Lay(new QuadMesh { Size = Vector2.One }, _point, i => new Transform3D(Basis.Identity, stood[i] * new Vector3(0, Tall, 0)), 30);
        for (int i = 0; i < 4; i++) { var o = new OmniLight3D { LightColor = new Color("#ffab5c"), LightEnergy = 0, OmniRange = 6.5f, OmniAttenuation = 1.3f, LightVolumetricFogEnergy = 0, Visible = false }; AddChild(o); _near.Add(o); _on.Add(-1); }
        AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(2, 1), CenterOffset = new Vector3(0, 0.5f, 0) }, MaterialOverride = _beam, Position = new Vector3(0, R.Near(0, 0) + 4.05f, 0.2f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(new Vector3(-6, -2, -6), new Vector3(12, 140, 12)) });
    }

    public override void _Process(double delta)
    {
        if (_l.Count == 0 || World == null) return; float d = (float)delta; _t += d; _call = Mathf.MoveToward(_call, Calling, d * 0.7f); var L = World.Look; float dark = Mathf.Max(L.Storm, L.Dark); _bulb.SetShaderParameter(Nm.Of("calling"), _call); _point.SetShaderParameter(Nm.Of("calling"), _call); float beat = 0.80f + 0.20f * Mathf.Sin(_t * Mathf.Lerp(1.3f, 5.2f, _call)); _beam.SetShaderParameter(Nm.Of("power"), (0.05f + 0.55f * dark + 0.55f * _call) * beat);
        // the few nearest really light the ground
        var e = L.Eye; if ((_look -= d) < 0) { _look = 0.4f; var best = Enumerable.Range(0, _l.Count).OrderBy(i => _l[i].At.DistanceSquaredTo(e)).Take(_near.Count).Where(i => _l[i].At.DistanceTo(e) < 26).ToList(); for (int i = 0; i < _on.Count; i++) if (_on[i] >= 0 && !best.Contains(_on[i])) _on[i] = -1; foreach (var b in best) if (!_on.Contains(b)) { int f = _on.IndexOf(-1); if (f >= 0 && _near[f].LightEnergy < 0.02f) { _on[f] = b; _near[f].Position = _l[b].At + new Vector3(0, Tall + 0.05f, 0); } } }
        for (int i = 0; i < _near.Count; i++) { float to = 0; if (_on[i] >= 0) { float run = Mathf.Pow(Mathf.Max(0, Mathf.Sin((_l[_on[i]].Along / 34 + (float)(L.Clock % 7200.0) * 0.42f) * Mathf.Tau)), 7); to = (0.35f + 0.5f * dark + _call * (0.2f + 1.6f * run)) * Mathf.Clamp((26 - _l[_on[i]].At.DistanceTo(e)) / 8, 0, 1); } _near[i].LightEnergy = Mathf.MoveToward(_near[i].LightEnergy, to, d * 6); _near[i].Visible = _near[i].LightEnergy > 0.01f; }
    }
}
