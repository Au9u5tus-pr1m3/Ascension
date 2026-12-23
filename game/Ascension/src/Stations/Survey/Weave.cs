using Godot;

namespace Ascension;

/// <summary>Builds smooth meshes in code: tubes along a line, shapes turned on a wheel, and grids. UV2 carries how free each point is to move, and a random number for its part.</summary>
internal sealed class Weave
{
    readonly List<Vector3> _v = new(); readonly List<Vector2> _uv = new(), _u2 = new(); readonly List<int> _i = new();
    public int Count => _v.Count;
    public int Add(Vector3 p, Vector2 uv, float tip, float rnd) { _v.Add(p); _uv.Add(uv); _u2.Add(new Vector2(tip, rnd)); return _v.Count - 1; }
    public void Tri(int a, int b, int c) { _i.Add(a); _i.Add(b); _i.Add(c); }
    /// <summary>Join a grid of points already added row by row.</summary>
    public void Grid(int first, int cols, int rows) { for (int y = 0; y < rows - 1; y++) for (int x = 0; x < cols - 1; x++) { int a = first + y * cols + x; Tri(a, a + 1, a + cols); Tri(a + 1, a + cols + 1, a + cols); } }
    /// <summary>A tube along a line of points.</summary>
    public void Tube(IReadOnlyList<Vector3> path, Func<float, float> radius, int sides, float tip0, float tip1, float rnd, float flat = 1)
    {
        int first = _v.Count, n = path.Count; var up = Vector3.Up; var last = (path[1] - path[0]).Normalized(); if (Mathf.Abs(last.Dot(up)) > 0.9f) up = Vector3.Right; var x = last.Cross(up).Normalized();
        for (int i = 0; i < n; i++) { float k = i / (float)(n - 1); var t = (path[Math.Min(i + 1, n - 1)] - path[Math.Max(i - 1, 0)]).Normalized(); x = (x - t * x.Dot(t)).Normalized(); var y = t.Cross(x); float r = radius(k); for (int s = 0; s <= sides; s++) { float a = s * Mathf.Tau / sides; Add(path[i] + (x * Mathf.Cos(a) + y * Mathf.Sin(a) * flat) * r, new Vector2(s / (float)sides, k), Mathf.Lerp(tip0, tip1, k), rnd); } }
        Grid(first, sides + 1, n);
    }
    /// <summary>A shape turned on a wheel: radius and height for each step from bottom to top.</summary>
    public void Turned(Func<float, (float r, float y)> shape, int rows, int sides, Func<float, float> tip, float rnd, Func<float, float, float>? wave = null)
    {
        int first = _v.Count; for (int i = 0; i < rows; i++) { float k = i / (float)(rows - 1); var (r, y) = shape(k); for (int s = 0; s <= sides; s++) { float a = s * Mathf.Tau / sides, q = r * (1 + (wave?.Invoke(a, k) ?? 0)); Add(new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q), new Vector2(s / (float)sides, k), tip(k), rnd); } } Grid(first, sides + 1, rows);
    }
    /// <summary>Finish the mesh. Parts of the ship also carry the paint and wear that the metal surface expects.</summary>
    public ArrayMesh Mesh(bool metal = false)
    {
        var n = new Vector3[_v.Count]; for (int k = 0; k < _i.Count; k += 3) { int a = _i[k], b = _i[k + 1], c = _i[k + 2]; var f = (_v[c] - _v[a]).Cross(_v[b] - _v[a]); n[a] += f; n[b] += f; n[c] += f; }
        // points that share a place share a normal, so nothing shows a seam
        var same = new Dictionary<Vector3I, Vector3>(); Vector3I Key(Vector3 p) => new((int)Mathf.Round(p.X * 40000), (int)Mathf.Round(p.Y * 40000), (int)Mathf.Round(p.Z * 40000)); for (int k = 0; k < n.Length; k++) { var q = Key(_v[k]); same[q] = same.TryGetValue(q, out var s) && s.Dot(n[k]) >= 0 ? s + n[k] : same.TryGetValue(q, out var s2) ? s2 : n[k]; } for (int k = 0; k < n.Length; k++) { var s = same[Key(_v[k])]; n[k] = (s.Dot(n[k]) >= 0 ? s : n[k]).Normalized(); if (n[k].LengthSquared() < 0.5f) n[k] = Vector3.Up; }
        var tan = new float[_v.Count * 4]; for (int k = 0; k < _v.Count; k++) { var t = n[k].Cross(Mathf.Abs(n[k].Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized(); tan[k * 4] = t.X; tan[k * 4 + 1] = t.Y; tan[k * 4 + 2] = t.Z; tan[k * 4 + 3] = 1; }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Godot.Mesh.ArrayType.Max); arr[(int)Godot.Mesh.ArrayType.Vertex] = _v.ToArray(); arr[(int)Godot.Mesh.ArrayType.Normal] = n; arr[(int)Godot.Mesh.ArrayType.Tangent] = tan; arr[(int)Godot.Mesh.ArrayType.TexUV] = _uv.ToArray(); arr[(int)Godot.Mesh.ArrayType.TexUV2] = _u2.ToArray(); arr[(int)Godot.Mesh.ArrayType.Index] = _i.ToArray(); if (metal) { var c = new Color[_v.Count]; for (int k = 0; k < c.Length; k++) c[k] = new Color(1, 0.25f, _u2[k].Y); arr[(int)Godot.Mesh.ArrayType.Color] = c; } var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
