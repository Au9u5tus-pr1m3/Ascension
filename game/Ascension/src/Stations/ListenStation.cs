using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// The ear in the crown. Three steps: hold a drifting gate in the sight to gather its light, slide the marks of each
/// element along the spectrum until they fall into its gaps, then look the star up in the old catalogue (LIS-01 to LIS-33).
/// </summary>
public partial class ListenStation : Station
{
    public enum Step { Off, Gather, Match, Name }
    public Step Now { get; private set; } = Step.Off;
    /// <summary>Set by the story when the ear is wanted.</summary>
    public bool Allowed;
    /// <summary>Raised when the reading is done.</summary>
    public event Action? Done;
    public float Signal { get; private set; }
    /// <summary>How near the sight is to the gate: 1 dead centre, 0 outside.</summary>
    public float Near { get; private set; }

    readonly Crown _crown; ListenSheet _sheet = null!; CanvasLayer _layer = null!;
    Vector2 _aim, _drift; float _t, _lens; bool _inside; Transform3D _behind;
    /// <summary>0 outside, 1 with his eye to the glass.</summary>
    public float Lens => _lens;
    AudioStreamPlayer? _tone; bool _taught;
    public Vector2? GateOnScreen { get; private set; }

    // the lines, in nanometres, with depth and width: real ones
    static readonly (string name, (float nm, float depth, float width)[] lines)[] Elements =
    {
        ("Star", new[] { (393.4f, 0.98f, 1.7f), (396.8f, 0.96f, 1.6f), (422.7f, 0.86f, 1.1f), (516.7f, 0.84f, 1.0f), (518.4f, 0.90f, 1.1f), (589.3f, 0.97f, 1.5f), (656.3f, 0.72f, 1.2f) }),
        ("Water", new[] { (592.0f, 0.62f, 1.1f), (651.0f, 0.66f, 1.6f), (698.0f, 0.70f, 2.2f), (718.0f, 0.78f, 2.8f), (727.5f, 0.76f, 2.6f) }),
        ("Oxygen", new[] { (579.0f, 0.46f, 1.0f), (629.0f, 0.50f, 1.3f), (687.2f, 0.62f, 1.8f), (760.5f, 0.68f, 3.0f) }),
    };
    public const int Count = 3;
    public int Element { get; private set; }
    /// <summary>How far the marks are from home, in nanometres.</summary>
    public float Slide { get; private set; }
    public float Shift { get; private set; } = 4.6f;
    public float Hold { get; private set; }
    public readonly int[] Found = new int[Count];           // 0 not yet, 1 matched, -1 lost in the noise
    public float NameT { get; private set; }
    public bool Known { get; private set; }

    public ListenStation(Crown crown) { _crown = crown; Name = "Listen"; }
    public override void _Ready() { _layer = new CanvasLayer { Layer = 20, Visible = false }; AddChild(_layer); _sheet = new ListenSheet(this); _layer.AddChild(_sheet); }

    public static IEnumerable<(float nm, float depth, float width)> LinesOf(int e) => Elements[e].lines;
    public static string NameOf(int e) => Elements[e].name;
    /// <summary>True when the light gathered is good enough to show this element's gaps.</summary>
    bool Visible_(int e) => Signal >= new[] { 0.10f, 0.42f, 0.62f }[e];

    public void Begin()
    {
        if (Active) return; var to = GateDir(); var ear = _crown.Ear?.GlobalPosition ?? _crown.GlobalPosition + new Vector3(0, 1.6f, 0); _inside = false; _lens = 0; _eyeIn = ear + to * 4.4f; var v = new Transform3D(Basis.Identity, ear - to * 0.86f + Vector3.Up * 0.03f); _aim = new Vector2(0.16f, -0.10f); _t = 0; Signal = 0; Element = 0; Array.Clear(Found); NameT = 0; Now = Step.Gather;
        Open(new Transform3D(Basis.LookingAt(to, Vector3.Up), v.Origin), 40, 1.7f); Pointer.Mode = Input.MouseModeEnum.Captured; Game.I.HoldClock = true;
    }
    Vector3 _eyeIn;
    static Vector3 GateDir() => SpaceView.I?.GateDirection ?? new Vector3(0.5f, 0.2f, -0.8f).Normalized();

    protected override void Opened() { Hud.I.Clean = true; if (!_taught) { _taught = true; Say.I.Queue("ls_2"); } }
    protected override void Closing() { _inside = false; HideSoon(); Hud.I.Clean = false; _tone?.QueueFree(); _tone = null; Game.I.HoldClock = false; Hud.I.Hint(""); bool read = Now == Step.Name; Now = Step.Off; if (read) { Allowed = false; Done?.Invoke(); } }

    async void HideSoon() { await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout); _layer.Visible = false; }

    public override void _Input(InputEvent e)
    {
        if (!Active || !_inside || e is not InputEventMouseMotion m) return;
        if (Now == Step.Gather) _aim += new Vector2(-m.Relative.X, -m.Relative.Y) * 0.00065f;
        else if (Now == Step.Match) Slide += m.Relative.X * 0.045f;
    }

    public override void _Process(double delta)
    {
        if (Active && !Leaving && _inside) { ViewAt = ViewAt with { Origin = _eyeIn }; ViewFov = 30; }
        _lens = Mathf.MoveToward(_lens, _inside && !Leaving ? 1 : 0, (float)delta * (float)Say.Pace * 2.2f);
        if (Active && _inside && Now == Step.Gather)
        {
            // the sight wanders by itself, and Noah steers it back
            float d = (float)delta; _t += d; var s = Stick; _aim += new Vector2(-s.X, -s.Y) * d * 0.16f; _aim = _aim.Clamp(new Vector2(-0.45f, -0.35f), new Vector2(0.45f, 0.35f));
            float far = 1f; _drift = new Vector2(Mathf.Sin(_t * 0.43f) * 0.052f + Mathf.Sin(_t * 1.07f + 1.3f) * 0.024f, Mathf.Sin(_t * 0.36f + 2.1f) * 0.040f + Mathf.Sin(_t * 0.91f) * 0.018f) * far;
            _aim += new Vector2(Mathf.Sin(_t * 0.7f + 0.5f), Mathf.Cos(_t * 0.53f)) * d * 0.012f;
            var look = _aim + _drift; var to = GateDir(); ViewAt = ViewAt with { Basis = Basis.LookingAt(to, Vector3.Up) * Basis.FromEuler(new Vector3(look.Y, look.X, 0)) };
        }
        base._Process(delta);
        if (_crown.Yoke != null && _crown.Ear != null && (Active || Allowed))
        {
            var dir = _crown.GlobalBasis.Transposed() * (Active ? -ViewAt.Basis.Z : GateDir()); float yaw = Mathf.Atan2(-dir.X, -dir.Z), pitch = Mathf.Asin(Mathf.Clamp(dir.Y, -1, 1)), k = 1 - Mathf.Exp(-(float)delta * 3f);
            _crown.Yoke.Rotation = new Vector3(0, Mathf.LerpAngle(_crown.Yoke.Rotation.Y, yaw, k), 0); _crown.Ear.Rotation = new Vector3(Mathf.LerpAngle(_crown.Ear.Rotation.X, pitch, k), 0, 0);
        }
    }

    protected override void Work(float d)
    {
        if (!_inside) { _inside = true; _layer.Visible = true; Sfx.I.Play("ui_lock", -12, 1, "Ui"); _tone = Sfx.I.Bed("ui_scan_loop", -60, "Ui"); }
        if (Cam != null) { var p = Cam.GlobalPosition + GateDir() * 1000; GateOnScreen = Cam.IsPositionBehind(p) ? null : Cam.UnprojectPosition(p); }
        bool use = Input.IsActionJustPressed(Nm.Of("grab")) || Input.IsActionJustPressed(Nm.Of("confirm")) || _auto; _auto = false;
        switch (Now)
        {
            case Step.Gather:
                float off = Mathf.RadToDeg(Mathf.Acos(Mathf.Clamp(-(Cam!.GlobalBasis.Z).Dot(GateDir()), -1, 1))); Near = Mathf.Clamp(1 - off / 2.6f, 0, 1);
                Signal = Mathf.Min(1, Signal + (Near > 0 ? (0.25f + 0.75f * Near) : 0) * d / 17f * (float)Say.Pace); if (_tone != null) { _tone.VolumeDb = Mathf.Lerp(-44, -12, Near); _tone.PitchScale = 0.7f + 0.5f * Near + 0.25f * Signal; }
                Hud.I.Hint("");
                if (Signal >= 1 || (use && Signal >= 0.30f)) ToMatch(); break;
            case Step.Match: Match(d, use); break;
            case Step.Name: NameT += d * (float)Say.Pace; if (NameT > 5.5f && (use || NameT > 16)) Close(); break;
        }
    }
    bool _auto; public void UseNow() => _auto = true;
    /// <summary>Scripted play: steer straight at the answer.</summary>
    public void Help(float d) { if (Now == Step.Gather) _aim = _aim.Lerp(-_drift, 1 - Mathf.Exp(-d * 6)); else if (Now == Step.Match && Element < Count) Slide = Mathf.MoveToward(Slide, Shift, d * 30 * (float)Say.Pace); }

    void ToMatch()
    {
        Sfx.I.Play("ui_scan_done", -6, 1, "Ui"); Say.I.Queue(Signal > 0.72f ? "ls_full" : "ls_thin", "ls_match"); Now = Step.Match; if (_tone != null) _tone.VolumeDb = -60; Game.I.S.ListenQuality = Signal; Element = -1; Next();
    }
    void Next()
    {
        for (Element++; Element < Count && !Visible_(Element); Element++) { Found[Element] = -1; Say.I.Queue("ls_lost"); }
        Hold = 0; var r = new RandomNumberGenerator(); r.Randomize(); Slide = Shift + (r.Randf() < 0.5f ? -1 : 1) * r.RandfRange(16, 34);
        if (Element < Count) return;
        Known = Found.All(f => f == 1); Now = Step.Name; NameT = 0; Say.I.Queue(Known ? "ls_known" : "ls_blind", "ls_down");
        var facts = Game.I.S.ListenFacts; facts.Clear(); for (int i = 0; i < Count; i++) if (Found[i] == 1) facts.Add(Elements[i].name.ToLowerInvariant()); if (Known) facts.Add("system"); Game.I.Save();
    }
    void Match(float d, bool use)
    {
        if (Element >= Count) return; Slide += (Pads.On ? Pads.Stick.X * 22 : Stick.X * 16) * d; Slide = Mathf.Clamp(Slide, Shift - 46, Shift + 46);
        float off = Mathf.Abs(Slide - Shift); if (off < 1.5f) { Slide = Mathf.Lerp(Slide, Shift, 1 - Mathf.Exp(-d * 4)); Hold += d * (float)Say.Pace; } else Hold = Mathf.Max(0, Hold - d * 2);
        if (_tone != null) { _tone.VolumeDb = Mathf.Lerp(-60, -16, Mathf.Clamp(1 - off / 20, 0, 1)); _tone.PitchScale = 0.8f + 0.5f * Mathf.Clamp(1 - off / 20, 0, 1); }
        if (Hold < 0.85f) return;
        Found[Element] = 1; Slide = Shift; Sfx.I.Play("ui_complete", -6, 0.9f + Element * 0.12f, "Ui"); Say.I.Queue(new[] { "ls_star", "ls_water", "ls_oxygen" }[Element]); Next();
    }
}

/// <summary>What the ear shows: a thin ring in the sight, then the spectrum and its marks, then the star's page in the catalogue.</summary>
public sealed partial class ListenSheet : Control
{
    readonly ListenStation _s = null!; ColorRect _band = null!; ShaderMaterial _mat = null!; float _open, _name;
    static readonly Color Amber = Hud.Amber, Pale = Hud.Pale, Dim = Hud.Dim;
    public ListenSheet() { } public ListenSheet(ListenStation s) => _s = s;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _mat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ui/spectrum.gdshader") };
        AddChild(new ListenDark(this) { ShowBehindParent = true, MouseFilter = MouseFilterEnum.Ignore }); _band = new ColorRect { Material = _mat, MouseFilter = MouseFilterEnum.Ignore, ShowBehindParent = true }; AddChild(_band);
    }
    Rect2 Band() { float w = Size.X * 0.66f, h = Size.Y * 0.13f; return new Rect2((Size.X - w) / 2, Size.Y * 0.525f, w, h); }
    float X(Rect2 b, float nm) => b.Position.X + (nm - 380) / 400f * b.Size.X;
    public override void _Process(double delta)
    {
        bool band = _s.Now is ListenStation.Step.Match or ListenStation.Step.Name; _open = Mathf.MoveToward(_open, band ? 1 : 0, (float)delta * 0.7f); _name = Mathf.MoveToward(_name, _s.Now == ListenStation.Step.Name ? 1 : 0, (float)delta * 1.2f); _band.Visible = _open > 0.001f;
        var b = Band(); _band.Position = b.Position; _band.Size = b.Size;
        var g = new Vector4[24]; int n = 0; for (int e = 0; e < ListenStation.Count; e++) foreach (var l in ListenStation.LinesOf(e)) if (n < 24) g[n++] = new Vector4(l.nm + _s.Shift, l.depth, l.width, 1);
        _mat.SetShaderParameter(Nm.Of("gaps"), g); _mat.SetShaderParameter(Nm.Of("signal"), Mathf.Clamp(_s.Signal, 0.05f, 1)); _mat.SetShaderParameter(Nm.Of("reveal"), _open); _mat.SetShaderParameter(Nm.Of("dim"), Mathf.Lerp(1f, 0.55f, _name)); QueueRedraw();
    }
    void T(string s, Vector2 p, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, Font? f = null, float w = -1)
    {
        f ??= Hud.Sans; float x = a == HorizontalAlignment.Center ? p.X - w / 2 : a == HorizontalAlignment.Right ? p.X - w : p.X; DrawString(f, new Vector2(x, p.Y + 1), s, a, w, size, new Color(0, 0, 0, 0.7f * c.A)); DrawString(f, new Vector2(x, p.Y), s, a, w, size, c);
    }
    void Key(string k, string label, Vector2 centre) { float w = Hud.Sans.GetStringSize(label, HorizontalAlignment.Left, -1, 19).X, kw = Hud.SansBold.GetStringSize(k, HorizontalAlignment.Left, -1, 18).X + 18; var o = centre - new Vector2((w + kw + 10) / 2, 0); DrawStyleBox(KeyBox(), new Rect2(o.X, o.Y - 20, kw, 26)); DrawString(Hud.SansBold, new Vector2(o.X + 9, o.Y - 1), k, HorizontalAlignment.Left, -1, 18, new Color("#1a120a")); T(label, new Vector2(o.X + kw + 10, o.Y - 1), 19, Pale); }
    static StyleBoxFlat? _kb; static StyleBoxFlat KeyBox() { if (_kb != null) return _kb; _kb = new StyleBoxFlat { BgColor = Amber }; _kb.SetCornerRadiusAll(4); return _kb; }

    public override void _Draw()
    {
        var c = Size / 2; float u = Size.Y / 1080f; if (_s.Lens < 0.6f) return;
        if (_s.Now == ListenStation.Step.Gather)
        {
            float R = 150 * u, near = _s.Near; var ring = Amber with { A = 0.35f + 0.5f * near };
            DrawArc(c, R, 0, Mathf.Tau, 96, Pale with { A = 0.18f }, 1.2f, true); DrawArc(c, R + 9 * u, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * _s.Signal, 96, Amber, 4 * u, true);
            for (int i = 0; i < 60; i++) { float a = i / 60f * Mathf.Tau; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); DrawLine(c + d * (R - (i % 5 == 0 ? 11 : 6) * u), c + d * (R - 1), Pale with { A = i % 5 == 0 ? 0.4f : 0.2f }, 1.1f, true); }
            float r2 = Mathf.Lerp(74, 26, near) * u; DrawArc(c, r2, 0, Mathf.Tau, 64, ring, 1.6f, true); foreach (var a in new[] { 0f, 1, 2, 3 }) { var d = Vector2.Right.Rotated(a * Mathf.Pi / 2 + Mathf.Pi / 4); DrawLine(c + d * r2, c + d * (r2 + 10 * u), ring, 1.6f, true); }
            if (_s.GateOnScreen is { } g) { var to = g - c; float t = (float)Time.GetTicksMsec() * 0.001f; for (int i = 0; i < 3; i++) { float q = Mathf.PosMod(t * 0.35f + i / 3f, 1); DrawArc(g, (6 + q * 34) * u, 0, Mathf.Tau, 48, new Color(1f, 0.86f, 0.62f, (1 - q) * 0.35f), 1.1f, true); } if (to.Length() > R * 0.98f) { var d = to.Normalized(); var p = c + d * (R + 26 * u); DrawColoredPolygon(new[] { p + d * 9 * u, p + d.Orthogonal() * 6 * u, p - d.Orthogonal() * 6 * u }, Amber); } }
            T($"{_s.Signal * 100:0}%", c + new Vector2(0, R + 48 * u), (int)(22 * u), Amber, HorizontalAlignment.Center, Hud.Mono, 200); T("light gathered", c + new Vector2(0, R + 72 * u), (int)(16 * u), Dim, HorizontalAlignment.Center, null, 300);
            if (_s.Signal >= 0.30f) Key(Pads.Cap("act"), _s.Signal < 0.62f ? "Stop here, with a weak reading" : "Stop here", c + new Vector2(0, R + 120 * u));
            return;
        }
        if (_open <= 0.01f) return; var b = Band();
        DrawLine(b.Position + new Vector2(0, -14 * u), b.Position + new Vector2(b.Size.X * _open, -14 * u), Pale with { A = 0.25f }, 1, true);
        for (int nm = 400; nm <= 760; nm += 20) { float x = X(b, nm); if ((x - b.Position.X) / b.Size.X > _open) break; bool big = nm % 100 == 0; DrawLine(new Vector2(x, b.Position.Y - 14 * u), new Vector2(x, b.Position.Y - (big ? 24 : 19) * u), Pale with { A = 0.4f }, 1, true); if (big) T(nm.ToString(), new Vector2(x, b.Position.Y - 30 * u), (int)(14 * u), Dim, HorizontalAlignment.Center, Hud.Mono, 80); }
        float under = b.End.Y;
        for (int e = 0; e < ListenStation.Count; e++)
        {
            bool now = _s.Now == ListenStation.Step.Match && e == _s.Element; int st = _s.Found[e]; if (!now && st != 1) continue; float slide = now ? _s.Slide : _s.Shift, off = Mathf.Abs(slide - _s.Shift); var col = now ? Amber with { A = Mathf.Lerp(0.95f, 0.6f, Mathf.Clamp(off / 20, 0, 1)) } : Amber with { A = 0.32f }; float y0 = under + 8 * u, len = (now ? 54 : 16) * u;
            foreach (var l in ListenStation.LinesOf(e)) { float x = X(b, l.nm + slide); if (x < b.Position.X || x > b.End.X) continue; DrawLine(new Vector2(x, y0), new Vector2(x, y0 + len), col, now ? 2.2f * u : 1.4f * u, true); if (now) DrawLine(new Vector2(x, b.Position.Y), new Vector2(x, under), Amber with { A = 0.13f }, 1, true); }
            if (now) { float w = _s.Hold / 0.85f; DrawLine(new Vector2(c.X - 90 * u, y0 + len + 44 * u), new Vector2(c.X + 90 * u, y0 + len + 44 * u), Pale with { A = 0.2f }, 2 * u, true); if (w > 0) DrawLine(new Vector2(c.X - 90 * u, y0 + len + 44 * u), new Vector2(c.X - 90 * u + 180 * u * Mathf.Min(1, w), y0 + len + 44 * u), Amber, 3 * u, true); T(ListenStation.NameOf(e) switch { "Star" => "Calcium, magnesium, sodium", "Water" => "Water", _ => "Oxygen" }, new Vector2(c.X, y0 + len + 30 * u), (int)(22 * u), Pale, HorizontalAlignment.Center, Hud.SansBold, 500); T("Slide left and right", new Vector2(c.X, y0 + len + 72 * u), (int)(16 * u), Dim, HorizontalAlignment.Center, null, 400); }
        }
        if (_name > 0.01f) Page(c, u);
    }
    public float LensNow => _s.Lens; public float Page_ => _open;
    // the star's page: a drawing of the system beside what was read
    void Page(Vector2 c, float u)
    {
        float a = _name, t = _s.NameT; var o = new Vector2(Size.X * 0.30f, Size.Y * 0.32f); Color P(float k = 1) => Pale with { A = a * k }; Color A(float k = 1) => Amber with { A = a * k };
        if (_s.Known)
        {
            DrawCircle(o, 15 * u, new Color(1f, 0.70f, 0.36f, a)); DrawCircle(o, 30 * u, new Color(1f, 0.62f, 0.30f, 0.14f * a));
            float[] r = { 62, 100, 150, 235 }; for (int i = 0; i < 4; i++) { float k = Mathf.Clamp(t * 0.8f - i * 0.35f, 0, 1); DrawArc(o, r[i] * u, -0.4f, -0.4f + Mathf.Tau * k, 120, P(i == 3 ? 0.16f : 0.3f), 1.2f, true); if (k >= 1) { float an = 0.7f + i * 1.9f + t * 0.10f / (1 + i); var p = o + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r[i] * u; DrawCircle(p, (i == 3 ? 7 : 4.5f) * u, i == 2 ? A() : P(0.8f)); if (i == 2) DrawArc(p, 12 * u, 0, Mathf.Tau, 32, A(0.8f), 1.3f, true); } }
        }
        else for (int i = 0; i < 40; i++) { float an = i * 2.4f, q = Mathf.Sqrt(i / 40f) * 200 * u; DrawCircle(o + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * q, 1.4f * u, P(0.25f)); }
        var x = Size.X * 0.52f; float y = Size.Y * 0.18f; int row = 0;
        void Row(string k, string v, bool known) { float f = Mathf.Clamp(t * 1.4f - row * 0.5f, 0, 1); T(k, new Vector2(x, y + 74 * u + row * 40 * u), (int)(18 * u), Dim with { A = a * f }); T(v, new Vector2(x + 190 * u, y + 74 * u + row * 40 * u), (int)(20 * u), known ? P(f) : A(f * 0.9f), HorizontalAlignment.Left, Hud.Mono); row++; }
        T(_s.Known ? Gate4System.StarName : "No match", new Vector2(x, y + 20 * u), (int)(40 * u), _s.Known ? P() : A(), HorizontalAlignment.Left, Hud.SansBold);
        Row("Star", _s.Found[0] == 1 ? $"orange dwarf, {Gate4System.StarType}" : "?", _s.Found[0] == 1); Row("Distance from Sol", _s.Known ? $"{Gate4System.DistanceLy} light-years" : "?", _s.Known); Row("Worlds", _s.Known ? "6 in the catalogue" : "?", _s.Known); Row("Water", _s.Found[1] == 1 ? "present, in air" : "?", _s.Found[1] == 1); Row("Oxygen", _s.Found[2] == 1 ? "present" : "?", _s.Found[2] == 1); Row("Light gathered", $"{_s.Signal * 100:0}%", true);
        if (t > 5.5f) Key(Pads.Cap("act"), "Close the book", new Vector2(x + 90 * u, y + 316 * u));
    }
}

/// <summary>What is round the picture in the eyepiece.</summary>
sealed partial class ListenDark : Control
{
    readonly ListenSheet _s = null!; public ListenDark() { } public ListenDark(ListenSheet s) => _s = s;
    public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    // the dark of the eyepiece round a disc of sky; it opens as his eye comes to it, and dims when there is something to read
    public override void _Process(double d) => QueueRedraw();
    public override void _Draw()
    {
        var c = Size / 2; float u = Size.Y / 1080f, l = _s.LensNow, open = Mathf.Lerp(0f, 470f, l * l * (3 - 2 * l)) * u, far = Size.Length(); var black = new Color(0.004f, 0.0035f, 0.003f, 1); const int N = 72; for (int i = 0; i < N; i++) { float a0 = i / (float)N * Mathf.Tau, a1 = (i + 1.02f) / N * Mathf.Tau; var d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)); var d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)); DrawColoredPolygon(new[] { c + d0 * open, c + d1 * open, c + d1 * far, c + d0 * far }, black); }
        for (int i = 0; i < 26; i++) DrawArc(c, open - i * 3.2f * u, 0, Mathf.Tau, 96, black with { A = 0.22f * (1 - i / 26f) }, 3.6f * u, true); DrawArc(c, open + 1, 0, Mathf.Tau, 160, Hud.Amber with { A = 0.22f * l }, 1.6f * u, true); DrawArc(c, open + 16 * u, 0, Mathf.Tau, 160, Hud.Pale with { A = 0.07f * l }, 5 * u, true);
        if (_s.Page_ > 0.01f) DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.006f, 0.005f, 0.0045f, 0.80f * _s.Page_));
    }
}
