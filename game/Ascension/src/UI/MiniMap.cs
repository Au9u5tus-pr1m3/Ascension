using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// The small map in the corner. The ship turns under him so that up is always the way he faces; the way to where he is wanted runs in amber,
/// with its name and how far it is. Tab opens the whole ship.
/// </summary>
public partial class MiniMap : CanvasLayer
{
    public static MiniMap? I { get; private set; }
    MapDisc _disc = null!; MapWords _words = null!; float _a;
    /// <summary>Story moments can put it away.</summary>
    public bool Off { get; set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready()
    {
        Layer = 38; _disc = new MapDisc(); AddChild(_disc); _words = new MapWords { Disc = _disc }; AddChild(_words);
    }
    bool Want => !Off && !Hud.I.Clean && Noah.I is { HasControl: true } && Game.I.Stage > Stage.Waking && ShipMap.I is not { Shown: true } && Outside.I is not { On: true } && !Choose.IsOpen;
    public override void _Process(double delta)
    {
        _a = Mathf.MoveToward(_a, Want ? 1 : 0, (float)delta * 3); bool on = _a > 0.01f; _disc.Visible = _words.Visible = on; if (!on) return; var m = new Color(1, 1, 1, _a * _a * (3 - 2 * _a)); _disc.Modulate = m; _words.Modulate = m; _disc.Look((float)delta); _disc.QueueRedraw(); _words.QueueRedraw();
    }
}

/// <summary>The disc itself. What its children draw is cut to the circle it draws.</summary>
public sealed partial class MapDisc : Control
{
    public float U => GetViewportRect().Size.Y / 1080f;
    public float R => 122 * U; public Vector2 Mid => new(R + 54 * U, GetViewportRect().Size.Y - R - 78 * U);
    public string Goal = ""; public float Far; public Vector2? Arrow; public List<Vector2> Way = new();
    Inside _in = null!; float _since = 9, _yaw; public float Clock;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; ClipChildren = ClipChildrenMode.AndDraw; _in = new Inside { D = this }; AddChild(_in); }
    /// <summary>Metres from the middle to the rim.</summary>
    public const float Reach = 27f;
    public Vector2 P(Vector2 w) { var n = Noah.I.GlobalPosition; var d = new Vector2(w.X - n.X, w.Y - n.Z).Rotated(_yaw) * (R / Reach); return Mid + d; }

    public void Look(float d)
    {
        Clock += d; _since += d; _yaw = Noah.I.Look.X; Goal = Ark.I?.Goal ?? ""; if (_since > 0.25f) { _since = 0; Way = ShipPaths.Way(Noah.I.GlobalPosition, Goal); Far = ShipPaths.Length(Way); } _in.QueueRedraw();
        Arrow = null; if (Goal != "" && Way.Count > 1) { var g = P(ShipPaths.Goal(Goal)) - Mid; if (g.Length() > R * 0.92f) { Vector2 at = g; for (int i = 1; i < Way.Count; i++) { var q = P(Way[i]) - Mid; if (q.Length() > R * 0.92f) { at = q; break; } } Arrow = at.Normalized(); } }
    }
    public override void _Draw() => DrawCircle(Mid, R, new Color(0.020f, 0.017f, 0.014f, 0.74f), true, -1, true);

    sealed partial class Inside : Control
    {
        public MapDisc D = null!;
        public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
        public override void _Draw()
        {
            if (Ark.I is not { } ark) return; float u = D.U, px = D.R / Reach; var here = new Vector2(Noah.I.GlobalPosition.X, Noah.I.GlobalPosition.Z); var wall = new Color(0.36f, 0.32f, 0.27f, 0.75f); var floor = new Color(0.60f, 0.55f, 0.48f, 0.55f); var done = new HashSet<string>();
            foreach (int pass in new[] { 0, 1 }) foreach (var s in Ark.Map)
            {
                var l = ShipPaths.Line(s.Key); if (l.Length == 0 || Nearest(l, here) > Reach + 14) continue; if (s.Key == "crown") continue; var c = pass == 0 ? wall : s.Key == ark.Here ? new Color(0.86f, 0.80f, 0.70f, 0.72f) : floor; float grow = pass == 0 ? 0.42f : 0;
                switch (s.Id)
                {
                    case "node": Box(l[0], 1.7f + grow, 1.7f + grow, 0, c); break;
                    case "glass_bridge": Shape(new Vector2[] { new(-1.4f - grow, -8 + grow), new(-6.2f - grow, -13), new(-6.6f - grow, -20), new(-4.4f - grow, -33), new(-2.4f, -35.4f - grow), new(2.4f, -35.4f - grow), new(4.4f + grow, -33), new(6.6f + grow, -20), new(6.2f + grow, -13), new(1.4f + grow, -8 + grow) }, c); break;
                    case "cabin": Box(new Vector2(s.At.X - 6.6f, s.At.Z + 7), 4.7f + grow, 5.2f + grow, 0, c); break;
                    case "waking_pod": Box(new Vector2(s.At.X, s.At.Z - 3), 2.2f + grow, 2.4f + grow, 0, c); break;
                    case "grove": Path(l, (1.5f + grow * 2) * px, c); if (ark.Here == "grove" || Game.I.Stage >= Stage.Home) DrawCircle(D.P(new Vector2(s.At.X, s.At.Z + 14)), (9 + grow) * px, c with { A = c.A * 0.5f }, true, -1, true); break;
                    case "lab_windows": { var t = s.At + new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)) * new Vector3(-4.3f, 0, 7.9f); Path(l, (1.5f + grow * 2) * px, c); DrawCircle(D.P(new Vector2(t.X, t.Z)), (4.1f + grow) * px, c, true, -1, true); break; }      // the round room with the table
                    case "gallery": Path(l, (4.6f + grow * 2) * px, c); break;
                    default: Path(l, (1.5f + grow * 2) * px, c); break;
                }
            }
            // the way, with a light running along it
            if (D.Way.Count > 1)
            {
                var p = On(D.Way.ToArray()); DrawPolyline(p, Hud.Amber with { A = 0.34f }, 7.5f * u, true); DrawPolyline(p, Hud.Amber with { A = 0.92f }, 2.6f * u, true); float total = 0; for (int i = 1; i < p.Length; i++) total += p[i].DistanceTo(p[i - 1]); for (int k = 0; k < 4; k++) { float q = Mathf.PosMod(D.Clock * 78 * u + k * 82 * u, 328 * u); if (q > total) continue; for (int i = 1; i < p.Length; i++) { float g = p[i].DistanceTo(p[i - 1]); if (q <= g) { DrawCircle(p[i - 1].Lerp(p[i], q / g), 3.8f * u, new Color(1, 0.90f, 0.72f), true, -1, true); break; } q -= g; } }
            }
            if (Expedition.I is { } ex) foreach (var j in ex.Open) if (Expedition.PlaceOf[j] != D.Goal) Ring(D.P(ShipPaths.Goal(Expedition.PlaceOf[j])), 5, Hud.Amber with { A = 0.7f }, u);
            if (D.Goal != "") { var g = D.P(ShipPaths.Goal(D.Goal)); float k = Mathf.PosMod(D.Clock * 0.8f, 1); DrawArc(g, (7 + 13 * k) * u, 0, Mathf.Tau, 40, Hud.Amber with { A = 0.8f * (1 - k) }, 2 * u, true); DrawCircle(g, 5.5f * u, Hud.Amber, true, -1, true); }
            // names of what is near
            foreach (var (key, name) in ShipPaths.Names) { if (key is "crown" or "grove" && key != ark.Here && key != D.Goal) continue; if (!ark.Places.ContainsKey(key)) continue; var l = ShipPaths.Line(key); if (l.Length == 0) continue; var m = key == "cabin" ? D.P(l[^1]) : D.P(l[l.Length / 2]); if (key == ark.Here) continue; int fs = (int)(14 * u); float w = Hud.Sans.GetStringSize(name, HorizontalAlignment.Left, -1, fs).X; var at = m + new Vector2(-w / 2, -8 * u); var mid = D.Mid; float out_ = Mathf.Max(Mathf.Max(at.DistanceTo(mid), (at + new Vector2(w, 0)).DistanceTo(mid)), Mathf.Max((at + new Vector2(0, -fs)).DistanceTo(mid), (at + new Vector2(w, -fs)).DistanceTo(mid))); if (out_ > D.R * 0.97f) continue; DrawStringOutline(Hud.Sans, at, name, HorizontalAlignment.Left, -1, fs, (int)(6 * u), new Color(0, 0, 0, 0.75f)); DrawString(Hud.Sans, at, name, HorizontalAlignment.Left, -1, fs, key == D.Goal ? Hud.Amber : Hud.Pale); }
            // him, and what he can see
            var me = D.Mid; DrawColoredPolygon(new[] { me, me + new Vector2(-26, -44) * u, me + new Vector2(26, -44) * u }, new Color(0.62f, 0.77f, 0.85f, 0.13f)); var arrow = new[] { me + new Vector2(0, -11) * u, me + new Vector2(7.5f, 8) * u, me + new Vector2(0, 4) * u, me + new Vector2(-7.5f, 8) * u }; DrawColoredPolygon(new[] { arrow[0], arrow[1], arrow[2] }, new Color("#b9d8e8")); DrawColoredPolygon(new[] { arrow[0], arrow[2], arrow[3] }, new Color("#b9d8e8"));
        }
        void Ring(Vector2 p, float r, Color c, float u) => DrawArc(p, r * u, 0, Mathf.Tau, 28, c, 2 * u, true);
        // the same few arrays are used again in every frame, or the garbage collector stops the game every few seconds
        readonly Dictionary<int, Vector2[]> _on = new(); readonly Vector2[] _box = new Vector2[4];
        Vector2[] On(Vector2[] w) { if (!_on.TryGetValue(w.Length, out var o)) _on[w.Length] = o = new Vector2[w.Length]; for (int i = 0; i < w.Length; i++) o[i] = D.P(w[i]); return o; }
        static float Nearest(Vector2[] l, Vector2 to) { float b = float.MaxValue; foreach (var q in l) b = Mathf.Min(b, q.DistanceTo(to)); return b; }
        void Path(Vector2[] l, float w, Color c) { if (l.Length < 2) return; DrawPolyline(On(l), c, w, true); }
        void Shape(Vector2[] w, Color c) => DrawColoredPolygon(On(w), c);
        void Box(Vector2 mid, float hx, float hz, float turn, Color c) { var u = new Vector2(hx, 0).Rotated(turn); var v = new Vector2(0, hz).Rotated(turn); _box[0] = mid - u - v; _box[1] = mid + u - v; _box[2] = mid + u + v; _box[3] = mid - u + v; Shape(_box, c); }
    }
}

/// <summary>What stands round the disc: its rim, the bow, where he is wanted and how far.</summary>
public sealed partial class MapWords : Control
{
    public MapDisc Disc = null!;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        if (Ark.I is not { } ark) return; float u = Disc.U, r = Disc.R; var m = Disc.Mid; DrawArc(m, r, 0, Mathf.Tau, 96, new Color(0, 0, 0, 0.5f), 5 * u, true); DrawArc(m, r, 0, Mathf.Tau, 96, Hud.Dim with { A = 0.75f }, 1.6f * u, true);
        // the bow, on the rim
        float yaw = Noah.I.Look.X; var bow = new Vector2(0, -1).Rotated(yaw); var b = m + bow * r; DrawCircle(b, 11 * u, new Color(0.03f, 0.026f, 0.022f, 0.95f), true, -1, true); DrawArc(b, 11 * u, 0, Mathf.Tau, 28, Hud.Dim, 1.3f * u, true); int bs = (int)(13 * u); float bw = Hud.SansBold.GetStringSize("B", HorizontalAlignment.Left, -1, bs).X; DrawString(Hud.SansBold, b + new Vector2(-bw / 2, bs * 0.36f), "B", HorizontalAlignment.Left, -1, bs, Hud.Pale);
        if (Disc.Arrow is { } a) { var p = m + a * r; var side = a.Orthogonal(); DrawColoredPolygon(new[] { p + a * 15 * u, p - a * 3 * u + side * 9 * u, p - a * 3 * u - side * 9 * u }, Hud.Amber); }
        string goal = Disc.Goal, top = goal == "" ? "" : goal == ark.Here ? ShipPaths.Called(goal) + ", here" : $"{ShipPaths.Called(goal)}  {Disc.Far:0} m"; Say(top, new Vector2(m.X, m.Y - r - 16 * u), Hud.SansBold, 19, Hud.Amber, u); Say(ShipPaths.Called(ark.Here), new Vector2(m.X, m.Y + r + 26 * u), Hud.Sans, 17, Hud.Pale, u); Say(Pads.Fill("[map]: whole ship"), new Vector2(m.X, m.Y + r + 47 * u), Hud.Sans, 14, Hud.Dim, u);
    }
    void Say(string s, Vector2 mid, Font f, float size, Color c, float u) { if (s == "") return; int fs = (int)(size * u); float w = f.GetStringSize(s, HorizontalAlignment.Left, -1, fs).X; var at = new Vector2(Mathf.Max(mid.X - w / 2, 24 * u), mid.Y); DrawStringOutline(f, at, s, HorizontalAlignment.Left, -1, fs, (int)(6 * u), new Color(0, 0, 0, 0.7f)); DrawString(f, at, s, HorizontalAlignment.Left, -1, fs, c); }
}
