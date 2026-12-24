using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The survey, played by hand on the round table in the lab. A ring is swung over the globe to look, a craft is picked up and set down to land,
/// and whoever calls from below is answered here. The table shows the state of the survey from anywhere in the room; taking hold of it (E) brings the eyes over it.
/// The words and the things to press are drawn by <see cref="TableSheet"/>; the rules are <see cref="SurveyRules"/>.
/// </summary>
public partial class SurveyTable : Station
{
    public static SurveyTable? I { get; private set; }
    public LabWindows Hall { get; private set; } = null!;
    public LabTable T => Hall.Table; public LabGlobe G => T.Globe;
    public TableSheet Sheet { get; private set; } = null!;
    public LabStation? Bench;
    /// <summary>What the table sounds like.</summary>
    public TableVoice Voice { get; private set; } = null!;
    /// <summary>The place itself, when the scout or a crew's crawler is over it.</summary>
    public TableGround Relief { get; private set; } = null!;
    CanvasLayer _layer = null!; static SurveyDirector? D => SurveyDirector.I; SurveyRules R => D!.R; static bool On => D is { Begun: true };
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; if (ArkScene.I is { } ship) ship.Lean = 0; }

    // ---- what is in his hands
    /// <summary>The lens he has taken, 0 to 3, or -1.</summary>
    public int Lens { get; private set; } = -1;
    /// <summary>The craft he is holding, by id, or 0.</summary>
    public int Held { get; private set; }
    public enum Card { None, Site, Set, Call, Event, World, Home, Fleet, Down }
    /// <summary>What is written beside the globe.</summary>
    public Card Showing { get; private set; }
    /// <summary>The place that is chosen, by id, or 0.</summary>
    public int Site { get; private set; }
    public int World { get; private set; }
    /// <summary>What came back from the last trip, to be read once.</summary>
    public (string title, string text, List<(string glyph, string words)> rows)? Report { get; private set; }

    // ------------------------------------------------ setting up
    readonly List<WorldBead> _beads = new(); readonly List<LightRun> _runs = new(); MeshInstance3D _hoop = null!; ShaderMaterial _hoopM = null!; Spark _ship = null!; MeshInstance3D _shipSign = null!; readonly Dictionary<int, CraftPiece> _pieces = new(); readonly MeshInstance3D[] _marks = new MeshInstance3D[24]; readonly Spark[] _calls = new Spark[4];
    static readonly (float r, float az, float y)[] BeadAt = { (1.30f, -84, 2.36f), (1.36f, -112, 2.10f), (1.42f, 112, 2.18f) };

    public void Fit(LabWindows hall)
    {
        Hall = hall; Hall.Table.ProcessPriority = 5; ProcessPriority = 4; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _layer = new CanvasLayer { Layer = 20, Visible = false }; AddChild(_layer); Sheet = new TableSheet(this); _layer.AddChild(Sheet);
        for (int w = 0; w < 4; w++) { var b = new WorldBead(w, T) { Name = "world_" + w }; T.AddChild(b); _beads.Add(b); b.Visible = false; }
        _hoopM = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/hoop.gdshader")!, RenderPriority = 8 }; _hoop = new MeshInstance3D { Name = "Hoop", Mesh = new TorusMesh { InnerRadius = 1.050f, OuterRadius = 1.066f, Rings = 160, RingSegments = 8 }, MaterialOverride = _hoopM, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Visible = false }; T.AddChild(_hoop);
        _ship = new Spark(); T.AddChild(_ship); _shipSign = Signs.Make("Ship", 0.050f); T.AddChild(_shipSign); for (int i = 0; i < 4; i++) { _runs.Add(new LightRun()); T.AddChild(_runs[i]); T.AddChild(_calls[i] = new Spark()); }
        for (int i = 0; i < _marks.Length; i++) { _marks[i] = Signs.Make("WantWater", 0.044f); _marks[i].Visible = false; T.AddChild(_marks[i]); }
        T.AddChild(Relief = new TableGround(this) { Name = "Ground" }); AddChild(Voice = new TableVoice(this) { Name = "Voice" }); G.Whole = 0; T.Awake = 0.12f; foreach (var j in T.Jars) j.Want = 0; foreach (var l in T.Lenses) l.Want = 0; _lat = 12; (_wantLat, _wantLon) = (12, 0);
    }

    // ------------------------------------------------ the eyes
    const float FaceYaw = 8.5f; float _near, _side, _over, _fovNow = 43.5f;
    Transform3D View()
    {
        // over the small ground he leans in and looks down on it
        float o = _over * _over * (3 - 2 * _over); var at = LabWindows.TableAt + new Vector3(Mathf.Lerp(Mathf.Lerp(3.30f, 3.16f, _near), 1.28f, o), Mathf.Lerp(Mathf.Lerp(2.55f, 2.52f, _near), 2.86f, o), 0); return Hall.GlobalTransform * new Transform3D(Basis.FromEuler(new Vector3(Mathf.DegToRad(Mathf.Lerp(Mathf.Lerp(-22.7f, -23.0f, _near), -54.4f, o)), Mathf.DegToRad(90 - FaceYaw * _side * (1 - o)), 0)), at);
    }
    /// <summary>The place the globe is turned towards: where the eyes are while he works.</summary>
    Vector3 EyeAt => Hall.GlobalTransform * (LabWindows.TableAt + new Vector3(3.30f, 2.55f, 0));
    public void Take() { if (!On || D!.Finished || Active) return; Open(View(), _fovNow, 1.35f); }

    protected override void Opened()
    {
        Noah.I.Hand.Rest(); Hud.I.Clean = true; Hall.Hush = 1; if (ArkScene.I is { } ship) ship.Lean = 1; Sheet.Begin(); _face = true; AimHome(); Voice.Take(); _settle = 0;
        if (Noah.I.Behind && NoahBody.Real) { var spot = Hall.GlobalTransform * (LabWindows.TableAt + LabTable.P(LabTable.StandAt, -128)); var to = Hall.GlobalTransform * LabWindows.TableAt; float yaw = Mathf.RadToDeg(Mathf.Atan2(-(to.X - spot.X), -(to.Z - spot.Z))); _leanAt = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)), spot with { Y = Hall.GlobalPosition.Y + 0.02f }); _leaning = 1; }
        if (R.S.Samples.Count == 0) D!.Once("sv_five", "sv_teach_five_1", "sv_teach_ring_1");
    }
    Transform3D _leanAt; int _leaning; float _settle;
    protected override void Closing()
    {
        Drop(); Close_(); Voice.Leave(); _layer.Visible = false; Hud.I.Clean = false; Hall.Hush = 0; if (ArkScene.I is { } ship) ship.Lean = 0; _face = false; if (On) { D!.Hold = D.Rush = false; } if (_leaning == 2) Noah.I.Body.Free(); _leaning = 0;
    }

    // ------------------------------------------------ what a newcomer would do well to try next
    public enum Hint { None, Look, Swing, Craft, Ground }
    /// <summary>The next thing to try, until he has done each of them once: the thing itself breathes light, and two words stand beside it.</summary>
    public Hint Next { get; private set; }
    Hint Try()
    {
        var s = R.S; if (s.Leaving || s.Finished || s.HeadingFor >= 0 || s.Landings > 0 || R.FilledCount == 5) return Hint.None; if (Held != 0) return Showing == Card.Set ? Hint.None : Hint.Ground; if (Showing != Card.None || R.Busy) return Hint.None;
        if (Lens >= 0) return _swinging || s.Worlds.Any(w => w.Passes.Count > 0) ? Hint.None : Hint.Swing; return R.Here.Sites.Any(x => R.StageOf(x) == Found.Landing) && R.Ready.Any() ? Hint.Craft : Hint.Look;
    }
    /// <summary>Slow breathing, each thing a little after the one before it.</summary>
    float Breath(int i) => 0.5f + 0.5f * Mathf.Sin(_clock * 3.2f - i * 0.7f);
    /// <summary>Is there still something here that he could do and pay for? When there is not, the way home is offered.</summary>
    public bool MoreToDo => R.S.Teams.Count > 0 || R.S.Samples.Count > 0 || R.Ready.Any(c => R.CanAfford(R.Data.Fits[c.Fit].Fuel)) && (R.Here.Sites.Any(x => x.Finds.Count > 0 && R.StageOf(x) == Found.Landing) || Enumerable.Range(0, 4).Any(i => R.CanAfford(R.ScanCost((Scan)i).fuel)));

    // ------------------------------------------------ turning the globe
    float _lat, _lon, _wantLat, _wantLon, _vLat, _vLon; bool _face, _turning, _moved; Vector2 _last; float _wheel; bool _shown;
    void Aim(double lat, double lon) { _wantLat = Mathf.Clamp((float)lat, -50, 50); _wantLon = (float)lon; _vLat = _vLon = 0; }
    void AimHome() { var f = R.Data.Faces[Math.Min(R.S.World, R.Data.Faces.Length - 1)]; Aim(f[0] * 0.8, f[1]); }

    /// <summary>Everything the table shows, whoever is looking.</summary>
    void Sync(float d)
    {
        var s = R.S; var g = G; double day = Game.I.S.Clock.Days; _clock += d;
        // the world: it gathers out of points of light, and is let go again when the ship leaves for another
        if (!_woken) { g.Whole = 0; T.Awake = Mathf.MoveToward(T.Awake, 0.12f, d); return; }
        _wake = Mathf.MoveToward(_wake, 1, d / 3.4f); T.Awake = Mathf.Lerp(0.12f, 1, _wake); bool leaving = s.HeadingFor >= 0; if (g.World != s.World && g.Whole <= 0.001f) { g.Show(s.World); AimHome(); (_lat, _lon) = (_wantLat, _wantLon - 40); }
        g.Whole = Mathf.MoveToward(g.Whole, leaving || g.World != s.World || Relief.Open ? 0 : 1, d / (Relief.Open ? 0.9f : 2.6f)); if (_wake < 0.35f) g.Whole = 0;
        // how it is turned: towards what he is doing, or slowly round by itself
        if (Active && _face) { float q = 1 - Mathf.Exp(-d * 3.6f); if (!_turning) { _lat += Mathf.AngleDifference(Mathf.DegToRad(_lat), Mathf.DegToRad(_wantLat)) * 57.29578f * q; _lon += Mathf.AngleDifference(Mathf.DegToRad(_lon), Mathf.DegToRad(_wantLon)) * 57.29578f * q; } } else { _lon -= d * 1.1f; _lat = Mathf.Lerp(_lat, 10, 1 - Mathf.Exp(-d * 0.4f)); _wantLat = _lat; _wantLon = _lon; }
        g.Turn = g.Facing(_lat, _lon, EyeAt); g.Drift = (float)(R.C.StormSpeed * (day - s.ArrivalDay)); T.Swing = 24 * Mathf.Sin((float)((day - s.ArrivalDay) * 0.016));
        // where somebody has looked
        g.Bands.Clear(); foreach (var p in s.Worlds[g.World].Passes) g.Bands.Add(new LabGlobe.Band { Pole = V(p), From = Across(V(p)), Width = Mathf.Sin(Mathf.DegToRad((float)p.Half)), Gone = 1, Kind = Kind(p.Scan) });
        bool sweep = s.Scanning != null && s.Pass != null; if (sweep) { _go = Mathf.Clamp((float)((day - s.BusyFrom) / Math.Max(0.1, s.BusyUntil - s.BusyFrom)), 0, 1); if (_from == Vector3.Zero) _from = Across(V(s.Pass!)); g.Bands.Add(new LabGlobe.Band { Pole = V(s.Pass!), From = _from, Width = Mathf.Sin(Mathf.DegToRad((float)s.Pass!.Half)), Gone = _go, Kind = Kind(s.Pass.Scan) }); } else { _from = Vector3.Zero; _go = 1; }
        foreach (Scan k in Enum.GetValues<Scan>()) { float to = Showing == Card.Set || Held != 0 ? 0.72f : 1; float was = k switch { Scan.Atmosphere => g.Layers.X, Scan.Heat => g.Layers.Y, Scan.Radio => g.Layers.Z, _ => g.Layers.W }, now = Mathf.MoveToward(was, to, d * 1.5f); g.Layers = k switch { Scan.Atmosphere => g.Layers with { X = now }, Scan.Heat => g.Layers with { Y = now }, Scan.Radio => g.Layers with { Z = now }, _ => g.Layers with { W = now } }; }
        Places(d, day); Storms(d, day); Rim(d, day); Hoop(d, sweep); Lights(d, day); foreach (var b in _beads) { int i = b.World < s.World ? b.World : b.World - 1; if (b.World == s.World || i < 0) { b.Show(_ => false, false, d); continue; } var (r, az, y) = BeadAt[Math.Min(i, 2)]; b.Position = LabTable.P(r, az, y + 0.012f * Mathf.Sin(_clock * 0.6f + b.World)); b.Show(w => R.Filled(w) != null, _wake > 0.8f && g.Whole > 0.3f, d); }
    }
    float _clock, _wake, _go = 1; bool _woken; Vector3 _from; static Vector3 V(PassState p) => new((float)p.X, (float)p.Y, (float)p.Z); static Vector4 Kind(Scan s) => new(s == Scan.Atmosphere ? 1 : 0, s == Scan.Heat ? 1 : 0, s == Scan.Radio ? 1 : 0, s == Scan.Night ? 1 : 0);
    /// <summary>He has come near: the table wakes.</summary>
    public void Wake() { if (_woken) return; _woken = true; if (On) { G.Show(R.S.World); AimHome(); (_lat, _lon) = (_wantLat, _wantLon - 30); } Voice.Wake(); }
    public bool Woken => _woken;
    /// <summary>Where a sweep begins: just out of sight on the left, so that it runs across the side he looks at.</summary>
    Vector3 Across(Vector3 pole) { pole = pole.Normalized(); if (pole == Vector3.Zero) return Vector3.Right; var eye = G.Turn.Transposed() * (EyeAt - G.Middle).Normalized(); var e = eye - pole * eye.Dot(pole); if (e.LengthSquared() < 1e-4f) e = pole.Cross(Vector3.Up); return e.Normalized().Rotated(pole, Mathf.DegToRad(-100)).Normalized(); }

    readonly Dictionary<int, float> _seen = new(), _chosen = new(), _crew = new();
    void Places(float d, double day)
    {
        var g = G; g.Places.Clear(); int mark = 0; var eye = GetViewport()?.GetCamera3D()?.GlobalPosition ?? EyeAt; var cam = GetViewport()?.GetCamera3D(); foreach (var s in R.S.Worlds[g.World].Sites)
        {
            var at = LabGlobe.Dir(s.Lat, s.Lon); var stage = R.StageOf(s); var team = R.TeamAt(s.Id); bool here = g.World == R.S.World; float Go(Dictionary<int, float> m, float to, float speed) { float v = Mathf.MoveToward(m.TryGetValue(s.Id, out var x) ? x : 0, to, d * speed); m[s.Id] = v; return v; }
            // a place shows itself when the sweep has passed over it, not when the pass is over
            float shown = Go(_seen, stage == Found.Hidden ? 0 : 1, 1.4f), chosen = Go(_chosen, Site == s.Id && Showing != Card.None ? 1 : 0, 5), crew = Go(_crew, team is { Phase: not (TeamPhase.Descending or TeamPhase.Climbing) } ? 1 : 0, 2); if (shown <= 0) continue;
            float K(Scan x) => R.SightOf(s, x) switch { Sight.Clear => 1, Sight.Blurred => 0.5f, _ => 0 }; float time = team == null || team.Due > 1e8 ? -1 : Mathf.Clamp((float)((day - team.From) / Math.Max(0.1, team.Due - team.From)), 0, 1); if (team is { Phase: TeamPhase.Descending or TeamPhase.Climbing }) time = -1;
            g.Places.Add(new LabGlobe.Place { At = at, Shown = shown, Know = new Vector4(K(Scan.Atmosphere), K(Scan.Heat), K(Scan.Radio), K(Scan.Night)), Landing = stage == Found.Landing, Time = time, Calling = team is { Phase: TeamPhase.Calling or TeamPhase.Deciding } ? 1 : 0, Chosen = Mathf.Max(chosen, Sheet.Focus == "site" + s.Id ? 0.7f : Next == Hint.Ground && stage == Found.Landing ? 0.6f * Breath(mark) : 0), Team = crew, Spent = s.Finds.Count == 0 && team == null ? 1 : 0 });
            // beside each place, the signs of what might live there
            if (cam == null || !here || s.Finds.Count == 0 || g.Whole < 0.9f) continue; float face = g.Facing(at, eye); if (face < 0.12f) continue; var wants = Enum.GetValues<Want>().Select(w => (w, c: R.CouldFill(s, w))).Where(x => x.c != Could.No).ToList(); float k = shown * Mathf.Clamp((face - 0.12f) * 5, 0, 1) * (team != null ? 0.35f : 1);
            for (int i = 0; i < wants.Count && mark < _marks.Length; i++) { var m = _marks[mark++]; Signs.Change(m, "Want" + wants[i].w); bool lit = Sheet.Jar == (int)wants[i].w; m.GlobalPosition = g.On(at, 0.05f) + cam.GlobalBasis.X * ((i - (wants.Count - 1) / 2f) * 0.052f) + cam.GlobalBasis.Y * 0.066f * g.Size; Signs.Set(m, R.Filled(wants[i].w) != null ? Hud.Dim : Hud.Amber, k * (wants[i].c == Could.Sure ? 1.0f : 0.34f) * (lit ? 1.5f : 1)); }
        }
        for (; mark < _marks.Length; mark++) if (_marks[mark].Visible) _marks[mark].Visible = false;
    }

    void Storms(float d, double day)
    {
        var g = G; g.Storms.Clear(); if (g.World < R.Data.Storms.Count) for (int i = 0; i < R.Data.Storms[g.World].Count; i++) { var (la, lo, re) = R.StormAt(g.World, i, day); g.Storms.Add(((float)la, (float)lo, (float)re)); }
        // the way they will go is drawn while he chooses a place or holds a craft, and faintly when a team is down
        float to = Held != 0 || Showing is Card.Set or Card.Site or Card.Call ? 1 : R.S.Teams.Count > 0 && Active ? 0.35f : 0; g.StormShow = Mathf.MoveToward(g.StormShow, to, d * 2); g.StormFar = (float)((Showing == Card.Call ? 0 : R.C.Descend) + R.C.Round) * (float)R.C.StormSpeed;
        if (Active && to >= 1 && Site > 0 && R.Site(Site) is { } s && s.Hazards.Any(h => h.Kind == Hazard.Storm) && R.StormComes(s, day, day + R.C.Descend + R.C.Round) >= 0) D!.Once("sv_storm", "sv_teach_storm_1");
    }

    void Rim(float d, double day)
    {
        var s = R.S; float intro = Mathf.Clamp((_wake - 0.4f) * 3, 0, 1);
        Next = Active && _shown ? Try() : Hint.None;
        // the five
        foreach (Want w in Enum.GetValues<Want>())
        {
            int i = (int)w; var j = T.Jars[i]; var p = R.Filled(w); T.Settle(i, p); bool hot = Sheet.Jar == i; float level = 0.62f; if (Site > 0 && R.Site(Site) is { } q && Showing is Card.Site or Card.Set or Card.Call) level = R.CouldFill(R.Site(Site)!, w) switch { Could.Sure => 1.25f, Could.Maybe => 0.8f, _ => 0.16f };
            if (Lens >= 0) level = R.Data.Scans[(Scan)Lens].Shows.Contains(w) ? 1.1f : 0.2f; if (hot) level = 1.3f; j.Want = level * intro * Mathf.Clamp((_wake - 0.5f - i * 0.08f) * 12, 0, 1);
        }
        // the four ways of looking
        for (int i = 0; i < 4; i++) { bool can = !R.Busy && !s.Leaving && R.CanAfford(R.ScanCost((Scan)i).fuel); T.Lenses[i].Want = intro * (Lens == i ? 1.5f : Sheet.Lens == i ? 1.15f : Sheet.Jar >= 0 ? R.Data.Scans[(Scan)i].Shows.Contains((Want)Sheet.Jar) ? 1.0f : 0.18f : can ? Next == Hint.Look ? 0.55f + 0.75f * Breath(i) : 0.62f : 0.16f); if (T.Lenses[i].Knob is { } k) k.Position = k.Position with { Y = Mathf.Lerp(k.Position.Y, KnobY(i, k) + (Lens == i ? 0.030f : 0), 1 - Mathf.Exp(-d * 10)) }; T.Lenses[i].Lift = Lens == i ? 1 : 0; }
        // the four craft: where each one is
        for (int i = 0; i < 4; i++)
        {
            var c = i < s.Craft.Count ? s.Craft[i] : null; var cr = T.Cradles[i]; if (c == null || c.Status == CraftStatus.Lost) { if (c != null && _pieces.Remove(c.Id, out var gone)) gone.QueueFree(); cr.Want = 0.02f; cr.Craft = null; continue; }
            if (_pieces.TryGetValue(c.Id, out var old) && old.Kind != c.Fit) { old.QueueFree(); _pieces.Remove(c.Id); } if (!_pieces.TryGetValue(c.Id, out var piece)) { piece = new CraftPiece(c.Fit); T.AddChild(piece); piece.Transform = T.Berth(i); _pieces[c.Id] = piece; } cr.Craft = piece; bool ready = c.Status == CraftStatus.Ready; cr.Want = intro * (Held == c.Id ? 1.3f : ready ? Sheet.Craft == i ? 1.1f : Next == Hint.Craft ? 0.4f + 0.8f * Breath(i) : 0.55f : 0.08f);
            bool away = c.Status == CraftStatus.Out; if (Held == c.Id) { Carry(piece, d); continue; } var home = T.Berth(i); float q = 1 - Mathf.Exp(-d * 7); if (away) { piece.Scale = piece.Scale.Lerp(Vector3.One * 0.001f, q); piece.Visible = piece.Scale.X > 0.03f; if (!piece.Visible) piece.Transform = home with { Basis = home.Basis.Scaled(Vector3.One * 0.001f) }; continue; }
            piece.Visible = true; piece.Transform = new Transform3D(new Basis(piece.Basis.Orthonormalized().GetRotationQuaternion().Slerp(home.Basis.GetRotationQuaternion(), q)).Scaled(Vector3.One * Mathf.Lerp(piece.Scale.X, 1, q)), piece.Position.Lerp(home.Origin + new Vector3(0, Sheet.Craft == i && ready && Lens < 0 ? 0.018f : 0, 0), q)); piece.Dim = ready ? 1 : 0.38f;
        }
        // the two stores, and what the thing in his hand would take from them
        double fuel = 0, days = 0; if (Lens >= 0) { var c = R.ScanCost((Scan)Lens); fuel = c.fuel; days = c.days; } else if (Sheet.Lens >= 0 && !R.Busy) { var c = R.ScanCost((Scan)Sheet.Lens); fuel = c.fuel; days = c.days; } else if (Held > 0 && R.CraftOf(Held) is { } h) fuel = R.Data.Fits[h.Fit].Fuel; else if (Showing == Card.World && World < 3 && R.Passage(s.World, World) is { } p) { fuel = p.Fuel; days = p.Days; } else if (Sheet.Focus == "scout") { fuel = R.C.ScoutFuel; days = R.C.ScoutDays; }
        T.Fuel.To = (float)(R.Fuel / 100) * intro; T.Fuel.GhostTo = (float)(fuel / 100); T.Fuel.Alarm = Mathf.MoveToward(T.Fuel.Alarm, fuel > 0 && !R.CanAfford(fuel) ? 1 : s.WarnedFuel ? 0.35f : 0, d * 3); T.Days.To = (float)R.WindowShare * intro; T.Days.GhostTo = (float)(days / s.WindowDays); T.Days.Alarm = Mathf.MoveToward(T.Days.Alarm, s.WarnedLate ? 1 : s.WarnedEarly ? 0.4f : 0, d); T.Fuel.SignTo = T.Days.SignTo = 0.6f * intro;
        // where that would live
        G.LikelyShow = Mathf.MoveToward(G.LikelyShow, Sheet.Jar >= 0 && G.World < 3 ? 1 : Lens >= 0 && _lack is { } ? 0.45f : 0, d * 2.5f); if (Sheet.Jar >= 0) G.Likely = Dust(G.World, (Want)Sheet.Jar); else if (Lens >= 0) { var l = R.Data.Scans[(Scan)Lens].Shows.Where(w => R.Filled(w) == null).ToList(); _lack = l.Count > 0 && Lens != 3 ? l[0] : null; if (_lack is { } w && G.World < 3) G.Likely = Dust(G.World, w); }
    }
    Want? _lack; readonly float[] _knob = new float[4]; float KnobY(int i, Node3D k) { if (_knob[i] == 0) _knob[i] = k.Position.Y; return _knob[i]; }

    static readonly Dictionary<(int, Want), Texture2D> _dust = new();
    /// <summary>A map of where a kind of life would feel at home: every place on this world whose ground suits it, softly.</summary>
    static Texture2D Dust(int world, Want w)
    {
        if (_dust.TryGetValue((world, w), out var t)) return t; var data = SurveyDirector.Data; var forms = data.Kinds.Where(k => k.World == world && k.Want == w).Select(k => k.Form).ToHashSet(); var px = new float[128 * 64];
        foreach (var s in data.Spots[world]) { if (!s.Grounds.Any(g => data.Terrain(g).Forms.Any(forms.Contains))) continue; var at = LabGlobe.Dir(s.Lat, s.Lon); for (int y = 0; y < 64; y++) { float la = 90 - (y + 0.5f) * 180 / 64; if (Mathf.Abs(la - (float)s.Lat) > 22) continue; for (int x = 0; x < 128; x++) { float e = LabGlobe.Dir(la, (x + 0.5) * 360 / 128 - 180).AngleTo(at) / 0.13f; if (e < 3) px[y * 128 + x] = Mathf.Min(1, px[y * 128 + x] + 0.62f * Mathf.Exp(-e * e)); } } }
        var b = px.Select(v => (byte)(v * 255)).ToArray(); return _dust[(world, w)] = ImageTexture.CreateFromImage(Image.CreateFromData(128, 64, false, Image.Format.R8, b));
    }

    void Hoop(float d, bool sweep)
    {
        bool on = Lens >= 0 && _ring != Vector3.Zero; _hoopOn = Mathf.MoveToward(_hoopOn, on || sweep ? 1 : 0, d * 3.5f); _hoop.Visible = _hoopOn > 0.01f && G.World != 3; G.AimWidth = on ? Mathf.Sin(Mathf.DegToRad((float)R.BandHalf)) : 0; G.AimPole = _ring; G.AimHot = _hoopOn; if (!_hoop.Visible) return;
        // a ring that has just been put back is drawn where it was while it fades
        var pole = sweep ? V(R.S.Pass!) : on ? _ring : _lastRing; if (pole == Vector3.Zero) return; _lastRing = pole; var x = sweep ? _from : Across(pole); if (x == Vector3.Zero) return; var b = new Basis(x, pole, x.Cross(pole)); _hoop.GlobalTransform = new Transform3D((G.Turn * b).Scaled(Vector3.One * G.Radius), G.Middle); _hoopM.SetShaderParameter(Nm.Of("level"), _hoopOn * (sweep ? 1.0f : _swinging ? 1.1f : 0.65f)); _hoopM.SetShaderParameter(Nm.Of("go"), sweep ? _go : 1f);
    }
    float _hoopOn; Vector3 _lastRing;

    /// <summary>The ship on its orbit, and the lights of craft on their way.</summary>
    void Lights(float d, double day)
    {
        var g = G; bool seen = g.Whole > 0.95f && _wake > 0.9f; var up = (Hall.GlobalBasis * new Vector3(0.62f, 0.66f, -0.42f)).Normalized(); var at = g.Middle + up * g.Radius * 1.30f; _ship.Set(at, 0.075f, new Color("#ffdcae"), seen ? 1.1f + 0.15f * Mathf.Sin(_clock * 2) : 0); var cam = GetViewport()?.GetCamera3D(); if (cam != null) _shipSign.GlobalPosition = at + cam.GlobalBasis.Y * 0.050f; Signs.Set(_shipSign, Hud.Pale, seen ? 0.55f : 0);
        int n = 0; foreach (var t in R.S.Teams)
        {
            if (n >= _runs.Count) break; if (t.World != g.World || t.Phase is not (TeamPhase.Descending or TeamPhase.Climbing) || !seen) continue; var s = R.Site(t.Site)!; float k = Mathf.Clamp((float)((day - t.From) / Math.Max(0.1, t.Due - t.From)), 0, 1); _runs[n++].Show(g, up, g.Turn * LabGlobe.Dir(s.Lat, s.Lon), k, t.Phase == TeamPhase.Descending);
        }
        for (; n < _runs.Count; n++) _runs[n].Hush();
        // a team that calls can be seen from across the room
        n = 0; foreach (var t in R.Waiting) { if (n >= 4) break; if (t.World != g.World || g.Whole < 0.95f) continue; var s = R.Site(t.Site)!; var dir = LabGlobe.Dir(s.Lat, s.Lon); float f = Mathf.Clamp(g.Facing(dir, cam?.GlobalPosition ?? EyeAt) * 4, 0, 1); _calls[n++].Set(g.On(dir, 0.012f), 0.13f, Hud.Alert, f * (0.6f + 0.5f * Mathf.Sin(_clock * 5))); } for (; n < 4; n++) _calls[n].Visible = false;
    }

    // ------------------------------------------------ every frame
    public override void _Process(double delta)
    {
        base._Process(delta); float d = (float)Math.Min(delta, 0.1); if (Hall == null || !On || !Hall.IsVisibleInTree()) return; Sync(d);
        float q = 1 - Mathf.Exp(-d * 3.4f); _near = Mathf.Lerp(_near, Showing != Card.None ? 1 : 0, q); _side = Mathf.Lerp(_side, Showing != Card.None ? 1 : 0, q); _over = Mathf.MoveToward(_over, Relief.Open && !Relief.Waiting ? 1 : 0, d / 1.5f); _fovNow = Mathf.Lerp(Mathf.Lerp(43.5f, 43, _near), 42, _over); if (Active && !Leaving) { ViewAt = View(); ViewFov = _fovNow; }
        if (_leaning == 1 && Active && _shown) { _leaning = 2; Noah.I.Body.Take("table", _leanAt, 0.01f); Noah.I.Place(_leanAt.Origin, Mathf.RadToDeg(_leanAt.Basis.GetEuler().Y)); }
        if (_leaning == 2 && Active && Noah.I.Body is { Stance: "table" } him) him.Whole = Cam.GlobalPosition.DistanceTo(him.Head.Origin) > 0.36f;      // the camera looks at him from across the table: head and all
        if (!Active) _shown = false;
    }
    public override void _UnhandledInput(InputEvent e) { if (Active && e is InputEventMouseButton { Pressed: true } b) { if (b.ButtonIndex == MouseButton.WheelUp) _wheel += 1; else if (b.ButtonIndex == MouseButton.WheelDown) _wheel -= 1; } }

    protected override void Work(float d)
    {
        if (!_shown) { _shown = true; _layer.Visible = true; } _settle += d; var m = GetViewport().GetMousePosition(); var size = GetViewport().GetVisibleRect().Size; Lean = Lean.Lerp(new Vector3((m.X / size.X - 0.5f) * 0.10f, -(m.Y / size.Y - 0.5f) * 0.06f, 0), 1 - Mathf.Exp(-d * 3)); if (R.S.Finished) { Close(); return; } if (Relief.Open) { _wheel = 0; D!.Hold = true; D.Rush = false; return; }
        // on a controller B puts back what he holds, then closes the card, and only then lets go of the table; a card that must be answered stays
        Locked = Instrument.Pad && (Lens >= 0 || Held != 0 || Showing != Card.None); if (Locked && Pads.Fresh("cancel")) { if (Lens >= 0 || Held != 0) PutBack(); else if (!Asking) Close_(); }
        Vector3 o = Cam.ProjectRayOrigin(m), n = Cam.ProjectRayNormal(m); bool free = Sheet.Focus == "" && !Sheet.Covers(m), press = Input.IsActionJustPressed(Nm.Of("grab")) && !Instrument.Pad, down = Input.IsActionPressed(Nm.Of("grab")); if (Input.IsActionJustPressed(Nm.Of("grab_alt"))) { if (Lens >= 0 || Held != 0) PutBack(); else if (Showing != Card.None && !Asking) Close_(); }
        if (Lens >= 0) Swing(d, o, n, free, press, down); else if (Held == 0) TurnBy(d, m, free, press, down, G.Hit(o, n) != null);
        _wheel = 0; _under = G.Hit(o, n); (_o, _n) = (o, n);
        // the days wait while a choice is open
        D!.Hold = Lens >= 0 || Held != 0 || Showing != Card.None; D.Rush = !D.Hold && (Instrument.Pad ? Input.IsActionPressed(Nm.Of("grab")) : Input.IsActionPressed(Nm.Of("confirm")) && Sheet.Focus == "");
        // whoever calls is shown as soon as his hands are free
        if (Showing == Card.None && Lens < 0 && Held == 0 && _settle > 0.9f && Sheet.Working == null && D.Asked) { if (R.Waiting.FirstOrDefault(t => t.World == R.S.World) is { } t) Choose(t.Site); else if (R.Waiting.FirstOrDefault() is { } far) Choose(far.Site); else { Showing = Card.Fleet; } }
        if ((Showing == Card.Call || Showing == Card.Event) && (R.TeamAt(Site) is not { } tm || tm.Phase is not (TeamPhase.Calling or TeamPhase.Deciding))) { Close_(); } if (Showing == Card.Fleet && !R.S.Runs.Any(r => r.Event != "")) Close_();
    }
    Vector3? _under; Vector3 _o, _n;
    /// <summary>A card that has to be answered.</summary>
    public bool Asking => Showing is Card.Event or Card.Fleet;

    // ---- the globe under his hand
    void TurnBy(float d, Vector2 m, bool free, bool press, bool down, bool over)
    {
        float per = 57.29578f / (G.Radius / ((Cam.GlobalPosition - G.Middle).Length() * Mathf.Tan(Mathf.DegToRad(Cam.Fov) * 0.5f)) * GetViewport().GetVisibleRect().Size.Y * 0.5f);
        if (press && free) { _last = m; _moved = false; if (over) { _turning = true; _vLat = _vLon = 0; } else if (Showing is Card.Site or Card.World or Card.Home or Card.Set or Card.Down) Close_(); }
        if (_turning)
        {
            var dm = m - _last; _last = m; if (!_moved && dm.Length() > 1.5f) _moved = true; if (!down) { _turning = false; if (!_moved && Showing is Card.Site or Card.World or Card.Home or Card.Down) Close_(); } else { float la = dm.Y * per, lo = -dm.X * per / Mathf.Max(0.35f, Mathf.Cos(Mathf.DegToRad(_lat))); _lat = Mathf.Clamp(_lat + la, -68, 68); _lon += lo; _vLat = Mathf.Lerp(_vLat, la / d, 0.35f); _vLon = Mathf.Lerp(_vLon, lo / d, 0.35f); }
            _wantLat = _lat; _wantLon = _lon; if (_moved) { D!.Touch(); if (dm.Length() > 4) Game.I.S.Flags.Add("sv_turned"); }
        }
        else if (Mathf.Abs(_vLon) + Mathf.Abs(_vLat) > 0.4f) { float f = Mathf.Exp(-d * 3.2f); _vLat *= f; _vLon *= f; _lat = Mathf.Clamp(_lat + _vLat * d, -68, 68); _lon += _vLon * d; _wantLat = _lat; _wantLon = _lon; }
        if (Instrument.Pad && Pads.Look is { } lk && lk.LengthSquared() > 0.0004f) { _wantLon += lk.X * d * 80; _wantLat = Mathf.Clamp(_wantLat - lk.Y * d * 60, -68, 68); D!.Touch(); if (lk.Length() > 0.3f) Game.I.S.Flags.Add("sv_turned"); }
    }

    // ---- the ring
    Vector3 _ring, _start; bool _swinging; float _angle = 24; Vector3 _at;
    /// <summary>The ring in his hand, as its pole in the world's own frame. Zero when he has none.</summary>
    public Vector3 Ring => Lens >= 0 ? _ring : Vector3.Zero;
    static Vector3 PoleOf(Vector3 p, float deg) { var e = new Vector3(p.Z, 0, -p.X); e = e.LengthSquared() < 1e-6f ? Vector3.Right : e.Normalized(); var n = p.Cross(e); var t = e * Mathf.Cos(Mathf.DegToRad(deg)) + n * Mathf.Sin(Mathf.DegToRad(deg)); return p.Cross(t).Normalized(); }
    public void TakeLens(int i)
    {
        if (Lens == i) { PutBack(); return; } if (R.S.Leaving) return; if (R.Busy) { No(R.S.Scanning != null ? "One pass at a time" : "Not while we are under way"); return; } var c = R.ScanCost((Scan)i); if (!R.CanAfford(c.fuel)) { No("That fuel is for the way home"); return; }
        if (Held != 0) Drop(); Close_(); Lens = i; _swinging = false; _ring = Vector3.Zero; Voice.Lens(i, true); if (Instrument.Pad) _at = LabGlobe.Dir(_lat, _lon);
    }
    void Swing(float d, Vector3 o, Vector3 n, bool free, bool press, bool down)
    {
        if (Instrument.Pad) { var st = Pads.Stick; _at = _at.Rotated(Vector3.Up, st.X * d * 0.9f).Normalized(); var side = _at.Cross(Vector3.Up).Normalized(); _at = _at.Rotated(side, st.Y * d * 0.9f * -1).Normalized(); if (Input.IsActionPressed(Nm.Of("next"))) _angle += d * 60; if (Input.IsActionPressed(Nm.Of("prev"))) _angle -= d * 60; _ring = PoleOf(_at, _angle); if (Pads.Fresh("confirm") || Pads.Fresh("grab")) Go(_ring); return; }
        _angle += _wheel * 7; if (_wheel != 0) Sfx.I.Play("ui_tick", -18, 1.1f, "Ui"); bool over = G.Hit(o, n) != null; if (!over && !_swinging) { _ring = Vector3.Zero; if (press && free) PutBack(); return; } var p = G.Near(o, n); if (!_swinging) { _ring = PoleOf(p, _angle); if (press && free) { _swinging = true; _start = p; } return; }
        // pressed: the ring runs through where he took hold and where his hand is now
        if (_start.AngleTo(p) > 0.05f) { var pole = _start.Cross(p).Normalized(); if (pole.Dot(_ring) < 0) pole = -pole; _ring = pole; var e = new Vector3(_start.Z, 0, -_start.X).Normalized(); var t = pole.Cross(_start).Normalized(); _angle = Mathf.RadToDeg(Mathf.Atan2(t.Dot(_start.Cross(e)), t.Dot(e))); } if (!down) { _swinging = false; Go(_ring); }
    }
    /// <summary>Let the ring go.</summary>
    public bool Go(Vector3 pole) { if (Lens < 0 || pole == Vector3.Zero) return false; var a = D!.StartPass((Scan)Lens, pole); if (!a.Ok) { Sheet.Say(a.Why); return false; } Voice.Run((Scan)Lens); _from = Across(pole); Lens = -1; _ring = Vector3.Zero; return true; }
    /// <summary>It can't be done, and why.</summary>
    void No(string why) { Sheet.Say(why); Sfx.I.Play("ui_back", -14, 0.85f, "Ui"); }

    // ---- a craft
    float _carry; Vector3 _hand;
    public void TakeCraft(int i)
    {
        if (i >= R.S.Craft.Count || R.S.Craft[i] is not { } c) return; if (c.Status != CraftStatus.Ready) { No(c.Status switch { CraftStatus.Out => "She is away", CraftStatus.Lost => "She is not coming back", CraftStatus.Damaged => "She is damaged", _ => $"Ready in {Math.Max(1, c.Until - R.Today):0} days" }); return; }
        if (Held == c.Id) { PutBack(); return; } Lens = -1; int keep = Showing == Card.Site && R.Site(Site) is { } s && R.CanLaunch(s.Id, c.Id).Ok ? Site : 0; Close_(); Held = c.Id; _carry = 0; Voice.Craft(i, true); D!.Once("sv_fit", "sv_teach_fit_1"); if (_pieces.TryGetValue(c.Id, out var p)) _hand = p.GlobalPosition; if (keep != 0) SetOn(keep);
    }
    void Carry(CraftPiece p, float d)
    {
        _carry += d; p.Visible = true; p.Dim = 1; Vector3 at; Basis b; var up = Vector3.Up; if (Showing == Card.Set && R.Site(Site) is { } s) { var dir = LabGlobe.Dir(s.Lat, s.Lon); up = (G.Turn * dir).Normalized(); at = G.On(dir, 0.075f + 0.012f * Mathf.Sin(_clock * 2.4f)); }
        else if (Sheet.Hover > 0 && R.Site(Sheet.Hover) is { } h) { var dir = LabGlobe.Dir(h.Lat, h.Lon); up = (G.Turn * dir).Normalized(); at = G.On(dir, 0.11f); }
        else if (_under is { } u && !Instrument.Pad) { up = (G.Turn * u).Normalized(); at = G.On(u, 0.17f); } else { var pl = new Plane(Vector3.Up, T.GlobalPosition + new Vector3(0, 1.20f, 0)); at = !Instrument.Pad && pl.IntersectsRay(_o, _n) is { } q && q.DistanceTo(T.GlobalPosition + new Vector3(0, 1.2f, 0)) < 1.7f ? q : T.GlobalTransform * (T.Berth(Math.Max(0, R.S.Craft.FindIndex(c => c.Id == Held))).Origin + new Vector3(0, 0.12f, 0)); }
        _hand = _hand.Lerp(at, 1 - Mathf.Exp(-d * 14)); var z = (Cam?.GlobalBasis.X ?? Vector3.Right); z = (z - up * z.Dot(up)).Normalized(); b = new Basis(up.Cross(z), up, z).Orthonormalized(); var rot = p.GlobalBasis.Orthonormalized().GetRotationQuaternion().Slerp(b.GetRotationQuaternion(), 1 - Mathf.Exp(-d * 9)); p.GlobalTransform = new Transform3D(new Basis(rot).Scaled(Vector3.One * Mathf.Lerp(p.Scale.X, 0.92f, 1 - Mathf.Exp(-d * 9))), _hand);
    }
    /// <summary>He has set the craft in his hand on a place: who goes?</summary>
    public void SetOn(int site)
    {
        if (Held == 0 || R.Site(site) is not { } s) return; var a = R.CanLaunch(site, Held); if (!a.Ok) { Sheet.Say(a.Why); Sfx.I.Play("ui_back", -10, 0.8f, "Ui"); return; } Site = site; Showing = Card.Set; Aim(s.Lat, s.Lon); Voice.SetDown(s); var o = R.LookBefore(s, R.CraftOf(Held)!.Fit); if ((o.Lo + o.Hi) / 2 > 0.16 && R.CanScout(site).Ok) D!.Once("sv_scout", "sv_teach_scout_1");
    }
    /// <summary>Send a crew down in the craft that stands on the place.</summary>
    public void SendCrew() { if (Held == 0 || Showing != Card.Set) return; int c = Held, s = Site; var a = D!.Do(r => r.Launch(s, c)); if (!a.Ok) { Sheet.Say(a.Why); return; } Held = 0; Showing = Card.None; Site = 0; }

    public void PutBack() { if (Lens >= 0) { Voice.Lens(Lens, false); Lens = -1; _ring = Vector3.Zero; } if (Held != 0) { Voice.Craft(R.S.Craft.FindIndex(c => c.Id == Held), false); Drop(); } }
    void Drop() { Lens = -1; _ring = Vector3.Zero; if (Held != 0) { Held = 0; if (Showing == Card.Set) Close_(); } }

    // ---- cards
    void Close_() { if (Showing == Card.Set) { Held = 0; } Showing = Card.None; Site = 0; Report = null; if (On && Active) AimHome(); }
    public void Shut() => Close_();
    /// <summary>Turn to a place and say what is known of it. If a team is calling from there, that comes first.</summary>
    public void Choose(int id)
    {
        if (R.Site(id) is not { } s) return; if (Held != 0) { SetOn(id); return; } if (s.Finds.Count > 0 && (R.CanScout(id).Ok && TableGround.Plays(s, How.Drone) || R.TeamAt(id) is { Phase: TeamPhase.Calling } && TableGround.Plays(s, How.Crawler))) { R.Prepare(s); _ = Relief.Prepare(s); } Report = null; Site = id; var t = R.TeamAt(id); Showing = t is { Phase: TeamPhase.Deciding } ? Card.Event : t is { Phase: TeamPhase.Calling } ? Card.Call : Card.Site; if (s.World == R.S.World) Aim(s.Lat, s.Lon); bool eyes = !TableGround.Plays(s, How.Crawler); if (Showing == Card.Call && (!eyes || Landfall.Plays.Contains(How.Crawler)) && R.CanGuide(t!.Id).Ok && R.S.Landings > 0 && t.Rounds > 0) D!.Once("sv_guide", eyes ? "sv_teach_guide_1" : "sv_teach_guide_2");
    }
    public void ChooseWorld(int w) { if (R.S.Leaving || R.S.HeadingFor >= 0) return; Drop(); World = w; Site = 0; Report = null; Showing = Card.World; }
    public void AskHome() { Drop(); Site = 0; Report = null; Showing = Card.Home; }
    public void Travel() { var a = D!.GoTo(World); if (!a.Ok) Sheet.Say(a.Why); else { Showing = Card.None; Site = 0; Voice.Passage(); } }
    public void Harvest() { var a = D!.Do(r => r.SendHarvester()); Sheet.Say(a.Ok ? "The Harvester is away" : a.Why); if (a.Ok) { Showing = Card.None; Sfx.I.Play("craft_dock", -6, 0.7f, "Ship"); } }
    public void GoHome() { D!.Do(r => r.Leave()); Showing = Card.None; D.Line("leave"); }
    public void Order(Order o) { if (R.TeamAt(Site) is not { } t) return; var a = D!.Do(r => r.Answer(t.Id, o)); if (!a.Ok) { Sheet.Say(a.Why); return; } Showing = Card.None; Site = 0; }
    public void Decide(int i) { if (R.TeamAt(Site) is not { } t) return; var a = D!.Do(r => r.Choose(t.Id, i)); if (!a.Ok) Sheet.Say(a.Why); else { var s = R.TeamAt(Site); Showing = s is { Phase: TeamPhase.Calling } ? Card.Call : Card.None; if (Showing == Card.None) Site = 0; } }
    public void DecideFleet(int i) { if (R.S.Runs.FirstOrDefault(r => r.Event != "") is not { } run) return; D!.Do(r => r.ChooseFleet(run.Who, i)); if (run.News != "") Sheet.Say(run.News); Showing = Card.None; }

    // ------------------------------------------------ with his own hands
    /// <summary>Raised when he chooses to go down himself: which place and which craft. The stage walks him to the hangar.</summary>
    public event Action<int, int>? GoingDown;
    public void GoDown() { if (Held == 0 || Showing != Card.Set) return; int s = Site, c = Held; var a = R.CanGoDown(s, c); if (!a.Ok) { Sheet.Say(a.Why); return; } Held = 0; Showing = Card.None; Site = 0; GoingDown?.Invoke(s, c); }

    /// <summary>Send the scout drone over a place, flying it himself.</summary>
    public async void Scout() { int id = Site; var a = D!.Do(r => r.BeginScout(id)); if (!a.Ok) { Sheet.Say(a.Why); return; } var s = R.Site(id)!; var r = await Away(s, How.Drone); if (!IsInstanceValid(this) || !On) return; R.EndScout(id, r); D.Drain(); Tell(s, r); }
    /// <summary>Take the next stretch with a team himself, through the eyes of their crawler.</summary>
    public async void Guide() { if (R.TeamAt(Site) is not { } t) return; var a = D!.Do(r => r.BeginGuide(t.Id)); if (!a.Ok) { Sheet.Say(a.Why); return; } var s = R.Site(t.Site)!; int team = t.Id; var r = await Away(s, How.Crawler); if (!IsInstanceValid(this) || !On) return; R.EndGuide(team, r); D.Drain(); Choose(s.Id); }

    void Tell(SiteState s, LandingResult r)
    {
        var rows = new List<(string, string)>(); foreach (var h in s.Hazards) rows.Add((h.Kind.ToString(), R.Data.Hazards[h.Kind].Name)); int good = s.Finds.Count(f => f.Marked); rows.Add(("Flask", good switch { 0 => "nothing worth marking", 1 => "one find marked", _ => $"{good} finds marked" })); Site = s.Id; Aim(s.Lat, s.Lon); Showing = Card.Down; Report = (R.SiteName(s.Id), r.News != "" ? r.News : "Seen from above", rows);
    }

    /// <summary>Hand over to the ground, or let a short while pass for what it would have been.</summary>
    async Task<LandingResult> Away(SiteState s, How how)
    {
        D!.Hold = true; if (TableGround.Plays(s, how))
        {
            Showing = Card.None; Locked = true; try { var crew = R.TeamAt(s.Id); return await Relief.Play(s, how, crew != null ? Math.Min(2, R.CasesLeft(crew)) : 2, crew != null ? R.CraftOf(crew.Craft)!.Fit : CraftFit.Standard); } catch (OperationCanceledException) { throw; } catch (Exception e) { GD.PushError($"[survey] the place on the table failed: {e}"); return R.StandIn(s.Id, how); } finally { Locked = false; }
        }
        if (Landfall.Go is { } go && Landfall.Plays.Contains(how))
        {
            Suspended = true; _layer.Visible = false; await Hud.I.Fade(1, 0.6f); LandingResult r; try { r = await go(s, how); } catch (Exception e) { GD.PushError($"[survey] the ground failed: {e}"); r = R.StandIn(s.Id, how); }
            if (!IsInstanceValid(this)) return r; Noah.I.Take(this); Cam.MakeCurrent(); Pointer.Mode = Input.MouseModeEnum.Confined; Suspended = false; _layer.Visible = true; Hud.I.Clean = true; _ = Hud.I.Fade(0, 0.8f); return r;
        }
        Showing = Card.None; Sheet.Working = how; float t = 0; while (t < 4.2f) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); if (!GetTree().Paused) t += (float)GetProcessDeltaTime(); Sheet.WorkShare = t / 4.2f; D.Hold = true; } Sheet.Working = null; return R.StandIn(s.Id, how, 0.7);
    }

    /// <summary>Turn round to the sample cell and back again.</summary>
    public void GoBench()
    {
        if (Bench == null || R.S.Samples.Count == 0) return; Drop(); Close_(); Suspended = true; _layer.Visible = false; Bench.Back = () => (View(), _fovNow); void Done() { Bench.Closed -= Done; Bench.Back = null; Noah.I.Take(this); Suspended = false; _layer.Visible = true; Hud.I.Clean = true; Pointer.Mode = Input.MouseModeEnum.Confined; Hud.I.ShowDot = false; _settle = 0; Hall.Hush = 1; }
        Bench.Closed += Done; Hall.Hush = 0.3f; Bench.OpenBench();
    }
    /// <summary>A place on the picture, or null when it is behind the eye.</summary>
    public Vector2? See(Vector3 at) => Cam == null || Cam.IsPositionBehind(at) ? null : Cam.UnprojectPosition(at);
    /// <summary>How squarely a place faces him: 0 at the edge.</summary>
    public float Faces(SiteState s) => G.Facing(LabGlobe.Dir(s.Lat, s.Lon), Cam.GlobalPosition);
}
