using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// What he is shown on the ground, small and at the edges: how his body holds, the jets, six carriers, the time the sky leaves him, a map of the
/// ground round him, and marks on things he has read. What the scanner says stands beside the thing it is about.
/// </summary>
public sealed partial class LandHud : Control
{
    public LandRun Run = null!; public Func<Vector3> Feet = () => Vector3.Zero; public Func<float> Yaw = () => 0; public LandMap? Map; public float Shown = 1; float _a, _t, _bodyFlash, _slotFlash, _warn, _tell; int _slot = -1; /// <summary>The first minute and a half on the ground: every sign says what it is.</summary>
    bool Early => Machine == How.OnFoot && Run.Time < 90 && !LandDid.Yet("home");
    /// <summary>A mark on something in the world. Far ones shrink to a point and a distance.</summary>
    public sealed class Mark { public Vector3 At; /* stands on something that moves */ public Func<Vector3>? On; public string Text = "", Sub = ""; public Color Tint = Hud.Amber; public double Until = double.MaxValue; public bool Always, Way; public float A; /* for a find: -1 not judged, 0 nothing, 1 to 3 worth taking */ public int Worth = -1; public bool Find, Bites; public int Shape; /* 0 bracket, 1 diamond, 2 house, 3 crew */ }
    public readonly List<Mark> Marks = new();
    /// <summary>Seconds he needs to get back from here, how many he can still stay out, and whether it is time to go.</summary>
    public float Need, Spare; public bool Go;
    /// <summary>Through whose eyes: a machine has a charge and no carriers. The drone counts what it has marked: finds and dangers.</summary>
    public How Machine = How.OnFoot; public float Charge = 1; public (int Finds, int Perils) Tally;
    /// <summary>The scanner's card.</summary>
    public Vector3 CardAt; public string CardHead = "", CardKind = ""; public string[] CardLines = Array.Empty<string>(); public float CardWorth, CardRisk; public double CardUntil; float _card;
    /// <summary>Scanner raised: 0 to 1, and how far the reading has got.</summary>
    public float Raised, Reading; public Vector3? Aim;
    /// <summary>How the thing under his hand beats: above 0 it rests (now), below it is awake. And the bubble of the drill.</summary>
    public float Beat; public Vector3? BeatAt; public bool Bubble; public Vector2 BubbleAt; public float BubbleDone; float _bub;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Hurt() => _bodyFlash = 1; public void Slot(int i) { _slot = i; _slotFlash = 1; } public void Warn() => _warn = 1;
    public override void _Process(double delta) { float d = (float)delta; _t += d; _a = Mathf.MoveToward(_a, Shown, d * 1.6f); _bodyFlash = Mathf.MoveToward(_bodyFlash, 0, d * 1.2f); _slotFlash = Mathf.MoveToward(_slotFlash, 0, d * 0.9f); _warn = Mathf.MoveToward(_warn, 0, d * 0.35f); _card = Mathf.MoveToward(_card, _t < CardUntil ? 1 : 0, d * 4); Marks.RemoveAll(m => _t > m.Until && m.A <= 0.01f); foreach (var m in Marks) { m.A = Mathf.MoveToward(m.A, _t > m.Until ? 0 : 1, d * 2.2f); if (m.On != null) m.At = m.On(); } _bub = Mathf.MoveToward(_bub, Bubble ? 1 : 0, d * 4); QueueRedraw(); }
    public double Now => _t;
    static Color C(Color c, float a) => c with { A = Mathf.Clamp(a, 0, 1) };
    void Say_(Font f, Vector2 at, string s, float size, Color c, HorizontalAlignment al = HorizontalAlignment.Left, float w = -1) { float u = Size.Y / 1080f; DrawStringOutline(f, at, s, al, w, (int)(size * u), (int)(4 * u), new Color(0, 0, 0, 0.45f * c.A)); DrawString(f, at, s, al, w, (int)(size * u), c); }

    /// <summary>A mark at the edge of the picture slides out of the way of what is written in the corners.</summary>
    Vector2 Beside(Vector2 p, float u, float pad)
    {
        bool side = p.X < pad + 1 || p.X > Size.X - pad - 1; foreach (var r in new[] { new Rect2(0, 0, 620 * u, 130 * u), new Rect2(Size.X / 2 - 280 * u, 0, 560 * u, 125 * u), new Rect2(Size.X - 330 * u, 0, 330 * u, 300 * u), new Rect2(0, Size.Y - 190 * u, 190 * u, 190 * u), new Rect2(Size.X - 440 * u, Size.Y - 170 * u, 440 * u, 170 * u) })
        {
            if (!r.HasPoint(p)) continue; if (side) p.Y = r.Position.Y > 1 ? r.Position.Y - 14 * u : r.End.Y + 14 * u; else if (r.Position.X < 1) p.X = r.End.X + 14 * u; else if (r.End.X > Size.X - 1) p.X = r.Position.X - 14 * u; else p.Y = r.End.Y + 14 * u;
        }
        return p;
    }
    public override void _Draw()
    {
        if (_a <= 0.01f || Run == null) return; float u = Size.Y / 1080f; var cam = GetViewport().GetCamera3D(); if (cam == null) return; World(cam, u); Body(u); if (Machine == How.OnFoot) Carriers(u); else if (Machine == How.Drone) Count(u); Sky(u); if (Map != null) Chart(u); Scanner(cam, u);
    }

    void World(Camera3D cam, float u)
    {
        var feet = Feet(); foreach (var m in Marks)
        {
            float a = m.A * _a; if (a < 0.01f) continue; float away = feet.DistanceTo(m.At); bool behind = cam.IsPositionBehind(m.At); var p = behind ? Vector2.Zero : cam.UnprojectPosition(m.At) * (Size / GetViewport().GetVisibleRect().Size); float pad = 60 * u; bool off = behind || p.X < pad || p.X > Size.X - pad || p.Y < pad || p.Y > Size.Y - pad;
            if (off) { if (!m.Always) continue; var local = cam.GlobalTransform.AffineInverse() * m.At; var dir = new Vector2(local.X, -local.Y); if (behind) dir = new Vector2(local.X, Mathf.Abs(local.Z) * 0.6f); dir = dir.Normalized(); var c = Size / 2; float k = Mathf.Min((c.X - pad) / Mathf.Max(0.001f, Mathf.Abs(dir.X)), (c.Y - pad) / Mathf.Max(0.001f, Mathf.Abs(dir.Y))); p = Beside(c + dir * k, u, pad); var n = new Vector2(-dir.Y, dir.X); DrawColoredPolygon(new[] { p + dir * 11 * u, p - dir * 5 * u + n * 7 * u, p - dir * 5 * u - n * 7 * u }, C(m.Tint, a * 0.9f)); Say_(Hud.Mono, p - dir * 26 * u + new Vector2(-40 * u, 5 * u), $"{away:0}", 14, C(Hud.Pale, a * 0.8f), HorizontalAlignment.Center, 80 * u); continue; }
            float near = Mathf.Clamp(1 - (away - 6) / 40, 0, 1), r = Mathf.Lerp(m.Shape == 2 ? 10 : 6, m.Shape == 2 ? 15 : 17, near) * u; var col = C(m.Tint, a * Mathf.Lerp(0.75f, 0.95f, near));
            switch (m.Shape)
            {
                case 1: DrawPolyline(new[] { p + new Vector2(0, -r), p + new Vector2(r, 0), p + new Vector2(0, r), p + new Vector2(-r, 0), p + new Vector2(0, -r) }, col, 1.6f * u, true); break;
                case 2: float hb = Go ? 1.25f + 0.25f * Mathf.Sin(_t * 6) : 1; House(p, 1.15f * hb * u, C(Go ? Hud.Alert : m.Tint, a), 2.2f * u); break;
                case 4: DrawPolyline(new[] { p + new Vector2(0, -r), p + new Vector2(r * 0.9f, r * 0.7f), p + new Vector2(-r * 0.9f, r * 0.7f), p + new Vector2(0, -r) }, col, 2 * u, true); DrawLine(p + new Vector2(0, -r * 0.35f), p + new Vector2(0, r * 0.22f), col, 2 * u, true); DrawCircle(p + new Vector2(0, r * 0.46f), 1.5f * u, col); break;
                case 3: DrawArc(p, 6 * u, 0, Mathf.Tau, 20, col, 1.6f * u, true); for (int i = 0; i < 6; i++) { var q = Vector2.FromAngle(i * Mathf.Tau / 6 + 0.5f); DrawLine(p + q * 7 * u, p + q * 12 * u, col, 1.4f * u, true); } break;
                default: Worth_(m, p, r, a, col, near, u); break;
            }
            bool told = near > 0.02f || m.Always || Early && m.Shape == 3; if (m.Text != "" && told) Say_(Hud.SansBold, p + new Vector2(20 * u, 0), m.Text, 17, C(Hud.Pale, a)); if (away > 4 && (!m.Find || m.Text != "" || away > 20)) Say_(Hud.Mono, p + new Vector2(20 * u, (m.Text != "" && told ? 18 : 5) * u), m.Sub != "" ? $"{away:0} m · {m.Sub}" : $"{away:0} m", 13, C(Hud.Dim, a));
        }
    }

    void House(Vector2 p, float k, Color c, float t) => DrawPolyline(new[] { p + new Vector2(-9, 7) * k, p + new Vector2(-9, -2) * k, p + new Vector2(0, -10) * k, p + new Vector2(9, -2) * k, p + new Vector2(9, 7) * k, p + new Vector2(-9, 7) * k }, c, t, true);
    /// <summary>A find. A thin pale ring: go and see. Green with one to three bars: worth a carrier. Red with teeth: worth it, and it bites. A grey ring struck through: leave it.</summary>
    void Worth_(Mark m, Vector2 p, float r, float a, Color col, float near, float u)
    {
        if (m.Worth < 0) { float br = 1 + 0.10f * Mathf.Sin(_t * 3); for (int i = 0; i < 3; i++) { float s = i * Mathf.Tau / 3 + _t * 0.5f; DrawArc(p, r * br, s + 0.25f, s + Mathf.Tau / 3 - 0.25f, 12, C(Hud.Pale, a * 0.85f), 1.8f * u, true); } return; }
        if (m.Worth == 0) { DrawArc(p, r * 0.8f, 0, Mathf.Tau, 28, C(Hud.Dim, a * 0.7f), 1.6f * u, true); DrawLine(p + new Vector2(-0.56f, 0.56f) * r, p + new Vector2(0.56f, -0.56f) * r, C(Hud.Dim, a * 0.7f), 1.6f * u, true); return; }
        DrawArc(p, r, 0, Mathf.Tau, 36, C(col, a), 2.6f * u, true); if (near > 0.05f) for (int i = 0; i < 3; i++) { var q = p + new Vector2((i - 1) * 9 * u, -r - 9 * u); bool on = i < m.Worth; DrawRect(new Rect2(q - new Vector2(3, 5) * u, new Vector2(6, 10) * u), C(on ? col : Hud.Dim, a * (on ? 1 : 0.35f)), on, on ? -1 : 1.2f * u); }
        if (m.Bites) for (int i = 0; i < 8; i++) { var d = Vector2.FromAngle(i * Mathf.Tau / 8 + 0.39f); var n = new Vector2(-d.Y, d.X); DrawColoredPolygon(new[] { p + d * (r - 7 * u), p + d * (r - 1 * u) + n * 3 * u, p + d * (r - 1 * u) - n * 3 * u }, C(col, a)); }
    }
    /// <summary>His body: a ring of seams, dark where it is failing. The jets lie inside it.</summary>
    void Body(float u)
    {
        var c = new Vector2(96, Size.Y / u - 104) * u; float r = 40 * u, b = Run.Body; var tint = Hud.Pale.Lerp(Hud.Alert, Mathf.Clamp((0.62f - b) / 0.45f, 0, 1)); float beat = b < 0.3f ? 0.6f + 0.4f * Mathf.Sin(_t * 7) : 1; DrawCircle(c, 53 * u, new Color(0.01f, 0.009f, 0.008f, 0.34f * _a)); const int N = 24; for (int i = 0; i < N; i++) { float s = -Mathf.Pi / 2 + i * Mathf.Tau / N, f = Mathf.Clamp(b * N - i, 0, 1); DrawArc(c, r, s + 0.035f, s + Mathf.Tau / N - 0.035f, 5, C(tint, _a * (0.14f + 0.8f * f * beat)), (3.4f + 1.6f * _bodyFlash) * u, true); }
        // what the two of them are, while he is new here and whenever one of them changes
        if (Machine == How.OnFoot) { _tell = Mathf.MoveToward(_tell, Early || _bodyFlash > 0 || Run.Jet < 0.98f || b < 0.98f ? 1 : 0, (float)GetProcessDeltaTime() * (_bodyFlash > 0 ? 6 : 0.8f)); if (_tell > 0.01f) { Say_(Hud.Sans, c + new Vector2(64, -5) * u, "Body", 18, C(tint, 0.85f * _tell * _a)); Say_(Hud.Sans, c + new Vector2(64, 17) * u, "Jets", 18, C(Run.Jet < 0.25f ? Hud.Alert : Hud.Amber, 0.85f * _tell * _a)); } }
        if (_bodyFlash > 0) DrawArc(c, r + (1 - _bodyFlash) * 26 * u, 0, Mathf.Tau, 48, C(Hud.Alert, _bodyFlash * 0.7f * _a), 2 * u, true);
        if (Machine == How.OnFoot) { for (int k = -1; k <= 1; k += 2) { float h = 34 * u, x = c.X + k * 8 * u; DrawLine(new Vector2(x, c.Y + h / 2), new Vector2(x, c.Y - h / 2), C(Hud.Dim, 0.25f * _a), 5 * u, true); DrawLine(new Vector2(x, c.Y + h / 2), new Vector2(x, c.Y + h / 2 - h * Run.Jet), C(Run.Jet < 0.25f ? Hud.Alert : Hud.Amber, 0.85f * _a), 5 * u, true); } return; }
        // a machine: what is left in its cells
        for (int i = 0; i < 5; i++) { bool on = Charge * 5 > i + 0.08f; var col = Charge < 0.25f ? Hud.Alert : Hud.Amber; float part = Mathf.Clamp(Charge * 5 - i, 0, 1); var q = new Rect2(c.X - 13 * u, c.Y + 20 * u - (i + 1) * 9.4f * u, 26 * u, 6.6f * u); DrawRect(q, C(Hud.Dim, 0.25f * _a)); if (on) DrawRect(q with { Size = new Vector2(q.Size.X * part, q.Size.Y) }, C(col, _a * (Charge < 0.25f ? 0.6f + 0.4f * Mathf.Sin(_t * 6) : 0.9f))); }
    }
    /// <summary>What the drone has marked: life on the left, dangers on the right.</summary>
    void Count(float u)
    {
        float x = Size.X - 236 * u, y = Size.Y - 96 * u; var g = new Color(0.76f, 0.88f, 0.30f); DrawArc(new Vector2(x, y), 14 * u, 0, Mathf.Tau, 32, C(g, _a), 2.6f * u, true); Say_(Hud.Mono, new Vector2(x + 26 * u, y + 9 * u), $"{Tally.Finds}", 28, C(Hud.Pale, _a)); var p = new Vector2(x + 104 * u, y); DrawPolyline(new[] { p + new Vector2(0, -15) * u, p + new Vector2(14, 11) * u, p + new Vector2(-14, 11) * u, p + new Vector2(0, -15) * u }, C(Hud.Alert, _a), 2.6f * u, true); Say_(Hud.Mono, new Vector2(p.X + 26 * u, y + 9 * u), $"{Tally.Perils}", 28, C(Hud.Pale, _a));
    }

    void Carriers(float u)
    {
        int n = Run.Data.Carriers; float w = 38 * u, g = 9 * u, x0 = Size.X - 56 * u - n * w - (n - 1) * g, y = Size.Y - 128 * u; for (int i = 0; i < n; i++)
        {
            var r = new Rect2(x0 + i * (w + g), y, w, 58 * u); bool on = i < Run.Carried.Count; float k = i == _slot ? _slotFlash : 0; var col = on ? Hud.Amber : Hud.Dim; Capsule(r.Grow(k * 5 * u), new Color(0.012f, 0.010f, 0.009f, 0.42f * _a), C(col, _a * (on ? 0.9f : 0.32f)), (on ? 1.8f : 1.2f) * u); if (!on) continue; var f = Run.Carried[i].Find; bool known = Run.Known(f); var life = !known ? Hud.Pale : f.Nature == Nature.Useful ? new Color(0.72f, 0.86f, 0.24f) : f.Nature == Nature.Danger ? Hud.Alert : new Color(0.62f, 0.58f, 0.50f); Glyph(f.Form, r.GetCenter(), 11 * u, C(life, _a * (0.85f + 0.15f * Mathf.Sin(_t * 2 + i)))); if (!known) Say_(Hud.SansBold, r.Position + new Vector2(0, r.Size.Y - 7 * u), "?", 13, C(Hud.Pale, 0.7f * _a), HorizontalAlignment.Center, w);
        }
    }
    void Capsule(Rect2 r, Color fill, Color line, float t) { float k = r.Size.X / 2; var p = new List<Vector2>(); for (int i = 0; i <= 12; i++) p.Add(r.Position + new Vector2(k, k) + Vector2.FromAngle(Mathf.Pi + i * Mathf.Pi / 12) * k); for (int i = 0; i <= 12; i++) p.Add(r.Position + new Vector2(k, r.Size.Y - k) + Vector2.FromAngle(i * Mathf.Pi / 12) * k); DrawColoredPolygon(p.ToArray(), fill); p.Add(p[0]); DrawPolyline(p.ToArray(), line, t, true); }
    /// <summary>A small sign for each shape of life.</summary>
    public void Glyph(Form f, Vector2 c, float r, Color col)
    {
        float t = Mathf.Max(1.3f, r * 0.16f); Vector2 P(float x, float y) => c + new Vector2(x, y) * r; void L(params Vector2[] p) => DrawPolyline(p, col, t, true); switch (f)
        {
            case Form.Lantern: L(P(0, -1), P(0, -0.45f)); L(P(-0.15f, -0.45f), P(-0.55f, 0.55f), P(-0.7f, 0.75f), P(0.7f, 0.75f), P(0.55f, 0.55f), P(0.15f, -0.45f), P(-0.15f, -0.45f)); DrawCircle(P(0, 0.25f), r * 0.16f, col); break; case Form.Seed: DrawArc(P(0, 0), r * 0.75f, 0.5f, Mathf.Tau - 0.5f, 24, col, t, true); DrawCircle(P(0.1f, -0.2f), r * 0.14f, col); DrawCircle(P(0.15f, 0.25f), r * 0.14f, col); break; case Form.Film: for (int i = -1; i <= 1; i++) L(P(-0.85f, i * 0.4f), P(-0.4f, i * 0.4f - 0.2f), P(0, i * 0.4f), P(0.4f, i * 0.4f + 0.2f), P(0.85f, i * 0.4f)); break;
            case Form.Spore: DrawArc(P(0, 0.2f), r * 0.6f, Mathf.Pi, Mathf.Tau, 18, col, t, true); L(P(-0.6f, 0.2f), P(-0.3f, 0.7f), P(0.3f, 0.7f), P(0.6f, 0.2f)); DrawCircle(P(-0.35f, -0.75f), r * 0.09f, col); DrawCircle(P(0.2f, -0.85f), r * 0.09f, col); break; case Form.Thread: L(P(-0.9f, 0.6f), P(-0.2f, 0.3f), P(0.3f, -0.4f), P(-0.3f, -0.4f), P(0.2f, 0.3f), P(0.9f, 0.6f)); break; case Form.Crystal: L(P(0, -0.95f), P(0.4f, -0.2f), P(0.25f, 0.8f), P(-0.25f, 0.8f), P(-0.4f, -0.2f), P(0, -0.95f)); L(P(-0.4f, -0.2f), P(0.4f, -0.2f)); break;
            case Form.Swimmer: L(P(-0.9f, 0), P(-0.2f, -0.35f), P(0.6f, 0), P(-0.2f, 0.35f), P(-0.9f, 0)); L(P(0.6f, 0), P(0.95f, -0.3f)); L(P(0.6f, 0), P(0.95f, 0.3f)); break; case Form.Shell: L(P(0, 0.75f), P(-0.85f, -0.15f), P(-0.5f, -0.65f), P(0.5f, -0.65f), P(0.85f, -0.15f), P(0, 0.75f)); L(P(0, 0.75f), P(-0.3f, -0.65f)); L(P(0, 0.75f), P(0.3f, -0.65f)); break; default: L(P(0, 0.9f), P(0, -0.9f)); for (int i = 0; i < 4; i++) { float y = -0.65f + i * 0.36f; L(P(-0.5f, y - 0.2f), P(0, y + 0.12f), P(0.5f, y - 0.2f)); } break;
        }
    }

    /// <summary>
    /// What the sky allows, to be read without a word: a line from calm to storm, pale, then amber, then red. The bright point is now. The little house runs ahead of it:
    /// it stands where he would be home if he turned round here, and it runs farther ahead the farther he has gone. While it is on the pale and the amber he may stay. When it touches the red he has to go,
    /// and the number under the line, until then the minutes he can still stay out, becomes the metres to the lander.
    /// </summary>
    void Sky(float u)
    {
        if (Machine != How.OnFoot) Spare = (float)((1 - Run.Danger) * Run.Long); float w = 470 * u, x0 = Size.X / 2 - w / 2, y = 58 * u, d = Run.Danger, need = (float)(Need / Run.Long); float X(float k) => x0 + w * Mathf.Clamp(k, 0, 1); float beat = Go ? 0.6f + 0.4f * Mathf.Sin(_t * 6) : 1; DrawRect(new Rect2(x0 - 26 * u, y - 25 * u, w + 52 * u, 66 * u), new Color(0.01f, 0.009f, 0.008f, 0.26f * _a));
        void Seg(float a, float b, Color c) { if (d > a) DrawLine(new Vector2(X(a), y), new Vector2(X(Mathf.Min(d, b)), y), C(c, 0.22f * _a), 3 * u, true); if (d < b) DrawLine(new Vector2(X(Mathf.Max(a, d)), y), new Vector2(X(b), y), C(c, 0.92f * _a), 5 * u, true); }
        Seg(0, Run.W.Warn, Hud.Pale); Seg(Run.W.Warn + 0.004f, Run.W.Worse, Hud.Amber); Seg(Run.W.Worse + 0.004f, 1, Hud.Alert); Peril(new Vector2(X(Run.W.Worse), y - 17 * u), u, C(Hud.Alert, _a * (d > Run.W.Turn ? 0.75f + 0.25f * Mathf.Sin(_t * 3) : 0.8f)));
        var now = new Vector2(X(d), y); var col = Go ? Hud.Alert : Spare < 70 ? Hud.Amber : Hud.Pale; if (need > 0.002f && Machine == How.OnFoot) { var h = new Vector2(X(d + need), y); DrawLine(now, h, C(Colors.White, 0.35f * _a), 9 * u, true); DrawCircle(h + new Vector2(0, 0.5f * u), 13 * u, new Color(0.02f, 0.017f, 0.014f, 0.92f * _a)); House(h + new Vector2(0, 1.5f * u), 0.95f * u, C(col, _a * beat), 2.2f * u); }
        DrawColoredPolygon(new[] { now + new Vector2(0, -9) * u, now + new Vector2(6, 0) * u, now + new Vector2(0, 9) * u, now + new Vector2(-6, 0) * u }, C(Colors.White, _a)); if (Go) { Say_(Hud.SansBold, new Vector2(x0, y + 33 * u), $"{new Vector2(Feet().X, Feet().Z).Length():0} m", 24, C(Hud.Alert, beat * _a), HorizontalAlignment.Center, w); House(new Vector2(Size.X / 2 - 46 * u, y + 25 * u), 0.9f * u, C(Hud.Alert, beat * _a), 2 * u); }
        else { float t = Mathf.Max(0, Spare); Say_(Hud.Mono, new Vector2(x0, y + 33 * u), $"{(int)(t / 60)}:{(int)(t % 60):00}", 21, C(col, _a), HorizontalAlignment.Center, w); }
        if (_warn > 0) { float k = 1 - _warn; DrawArc(new Vector2(X(Run.W.Worse), y - 17 * u), (12 + 60 * k) * u, 0, Mathf.Tau, 40, C(Hud.Alert, _warn * _a), 2.4f * u, true); }
    }
    /// <summary>What it is that is coming: a cloud with a bolt, a cracked line, a wall of ash.</summary>
    void Peril(Vector2 p, float u, Color c)
    {
        void L(float t, params (float x, float y)[] q) => DrawPolyline(q.Select(a => p + new Vector2(a.x, a.y) * u).ToArray(), c, t * u, true); switch (Run.Order.World)
        {
            case WorldKind.Ice: L(2, (-12, 2), (-5, -1), (-2, 5), (3, -5), (7, 1), (12, -1)); L(1.6f, (-2, 5), (-4, 10)); L(1.6f, (3, -5), (6, -10)); break; case WorldKind.Ember: for (int i = -1; i <= 1; i++) L(2, (i * 7 - 3, 7), (i * 7 + 2, 2), (i * 7 - 2, -3), (i * 7 + 2, -9)); break;
            default: DrawArc(p + new Vector2(-5, -2) * u, 5 * u, Mathf.Pi * 0.6f, Mathf.Pi * 1.5f, 12, c, 2 * u, true); DrawArc(p + new Vector2(1, -5) * u, 6 * u, Mathf.Pi * 1.05f, Mathf.Pi * 1.9f, 12, c, 2 * u, true); DrawArc(p + new Vector2(7, -1) * u, 4.4f * u, Mathf.Pi * 1.4f, Mathf.Pi * 2.5f, 12, c, 2 * u, true); L(2, (-6, 3), (8, 3)); L(2, (2, 4), (-1, 9), (3, 9), (0, 14)); break;
        }
    }

    void Chart(float u)
    {
        float r = 104 * u; var c = new Vector2(Size.X - 56 * u - r, 56 * u + r); var feet = Feet(); float yaw = Yaw(), span = Map!.Span; DrawCircle(c, r + 3 * u, new Color(0.01f, 0.009f, 0.008f, 0.5f * _a)); const int N = 56; var pts = new Vector2[N]; var uv = new Vector2[N]; float cs = Mathf.Cos(yaw), sn = Mathf.Sin(yaw); for (int i = 0; i < N; i++) { var q = Vector2.FromAngle(i * Mathf.Tau / N); pts[i] = c + q * r; var o = new Vector2(q.X * cs + q.Y * sn, -q.X * sn + q.Y * cs) * span; uv[i] = new Vector2((feet.X + o.X) / Map.Wide + 0.5f, (feet.Z + o.Y) / Map.Wide + 0.5f); } DrawPolygon(pts, new[] { new Color(1, 1, 1, 0.86f * _a) }, uv, Map.Picture); DrawArc(c, r, 0, Mathf.Tau, 72, C(Hud.Amber, 0.55f * _a), 1.6f * u, true);
        Vector2 To(Vector3 p, out bool far) { var w = new Vector2(p.X - feet.X, p.Z - feet.Z); var q = new Vector2(w.X * cs - w.Y * sn, w.X * sn + w.Y * cs) / span * r; far = q.Length() > r - 7 * u; return c + (far ? q.Normalized() * (r - 7 * u) : q); }
        foreach (var m in Marks) { if (m.A < 0.05f) continue; var p = To(m.At, out bool far); var col = C(m.Tint, m.A * _a * (far ? 0.55f : 1)); if (m.Shape == 2) DrawRect(new Rect2(p - Vector2.One * 4.5f * u, Vector2.One * 9 * u), col, false, 2 * u); else if (m.Shape == 3) DrawArc(p, 3.5f * u, 0, Mathf.Tau, 14, col, 1.6f * u, true); else if (m.Shape == 1) DrawColoredPolygon(new[] { p + new Vector2(0, -5) * u, p + new Vector2(5, 0) * u, p + new Vector2(0, 5) * u, p + new Vector2(-5, 0) * u }, col); else DrawCircle(p, 3.4f * u, col); }
        DrawColoredPolygon(new[] { c + new Vector2(0, -9) * u, c + new Vector2(6, 7) * u, c + new Vector2(0, 3) * u, c + new Vector2(-6, 7) * u }, C(Hud.Pale, _a));
    }

    void Scanner(Camera3D cam, float u)
    {
        var mid = Size / 2; if (BeatAt is { } ba && !cam.IsPositionBehind(ba))
        {
            // a ring that breathes with it: wide and red while it is awake, small and still while it rests
            var p = cam.UnprojectPosition(ba) * (Size / GetViewport().GetVisibleRect().Size); bool rest = Beat > 0; float wide = rest ? 1 - Beat : -Beat; var c = rest ? Hud.Amber : Hud.Alert.Lerp(Hud.Dim, 0.35f); DrawArc(p, Mathf.Lerp(34, 74, wide) * u, 0, Mathf.Tau, 56, C(c, _a * (rest ? 0.95f : 0.5f)), (rest ? 3 : 1.6f) * u, true); DrawArc(p, 34 * u, 0, Mathf.Tau, 48, C(Hud.Pale, 0.28f * _a), 1.2f * u, true);
        }
        if (_bub > 0.01f)
        {
            var c = new Vector2(mid.X, Size.Y * 0.64f); float r = 92 * u, a = _bub * _a; bool good = BubbleAt.Length() < 0.42f; DrawCircle(c, r + 14 * u, new Color(0.01f, 0.009f, 0.008f, 0.45f * a)); DrawArc(c, r, 0, Mathf.Tau, 64, C(Hud.Dim, 0.5f * a), 1.4f * u, true); DrawArc(c, r * 0.42f, 0, Mathf.Tau, 48, C(good ? Hud.Amber : Hud.Alert, 0.9f * a), 2 * u, true); DrawCircle(c + BubbleAt * r, 11 * u, C(good ? Hud.Amber : Hud.Alert, 0.9f * a)); DrawArc(c, r + 9 * u, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * BubbleDone, 72, C(Hud.Amber, a), 4 * u, true);
        }
         if (Raised > 0.01f) { float a = Raised * _a; Vector2 p = Aim is { } t && !cam.IsPositionBehind(t) ? cam.UnprojectPosition(t) * (Size / GetViewport().GetVisibleRect().Size) : mid; float r = Mathf.Lerp(54, Aim != null ? 30 : 46, Raised) * u; for (int i = 0; i < 4; i++) { float s = i * Mathf.Pi / 2 + _t * 0.25f; DrawArc(p, r, s + 0.35f, s + Mathf.Pi / 2 - 0.35f, 14, C(Hud.Amber, a * (Aim != null ? 0.9f : 0.4f)), 1.8f * u, true); } if (Reading > 0) DrawArc(p, r + 7 * u, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * Reading, 48, C(Hud.Amber, a), 3.5f * u, true); }
        if (_card <= 0.01f || cam.IsPositionBehind(CardAt)) return; var q = cam.UnprojectPosition(CardAt) * (Size / GetViewport().GetVisibleRect().Size); float k = _card * _a, w = 372 * u, h = (118 + 25 * CardLines.Length) * u; var o = q + new Vector2(66, -h / u * 0.55f) * u; o.X = Mathf.Clamp(o.X, 40 * u, Size.X - w - 40 * u); o.Y = Mathf.Clamp(o.Y, 90 * u, Size.Y - h - 190 * u); { var ask = new Rect2(Size / 2 + new Vector2(-12, 4) * u, new Vector2(350, 48) * u); if (new Rect2(o, new Vector2(w, h)).Intersects(ask)) { float low = ask.End.Y + 8 * u; o.Y = low + h < Size.Y - 190 * u ? low : ask.Position.Y - h - 8 * u; } } /* what the keys do stays readable beside it */ DrawLine(q, o + new Vector2(0, 30 * u), C(Hud.Amber, 0.6f * k), 1.4f * u, true); DrawCircle(q, 3 * u, C(Hud.Amber, k)); float cut = 12 * u; DrawColoredPolygon(new[] { o + new Vector2(cut, 0), o + new Vector2(w, 0), o + new Vector2(w, h - cut), o + new Vector2(w - cut, h), o + new Vector2(0, h), o + new Vector2(0, cut) }, new Color(0.014f, 0.012f, 0.010f, 0.80f * k)); DrawLine(o + new Vector2(cut, 0), o + new Vector2(w * _card, 0), C(Hud.Amber, 0.9f * k), 2 * u, true);
        Say_(Hud.SansBold, o + new Vector2(20, 34) * u, CardHead, 24, C(Hud.Amber, k)); Say_(Hud.Mono, o + new Vector2(20, 56) * u, CardKind, 14, C(Hud.Dim, k)); float y = 84; foreach (var l in CardLines) { Say_(Hud.Sans, o + new Vector2(20, y) * u, l, 18, C(Hud.Pale, k * 0.92f)); y += 25; }
        void Pips(string name, float v, float x, Color col) { Say_(Hud.Mono, o + new Vector2(x, y + 12) * u, name, 13, C(Hud.Dim, k)); for (int i = 0; i < 5; i++) { var rr = new Rect2(o + new Vector2(x + 52 + i * 15, y + 1) * u, new Vector2(10, 12) * u); if (v * 5 > i + 0.25f) DrawRect(rr, C(col, k)); else DrawRect(rr, C(Hud.Dim, 0.5f * k), false, 1.1f * u); } } Pips("WORTH", CardWorth, 20, Hud.Amber); Pips("RISK", CardRisk, 190, Hud.Alert);
    }
}

/// <summary>The ground from above, shaded, for the small round map.</summary>
public sealed class LandMap
{
    public ImageTexture Picture = null!; public float Wide = 1024, Span = 120;
    public static LandMap Draw(Relief r, WorldKind kind)
    {
        const int S = 512; var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8); var data = new byte[S * S * 4]; Parallel.For(0, S, j => { for (int i = 0; i < S; i++) { float x = (i + 0.5f) * 2 - 512, z = (j + 0.5f) * 2 - 512, y = r.Near(x, z); var (gx, gz) = r.Grade(x, z, 2); float l = Mathf.Clamp((0.62f - gx * 0.55f - gz * 0.55f) / Mathf.Sqrt(1 + gx * gx + gz * gz), 0.05f, 1.2f), line = Mathf.Abs(Mathf.PosMod(y, 6) - 3) > 2.72f ? 1 : 0; Vector3 c; if (r.Sea > -900 && y < r.Sea) { float d = Mathf.Clamp((r.Sea - y) / 10, 0, 1); c = new Vector3(0.085f, 0.105f, 0.115f).Lerp(new Vector3(0.022f, 0.030f, 0.036f), d); } else if (r.Pool(x, z) != null) c = r.Fire ? new Vector3(0.85f, 0.26f, 0.05f) : new Vector3(0.30f, 0.34f, 0.35f); else if (kind == WorldKind.Ember) { float t = Mathf.Clamp((y + 8) / 24, 0, 1); c = new Vector3(0.085f, 0.070f, 0.066f).Lerp(new Vector3(0.26f, 0.205f, 0.175f), t) * l + new Vector3(0.05f, 0.035f, 0.02f) * r.Covered(2, x, z); } else if (kind == WorldKind.Ice) { float t = Mathf.Clamp((y + 9) / 20, 0, 1), blue = r.Covered(1, x, z); c = new Vector3(0.115f, 0.165f, 0.20f).Lerp(new Vector3(0.36f, 0.42f, 0.46f), t) * l * (1 - 0.42f * blue); } else { float t = Mathf.Clamp(y / 60, 0, 1); c = new Vector3(0.20f, 0.165f, 0.125f).Lerp(new Vector3(0.40f, 0.36f, 0.30f), t) * l + new Vector3(0.10f, 0.075f, 0.04f) * line; } int k = (j * S + i) * 4; data[k] = (byte)(255 * Mathf.Clamp(Mathf.Sqrt(c.X), 0, 1)); data[k + 1] = (byte)(255 * Mathf.Clamp(Mathf.Sqrt(c.Y), 0, 1)); data[k + 2] = (byte)(255 * Mathf.Clamp(Mathf.Sqrt(c.Z), 0, 1)); data[k + 3] = 255; } });
        foreach (var t in r.Paths) for (int s = 0; s < t.Count; s++) if (s % 6 < 3) for (int a = 0; a < 2; a++) { int i = (int)((t.X[s] + 512) / 2) + a, j = (int)((t.Z[s] + 512) / 2); if (i < 0 || j < 0 || i >= S || j >= S) continue; int k = (j * S + i) * 4; data[k] = 214; data[k + 1] = 150; data[k + 2] = 84; }
        img.SetData(S, S, false, Image.Format.Rgba8, data); return new LandMap { Picture = ImageTexture.CreateFromImage(img) };
    }
}
