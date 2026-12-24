using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Five loops and not enough coolant to go round. Keep them all out of the red while Atlas warms them up.</summary>
public partial class HeatJob : JobStation
{
    public override Job Kind => Job.HeatExchange; public override string UseName => "heat"; public override float Torch => 0.3f; protected override string Hands => Pads.Both("Hold left on a wheel to open it, right to close it. Open one and the others get less", "Pick a wheel with the stick. Hold [act] to open it, [alt] to close it. Open one and the others get less");
    protected override IEnumerable<(int, Vector3)> Things => Enumerable.Range(1, 5).Select(i => (i, Hub(i)));
    protected override (string, string, string) Words => ("jb_heat_how", "jb_heat_good", "jb_heat_fair");
    HeatExchange G => (HeatExchange)Stop; const float Long = 42; readonly float[] _v = new float[6], _h = new float[6], _phase = new float[6]; int _on = -1; float _red, _t, _puff, _swing, _re, _reFrom, _reTo, _away; int _last = -1;
    protected override void Start() { _t = _red = _swing = _re = 0; G.Held = true; for (int i = 1; i <= 5; i++) { _v[i] = 0.25f; _h[i] = 0.30f + 0.05f * i % 0.2f; _phase[i] = Rand(0, 6.28f); } }
    protected override void Closing() { base.Closing(); G.Held = false; }
    Vector3 Hub(int i) => G.Face(i).Origin;
    float Load(int i) => Mathf.Lerp(0.15f, 0.245f, Ease(_t / (Long * 0.8f))) * (1 + 0.5f * Mathf.Sin(_t * (0.16f + 0.02f * i) + _phase[i]));
    protected override void Do(float d)
    {
        _t += d; int was = _on; int near = Nearest(Things, 130); if (!Holding && !HoldingAlt) _on = near; if (_on != was && _on > 0) Sfx.I.Play("ui_move", -20, 1, "Ui"); float turn = _on > 0 ? (Holding ? 1 : 0) - (HoldingAlt ? 1 : 0) : 0;
        float before = _on > 0 ? _v[_on] : 0; if (_on != was) _swing = _re = 0;
        if (_on > 0 && turn != 0) { Pads.Hum(0.10f); float b = _v[_on]; _v[_on] = Mathf.Clamp(_v[_on] + turn * d * 0.72f, 0, 1); if ((int)(b * 6) != (int)(_v[_on] * 6)) Sfx.I.At("valve_turn", G, -8, 0.95f + 0.1f * _v[_on]); if (_v[_on] is 0 or 1 && b is not (0 or 1)) { Sfx.I.At("valve_seat", G, -6); Pads.Shake(0.2f, 0.45f, 0.09f); } }
        if (_on > 0)
        {
            _away = 0;      // he turns the rim with it as far as his wrist goes, then lets go and takes a new hold further back
            if (_re > 0) { _re = Mathf.Max(0, _re - d / 0.2f); _swing = Mathf.Lerp(_reTo, _reFrom, Ease(_re)); } else { _swing -= (_v[_on] - before) * Mathf.Tau * HeatExchange.Turns; if (Mathf.Abs(_swing) > 0.56f) { _re = 1; _reFrom = _swing; _reTo = -Mathf.Sign(_swing) * 0.5f; } }
            var (at, away) = G.RimAt(_on, _swing); var me = G.Face(_on).Basis.Z; var h = Grip(at, away * 0.8f + me * 0.55f, _on <= 2); h.Origin += (away + me).Normalized() * (0.034f * Mathf.Sin(_re * Mathf.Pi)); HandOn(h, _re > 0.3f ? "open" : "grip", turn != 0 ? 1 : 0.2f, d, _on <= 2, 26, "palm_steel", -13);
        }
        else if ((_away += d) > 0.6f) HandOff();
        if (Auto) for (int i = 1; i <= 5; i++) _v[i] = Mathf.Clamp(_v[i] + (_h[i] - 0.5f) * d * 2.4f, 0.02f, 1);
        float sum = 0; for (int i = 1; i <= 5; i++) sum += _v[i]; float share = Mathf.Min(1, 1.9f / Mathf.Max(0.01f, sum)); bool red = false;
        for (int i = 1; i <= 5; i++) { float flow = _v[i] * share; _h[i] = Mathf.Clamp(_h[i] + (Load(i) - flow * (0.42f + 0.72f * _h[i])) * d * 0.52f, 0.03f, 1.2f); G.SetValve(i, _v[i]); G.SetHeat(i, _h[i]); if (_h[i] > 0.85f) { red = true; _red += d * (_h[i] > 1.05f ? 1.6f : 1); } if (_h[i] > 1.12f && _puff <= 0) { _puff = 2.5f; G.Vent(); Pads.Shake(0.5f, 0.9f, 0.4f); _h[i] -= 0.12f; if (Flight.I != null) Flight.I.Jolt = 0.002f; } } _puff -= d;
        for (int i = 1; i <= 5; i++) G.SetDuct(i, Mathf.Clamp((_h[i] - 0.38f) * 0.85f, 0, 0.75f)); G.SetDuct(6, Mathf.Clamp((_h.Skip(1).Average() - 0.45f) * 0.35f, 0, 0.2f));
        if (red) Pads.Hum(0, 0.16f); if (red && _last != (int)(_t * 1.4f)) { _last = (int)(_t * 1.4f); Sfx.I.Play("ui_tick", -8, 0.7f, "Ui"); } if (_t >= Long / (Auto ? 2f : 1)) Finish(Mathf.Clamp(1 - _red / 16f, 0.08f, 1));
    }
    protected override TestHands.Next? Coach()
    {
        int hot = 1, cold = 1; for (int i = 2; i <= 5; i++) { if (_h[i] > _h[hot]) hot = i; if (_h[i] - _v[i] * 0.3f < _h[cold] - _v[cold] * 0.3f) cold = i; }
        if (_h[hot] > 0.58f && _v[hot] < 0.9f) return new(TestHands.Act.Hold, Go(OnScreen(Hub(hot)))); if (_v[cold] > 0.2f && _h[cold] < (_h[hot] > 0.58f ? 0.6f : 0.4f)) return new(TestHands.Act.HoldAlt, Go(OnScreen(Hub(cold)))); return new(TestHands.Act.Move, Go(OnScreen(Hub(hot))));
    }
    public override void Paint(JobSheet s)
    {
        float u = s.U; for (int i = 1; i <= 5; i++)
        {
            var hub = Hub(i); if (OnScreen(hub) is not { } p) continue; bool on = _on == i; float h = _h[i], R = (OnScreen(hub + Cam.GlobalBasis.X * 0.122f) is { } e ? e.DistanceTo(p) : 60 * u) / u + 13; var c = h > 0.85f ? Hud.Alert : h > 0.65f ? Hud.Amber : Hud.Pale;
            // a dial round the wheel: how hot the loop is, with the red end marked
            s.Ring(p, R, new Color(0.01f, 0.009f, 0.008f, 0.62f), 15, 0.625f, 0.75f); s.Ring(p, R, Hud.Alert with { A = 0.42f }, 7, 0.625f + 0.75f * 0.85f / 1.2f, 0.75f * 0.35f / 1.2f); s.Ring(p, R, c with { A = on ? 1 : 0.9f }, 7, 0.625f, 0.75f * Mathf.Min(1, h / 1.2f)); if (on) s.Ring(p, R + 11, Hud.Amber with { A = 0.85f }, 2, 0.625f, 0.75f);
            if (h > 0.85f) s.Ring(p, R + 12 + 14 * Mathf.PosMod(T * 1.5f, 1), Hud.Alert with { A = 1 - Mathf.PosMod(T * 1.5f, 1) }, 3);
            var foot = p + new Vector2(0, (R - 20) * u); s.Back(new Rect2(foot - new Vector2(46, 17) * u, new Vector2(92, on ? 46 : 26) * u), 0.6f); s.Centre(foot + new Vector2(0, 4) * u, $"{180 + h * 520:0}°", 20, c, true); if (on) s.Centre(foot + new Vector2(0, 24) * u, $"{_v[i] * 100:0}% open", 15, Hud.Pale);
        }
        s.Centre(new Vector2(s.Size.X / 2, 120 * u), "Warming up", 17, Hud.Pale); s.Bar(new Vector2(s.Size.X / 2, 134 * u), 420, _t / Long, Hud.Amber);
    }
}

/// <summary>Four landing craft and only so many hands. What each carries decides what it can survive and what it can find.</summary>
public partial class HangarJob : JobStation
{
    public override Job Kind => Job.Hangar; public override string UseName => "hangar"; protected override string Hands => Pads.Both("Pick a craft with left and right, change its kit with up and down, or click. Space when you are happy", "Left and right pick a craft, up and down change its kit. Hold [act] when you are happy");
    float _press; // how long A has been held
    protected override (string, string, string) Words => ("jb_hangar_how", "jb_hangar_good", "jb_hangar_good");
    Hangar G => (Hangar)Stop; int _at; readonly CraftFit[] _fit = new CraftFit[4]; const int Hands_ = 5; float _nag; readonly List<Rect2> _hit = new(); float _moved; Transform3D _wide; float _look;
    static int Cost(CraftFit f) => f switch { CraftFit.Standard => 0, CraftFit.LongStay => 1, _ => 2 };
    static readonly (string n, string w)[] About = { ("Standard", "Light and quick. Nothing special, nothing to lose."), ("Armoured", "Shrugs off one bad event. A little less room for samples."), ("Deep sampler", "Drills. Finds what the others walk over."), ("Long stay", "Waits out storms and can work a site for longer.") };
    int Used => _fit.Sum(Cost);
    protected override void Start() { _at = 0; _nag = 0; _press = 0; _look = 0; for (int i = 0; i < 4; i++) { _fit[i] = Game.I.S.Jobs.Craft.ElementAtOrDefault(i); G.ShowFit(i + 1, _fit[i]); } _wide = ViewAt; Aim(); }
    void Aim() { G.Attend = _at + 1; }
    protected override void Closing() { base.Closing(); G.Attend = 0; }
    void Turn(int s) { for (int k = 0; k < 4; k++) { int f = Mathf.PosMod((int)_fit[_at] + s * (k + 1), 4); if (Used - Cost(_fit[_at]) + Cost((CraftFit)f) <= Hands_) { _fit[_at] = (CraftFit)f; G.PullLever(_at + 1, f); G.ShowFit(_at + 1, _fit[_at]); _moved = 1; return; } } _nag = 1.6f; Sfx.I.Play("ui_back", -10, 0.8f, "Ui"); }
    protected override void Do(float d)
    {
        _nag -= d; _moved = Mathf.Max(0, _moved - d * 2); int was = _at; var nav = Test == null || !Pads.On ? Pads.Nav : Vector2I.Zero; if (nav.X != 0) _at = Mathf.PosMod(_at + nav.X, 4); if (nav.Y != 0) Turn(nav.Y);
        // a short press goes on to the next craft, so that nobody ends the work by picking something
        if (Pad) { bool a = Input.IsActionPressed(Nm.Of("confirm")) && !Pads.Spent; if (!a && _press is > 0 and < 0.35f) _at = Mathf.PosMod(_at + 1, 4); _press = a ? _press + d / 0.9f : 0; }
        if (Clicked && !Pad) for (int i = 0; i < _hit.Count; i++) if (_hit[i].HasPoint(Pointer)) { if (i % 5 == 4) _at = i / 5; else { _at = i / 5; int f = i % 5; if (Used - Cost(_fit[_at]) + Cost((CraftFit)f) <= Hands_) { _fit[_at] = (CraftFit)f; G.PullLever(_at + 1, f); G.ShowFit(_at + 1, _fit[_at]); _moved = 1; } else { _nag = 1.6f; Sfx.I.Play("ui_back", -10, 0.8f, "Ui"); } } }
        if (_at != was) { Sfx.I.Play("ui_move", -12, 1, "Ui"); Aim(); } _look = Mathf.Lerp(_look, (_at - 1.5f) * -0.13f, 1 - Mathf.Exp(-d * 3)); ViewAt = _wide with { Basis = new Basis(Vector3.Up, _look) * _wide.Basis };
        if (Auto && T > 1.5f) { _fit[0] = CraftFit.Armoured; _fit[1] = CraftFit.DeepSampler; _fit[2] = CraftFit.LongStay; for (int i = 0; i < 4; i++) G.ShowFit(i + 1, _fit[i]); }
        if (!Pad && Input.IsActionJustPressed(Nm.Of("confirm")) || Pad && _press >= 1 || (Auto && T > 3)) { Game.I.S.Jobs.Craft = _fit.ToList(); Finish(1); }
    }
    protected override TestHands.Next? Coach()
    {
        if (_hit.Count < 20) return null; foreach (var (c, f) in new[] { (0, 1), (1, 2), (2, 3) }) if ((int)_fit[c] != f) return new(TestHands.Act.Click, _hit[c * 5 + f].GetCenter()); return new(TestHands.Act.Key, default, default, "confirm");
    }
    protected override PadJob.Next PadCoach()
    {
        foreach (var (c, f) in new[] { (0, 1), (1, 2), (2, 3) }) if ((int)_fit[c] != f) return new(Flick: _at != c ? new Vector2(c > _at ? 1 : -1, 0) : new Vector2(0, 1)); return new(A: true);
    }
    public override void Paint(JobSheet s)
    {
        float u = s.U, w = 300 * u, gap = 16 * u, x0 = s.Size.X / 2 - 2 * w - 1.5f * gap, y = s.Size.Y * 0.53f; _hit.Clear(); s.DrawRect(new Rect2(0, y - 60 * u, s.Size.X, 330 * u), new Color(0.01f, 0.008f, 0.007f, 0.55f)); s.Left(new Vector2(x0, y - 22 * u), "Hands to spare", 18, _nag > 0 ? Hud.Alert : Hud.Dim); for (int i = 0; i < Hands_; i++) s.DrawCircle(new Vector2(x0 + (150 + i * 24) * u, y - 28 * u), 7 * u, i < Hands_ - Used ? (_nag > 0 ? Hud.Alert : Hud.Amber) : Hud.Pale with { A = 0.18f });
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect2(x0 + i * (w + gap), y, w, 196 * u); bool on = i == _at; s.DrawRect(r, new Color(on ? 0.13f : 0.05f, on ? 0.09f : 0.043f, on ? 0.05f : 0.037f, 0.9f)); s.DrawRect(r, (on ? Hud.Amber : Hud.Dim) with { A = on ? 0.9f : 0.3f }, false, on ? 2 : 1.2f); s.Left(r.Position + new Vector2(16, 30) * u, $"Craft {i + 1}", 20, on ? Hud.Pale : Hud.Dim, Hud.SansBold);
            for (int f = 0; f < 4; f++) { var b = new Rect2(r.Position + new Vector2(12, 44 + f * 36) * u, new Vector2(w - 24 * u, 32 * u)); _hit.Add(b); bool sel = (int)_fit[i] == f; bool can = Used - Cost(_fit[i]) + Cost((CraftFit)f) <= Hands_; if (sel) s.DrawRect(b, Hud.Amber with { A = 0.9f }); s.Left(b.Position + new Vector2(10, 22) * u, About[f].n, 18, sel ? new Color("#1a120a") : can ? Hud.Pale with { A = 0.85f } : Hud.Dim with { A = 0.45f }); for (int k = 0; k < Cost((CraftFit)f); k++) s.DrawCircle(new Vector2(b.End.X - (16 + k * 16) * u, b.Position.Y + 16 * u), 5 * u, sel ? new Color("#1a120a") : Hud.Amber with { A = can ? 0.8f : 0.3f }); } _hit.Add(r);
        }
        s.Centre(new Vector2(s.Size.X / 2, y + 236 * u), About[(int)_fit[_at]].w, 21, Hud.Pale); if (_press > 0.15f) s.Bar(new Vector2(s.Size.X / 2, 116 * u), 240, _press, Hud.Amber);
    }
}

/// <summary>A hole the size of a coin in the outer skin. Walk a crawler to it, then lay a bead of weld all the way round.</summary>
public partial class AirlockJob : JobStation
{
    public override Job Kind => Job.Airlock; public override string UseName => "airlock"; protected override string Hands => _near ? Pads.Both("Hold and draw the torch round the rim. Steady: too slow burns it, too quick leaves it thin", "Hold [act] and turn the stick round, slowly: the torch goes round the rim with it. Too slow burns it, too quick leaves it thin") : Pads.Both("Click on the hull to send the crawler there. Take it to the leak", "Walk the crawler to the leak with the stick");
    // with a controller he walks it himself, and then the torch follows the stick round the rim
    bool _walks, _turned; float _next, _lead, _stickAt; Vector3 _last = Vector3.Left;
    protected override void Steer(float d)
    {
        if (_c == null) return; var up = _hole.Basis.Y; var s = Pads.Stick; float l = s.Length(); _next -= d;
        if (!_near)
        {
            bool there = L(_c.Spot).DistanceTo(L(_hole.Origin)) < 0.62f; if (there || l < 0.12f) { if (_walks) { _walks = false; March(_last, 0.05f + _c.Speed * _c.Speed / 1.5f); } return; } if (_next > 0) return; _next = 0.09f;
            var side = Cam.GlobalBasis.X; side = (side - up * side.Dot(up)).Normalized(); var ahead = up.Cross(side).Normalized(); _last = (side * s.X - ahead * s.Y).Normalized(); if (!_walks) _c.Chirp(); _walks = true; March(_last, 0.22f + 0.70f * l); return;
        }
        if (l < 0.30f || OnScreen(_hole.Origin) is not { } mid || OnScreen(RimAt(0)) is not { } rim) { _turned = false; return; } Pointer = mid + s / l * Mathf.Max(20, rim.DistanceTo(mid)); if (Ray(new Plane(up, _hole.Origin)) is not { } hit) return; var q = _hole.AffineInverse() * hit; float a = Mathf.Atan2(q.Z, q.X);
        _lead = _turned ? _lead + Mathf.AngleDifference(_stickAt, a) : Mathf.AngleDifference(_ang, a); _lead = Mathf.Clamp(_lead, -0.9f, 0.9f); _stickAt = a; _turned = true;
    }
    /// <summary>Walk straight on over the skin from where it stands. The line begins behind it, so that a new one every tenth of a second does not make it jump.</summary>
    void March(Vector3 way, float far)
    {
        var a = L(_c!.Spot); var w = (G.GlobalBasis.Inverse() * way) with { Y = 0 }; if (w.LengthSquared() < 1e-6f) return; w = w.Normalized(); var t = new Track(); float back = 0; Vector3? was = null; for (float k = -0.3f; k <= far + 0.001f; k += Mathf.Min(0.1f, Mathf.Max(0.02f, far - k))) { var p = a + w * k; if (k > 0.001f && (p.X is < -8.6f or > -5.4f || p.Z is < 5.0f or > 9.3f)) break; p.Y = Y(p.X); var at = W(p); if (was is { } z && k < 0.001f) back += z.DistanceTo(at); was = at; t.Add(at, G.GlobalBasis * N(p.X)); if (k >= far - 0.0005f) break; } _c.Walk(t, Mathf.Min(back, t.Length));
    }
    protected override (string, string, string) Words => ("jb_air_how", "jb_air_good", "jb_air_fair"); protected override float Lift => _near ? 60 : 0;
    Airlock G => (Airlock)Stop; Crawler? _c; WeldFx? _fx; Transform3D _hole; bool _near; const int Seg = 48; const float Rim = 0.17f; readonly float[] _bead = new float[Seg]; float _ang, _seam; bool _lit, _placed; float _leak, _robot, _arrive; GpuParticles3D? _jet; Node3D? _tear; Vector3 _camTo, _camAt; AudioStreamPlayer? _weld; Vector3 _go;
    /// <summary>Height of the outer skin at x, read from the markers the model carries, so the two can never drift apart.</summary>
    (float x, float y)[]? _skin; float Y(float x)
    {
        var t = _skin ??= G.Markers.Values.Where(m => m.Name.StartsWith("way_hull_") || m.Name.StartsWith("weld_hull_")).Select(m => (m.At.Origin.X, m.At.Origin.Y - 0.022f)).OrderByDescending(p => p.X).ToArray(); if (t.Length < 2) return -0.8f;
        for (int i = 0; i < t.Length - 1; i++) if (x >= t[i + 1].x) return t[i].x - t[i + 1].x < 0.001f ? t[i].y : Mathf.Lerp(t[i].y, t[i + 1].y, Mathf.Clamp((t[i].x - x) / (t[i].x - t[i + 1].x), 0, 1)); return t[^1].y;
    }
    Vector3 N(float x) => new Vector3(-(Y(x - 0.1f) - Y(x + 0.1f)) / -0.2f, 1, 0).Normalized();
    Vector3 W(Vector3 local) => G.GlobalTransform * local; Vector3 L(Vector3 world) => G.GlobalTransform.AffineInverse() * world;
    public override void Begin() { if (Active) return; base.Begin(); }
    protected override void Start()
    {
        _near = false; _walks = _turned = false; _lead = _next = 0; _lit = _placed = false; if (_c != null) _c.Aside = Vector3.Zero; _leak = 0; _robot = 0; _arrive = 0; Array.Clear(_bead); var spots = new[] { new Vector3(-7.9f, 0, 6.2f), new Vector3(-7.3f, 0, 8.7f), new Vector3(-8.2f, 0, 7.7f) }; var h = spots[RandInt(0, 3)]; h.Y = Y(h.X); var n = N(h.X); _hole = G.GlobalTransform * new Transform3D(Basis.LookingAt(Vector3.Forward, n), h); G.Outside = true; G.CrawlLid = 1;
        if (_c == null) { _fx = new WeldFx(); G.AddChild(_fx); _c = new Crawler { Fx = _fx, Pace = 0.75f, Room = "the torch" };      // his own torch is what is heard, not a second one that starts anew at every piece of the seam
             G.AddChild(_c); } _c.Visible = true; var s = new Vector3(-5.5f, 0, 6.9f); s.Y = Y(s.X); _c.Place(W(s), G.GlobalBasis * N(s.X), G.GlobalBasis * Vector3.Left); _c.Settle();
        _camAt = W(new Vector3(-4.9f, 0.55f, 7.1f)); _camTo = W(new Vector3(-6.6f, -1.7f, 7.0f)); ViewAt = new Transform3D(Basis.LookingAt((_camTo - _camAt).Normalized(), Vector3.Up), _camAt); ViewFov = 58;
        _jet ??= Jet(); _jet.GlobalTransform = _hole; _jet.Emitting = true; _jet.Visible = true;
        if (_tear == null)
        {
            _tear = new Node3D(); G.AddChild(_tear); _tear.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = Rim * 0.93f, BottomRadius = Rim * 0.93f, Height = 0.012f, RadialSegments = 40 }, MaterialOverride = Mats.Get("black") });
            for (int i = 0; i < 26; i++) { float a = i / 26f * Mathf.Tau + Rand(-0.05f, 0.05f), l = Rand(0.012f, 0.032f); _tear.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(l, 0.003f, 0.040f) }, MaterialOverride = Mats.Get("hull"), Transform = new Transform3D(new Basis(Vector3.Up, -a) * new Basis(Vector3.Back, Rand(0.25f, 0.95f)), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (Rim * 0.95f) + Vector3.Up * 0.012f) }); }
        }
        _tear.GlobalTransform = _hole; _tear.Visible = true;
    }
    static Texture2D Puff() => new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f), Width = 64, Height = 64, Gradient = new Gradient { Offsets = new[] { 0f, 0.35f, 1f }, Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0) } } };
    GpuParticles3D Jet() { var p = new GpuParticles3D { Amount = 220, Lifetime = 1.1, LocalCoords = false, ProcessMaterial = new ParticleProcessMaterial { Direction = Vector3.Up, Spread = 9, InitialVelocityMin = 1.6f, InitialVelocityMax = 3.2f, Gravity = Vector3.Zero, ScaleMin = 0.4f, ScaleMax = 1.4f, Color = new Color(0.85f, 0.92f, 1f, 0.16f) }, DrawPass1 = new QuadMesh { Size = Vector2.One * 0.10f, Material = new StandardMaterial3D { BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoTexture = Puff() } } }; G.AddChild(p); return p; }
    protected override void Closing() { base.Closing(); G.Outside = false; G.CrawlLid = 0; Torch(false); _weld?.QueueFree(); _weld = null; if (_jet != null) _jet.Emitting = false; if (_c != null) { _c.Stand(); _c.Visible = Over; } }
    void Torch(bool on) { if (on == _lit) return; _lit = on; if (on) { Sfx.I.Play("weld_start", -4); _weld ??= Sfx.I.Bed("weld_loop", -6, "Fx"); } else { Sfx.I.Play("weld_stop", -6); _weld?.QueueFree(); _weld = null; _c?.Stand(); } }
    void Send(Vector3 to) { if (_c == null) return; var l = L(to); l.X = Mathf.Clamp(l.X, -8.6f, -5.4f); l.Z = Mathf.Clamp(l.Z, 5.0f, 9.3f); var a = L(_c.Spot); var t = new Track(); int n = Mathf.Max(3, (int)(a.DistanceTo(l) / 0.25f)); for (int i = 0; i <= n; i++) { var p = a.Lerp(l, i / (float)n); p.Y = Y(p.X); t.Add(W(p), G.GlobalBasis * N(p.X)); } _go = W(l with { Y = Y(l.X) }); _c.Walk(t); }
    /// <summary>Metal goes down fast; once a stretch is whole it only cooks if he lingers.</summary>
    void Lay(int k, float heat) => _bead[k] = Mathf.Min(2f, _bead[k] + heat * (_bead[k] < 0.8f ? 1 : 0.30f));
    Vector3 RimAt(float a) => _hole * (new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Rim);
    protected override void Do(float d)
    {
        if (_c == null) { Finish(0.5); return; } var up = _hole.Basis.Y; var focus = _near ? _hole.Origin : _c.Spot.Lerp(_hole.Origin, 0.35f); _camTo = _camTo.Lerp(focus, 1 - Mathf.Exp(-d * 2.2f)); var want = _near ? _hole.Origin + up * 0.95f + G.GlobalBasis * new Vector3(0.62f, 0, 0.12f) : W(new Vector3(-4.9f, 0.55f, 7.1f)).Lerp(_c.Spot + up * 1.9f + G.GlobalBasis * new Vector3(1.5f, 0, 0), 0.5f); _camAt = _camAt.Lerp(want, 1 - Mathf.Exp(-d * 1.8f)); ViewAt = new Transform3D(Basis.LookingAt((_camTo - _camAt).Normalized(), Vector3.Up), _camAt); ViewFov = Mathf.Lerp(ViewFov, _near ? 44 : 58, 1 - Mathf.Exp(-d * 2));
        float to = L(_c.Spot).DistanceTo(L(_hole.Origin)); if (!_near) { if (Auto && _c.Arrived) Send(_hole.Origin + G.GlobalBasis * new Vector3(0.42f, 0, 0)); if (Clicked && !Pad && Ray(new Plane(up, _hole.Origin)) is { } hit) { Send(hit); Sfx.I.Play("ui_select", -14, 1.2f, "Ui"); _c.Chirp(); } _arrive = to < 0.75f && _c.Arrived ? _arrive + d : 0; if (_arrive > 0.25f) { _near = true; Pads.Shake(0.3f, 0.3f, 0.12f); Sfx.I.Play("ui_lock", -8, 1, "Ui"); _c.Chirp(-4); } return; }
        // the crawler circles the hole after the pointer, and welds where its arm really is
        bool on = Holding; float want_ = _ang; if (Auto) { _robot += d * 1.3f; want_ = _robot; on = true; } else if (Pad) { if (_turned) want_ = _ang + _lead; on &= _turned; } else if (Ray(new Plane(up, _hole.Origin)) is { } h) { var q = _hole.AffineInverse() * h; want_ = Mathf.Atan2(q.Z, q.X); float r = new Vector2(q.X, q.Z).Length(); on &= r > Rim * 0.4f && r < Rim * 2.0f; } else on = false;
        if (!_placed) { _placed = true; var q = _hole.AffineInverse() * _c.Spot; _ang = Mathf.Atan2(q.Z, q.X); }
        float gap = Mathf.AngleDifference(_ang, want_), move = on ? Mathf.Clamp(gap, -1.75f * d, 1.75f * d) : 0, a = _ang + move; if (Mathf.Abs(gap) > 1.2f) on = on && !_lit && Mathf.Abs(gap) < 0.4f; if (Holding && !on && Mathf.Abs(gap) > 0.4f) a = _ang + Mathf.Clamp(gap, -2.4f * d, 2.4f * d);
        Torch(on); if (on) { int steps = Mathf.Max(1, (int)(Mathf.Abs(move) / (Mathf.Tau / Seg)) + 1); for (int i = 0; i < steps; i++) { int k = Mathf.PosMod((int)((_ang + move * (i + 1f) / steps) / Mathf.Tau * Seg), Seg); Lay(k, d / steps * 6.4f); Lay((k + 1) % Seg, d / steps * 1.6f); } var along = _hole.Basis * new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)); _seam -= d; if (_c.Now != Crawler.Mode.Weld || _seam <= 0) { _seam = 0.40f; _c.Work(Crawler.Mode.Weld, RimAt(a), up, along, 1.2f); } else _c.Follow(RimAt(a), along); }
        if (Pad) _lead -= a - _ang; if (on) Pads.Hum(0.16f, _bead[Mathf.PosMod((int)(a / Mathf.Tau * Seg), Seg)] > 1.2f ? 0.5f : 0.05f);
        _ang = a; var round = _hole.Basis * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); _c.AsideSpeed = 1.1f; _c.Aside = _hole.Origin + round * (Rim + 0.235f) - _c.Spot; _c.Face(-round);
        int full = _bead.Count(b => b >= 0.8f); if (_jet != null) _jet.AmountRatio = Mathf.Clamp(1 - full / (float)Seg, 0.02f, 1); if (full >= Seg) { float burnt = _bead.Average(b => Mathf.Max(0, b - 1.2f)); if (_jet != null) _jet.Emitting = false; Finish(Mathf.Clamp(1.05f - burnt * 1.6f, 0.3f, 1)); }
    }
    float _round = -99;
    protected override PadJob.Next PadCoach()
    {
        if (_c == null || OnScreen(_hole.Origin) is not { } mid) return default; if (!_near) { _round = -99; return OnScreen(_c.Spot) is { } me && L(_c.Spot).DistanceTo(L(_hole.Origin)) > 0.6f ? new(Stick: (mid - me).Normalized()) : default; }
        if (_round < -50) _round = _ang; _round += (float)GetProcessDeltaTime() * 1.15f; return new(Stick: (Go(OnScreen(RimAt(_round))) - mid).Normalized() * 0.9f, A: true);
    }
    protected override TestHands.Next? Coach()
    {
        if (_c == null) return null; if (!_near) return _c.Arrived && _arrive <= 0 ? new(TestHands.Act.Click, Go(OnScreen(_hole.Origin + G.GlobalBasis * new Vector3(0.42f, 0, 0)))) : null;
        int k = 0; float ahead = 0; for (int i = 0; i < Seg; i++) { int q = Mathf.PosMod((int)(_ang / Mathf.Tau * Seg) + i, Seg); if (_bead[q] < 0.85f) { k = q; ahead = i; break; } } float to = Holding ? _ang + Mathf.Min(0.11f, ahead / Seg * Mathf.Tau + 0.10f) : (k + 0.5f) / Seg * Mathf.Tau; return new(TestHands.Act.Drag, Go(OnScreen(RimAt((k + 0.5f) / Seg * Mathf.Tau))), Go(OnScreen(RimAt(to))));
    }
    public override void Paint(JobSheet s)
    {
        float u = s.U; if (!_near) { if (OnScreen(_hole.Origin) is { } p) s.Tag(p, "Leak", $"{L(_c!.Spot).DistanceTo(L(_hole.Origin)):0.0} m", true); if (!_c!.Arrived && !Pad && OnScreen(_go) is { } g) s.Ring(g, 10 + 6 * Mathf.Sin(T * 8), Hud.Pale with { A = 0.6f }, 1.6f); return; }
        for (int i = 0; i < Seg; i++) { float b = _bead[i]; var c = b < 0.8f ? Hud.Amber with { A = 0.25f + 0.6f * b / 0.8f } : b < 1.2f ? new Color(1f, 0.95f, 0.85f) : Hud.Alert; if (OnScreen(RimAt(i / (float)Seg * Mathf.Tau)) is { } a && OnScreen(RimAt((i + 1f) / Seg * Mathf.Tau)) is { } q) s.DrawLine(a, q, c, (b < 0.8f ? 3 : 6) * u, true); }
        s.Bar(new Vector2(s.Size.X / 2, s.Size.Y - 104 * u), 360, _bead.Count(b => b >= 0.8f) / (float)Seg, Hud.Amber);
    }
}
