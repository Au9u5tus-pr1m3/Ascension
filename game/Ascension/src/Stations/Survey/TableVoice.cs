using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// What the survey table sounds like: brass, ground glass, felt, and a world that hangs in thick air. It watches the table and speaks for it from the place where the thing is.
/// What goes on (the table awake, a ring under his hand, the world turned, the days running, the scout) is as loud as it moves, and silent when it rests. What happens once has several takes.
/// The sounds are made by art/audio_table.py. The rule for all of it: nothing he could ever recognise as coming round again, and nothing louder than a voice.
/// </summary>
public partial class TableVoice : Node
{
    readonly SurveyTable _t = null!; public TableVoice() { } public TableVoice(SurveyTable t) { _t = t; ProcessPriority = 6; }
    LabTable T => _t.T; LabGlobe G => _t.G; SurveyDirector? _d; readonly RandomNumberGenerator _r = new();
    Sfx.Lead _hum = null!, _ring = null!, _roll = null!, _days = null!, _scout = null!, _quake = null!; readonly Node3D[] _spot = new Node3D[8]; int _next; static bool Near => LabWindows.I is { Inside: true, Visible: true };

    public override void _Ready()
    {
        for (int i = 0; i < _spot.Length; i++) T.AddChild(_spot[i] = new Node3D { Name = "voice_" + i }); var rim = new Node3D { Name = "voice_rim", Position = new Vector3(0.6f, 0.95f, 0) }; T.AddChild(rim); var s = Sfx.I;
        _hum = s.Led("table_hum", G, -2, 11, 1.2f, 1.2f); _ring = s.Led("ring_sing", G, -8, 14, 9, 5); _roll = s.Led("globe_roll", G, -10, 14, 7, 4); _days = s.Led("days_run", rim, -11, 12, 2.5f, 3); _scout = s.Led("scout_hum", _t.Relief.Drone, -11, 14, 3, 4); _quake = s.Led("ground_shake", G, -9, 14, 7, 4);
    }
    public override void _ExitTree() { if (_d != null) _d.Noted -= Heard; _d = null; }

    // ------------------------------------------------ once, at a place
    void At(string cue, Vector3 at, float db = 0, float pitch = 1, float range = 14) { var n = _spot[_next = (_next + 1) % _spot.Length]; if (!n.IsInsideTree()) return; n.GlobalPosition = at; Sfx.I.At(cue, n, db, pitch, range); }
    Vector3 Room(Vector3 local) => T.GlobalTransform * local;
    async void Later(double s, Action a) { await ToSignal(GetTree().CreateTimer(s, false), SceneTreeTimer.SignalName.Timeout); if (IsInstanceValid(this) && IsInsideTree()) a(); }
    static float Eased(float x, float lo, float hi) { x = Mathf.Clamp((x - lo) / (hi - lo), 0, 1); return x * x * (3 - 2 * x); }

    /// <summary>He has come near: a wheel takes up its slack and points of light run together into a world.</summary>
    public void Wake() => At("table_wake", G.Middle, -3);
    public void Take() => At("table_take", Room(new Vector3(LabTable.Rim, 0.95f, 0)), -4);
    public void Leave() => At("table_leave", Room(new Vector3(LabTable.Rim, 0.95f, 0)), -6);
    public void Lens(int i, bool up) => At(up ? "lens_take" : "lens_back", Room(T.Lenses[Mathf.Clamp(i, 0, 3)].At.Origin), up ? 0 : -1);
    public void Craft(int i, bool up) => At(up ? "piece_take" : "piece_back", Room(T.Berth(Mathf.Clamp(i, 0, 3)).Origin), up ? 0 : -1);
    /// <summary>The craft in his hand stands on the world.</summary>
    public void SetDown(SiteState s) => At("piece_set", G.On(s.Lat, s.Lon, 0.05f), 0);
    /// <summary>The ring is let go: it runs round and reads. Each way of looking has its own colour.</summary>
    public void Run(Scan s) => At(s switch { Scan.Atmosphere => "ring_air", Scan.Heat => "ring_heat", Scan.Radio => "ring_echo", _ => "ring_night" }, G.Middle, -1);
    /// <summary>The ship sets out for another world.</summary>
    public void Passage() => Sfx.I.Play("passage", -3, 1, "Ship");
    /// <summary>One of the five places takes in something alive. Those that live already answer it, each with its own note.</summary>
    public void Fill(int i)
    {
        At($"jar_fill_{i + 1}", Room(T.Jars[i].At + new Vector3(0, 0.05f, 0)), 0); double t = 2.55; for (int k = 1; k < 5; k++) { int j = (i + k) % 5; if (T.Jars[j].Life == null) continue; Later(t, () => At($"jar_note_{j + 1}", Room(T.Jars[j].At + new Vector3(0, 0.05f, 0)), -2)); t += _r.RandfRange(0.16f, 0.30f); }
    }

    // ------------------------------------------------ what the rules have to tell
    void Heard(Note n)
    {
        if (!Near || n.Site <= 0 || _d?.R.Site(n.Site) is not { } s || s.World != G.World || G.Whole < 0.5f) return; var at = G.On(s.Lat, s.Lon, 0.01f);
        switch (n.Kind) { case "landed": At("globe_touch", at, 2); break; case "lifted": At("globe_leave", at, 2); _flared.Remove(n.Team); break; }
    }
    readonly HashSet<int> _flared = new();

    // ------------------------------------------------ every frame
    Vector3 _pole; Basis _turn = Basis.Identity; int _world = -1; float _fuel, _show, _step, _ice, _seek, _rate; bool _open; SurveyTable.Card _card; int _site;
    public override void _Process(double delta)
    {
        float d = (float)delta; if (d <= 0 || SurveyDirector.I is not { Begun: true } dir) return; if (_d != dir) { if (_d != null) _d.Noted -= Heard; _d = dir; dir.Noted += Heard; _fuel = T.Fuel.To; }
        var r = dir.R; bool on = _t.Active, small = _t.Relief.Open; float awake = Mathf.Clamp((T.Awake - 0.12f) / 0.88f, 0, 1); _hum.Set(_t.Woken ? awake * (small ? 0.75f : 1) : 0, 0.985f + 0.03f * awake);
        // the ring: as loud as his hand moves it
        var pole = _t.Ring; float w = 0; if (pole != Vector3.Zero && _pole != Vector3.Zero) w = Mathf.Min(pole.AngleTo(_pole), (-pole).AngleTo(_pole)) / d; _pole = pole; _ring.Set(on && pole != Vector3.Zero ? 0.10f + 0.90f * Eased(w, 0.02f, 1.7f) : 0, 0.94f + 0.13f * Eased(w, 0.1f, 2.5f));
        // the world, turned by hand or on its way to what he has chosen. By itself it goes round without a sound
        var turn = G.Turn.Orthonormalized(); float v = _world == G.World ? (turn * _turn.Inverse()).GetRotationQuaternion().GetAngle() / d : 0; _turn = turn; _world = G.World; _roll.Set(on && !small && G.Whole > 0.6f ? Eased(v, 0.05f, 1.5f) : 0, 0.90f + 0.20f * Eased(v, 0.2f, 2.5f));
        // the days: silent at their calm pace, a small train of wheels when they run
        bool busy = r.S.Scanning != null; _rate = busy ? 0 : Mathf.Lerp(_rate, (float)dir.Rate, 1 - Mathf.Exp(-d * 3)); _days.Set(on && !busy && !small && _rate > 1.7f ? Eased(_rate, 1.5f, 7) * 0.9f : 0, 0.86f + 0.03f * Mathf.Min(_rate, 10));
        // cards: brass on felt
        if (_card != _t.Showing || _site != _t.Site) { if (on && !small) { var beside = Room(new Vector3(0.7f, 1.75f, -1.1f)); if (_t.Showing != SurveyTable.Card.None) { if (_t.Showing != SurveyTable.Card.Set) At("card_open", beside, 0); } else if (_card != SurveyTable.Card.None) At("card_shut", beside, 0); } _card = _t.Showing; _site = _t.Site; }
        // what is paid sinks in the glass
        if (T.Fuel.To < _fuel - 0.004f && awake >= 1) At("store_sink", Room(T.Fuel.Foot + new Vector3(0, 0.3f, 0)), 0); _fuel = T.Fuel.To;
        // a light on its way down meets the air
        if (Near && G.Whole > 0.95f) { double day = Game.I.S.Clock.Days; foreach (var t in r.S.Teams) if (t.Phase == TeamPhase.Descending && t.World == G.World && (day - t.From) / Math.Max(0.1, t.Due - t.From) > 0.80 && _flared.Add(t.Id) && r.Site(t.Site) is { } s) At("globe_flare", G.On(s.Lat, s.Lon, 0.06f), 2); }
        Small(d);
    }

    /// <summary>The small ground: it stands up, the scout's light looks, the crawler walks.</summary>
    void Small(float d)
    {
        var g = _t.Relief; float show = g.Show; if (g.Open && !g.Waiting && show > 0 && _show <= 0) At("relief_rise", G.Middle - new Vector3(0, 0.6f, 0), 0); else if (show < 1 && _show >= 1) At("relief_sink", G.Middle - new Vector3(0, 0.6f, 0), 0); _show = show;
        if (g.Scout is { } s && show > 0.2f)
        {
            float fast = Mathf.Clamp(Mathf.Sqrt(s.VX * s.VX + s.VZ * s.VZ) / Mathf.Max(1, g.Plan!.R * 0.46f), 0, 1); _scout.Set(show * (0.62f + 0.38f * fast), 0.95f + 0.13f * fast + 0.05f * s.Shake * Mathf.Sin(s.Left * 21));
            // near something: drops of glass, closer together and higher. Never on a count
            _seek -= d * (0.4f + 6.0f * s.Near * s.Near); if (_seek <= 0) { _seek = _r.RandfRange(0.65f, 1.4f); if (s.Near > 0.05f && show >= 1) At("scout_tick", g.Drone.GlobalPosition, -5 + 6 * s.Near, 0.88f + 0.42f * s.Near); }
        }
        if (g.Crawl is { } c && show >= 1)
        {
            var at = g.On(c.X, c.Z); if (c.Moving) { _step -= d; if (_step <= 0) { _step = _r.RandfRange(0.17f, 0.34f); At("beetle_step", at, -9, _r.RandfRange(0.92f, 1.10f)); } }
            if (c.Cracks > 0.12f) { _ice -= d * (0.8f + 5 * c.Cracks); if (_ice <= 0) { _ice = _r.RandfRange(0.5f, 1.5f); At("thin_ice", at, -6 + 5 * c.Cracks, _r.RandfRange(0.85f, 1.15f)); } }
            _quake.Set(Eased(c.Shake, 0.03f, 0.9f), 0.96f + 0.1f * c.Shake);
        }
    }
    /// <summary>What the scout or the crawler has met with.</summary>
    public void Met(string what, Vector3 at)
    {
        switch (what) { case "find": At("find_light", at, 0); break; case "danger": At("danger_seen", at, 0); break; case "took": At("sample_drop", at, -5, 1.1f); At("find_light", at, -5); break; case "bitten": case "hurt": At("beetle_hurt", at, 2); break; case "ice": At("thin_ice", at, 4, 0.8f); At("beetle_hurt", at, 3, 0.9f); break; case "full": Sfx.I.Play("ui_objective", -12, 1, "Ui"); break; }
    }
}
