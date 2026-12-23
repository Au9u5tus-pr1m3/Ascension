using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The survey, run from the chair at the glass. The Ark climbs to a higher orbit so the whole face of the
/// world fills the view, and the instrument is drawn on what it describes.
/// Needs a <see cref="SurveyDirector"/> in the scene. Open it with <see cref="Station.Open"/>; the view is turned to the world by itself.
/// </summary>
public partial class SurveyStation : Station
{
    /// <summary>The camera angle that suits the instrument.</summary>
    public const float Fov = 50;
    public SurveySheet Sheet { get; private set; } = null!;
    /// <summary>Turn the camera to face the world. Off if a scene wants its own framing.</summary>
    public bool FaceWorld = true;
    const float HighOrbit = 2.12f; CanvasLayer _layer = null!; float _climb, _dim = 1, _wasExposure = 1; bool _clean, _shown; static float[]? _home;

    public override void _Ready()
    {
        _layer = new CanvasLayer { Layer = 20, Visible = false }; AddChild(_layer); Sheet = new SurveySheet(this); _layer.AddChild(Sheet);
        _home ??= SpaceMap.Vantages.Select(v => v.Dist).ToArray();
    }
    /// <summary>Put every world back where the bridge likes to see it.</summary>
    public override void _ExitTree() { if (_home != null) for (int i = 0; i < _home.Length; i++) SpaceMap.Vantages[i].Dist = _home[i]; }

    protected override void Opened()
    {
        if (SurveyDirector.I is not { Begun: true } d) { GD.PushWarning("[survey] no survey is running"); return; }
        _clean = Hud.I.Clean; Hud.I.Clean = true; d.AutoRun = true; _shown = false; Sheet.Begin(); if (_dim > 0.999f && SpaceView.I is { } v) _wasExposure = v.Exposure;
        d.Once("sv_open", "sv_open_1", "sv_open_2", "sv_teach_scan_1");
    }
    protected override void Closing() { Hud.I.Clean = _clean; _layer.Visible = false; if (SurveyDirector.I is { } d) { d.AutoRun = false; d.Hold = false; d.StopJump(); } Sheet.End(); }
    protected override void Work(float delta)
    {
        if (!_shown) { _shown = true; _layer.Visible = true; Sfx.I.Play("ui_lock", -12, 1, "Ui"); }
        Locked = Sheet.Busy; if (Sheet.Busy && (Input.IsActionJustPressed("cancel") || Input.IsActionJustPressed("leave"))) Sheet.Back();
        if (SurveyDirector.I is { Finished: true } && !Sheet.Busy) Close();
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; bool open = Active && _layer != null; _climb = Mathf.MoveToward(_climb, open && _shown || Active && !_shown ? 1 : 0, d / 2.6f); if (_shown && !_layer!.Visible) _climb = Mathf.MoveToward(_climb, 0, d / 1.3f);
        float k = _climb * _climb * (3 - 2 * _climb);
        if (_home != null) for (int i = 0; i < 3; i++) SpaceMap.Vantages[i].Dist = Mathf.Lerp(_home[i], HighOrbit, k);
        if (SpaceView.I is { } v)
        {
            float want = Active && _shown && _layer!.Visible ? v.World == 1 ? 0.5f : 0.78f : 1; if (Active || _dim < 0.999f) { _dim = Mathf.MoveToward(_dim, want, d * 0.5f); v.Exposure = _wasExposure * _dim; }
            if (Active && FaceWorld) { var to = v.WorldDirection; if (to.LengthSquared() > 0.5f && Mathf.Abs(to.Y) < 0.99f) ViewAt = ViewAt with { Basis = Basis.LookingAt(to, Vector3.Up) }; }
        }
        base._Process(delta);
    }

    /// <summary>Where a place on the world below is on the screen, or null when it is over the horizon.</summary>
    public Vector2? OnScreen(double lat, double lon)
    {
        if (SpaceView.I is not { } v || v.Travelling || Cam == null || v.SurfacePoint((float)lat, (float)lon) is not { } p || Cam.IsPositionBehind(p)) return null; return Cam.UnprojectPosition(p);
    }
}

/// <summary>Everything the survey station draws: rings on the ground, one card beside the place it speaks of, and thin scales at the edges.</summary>
public sealed partial class SurveySheet : Instrument
{
    enum Card { None, Site, Call, Event, Fleet, Lost }
    readonly SurveyStation _st = null!; Card _card; int _site, _team, _craft; string _who = "", _msg = "", _show = ""; float _msgT, _showT, _age, _wait; LossRecord? _loss; readonly HashSet<int> _aside = new(); readonly Queue<LossRecord> _losses = new(); int _seenLosses; double _ghost;
    SurveyDirector D => SurveyDirector.I!; SurveyRules R => D.R; SurveyState S => D.R.S;
    float W => Size.X; float H => Size.Y;
    /// <summary>A card is open, so Back closes it before it leaves the chair.</summary>
    public bool Busy => _card != Card.None;
    public SurveySheet() { }
    public SurveySheet(SurveyStation s) => _st = s;

    public void Begin() { _card = Card.None; _aside.Clear(); _wait = 1.2f; _seenLosses = S.Losses.Count; _show = ""; Live = true; }
    public void End() { _card = Card.None; if (SpaceView.I is { } v && _show != "") v.ShowScan(_show, 0); _show = ""; }
    public void Back() { Sfx.I.Play("ui_back", -10, 1, "Ui"); if (_card is Card.Call or Card.Event) _aside.Add(_team); if (_card == Card.Fleet) _aside.Add(-1); Shut(); }
    void Shut() { _card = Card.None; _site = 0; _wait = 0.5f; }
    void Open(Card c) { _card = c; _age = 0; _msg = ""; Focus = ""; }
    void Say(string s) { _msg = s; _msgT = 4; }

    // ================================================================ what happens each frame
    protected override void Think(float d)
    {
        if (SurveyDirector.I is not { Begun: true }) return; _age += d; _msgT -= d; _wait -= d; _ghost = 0;
        while (_seenLosses < S.Losses.Count) _losses.Enqueue(S.Losses[_seenLosses++]);
        if (_card is Card.Call or Card.Event) { if (R.Team(_team) is not { } t || t.Phase is not (TeamPhase.Calling or TeamPhase.Deciding)) Shut(); else if ((t.Phase == TeamPhase.Deciding) != (_card == Card.Event)) Open(t.Phase == TeamPhase.Deciding ? Card.Event : Card.Call); }
        if (_card == Card.Fleet && R.Run(_who) is not { Event: not "" }) Shut();
        if (_card == Card.Site && (R.Site(_site) is not { } s || s.World != S.World || S.HeadingFor >= 0)) Shut();
        if (_card == Card.None && _wait <= 0) Next();
        D.Hold = _card is Card.Call or Card.Event or Card.Fleet or Card.Lost;
        if (_card is Card.None or Card.Site && Focus != "fit" && Input.IsActionJustPressed("alt")) RunOn();
        if (Input.IsActionJustPressed("next")) Cycle(1); if (Input.IsActionJustPressed("prev")) Cycle(-1);
        Layers(d);
    }

    void Next()
    {
        if (_losses.Count > 0) { _loss = _losses.Dequeue(); Open(Card.Lost); return; }
        if (R.Waiting.FirstOrDefault(t => !_aside.Contains(t.Id)) is { } t) { Hear(t); return; }
        if (!_aside.Contains(-1) && S.Runs.FirstOrDefault(r => r.Event != "") is { } run) { _who = run.Who; Open(Card.Fleet); }
    }
    void Hear(TeamState t) { _team = t.Id; _site = t.Site; _aside.Remove(t.Id); Open(t.Phase == TeamPhase.Deciding ? Card.Event : Card.Call); }
    void RunOn() { if (_card == Card.Site) Shut(); _wait = 0.2f; D.RunOn(); }

    void Cycle(int way)
    {
        var ids = R.Here.Sites.Where(s => _st.OnScreen(s.Lat, s.Lon) != null).OrderBy(s => _st.OnScreen(s.Lat, s.Lon)!.Value.X).Select(s => s.Id).ToList(); if (ids.Count == 0) return;
        int i = ids.IndexOf(_site); Pick(ids[(i + way + ids.Count) % ids.Count]);
    }

    /// <summary>Show a pass sweeping over the world, or a finished layer the player asked to see.</summary>
    void Layers(float d)
    {
        if (SpaceView.I is not { } v) return; string want = ""; float amount = 1;
        if (S.Scanning is { } sc) { want = R.Data.Scans[sc].Layer; amount = (float)Math.Clamp((R.Today - S.BusyFrom) / Math.Max(0.1, S.BusyUntil - S.BusyFrom), 0.02, 1); _showT = 3.2f; }
        else if (_pinned != null && R.Here.Scans.Contains(_pinned.Value)) want = R.Data.Scans[_pinned.Value].Layer;
        else if ((_showT -= d) > 0) { want = _show; amount = 1; }
        if (want != _show && _show != "") v.ShowScan(_show, 0); if (want != "") v.ShowScan(want, amount); _show = want;
    }
    Scan? _pinned;

    protected override void Digit(int n)
    {
        if (_card == Card.Call) Press(n switch { 1 => "push", 2 => "hold", _ => "lift" }); else if (_card is Card.Event or Card.Fleet) Press("choice" + (n - 1)); else if (_card == Card.Site && R.Ready.ElementAtOrDefault(n - 1) is { } c) _craft = c.Id; else if (_card == Card.None && n <= 4) Press("scan" + (Scan)(n - 1));
    }
    protected override string Prefer => _card switch { Card.Call => R.LookNow(R.Team(_team)!).FindHi > 0 ? "push" : "lift", Card.Event or Card.Fleet => "choice0", Card.Lost => "goon", Card.Site => "land", _ => "" };

    // ================================================================ orders
    void Pick(int id)
    {
        if (R.TeamAt(id) is { Phase: TeamPhase.Calling or TeamPhase.Deciding } t) { Hear(t); return; }
        if (_card is Card.Call or Card.Event) _aside.Add(_team); _site = id; Open(Card.Site); if (R.CraftOf(_craft) is not { Status: CraftStatus.Ready }) _craft = Best(R.Site(id)!);
        D.Once("sv_craft", "sv_teach_craft_1");
    }
    int Best(SiteState s) => R.Ready.OrderBy(c => { var o = R.LookBefore(s, c.Fit); return o.Lo + o.Hi; }).FirstOrDefault()?.Id ?? 0;
    void Order(Order o) { var a = D.Do(r => r.Answer(_team, o)); if (a.Ok) { Sfx.I.Play(o == Core.Survey.Order.Push ? "ui_lock" : "ui_move", -8, 1, "Ui"); Shut(); } else Say(a.Why); }
    void Choose(int i) { if (_card == Card.Fleet) { var a = D.Do(r => r.ChooseFleet(_who, i)); if (a.Ok) Shut(); return; } int team = _team; var b = D.Do(r => r.Choose(team, i)); if (!b.Ok) { Say(b.Why); return; } _wait = 0.25f; if (R.Team(team) is not { Phase: TeamPhase.Calling }) { _card = Card.None; _site = 0; _wait = 1.6f; } }
    void Land() { var a = D.Do(r => r.Launch(_site, _craft)); if (a.Ok) { Sfx.I.Play("launch_clamps", -6); Shut(); } else Say(a.Why); }
    void Scans(Scan s) { if (R.Here.Scans.Contains(s) && !R.WorthRepeating(s)) { _pinned = _pinned == s ? null : s; return; } var a = D.StartScan(s); if (!a.Ok) Say(a.Why); else { _pinned = null; if (_card == Card.Site) Shut(); } }

    // ================================================================ drawing
    static string Pct(double lo, double hi) { int a = (int)Math.Round(lo * 100), b = (int)Math.Round(hi * 100); return a == b ? $"{a}%" : $"{a}–{b}%"; }
    static string Days(double d) => d >= 365.25 ? $"{(int)(d / 365.25)} y {(int)(d % 365.25)} d" : $"{Math.Max(0, (int)Math.Ceiling(d))} d";
    static Color Mix(Color a, Color b, float t) => a.Lerp(b, Mathf.Clamp(t, 0, 1));
    static Color Heat(double risk) => Mix(Amber, Alert, (float)((risk - 0.08) / 0.22));
    float Quiet => 1 - 0.72f * Ease("quiet", _card is Card.Event or Card.Fleet or Card.Call or Card.Lost ? 1 : 0, 7, 0);

    protected override void Paint()
    {
        if (SurveyDirector.I is not { Begun: true }) return; float inn = Ease("in", 1, 2.4f, 0);
        Alpha = inn; Places(); Alpha = inn * Quiet; Passes(); System(); Fleet(); Teams(); Gauge(); Alpha = inn * (0.45f + 0.55f * Quiet); Ribbon(); Alpha = 1;
        switch (_card) { case Card.Site: SiteCard(); break; case Card.Call: CallCard(); break; case Card.Event: EventCard(); break; case Card.Fleet: EventCard(); break; case Card.Lost: LostCard(); break; default: if (_msgT > 0) { Alpha = Mathf.Min(1, _msgT); Text(new Vector2(W / 2, H - 214), _msg, Hud.Sans, 22, Alert, HorizontalAlignment.Center); } break; }
        Alpha = 1;
    }

    // ---------------------------------------------------------------- rings on the ground
    Vector2? Around(SiteState s, float deg, float angle) { float c = Mathf.Cos(Mathf.DegToRad((float)s.Lat)); return _st.OnScreen(s.Lat + deg * Mathf.Sin(angle), s.Lon + deg * Mathf.Cos(angle) / Mathf.Max(0.2f, c)); }
    void Ground(SiteState s, float deg, float from, float to, Color c, float w, int n = 9) { var p = new List<Vector2>(); for (int i = 0; i <= n; i++) if (Around(s, deg, Mathf.Lerp(from, to, i / (float)n)) is { } q) p.Add(q); if (p.Count > 1) { Path(p.ToArray(), Ink with { A = 0.42f * c.A }, w + 5.5f, 0); Path(p.ToArray(), c, w); } }

    void Places()
    {
        if (S.HeadingFor >= 0) return; bool dimmed = _card != Card.None;
        foreach (var s in R.Here.Sites)
        {
            if (_st.OnScreen(s.Lat, s.Lon) is not { } at) continue; bool sel = s.Id == _site && _card != Card.None; var team = R.TeamAt(s.Id); bool calls = team?.Phase is TeamPhase.Calling or TeamPhase.Deciding, done = s.Finds.Count == 0 && s.Visits > 0;
            string id = "site" + s.Id; int sid = s.Id; bool hot = _card is Card.None or Card.Site && Spot(id, at, 40, () => Pick(sid)); float f = Ease(id, sel ? 1 : hot ? 0.75f : 0, 11), a = (dimmed && !sel ? _card == Card.Site ? 0.6f : 0.22f : 1) * (done ? 0.45f : 1);
            var tone = calls ? Alert : Amber; Color C(float k) => Mix(tone, Pale, f * 0.35f) with { A = k * a }; float r = 2.15f + 0.35f * f, q = Mathf.Pi / 2;
            // four quarters, one for each pass: solid when read, broken when blurred, bare ends when nobody has looked
            for (int i = 0; i < 4; i++)
            {
                var scan = (Scan)i; float mid = q - i * q, h = q / 2 - 0.12f; var sight = R.SightOf(s, scan);
                if (sight == Sight.Clear) Ground(s, r, mid - h, mid + h, C(1), 2.4f);
                else if (sight == Sight.Blurred) for (int k = 0; k < 4; k++) Ground(s, r, mid - h + k * h / 2, mid - h + k * h / 2 + h * 0.26f, C(0.85f), 2.0f, 2);
                else { Ground(s, r, mid - h, mid - h + 0.16f, C(1), 2.2f, 2); Ground(s, r, mid + h - 0.16f, mid + h, C(1), 2.2f, 2); for (int k = 1; k < 5; k++) { float q0 = mid - h + 0.16f + (2 * h - 0.32f) * k / 5; Ground(s, r, q0 - 0.018f, q0 + 0.018f, C(0.75f), 2.0f, 1); } }
                int n = 0; foreach (var hz in s.Hazards) if (R.Data.Hazards[hz.Kind].Scan == scan && R.SightOf(s, hz.Kind) == Sight.Clear) { float at2 = mid + (n++ - 0.5f) * 0.42f, sw = (float)SurveyRules.Swell(hz, R.Today); if (Around(s, r + 0.35f, at2) is { } p0 && Around(s, r + 0.95f + sw * 0.5f, at2) is { } p1) Line(p0, p1, Mix(Amber, Alert, sw * 1.3f - 0.2f) with { A = a }, 3.2f); }
            }
            if (f > 0.02f) { float turn = Now * 0.25f; for (int k = 0; k < 3; k++) Ground(s, r + 1.35f, turn + k * Mathf.Tau / 3, turn + k * Mathf.Tau / 3 + 0.8f, C(f * 0.8f), 1.3f, 8); }
            if (calls) { float t = Now * 0.8f % 1; Ground(s, r + t * 2.6f, 0, Mathf.Tau, Alert with { A = (1 - t) * a }, 2.2f, 28); }
            // the middle: the team if one is there, else what is known of life
            if (team != null) { Glyph(R.CraftOf(team.Craft)!.Fit.ToString(), at, 23, C(1), 1.9f); if (team.Phase is TeamPhase.Working or TeamPhase.Holding or TeamPhase.Descending or TeamPhase.Climbing) { float k = Mathf.Clamp((float)((R.Today - team.From) / Math.Max(0.1, team.Due - team.From)), 0, 1); Arc(at, 24, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * k, C(1), 2.2f); } }
            else if (done) Glyph("Tick", at, 13, C(1), 1.6f);
            else if (R.LifeSign(s) is { } life) { if (life == 0) Line(at - new Vector2(5, 0), at + new Vector2(5, 0), C(0.9f), 2); for (int i = 0; i < life; i++) Dot(at + new Vector2((i - (life - 1) * 0.5f) * 9, 0), 2.7f, C(1)); }
            else Text(at + new Vector2(0, 8), "?", Hud.Mono, 24, C(1), HorizontalAlignment.Center, false);
            if (hot && !sel && _card == Card.None) { bool right = at.X < W * 0.6f; Text(at + new Vector2(right ? 46 : -46, 7), R.SiteName(s.Id), Hud.SansBold, 23, Pale, right ? HorizontalAlignment.Left : HorizontalAlignment.Right); }
        }
    }

    // ---------------------------------------------------------------- the edges
    void Passes()
    {
        float x = 92, y0 = H * 0.5f - 1.5f * 104;
        for (int i = 0; i < 4; i++)
        {
            var scan = (Scan)i; var def = R.Data.Scans[scan]; var o = new Vector2(x, y0 + i * 104); bool done = R.Here.Scans.Contains(scan), again = R.WorthRepeating(scan), now = S.Scanning == scan; string id = "scan" + scan;
            bool can = !R.Busy && !S.Leaving, hot = Spot(id, o, 44, () => Scans(scan), done && !again ? 0 : 0.4f); float f = Ease(id, hot ? 1 : 0, 12), hold = HoldShare(id);
            var c = done || now ? Amber : Pale with { A = 0.72f };
            if (done) Ring(o, 32, c with { A = 0.9f }, 1.8f); else for (int k = 0; k < 16; k++) Arc(o, 32, k * Mathf.Tau / 16, k * Mathf.Tau / 16 + 0.2f, c, 1.5f);
            if (now) { float k = (float)Math.Clamp((R.Today - S.BusyFrom) / Math.Max(0.1, S.BusyUntil - S.BusyFrom), 0, 1); Arc(o, 38, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * k, Amber, 3); }
            if (f > 0.01f) { Bloom(o, 46, Amber, 0.18f * f); Ring(o, 38, Amber with { A = f * 0.6f }, 1.1f); } if (hold > 0) Arc(o, 42, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Pale, 4);
            Glyph(scan.ToString(), o, 34, done || now ? Amber : Mix(Dim, Pale, 0.3f + f * 0.7f), 1.9f);
            if (!done && !now) Text(o + new Vector2(27, 34), "?", Hud.Mono, 19, Pale with { A = 0.85f }, HorizontalAlignment.Center, false); else if (again) for (int k = 0; k < 3; k++) Dot(o + new Vector2(20 + k * 7, 34), 2, Amber);
            if (_pinned == scan) { var p = o + new Vector2(-50, 0); Fill(new[] { p + new Vector2(0, -7), p + new Vector2(10, 0), p + new Vector2(0, 7) }, Amber); }
            if (f > 0.05f)
            {
                var a = Alpha; Alpha = a * f; var t = o + new Vector2(60, -6); var (days, fuel) = R.ScanCost(scan); if (hot && (!done || again)) _ghost = fuel; Text(t, again ? def.Name + " again" : def.Name, Hud.SansBold, 25, Pale);
                if (!done || again) { float w = Text(t + new Vector2(0, 25), $"{days:0} d  ", Hud.Mono, 18, can ? Amber : Dim, counts: false); Glyph("Fuel", t + new Vector2(w + 6, 19), 15, can ? Amber : Dim, 1.4f); Text(t + new Vector2(w + 18, 25), $"{fuel:0.0}", Hud.Mono, 18, can ? Amber : Dim, counts: false); Text(t + new Vector2(0, 49), S.World != 3 ? def.Gives : scan == Scan.Atmosphere ? "a safer path for the Harvester" : "for the record", Hud.Sans, 18, Dim with { A = 1 }); }
                else Text(t + new Vector2(0, 25), _pinned == scan ? "shown" : "show it", Hud.Sans, 18, Amber); Alpha = a;
            }
        }
    }

    static readonly string[] WorldKinds = { "living world", "ice moon", "ember world", "giant" };
    void System()
    {
        var def = Gate4System.Worlds[S.World]; bool going = S.HeadingFor >= 0; Text(new Vector2(60, 74), def.Name, Hud.SansBold, 31, Pale); Text(new Vector2(60, 100), going ? "leaving for the " + WorldKinds[S.HeadingFor] : WorldKinds[S.World], Hud.Sans, 19, Dim);
        Vector2 P(int i) => i switch { 2 => new(134, 148), 0 => new(204, 148), 1 => new(224, 128), _ => new(318, 148) }; float[] size = { 7, 3.6f, 6, 11 };
        Line(new Vector2(74, 148), new Vector2(340, 148), Pale with { A = 0.3f }, 1); Dot(new Vector2(64, 148), 5, Amber); Ticks(new Vector2(64, 148), 9, 0, Mathf.Tau * 7 / 8, 7, 4, Amber with { A = 0.7f }, 1.2f);
        for (int i = 0; i < 4; i++)
        {
            int w = i; var o = P(i); bool here = i == S.World && !going; string id = "world" + i; bool hot = !here && Spot(id, o, i == 1 ? 13 : 20, () => { var a = D.GoTo(w); if (!a.Ok) Say(a.Why); }, 0.7f); float f = Ease(id, hot ? 1 : 0, 12);
            if (i == 3) { DrawSetTransform(o, -0.35f, new Vector2(1, 0.3f)); Ring(Vector2.Zero, 18, Pale with { A = 0.5f }, 1.6f, 0); DrawSetTransform(Vector2.Zero); }
            Dot(o, size[i], here || i == S.HeadingFor ? Amber : Mix(Dim, Pale, f)); if (here) Ring(o, size[i] + 6, Amber, 1.6f); if (f > 0.02f) Ring(o, size[i] + 5 + 3 * f, Pale with { A = f }, 1.4f); float hold = HoldShare(id); if (hold > 0) Arc(o, size[i] + 11, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Pale, 3.5f);
            if (hot && R.Passage(S.World, i) is { } p) { _ghost = p.Fuel; var t = new Vector2(60, 190); float x = Text(t, char.ToUpper(WorldKinds[i][0]) + WorldKinds[i][1..], Hud.SansBold, 22, Pale); x += Text(t + new Vector2(x + 14, 0), $"{p.Days:0} d ", Hud.Mono, 18, Amber, counts: false) + 14; Glyph("Fuel", t + new Vector2(x + 8, -6), 15, Amber, 1.4f); Text(t + new Vector2(x + 20, 0), $"{p.Fuel:0.0}", Hud.Mono, 18, Amber, counts: false); if (i == 3) Text(t + new Vector2(0, 24), "short fuel runs from there", Hud.Sans, 18, Dim with { A = 1 }); }
        }
        if (going) { float k = (float)Math.Clamp((R.Today - S.BusyFrom) / Math.Max(0.1, S.BusyUntil - S.BusyFrom), 0, 1); var o = P(S.World).Lerp(P(S.HeadingFor), k); Line(P(S.World), P(S.HeadingFor), Amber with { A = 0.8f }, 1.4f); Glyph("Ship", o, 16, Pale, 1.6f); }
    }

    void Gauge()
    {
        float x = W - 58, y1 = H * 0.5f + 210, y0 = H * 0.5f - 210; float Y(double f) => Mathf.Lerp(y1, y0, (float)(f / 100)); float level = Ease("fuel", (float)R.Fuel, 4), keep = (float)Stores.ReturnFuel; bool low = R.SpareFuel < R.C.FuelMargin; var c = low ? Alert : Amber;
        Line(new Vector2(x, y0), new Vector2(x, y1), Pale with { A = 0.35f }, 1.2f); for (int i = 0; i <= 20; i++) { float y = Y(i * 5); Line(new Vector2(x + 5, y), new Vector2(x + (i % 2 == 0 ? 15 : 10), y), Pale with { A = i % 2 == 0 ? 0.6f : 0.3f }, 1.1f, 0.3f); }
        // what the journey home needs is crossed off
        for (float y = y1; y > Y(keep) + 4; y -= 9) Line(new Vector2(x - 9, y), new Vector2(x - 1, y - 7), Pale with { A = 0.5f }, 1.3f, 0.3f); Line(new Vector2(x - 16, Y(keep)), new Vector2(x + 16, Y(keep)), Pale, 1.6f); Glyph("Home", new Vector2(x - 28, Y(keep)), 17, Pale with { A = 0.9f }, 1.5f);
        if (level > keep) { Line(new Vector2(x - 5, Y(keep) - 2), new Vector2(x - 5, Y(level)), c, 5); }
        if (_ghost > 0) { float g = Mathf.Max(keep, level - (float)_ghost), b = 0.55f + 0.45f * Mathf.Sin(Now * 7); Line(new Vector2(x - 5, Y(level)), new Vector2(x - 5, Y(g)), R.CanAfford(_ghost) ? Pale with { A = b } : Alert with { A = b }, 7, 0); }
        var m = new Vector2(x - 14, Y(level)); Fill(new[] { m, m + new Vector2(-11, -6), m + new Vector2(-11, 6) }, c); Text(m + new Vector2(-18, 7), $"{level:0}", Hud.Mono, 21, c, HorizontalAlignment.Right, false); Glyph("Fuel", new Vector2(x, y0 - 22), 22, c, 1.7f);
    }

    void Fleet()
    {
        float x = W - 60, y = 72;
        void Ship(string who, float at, string gives, double days, Func<Act> send)
        {
            var o = new Vector2(at, y); var run = R.Run(who); string id = who; bool calls = run?.Event is { Length: > 0 }, hot = Spot(id, o, 30, () => { if (calls) { _who = who; Open(Card.Fleet); return; } if (run != null) return; var a = D.Do(_ => send()); if (!a.Ok) Say(a.Why); else Sfx.I.Play("ui_move", -8, 1, "Ui"); }, run == null ? 0.5f : 0); float f = Ease(id, hot ? 1 : 0, 12); var c = calls ? Alert : run != null ? Amber : Mix(Dim, Pale, 0.35f + 0.65f * f);
            Ring(o, 24, c with { A = run != null ? 0.35f : 0.75f }, 1.4f); if (run != null) Arc(o, 24, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)Math.Clamp((R.Today - run.From) / Math.Max(1, run.Due - run.From), 0, 1), c, 3); if (calls) { float t = Now * 0.8f % 1; Ring(o, 24 + t * 16, Alert with { A = 1 - t }, 2); }
            float hold = HoldShare(id); if (hold > 0) Arc(o, 31, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Pale, 4); Glyph(who == "harvester" ? "Harvester" : "Forge", o, 25, c, 1.7f);
            if (f > 0.05f) { var a = Alpha; Alpha = a * f; if (hot && run == null) _ghost = 1.5; Text(new Vector2(x, y + 56), who == "harvester" ? "Harvester" : "Forge", Hud.SansBold, 22, Pale, HorizontalAlignment.Right); Text(new Vector2(x, y + 80), run == null ? $"{gives}, {days:0} d" : calls ? "calling" : $"back in {Days(run.Due - R.Today)}", Hud.Sans, 18, calls ? Alert : Amber, HorizontalAlignment.Right); Alpha = a; }
        }
        Ship("harvester", x - 24, "brings fuel", R.HarvestTime, R.SendHarvester); Ship("forge", x - 88, "brings metal", R.C.ForgeDays, R.SendForge);
        var mt = new Vector2(x - 150, y); Glyph("Metal", mt, 24, Pale with { A = 0.85f }, 1.6f); Text(mt + new Vector2(-18, 7), $"{R.Materials:0}", Hud.Mono, 20, Pale, HorizontalAlignment.Right, false);
        // the hangar: one mark for each craft
        float cx = x - 226; int shown = 0;
        foreach (var c in S.Craft.AsEnumerable().Reverse())
        {
            if (c.Status == CraftStatus.Lost && ++shown > 3) continue; var o = new Vector2(cx, y); cx -= 38; int cid = c.Id; string id = "craft" + c.Id; bool ready = c.Status == CraftStatus.Ready, hurt = c.Status == CraftStatus.Damaged; float f = 0;
            bool hot = Spot(id, o, 18, () => { if (hurt) { var a = D.Do(r => r.Repair(cid)); if (!a.Ok) Say(a.Why); } else if (ready) { _craft = cid; } }, hurt ? 0.5f : 0); f = Ease(id, hot ? 1 : 0, 12);
            var k = hurt ? Alert : ready ? Mix(Amber, Pale, f) : Pale with { A = c.Status == CraftStatus.Lost ? 0.25f : 0.42f }; Glyph(c.Fit.ToString(), o, 23, k, ready || hurt ? 1.8f : 1.3f); if (c.Status == CraftStatus.Lost) Glyph("Lost", o, 24, Alert with { A = 0.6f }, 1.4f);
            if (c.Status is CraftStatus.Repairing or CraftStatus.Building or CraftStatus.Turnaround) Arc(o, 18, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)Math.Clamp((R.Today - c.From) / Math.Max(1, c.Until - c.From), 0, 1), Amber with { A = 0.8f }, 1.8f); float hold = HoldShare(id); if (hold > 0) Arc(o, 22, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Pale, 3.5f);
            if (hot) { Text(new Vector2(x, y + 56), R.Data.Fits[c.Fit].Name, Hud.SansBold, 22, Pale, HorizontalAlignment.Right); Text(new Vector2(x, y + 80), c.Status switch { CraftStatus.Ready => "ready", CraftStatus.Damaged => $"mend her: {R.C.RepairMaterials:0} metal, {R.C.RepairDays:0} d", CraftStatus.Out => "on the ground", CraftStatus.Lost => "lost", CraftStatus.Repairing => $"mended in {Days(c.Until - R.Today)}", CraftStatus.Building => $"fitted in {Days(c.Until - R.Today)}", _ => $"ready in {Days(c.Until - R.Today)}" }, Hud.Sans, 18, hurt ? Alert : Amber, HorizontalAlignment.Right); }
        }
        if (S.Craft.Count(c => c.Status != CraftStatus.Lost) < R.C.MaxCraft)
        {
            var o = new Vector2(cx, y); bool hot = Spot("fit", o, 18, () => { var a = D.Do(r => r.Build(_fit)); if (!a.Ok) Say(a.Why); }, 0.6f); float f = Ease("fit", hot ? 1 : 0, 12); Glyph("More", o, 14, Mix(Dim, Pale, f), 1.6f); float hold = HoldShare("fit"); if (hold > 0) Arc(o, 17, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * hold, Pale, 3.5f);
            if (hot) { if (Input.IsActionJustPressed("alt")) _fit = (CraftFit)(((int)_fit + 1) % 4); Text(new Vector2(x, y + 56), "Fit another: " + R.Data.Fits[_fit].Name, Hud.SansBold, 22, Pale, HorizontalAlignment.Right); Text(new Vector2(x, y + 80), $"{R.C.BuildMaterials:0} metal, {R.C.BuildDays:0} d", Hud.Sans, 18, Amber, HorizontalAlignment.Right); KeyCap(new Vector2(x - 12, y + 104), Cap("alt"), Amber); }
        }
    }
    CraftFit _fit;

    void Teams()
    {
        float x = W - 172, y = H * 0.5f - 1.5f * 88; int i = 0;
        foreach (var t in S.Teams)
        {
            var o = new Vector2(x, y + 88 * i++); bool calls = t.Phase is TeamPhase.Calling or TeamPhase.Deciding; int id = t.Id; string key = "team" + id; bool hot = Spot(key, o, 40, () => { if (R.Team(id) is { } q) { if (q.Phase is TeamPhase.Calling or TeamPhase.Deciding) Hear(q); else if (q.World == S.World) Pick(q.Site); } }); float f = Ease(key, hot ? 1 : 0, 12); var fit = R.CraftOf(t.Craft)!.Fit; var c = calls ? Alert : Amber;
            Ring(o, 24, c with { A = 0.35f }, 1.3f); float k = t.Due > 1e9 ? 1 : (float)Math.Clamp((R.Today - t.From) / Math.Max(0.1, t.Due - t.From), 0, 1); if (!calls) Arc(o, 24, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * k, c, 3); else { float p = Now * 0.8f % 1; Ring(o, 24, Alert, 2.4f); Ring(o, 24 + p * 14, Alert with { A = 1 - p }, 2); }
            Glyph(fit.ToString(), o, 24, t.Hurt ? Alert : Mix(c, Pale, f), 1.8f); if (t.Hurt) Glyph("Cross", o + new Vector2(19, 19), 11, Alert, 2);
            if (hot || calls) { Text(o + new Vector2(-38, 0), R.SiteName(t.Site), Hud.SansBold, 21, calls ? Alert : Pale, HorizontalAlignment.Right); Text(o + new Vector2(-38, 22), calls ? "calling" : t.Phase switch { TeamPhase.Descending => "going down", TeamPhase.Working => $"calls in {Days(t.Due - R.Today)}", TeamPhase.Holding => $"waiting, {Days(t.Due - R.Today)}", _ => $"aboard in {Days(t.Due - R.Today)}" }, Hud.Sans, 17, calls ? Alert : Amber, HorizontalAlignment.Right); }
            else Cases(t, o + new Vector2(-46, 0), 15, true);
        }
        if (S.Samples.Count > 0 && _card == Card.None) { var o = new Vector2(x, y + 88 * Math.Max(4, i) + 6); Glyph("Cradle", o, 26, Amber, 1.8f); Text(o + new Vector2(-24, 7), $"{S.Samples.Count} for the lab", Hud.Sans, 19, Amber, HorizontalAlignment.Right); }
    }

    void Cases(TeamState t, Vector2 at, float size, bool left)
    {
        int n = R.Data.Fits[R.CraftOf(t.Craft)!.Fit].Cases; for (int i = 0; i < Math.Max(n, t.Finds.Count); i++) { var o = at + new Vector2((left ? -1 : 1) * i * size * 1.75f, 0); if (i < t.Finds.Count) Glyph(t.Finds[i].Form.ToString(), o, size, Amber, 1.6f); else Ring(o, size * 0.24f, Pale with { A = 0.45f }, 1.2f); }
    }

    void Ribbon()
    {
        float x0 = 60, x1 = W - 60, y = H - 34; double start = S.ArrivalDay, end = start + S.WindowDays; float X(double day) => Mathf.Lerp(x0, x1, (float)Math.Clamp((day - start) / S.WindowDays, 0, 1)); float now = X(R.Today), early = X(end - S.WindowDays * R.C.WarnAt[0]), late = X(end - S.WindowDays * R.C.WarnAt[1]);
        Line(new Vector2(x0, y), new Vector2(now, y), Pale with { A = 0.22f }, 1.2f); Line(new Vector2(now, y), new Vector2(early, y), Amber with { A = 0.9f }, 1.6f); Line(new Vector2(Mathf.Max(now, early), y), new Vector2(x1, y), Mix(Amber, Alert, 0.6f), 2.2f);
        for (double d = 0; d <= S.WindowDays; d += 15) { bool big = (int)d % 90 == 0; float x = X(start + d); Line(new Vector2(x, y), new Vector2(x, y + (big ? 12 : 6)), (x < now ? Pale : Amber) with { A = x < now ? 0.2f : big ? 0.8f : 0.4f }, 1.1f, 0.25f); }
        for (float x = Mathf.Max(now, late); x < x1; x += 7) Line(new Vector2(x, y + 12), new Vector2(x + 5, y + 2), Alert, 1.6f, 0.2f);
        Line(new Vector2(early, y - 9), new Vector2(early, y + 12), Amber, 1.6f); if (_card is Card.None or Card.Site) foreach (var (day, what, id) in R.Ahead()) { float x = X(day); if (x < now + 5 || what is "craft") continue; string g = what switch { "team" or "home" => R.CraftOf(R.Team(id)?.Craft ?? 0)?.Fit.ToString() ?? "Ship", "harvester" => "Harvester", "forge" => "Forge", "scan" => S.Scanning?.ToString() ?? "Radio", _ => "Ship" }; Line(new Vector2(x, y - 3), new Vector2(x, y - 12), what == "home" ? Pale : Amber, 1.4f); Glyph(g, new Vector2(x, y - 24), 16, what == "home" ? Pale : Amber, 1.5f); }
        // now
        var m = new Vector2(now, y); Fill(new[] { m + new Vector2(0, -2), m + new Vector2(-7, -14), m + new Vector2(7, -14) }, Pale); bool quiet = !R.Waiting.Any() && _card is Card.None or Card.Site && !R.Waiting.Any() && !D.Jumping && !S.Finished;
        if (quiet) { var o = new Vector2(Mathf.Clamp(now, x0 + 14, x1 - 160), y - 40); bool hot = Spot("run", o, 26, RunOn); float f = Ease("run", hot ? 1 : 0, 12); Glyph("Run", o, 17 + 3 * f, Mix(Amber, Pale, f), 2); if (hot) Text(o + new Vector2(20, 6), "run on", Hud.Sans, 19, Pale); else if (!Pad) Text(o + new Vector2(17, 5), Cap("alt"), Hud.SansBold, 15, Dim, counts: false); }
        // the gate at the far end, and going home
        var gate = new Vector2(x1 - 6, y - 44); bool g2 = _card is Card.None or Card.Site && Spot("leave", gate, 28, () => { if (S.Leaving) D.Do(r => r.Stay()); else { D.Do(r => r.Leave()); D.Line("leave"); } }, 1.1f); float gf = Ease("leave", g2 ? 1 : 0, 12), open = (float)R.WindowShare; var gc = S.WarnedEarly ? Alert : Amber;
        Ring(gate, 17, gc with { A = 0.5f }, 1.6f); Arc(gate, 17, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * open, gc, 3); Ring(gate, 6 + 3 * open, gc with { A = 0.8f }, 1.3f); float gh = HoldShare("leave"); if (gh > 0) Arc(gate, 25, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * gh, Pale, 4.5f);
        Text(gate + new Vector2(-30, 8), Days(R.DaysLeft), Hud.Mono, 24, gc, HorizontalAlignment.Right, false); if (gf > 0.05f || S.Leaving) { var a = Alpha; Alpha = a * (S.Leaving ? 1 : gf); Text(gate + new Vector2(16, -30), S.Leaving ? "going home, hold to stay" : "go home", Hud.Sans, 20, Pale, HorizontalAlignment.Right); Alpha = a; }
    }

    // ================================================================ cards
    /// <summary>A small dark sheet beside the site, joined to it by a line. Returns its top left corner.</summary>
    Vector2 Sheet(float w, float h, Color edge, Vector2? to = null)
    {
        var anchor = to ?? (R.Site(_site) is { } s ? _st.OnScreen(s.Lat, s.Lon) : null) ?? new Vector2(W * 0.5f, H * 0.42f); bool right = anchor.X < W * 0.52f; float gap = 92; float x = right ? anchor.X + gap : anchor.X - gap - w, y = Mathf.Clamp(anchor.Y - h * 0.42f, 214, Mathf.Max(214, H - 196 - h)); x = Mathf.Clamp(x, 190, W - 240 - w);
        float k = Ease("card" + _card + _site + _team + _who, 1, 10, 0); Alpha = k; float g = h * Mathf.Lerp(0.86f, 1, k); y += (h - g) * 0.5f; var r = new Rect2(x, y, w, g);
        // corners cut, one lit edge
        const float cut = 16; var p = new[] { new Vector2(x + cut, y), new Vector2(x + w, y), new Vector2(x + w, y + g - cut), new Vector2(x + w - cut, y + g), new Vector2(x, y + g), new Vector2(x, y + cut) }; Fill(p, Ink with { A = 0.80f }); Path(p.Append(p[0]).ToArray(), edge with { A = 0.30f }, 1.2f, 0); Line(new Vector2(x, y + cut), new Vector2(x + cut, y), edge, 2, 0); Line(new Vector2(x + cut, y), new Vector2(x + w * 0.4f, y), edge, 2, 0);
        if (to == null) { var j = new Vector2(right ? x : x + w, Mathf.Clamp(anchor.Y, y + 30, y + g - 30)); var dir = (j - anchor).Normalized(); var a = anchor + dir * 44; var knee = new Vector2(j.X + (right ? -22 : 22), j.Y); Path(new[] { a, knee, j }, edge with { A = 0.9f }, 1.5f); Dot(a, 2.6f, edge); Line(new Vector2(j.X, y + cut), new Vector2(j.X, y + g - (right ? 0 : cut)), edge with { A = 0.85f }, 1.6f, 0); }
        return new Vector2(x, y);
    }

    /// <summary>A round scale. The solid part is what is known to be there, the hatched part is what might be.</summary>
    void Dial(Vector2 o, float r, double lo, double hi, double top, Color c, string label, string num)
    {
        float a0 = Mathf.Pi * 0.75f, sw = Mathf.Pi * 1.5f; float At(double v) => a0 + sw * (float)Math.Clamp(v / top, 0, 1); float l = At(Ease(label + "l", (float)lo, 8, 0)), h = At(Ease(label + "h", (float)hi, 8, 0));
        Arc(o, r, a0, a0 + sw, Pale with { A = 0.28f }, 1.3f); Ticks(o, r + 3, a0, a0 + sw, 12, 4, Pale with { A = 0.4f }, 1.1f); Arc(o, r - 5, a0, l, c, 6, 0.4f); for (float a = l + 0.05f; a < h; a += 0.105f) { var d = Vector2.FromAngle(a); Line(o + d * (r - 9), o + Vector2.FromAngle(a + 0.05f) * (r - 1), c with { A = 0.9f }, 2, 0.25f); }
        Text(o + new Vector2(0, 8), num, Hud.Mono, num.Length > 4 ? 20 : 26, Pale, HorizontalAlignment.Center, false); Text(o + new Vector2(0, r * 0.95f), label, Hud.Sans, 18, c, HorizontalAlignment.Center);
    }

    float Reasons(Vector2 at, float w, IEnumerable<Why> list, int most)
    {
        float y = at.Y; foreach (var r in list.Take(most))
        {
            bool gap = r.Missing != null; var c = gap ? Pale with { A = 0.8f } : Heat(r.Hi * 2.2); Glyph(r.Hazard?.ToString() ?? r.Missing?.ToString() ?? (r.Hi < 0 ? "Tick" : "Cross"), new Vector2(at.X + 9, y + 10), 19, c, 1.6f); Text(new Vector2(at.X + 27, y + 17), r.Text, Hud.Sans, 19, gap ? Pale with { A = 0.85f } : Pale);
            if (Math.Abs(r.Hi) > 0.004) Text(new Vector2(at.X + w, y + 17), gap ? r.Lo < 0.005 ? $"0–{r.Hi * 100:0}" : $"{r.Lo * 100:0}–{r.Hi * 100:0}" : $"{r.Hi * 100:+0;−0}", Hud.Mono, 17, c, HorizontalAlignment.Right, false); y += 28;
        }
        return y - at.Y;
    }

    void SiteCard()
    {
        if (R.Site(_site) is not { } s) return; const float w = 436; var team = R.TeamAt(s.Id); var ready = R.Ready.ToList(); if (ready.Count > 0 && ready.All(c => c.Id != _craft)) _craft = Best(s); var craft = R.CraftOf(_craft); bool can = team == null && craft is { Status: CraftStatus.Ready } && s.Finds.Count > 0;
        float h = can ? 528 : 218; var o = Sheet(w, h, Amber); float x = o.X + 26, y = o.Y + 42, rw = w - 52;
        Text(new Vector2(x, y), R.SiteName(s.Id), Hud.SansBold, 29, Pale); Text(new Vector2(x + rw, y), $"{Math.Abs(s.Lat):0}°{(s.Lat < 0 ? "S" : "N")} {Math.Abs(s.Lon):0}°{(s.Lon < 0 ? "W" : "E")}", Hud.Mono, 16, Dim, HorizontalAlignment.Right, false);
        // what each pass has said about it
        y += 34; var signs = new (Scan scan, string word, Action<Vector2, bool>)[] {
            (Scan.Atmosphere, "life", (p, k) => { int n = R.LifeSign(s) ?? 0; for (int i = 0; i < 3; i++) if (i < n) Dot(p + new Vector2(i * 11 - 11, 0), 3.2f, Amber); else Ring(p + new Vector2(i * 11 - 11, 0), 2.6f, Pale with { A = 0.35f }, 1); }),
            (Scan.Heat, "finds", (p, k) => Text(p + new Vector2(0, 7), $"{R.Amount(s)}", Hud.Mono, 21, Amber, HorizontalAlignment.Center, false)),
            (Scan.Radio, "deep", (p, k) => Text(p + new Vector2(0, 7), $"{R.DeepCount(s)}", Hud.Mono, 21, Amber, HorizontalAlignment.Center, false)),
            (Scan.Night, "glow", (p, k) => { var g = R.Glow(s); if (g == "") Line(p - new Vector2(7, 0), p + new Vector2(7, 0), Amber, 2); else Glyph(R.Data.Kind(g!)!.Form.ToString(), p, 23, Amber, 1.7f); }) };
        for (int i = 0; i < 4; i++) { var p = new Vector2(x + rw * (i + 0.5f) / 4, y + 8); var sight = R.SightOf(s, signs[i].scan); if (sight == Sight.Clear) signs[i].Item3(p, true); else if (sight == Sight.Blurred) for (int k = 0; k < 3; k++) Dot(p + new Vector2(k * 9 - 9, 0), 1.9f, Pale with { A = 0.7f }); else Text(p + new Vector2(0, 7), "?", Hud.Mono, 21, Pale with { A = 0.75f }, HorizontalAlignment.Center, false); Text(p + new Vector2(0, 31), signs[i].word, Hud.Sans, 17, Dim, HorizontalAlignment.Center); if (i > 0) Line(new Vector2(x + rw * i / 4, y - 8), new Vector2(x + rw * i / 4, y + 34), Pale with { A = 0.14f }, 1, 0); }
        y += 62; Line(new Vector2(x, y), new Vector2(x + rw, y), Amber with { A = 0.3f }, 1, 0); y += 16;
        if (!can) { Para(new Vector2(x, y), team != null ? "A team is already here." : s.Finds.Count == 0 ? "They have been over all of it." : S.Craft.All(c => c.Status == CraftStatus.Lost) ? "There are no craft left to send." : "No craft is ready.", Hud.Sans, 21, rw, Pale); return; }
        var fit = R.Data.Fits[craft!.Fit]; var odds = R.LookBefore(s, craft.Fit); double mid = (odds.Lo + odds.Hi) / 2;
        Dial(new Vector2(x + 56, y + 58), 52, odds.Lo, odds.Hi, 0.6, Heat(mid), "risk", Pct(odds.Lo, odds.Hi)); Reasons(new Vector2(x + 126, y + 4), rw - 126, odds.Risks, 4); y += 128;
        Curve(new Rect2(x, y, rw, 44), s, craft.Fit); y += 82;
        for (int i = 0; i < ready.Count; i++) { var c = ready[i]; int id = c.Id; var p = new Vector2(x + 20 + i * 46, y + 14); bool on = c.Id == _craft, hot = Spot("use" + i, p, 21, () => _craft = id); float f = Ease("use" + i, on ? 1 : hot ? 0.6f : 0, 14); Ring(p, 20, Mix(Dim, Amber, f) with { A = 0.35f + 0.65f * f }, on ? 2.2f : 1.2f, 0.3f); Glyph(c.Fit.ToString(), p, 22, Mix(Dim, on ? Amber : Pale, 0.35f + 0.65f * f), 1.7f); }
        y += 50; Text(new Vector2(x, y + 12), fit.Name, Hud.SansBold, 21, Pale); Text(new Vector2(x, y + 35), fit.Note, Hud.Sans, 18, Dim with { A = 1 }); y += 52;
        // press and hold to land
        var b = new Rect2(x, y, rw, 40); bool land = SpotBox("land", b, Land, 0.55f); float lf = Ease("land", land ? 1 : 0, 12); _ghost = fit.Fuel; bool pay = R.CanAfford(fit.Fuel); var lc = pay ? Amber : Alert; DrawRect(b, (lc with { A = 0.10f + 0.12f * lf }) with { A = (0.10f + 0.12f * lf) * Alpha }, true); DrawRect(new Rect2(b.Position, new Vector2(b.Size.X * HoldShare("land"), b.Size.Y)), lc with { A = 0.55f * Alpha }, true); DrawRect(b, lc with { A = (0.5f + 0.5f * lf) * Alpha }, false, 1.5f, true);
        Text(b.Position + new Vector2(16, 27), "Land here", Hud.SansBold, 22, Pale); Text(b.Position + new Vector2(rw - 76, 27), $"{R.C.Descend + R.RoundDays(craft.Fit):0} d", Hud.Mono, 18, Pale, HorizontalAlignment.Right, false); Glyph("Fuel", b.Position + new Vector2(rw - 58, 20), 16, lc, 1.5f); Text(b.Position + new Vector2(rw - 14, 27), $"{fit.Fuel:0.0}", Hud.Mono, 18, lc, HorizontalAlignment.Right, false); if (_msgT > 0) Text(new Vector2(x, o.Y + h + 26), _msg, Hud.Sans, 20, Alert);
    }

    /// <summary>The risk of landing now, or later: storms and tides come and go.</summary>
    void Curve(Rect2 r, SiteState s, CraftFit fit)
    {
        const int n = 44; const double span = 170; var lo = new Vector2[n]; var hi = new Vector2[n]; double best = 9; int bi = 0; var l = new double[n]; var u = new double[n]; double top = 0.2;
        for (int i = 0; i < n; i++) { var o = R.Look(s, fit, R.Today + R.C.Descend + R.RoundDays(fit) / 2 + span * i / (n - 1)); l[i] = o.Lo; u[i] = o.Hi; top = Math.Max(top, o.Hi * 1.05); if (o.Lo + o.Hi < best - 0.002) { best = o.Lo + o.Hi; bi = i; } }
        for (int i = 0; i < n; i++) { float x = r.Position.X + r.Size.X * i / (n - 1); lo[i] = new Vector2(x, r.End.Y - r.Size.Y * (float)(l[i] / top)); hi[i] = new Vector2(x, r.End.Y - r.Size.Y * (float)(u[i] / top)); }
        for (int i = 0; i < n; i += 2) if (lo[i].Y - hi[i].Y > 2) Line(lo[i], hi[i], Pale with { A = 0.22f }, 1.6f, 0); Line(new Vector2(r.Position.X, r.End.Y), r.End, Pale with { A = 0.25f }, 1, 0); Path(lo, Heat(l[0]), 2.2f, 0.3f); Dot(lo[0], 3.4f, Pale); Text(new Vector2(r.Position.X, r.End.Y + 17), "now", Hud.Sans, 15, Dim);
        if (bi > 3 && bi < n - 2 && l[0] + u[0] - best > 0.02) { var p = lo[bi]; Line(p + new Vector2(0, 5), new Vector2(p.X, r.End.Y + 5), Pale with { A = 0.6f }, 1.2f, 0); Ring(p, 4, Pale, 1.4f); Text(new Vector2(Mathf.Clamp(p.X, r.Position.X + 60, r.End.X - 30), r.End.Y + 19), $"{span * bi / (n - 1):0} d", Hud.Mono, 15, Pale, HorizontalAlignment.Center, false); }
    }

    void CallCard()
    {
        if (R.Team(_team) is not { } t || R.Site(t.Site) is not { } s) return; var fit = R.CraftOf(t.Craft)!.Fit; var odds = R.LookNow(t); const float w = 590; float rw = w - 56; string sees = s.Finds.Count > 0 ? s.Finds[0].Glimpse : ""; var news = t.News; float nh = Tall(news, Hud.Sans, 23, rw), sh = sees == "" ? 0 : Tall(sees, Hud.Sans, 21, rw - 34) + 14; int why = Math.Min(3, odds.Risks.Count);
        float h = 66 + nh + 16 + sh + 40 + 138 + Mathf.Max(0, why - 2) * 14 + 112; var edge = t.Hurt || t.BadNews ? Alert : Amber; var o = Sheet(w, h, edge); float x = o.X + 28, y = o.Y + 43;
        Text(new Vector2(x, y), R.SiteName(s.Id), Hud.SansBold, 29, Pale); var fg = new Vector2(x + rw - 14, y - 9); Glyph(fit.ToString(), fg, 25, t.Hurt ? Alert : Amber, 1.8f); float stay = (float)Math.Clamp((t.MustLift - R.Today) / Math.Max(1, t.MustLift - t.Landed), 0, 1); Ring(fg, 21, Pale with { A = 0.2f }, 1.2f); Arc(fg, 21, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * stay, stay < 0.25f ? Alert : Amber with { A = 0.9f }, 2.4f);
        y += 20; y += Para(new Vector2(x, y), news, Hud.Sans, 23, rw, t.BadNews ? Mix(Pale, Alert, 0.45f) : Pale, false) + 16;
        if (sees != "") { Glyph("Night", new Vector2(x + 9, y + 14), 0.01f, Amber); DrawEye(new Vector2(x + 10, y + 15), 11, Amber); Para(new Vector2(x + 34, y), sees, Hud.Sans, 21, rw - 34, Amber, false); y += sh; }
        Cases(t, new Vector2(x + 14, y + 12), 21, false); y += 40;
        // the two halves of the bargain
        Dial(new Vector2(x + 54, y + 58), 50, odds.FindLo, odds.FindHi, 1, Amber, "find", Pct(odds.FindLo, odds.FindHi)); Dial(new Vector2(x + 180, y + 58), 50, odds.Lo, odds.Hi, 0.6, Heat((odds.Lo + odds.Hi) / 2), "risk", Pct(odds.Lo, odds.Hi)); Reasons(new Vector2(x + 256, y + 8), rw - 256, odds.Risks, 3); Text(new Vector2(x + 256, y + 8 + why * 28 + 22), odds.FindWhy, Hud.Sans, 18, Amber with { A = 0.85f }); y += 138 + Mathf.Max(0, why - 2) * 14;
        bool deeper = odds.FindHi > 0 && !S.Leaving; float bx = rw / 3;
        Button("push", new Vector2(x + bx * 0.5f, y + 24), "Push", "Push on", $"{R.RoundDays(fit):0} d", deeper ? Amber : Dim with { A = 0.6f }, 1, () => Order(Core.Survey.Order.Push)); Button("hold", new Vector2(x + bx * 1.5f, y + 24), "Hold", "Hold", $"{R.C.Hold:0} d, watch", Amber, 2, () => Order(Core.Survey.Order.Hold)); Button("lift", new Vector2(x + bx * 2.5f, y + 24), "Lift", "Lift off", odds.LiftHi < 0.005 ? "clear" : $"risk {Pct(odds.LiftLo, odds.LiftHi)}", Heat((odds.LiftLo + odds.LiftHi) / 2 + 0.02), 3, () => Order(Core.Survey.Order.PullOut));
        if (Focus == "lift" && odds.LiftHi > 0.005) Text(new Vector2(x + rw, o.Y + h + 26), odds.LiftWhy, Hud.Sans, 19, Pale, HorizontalAlignment.Right); else if (Focus == "hold") Text(new Vector2(x + rw * 0.5f, o.Y + h + 26), "no risk, and they may see what the scans missed", Hud.Sans, 19, Pale, HorizontalAlignment.Center); else if (_msgT > 0) Text(new Vector2(x, o.Y + h + 26), _msg, Hud.Sans, 20, Alert);
    }
    void DrawEye(Vector2 o, float r, Color c) { var up = new Vector2[13]; var dn = new Vector2[13]; for (int i = 0; i < 13; i++) { float k = i / 12f; float x = Mathf.Lerp(-r, r, k), y = Mathf.Sin(k * Mathf.Pi) * r * 0.62f; up[i] = o + new Vector2(x, -y); dn[i] = o + new Vector2(x, y); } Path(up, c, 1.6f); Path(dn, c, 1.6f); Dot(o, r * 0.3f, c, 0); }

    void Button(string id, Vector2 o, string glyph, string label, string sub, Color c, int digit, Action act)
    {
        bool hot = Spot(id, o + new Vector2(0, 14), 62, act); float f = Ease(id, hot ? 1 : 0, 13); if (f > 0.01f) Bloom(o, 46, c, 0.22f * f); Ring(o, 27 + 2 * f, c with { A = 0.5f + 0.5f * f }, 1.6f + f, 0.4f); if (f > 0.4f) Arc(o, 33, Mathf.Pi * 1.25f, Mathf.Pi * 1.75f, c with { A = f }, 2); Glyph(glyph, o, 25, Mix(c, Pale, f), 2.1f);
        Text(o + new Vector2(0, 53), label, Hud.SansBold, 21, Mix(Pale, Colors.White, f), HorizontalAlignment.Center); Text(o + new Vector2(0, 74), sub, Hud.Sans, 17, c, HorizontalAlignment.Center); if (!Pad) Text(o + new Vector2(-34, -18), digit.ToString(), Hud.Mono, 15, Dim, HorizontalAlignment.Center, false);
    }

    void EventCard()
    {
        EventDef? e; TeamState? t = null; string title; Vector2? to = null; if (_card == Card.Fleet) { if (R.Run(_who) is not { } run) return; e = R.Data.Event(run.Event); title = _who == "harvester" ? "Harvester" : "Forge"; to = new Vector2(W * 0.5f - 420, H * 0.4f); } else { t = R.Team(_team); if (t == null) return; e = R.Data.Event(t.Event); title = R.SiteName(t.Site); }
        if (e == null) return; const float w = 560; float rw = w - 60, th = Tall(e.Text, Hud.Sans, 25, rw), h = 70 + th + 26 + e.Choices.Count * 66 + 14; var o = Sheet(w, h, Amber, to); float x = o.X + 30, y = o.Y + 45;
        Text(new Vector2(x, y), title, Hud.SansBold, 25, Amber); if (t != null) Glyph(R.CraftOf(t.Craft)!.Fit.ToString(), new Vector2(x + rw - 12, y - 8), 23, t.Hurt ? Alert : Amber, 1.8f); y += 20; y += Para(new Vector2(x, y), e.Text, Hud.Sans, 25, rw, Pale, false) + 26;
        for (int i = 0; i < e.Choices.Count; i++)
        {
            var c = e.Choices[i]; int n = i; var b = new Rect2(x - 12, y, rw + 24, 58); string id = "choice" + i; bool hot = SpotBox(id, b, () => Choose(n)); float f = Ease(id, hot ? 1 : 0, 13); double risk = R.ChoiceRisk(c, t); bool helped = R.Helped(c, t); var rc = risk < 0.005 ? Pale with { A = 0.7f } : Heat(risk * 0.8);
            DrawRect(b, Amber with { A = (0.05f + 0.13f * f) * Alpha }, true); Line(b.Position, b.Position + new Vector2(0, b.Size.Y), Amber with { A = 0.4f + 0.6f * f }, 2 + 2 * f, 0); if (!Pad) Text(b.Position + new Vector2(20, 26), (i + 1).ToString(), Hud.Mono, 17, Dim, HorizontalAlignment.Center, false);
            Text(b.Position + new Vector2(38, 26), c.Label, Hud.SansBold, 23, Mix(Pale, Colors.White, f)); var nc = c.Helps == "" ? Dim : helped ? Amber : Pale with { A = 0.6f }; float nx = 38; if (c.Helps != "") { Glyph(helped ? "Tick" : "Cross", b.Position + new Vector2(44, 41), 11, nc, 1.8f); nx = 56; } Text(b.Position + new Vector2(nx, 47), c.Helps == "" || helped ? c.Note : c.Note.Contains("helps") ? c.Note.Replace("helps", "would help") : c.Note + ", and you have none", Hud.Sans, 18, nc);
            // risk as a short bar with its number
            float bx = b.End.X - 118; Line(new Vector2(bx, y + 20), new Vector2(bx + 56, y + 20), Pale with { A = 0.25f }, 3, 0); if (risk > 0.005) Line(new Vector2(bx, y + 20), new Vector2(bx + 56 * (float)Math.Min(1, risk / 0.6), y + 20), rc, 5, 0); Text(new Vector2(b.End.X - 12, y + 26), risk < 0.005 ? "safe" : $"{risk * 100:0}%", risk < 0.005 ? Hud.Sans : Hud.Mono, 18, rc, HorizontalAlignment.Right); if (risk >= 0.005) Text(new Vector2(b.End.X - 12, y + 47), t is { Hurt: true } ? "could lose her" : t == null ? "could limp home" : "risk", Hud.Sans, 16, rc, HorizontalAlignment.Right); y += 66;
        }
    }

    void LostCard()
    {
        if (_loss is not { } l) { Shut(); return; } _site = l.Site; var d = R.Data.Hazards[l.Cause]; const float w = 480; float rw = w - 60, th = Tall(l.Text, Hud.Sans, 23, rw); string why = l.Choice != "" ? $"You chose “{l.Choice.ToLowerInvariant()}”." : l.Skipped is { } sk ? $"{char.ToUpper(d.Name[0])}{d.Name[1..]}. {char.ToUpper(R.Data.Scans[sk].Never[0])}{R.Data.Scans[sk].Never[1..]}." : $"{char.ToUpper(d.Name[0])}{d.Name[1..]}. It was on the card.";
        float h = 76 + th + 30 + 70 + 64; var o = Sheet(w, h, Alert); float x = o.X + 30, y = o.Y + 46; Text(new Vector2(x, y), "Craft lost", Hud.SansBold, 29, Alert); Glyph("Lost", new Vector2(x + rw - 12, y - 9), 20, Alert, 2.4f); y += 22; y += Para(new Vector2(x, y), l.Text, Hud.Sans, 23, rw, Pale, false) + 18;
        Line(new Vector2(x, y), new Vector2(x + rw, y), Alert with { A = 0.35f }, 1, 0); y += 14; Glyph(l.Cause.ToString(), new Vector2(x + 13, y + 17), 26, Alert, 1.9f); Text(new Vector2(x + 38, y + 16), why, Hud.Sans, 20, Pale); Text(new Vector2(x + 38, y + 40), "you were shown " + Pct(l.RiskLo, l.RiskHi), Hud.Sans, 18, Dim with { A = 1 }); y += 62;
        var b = new Rect2(x, y, rw, 42); bool hot = SpotBox("goon", b, () => { _loss = null; Shut(); }); float f = Ease("goon", hot ? 1 : 0, 12); DrawRect(b, Alert with { A = (0.08f + 0.14f * f) * Alpha }, true); DrawRect(b, Alert with { A = (0.45f + 0.5f * f) * Alpha }, false, 1.4f, true); Text(b.GetCenter() + new Vector2(0, 7), "Carry on", Hud.SansBold, 21, Pale, HorizontalAlignment.Center);
    }
}
