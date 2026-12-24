using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>
/// A surface that runs to the horizon, drawn as square tiles that are small near the eye and large far off. The shader gives each tile its
/// height; this only chooses which tiles are needed and hides the rest.
/// </summary>
public partial class LandField : Node3D
{
    /// <summary>Cells along each side of a tile, and how many tile widths away a tile is good enough.</summary>
    const int Cells = 32; public const float Reach = 1.5f;
    public Material Skin = null!; public float Whole = 16384, Smallest = 4; public bool Shadows = true;
    /// <summary>Lowest and highest point of a square, and whether it is worth drawing at all.</summary>
    public Func<float, float, float, (float lo, float hi, bool show)> Span = (_, _, _) => (-10, 10, true);
    sealed class Tile { public Rid Rid; public int Seen; } readonly Dictionary<(int l, int x, int z), Tile> _live = new(); readonly Stack<Tile> _spare = new(); readonly List<Rid> _rids = new(); ArrayMesh _mesh = null!; int _frame; Vector3 _eye = new(1e9f, 0, 0); float _up; int _levels; bool _shown = true;
    public int Count => _live.Count;

    public override void _Ready()
    {
        var v = new Vector3[(Cells + 1) * (Cells + 1)]; var uv = new Vector2[v.Length]; for (int j = 0; j <= Cells; j++) for (int i = 0; i <= Cells; i++) { v[j * (Cells + 1) + i] = new Vector3(i, 0, j); uv[j * (Cells + 1) + i] = new Vector2(i, j); }
        var ix = new List<int>(); for (int j = 0; j < Cells; j++) for (int i = 0; i < Cells; i++) { int a = j * (Cells + 1) + i, b = a + 1, c = a + Cells + 1, d = c + 1; if (((i ^ j) & 1) == 0) ix.AddRange(new[] { a, b, d, a, d, c }); else ix.AddRange(new[] { a, b, c, b, d, c }); }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); _mesh = new ArrayMesh(); _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); _levels = (int)MathF.Round(MathF.Log2(Whole / Smallest)); VisibilityChanged += () => { _shown = false; if (!IsVisibleInTree()) foreach (var t in _live.Values) RenderingServer.InstanceSetVisible(t.Rid, false); };
    }
    public override void _ExitTree() { foreach (var r in _rids) RenderingServer.FreeRid(r); _rids.Clear(); _live.Clear(); _spare.Clear(); }

    public void Cast(bool on) { foreach (var r in _rids) RenderingServer.InstanceGeometrySetCastShadowsSetting(r, on && Shadows ? RenderingServer.ShadowCastingSetting.On : RenderingServer.ShadowCastingSetting.Off); }
    /// <summary>Choose tiles for an eye here, this high above the ground. Cheap when little has changed.</summary>
    public void Look(Vector3 eye, float up)
    {
        bool vis = IsVisibleInTree(); if (!vis) { if (_shown) { foreach (var t in _live.Values) RenderingServer.InstanceSetVisible(t.Rid, false); } _shown = false; return; }
        if (_shown && eye.DistanceSquaredTo(_eye) < 0.04f && Mathf.Abs(up - _up) < 0.2f) return; _eye = eye; _up = up; _frame++; float h = Whole / 2; Part(0, -h, -h, Whole);
        List<(int, int, int)>? gone = null; foreach (var (k, t) in _live) if (t.Seen != _frame) (gone ??= new()).Add(k); if (gone != null) foreach (var k in gone) { var t = _live[k]; RenderingServer.InstanceSetVisible(t.Rid, false); _spare.Push(t); _live.Remove(k); }
        if (!_shown) { foreach (var t in _live.Values) RenderingServer.InstanceSetVisible(t.Rid, true); _shown = true; }
    }
    void Part(int l, float x, float z, float size)
    {
        float dx = Math.Max(Math.Max(x - _eye.X, _eye.X - x - size), 0), dz = Math.Max(Math.Max(z - _eye.Z, _eye.Z - z - size), 0), d = MathF.Sqrt(dx * dx + dz * dz + _up * _up);
        if (l < _levels && d < Reach * size) { float s = size / 2; Part(l + 1, x, z, s); Part(l + 1, x + s, z, s); Part(l + 1, x, z + s, s); Part(l + 1, x + s, z + s, s); return; }
        var key = (l, (int)MathF.Round((x + Whole / 2) / size), (int)MathF.Round((z + Whole / 2) / size)); if (_live.TryGetValue(key, out var had)) { had.Seen = _frame; return; }
        var (lo, hi, show) = Span(x, z, size); if (!show) return; float cell = size / Cells; if (!_spare.TryPop(out var t)) { t = new Tile { Rid = RenderingServer.InstanceCreate2(_mesh.GetRid(), GetWorld3D().Scenario) }; _rids.Add(t.Rid); RenderingServer.InstanceGeometrySetMaterialOverride(t.Rid, Skin.GetRid()); RenderingServer.InstanceGeometrySetCastShadowsSetting(t.Rid, Shadows ? RenderingServer.ShadowCastingSetting.On : RenderingServer.ShadowCastingSetting.Off); }
        RenderingServer.InstanceSetTransform(t.Rid, new Transform3D(Basis.FromScale(new Vector3(cell, 1, cell)), new Vector3(x, 0, z))); RenderingServer.InstanceSetCustomAabb(t.Rid, new Aabb(new Vector3(-1, lo - 1, -1), new Vector3(Cells + 2, hi - lo + 2, Cells + 2))); RenderingServer.InstanceSetVisible(t.Rid, true); t.Seen = _frame; _live[key] = t;
    }
}

/// <summary>Lowest and highest ground in any square, found quickly.</summary>
public sealed class LandSpan
{
    readonly List<(float[] lo, float[] hi, int n)> _near = new(), _far = new();
    public LandSpan(Relief r) { Build(_near, r.H, Relief.M, 16); Build(_far, r.F, Relief.FM, 8); }
    static void Build(List<(float[], float[], int)> l, float[] m, int w, int step)
    {
        int n = (w - 1) / step; var lo = new float[n * n]; var hi = new float[n * n]; Parallel.For(0, n, j => { for (int i = 0; i < n; i++) { float a = 1e9f, b = -1e9f; for (int y = j * step; y <= (j + 1) * step; y++) for (int x = i * step; x <= (i + 1) * step; x++) { float v = m[y * w + x]; if (v < a) a = v; if (v > b) b = v; } lo[j * n + i] = a; hi[j * n + i] = b; } }); l.Add((lo, hi, n));
        while (n > 1) { int k = n / 2; var a = new float[k * k]; var b = new float[k * k]; for (int j = 0; j < k; j++) for (int i = 0; i < k; i++) { int o = j * 2 * n + i * 2; a[j * k + i] = Math.Min(Math.Min(lo[o], lo[o + 1]), Math.Min(lo[o + n], lo[o + n + 1])); b[j * k + i] = Math.Max(Math.Max(hi[o], hi[o + 1]), Math.Max(hi[o + n], hi[o + n + 1])); } lo = a; hi = b; n = k; l.Add((lo, hi, n)); }
    }
    static (float, float) Read(List<(float[] lo, float[] hi, int n)> l, float wide, float x, float z, float size)
    {
        int lv = 0; while (lv < l.Count - 1 && wide / l[lv].n < size) lv++; var (lo, hi, n) = l[lv]; float c = wide / n; int i0 = Math.Clamp((int)((x + wide / 2) / c), 0, n - 1), i1 = Math.Clamp((int)((x + size - 0.01f + wide / 2) / c), 0, n - 1), j0 = Math.Clamp((int)((z + wide / 2) / c), 0, n - 1), j1 = Math.Clamp((int)((z + size - 0.01f + wide / 2) / c), 0, n - 1); float a = 1e9f, b = -1e9f; for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { a = Math.Min(a, lo[j * n + i]); b = Math.Max(b, hi[j * n + i]); } return (a, b);
    }
    public (float lo, float hi) At(float x, float z, float size)
    {
        float w = Relief.N * Relief.Cell, f = Relief.FN * Relief.FCell; bool inn = x + size > -w / 2 && z + size > -w / 2 && x < w / 2 && z < w / 2, outer = x < -w / 2 + 48 || z < -w / 2 + 48 || x + size > w / 2 - 48 || z + size > w / 2 - 48; float lo = 1e9f, hi = -1e9f; if (inn) { var (a, b) = Read(_near, w, x, z, size); lo = a; hi = b; } if (outer) { var (a, b) = Read(_far, f, x - 18, z - 18, size + 36); lo = Math.Min(lo, a - 6); hi = Math.Max(hi, b + 6); } return (lo, hi);
    }
}
