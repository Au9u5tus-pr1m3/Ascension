using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The lab bench behind the thick glass. The player works a warming cup, a slit lamp and a soft press with their own
/// hand, watches what the sample does, and decides where it goes. A test that has given its answer puts itself away and leaves
/// a few words of what was seen; what they are worth, and whether to ask again, is his to say.
/// When something living takes one of the five places, he turns round and sees its jar fill on the table.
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
    /// <summary>What the last test showed, while the words of it stand over the sample.</summary>
    public (LabTest test, Reading got)? Answer { get; private set; }
    /// <summary>How long a steady hand has kept the sample at the right warmth, 0 to 1.</summary>
    public float Steady => Mathf.Clamp(_steady / 1.25f, 0, 1);
    /// <summary>The place at the table that the last one has just filled.</summary>
    public Want? Gift { get; private set; }
    /// <summary>He has turned round to look at it.</summary>
    public bool Turned => Gift != null && _carry > 0.35f && _carry < 4.9f;
    float _steady, _answerT, _carry = -1, _idle; LabWindows? _hall;
    float _send, _saidT, _testT, _after = -1, _hot, _sink, _traceT; Vector2 _tool = new(0.10f, 0.26f), _mouse; bool _pushed, _shown; int _loaded = -1;

    public override void _Ready() { _layer = new CanvasLayer { Layer = 20, Visible = false }; AddChild(_layer); Sheet = new LabSheet(this); _layer.AddChild(Sheet); }

    /// <summary>Use the ship's lab, or build a plain chamber at this node when there is none.</summary>
    public void Fit(ArkModule? lab)
    {
        Rig = new LabRig(); AddChild(Rig); _ready = true;
        if (lab is LabWindows { Model: not null } w && w.Mark("view_lab") != null)
        {
            _hall = w; Rig.Take(w); _view = w.At("view_lab").LookingAt(Rig.StageAt * new Vector3(0, 0.068f, 0), Vector3.Up); _fov = 21.5f;
        }
        else { Rig.BuildOwn(); _view = new Transform3D(Basis.Identity, Rig.StageAt * new Vector3(0, 0.235f, 0.86f)).LookingAt(Rig.StageAt * new Vector3(0, 0.082f, 0), Vector3.Up); }
    }
    /// <summary>He stands at the bench.</summary>
    public static bool AtWork { get; private set; }
    public void OpenBench() { if (!_ready) Fit(null); Open(_view, _fov, 1.1f); }

    protected override void Opened()
    {
        if (SurveyDirector.I is not { Begun: true }) { GD.PushWarning("[lab] no survey is running"); return; }
        AtWork = true; Noah.I.Hand.Rest(); _clean = Hud.I.Clean; Hud.I.Clean = true; D.Hold = true; Rig.InUse = true; _shown = false; Test = null; Said = null; Sending = null; Answer = null; Gift = null; _idle = 0; ViewAt = _view; ViewFov = _fov;
        if (!D.Once("sv_lab_first", "sv_lab_open_1", "sv_lab_teach_1", "sv_lab_teach_2", "sv_lab_teach_3") && R.S.Samples.Count > 0) D.Line("lab_open", true); if (Now == null || R.Sample(Now.Id) == null) Next();
    }
    public override void _ExitTree() { AtWork = false; }
    protected override void Closing() { AtWork = false; if (_hall is { } h) { h.Table.Wait = false; h.Night = 0; } Gift = null; Answer = null; Hud.I.Clean = _clean; _layer.Visible = false; if (SurveyDirector.I is { } d) d.Hold = false; PutAway(); if (Rig != null) { Rig.LampLevel = 1; Rig.Seal(false); Rig.InUse = false; } }

    // ================================================================ samples
    /// <summary>Bring up the sample that has least time left.</summary>
    void Next() { var s = R.S.Samples.OrderBy(x => x.Wilts > 0 ? x.Wilts : 1e9).FirstOrDefault(); if (s != null) Bring(s.Id); else { Now = null; Drop(); if (_shown) D.Line("lab_clear", true); } }
    void Drop() { Body?.QueueFree(); Body = null; _loaded = -1; }
    public void Bring(int id)
    {
        if (R.Sample(id) is not { } s || Sending != null || Gift != null) return; PutAway(); if (Now?.Id != id) Answer = null; Now = s;
        if (_loaded != id) { Drop(); Body = SampleBody.Grow(s.Form, s.Look); Rig.AddChild(Body); Body.GlobalTransform = Rig.StageAt; _loaded = id; _load = 0; Sfx.I.At("tray_slide", Body, -4); } if (s.Spoiled) Body!.Dead = 1; Said = null;
    }

    // ================================================================ tests
    /// <summary>Take up a tool, or put it down if it is already in hand.</summary>
    public void Take(LabTest t)
    {
        if (Now == null || Sending != null || Gift != null) return; if (Test == t) { PutAway(); return; } if (t == LabTest.Dark && !R.HasDark) return; Answer = null; _steady = 0;
        Test = t; Begun = Matched = false; _testT = 0; _after = -1; Warmth = Depth = 0; Trace.Clear(); Comb = (Now.Look & 1) == 0 ? 0.17f : -0.17f; Tooth = 0; _tool = t == LabTest.Press ? new Vector2(0, 0.30f) : new Vector2(0.12f, 0.27f); _mouse = GetViewport().GetMousePosition(); Said = null; Sheet.PointAt("");
        Rig.Choose((int)t < 3 ? (int)t : -1); Sfx.I.Play("arm_move", -10); if (t == LabTest.Dark) Begin(); if (R.NerveLeft(Now) == 0 && t != LabTest.Dark && !Now.Done.Contains(t)) D.Once("sv_nerve", "sv_lab_nerve_1");
    }
    /// <summary>Put the tool down.</summary>
    public void PutAway() { if (Test == null) return; Test = null; Rig.Working = false; Rig.Choose(-1); Rig.HeatLevel = Rig.LightLevel = 0; Rig.LampLevel = 1; Sheet.PointAt(""); }

    /// <summary>The tool has touched the sample: from here the test counts.</summary>
    void Begin()
    {
        if (Begun || Now == null || Test is not { } t) return; Begun = true; bool again = Now.Done.Contains(t), alive = !Now.Spoiled; var s = Now; D.Do(r => { var a = r.Test(s.Id, t, out var got); Seen = got; return a; });
        if (s.Spoiled && alive) { if (Body != null) Body.Dead = 1; Sfx.I.Play("sample_drop", -6); D.Line("lab_spoiled"); } Sfx.I.Play(t switch { LabTest.Warm => "sample_heat", LabTest.Light => "sample_light", LabTest.Press => "sample_press", _ => "sample_dark" }, -10);
        if (!again && Seen == Reading.Murky && D.Speak && Game.I.S.Flags.Add("sv_murky" + t)) Say.I.While(() => IsInstanceValid(this) && Now?.Id == s.Id, t switch { LabTest.Warm => "sv_lab_seed_1", LabTest.Light => "sv_lab_glare_1", _ => "sv_lab_slip_1" });
    }

    protected override void Work(float d)
    {
        if (!_shown) { _shown = true; _layer.Visible = true; if (Now != null && Body == null) Bring(Now.Id); }
        // E is the way out, always. The other mouse button puts a tool back, and so does the tool's own button; on a controller B does the one and then the other.
        _t += d; Locked = Test != null && Instrument.Pad; if (Test != null && (Input.IsActionJustPressed(Nm.Of("cancel")) || Input.IsActionJustPressed(Nm.Of("grab_alt")))) { Sfx.I.Play("ui_back", -10, 1, "Ui"); PutAway(); }
        var size = GetViewport().GetVisibleRect().Size; var m = GetViewport().GetMousePosition(); Lean = Lean.Lerp(new Vector3((m.X / size.X - 0.5f) * 0.045f, -(m.Y / size.Y - 0.5f) * 0.02f, 0), 1 - Mathf.Exp(-d * 4));
        _load = Mathf.MoveToward(_load, 1, d / 0.9f); if (Test == null && Sending == null) _spin += d * 0.22f; Body?.Spin(_spin);
        if (_hall != null) _hall.Night = _carry >= 0 ? 0 : Test == LabTest.Dark ? 0.5f + 0.5f * (1 - Rig.LampLevel) : 0.5f;
        if (_carry >= 0) { Carry(d); if (_carry >= 0 || Leaving) return; }
        if (Sending != null) Send(d); else if (Test != null && Body != null) { Hand(d, m); Answered(d); } else Rest(d);
        _answerT -= d; if (Answer != null && _answerT <= 0) Answer = null;
        _saidT -= d; if (Said is { Sealed: true } && _saidT < 1.4f) Rig.Seal(false); if (Said != null && _saidT <= 0 && Sending == null) { Said = null; if (Gift != null && _hall != null) { _carry = 0; return; } Next(); }
        // with nothing left on the bench there is nothing to stand here for
        _idle = Now == null && Said == null && Sending == null ? _idle + d : 0; if (_idle > 1.7f) { _idle = 0; Close(); return; }
        // a new sample comes up through the stage; one that is leaving goes where Send puts it
        float k = 1 - _load; bool ship = Rig.Unit > 1; Rig.Sink = ship ? 0 : 0.34f * k * k + _sink; if (Body != null && !(ship && Sending != null)) { Body.GlobalPosition = Rig.StageAt.Origin - Vector3.Up * (ship ? 0 : Rig.Sink); if (ship) Body.Scale = Vector3.One * Mathf.Max(0.001f, 1 - k * k) * Rig.Unit; }
    }

    /// <summary>Once a test has given what it can, the tool goes back by itself and the answer stays.</summary>
    void Answered(float d)
    {
        if (!Begun || Test is not { } t || Now == null) return; bool murky = Seen == Reading.Murky; if (t == LabTest.Warm && Warmth is > 0.56f and < 0.87f) _steady += d;
        bool over = Now.Spoiled ? _testT > 1.2f : t switch
        {
            LabTest.Warm => _steady > 1.25f,
            LabTest.Press => Depth < 0.05f && (murky ? _steady > 0 : _after > (Seen == Reading.Still ? 1.2f : 2.4f)),
            LabTest.Light => murky ? _testT > 2.6f : Matched && (_steady += d) > 0.9f,
            _ => _testT > 6.2f
        };
        if (t == LabTest.Press && murky && Depth > 0.3f) _steady = 1; if (!over) return; Answer = (t, Seen); _answerT = 2.6f; Sfx.I.Play("ui_scan_done", -15, Seen == Reading.Wrong ? 0.8f : 1.1f, "Ui"); PutAway();
    }

    /// <summary>He turns from the bench to the table, sees the jar take what he has just saved, and turns back.</summary>
    void Carry(float d)
    {
        if (_hall?.Table is not { } t || Gift is not { } w) { _carry = -1; Gift = null; return; } _carry += d; var at = t.GlobalTransform * t.Jars[(int)w].At; var off = (at - t.GlobalPosition) with { Y = 0 }; off = off.Normalized(); var side = off.Cross(Vector3.Up);
        var close = new Transform3D(Basis.Identity, at + off * 0.60f + side * 0.13f + Vector3.Up * 0.27f).LookingAt(at + Vector3.Up * 0.040f, Vector3.Up); bool last = R.S.Samples.Count == 0; float k = Smooth(_carry / 1.35f) * (last ? 1 : 1 - Smooth((_carry - 4.9f) / 1.25f));
        ViewAt = Look(_view, close, k); ViewFov = Mathf.Lerp(_fov, 36 - 3 * Mathf.Clamp(_carry / 5, 0, 1), k);
        if (_carry > 1.2f && t.Wait) { t.Wait = false; t.Settle((int)w, R.Filled(w)); SurveyTable.I?.Voice.Fill((int)w); if (R.FilledCount == 5) D.Line("five"); else D.Line("fill"); }
        if (last && _carry > 4.9f) { _carry = -1; Close(); } else if (_carry > 6.15f) { _carry = -1; Gift = null; ViewAt = _view; ViewFov = _fov; Next(); }
    }
    static float Smooth(float x) { x = Mathf.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Between two views the way a head turns: round, up and down, and never over on its side.</summary>
    static Transform3D Look(Transform3D a, Transform3D b, float k)
    {
        Vector3 p = a.Basis.GetEuler(), q = b.Basis.GetEuler(); return new Transform3D(Basis.FromEuler(new Vector3(Mathf.Lerp(p.X, q.X, k), Mathf.LerpAngle(p.Y, q.Y, k), Mathf.LerpAngle(p.Z, q.Z, k))), a.Origin.Lerp(b.Origin, k));
    }

    /// <summary>With no tool in hand everything settles.</summary>
    void Rest(float d)
    {
        Rig.Working = false; Warmth = Mathf.MoveToward(Warmth, 0, d * 0.4f); if (Body is not { } b) return;
        b.Wake = Mathf.MoveToward(b.Wake, 0, d * 0.7f); b.Reach = Mathf.MoveToward(b.Reach, 0, d * 1.6f); b.Glow = Mathf.MoveToward(b.Glow, 0, d); b.Swell = Mathf.MoveToward(b.Swell, 0, d * 0.8f); b.Press = Mathf.MoveToward(b.Press, 0, d * 2); b.Heat = Mathf.MoveToward(b.Heat, 0, d * 0.5f);
    }

    /// <summary>For tests: where his hand is.</summary>
    public string Told => $"tool {_tool:0.000} carry {_carry:0.0} load {_load:0.0} idle {_idle:0.0} t {_testT:0.0}";
    /// <summary>The right hand follows the pointer or the stick.</summary>
    void Hand(float d, Vector2 mouse)
    {
        var b = Body!; _testT += d; var s = Rig.StageAt; bool on = Input.IsActionPressed(Nm.Of("grab")) || Input.IsActionPressed(Nm.Of("confirm")), click = Input.IsActionJustPressed(Nm.Of("grab")) || Input.IsActionJustPressed(Nm.Of("confirm"));
        var stick = Stick; if (mouse.DistanceTo(_mouse) > 0.5f && !Instrument.Pad && PointerOn(new Plane(s.Basis.Z, s.Origin)) is { } p) { var q = s.AffineInverse() * p; _tool = new Vector2(q.X, q.Y); }
        _mouse = mouse; if (stick.LengthSquared() > 0.01f) _tool += new Vector2(stick.X, -stick.Y) * d * 0.34f; if (_testT < 0.35f) on = click = false; b.Target = Rig.ToolTip; float ease = 1 - Mathf.Exp(-d * 6);
        switch (Test)
        {
            case LabTest.Warm: Warm(d, b, s, on, ease); break;
            case LabTest.Light: Light(d, b, s, click, stick, ease); break;
            case LabTest.Press: Press(d, b, s, ease); break;
            case LabTest.Dark:
                Rig.Working = false; bool over = _testT > 5.2f; Rig.LampLevel = Mathf.MoveToward(Rig.LampLevel, over ? 1 : 0, d * 0.9f); float dark = 1 - Rig.LampLevel; b.Target = s * new Vector3(Mathf.Clamp(_tool.X, -0.25f, 0.25f), Mathf.Clamp(_tool.Y, 0.02f, 0.3f), 0.18f);
                b.Glow = Mathf.Lerp(b.Glow, Seen is Reading.Still or Reading.Murky ? 0 : dark * (Seen == Reading.Wrong ? 0.55f : 1), ease); b.Reach = Mathf.Lerp(b.Reach, Seen == Reading.Wrong ? dark * 0.85f : 0, ease * 0.5f); break;
        }
        _pushed = on;
    }

    void Warm(float d, SampleBody b, Transform3D s, bool on, float ease)
    {
        _tool = new Vector2(Mathf.Clamp(_tool.X, -0.20f, 0.20f), Mathf.Clamp(_tool.Y, b.Top + 0.055f, 0.34f)); Rig.Working = true; Rig.Want = s * new Vector3(_tool.X, _tool.Y, 0.03f); var heart = s * new Vector3(0, b.Top * 0.55f, 0); Rig.WantAim = (heart - Rig.Want).Normalized(); float near = Mathf.Clamp(1.25f - (Rig.ToolTip - heart).Length() / (0.24f * Rig.Unit), 0.30f, 1.0f);
        Rig.HeatLevel = Mathf.MoveToward(Rig.HeatLevel, on ? 1 : 0, d * 3.5f); Warmth = Mathf.Clamp(Warmth + (on ? 0.47f * near : -0.20f) * d, 0, 1.15f); if (Warmth > 0.22f) Begin(); b.Heat = Warmth; float up = Mathf.SmoothStep(0.36f, 0.62f, Warmth);
        if (Begun) { b.Wake = Mathf.Lerp(b.Wake, Seen == Reading.Alive ? up : Seen == Reading.Wrong ? up * 0.45f : 0, ease); b.Reach = Mathf.Lerp(b.Reach, Seen == Reading.Wrong ? up : 0, ease); }
        Note(d, Seen == Reading.Alive ? b.Wake * (0.5f + 0.5f * Mathf.Sin(_t * 3.1f)) * 0.8f : Seen == Reading.Wrong && Begun ? b.Reach * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(_t * 13) * Mathf.Sin(_t * 5.3f))) : 0);
        if (b.Reach > 0.5f && _hot <= 0) { _hot = 1.7f; Sfx.I.Play("sample_alive", -6, 0.72f); } else if (b.Wake > 0.6f && b.Reach < 0.1f && _hot <= 0) { _hot = 3.2f; Sfx.I.Play("sample_alive", -13); } _hot -= d; if (Warmth >= 1 && !Now!.Spoiled) Ruin();
    }

    void Light(float d, SampleBody b, Transform3D s, bool click, Vector2 stick, float ease)
    {
        Rig.Working = true; Rig.Want = s * new Vector3(0.155f, 0.175f, 0.07f); Rig.WantAim = (s * new Vector3(0, b.Top * 0.5f, 0) - Rig.Want).Normalized(); Rig.LightLevel = Mathf.MoveToward(Rig.LightLevel, 1, d * 2.4f); Rig.LampLevel = Mathf.MoveToward(Rig.LampLevel, 0.28f, d * 2); b.Glow = Mathf.Lerp(b.Glow, Seen == Reading.Still ? 0 : 0.10f, ease); if (_testT > 0.5f) Begin();
        if (!Matched && Instrument.Pad) { float x = Pads.Stick.X; Comb = Mathf.Clamp(Comb + x * d * 0.17f, -0.2f, 0.2f); if (Begun && Mathf.Abs(x) < 0.12f && Mathf.Abs(Comb - Shift) < 0.016f) Comb = Mathf.Lerp(Comb, Shift, 1 - Mathf.Exp(-d * 6)); }      // let go beside the lines, it settles on them
        else if (!Matched) { if (stick.LengthSquared() > 0.01f) Comb = Mathf.Clamp(Comb + stick.X * d * 0.13f, -0.2f, 0.2f); else if (!Instrument.Pad) Comb = Mathf.Lerp(Comb, Mathf.Clamp(_tool.X * 0.95f, -0.2f, 0.2f), 1 - Mathf.Exp(-d * 16)); }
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
        if (Now == null || Sending != null || Said != null || Gift != null) return; Answer = null; if (Refused(where) is { Length: > 0 } why) { Sfx.I.Play("ui_back", -8, 0.8f, "Ui"); if (why == "full") D.Line("lab_full"); return; }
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
        if (_send < 1 || Now == null) return; var place = Sending!.Value; int id = Now.Id; Verdict? v = null; var had = Enum.GetValues<Want>().Where(w => R.Filled(w) != null).ToHashSet(); if (_hall != null) _hall.Table.Wait = true;
        D.Do(r => { v = r.Judge(id, place); return Act.Yes; }); Gift = v!.Piece == null || _hall == null ? null : Enum.GetValues<Want>().Where(w => R.Filled(w) != null && !had.Contains(w)).Select(w => (Want?)w).FirstOrDefault(); if (Gift == null && _hall != null) _hall.Table.Wait = false; _carry = -1;
        Said = v; _saidT = v.Sealed ? 3.8f : Gift != null ? 1.7f : 2.3f; Sending = null; Rig.LeftWant = null; Rig.Grip(false); _sink = 0; Now = null; Drop(); Rig.LampLevel = 1; _load = 0; if (v.Sealed) Rig.Seal(true); Speak(v);
    }
    void Speak(Verdict v)
    {
        if (Gift != null && _hall != null) { Sfx.I.Play("cradle_clear", -3); if (Game.I.S.Flags.Add("sv_first_life")) Sfx.I.Play("life_first", -4); return; }
        bool cradle = v.Where is Place.CradleA or Place.CradleB; if (v.Sealed) Sfx.I.Play("cradle_seal", 0); else if (v.Piece != null) { Sfx.I.Play("cradle_clear", -3); if (Game.I.S.Flags.Add("sv_first_life")) Sfx.I.Play("life_first", -4); }
        D.Line((cradle, v.Where, v.Was) switch { (true, _, Nature.Danger) => "lab_missed", (true, _, Nature.Inert) => "lab_nothing", (true, _, _) => v.Text.StartsWith("More") ? "lab_more" : "lab_useful", (_, Place.Archive, Nature.Inert) => "lab_record", (_, Place.Archive, Nature.Danger) => "lab_shelf", (_, Place.Furnace, Nature.Danger) => "lab_burnt", (_, _, Nature.Useful) => "lab_wasted", _ => "lab_record" });
    }

    public Vector2? OnScreen(Vector3 bench) => Cam == null || Cam.IsPositionBehind(Rig.StageAt * bench) ? null : Cam.UnprojectPosition(Rig.StageAt * bench);
    /// <summary>For review pictures: the words of an answer.</summary>
    internal void Show(LabTest t, Reading r) { Answer = (t, r); _answerT = 9; }
    /// <summary>For review pictures: hold a test at a given moment.</summary>
    internal void Pose(LabTest t, float amount, Reading? force = null)
    {
        Take(t); _testT = 1; Begin(); _steady = -99; if (force is { } f) Seen = f; if (t == LabTest.Warm) { Warmth = amount; _tool = new Vector2(0.09f, 0.24f); Body!.Wake = Seen == Reading.Alive ? 1 : 0.4f; Body.Reach = Seen == Reading.Wrong ? 1 : 0; } if (t == LabTest.Press) _tool.Y = Body!.Top * (1 - amount * 0.8f); if (t == LabTest.Light) { Comb = amount; _tool.X = amount / 0.95f; } _mouse = GetViewport().GetMousePosition();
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
    protected override void Think(float d) { if (_st.Test == null) { if (Input.IsActionJustPressed(Nm.Of("next"))) Step(1); if (Input.IsActionJustPressed(Nm.Of("prev"))) Step(-1); } _shake = _st.Said is { Sealed: true } ? 1 : Mathf.MoveToward(_shake, 0, d); }
    void Step(int way) { var l = R.S.Samples; if (l.Count < 2) return; int i = l.FindIndex(s => s.Id == _st.Now?.Id); _st.Bring(l[(i + way + l.Count) % l.Count].Id); }

    protected override void Paint()
    {
        if (SurveyDirector.I is not { Begun: true }) return; float inn = Ease("in", 1, 3, 0), side = Ease("side", _st.Test != null ? 0.35f : 1, 8, 0), gift = Ease("gift", _st.Turned ? 1 : 0, 5, 0); if (gift > 0.02f && _st.Gift is { } w) { Alpha = gift; Filled(w); Alpha = 1; } if (_st.Gift != null && _st.Said == null) return; Alpha = inn * side; Tests(); Ways(); Alpha = inn * Mathf.Lerp(1, 0.5f, 1 - side); Tag(); Alpha = inn;
        switch (_st.Test) { case LabTest.Warm: Warmth(); break; case LabTest.Light: Lines(); break; case LabTest.Press: Force(); break; }
        if (_st.Test != null) { float kw = CapWide(Cap("cancel")); KeyCap(new Vector2(80 + kw / 2, H - 214), Cap("cancel"), Amber); Text(new Vector2(94 + kw, H - 208), "put it back", Hud.Sans, 18, Dim); } Seen(); Banner(); Alpha = 1;
    }

    void Dark(Vector2 o, float r) { for (int i = 0; i < 4; i++) DrawCircle(o, r - i * 5, Ink with { A = 0.19f * Alpha }, true, -1, true); }
    static readonly string[] TestNames = { "Warm it", "Light it", "Press it", "Darkness" };
    /// <summary>What was seen, in as few words as it takes.</summary>
    static string Said(LabTest t, Reading r) => (t, r) switch
    {
        (LabTest.Warm, Reading.Alive) => "It wakes", (LabTest.Warm, Reading.Wrong) => "It wakes, and reaches for the heat", (LabTest.Warm, Reading.Still) => "It only gets warm", (LabTest.Warm, _) => "It sits the heat out",
        (LabTest.Light, Reading.Alive) => "Living lines", (LabTest.Light, Reading.Wrong) => "One line too many", (LabTest.Light, Reading.Still) => "The lines of a stone", (LabTest.Light, _) => "It breaks the light up",
        (LabTest.Press, Reading.Alive) => "It springs back, and beats", (LabTest.Press, Reading.Wrong) => "It pushes back, and goes on", (LabTest.Press, Reading.Still) => "It stays as it was pressed", (LabTest.Press, _) => "It slips away",
        (_, Reading.Alive) => "It glows, slowly", (_, Reading.Wrong) => "It glows, and comes closer", _ => "It stays dark"
    };
    static Color Ink_(Reading r) => r switch { Reading.Wrong => Alert, Reading.Alive => Amber, _ => Pale with { A = 0.7f } };
    /// <summary>Where everything seen so far points, or null while nothing has been seen.</summary>
    Place? Leans()
    {
        if (_st.Now is not { } s) return null; if (s.Spoiled) return Place.Archive; var l = s.Done.Select(t => R.Read(s, t)).ToList(); if (l.Contains(Reading.Wrong)) return Place.Furnace; if (l.Contains(Reading.Still)) return Place.Archive;
        if (!l.Contains(Reading.Alive)) return null; foreach (var c in new[] { Place.CradleA, Place.CradleB }) if (_st.Refused(c) == "") return c; return null;
    }
    void Tests()
    {
        float x = 104, y0 = H * 0.5f - 1.5f * 112 - 20; int n = R.HasDark ? 4 : 3; var s = _st.Now; if (s == null) return; int left = R.NerveLeft(s);
        for (int i = 0; i < n; i++)
        {
            var t = (LabTest)i; var o = new Vector2(x, y0 + i * 112); bool done = s.Done.Contains(t), risky = left == 0 && !done && t != LabTest.Dark; string id = "test" + t; bool hot = Spot(id, o, 44, () => _st.Take(t), risky ? 0.7f : 0), on = _st.Test == t; float f = Ease(id, on ? 1 : hot ? 0.8f : 0, 12), hold = HoldShare(id); var c = risky ? Alert : on || done ? Amber : Mix(Dim, Pale, 0.45f + 0.55f * f);
            Dark(o, 45); if (f > 0.02f) Bloom(o, 46, Amber, 0.2f * f); Ring(o, 32, c with { A = 0.95f }, done || on ? 2.2f : 1.6f); if (f > 0.02f) Ring(o, 38, Amber with { A = f * 0.6f }, 1.1f); if (hold > 0) Arc(o, 42, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Alert, 4); Glyph(t.ToString(), o, 33, c, 1.9f); if (!Pad && !done) Text(o + new Vector2(-40, -24), (i + 1).ToString(), Hud.Mono, 15, Dim, HorizontalAlignment.Center, false);
            if (done && !on) { var got = R.Read(s, t); string words = Said(t, got); Back(new Rect2(o + new Vector2(44, -36), new Vector2(Mathf.Max(190, Wide(words, Hud.Sans, 18) + 26), 74)), 0.55f); Record(t, s, new Rect2(o + new Vector2(56, -30), new Vector2(168, 36))); Text(o + new Vector2(56, 28), words, Hud.Sans, 18, Ink_(got)); }
            else if (!on && _st.Test == null) { Back(new Rect2(o + new Vector2(44, Mathf.Lerp(-18, -30, f)), new Vector2(Mathf.Lerp(Wide(TestNames[i], Hud.Sans, 21) + 24, 214, f), Mathf.Lerp(36, 62, f))), Mathf.Lerp(0.42f, 0.66f, f)); Text(o + new Vector2(56, Mathf.Lerp(7, -2, f)), TestNames[i], f > 0.5f ? Hud.SansBold : Hud.Sans, f > 0.5f ? 23 : 21, Mix(Pale with { A = 0.72f }, Pale, f)); if (f > 0.02f) Text(o + new Vector2(56, 22), t == LabTest.Dark ? "harms nothing" : risky ? "it won't stand another" : $"{R.TestDays:0} {(R.TestDays < 1.5 ? "day" : "days")}", Hud.Sans, 18, (risky ? Alert : Amber) with { A = f }); }
        }
        // how much more it can stand
        var p = new Vector2(x - 24, y0 + n * 112 - 22); Back(new Rect2(p + new Vector2(-18, -18), new Vector2(172, 36)), 0.5f); int most = R.Data.Forms[s.Form].Nerve; for (int i = 0; i < most; i++) { var q = p + new Vector2(i * 24, 0); var d = new[] { q + new Vector2(0, -8), q + new Vector2(7, 0), q + new Vector2(0, 8), q + new Vector2(-7, 0) }; if (i < left) Fill(d, Amber); Path(d.Append(d[0]).ToArray(), i < left ? Amber : Dim, 1.4f); }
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
        // the warmth to keep it at, and how long he has kept it there
        Arc(o, r + 9, At(0.86f), At(0.56f), Pale with { A = 0.30f }, 8, 0.3f); if (_st.Steady > 0.01f) Arc(o, r + 9, Mathf.Lerp(At(0.56f), At(0.86f), _st.Steady), At(0.56f), Amber, 8, 0.3f);
        for (float v = 0.86f; v < 1.0f; v += 0.018f) { var d = Vector2.FromAngle(At(v)); Line(o + d * (r - 13), o + Vector2.FromAngle(At(v + 0.010f)) * (r - 3), Alert, 2.2f, 0.3f); } float w = _st.Warmth; Arc(o, r - 8, At(w), a0, Mix(Amber, Alert, (w - 0.7f) * 4), 6, 0.4f); var e = Vector2.FromAngle(At(w)); var tip = o + e * (r - 16); var t = e.Orthogonal(); Fill(new[] { tip, tip - e * 14 + t * 8, tip - e * 14 - t * 8 }, Pale);
        Trail(new Rect2(W * 0.5f - 230, H - 284, 460, 64)); string tip2 = w < 0.05f ? Pad ? $"hold {Cap("confirm")}, and bring it close" : "hold, and bring it close" : w > 0.80f ? "not so hot" : w > 0.5f && _st.Steady < 1 ? "keep it there" : ""; if (tip2 != "") Text(new Vector2(W / 2, H - 304), tip2, Hud.Sans, 20, w > 0.80f ? Alert : Pale, HorizontalAlignment.Center);
    }
    void Trail(Rect2 r) { Line(new Vector2(r.Position.X, r.End.Y), r.End, Pale with { A = 0.35f }, 1.2f); var l = _st.Trace; if (l.Count < 3) return; var p = new Vector2[l.Count]; for (int i = 0; i < l.Count; i++) p[i] = new Vector2(r.End.X - (l.Count - 1 - i) * r.Size.X / 330f, r.End.Y - 2 - l[i] * r.Size.Y); Path(p, Amber, 2.2f); Dot(p[^1], 3.4f, Pale); }

    void Force()
    {
        var r = new Rect2(W * 0.5f - 300, H - 298, 600, 108); float mid = r.Position.Y + r.Size.Y * 0.62f; Line(new Vector2(r.Position.X, mid), new Vector2(r.End.X, mid), Pale with { A = 0.35f }, 1.2f); for (int i = 0; i <= 30; i++) { float x = r.Position.X + r.Size.X * i / 30; Line(new Vector2(x, mid), new Vector2(x, mid + (i % 5 == 0 ? 8 : 4)), Pale with { A = 0.3f }, 1, 0); }
        var l = _st.Trace; if (l.Count > 2) { var p = new Vector2[l.Count]; for (int i = 0; i < l.Count; i++) p[i] = new Vector2(r.End.X - (l.Count - 1 - i) * r.Size.X / 330f, mid - l[i] * r.Size.Y * 0.62f); Path(p, Amber, 2.4f); Dot(p[^1], 4, Pale); }
        // how hard, beside the arm
        if (_st.OnScreen(new Vector3(0.16f, _st.Body?.Top ?? 0.1f, 0)) is { } a && _st.OnScreen(new Vector3(0.16f, 0.01f, 0)) is { } b) { Line(a, b, Pale with { A = 0.4f }, 1.3f); for (int i = 0; i <= 10; i++) { var q = a.Lerp(b, i / 10f); Line(q, q + new Vector2(i % 5 == 0 ? 14 : 8, 0), Pale with { A = 0.5f }, 1.1f, 0.3f); } for (float k = 0.86f; k < 1; k += 0.05f) { var q = a.Lerp(b, k); Line(q + new Vector2(3, 5), q + new Vector2(13, -1), Alert, 2, 0.2f); } var m = a.Lerp(b, Mathf.Clamp(_st.Depth, 0, 1)); Line(a + new Vector2(-4, 0), m + new Vector2(-4, 0), Mix(Amber, Alert, (_st.Depth - 0.7f) * 4), 5); Fill(new[] { m + new Vector2(-9, 0), m + new Vector2(-21, -7), m + new Vector2(-21, 7) }, Pale); }
        if (!_st.Begun) Back(new Rect2(W / 2 - 130, H - 230, 260, 36), 0.5f); Text(new Vector2(W / 2, H - 206), "press down, then let go", Hud.Sans, 20, Pale, HorizontalAlignment.Center);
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
        Back(new Rect2(W * 0.5f - 190, y - 64, 330, 48), 0.6f); for (int i = 0; i < 2; i++) { var o = new Vector2(W * 0.5f + (i == 0 ? -66 : 66), y - 40); bool on = _st.Tooth == i; Glyph(i == 0 ? "Frond" : "Crystal", o + new Vector2(-30, 0), 22, on ? Amber : Dim, 1.7f); Text(o + new Vector2(-12, 6), i == 0 ? "living" : "stone", Hud.Sans, 20, on ? Pale : Dim); if (on) Line(o + new Vector2(-42, 17), o + new Vector2(36, 17), Amber, 1.8f); }
        KeyCap(new Vector2(W * 0.5f - 148, y - 40), Pad ? Cap("confirm") : "click", Dim);
    }

    // ---------------------------------------------------------------- the ways out
    void Ways()
    {
        float x = W - 118, y0 = H * 0.5f - 1.5f * 122 - 14; var s = _st.Now; var lean = _st.Test == null && _st.Sending == null && _st.Said == null ? Leans() : null; bool any = Focus.StartsWith("to");
        for (int i = 0; i < 4; i++)
        {
            var place = (Place)i; bool cradle = i < 2; var o = new Vector2(x, y0 + i * 122); var c = cradle ? R.S.Cradles[i] : null; string no = _st.Refused(place), id = "to" + place; bool hot = s != null && _st.Sending == null && _st.Said == null && Spot(id, o, 50, () => _st.SendTo(place), 0.5f), here = lean == place; float f = Ease(id, hot ? 1 : here && !any ? 0.92f : 0, 12), hold = HoldShare(id); bool shut = c is { Sealed: true }; var k = shut ? Alert with { A = 0.7f } : Mix(Pale with { A = 0.8f }, Amber, f);
            Dark(o, 58); if (shut && _shake > 0) o += new Vector2(GD.Randf() - 0.5f, GD.Randf() - 0.5f) * 9 * _shake; if (f > 0.02f) Bloom(o, 56, Amber, 0.2f * f); if (hold > 0) Arc(o, 53, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Pale, 5);
            if (cradle)
            {
                for (int q = 0; q < 3; q++) { float a = -Mathf.Pi / 2 + (q - 1) * Mathf.Tau / 3, h = Mathf.Tau / 6 - 0.10f; var p = q < c!.Pieces.Count ? c.Pieces[q] : null; Arc(o, 40, a - h, a + h, shut ? k : p != null ? Life : k, p != null ? 3.4f : 1.5f); var at = o + Vector2.FromAngle(a) * 21; if (p != null) { Bloom(at, 15, Life, 0.25f + 0.10f * Mathf.Sin(Now * 1.6f + q)); Glyph(p.Form.ToString(), at, 19, Life, 1.6f); } else if (!shut && c.Pieces.Count > 0) Ring(at, 2.6f, k with { A = 0.5f }, 1.2f); }
                if (shut) Glyph("Cross", o, 30, Alert, 3); else if (c!.Pieces.Count == 0) Glyph("Cradle", o, 27, k, 1.8f);
            }
            else { Ring(o, 36, k, 1.6f); Glyph(place.ToString(), o, 34, k, 1.8f); }
            if (here) Ring(o, 48 + 3 * Mathf.Sin(Now * 3), Amber with { A = 0.35f + 0.25f * Mathf.Sin(Now * 3) }, 1.4f); string name = cradle ? "Cradle" : place == Place.Archive ? "Archive" : "Furnace"; if (f < 0.95f && _st.Test == null) Back(new Rect2(o + new Vector2(-80 - Wide(name, Hud.Sans, 21), -19), new Vector2(Wide(name, Hud.Sans, 21) + 24, 36)), 0.42f * (1 - f)); if (f < 0.95f && _st.Test == null) Text(o + new Vector2(-68, 6), name, Hud.Sans, 21, Pale with { A = 0.72f * (1 - f) }, HorizontalAlignment.Right);
            if (f <= 0.05f || _st.Test != null) continue; var al = Alpha; Alpha = al * f; var t = o + new Vector2(-68, -4); bool full = cradle && no == "" && s != null; string odds = ""; double risk = 0; if (full) { (risk, var why) = R.StillHidden(s!); odds = risk > 0.004 ? $"{why}: 1 in {Math.Max(2, Math.Round(1 / risk)):0} it isn't" : why; }
            float pw = Mathf.Max(196, Wide(odds, Hud.Sans, 19) + 28), ph = full ? c!.Pieces.Count > 0 ? 124 : 98 : 66; Back(new Rect2(t + new Vector2(12 - pw, -32), new Vector2(pw, ph)), 0.6f); Text(t, name, Hud.SansBold, 25, Pale, HorizontalAlignment.Right);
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
            var form = R.Data.Forms[s.Form].Name; string a = char.ToUpper(form[0]) + form[1..], b = R.SiteName(s.Site); double left = s.Wilts > 0 ? s.Wilts - R.Today : 999; var want = R.SampleWants(s).ToList(); var free = want.Where(q => R.Filled(q) == null).ToList();
            string more = s.Spoiled ? "dead" : left < R.C.WiltWarn ? $"dying, {left:0} days" : free.Count > 0 ? $"for {string.Join(" or ", free.Select(q => q.ToString().ToLowerInvariant()))}, if it lives" : want.Count > 0 ? "that place at the table is filled" : ""; bool bad = s.Spoiled || left < R.C.WiltWarn;
            float g = want.Count * 40, wa = Wide(a, Hud.SansBold, 27) + 16 + Wide(b, Hud.Sans, 21), wm = Wide(more, Hud.Sans, 19), w = Mathf.Max(wa, wm), x = W * 0.5f - (w + g) / 2; Back(new Rect2(x - 22, y - 30, w + g + 44, 68), 0.5f);
            for (int i = 0; i < want.Count; i++) { bool open = free.Contains(want[i]) && !bad; var o = new Vector2(x + 14 + i * 40, y + 4); if (open) Bloom(o, 26, Amber, 0.22f); Glyph("Want" + want[i], o, 28, open ? Amber : Dim, 1.9f); }
            x += g + (g > 0 ? 6 : 0); float x1 = x + Text(new Vector2(x, y), a, Hud.SansBold, 27, Pale) + 16; Text(new Vector2(x1, y), b, Hud.Sans, 21, Pale with { A = 0.8f }); if (more != "") Text(new Vector2(x, y + 26), more, Hud.Sans, 19, bad ? Alert : free.Count > 0 ? Amber : Dim);
        }
        // the rest of the tray
        var l = R.S.Samples; float tx = W * 0.5f - (l.Count - 1) * 21; if (l.Count > 0) Back(new Rect2(tx - 32, H - 66, (l.Count - 1) * 42 + 64, 56), 0.6f); for (int i = 0; i < l.Count; i++) { var q = l[i]; var o = new Vector2(tx + i * 42, H - 40); bool on = q.Id == s?.Id; int id = q.Id; bool hot = _st.Test == null && _st.Sending == null && Spot("tray" + id, o, 20, () => _st.Bring(id)); float f = Ease("tray" + id, on ? 1 : hot ? 0.6f : 0, 12); double left = q.Wilts > 0 ? q.Wilts - R.Today : 999; Glyph(q.Form.ToString(), o, 21 + 5 * f, q.Spoiled ? Dim : left < R.C.WiltWarn ? Alert : Mix(Dim, Amber, 0.4f + 0.6f * f), 1.6f); if (on) Line(o + new Vector2(-13, 20), o + new Vector2(13, 20), Amber, 2); }
        if (l.Count == 0 && _st.Said == null) Text(new Vector2(W / 2, H - 236), "Nothing is waiting.", Hud.Sans, 24, Pale, HorizontalAlignment.Center);
        var t2 = new Vector2(W - 60, 74); Text(t2, R.DaysLeft >= 365.25 ? $"{(int)(R.DaysLeft / 365.25)} y {(int)(R.DaysLeft % 365.25)} d" : $"{R.DaysLeft:0} d", Hud.Mono, 22, R.S.WarnedEarly ? Alert : Amber, HorizontalAlignment.Right, false); if (!R.S.Finished && R.Waiting.FirstOrDefault() is { } call) Text(t2 + new Vector2(0, 28), R.SiteName(call.Site) + " is calling", Hud.Sans, 19, Alert with { A = 0.6f + 0.4f * Mathf.Sin(Now * 5) }, HorizontalAlignment.Right);
    }

    /// <summary>The answer to a test, over the thing it was asked of, for as long as it takes to read.</summary>
    void Seen()
    {
        float f = Ease("seen", _st.Answer != null ? 1 : 0, 9, 0); if (_st.Answer is not { } got || f < 0.02f) return; string words = Said(got.test, got.got); var at = _st.OnScreen(new Vector3(0, (_st.Body?.Top ?? 0.1f) + 0.045f, 0)) ?? new Vector2(W / 2, H * 0.36f); float y = Mathf.Max(120, at.Y - 26 - 8 * f), w = Wide(words, Hud.SansBold, 30);
        var was = Alpha; Alpha = was * f; Back(new Rect2(at.X - w / 2 - 24, y - 34, w + 48, 50), 0.5f); Text(new Vector2(at.X, y), words, Hud.SansBold, 30, Ink_(got.got) with { A = 1 }, HorizontalAlignment.Center); Alpha = was;
    }

    /// <summary>One of the five places has just been filled.</summary>
    void Filled(Want w)
    {
        if (R.Filled(w) is not { } p) return; int n = R.FilledCount; float y = H * 0.785f; Back(new Rect2(W / 2 - 230, y - 100, 460, 144), 0.5f); Text(new Vector2(W / 2, y), p.Name, Hud.SansBold, 38, Pale, HorizontalAlignment.Center); Text(new Vector2(W / 2, y + 31), n == 5 ? "All five places are filled" : $"{w} is filled. {n} of five", Hud.Sans, 22, Life, HorizontalAlignment.Center);
        for (int i = 0; i < 5; i++) { var q = (Want)i; bool on = R.Filled(q) != null; var o = new Vector2(W / 2 + (i - 2) * 46, y - 74); if (q == w) Bloom(o, 30, Life, 0.4f); Glyph("Want" + q, o, q == w ? 34 : 26, on ? Life : Dim, 2); }
    }

    void Banner()
    {
        float f = Ease("said", _st.Said != null ? 1 : 0, 6, 0); if (_st.Said is not { } v || f < 0.02f) return; var c = v.Sealed || v.Was == Nature.Danger && v.Where == Place.Archive ? Alert : v.Piece != null ? Life : Amber; Alpha = f; var o = new Vector2(W * 0.5f, H * 0.46f);
        if (v.Piece is { } p) { Bloom(o - new Vector2(0, 64), 74, Life, 0.30f); Glyph(p.Form.ToString(), o - new Vector2(0, 64), 74, Life, 2.6f); Text(o + new Vector2(0, 26), p.Name, Hud.SansBold, 38, Pale, HorizontalAlignment.Center); Text(o + new Vector2(0, 58), v.Text, Hud.Sans, 22, Life, HorizontalAlignment.Center); }
        else { Glyph(v.Sealed ? "Cross" : v.Where is Place.CradleA or Place.CradleB ? "Cradle" : v.Where.ToString(), o - new Vector2(0, 50), 50, c, 2.4f); if (v.Sealed) Text(o + new Vector2(0, 14), "Cradle sealed", Hud.SansBold, 34, Alert, HorizontalAlignment.Center); Text(o + new Vector2(0, v.Sealed ? 46 : 14), v.Text, Hud.Sans, 23, Pale, HorizontalAlignment.Center); }
    }
    static Color Mix(Color a, Color b, float t) => a.Lerp(b, Mathf.Clamp(t, 0, 1));
}
