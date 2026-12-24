using Godot;

namespace Ascension;

/// <summary>
/// The lander's instruments: thin lines of light on the front glass. How high, how fast, how hot, which way the craft really goes and where the ground is.
/// They come up when he is strapped in and go out when he stands.
/// </summary>
public partial class LandPanel : Node3D
{
    public float Shown, Speed, High, Skin = 290, Way; public string Word = ""; /* degrees, over the ground below */ public float Roll, Pitch; public bool Level; /* where it goes, in degrees off the nose */ public Vector2 Slip; public bool Up;
    SubViewport _v = null!; Sheet _s = null!; ShaderMaterial _m = null!; MeshInstance3D _q = null!; float _a, _wait; const int W = 1040, H = 640;
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _v = new SubViewport { Size = new Vector2I(W, H), TransparentBg = true, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, RenderTargetClearMode = SubViewport.ClearMode.Always }; AddChild(_v); _s = new Sheet { P = this, Size = new Vector2(W, H) }; _v.AddChild(_s);
        _m = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/land/panel.gdshader") }; _m.SetShaderParameter(Nm.Of("sheet"), _v.GetTexture()); _q = new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(1.52f, 1.52f * H / W) }, MaterialOverride = _m, Position = new Vector3(0, LandCraft.Floor + 1.21f, -2.97f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; AddChild(_q);
    }
    public override void _Process(double delta)
    {
        float d = (float)delta; _a = Mathf.MoveToward(_a, Shown, d * 0.8f); _q.Visible = _a > 0.01f; if (!_q.Visible) return; _m.SetShaderParameter(Nm.Of("power"), _a); if ((_wait -= d) > 0) return; _wait = 0.03f; _s.QueueRedraw(); _v.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
    public static string Far(float m) => m >= 100000 ? $"{m / 1000:#,0} km" : m >= 10000 ? $"{m / 1000:0.0} km" : $"{m:#,0} m";
    public static string Fast(float v) => v >= 1000 ? $"{v / 1000:0.00} km/s" : $"{v:0} m/s";

    sealed partial class Sheet : Control
    {
        public LandPanel P = null!; float _t;
        public override void _Process(double d) => _t += (float)d;
        public override void _Draw()
        {
            var pale = new Color(0.70f, 0.80f, 0.88f); var amber = Hud.Amber; var dim = pale with { A = 0.60f }; var c = new Vector2(W / 2f, H / 2f); void Say(string s, Vector2 at, int size, Color k, HorizontalAlignment al = HorizontalAlignment.Left, float w = -1) => DrawString(Hud.Mono, at, s, al, w, size, k); void L(Vector2 a, Vector2 b, Color k, float t = 2) => DrawLine(a, b, k, t, true);
            // the plate it is thrown on
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { var q = c + new Vector2(sx * (W / 2f - 8), sy * (H / 2f - 8)); L(q, q - new Vector2(sx * 34, 0), dim); L(q, q - new Vector2(0, sy * 34), dim); }
            // the nose, and where the craft really goes
            L(c + new Vector2(-46, 0), c + new Vector2(-18, 0), pale); L(c + new Vector2(18, 0), c + new Vector2(46, 0), pale); L(c + new Vector2(0, 10), c + new Vector2(0, 22), pale); var s = P.Slip.LimitLength(24) * 11; var g = c + new Vector2(s.X, -s.Y); DrawArc(g, 13, 0, Mathf.Tau, 28, amber, 2.4f, true); L(g + new Vector2(-28, 0), g + new Vector2(-13, 0), amber); L(g + new Vector2(13, 0), g + new Vector2(28, 0), amber); L(g + new Vector2(0, -25), g + new Vector2(0, -13), amber);
            // the level of the ground below, and steps above and under it
            if (P.Level) for (int k = -3; k <= 3; k++)
                {
                    float y = (P.Pitch - k * 10) * 11; if (Mathf.Abs(y) > 235) continue; var r = Mathf.DegToRad(P.Roll); var x = new Vector2(Mathf.Cos(r), Mathf.Sin(r)); var up = new Vector2(-x.Y, x.X); var o = c + up * y; float half = k == 0 ? 250 : 92, hole = k == 0 ? 74 : 56; float a = k == 0 ? 0.75f : 0.32f; foreach (int e in new[] { -1, 1 }) { L(o + x * hole * e, o + x * half * e, pale with { A = a }, k == 0 ? 2.4f : 1.6f); if (k != 0) L(o + x * half * e, o + x * half * e + up * (k > 0 ? 9 : -9), pale with { A = a }, 1.6f); }
                }
            // how fast on the left, how high on the right: a number, and a ladder that runs
            Tape(118, P.Speed, false); Tape(W - 118, P.High, true); void Tape(float x, float v, bool right)
            {
                float step = v > 100000 ? 20000 : v > 10000 ? 2000 : v > 1000 ? 200 : v > 100 ? 20 : 5, mid = c.Y, sg = right ? 1 : -1; for (int k = -5; k <= 5; k++) { float at = (Mathf.Floor(v / step) + k) * step, y = mid - (at - v) / step * 34; if (at < 0 || Mathf.Abs(y - mid) > 150) continue; bool big = Mathf.PosMod(Mathf.Round(at / step), 5) == 0; L(new Vector2(x, y), new Vector2(x + sg * (big ? 22 : 12), y), pale with { A = 0.5f * (1 - Mathf.Abs(y - mid) / 170) }, 1.8f); } L(new Vector2(x, mid - 150), new Vector2(x, mid + 150), dim, 1.6f);
                var box = new Rect2(right ? x - 168 : x + 12, mid - 22, 156, 44); DrawRect(box, new Color(0, 0, 0, 0.6f)); DrawRect(box, dim, false, 1.6f); var said = right ? Far(v) : Fast(v); Say(said, box.Position + new Vector2(4, 32), said.Length > 8 ? 25 : 28, amber, HorizontalAlignment.Center, 148); Say(right ? "HEIGHT" : "SPEED", box.Position + new Vector2(0, -10), 17, dim, HorizontalAlignment.Center, 156);
            }
            // the skin of the craft
            float hot = Mathf.Clamp((P.Skin - 290) / 1700, 0, 1); var hc = pale.Lerp(Hud.Alert, Mathf.Clamp(hot * 1.6f - 0.3f, 0, 1)); Say("SKIN", new Vector2(46, H - 68), 17, dim); Say($"{P.Skin:0} K", new Vector2(46, H - 36), 25, hc); DrawRect(new Rect2(150, H - 50, 150, 10), dim, false, 1.4f); DrawRect(new Rect2(150, H - 50, 150 * hot, 10), hc);
            // the whole way as one line, and where he is on it
            float x0 = W - 330, x1 = W - 46, yy = H - 44; L(new Vector2(x0, yy), new Vector2(x1, yy), dim, 1.8f); float w = P.Up ? 1 - P.Way : P.Way; for (int i = 0; i <= 10; i++) { float xx = Mathf.Lerp(x0, x1, i / 10f); L(new Vector2(xx, yy - (i % 10 == 0 ? 10 : 4)), new Vector2(xx, yy + (i % 10 == 0 ? 10 : 4)), dim, 1.6f); } var pt = new Vector2(Mathf.Lerp(x0, x1, w), yy); float dir = P.Up ? -1 : 1; DrawColoredPolygon(new[] { pt + new Vector2(10 * dir, 0), pt + new Vector2(-7 * dir, -8), pt + new Vector2(-7 * dir, 8) }, amber); Say("SHIP", new Vector2(x0 - 4, yy - 18), 14, dim); Say("GROUND", new Vector2(x1 - 58, yy - 18), 14, dim);
            if (P.Word != "") Say(P.Word, new Vector2(0, 42), 25, P.Word is "ENTRY" or "SURFACE" ? amber with { A = 0.65f + 0.35f * Mathf.Sin(_t * 6) } : pale with { A = 0.8f }, HorizontalAlignment.Center, W);
        }
    }
}
