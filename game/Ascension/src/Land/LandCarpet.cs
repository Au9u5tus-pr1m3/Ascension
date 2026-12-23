using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>
/// The small things underfoot, in tens of thousands: hair of the ground, reeds, pebbles, stones. Made by the square on other threads as he walks,
/// and let go behind him. A place always grows the same things again.
/// </summary>
public partial class LandCarpet : Node3D
{
    public sealed class Layer
    {
        public string Name = ""; public Mesh[] Takes = Array.Empty<Mesh>(); public ShaderMaterial Skin = null!; public float Square = 8, Near, Far = 30, Gap = 0.4f, Lift, Lean = 0.7f; public bool Shadow; public uint Salt;
        /// <summary>For a place and four steady random numbers: how big a thing stands there, or 0 for none.</summary>
        public Func<float, float, float, float, float> Grow = (_, _, _, _) => 0;
        internal readonly Dictionary<(int, int), Patch> Live = new();
    }
    internal sealed class Patch { public Rid Inst, Mm; public int Seen; public bool Asked, Made; public float[]? Data; public int Count, Take; public Aabb Box; public volatile bool Ready_; }
    readonly List<Layer> _layers = new(); Relief _r = null!; int _frame; readonly System.Collections.Concurrent.ConcurrentQueue<(Layer l, (int, int) k, Patch p)> _done = new(); int _asked; Rid _world; bool _on = true;
    public void Start(Relief r) { _r = r; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }
    public void Add(Layer l) { if (l.Takes.Length > 0 && l.Takes.All(m => m != null)) _layers.Add(l); }
    /// <summary>True while squares near the eye are still being made.</summary>
    public bool Busy => _asked > 0 || !_done.IsEmpty;
    public override void _Ready() { _world = GetWorld3D().Scenario; VisibilityChanged += () => { bool v = IsVisibleInTree(); foreach (var l in _layers) foreach (var p in l.Live.Values) if (p.Inst.IsValid) RenderingServer.InstanceSetVisible(p.Inst, v && _on); }; }
    public override void _ExitTree() { foreach (var l in _layers) { foreach (var p in l.Live.Values) Free_(p); l.Live.Clear(); } }
    static void Free_(Patch p) { if (p.Inst.IsValid) RenderingServer.FreeRid(p.Inst); if (p.Mm.IsValid) RenderingServer.FreeRid(p.Mm); p.Inst = p.Mm = default; }
    public void Cast(bool on) { foreach (var l in _layers) foreach (var p in l.Live.Values) if (p.Inst.IsValid) RenderingServer.InstanceGeometrySetCastShadowsSetting(p.Inst, on && l.Shadow ? RenderingServer.ShadowCastingSetting.On : RenderingServer.ShadowCastingSetting.Off); }
    public void Show_(bool on) { if (_on == on) return; _on = on; foreach (var l in _layers) foreach (var p in l.Live.Values) if (p.Inst.IsValid) RenderingServer.InstanceSetVisible(p.Inst, on); }

    /// <summary>Keep the squares round this place. quick hands more to the card at once (behind a closed door).</summary>
    public void Look(Vector3 eye, bool quick = false)
    {
        if (!_on) return; _frame++; const int most = 40;
        foreach (var l in _layers)
        {
            int r = (int)MathF.Ceiling(l.Far / l.Square), ci = (int)MathF.Floor(eye.X / l.Square), cj = (int)MathF.Floor(eye.Z / l.Square);
            for (int b = -r; b <= r; b++) for (int a = -r; a <= r; a++)
                {
                    int i = ci + a, j = cj + b; float x0 = i * l.Square, z0 = j * l.Square, dx = MathF.Max(MathF.Max(x0 - eye.X, eye.X - x0 - l.Square), 0), dz = MathF.Max(MathF.Max(z0 - eye.Z, eye.Z - z0 - l.Square), 0), d = MathF.Sqrt(dx * dx + dz * dz); if (d > l.Far) continue; if (l.Near > 0) { float fx = MathF.Max(MathF.Abs(x0 - eye.X), MathF.Abs(x0 + l.Square - eye.X)), fz = MathF.Max(MathF.Abs(z0 - eye.Z), MathF.Abs(z0 + l.Square - eye.Z)); if (MathF.Sqrt(fx * fx + fz * fz) < l.Near * 0.76f) continue; }
                    if (!l.Live.TryGetValue((i, j), out var p)) l.Live[(i, j)] = p = new Patch(); p.Seen = _frame; if (!p.Asked && (_asked < most || quick)) { p.Asked = true; Interlocked.Increment(ref _asked); var (ll, k, pp) = (l, (i, j), p); Task.Run(() => { try { Fill(ll, k.Item1, k.Item2, pp); } catch (Exception e) { GD.PushError(e.ToString()); } finally { _done.Enqueue((ll, k, pp)); Interlocked.Decrement(ref _asked); } }); }
                }
            if (_frame % 20 == 0) { List<(int, int)>? gone = null; foreach (var (k, p) in l.Live) if (p.Seen < _frame - 40 && (!p.Asked || p.Made)) (gone ??= new()).Add(k); if (gone != null) foreach (var k in gone) { Free_(l.Live[k]); l.Live.Remove(k); } }
        }
        for (int n = quick ? 4000 : 7; n > 0 && _done.TryDequeue(out var q); n--) { Up(q.l, q.p); if (q.p.Count == 0) n++; }
    }
    void Up(Layer l, Patch p)
    {
        p.Made = true; if (p.Count == 0 || p.Data == null) return; p.Mm = RenderingServer.MultimeshCreate(); RenderingServer.MultimeshAllocateData(p.Mm, p.Count, RenderingServer.MultimeshTransformFormat.Transform3D, false, true); RenderingServer.MultimeshSetMesh(p.Mm, l.Takes[p.Take].GetRid()); RenderingServer.MultimeshSetBuffer(p.Mm, p.Data); p.Data = null;
        p.Inst = RenderingServer.InstanceCreate2(p.Mm, _world); RenderingServer.InstanceGeometrySetMaterialOverride(p.Inst, l.Skin.GetRid()); RenderingServer.InstanceSetCustomAabb(p.Inst, p.Box); RenderingServer.InstanceGeometrySetCastShadowsSetting(p.Inst, l.Shadow ? RenderingServer.ShadowCastingSetting.On : RenderingServer.ShadowCastingSetting.Off); RenderingServer.InstanceSetVisible(p.Inst, _on);
    }
    static uint Mix(uint h) { h ^= h >> 15; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; return h ^ (h >> 16); }
    void Fill(Layer l, int ci, int cj, Patch p)
    {
        int n = Math.Max(1, (int)MathF.Round(l.Square / l.Gap)); float g = l.Square / n, x0 = ci * l.Square, z0 = cj * l.Square; var d = new List<float>(n * n * 8); float lo = 1e9f, hi = -1e9f; const float edge = Relief.Wing - 6;
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                uint h = Mix((uint)(ci * n + i) * 0x9E3779B1u ^ (uint)(cj * n + j) * 0x85EBCA77u ^ l.Salt * 0x27D4EB2Fu); float U(uint k) => (Mix(h + k * 7919u) & 0xFFFFFF) * (1f / 0xFFFFFF); float x = x0 + (i + U(1)) * g, z = z0 + (j + U(2)) * g; if (MathF.Abs(x) > edge || MathF.Abs(z) > edge) continue; float s = l.Grow(x, z, U(3), U(4)); if (s <= 0) continue;
                float y = _r.Near(x, z); lo = MathF.Min(lo, y); hi = MathF.Max(hi, y + s * 1.4f); var (gx, gz) = _r.Grade(x, z, 0.5f); var up = new Vector3(-gx * l.Lean, 1, -gz * l.Lean).Normalized(); float a = U(5) * Mathf.Tau; var f = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var bx = f.Cross(up).Normalized(); var bz = bx.Cross(up); bx *= s; bz *= s; up *= s; y += l.Lift * s;
                d.Add(bx.X); d.Add(up.X); d.Add(bz.X); d.Add(x); d.Add(bx.Y); d.Add(up.Y); d.Add(bz.Y); d.Add(y); d.Add(bx.Z); d.Add(up.Z); d.Add(bz.Z); d.Add(z); d.Add(U(6)); d.Add(U(7)); d.Add(U(8)); d.Add(s);
            }
        p.Count = d.Count / 16; p.Take = (int)(Mix((uint)ci * 73856093u ^ (uint)cj * 19349663u ^ l.Salt) % (uint)l.Takes.Length); if (p.Count > 0) { p.Data = d.ToArray(); p.Box = new Aabb(new Vector3(x0 - 1, lo - 0.6f, z0 - 1), new Vector3(l.Square + 2, hi - lo + 1.6f, l.Square + 2)); }
    }
}
