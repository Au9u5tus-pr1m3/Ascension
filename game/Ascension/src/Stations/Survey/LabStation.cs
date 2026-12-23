using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The lab bench behind the thick glass. The player works a warming cup, a slit lamp and a soft press with their own
/// hand, watches what the sample does, and decides where it goes. Nothing on the screen says what the evidence means.
/// Call <see cref="Fit"/> with the ship's lab module (or nothing, for a chamber of its own), then <see cref="OpenBench"/>.
/// </summary>
public partial class LabStation : Station
{
    public LabSheet Sheet { get; private set; } = null!;
    public LabRig Rig { get; private set; } = null!;
    public SampleBody? Body { get; private set; }
    SurveyDirector D => SurveyDirector.I!; SurveyRules R => D.R;
    CanvasLayer _layer = null!; bool _clean, _ready; Transform3D _view; float _fov = 36; float _spin, _load = 1, _t;

    // what is on the bench and what is being done to it
    public SampleState? Now { get; private set; }
    public LabTest? Test { get; private set; }
    public Reading Seen { get; private set; } = Reading.Murky;
    public bool Begun { get; private set; }
    public float Warmth { get; private set; }
    public float Depth { get; private set; }
    /// <summary>Where the comb of reference lines is, and which comb it is: 0 living, 1 stone.</summary>
    public float Comb { get; private set; } = 0.16f;
    public int Tooth { get; private set; }
    public bool Matched { get; private set; }
    public readonly List<float> Trace = new();
    public Verdict? Said { get; private set; }
    public Place? Sending { get; private set; }
    float _send, _saidT, _testT, _after = -1, _hot, _sink, _traceT; Vector2 _tool = new(0.10f, 0.26f), _mouse; bool _pushed, _shown; int _loaded = -1;

    public override void _Ready() { _layer = new CanvasLayer { Layer = 20, Visible = false }; AddChild(_layer); Sheet = new LabSheet(this); _layer.AddChild(Sheet); }

    /// <summary>Use the ship's lab, or build a plain chamber at this node when there is none.</summary>
    public void Fit(ArkModule? lab)
    {
        Rig = new LabRig(); AddChild(Rig); _ready = true;
        if (lab is LabWindows { Model: not null } w && w.Mark("view_lab") != null)
        {
            Rig.Take(w); _view = w.At("view_lab").LookingAt(Rig.StageAt * new Vector3(0, 0.068f, 0), Vector3.Up); _fov = 21.5f;
            LabWindows.OnUse = i => { if (i != 0 || !IsInstanceValid(this) || SurveyDirector.I is not { Begun: true }) return false; if (!Active) OpenBench(); return true; };
        }
        else { Rig.BuildOwn(); _view = new Transform3D(Basis.Identity, Rig.StageAt * new Vector3(0, 0.235f, 0.86f)).LookingAt(Rig.StageAt * new Vector3(0, 0.082f, 0), Vector3.Up); }
    }
    public void OpenBench() { if (!_ready) Fit(null); Open(_view, _fov, 1.1f); }

    protected override void Opened()
    {
        if (SurveyDirector.I is not { Begun: true }) { GD.PushWarning("[lab] no survey is running"); return; }
        _clean = Hud.I.Clean; Hud.I.Clean = true; D.Hold = true; Rig.InUse = true; _shown = false; Test = null; Said = null; Sending = null;
        if (!D.Once("sv_lab_first", "sv_lab_open_1", "sv_lab_teach_1", "sv_lab_teach_2", "sv_lab_teach_3") && R.S.Samples.Count > 0) D.Line("lab_open", true); if (Now == null || R.Sample(Now.Id) == null) Next();
    }
    protected override void Closing() { Hud.I.Clean = _clean; _layer.Visible = false; if (SurveyDirector.I is { } d) d.Hold = false; PutAway(); if (Rig != null) { Rig.LampLevel = 1; Rig.Seal(false); Rig.InUse = false; } }

    // ================================================================ samples
    /// <summary>Bring up the sample that has least time left.</summary>
    void Next() { var s = R.S.Samples.OrderBy(x => x.Wilts > 0 ? x.Wilts : 1e9).FirstOrDefault(); if (s != null) Bring(s.Id); else { Now = null; Drop(); if (_shown) D.Line("lab_clear", true); } }
    void Drop() { Body?.QueueFree(); Body = null; _loaded = -1; }
    public void Bring(int id)
    {
        if (R.Sample(id) is not { } s || Sending != null) return; PutAway(); Now = s;
        if (_loaded != id) { Drop(); Body = SampleBody.Grow(s.Form, s.Look); Rig.AddChild(Body); Body.GlobalTransform = Rig.StageAt; _loaded = id; _load = 0; Sfx.I.At("tray_slide", Body, -4); } if (s.Spoiled) Body!.Dead = 1; Said = null;
    }

    // ================================================================ tests
    /// <summary>Take up a tool, or put it down if it is already in hand.</summary>
    public void Take(LabTest t)
    {
        if (Now == null || Sending != null) return; if (Test == t) { PutAway(); return; } if (t == LabTest.Dark && !R.HasDark) return;
        Test = t; Begun = Matched = false; _testT = 0; _after = -1; Warmth = Depth = 0; Trace.Clear(); Comb = (Now.Look & 1) == 0 ? 0.17f : -0.17f; Tooth = 0; _tool = t == LabTest.Press ? new Vector2(0, 0.30f) : new Vector2(0.12f, 0.27f); _mouse = GetViewport().GetMousePosition(); Said = null; Sheet.PointAt("");
        Rig.Choose((int)t < 3 ? (int)t : -1); Sfx.I.Play("arm_move", -10); if (t == LabTest.Dark) Begin(); if (R.NerveLeft(Now) == 0 && t != LabTest.Dark && !Now.Done.Contains(t)) D.Once("sv_nerve", "sv_lab_nerve_1");
    }
    /// <summary>Put the tool down.</summary>
    public void PutAway() { if (Test == null) return; Test = null; Rig.Working = false; Rig.Choose(-1); Rig.HeatLevel = Rig.LightLevel = 0; Rig.LampLevel = 1; Sheet.PointAt(""); }

    /// <summary>The tool has touched the sample: from here the test counts.</summary>
    void Begin()
    {
        if (Begun || Now == null || Test is not { } t) return; Begun = true; bool again = Now.Done.Contains(t), alive = !Now.Spoiled; var s = Now; D.Do(r => { var a = r.Test(s.Id, t, out var got); Seen = got; return a; });
        if (s.Spoiled && alive) { if (Body != null) Body.Dead = 1; Sfx.I.Play("sample_drop", -6); D.Line("lab_spoiled"); } Sfx.I.Play(t switch { LabTest.Warm => "sample_heat", LabTest.Light => "sample_light", LabTest.Press => "sample_press", _ => "hum_lab" }, -10);
        if (!again && Seen == Reading.Murky) D.Once("sv_murky" + t, t switch { LabTest.Warm => "sv_lab_seed_1", LabTest.Light => "sv_lab_glare_1", _ => "sv_lab_slip_1" });
    }

    protected override void Work(float d)
    {
        if (!_shown) { _shown = true; _layer.Visible = true; if (Now != null && Body == null) Bring(Now.Id); }
        _t += d; Locked = Test != null; if (Test != null && (Input.IsActionJustPressed("cancel") || Input.IsActionJustPressed("leave"))) { Sfx.I.Play("ui_back", -10, 1, "Ui"); PutAway(); }
        var size = GetViewport().GetVisibleRect().Size; var m = GetViewport().GetMousePosition(); Lean = Lean.Lerp(new Vector3((m.X / size.X - 0.5f) * 0.045f, -(m.Y / size.Y - 0.5f) * 0.02f, 0), 1 - Mathf.Exp(-d * 4));
        _load = Mathf.MoveToward(_load, 1, d / 0.9f); if (Test == null && Sending == null) _spin += d * 0.22f; Body?.Spin(_spin);
        if (Sending != null) Send(d); else if (Test != null && Body != null) Hand(d, m); else Rest(d);
        _saidT -= d; if (Said is { Sealed: true } && _saidT < 1.4f) Rig.Seal(false); if (Said != null && _saidT <= 0 && Sending == null) { Said = null; Next(); }
        // a new sample comes up through the stage; one that is leaving goes where Send puts it
        float k = 1 - _load; bool ship = Rig.Unit > 1; Rig.Sink = ship ? 0 : 0.34f * k * k + _sink; if (Body != null && !(ship && Sending != null)) { Body.GlobalPosition = Rig.StageAt.Origin - Vector3.Up * (ship ? 0 : Rig.Sink); if (ship) Body.Scale = Vector3.One * Mathf.Max(0.001f, 1 - k * k) * Rig.Unit; }
    }

    /// <summary>With no tool in hand everything settles.</summary>
    void Rest(float d)
    {
        Rig.Working = false; Warmth = Mathf.MoveToward(Warmth, 0, d * 0.4f); if (Body is not { } b) return;
        b.Wake = Mathf.MoveToward(b.Wake, 0, d * 0.7f); b.Reach = Mathf.MoveToward(b.Reach, 0, d * 1.6f); b.Glow = Mathf.MoveToward(b.Glow, 0, d); b.Swell = Mathf.MoveToward(b.Swell, 0, d * 0.8f); b.Press = Mathf.MoveToward(b.Press, 0, d * 2); b.Heat = Mathf.MoveToward(b.Heat, 0, d * 0.5f);
    }

    /// <summary>The right hand follows the pointer or the stick.</summary>
    void Hand(float d, Vector2 mouse)
    {
        var b = Body!; _testT += d; var s = Rig.StageAt; bool on = Input.IsActionPressed("grab") || Input.IsActionPressed("confirm"), click = Input.IsActionJustPressed("grab") || Input.IsActionJustPressed("confirm");
        var stick = Stick; if (mouse.DistanceTo(_mouse) > 0.5f && !Instrument.Pad && PointerOn(new Plane(s.Basis.Z, s.Origin)) is { } p) { var q = s.AffineInverse() * p; _tool = new Vector2(q.X, q.Y); }
        _mouse = mouse; if (stick.LengthSquared() > 0.01f) _tool += new Vector2(stick.X, -stick.Y) * d * 0.34f; if (_testT < 0.35f) on = click = false; b.Target = Rig.ToolTip; float ease = 1 - Mathf.Exp(-d * 6);
        switch (Test)
        {
            case LabTest.Warm: Warm(d, b, s, on, ease); break;
            case LabTest.Light: Light(d, b, s, click, stick, ease); break;
            case LabTest.Press: Press(d, b, s, ease); break;
            case LabTest.Dark:
                Rig.Working = false; bool over = _testT > 7.5f; Rig.LampLevel = Mathf.MoveToward(Rig.LampLevel, over ? 1 : 0, d * 0.9f); float dark = 1 - Rig.LampLevel; b.Target = s * new Vector3(Mathf.Clamp(_tool.X, -0.25f, 0.25f), Mathf.Clamp(_tool.Y, 0.02f, 0.3f), 0.18f);
                b.Glow = Mathf.Lerp(b.Glow, Seen is Reading.Still or Reading.Murky ? 0 : dark * (Seen == Reading.Wrong ? 0.55f : 1), ease); b.Reach = Mathf.Lerp(b.Reach, Seen == Reading.Wrong ? dark * 0.85f : 0, ease * 0.5f); if (_testT > 9) PutAway(); break;
        }
        _pushed = on;
    }

    void Warm(float d, SampleBody b, Transform3D s, bool on, float ease)
    {
        _tool = new Vector2(Mathf.Clamp(_tool.X, -0.20f, 0.20f), Mathf.Clamp(_tool.Y, b.Top + 0.055f, 0.34f)); Rig.Working = true; Rig.Want = s * new Vector3(_tool.X, _tool.Y, 0.03f); var heart = s * new Vector3(0, b.Top * 0.55f, 0); Rig.WantAim = (heart - Rig.Want).Normalized(); float near = Mathf.Clamp(1.25f - (Rig.ToolTip - heart).Length() / (0.24f * Rig.Unit), 0.30f, 1.0f);
        Rig.HeatLevel = Mathf.MoveToward(Rig.HeatLevel, on ? 1 : 0, d * 3.5f); Warmth = Mathf.Clamp(Warmth + (on ? 0.40f * near : -0.20f) * d, 0, 1.15f); if (Warmth > 0.22f) Begin(); b.Heat = Warmth; float up = Mathf.SmoothStep(0.36f, 0.62f, Warmth);
        if (Begun) { b.Wake = Mathf.Lerp(b.Wake, Seen == Reading.Alive ? up : Seen == Reading.Wrong ? up * 0.45f : 0, ease); b.Reach = Mathf.Lerp(b.Reach, Seen == Reading.Wrong ? up : 0, ease); }
        Note(d, Seen == Reading.Alive ? b.Wake * (0.5f + 0.5f * Mathf.Sin(_t * 3.1f)) * 0.8f : Seen == Reading.Wrong && Begun ? b.Reach * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(_t * 13) * Mathf.Sin(_t * 5.3f))) : 0);
        if (b.Reach > 0.5f && _hot <= 0) { _hot = 1.7f; Sfx.I.Play("sample_alive", -6, 0.72f); } else if (b.Wake > 0.6f && b.Reach < 0.1f && _hot <= 0) { _hot = 3.2f; Sfx.I.Play("sample_alive", -13); } _hot -= d; if (Warmth >= 1 && !Now!.Spoiled) Ruin();
    }

    void Light(float d, SampleBody b, Transform3D s, bool click, Vector2 stick, float ease)
    {
        Rig.Working = true; Rig.Want = s * new Vector3(0.155f, 0.175f, 0.07f); Rig.WantAim = (s * new Vector3(0, b.Top * 0.5f, 0) - Rig.Want).Normalized(); Rig.LightLevel = Mathf.MoveToward(Rig.LightLevel, 1, d * 2.4f); Rig.LampLevel = Mathf.MoveToward(Rig.LampLevel, 0.28f, d * 2); b.Glow = Mathf.Lerp(b.Glow, Seen == Reading.Still ? 0 : 0.10f, ease); if (_testT > 0.5f) Begin();
        if (!Matched) { if (stick.LengthSquared() > 0.01f) Comb = Mathf.Clamp(Comb + stick.X * d * 0.13f, -0.2f, 0.2f); else if (!Instrument.Pad) Comb = Mathf.Lerp(Comb, Mathf.Clamp(_tool.X * 0.95f, -0.2f, 0.2f), 1 - Mathf.Exp(-d * 16)); }
        if (click && !_pushed) { Tooth = 1 - Tooth; Matched = false; Sfx.I.Play("ui_move", -10, 1, "Ui"); }
        bool fits = Begun && Seen != Reading.Murky && Tooth == (Seen == Reading.Still ? 1 : 0) && Mathf.Abs(Comb - Shift) < 0.0065f; if (fits && !Matched && _testT > 0.8f) { Matched = true; Comb = Shift; Sfx.I.Play("ui_lock", -5, 1, "Ui"); }
    }

    void Press(float d, SampleBody b, Transform3D s, float ease)
    {
        _tool = new Vector2(0, Mathf.Clamp(_tool.Y, 0.008f, 0.32f)); Rig.Working = true; Rig.Want = s * new Vector3(0, Mathf.Max(_tool.Y, b.Top * 0.16f), 0); Rig.WantAim = LabRig.Plumb; float y = (s.AffineInverse() * Rig.ToolTip).Y, was = Depth; bool soft = Now!.Form is Form.Film or Form.Frond or Form.Thread or Form.Lantern;
        Depth = Mathf.Clamp((b.Top - y) / (b.Top * 0.80f), 0, 1.1f); if (Depth > 0.03f) Begin(); if (Seen == Reading.Murky && Begun) { b.Swell = Mathf.Lerp(b.Swell, Depth * 0.7f, ease); b.Press = 0; } else if (Depth > 0.02f) { b.Press = Depth * (soft ? 1 : 0.22f); if (Depth > was + 0.0005f) _after = -1; }
        if (Begun && Depth < 0.05f && was >= 0.05f && _after < 0) { _after = 0; Tones.Play(this, Seen switch { Reading.Alive => Tones.Alive, Reading.Wrong => Tones.Wrong, Reading.Still => Tones.Dead, _ => Tones.Loose }, -5); }
        if (_after >= 0) { _after += d; float back = Echo(Seen, _after); if (Depth < 0.05f && Seen != Reading.Murky) { b.Press = Seen == Reading.Still ? Mathf.Lerp(b.Press, soft ? 0.32f : 0, ease * 0.4f) : Mathf.Max(0, -back * 0.7f); b.Swell = Seen == Reading.Wrong ? Mathf.Max(0, back) : Mathf.Max(0, back * 0.35f); } }
        Note(d, _after >= 0 && Depth < 0.05f ? Echo(Seen, _after) : Seen == Reading.Murky && Begun ? 0.12f * GD.Randf() * Mathf.Min(1, Depth * 4) : Depth * 0.9f); if (Depth >= 1.02f && !Now.Spoiled && Seen != Reading.Murky) Ruin();
    }

    void Note(float d, float v) { _traceT += d; while (_traceT > 1 / 60f) { _traceT -= 1 / 60f; Trace.Add(v); if (Trace.Count > 330) Trace.RemoveAt(0); } }
    void Ruin() { R.Spoil(Now!.Id); Seen = Reading.Still; Body!.Dead = 1; Body.Wake = Body.Reach = 0; Sfx.I.Play("sample_drop", -4, 0.8f); D.Line("lab_spoiled"); }

    /// <summary>How far this sample's lines have slid. The comb has to slide as far.</summary>
    public float Shift => Now == null ? 0 : ShiftOf(Now);
    public static float ShiftOf(SampleState s) { var r = new Rng(s.Look ^ 0xA11CE); float v = (float)r.Range(0.035, 0.12); return r.Chance(0.5) ? v : -v; }
    /// <summary>What comes back after the press lets go. Alive springs back and beats; dead gives nothing; wrong goes on growing.</summary>
    public static float Echo(Reading r, float t) => r switch
    {
        Reading.Alive => -0.34f * Mathf.Exp(-t * 3.2f) * Mathf.Cos(t * 9) + 0.30f * (Bump(t - 0.80f) + 0.6f * Bump(t - 1.06f) + Bump(t - 1.80f) + 0.6f * Bump(t - 2.06f) + Bump(t - 2.80f) + 0.6f * Bump(t - 3.06f)),
        Reading.Wrong => t < 3.4f ? Mathf.Min(0.95f, 0.16f * t * t + 0.14f * t) * (0.72f + 0.28f * Mathf.Sin(t * (9 + 4 * t))) : 0.95f * Mathf.Exp(-(t - 3.4f) * 1.4f),
        _ => 0
    };
    static float Bump(float t) => Mathf.Exp(-t * t * 320);

    // ================================================================ sending it on
    /// <summary>Why a sample can't go there, or nothing.</summary>
    public string Refused(Place where)
    {
        if (Now == null || where is not (Place.CradleA or Place.CradleB)) return ""; int i = (int)where; return R.S.Cradles[i].Sealed ? "sealed" : R.Slots(i) <= 0 && R.Holding(Now.Kind) == null ? "full" : "";
    }
    public void SendTo(Place where)
    {
        if (Now == null || Sending != null || Said != null) return; if (Refused(where) is { Length: > 0 } why) { Sfx.I.Play("ui_back", -8, 0.8f, "Ui"); if (why == "full") D.Line("lab_full"); return; }
        PutAway(); Sending = where; _send = 0; Sfx.I.Play(where switch { Place.Furnace => "furnace", Place.Archive => "tray_slide", _ => "arm_move" }, -5);
    }
    void Send(float d)
    {
        var port = Rig.Port(Sending!.Value); _send += d / (port != null ? 2.5f : 1.9f); float k = Mathf.Clamp(_send, 0, 1), e = k * k * (3 - 2 * k); Rig.LeftWant = Rig.StageAt * new Vector3(-0.13f, 0.05f, 0.05f);
        if (port is { } to && Body is { } c)
        {
            // the left hand takes it off the stage and carries it to its own door in the back wall
            var from = Rig.StageAt.Origin; float g = Mathf.Clamp((k - 0.22f) / 0.78f, 0, 1); g = g * g * (3 - 2 * g); var mid = from.Lerp(to, 0.45f) + Vector3.Up * 0.34f; var at = from.Lerp(mid, g).Lerp(mid.Lerp(to, g), g); float size = Mathf.Lerp(1, 0.42f, g); c.GlobalPosition = at; c.Scale = Vector3.One * Rig.Unit * size; Rig.LeftWant = at + Vector3.Up * c.Top * Rig.Unit * size * 0.9f; Rig.Grip(k > 0.16f);
            if (Sending == Place.Furnace) { c.Burn = Mathf.Clamp((k - 0.80f) / 0.19f, 0, 1); c.Heat = Mathf.Min(0.8f, Mathf.Max(0, k - 0.6f) * 2); } else if (Sending == Place.Archive) c.Frost = Mathf.Clamp(k * 1.5f, 0, 1);
        }
        else if (Body is { } b) switch (Sending) { case Place.Furnace: b.Burn = Mathf.Clamp(k * 1.15f, 0, 1); b.Heat = Mathf.Min(0.8f, k * 2); Rig.LampLevel = 1 - 0.5f * Mathf.Sin(k * Mathf.Pi); break; case Place.Archive: b.Frost = Mathf.Clamp(k * 1.8f, 0, 1); _sink = 0.36f * Mathf.Pow(Mathf.Max(0, k - 0.45f) / 0.55f, 2); break; default: _sink = -0.52f * e * e; break; }
        if (_send < 1 || Now == null) return; var place = Sending!.Value; int id = Now.Id; Verdict? v = null; D.Do(r => { v = r.Judge(id, place); return Act.Yes; }); Said = v; _saidT = v!.Sealed ? 4.6f : 3.1f; Sending = null; Rig.LeftWant = null; Rig.Grip(false); _sink = 0; Now = null; Drop(); Rig.LampLevel = 1; _load = 0; if (v.Sealed) Rig.Seal(true); Speak(v);
    }
    void Speak(Verdict v)
    {
        bool cradle = v.Where is Place.CradleA or Place.CradleB; if (v.Sealed) Sfx.I.Play("cradle_seal", 0); else if (v.Piece != null) { Sfx.I.Play("cradle_clear", -3); if (Game.I.S.Flags.Add("sv_first_life")) Sfx.I.Play("life_first", -4); }
        D.Line((cradle, v.Where, v.Was) switch { (true, _, Nature.Danger) => "lab_missed", (true, _, Nature.Inert) => "lab_nothing", (true, _, _) => v.Text.StartsWith("More") ? "lab_more" : "lab_useful", (_, Place.Archive, Nature.Inert) => "lab_record", (_, Place.Archive, Nature.Danger) => "lab_shelf", (_, Place.Furnace, Nature.Danger) => "lab_burnt", (_, _, Nature.Useful) => "lab_wasted", _ => "lab_record" });
    }

    public Vector2? OnScreen(Vector3 bench) => Cam == null || Cam.IsPositionBehind(Rig.StageAt * bench) ? null : Cam.UnprojectPosition(Rig.StageAt * bench);
    /// <summary>For review pictures: hold a test at a given moment.</summary>
    internal void Pose(LabTest t, float amount, Reading? force = null)
    {
        Take(t); _testT = 1; Begin(); if (force is { } f) Seen = f; if (t == LabTest.Warm) { Warmth = amount; _tool = new Vector2(0.09f, 0.24f); Body!.Wake = Seen == Reading.Alive ? 1 : 0.4f; Body.Reach = Seen == Reading.Wrong ? 1 : 0; } if (t == LabTest.Press) _tool.Y = Body!.Top * (1 - amount * 0.8f); if (t == LabTest.Light) { Comb = amount; _tool.X = amount / 0.95f; } _mouse = GetViewport().GetMousePosition();
    }
}

/// <summary>What is drawn over the bench: the tests on the left, the four ways out on the right, the reading beside the sample.</summary>
public sealed partial class LabSheet : Instrument
{
    /// <summary>Warm green is real life and nothing else. It only shows once something has taken in a Cradle.</summary>
    static readonly Color Life = new("#a5d65c"); readonly LabStation _st = null!; public LabSheet() { } public LabSheet(LabStation s) => _st = s;
    SurveyDirector D => SurveyDirector.I!; SurveyRules R => D.R; float W => Size.X; float H => Size.Y; float _shake;
    static readonly float[][] Teeth = { new[] { 0.21f, 0.31f, 0.38f, 0.60f, 0.78f }, new[] { 0.24f, 0.42f, 0.53f, 0.66f, 0.72f } }; const float Extra = 0.685f;
    protected override bool Captured => _st.Test != null;
    protected override string Prefer => "testWarm";
    protected override void Digit(int n) { if (n <= 4) _st.Take((LabTest)(n - 1)); }
    protected override void Think(float d) { if (_st.Test == null) { if (Input.IsActionJustPressed("next")) Step(1); if (Input.IsActionJustPressed("prev")) Step(-1); } _shake = _st.Said is { Sealed: true } ? 1 : Mathf.MoveToward(_shake, 0, d); }
    void Step(int way) { var l = R.S.Samples; if (l.Count < 2) return; int i = l.FindIndex(s => s.Id == _st.Now?.Id); _st.Bring(l[(i + way + l.Count) % l.Count].Id); }

    protected override void Paint()
    {
        if (SurveyDirector.I is not { Begun: true }) return; float inn = Ease("in", 1, 3, 0), side = Ease("side", _st.Test != null ? 0.35f : 1, 8, 0); Alpha = inn * side; Tests(); Ways(); Alpha = inn * Mathf.Lerp(1, 0.5f, 1 - side); Tag(); Alpha = inn;
        switch (_st.Test) { case LabTest.Warm: Warmth(); break; case LabTest.Light: Lines(); break; case LabTest.Press: Force(); break; }
        if (_st.Test != null) KeyCap(new Vector2(92, H - 214), Cap("cancel"), Amber); Banner(); Alpha = 1;
    }

    void Dark(Vector2 o, float r) { for (int i = 0; i < 4; i++) DrawCircle(o, r - i * 5, Ink with { A = 0.19f * Alpha }, true, -1, true); }
    static readonly string[] TestNames = { "Warm it", "Light it", "Press it", "Darkness" };
    void Tests()
    {
        float x = 104, y0 = H * 0.5f - 1.5f * 112 - 20; int n = R.HasDark ? 4 : 3; var s = _st.Now; if (s == null) return; int left = R.NerveLeft(s);
        for (int i = 0; i < n; i++)
        {
            var t = (LabTest)i; var o = new Vector2(x, y0 + i * 112); bool done = s.Done.Contains(t), risky = left == 0 && !done && t != LabTest.Dark; string id = "test" + t; bool hot = Spot(id, o, 44, () => _st.Take(t), risky ? 0.7f : 0), on = _st.Test == t; float f = Ease(id, on ? 1 : hot ? 0.8f : 0, 12), hold = HoldShare(id); var c = risky ? Alert : on || done ? Amber : Mix(Dim, Pale, 0.45f + 0.55f * f);
            Dark(o, 45); if (f > 0.02f) Bloom(o, 46, Amber, 0.2f * f); Ring(o, 32, c with { A = 0.95f }, done || on ? 2.2f : 1.6f); if (f > 0.02f) Ring(o, 38, Amber with { A = f * 0.6f }, 1.1f); if (hold > 0) Arc(o, 42, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Alert, 4); Glyph(t.ToString(), o, 33, c, 1.9f); if (!Pad && !done) Text(o + new Vector2(-40, -24), (i + 1).ToString(), Hud.Mono, 15, Dim, HorizontalAlignment.Center, false);
            if (done && !on) { Plate(new Rect2(o + new Vector2(44, -30), new Vector2(190, 60)), 0.55f); Record(t, s, new Rect2(o + new Vector2(54, -22), new Vector2(168, 44))); } else if (hot && !on && _st.Test == null) { Plate(new Rect2(o + new Vector2(44, -30), new Vector2(214, 62)), 0.55f); Text(o + new Vector2(56, -2), TestNames[i], Hud.SansBold, 23, Pale); Text(o + new Vector2(56, 22), t == LabTest.Dark ? "harms nothing" : risky ? "it won't stand another" : $"{R.TestDays:0} d", Hud.Sans, 18, risky ? Alert : Amber); }
        }
        // how much more it can stand
        var p = new Vector2(x - 24, y0 + n * 112 - 22); Plate(new Rect2(p + new Vector2(-18, -18), new Vector2(172, 36)), 0.5f); int most = R.Data.Forms[s.Form].Nerve; for (int i = 0; i < most; i++) { var q = p + new Vector2(i * 24, 0); var d = new[] { q + new Vector2(0, -8), q + new Vector2(7, 0), q + new Vector2(0, 8), q + new Vector2(-7, 0) }; if (i < left) Fill(d, Amber); Path(d.Append(d[0]).ToArray(), i < left ? Amber : Dim, 1.4f); }
        Text(p + new Vector2(most * 24 - 4, 6), left == 0 ? "no more" : "can stand", Hud.Sans, 17, left == 0 ? Alert : Dim);
    }

    /// <summary>What a finished test showed, kept as it was seen. A question mark means this kind of thing doesn't answer that test.</summary>
    void Record(LabTest t, SampleState s, Rect2 r)
    {
        var got = R.Read(s, t); var c = Amber with { A = 0.9f }; Line(r.Position + new Vector2(0, r.Size.Y), r.End, Pale with { A = 0.25f }, 1, 0); float mid = r.Position.Y + r.Size.Y * 0.5f; if (got == Reading.Murky) { Text(new Vector2(r.Position.X + 12, mid + 8), "?", Hud.Mono, 24, Pale with { A = 0.7f }, HorizontalAlignment.Center, false); return; }
        const int n = 84; var p = new Vector2[n];
        switch (t)
        {
            case LabTest.Warm: for (int i = 0; i < n; i++) { float k = i / (n - 1f), up = Mathf.SmoothStep(0.15f, 0.4f, k), v = got == Reading.Alive ? up * (0.5f + 0.5f * Mathf.Sin(k * 26)) * 0.75f : got == Reading.Wrong ? up * Mathf.Abs(Mathf.Sin(k * 97) * Mathf.Sin(k * 41)) : 0.02f; p[i] = new Vector2(r.Position.X + r.Size.X * k, r.End.Y - 3 - v * (r.Size.Y - 6)); } Path(p, c, 1.7f, 0.3f); break;
            case LabTest.Press: for (int i = 0; i < n; i++) { float k = i / (n - 1f) * 4.2f, v = k < 0.8f ? Mathf.Sin(k / 0.8f * Mathf.Pi * 0.5f) * 0.8f : LabStation.Echo(got, k - 0.8f); p[i] = new Vector2(r.Position.X + r.Size.X * i / (n - 1f), mid + 6 - v * r.Size.Y * 0.5f); } Path(p, c, 1.7f, 0.3f); break;
            case LabTest.Light: Band(new Rect2(r.Position + new Vector2(0, 12), new Vector2(r.Size.X, 22)), got, LabStation.ShiftOf(s), true); break;
            default: for (int i = 0; i < 5; i++) { float v = got == Reading.Still ? 0.08f : got == Reading.Alive ? 0.35f + 0.65f * Mathf.Pow(Mathf.Sin(i * 1.3f + 0.6f), 2) : i / 4f; Dot(new Vector2(r.Position.X + 14 + i * 34, mid), 3 + 6 * v, Mix(Dim, got == Reading.Wrong ? Alert : Amber, v), 0.3f); } break;
        }
    }

    // ---------------------------------------------------------------- the readings, live
    void Warmth()
    {
        var o = _st.OnScreen(new Vector3(0, 0.08f, 0)) ?? new Vector2(W / 2, H / 2); float r = H * 0.33f, a0 = Mathf.DegToRad(52), a1 = Mathf.DegToRad(-52); float At(float v) => Mathf.Lerp(a0, a1, Mathf.Clamp(v, 0, 1.1f)); Arc(o, r, a1, a0, Pale with { A = 0.35f }, 1.5f); for (int i = 0; i <= 20; i++) { var d = Vector2.FromAngle(At(i / 20f)); Line(o + d * (r + 5), o + d * (r + (i % 5 == 0 ? 18 : 11)), Pale with { A = i % 5 == 0 ? 0.7f : 0.35f }, 1.2f, 0.3f); }
        for (float v = 0.86f; v < 1.0f; v += 0.018f) { var d = Vector2.FromAngle(At(v)); Line(o + d * (r - 13), o + Vector2.FromAngle(At(v + 0.010f)) * (r - 3), Alert, 2.2f, 0.3f); } float w = _st.Warmth; Arc(o, r - 8, At(w), a0, Mix(Amber, Alert, (w - 0.7f) * 4), 6, 0.4f); var e = Vector2.FromAngle(At(w)); var tip = o + e * (r - 16); var t = e.Orthogonal(); Fill(new[] { tip, tip - e * 14 + t * 8, tip - e * 14 - t * 8 }, Pale);
        Trail(new Rect2(W * 0.5f - 230, H - 284, 460, 64)); if (w < 0.05f) Text(new Vector2(W / 2, H - 236), Pad ? "hold A, and bring it close" : "hold, and bring it close", Hud.Sans, 20, Pale, HorizontalAlignment.Center);
    }
    void Trail(Rect2 r) { Line(new Vector2(r.Position.X, r.End.Y), r.End, Pale with { A = 0.35f }, 1.2f); var l = _st.Trace; if (l.Count < 3) return; var p = new Vector2[l.Count]; for (int i = 0; i < l.Count; i++) p[i] = new Vector2(r.End.X - (l.Count - 1 - i) * r.Size.X / 330f, r.End.Y - 2 - l[i] * r.Size.Y); Path(p, Amber, 2.2f); Dot(p[^1], 3.4f, Pale); }

    void Force()
    {
        var r = new Rect2(W * 0.5f - 300, H - 298, 600, 108); float mid = r.Position.Y + r.Size.Y * 0.62f; Line(new Vector2(r.Position.X, mid), new Vector2(r.End.X, mid), Pale with { A = 0.35f }, 1.2f); for (int i = 0; i <= 30; i++) { float x = r.Position.X + r.Size.X * i / 30; Line(new Vector2(x, mid), new Vector2(x, mid + (i % 5 == 0 ? 8 : 4)), Pale with { A = 0.3f }, 1, 0); }
        var l = _st.Trace; if (l.Count > 2) { var p = new Vector2[l.Count]; for (int i = 0; i < l.Count; i++) p[i] = new Vector2(r.End.X - (l.Count - 1 - i) * r.Size.X / 330f, mid - l[i] * r.Size.Y * 0.62f); Path(p, Amber, 2.4f); Dot(p[^1], 4, Pale); }
        // how hard, beside the arm
        if (_st.OnScreen(new Vector3(0.16f, _st.Body?.Top ?? 0.1f, 0)) is { } a && _st.OnScreen(new Vector3(0.16f, 0.01f, 0)) is { } b) { Line(a, b, Pale with { A = 0.4f }, 1.3f); for (int i = 0; i <= 10; i++) { var q = a.Lerp(b, i / 10f); Line(q, q + new Vector2(i % 5 == 0 ? 14 : 8, 0), Pale with { A = 0.5f }, 1.1f, 0.3f); } for (float k = 0.86f; k < 1; k += 0.05f) { var q = a.Lerp(b, k); Line(q + new Vector2(3, 5), q + new Vector2(13, -1), Alert, 2, 0.2f); } var m = a.Lerp(b, Mathf.Clamp(_st.Depth, 0, 1)); Line(a + new Vector2(-4, 0), m + new Vector2(-4, 0), Mix(Amber, Alert, (_st.Depth - 0.7f) * 4), 5); Fill(new[] { m + new Vector2(-9, 0), m + new Vector2(-21, -7), m + new Vector2(-21, 7) }, Pale); }
        if (!_st.Begun) Plate(new Rect2(W / 2 - 130, H - 230, 260, 36), 0.5f); Text(new Vector2(W / 2, H - 206), "press down, then let go", Hud.Sans, 20, Pale, HorizontalAlignment.Center);
    }

    /// <summary>A strip of light with its dark lines.</summary>
    void Band(Rect2 r, Reading got, float shift, bool settled, bool matched = false)
    {
        const int n = 90; for (int i = 0; i < n; i++) { float k = i / (float)n; var c = Color.FromHsv(Mathf.Lerp(0.76f, 0.0f, Mathf.Pow(k, 0.9f)), 0.55f, 0.30f + 0.30f * Mathf.Sin(k * Mathf.Pi)); DrawRect(new Rect2(r.Position + new Vector2(r.Size.X * k, 0), new Vector2(r.Size.X / n + 0.6f, r.Size.Y)), c with { A = Alpha }, true); }
        void Dark(float at, float a, float w) { if (at is < 0.01f or > 0.99f) return; DrawRect(new Rect2(r.Position + new Vector2(r.Size.X * at - w / 2, 0), new Vector2(w, r.Size.Y)), new Color(0, 0, 0, a * Alpha), true); } float lw = Mathf.Max(2, r.Size.X / 150);
        if (got == Reading.Murky) { var rng = new Random(11); for (int i = 0; i < 26; i++) { float at = 0.12f + 0.78f * (float)rng.NextDouble() + 0.006f * Mathf.Sin(Now * 2 + i); Dark(at, 0.16f + 0.25f * (float)rng.NextDouble(), lw * (1.5f + 2.5f * (float)rng.NextDouble())); } return; }
        var set = Teeth[got == Reading.Still ? 1 : 0]; foreach (var t in set) Dark(t + shift, matched ? 0.28f : 0.92f, lw); if (got == Reading.Wrong) Dark(Extra + shift, 0.95f, lw);
        if (settled) foreach (var t in set) { float x = r.Position.X + r.Size.X * (t + shift); Line(new Vector2(x, r.Position.Y - 7), new Vector2(x, r.Position.Y - 1), Amber, 1.6f, 0.3f); }
    }

    void Lines()
    {
        var r = new Rect2(W * 0.5f - 340, H - 262, 680, 58); Band(r, _st.Begun ? _st.Seen : Reading.Murky, _st.Shift, false, _st.Matched); DrawRect(r, Pale with { A = 0.4f * Alpha }, false, 1.2f, true); var c = _st.Matched ? Pale : Amber; float y = r.Position.Y - 22, x0 = r.Position.X + r.Size.X * (Teeth[_st.Tooth][0] + _st.Comb), x1 = r.Position.X + r.Size.X * (Teeth[_st.Tooth][^1] + _st.Comb);
        Line(new Vector2(x0 - 14, y), new Vector2(x1 + 14, y), c, 3); foreach (var t in Teeth[_st.Tooth]) { float x = r.Position.X + r.Size.X * (t + _st.Comb); Line(new Vector2(x, y), new Vector2(x, r.Position.Y - 2), c, 2.2f); Line(new Vector2(x, r.Position.Y), new Vector2(x, r.End.Y + 10), c with { A = _st.Matched ? 0.25f : 0.8f }, 1.4f, 0.2f); }
        // the two combs
        Plate(new Rect2(W * 0.5f - 190, y - 64, 330, 48), 0.6f); for (int i = 0; i < 2; i++) { var o = new Vector2(W * 0.5f + (i == 0 ? -66 : 66), y - 40); bool on = _st.Tooth == i; Glyph(i == 0 ? "Frond" : "Crystal", o + new Vector2(-30, 0), 22, on ? Amber : Dim, 1.7f); Text(o + new Vector2(-12, 6), i == 0 ? "living" : "stone", Hud.Sans, 20, on ? Pale : Dim); if (on) Line(o + new Vector2(-42, 17), o + new Vector2(36, 17), Amber, 1.8f); }
        KeyCap(new Vector2(W * 0.5f - 148, y - 40), Pad ? "A" : "click", Dim);
    }

    // ---------------------------------------------------------------- the ways out
    void Ways()
    {
        float x = W - 118, y0 = H * 0.5f - 1.5f * 122 - 14; var s = _st.Now;
        for (int i = 0; i < 4; i++)
        {
            var place = (Place)i; bool cradle = i < 2; var o = new Vector2(x, y0 + i * 122); var c = cradle ? R.S.Cradles[i] : null; string no = _st.Refused(place), id = "to" + place; bool hot = s != null && _st.Sending == null && _st.Said == null && Spot(id, o, 50, () => _st.SendTo(place), 0.5f); float f = Ease(id, hot ? 1 : 0, 12), hold = HoldShare(id); bool shut = c is { Sealed: true }; var k = shut ? Alert with { A = 0.7f } : Mix(Pale with { A = 0.8f }, Amber, f);
            Dark(o, 58); if (shut && _shake > 0) o += new Vector2(GD.Randf() - 0.5f, GD.Randf() - 0.5f) * 9 * _shake; if (f > 0.02f) Bloom(o, 56, Amber, 0.2f * f); if (hold > 0) Arc(o, 53, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Pale, 5);
            if (cradle)
            {
                for (int q = 0; q < 3; q++) { float a = -Mathf.Pi / 2 + (q - 1) * Mathf.Tau / 3, h = Mathf.Tau / 6 - 0.10f; var p = q < c!.Pieces.Count ? c.Pieces[q] : null; Arc(o, 40, a - h, a + h, shut ? k : p != null ? Life : k, p != null ? 3.4f : 1.5f); var at = o + Vector2.FromAngle(a) * 21; if (p != null) { Bloom(at, 15, Life, 0.25f + 0.10f * Mathf.Sin(Now * 1.6f + q)); Glyph(p.Form.ToString(), at, 19, Life, 1.6f); } else if (!shut && c.Pieces.Count > 0) Ring(at, 2.6f, k with { A = 0.5f }, 1.2f); }
                if (shut) Glyph("Cross", o, 30, Alert, 3); else if (c!.Pieces.Count == 0) Glyph("Cradle", o, 27, k, 1.8f);
            }
            else { Ring(o, 36, k, 1.6f); Glyph(place.ToString(), o, 34, k, 1.8f); }
            if (f <= 0.05f || _st.Test != null) continue; var al = Alpha; Alpha = al * f; var t = o + new Vector2(-68, -4); bool full = cradle && no == "" && s != null; string odds = ""; double risk = 0; if (full) { (risk, var why) = R.StillHidden(s!); odds = risk > 0.004 ? $"{why}: 1 in {Math.Max(2, Math.Round(1 / risk)):0} it isn't" : why; }
            float pw = Mathf.Max(196, Wide(odds, Hud.Sans, 19) + 28), ph = full ? c!.Pieces.Count > 0 ? 124 : 98 : 66; Plate(new Rect2(t + new Vector2(12 - pw, -32), new Vector2(pw, ph)), 0.6f); Text(t, cradle ? "Cradle" : place == Place.Archive ? "Archive" : "Furnace", Hud.SansBold, 25, Pale, HorizontalAlignment.Right);
            if (no != "") Text(t + new Vector2(0, 25), no, Hud.Sans, 19, Alert, HorizontalAlignment.Right);
            else if (full)
            {
                Text(t + new Vector2(0, 25), "it lives, if it is safe", Hud.Sans, 19, Amber, HorizontalAlignment.Right); Text(t + new Vector2(0, 49), odds, Hud.Sans, 19, risk > 0.12 ? Alert : Pale, HorizontalAlignment.Right); if (c!.Pieces.Count > 0) Text(t + new Vector2(0, 73), $"{c.Pieces.Count} in there to lose", Hud.Sans, 18, Life, HorizontalAlignment.Right);
            }
            else Text(t + new Vector2(0, 25), place == Place.Archive ? "the record, not the life" : "nothing kept", Hud.Sans, 19, Amber, HorizontalAlignment.Right);
            Alpha = al;
        }
    }

    void Tag()
    {
        float y = H - 236; var s = _st.Now; if (s != null && _st.Test == null && _st.Sending == null)
        {
            var form = R.Data.Forms[s.Form].Name; string a = char.ToUpper(form[0]) + form[1..], b = R.SiteName(s.Site); float w = Wide(a, Hud.SansBold, 27) + 16 + Wide(b, Hud.Sans, 21), x = W * 0.5f - w / 2; Plate(new Rect2(x - 22, y - 30, w + 44, 68), 0.5f); x += Text(new Vector2(x, y), a, Hud.SansBold, 27, Pale) + 16; Text(new Vector2(x, y), b, Hud.Sans, 21, Pale with { A = 0.8f });
            var site = R.Site(s.Site); double left = s.Wilts > 0 ? s.Wilts - R.Today : 999; string more = s.Spoiled ? "dead" : left < R.C.WiltWarn ? $"dying, {left:0} d" : site is { TruthKnown: true } ? "from " + R.Data.Truths[site.Truth].Name : ""; if (more != "") Text(new Vector2(W * 0.5f, y + 26), more, Hud.Sans, 19, s.Spoiled || left < R.C.WiltWarn ? Alert : Amber, HorizontalAlignment.Center);
        }
        // the rest of the tray
        var l = R.S.Samples; float tx = W * 0.5f - (l.Count - 1) * 21; if (l.Count > 0) Plate(new Rect2(tx - 32, H - 66, (l.Count - 1) * 42 + 64, 56), 0.6f); for (int i = 0; i < l.Count; i++) { var q = l[i]; var o = new Vector2(tx + i * 42, H - 40); bool on = q.Id == s?.Id; int id = q.Id; bool hot = _st.Test == null && _st.Sending == null && Spot("tray" + id, o, 20, () => _st.Bring(id)); float f = Ease("tray" + id, on ? 1 : hot ? 0.6f : 0, 12); double left = q.Wilts > 0 ? q.Wilts - R.Today : 999; Glyph(q.Form.ToString(), o, 21 + 5 * f, q.Spoiled ? Dim : left < R.C.WiltWarn ? Alert : Mix(Dim, Amber, 0.4f + 0.6f * f), 1.6f); if (on) Line(o + new Vector2(-13, 20), o + new Vector2(13, 20), Amber, 2); }
        if (l.Count == 0 && _st.Said == null) Text(new Vector2(W / 2, H - 236), "Nothing is waiting.", Hud.Sans, 24, Pale, HorizontalAlignment.Center);
        var t2 = new Vector2(W - 60, 74); Text(t2, R.DaysLeft >= 365.25 ? $"{(int)(R.DaysLeft / 365.25)} y {(int)(R.DaysLeft % 365.25)} d" : $"{R.DaysLeft:0} d", Hud.Mono, 22, R.S.WarnedEarly ? Alert : Amber, HorizontalAlignment.Right, false); if (!R.S.Finished && R.Waiting.FirstOrDefault() is { } call) Text(t2 + new Vector2(0, 28), R.SiteName(call.Site) + " is calling", Hud.Sans, 19, Alert with { A = 0.6f + 0.4f * Mathf.Sin(Now * 5) }, HorizontalAlignment.Right);
    }

    void Banner()
    {
        float f = Ease("said", _st.Said != null ? 1 : 0, 6, 0); if (_st.Said is not { } v || f < 0.02f) return; var c = v.Sealed || v.Was == Nature.Danger && v.Where == Place.Archive ? Alert : v.Piece != null ? Life : Amber; Alpha = f; var o = new Vector2(W * 0.5f, H * 0.46f);
        if (v.Piece is { } p) { Bloom(o - new Vector2(0, 64), 74, Life, 0.30f); Glyph(p.Form.ToString(), o - new Vector2(0, 64), 74, Life, 2.6f); Text(o + new Vector2(0, 26), p.Name, Hud.SansBold, 38, Pale, HorizontalAlignment.Center); Text(o + new Vector2(0, 58), v.Text, Hud.Sans, 22, Life, HorizontalAlignment.Center); }
        else { Glyph(v.Sealed ? "Cross" : v.Where.ToString(), o - new Vector2(0, 50), 50, c, 2.4f); if (v.Sealed) Text(o + new Vector2(0, 14), "Cradle sealed", Hud.SansBold, 34, Alert, HorizontalAlignment.Center); Text(o + new Vector2(0, v.Sealed ? 46 : 14), v.Text, Hud.Sans, 23, Pale, HorizontalAlignment.Center); }
    }
    static Color Mix(Color a, Color b, float t) => a.Lerp(b, Mathf.Clamp(t, 0, 1));
}
