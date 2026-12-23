using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>Ground that can be stood on: squares of it round whoever walks there, made as they come near and let go behind them.</summary>
public partial class LandFloor : StaticBody3D
{
    const int Cells = 96; const float Wide = Cells * Relief.Cell; Relief _r = null!; sealed class Tile { public CollisionShape3D Node = null!; public int Seen; } readonly Dictionary<(int, int), Tile> _live = new(); int _frame;
    public void Start(Relief r) { _r = r; CollisionLayer = 1; CollisionMask = 0; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }
    /// <summary>Have the ground ready round these places. At most a few squares a call, the nearest first, unless all is asked for.</summary>
    public void Keep(IReadOnlyList<Vector3> places, float round = 46, bool all = false)
    {
        _frame++; int left = all ? 999 : 1; foreach (var p in places)
        {
            int i0 = (int)MathF.Floor((p.X - round + Relief.Wing) / Wide), i1 = (int)MathF.Floor((p.X + round + Relief.Wing) / Wide), j0 = (int)MathF.Floor((p.Z - round + Relief.Wing) / Wide), j1 = (int)MathF.Floor((p.Z + round + Relief.Wing) / Wide); (int, int)? want = null; float best = 1e9f;
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { if (i < 0 || j < 0 || (i + 1) * Cells > Relief.N || (j + 1) * Cells > Relief.N) continue; if (_live.TryGetValue((i, j), out var t)) { t.Seen = _frame; continue; } if (all) { Make(i, j); continue; } float x = i * Wide - Relief.Wing + Wide / 2 - p.X, z = j * Wide - Relief.Wing + Wide / 2 - p.Z, d = x * x + z * z; if (d < best) { best = d; want = (i, j); } }
            if (want is { } w && left-- > 0) Make(w.Item1, w.Item2);
        }
        if (_frame % 60 == 0) foreach (var k in _live.Where(t => t.Value.Seen < _frame - 240).Select(t => t.Key).ToList()) { _live[k].Node.QueueFree(); _live.Remove(k); }
    }
    void Make(int i, int j)
    {
        const int W = Cells + 1; var h = new float[W * W]; int a = i * Cells, b = j * Cells; for (int y = 0; y < W; y++) Array.Copy(_r.H, (b + y) * Relief.M + a, h, y * W, W);
        var n = new CollisionShape3D { Shape = new HeightMapShape3D { MapWidth = W, MapDepth = W, MapData = h }, Transform = new Transform3D(Basis.FromScale(new Vector3(Relief.Cell, 1, Relief.Cell)), new Vector3(i * Wide - Relief.Wing + Wide / 2, 0, j * Wide - Relief.Wing + Wide / 2)) }; AddChild(n); _live[(i, j)] = new Tile { Node = n, Seen = _frame };
    }
}
