using Godot;

namespace Ascension;

/// <summary>Landing craft on their way down or up: a small bright point, engine light, and a trail burning in the air of the world below.</summary>
public partial class SpaceCraft : Node3D
{
    readonly SpaceView _view; readonly List<Flight> _flights = new(); Shader? _spark, _trail;
    const int Points = 56;

    sealed class Flight
    {
        public float Lat, Lon, T, Time; public bool Down; public Node3D Body = null!; public MeshInstance3D Spark = null!, Trail = null!; public ArrayMesh Ribbon = null!;
        /// <summary>Places passed, in the world's own frame: x, y, z in radii, and when.</summary>
        public readonly List<(Vector3 P, float At, float Heat)> Path = new(); public float After; public Vector3 Side;
    }

    public SpaceCraft(SpaceView v) { _view = v; Name = "Craft"; }
    SpaceCraft() { _view = null!; }

    /// <summary>Craft in the air now.</summary>
    public int Flying => _flights.Count;
    public IEnumerable<Vector3> Places => _flights.Where(f => f.T < 1).Select(f => f.Body.GlobalPosition);

    public void Fly(float lat, float lon, bool down, float seconds)
    {
        _spark ??= GD.Load<Shader>("res://shaders/space/spark.gdshader"); _trail ??= GD.Load<Shader>("res://shaders/space/trail.gdshader");
        var f = new Flight { Lat = lat, Lon = lon, Down = down, Time = Mathf.Max(1.5f, seconds), Body = new Node3D() };
        f.Spark = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = new ShaderMaterial { Shader = _spark, RenderPriority = -40 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-Vector3.One * 9000, Vector3.One * 18000) };
        f.Ribbon = new ArrayMesh(); f.Trail = new MeshInstance3D { Mesh = f.Ribbon, MaterialOverride = new ShaderMaterial { Shader = _trail, RenderPriority = -50 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TopLevel = true, CustomAabb = new Aabb(-Vector3.One * 200000, Vector3.One * 400000) };
        foreach (var name in new[] { "res://assets/models/ext/lander.glb", "res://assets/models/props/lander.glb" })
            if (ResourceLoader.Exists(name) && GD.Load<PackedScene>(name)?.Instantiate() is Node3D n) { f.Body.AddChild(n); Mats.Dress(n); break; }
        f.Side = new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f) * 0.05f;
        AddChild(f.Body); f.Body.AddChild(f.Spark); AddChild(f.Trail); _flights.Add(f);
    }

    /// <summary>Where the craft is, in world space. k = 0 at the ship, 1 on the ground.</summary>
    Vector3 At(Flight f, float k, Vector3 ground, Vector3 up, out float height)
    {
        var bay = new Vector3(38, -9, 74); var toGround = ground - bay; float whole = toGround.Length();
        // leaves gently, then keeps doubling its distance; comes in along a shallow slant
        float far = (Mathf.Exp(k * 7.6f) - 1) / (Mathf.Exp(7.6f) - 1); far = Mathf.Lerp(far, Mathf.SmoothStep(0, 1, k), Mathf.SmoothStep(0.18f, 0.6f, k));
        float r = _view.GlobeRadius; var slant = (toGround.Normalized() + up * (toGround.Normalized().Dot(-up))).Normalized();
        var over = ground + up * r * 0.085f - slant * r * 0.26f; float bend = Mathf.SmoothStep(0.0f, 1f, far);
        var p = bay.Lerp(over, far); var q = over.Lerp(ground, far); var o = p.Lerp(q, bend) + (Vector3.Right * 40 + Vector3.Down * 26) * Mathf.Sin(Mathf.Min(k * 5f, 1f) * Mathf.Pi * 0.5f) * (1 - far);
        o += f.Side * r * Mathf.Sin(far * Mathf.Pi) * (1 - far); height = (1 - bend) * whole / r; return o;
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; var cam = GetViewport().GetCamera3D(); if (cam == null) return;
        for (int i = _flights.Count - 1; i >= 0; i--)
        {
            var f = _flights[i]; f.T += d / f.Time; if (f.T >= 1) f.After += d;
            var up = _view.SurfaceNormal(f.Lat, f.Lon); var ground = _view.WorldCentre + up * _view.GlobeRadius; float t = Mathf.Min(f.T, 1), k = f.Down ? t : 1 - t;
            var p = At(f, k, ground, up, out _); var turn = _view.WorldTurnNow; var local = turn.Transposed() * (p - _view.WorldCentre) / _view.GlobeRadius; float alt = local.Length() - 1;
            float air = Mathf.Clamp(1 - alt / 0.075f, 0, 1), heat = f.Down ? Mathf.Sin(Mathf.Clamp((air - 0.04f) / 0.96f, 0, 1) * Mathf.Pi) : air * 0.55f * (1 - t * t);
            bool gone = f.T >= 1; float dist = (p - cam.GlobalPosition).Length();
            f.Body.GlobalPosition = p; var ahead = At(f, Mathf.Clamp(k + (f.Down ? 0.004f : -0.004f), 0, 1), ground, up, out _) - p;
            if (ahead.LengthSquared() > 1e-6f && Mathf.Abs(ahead.Normalized().Dot(Vector3.Up)) < 0.995f) f.Body.Basis = Basis.LookingAt(ahead, Vector3.Up);
            var sm = (ShaderMaterial)f.Spark.MaterialOverride; f.Spark.Visible = !gone; float lit = Mathf.Clamp(t * 14, 0, 1) * (f.Down ? 1 - Mathf.SmoothStep(0.965f, 1f, t) : Mathf.SmoothStep(0f, 0.04f, t));
            sm.SetShaderParameter("power", lit * Mathf.Lerp(2.4f, 9f, heat)); sm.SetShaderParameter("tint", new Vector3(0.72f, 0.86f, 1f).Lerp(new Vector3(1f, 0.62f, 0.26f), Mathf.Clamp(heat * 1.6f, 0, 1))); sm.SetShaderParameter("size", Mathf.Lerp(1.3f, 2.3f, heat)); sm.SetShaderParameter("glow_m", 1.5f);
            if (!gone && (f.Path.Count == 0 || f.Path[^1].P.DistanceTo(local) > 0.0016f)) { f.Path.Add((local, 0, heat)); if (f.Path.Count > 400) f.Path.RemoveAt(0); }
            Ribbon(f, cam.GlobalPosition, d, turn);
            if (gone && f.After > 7f) { f.Body.QueueFree(); f.Trail.QueueFree(); _flights.RemoveAt(i); }
        }
    }

    void Ribbon(Flight f, Vector3 eye, float d, Basis turn)
    {
        f.Ribbon.ClearSurfaces(); int n = f.Path.Count; for (int i = 0; i < n; i++) f.Path[i] = f.Path[i] with { At = f.Path[i].At + d };
        while (f.Path.Count > 2 && f.Path[0].At > 8f) f.Path.RemoveAt(0);
        n = f.Path.Count; if (n < 3) return;
        var v = new Vector3[n * 2]; var c = new Color[n * 2]; var uv = new Vector2[n * 2]; var idx = new int[(n - 1) * 6]; float r = _view.GlobeRadius; var mid = _view.WorldCentre;
        for (int i = 0; i < n; i++)
        {
            var p = mid + turn * f.Path[i].P * r; var dir = turn * (f.Path[Math.Min(i + 1, n - 1)].P - f.Path[Math.Max(i - 1, 0)].P); var side = dir.Cross(p - eye).Normalized(); float dist = (p - eye).Length(), age = f.Path[i].At;
            float w = dist * 0.0019f * (1 + age * 0.30f); v[i * 2] = p - side * w; v[i * 2 + 1] = p + side * w; uv[i * 2] = new Vector2(0, i); uv[i * 2 + 1] = new Vector2(1, i);
            float h = f.Path[i].Heat, b = h * Mathf.Exp(-age * 0.42f); var k = new Color(Mathf.Lerp(0.85f, 1f, Mathf.Exp(-age * 2f)), Mathf.Exp(-age * 1.1f), Mathf.Clamp(age / 3f, 0, 1), b); c[i * 2] = c[i * 2 + 1] = k;
            if (i < n - 1) { int o = i * 6, a = i * 2; idx[o] = a; idx[o + 1] = a + 1; idx[o + 2] = a + 2; idx[o + 3] = a + 1; idx[o + 4] = a + 3; idx[o + 5] = a + 2; }
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Color] = c; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.Index] = idx;
        f.Ribbon.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
    }
}
