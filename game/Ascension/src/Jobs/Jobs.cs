using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Puts the six hands-on jobs at their stops and opens them when they are wanted.</summary>
public partial class Jobs : Node3D
{
    public static Jobs? I { get; private set; }
    public readonly Dictionary<Job, JobStation> All = new();
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; Airlock.OnUse = null; }
    public override void _Ready()
    {
        Add(new SwitchgearJob(), "Work the breakers"); Add(new GyroJob(), "Balance the rings"); Add(new FibreJob(), "Find the dead strand"); Add(new HeatJob(), "Set the valves"); Add(new HangarJob(), "Fit out the craft"); Add(new AirlockJob(), "Guide the crawler");
    }
    void Add(JobStation j, string label)
    {
        All[j.Kind] = j; if (Ark.I?.Places.TryGetValue(Expedition.PlaceOf[j.Kind], out var m) != true) return; j.Stop = m!; m!.AddChild(j);
        if (j.Kind == Job.Airlock) { Airlock.OnUse = () => { if (!j.Wanted) return false; j.Begin(); return true; }; if (m is Airlock a && a.Use is { } au) j.Relabel = () => au.Label = j.Wanted ? label : "Look outside"; return; }
        var u = m.AddUse(j.UseName, label, j.Begin, 1.9f); if (u != null) u.When = () => j.Wanted && !j.Active;
    }
    float _torch = 1;
    public override void _Process(double d)
    {
        float want = 1; foreach (var j in All.Values) { j.Relabel?.Invoke(); if (j.Active) want = j.Torch; }
        // the lamp on his chest is turned down for work close to his face, or bright metal burns out white
        if (_torch < 1 || want < 1) { _torch = Mathf.MoveToward(_torch, want, (float)d * 1.5f); if (Noah.I != null) Noah.I.Lamp.Level = _torch; }
    }
}

/// <summary>A job done with the hands. Holds the clock while it runs and reports how well it went.</summary>
public abstract partial class JobStation : Station
{
    public abstract Job Kind { get; }
    /// <summary>Name of the use, view and hand markers at the stop.</summary>
    public abstract string UseName { get; }
    /// <summary>One line on what the hands do, shown while he works. For the mouse and for a controller: see <see cref="Pads.Both"/>.</summary>
    protected abstract string Hands { get; }
    /// <summary>Lines Atlas says when the work starts and ends: how, good, fair.</summary>
    protected abstract (string how, string good, string fair) Words { get; }
    public ArkModule Stop = null!; public Action? Relabel;
    /// <summary>Play it by itself, for tests.</summary>
    public bool Auto;
    /// <summary>How bright his chest lamp is while he works here: 1 as when he walks.</summary>
    public virtual float Torch => 1;
    /// <summary>Set by tests: a made-up pointer that works the job by hand.</summary>
    public TestHands? Test;
    /// <summary>What a person would do next here.</summary>
    protected virtual TestHands.Next? Coach() => null;
    protected static Vector2 Go(Vector2? p) => p ?? new Vector2(960, 540);
    /// <summary>Set by tests: a made-up controller that works the job.</summary>
    public PadJob? PadTest;
    /// <summary>The same for a person with a controller: step to the thing, then press, hold or push.</summary>
    protected virtual PadJob.Next PadCoach()
    {
        if (Coach() is not { } w) return default; float u = GetViewport().GetVisibleRect().Size.Y / 1080f; var to = w.At - Pointer; bool there = to.Length() < 30 * u; return w.Act switch
        {
            TestHands.Act.Click => there ? new(Tap: true) : new(Flick: to), TestHands.Act.Hold => there ? new(A: true) : new(Flick: to), TestHands.Act.HoldAlt => there ? new(X: true) : new(Flick: to), TestHands.Act.Move => there ? default : new(Flick: to),
            TestHands.Act.Drag => Holding ? new(Stick: (w.To - Pointer) / (150 * u), A: true) : there ? new(A: true) : new(Flick: to), _ => default,
        };
    }
    protected JobSheet Sheet = null!; CanvasLayer _layer = null!; protected float T; bool _over; int _far; float _fov = 54; protected Vector2 Pointer; protected bool Holding, HoldingAlt, Clicked;
    /// <summary>He works with a controller: the pointer is not a mouse then, it stands where the stick has put it.</summary>
    protected bool Pad => Pads.On && Test == null;
    /// <summary>What the stick steps between here: a number for each thing, and where it is. Empty while the stick does other work.</summary>
    protected virtual IEnumerable<(int id, Vector3 at)> Things => [];
    /// <summary>What the stick has picked.</summary>
    protected int Pick = -1; public Vector2 PointerAt => Pointer;
    /// <summary>From the voyage out to the voyage home. The hole in the skin and the braking heat are only there once Atlas has called them.</summary>
    public bool Wanted => Game.I.Stage is >= Stage.Cruise and <= Stage.Homeward && Game.I.Stage is not (Stage.Crossing or Stage.ReturnCrossing) && !Game.I.S.Jobs.Done(Kind) && (Kind is not (Job.Airlock or Job.HeatExchange) || Expedition.I is { } e && e.Open.Contains(Kind) || Shot.I.Arg("job") != "");
    public override void _Ready() { _layer = new CanvasLayer { Layer = 20, Visible = false }; AddChild(_layer); Sheet = new JobSheet(this); _layer.AddChild(Sheet); }
    public virtual void Begin() { if (Active) return; _over = false; T = 0; _far = 0; Pick = -1; var m = Stop.Mark("view_" + UseName); _fov = m?.F("fov", 54) ?? 54; Open(Stop.At("view_" + UseName), _fov, 1.1f); }
    /// <summary>How far captions move up to clear what this job draws along the bottom.</summary>
    protected virtual float Lift => 0;
    protected override void Opened() { _overview = ViewAt; _leanK = 0; _handOn = false; Game.I.HoldClock = true; Hud.I.Clean = true; Hud.I.Lift = Lift; Start(); Say.I.Queue(Words.how); }
    protected override void Closing() { Game.I.HoldClock = false; Hud.I.Clean = false; Hud.I.Lift = 0; _layer.Visible = false; HandOff(); Noah.I.Hand.Press = 0; if (!_over) { Say.I.Queue("jb_later"); Left(); } }
    /// <summary>Set the job up. The view is still on its way in.</summary>
    protected virtual void Start() { }
    /// <summary>He walked away before it was done.</summary>
    protected virtual void Left() { }
    protected abstract void Do(float d);
    public abstract void Paint(JobSheet s);
    protected override void Work(float delta)
    {
        if (!_layer.Visible) { _layer.Visible = true; Sfx.I.Play("ui_lock", -14, 1, "Ui"); } T += delta;
        Holding = Input.IsActionPressed(Nm.Of("grab")); HoldingAlt = Input.IsActionPressed(Nm.Of("grab_alt")); Clicked = Pads.Fresh("grab");
        if (Pad) { Holding |= Input.IsActionPressed(Nm.Of("confirm")); HoldingAlt |= Input.IsActionPressed(Nm.Of("alt")); Clicked |= Pads.Fresh("confirm"); if (!_over) Steer(delta); } else Pointer = GetViewport().GetMousePosition();
        if (Test != null)
        {
            // a real mouse cannot leave the picture, so the made-up one may not either, and anything it needs out there is a fault
            var n = _over ? null : Coach(); var vr = GetViewport().GetVisibleRect(); if (n is { } q && q.Act != TestHands.Act.Key && !vr.Grow(-12).HasPoint(q.At) && _far++ == 0) Shot.I.Log($"PROBLEM: {Kind}: the hand has to reach {q.At:0}, which is outside the picture {vr.Size:0}");
            Test.Step(delta, n); Test.At = Test.At.Clamp(vr.Position + Vector2.One, vr.End - Vector2.One); Pointer = Test.At; Holding = Test.Down; HoldingAlt = Test.Alt; Clicked = Test.Pressed; }
        if (PadTest != null) PadTest.Step(delta, _over ? default : PadCoach());
        if (!_over) Do(delta);
    }
    /// <summary>What the stick does, once a frame: it steps from thing to thing, and the pointer stands on the one it has picked. While he holds something it stays with that.</summary>
    protected virtual void Steer(float d)
    {
        var all = Things.ToList(); if (all.Count == 0) return; if (all.All(t => t.id != Pick)) Pick = all.OrderBy(t => (OnScreen(t.at) ?? Vector2.Zero).DistanceSquaredTo(GetViewport().GetVisibleRect().Size / 2)).First().id;
        if (!Holding && !HoldingAlt && Pads.Flick is { } f && f != Vector2.Zero) Pick = Toward(all, f); if (OnScreen(all.First(t => t.id == Pick).at) is { } p) Pointer = p;
    }
    /// <summary>The next thing that way: near rather than far, and ahead rather than aside.</summary>
    int Toward(List<(int id, Vector3 at)> all, Vector2 way)
    {
        if (OnScreen(all.First(t => t.id == Pick).at) is not { } from) return Pick; int best = Pick; float least = float.MaxValue; foreach (var (id, at) in all) { if (id == Pick || OnScreen(at) is not { } p) continue; var v = p - from; float along = v.Dot(way), aside = Mathf.Abs(v.Cross(way)); if (along < 6 || aside > along * 2.4f) continue; float cost = along + aside * 1.9f; if (cost < least) { least = cost; best = id; } } return best;
    }
    /// <summary>The work is done. Say so, bank the result, and give him back his feet.</summary>
    protected async void Finish(double quality, string? line = null)
    {
        if (_over) return; _over = true; Pads.Shake(0.35f, 0.5f, 0.22f); Expedition.I?.JobDone(Kind, quality); Sfx.I.Play("ui_complete", -5, 1, "Ui"); Say.I.Queue(line ?? (quality >= 0.7 ? Words.good : Words.fair)); Sheet.Done = quality; await ToSignal(GetTree().CreateTimer(2.2 / Say.Pace), SceneTreeTimer.SignalName.Timeout); Close();
    }
    protected bool Over => _over; public float Took => T;
    public Vector2? OnScreen(Vector3 world) => Cam == null || Cam.IsPositionBehind(world) ? null : Cam.UnprojectPosition(world);
    /// <summary>Which of these places the pointer is nearest to, if any is within reach.</summary>
    protected int Nearest(IEnumerable<(int id, Vector3 at)> places, float reach) { int best = -1; float bd = reach * GetViewport().GetVisibleRect().Size.Y / 1080f; foreach (var (id, at) in places) if (OnScreen(at) is { } p && p.DistanceTo(Pointer) < bd) { bd = p.DistanceTo(Pointer); best = id; } return best; }
    protected Vector3? Ray(Plane p) => p.IntersectsRay(Cam.ProjectRayOrigin(Pointer), Cam.ProjectRayNormal(Pointer));
    // ---- his own hand on the thing he works
    Transform3D _hand; bool _handOn, _handLeft, _holds;
    /// <summary>Hands are placed by the wrist, but what touches a thing is the palm, a fingertip, or finger and thumb. back: which way the back of his hand looks. The hand lies in line with the arm
    /// that carries it, or the fingers go the way they are told.</summary>
    Transform3D Wrist(Vector3 at, Vector3 back, bool left, float along, float below, Vector3? fingers)
    {
        Transform3D t = default; var wrist = at + (Cam.GlobalPosition - at).Normalized() * along; var b = Noah.I.Body;
        for (int i = 0; i < 2; i++) { var s = b != null && NoahBody.Real ? b.Shoulder(left, wrist) : Cam.GlobalTransform * new Vector3(left ? -0.205f : 0.205f, -0.235f, 0.07f); var arm = (at - s).Normalized(); var f = fingers is { } g ? (arm * 0.55f + g).Normalized() : arm; var up = (back - f * back.Dot(f)).Normalized(); t = new Transform3D(new Basis(f.Cross(up), up, -f), at - f * along + up * below); wrist = t.Origin; }
        return t;
    }
    /// <summary>His palm round a bar, a rim or a handle.</summary>
    protected Transform3D Grip(Vector3 at, Vector3 back, bool left, Vector3? fingers = null) => Wrist(at, back, left, 0.088f, 0.045f, fingers);
    /// <summary>The tip of his forefinger just short of a thing.</summary>
    protected Transform3D Touch(Vector3 at, Vector3 back, bool left, float gap = 0.012f) => Wrist(at, back, left, 0.186f + gap, 0.012f, null);
    /// <summary>A small thing between finger and thumb.</summary>
    protected Transform3D Pinch(Vector3 at, Vector3 back, bool left, Vector3? fingers = null) => Wrist(at, back, left, 0.116f, 0.078f, fingers);
    /// <summary>Which hand he would take for a thing there: the nearer one, and the one he is already using when it makes no odds.</summary>
    protected bool Lefty(Vector3 at) => (Cam.GlobalTransform.AffineInverse() * at).X < (_handOn ? _handLeft ? 0.05f : -0.12f : -0.05f);
    Transform3D _overview; Vector3 _leanAt; float _leanK;
    /// <summary>He leans in to what he takes hold of, along the line from his eyes to it, so it stays where it is under the pointer; with nothing in his hand he straightens up again.</summary>
    protected void LeanTo(Vector3? at, float near, float d)
    {
        if (at is { } p) { _leanAt = _leanK < 0.01f ? p : _leanAt.Lerp(p, 1 - Mathf.Exp(-d * 7)); _leanK = Mathf.MoveToward(_leanK, 1, d / 0.42f); } else _leanK = Mathf.MoveToward(_leanK, 0, d / 0.6f);
        var o = _overview.Origin; ViewAt = _overview with { Origin = o.Lerp(_leanAt + (o - _leanAt).Normalized() * near, Ease(_leanK)) };
    }
    protected float Leaned => _leanK;
    /// <summary>His hand goes to this place and stays with it. From one thing to the next it lifts off and travels; it never jumps. feel: what his palm sounds like when it closes on the thing.</summary>
    protected void HandOn(Transform3D want, string pose, float press, float d, bool left, float quick = 15, string feel = "", float db = -12)
    {
        if (!_handOn || left != _handLeft) _hand = want; _handOn = true; _handLeft = left; float k = 1 - Mathf.Exp(-d * quick), far = _hand.Origin.DistanceTo(want.Origin);
        _hand = new Transform3D(new Basis(_hand.Basis.GetRotationQuaternion().Normalized().Slerp(want.Basis.GetRotationQuaternion().Normalized(), k)), _hand.Origin.Lerp(want.Origin, k)); var h = _hand; h.Origin += (Cam.GlobalPosition - h.Origin).Normalized() * Mathf.Min(0.07f, far * 0.45f); Noah.I.Hand.With(left, h, far > 0.09f ? "open" : pose); Noah.I.Hand.Press = far > 0.09f ? 0 : press;
        bool holds = pose != "open" && (_holds ? far < 0.16f : far < 0.07f && Noah.I.Hand.There); if (holds == _holds) return; _holds = holds; if (holds && feel != "") Sfx.I.Play(feel, db + Rand(-2.5f, 1.5f), Rand(0.93f, 1.07f));
    }
    protected void HandOff() { _handOn = _holds = false; Noah.I.Hand.Rest(); }
    public string HandsNow => Hands;
    static readonly Random R = new(); protected static float Rand(float a, float b) => a + (b - a) * (float)R.NextDouble(); protected static int RandInt(int a, int b) => R.Next(a, b);
    protected static float Ease(float t) { t = Mathf.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
}

/// <summary>Light, thin drawing over a job: a ring on the thing being worked, a word beside it, and what the hands do along the bottom.</summary>
public sealed partial class JobSheet : Control
{
    readonly JobStation _j = null!; public double Done = -1; float _a, _doneT; public float U => Size.Y / 1080f; public JobSheet() { } public JobSheet(JobStation j) => _j = j;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d) { bool on = _j.Active && IsVisibleInTree(); if (!on) { Done = -1; _doneT = 0; _a = 0; return; } _a = Mathf.MoveToward(_a, 1, (float)d * 3); if (Done >= 0) _doneT += (float)d; QueueRedraw(); }
    public override void _Draw()
    {
        if (Done < 0) _j.Paint(this); float u = U; if (Done >= 0) { float k = Mathf.Min(1, _doneT * 3); Centre(new Vector2(Size.X / 2, Size.Y * 0.46f), Done >= 0.7 ? "Done well" : Done >= 0.4 ? "Done" : "It will have to do", 44, Hud.Pale with { A = k }, true); DrawLine(new Vector2(Size.X / 2 - 120 * u * k, Size.Y * 0.46f + 20 * u), new Vector2(Size.X / 2 + 120 * u * k, Size.Y * 0.46f + 20 * u), Hud.Amber with { A = k }, 2.5f * u, true); return; }
        Hud.ShadeTop(this, 150 * u, 0.62f * _a); Centre(new Vector2(Size.X / 2, 58 * u), Pads.Fill(_j.HandsNow), 22, Hud.Pale with { A = 0.95f * _a }); Centre(new Vector2(Size.X / 2, 86 * u), Pads.Fill("[leave] to leave it for now"), 18, Hud.Pale with { A = 0.72f * _a });
    }
    // words stand straight on the machinery, so each has a dark edge of its own
    public void Centre(Vector2 p, string s, int size, Color c, bool bold = false) { var f = bold ? Hud.SansBold : Hud.Sans; int fs = (int)(size * U); DrawStringOutline(f, new Vector2(p.X - 1500, p.Y + 1), s, HorizontalAlignment.Center, 3000, fs, (int)(fs * 0.36f), new Color(0, 0, 0, 0.55f * c.A)); DrawString(f, new Vector2(p.X - 1500, p.Y), s, HorizontalAlignment.Center, 3000, fs, c); }
    public void Left(Vector2 p, string s, int size, Color c, Font? f = null) { f ??= Hud.Sans; int fs = (int)(size * U); DrawStringOutline(f, p + new Vector2(0, 1), s, HorizontalAlignment.Left, -1, fs, (int)(fs * 0.36f), new Color(0, 0, 0, 0.55f * c.A)); DrawString(f, p, s, HorizontalAlignment.Left, -1, fs, c); }
    public void Ring(Vector2 p, float r, Color c, float w = 2, float from = 0, float turn = 1) => DrawArc(p, r * U, -Mathf.Pi / 2 + from * Mathf.Tau, -Mathf.Pi / 2 + (from + turn) * Mathf.Tau, 64, c, w * U, true);
    public void Tag(Vector2 p, string head, string sub, bool on) { float u = U; var c = on ? Hud.Amber : Hud.Pale with { A = 0.75f }; Ring(p, on ? 25 : 18, c, on ? 2.6f : 1.6f); DrawLine(p + new Vector2((on ? 25 : 18) * u, 0), p + new Vector2(52 * u, 0), c, 1.6f * u, true); float w = Mathf.Max(Hud.SansBold.GetStringSize(head, HorizontalAlignment.Left, -1, (int)(21 * u)).X, sub == "" ? 0 : Hud.Sans.GetStringSize(sub, HorizontalAlignment.Left, -1, (int)(17 * u)).X); Back(new Rect2(p + new Vector2(52, -22) * u, new Vector2(w + 18 * u, (sub == "" ? 32 : 56) * u)), on ? 0.72f : 0.55f); Left(p + new Vector2(60 * u, 1 * u), head, 21, on ? Hud.Amber : Hud.Pale, Hud.SansBold); if (sub != "") Left(p + new Vector2(60 * u, 24 * u), sub, 17, Hud.Pale with { A = on ? 0.95f : 0.72f }); }
    static StyleBoxFlat? _bk; /// <summary>A soft dark plate behind writing.</summary>
    public void Back(Rect2 r, float a) { _bk ??= new StyleBoxFlat { ShadowSize = 7 }; _bk.SetCornerRadiusAll(5); _bk.BgColor = new Color(0.012f, 0.010f, 0.009f, a); _bk.ShadowColor = new Color(0.012f, 0.010f, 0.009f, a * 0.55f); DrawStyleBox(_bk, r); }
    public void Bar(Vector2 c, float w, float t, Color col) { float u = U; DrawLine(c - new Vector2(w * u / 2, 0), c + new Vector2(w * u / 2, 0), Hud.Pale with { A = 0.2f }, 3 * u, true); if (t > 0.002f) DrawLine(c - new Vector2(w * u / 2, 0), c + new Vector2(-w * u / 2 + w * u * Mathf.Min(1, t), 0), col, 4 * u, true); }
}
