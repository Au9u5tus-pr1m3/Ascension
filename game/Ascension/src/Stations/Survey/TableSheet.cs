using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The few words over the survey table, and the names of everything on it that can be pressed. Things are pressed where they stand: the jars, lenses and craft on the rim,
/// the places on the globe, the other worlds behind it. Beside the globe one card at a time says what is known and what can be done.
/// </summary>
public partial class TableSheet : Instrument
{
    readonly SurveyTable _t = null!; public TableSheet() { } public TableSheet(SurveyTable t) => _t = t;
    static SurveyDirector D => SurveyDirector.I!; static SurveyRules R => D.R; float _a, _cardA, _sayT; string _say = ""; SurveyTable.Card _was; Rect2 _card; string _main = "", _before = ""; bool _turn;
    /// <summary>What his hand is over on the rim: a jar, a lens, a craft, by number, or -1. Hover is the place under a craft he holds, by id.</summary>
    public int Jar { get; private set; } = -1; public int Lens { get; private set; } = -1; public int Craft { get; private set; } = -1; public int Hover { get; private set; }
    /// <summary>Set while something is being done below that has no ground to show yet.</summary>
    public How? Working; public float WorkShare;
    static readonly string[] WorldName = { "The living world", "The ice moon", "The ember world", "The giant" };
    static readonly string[] Needs = { "Life that needs water", "Life that needs light", "Life that needs heat", "Life that needs the deep", "Life that needs the dark" };

    public void Begin() { _a = 0; _cardA = 0; Focus = ""; Jar = Lens = Craft = -1; Hover = 0; }
    /// <summary>A short word at the foot of the picture.</summary>
    public void Say(string s) { _say = s; _sayT = 3.2f; }
    /// <summary>Is the pointer on the card?</summary>
    public bool Covers(Vector2 m) => _t.Showing != SurveyTable.Card.None && _card.HasPoint(m);
    protected override bool SpaceFires => _t.Showing != SurveyTable.Card.None;
    protected override bool Captured => _t.Lens >= 0 || _t.Relief is { Open: true };
    protected override bool Turning => true;      // the globe
    protected override string Prefer => _main;
    /// <summary>What stands on the table is brass and glass, and sounds like it.</summary>
    protected override bool Rings(string id) => !(id.StartsWith("lens") || id.StartsWith("craft") || id.StartsWith("site") || id.StartsWith("world") || id.StartsWith("jar") || id is "fuel" or "days");
    static int Num(string f, string head) => f.StartsWith(head) && int.TryParse(f.AsSpan(head.Length), out var n) ? n : -1;
    protected override void Digit(int n) { if (_t.Showing != SurveyTable.Card.None) Press("c" + (n - 1)); else _t.TakeLens(n - 1); }

    protected override void Think(float d)
    {
        _a = Mathf.MoveToward(_a, 1, d * 1.6f); _sayT -= d; if (_was != _t.Showing) { if (_was == SurveyTable.Card.None) _before = Focus; _was = _t.Showing; _cardA = 0; _turn = Pad; }
        // with a controller the first thing on a card has the focus as soon as the card is there, and what he stood on has it again when the card is gone
        if (_turn && _t.Showing != SurveyTable.Card.None && _main != "") { _turn = false; Focus = _main; } else if (_turn && _t.Showing == SurveyTable.Card.None) { _turn = false; if (Offers(_before)) Focus = _before; }
        _cardA = Mathf.MoveToward(_cardA, _t.Showing == SurveyTable.Card.None ? 0 : 1, d * 4);
        Jar = Num(Focus, "jar"); Lens = Num(Focus, "lens"); Craft = Num(Focus, "craft"); Hover = _t.Held != 0 && _t.Showing != SurveyTable.Card.Set ? Math.Max(0, Num(Focus, "site")) : 0;
        // Space takes the first choice on a card, wherever the mouse is
        if (_t.Showing != SurveyTable.Card.None && _main != "" && !Pad && Input.IsActionJustPressed(Nm.Of("confirm")) && (Focus == "" || !Focus.StartsWith('c') && Focus != _main)) Press(_main);
    }

    // ---------------------------------------------------------------- helpers
    /// <summary>How many pixels a length covers at a place in the room.</summary>
    float Px(Vector3 at, float metres) { var c = GetViewport().GetCamera3D(); return metres / Mathf.Max(0.2f, (at - c.GlobalPosition).Length() * Mathf.Tan(Mathf.DegToRad(c.Fov) * 0.5f)) * Size.Y * 0.5f; }
    void Tag(Vector2 at, string head, string sub, Color c, HorizontalAlignment al = HorizontalAlignment.Center)
    {
        float w = Mathf.Max(Wide(head, Hud.SansBold, 22), sub == "" ? 0 : Wide(sub, Hud.Sans, 19)), h = sub == "" ? 34 : 60; float x = al == HorizontalAlignment.Center ? at.X - w / 2 : al == HorizontalAlignment.Right ? at.X - w : at.X; x = Mathf.Clamp(x, 24, Size.X - w - 24); float y = Mathf.Clamp(at.Y, 24, Size.Y - h - 60); Back(new Rect2(x - 14, y - 4, w + 28, h), 0.60f); Text(new Vector2(x, y + 21), head, Hud.SansBold, 22, c); if (sub != "") Text(new Vector2(x, y + 47), sub, Hud.Sans, 19, Pale with { A = 0.85f });
    }
    static Color Fear(double r) => r >= 0.18 ? Alert : r >= 0.08 ? Amber : Pale;
    static string Share(double lo, double hi) { int a = (int)Math.Round(lo * 100), b = (int)Math.Round(hi * 100); return b - a <= 2 ? $"{(a + b) / 2}%" : a <= 1 ? $"up to {b}%" : $"{a} to {b}%"; }

    // ---------------------------------------------------------------- the picture
    protected override void Paint()
    {
        if (!_t.Active || SurveyDirector.I is not { Begun: true }) return; Alpha = _a; Spoken(); Alpha = _a; var s = R.S; bool lens = _t.Lens >= 0, held = _t.Held != 0, card = _t.Showing != SurveyTable.Card.None; _main = "";
        if (_t.Relief is { Open: true } g) { Ground(g); return; } if (Working is { } how) { Doing(how); return; }
        Rim(lens, held, card); if (!lens) Places(held, card); if (!lens && !held) Worlds(card); if (card) DrawCard(); else Strip(lens, held);
        if (lens) RingWords(); if (!card) Hint(); Foot(lens, held, card);
        if (_sayT > 0 && _say != "") { Alpha = _a * Mathf.Clamp(_sayT * 2, 0, 1); float w = Wide(_say, Hud.SansBold, 24) + 44; Back(new Rect2(Size.X / 2 - w / 2, Size.Y * 0.79f - 30, w, 46), 0.72f); Text(new Vector2(Size.X / 2, Size.Y * 0.79f + 2), _say, Hud.SansBold, 24, Amber, HorizontalAlignment.Center); Alpha = _a; }
    }

    /// <summary>Atlas's words stand over the bright ring round the table's foot: a soft dark band goes behind them.</summary>
    void Spoken()
    {
        if (_words == null || !IsInstanceValid(_words)) _words = Hud.I.FindChildren("*", "Label", true, false).OfType<Label>().FirstOrDefault(l => l.AutowrapMode == TextServer.AutowrapMode.WordSmart && l.OffsetRight - l.OffsetLeft > 1000); if (_words == null) return;
        if (_words.Text != "") _spoken = _words.Text; float k = Ease("spoken", _words.Text != "" ? 1 : 0, 10, 0); if (k < 0.02f || _spoken == "") return; var s = Hud.Sans.GetMultilineStringSize(_spoken, HorizontalAlignment.Center, 1120, 27); Alpha = _a * k; Back(new Rect2(Size.X / 2 - s.X / 2 - 36, Size.Y + _words.OffsetTop - 34, s.X + 72, s.Y + 46), 0.58f);
    }
    Label? _words; string _spoken = "";

    void Rim(bool lens, bool held, bool card)
    {
        var t = _t.T; var s = R.S; Vector2? At(Vector3 local) => _t.See(t.GlobalTransform * local);
        for (int i = 0; i < 5; i++)
        {
            var at = t.Jars[i].At + new Vector3(0, 0.075f, 0); if (At(at) is not { } p) continue; int k = i; var w = (Want)i; bool on = Spot("jar" + i, p, Px(t.GlobalTransform * at, 0.082f), () => { }, 0, true); if (!on || held || lens) continue;
            var got = R.Filled(w); bool here = R.WorldsFor(w).Contains(s.World); var bench = s.Samples.Any(x => R.SampleWants(x).Contains(w)); string sub = got != null ? got.Name : bench ? "Something at the bench might be it" : here ? "It would live where the lights are" : $"Look to {string.Join(" or ", R.WorldsFor(w).Select(x => WorldName[x].ToLowerInvariant()))}";
            Tag(p + new Vector2(0, -Px(t.GlobalTransform * at, 0.13f) - 58), Needs[i], sub, Amber);
        }
        for (int i = 0; i < 4; i++)
        {
            var at = t.Lenses[i].At.Origin; if (At(at) is not { } p) continue; int k = i; bool on = Spot("lens" + i, p, Px(t.GlobalTransform * at, 0.078f), () => _t.TakeLens(k)); if (!on || lens || held) continue; var c = R.ScanCost((Scan)i); var def = R.Data.Scans[(Scan)i]; Tag(p + new Vector2(-10, -Px(t.GlobalTransform * at, 0.09f) - 66), def.Name, def.Gives, Amber, HorizontalAlignment.Left); Cost(p + new Vector2(-10, -Px(t.GlobalTransform * at, 0.09f) - 92), c.fuel, c.days);
        }
        for (int i = 0; i < Math.Min(4, s.Craft.Count); i++)
        {
            var c = s.Craft[i]; var at = t.Berth(i).Origin + new Vector3(0, 0.045f, 0); if (At(at) is not { } p) continue; int k = i; bool on = Spot("craft" + i, p, Px(t.GlobalTransform * at, 0.080f), () => _t.TakeCraft(k)); if (!on || lens || held && _t.Held == c.Id) continue; var f = R.Data.Fits[c.Fit];
            string sub = c.Status switch { CraftStatus.Ready => f.Note, CraftStatus.Out => "She is away", CraftStatus.Lost => "She is not coming back", CraftStatus.Damaged => "Damaged", _ => $"Ready in {Math.Max(1, c.Until - R.Today):0} days" }; Tag(p + new Vector2(10, -Px(t.GlobalTransform * at, 0.11f) - 66), f.Name, sub, c.Status == CraftStatus.Ready ? Amber : Dim, HorizontalAlignment.Right); if (c.Status == CraftStatus.Ready) Cost(p + new Vector2(10, -Px(t.GlobalTransform * at, 0.11f) - 92), f.Fuel, 0, true);
        }
        foreach (var (id, st) in new[] { ("fuel", t.Fuel), ("days", t.Days) })
        {
            if (At(st.Foot) is not { } a || At(st.Foot + new Vector3(0, st.Tall + 0.14f, 0)) is not { } b) continue; float w = Px(t.GlobalTransform * st.Foot, 0.055f); var r = new Rect2(Mathf.Min(a.X, b.X) - w, b.Y - 10, Mathf.Abs(a.X - b.X) + w * 2, a.Y - b.Y + 14); bool fuel = id == "fuel"; bool on = SpotBox(id, r, () => { if (fuel) _t.ChooseWorld(3); else _t.AskHome(); }); if (!on || lens || held) continue;
            Tag(new Vector2(b.X, b.Y - 78), fuel ? $"Fuel {R.Fuel:0}" : $"{R.DaysLeft:0} days", fuel ? $"{Stores.ReturnFuel:0} of it is for the way home" : "until the gate closes", Amber);
        }
    }
    void Cost(Vector2 at, double fuel, double days, bool right = false, bool bare = false)
    {
        float x = at.X; string f = $"{fuel:0.#}", dd = $"{days:0} days"; float w = (fuel > 0 ? 26 + Wide(f, Hud.SansBold, 20) + 22 : 0) + (days > 0 ? 26 + Wide(dd, Hud.SansBold, 20) : 0); if (right) x -= w; x = Mathf.Clamp(x, 24, Size.X - w - 24); if (!bare) Back(new Rect2(x - 12, at.Y - 14, w + (days > 0 ? 24 : 2), 36), 0.60f); if (fuel > 0) { var c = R.CanAfford(fuel) ? Pale : Alert; Glyph("Tank", new Vector2(x + 9, at.Y + 4), 22, c); Text(new Vector2(x + 26, at.Y + 11), f, Hud.SansBold, 20, c); x += 26 + Wide(f, Hud.SansBold, 20) + 22; }
        if (days > 0) { Glyph("Hours", new Vector2(x + 9, at.Y + 4), 22, Pale); Text(new Vector2(x + 26, at.Y + 11), dd, Hud.SansBold, 20, Pale); }
    }

    void Places(bool held, bool card)
    {
        foreach (var s in R.Here.Sites)
        {
            if (R.StageOf(s) == Found.Hidden || _t.Faces(s) < 0.10f || _t.Showing == SurveyTable.Card.Set || _t.G.Whole < 0.9f) continue; var at = _t.G.On(s.Lat, s.Lon); if (_t.See(at) is not { } p || card && _card.HasPoint(p)) continue; int id = s.Id; bool on = Spot("site" + id, p, Px(at, 0.052f * _t.G.Radius / 0.65f), () => _t.Choose(id)); if (!on) continue; float up = Px(at, 0.105f);
            if (held && R.CraftOf(_t.Held) is { } c)
            {
                var a = R.CanLaunch(id, c.Id); if (!a.Ok) { Tag(p + new Vector2(0, -up - 60), R.SiteName(id), a.Why, Dim); continue; } var o = R.LookBefore(s, c.Fit); double mid = (o.Lo + o.Hi) / 2; string n = Share(o.Lo, o.Hi); float w = Wide(n, Hud.SansBold, 38), w2 = Wide("something goes wrong", Hud.Sans, 18); float x = p.X + up * 0.75f, y = p.Y - 40; Back(new Rect2(x - 14, y - 38, Mathf.Max(w, w2) + 28, 72), 0.66f); Text(new Vector2(x, y), n, Hud.SansBold, 38, Fear(mid)); Text(new Vector2(x, y + 25), "something goes wrong", Hud.Sans, 18, Pale with { A = 0.8f });
            }
            else if (!card || _t.Site != id) { var team = R.TeamAt(id); string sub = team != null ? team.Phase switch { TeamPhase.Descending => "on their way down", TeamPhase.Climbing => "on their way up", TeamPhase.Holding => "waiting it out", TeamPhase.Working => $"{Math.Max(1, team.Due - R.Today):0} days until they call", _ => "calling" } : R.StageOf(s) == Found.Trace ? "one more way of looking, and we can land" : s.Finds.Count == 0 ? "nothing more here" : ""; Tag(p + new Vector2(0, -up - (sub == "" ? 36 : 60)), R.SiteName(id), sub, Amber); }
        }
    }

    void Worlds(bool card)
    {
        for (int w = 0; w < 4; w++)
        {
            var b = _t.T.GetNodeOrNull<WorldBead>("world_" + w); if (b == null || !b.Visible || w == R.S.World) continue; if (_t.See(b.GlobalPosition) is not { } p || card && _card.HasPoint(p)) { b.Lift = 0; continue; } int k = w; bool on = Spot("world" + w, p, Px(b.GlobalPosition, b.Size * 1.5f), () => _t.ChooseWorld(k)); bool want = Jar >= 0 && R.WorldsFor((Want)Jar).Contains(w) && R.Filled((Want)Jar) == null; b.Lift = on || want || _t.Showing == SurveyTable.Card.World && _t.World == w ? 1 : 0;
            if (on && !(card && _t.World == w && _t.Showing == SurveyTable.Card.World)) { bool out_ = w == 3 && R.Run("harvester") != null; Tag(p + new Vector2(0, Px(b.GlobalPosition, b.Size * 1.2f) + 34), WorldName[w], w == 3 ? out_ ? $"The Harvester is there for {Math.Max(1, R.Run("harvester")!.Due - R.Today):0} more days" : "Mostly fuel" : "", Amber); }
        }
    }

    /// <summary>What waits for him elsewhere, one line each, at the left.</summary>
    void Strip(bool lens, bool held)
    {
        if (lens || held) return; float y = Size.Y * 0.36f; void Item(string id, string glyph, string text, Color c, Action act) { float w = Wide(text, Hud.SansBold, 21) + 74; var r = new Rect2(46, y - 26, w, 50); bool on = SpotBox(id, r, act); Back(r, on ? 0.78f : 0.52f, on); Glyph(glyph, new Vector2(76, y - 1), 28, on ? Amber : c); Text(new Vector2(104, y + 7), text, Hud.SansBold, 21, on ? Amber : Pale); y += 62; }
        int n = R.S.Samples.Count; if (n > 0 && _t.Bench != null) Item("bench", "Flask", n == 1 ? "A sample waits at the bench" : $"{n} samples wait at the bench", Amber, _t.GoBench); if (Expedition.I is { Open.Count: > 0 } ex) Item("job", "Mend", Expedition.NameOf[ex.Open[0]] + " needs hands", Pale, _t.Close); if (R.S.Leaving) return; if (R.FilledCount == 5) Item("allfive", "Home", "Take it home", Amber, _t.AskHome); else if (R.S.Landings > 2 && (R.FilledCount > 2 || R.S.WarnedEarly || !_t.MoreToDo)) Item("gohome", "Home", R.FilledCount == 0 ? "Go home" : $"Go home with {R.FilledCount} of the five", _t.MoreToDo ? Pale : Amber, _t.AskHome);
    }

    /// <summary>Two words beside what a newcomer has not tried yet, with a line down to it.</summary>
    void Hint()
    {
        if (_t.Next is not (SurveyTable.Hint.Look or SurveyTable.Hint.Craft)) return; bool look = _t.Next == SurveyTable.Hint.Look; if (look ? Lens >= 0 : Craft >= 0) return; var t = _t.T; var mid = Vector3.Zero; for (int i = 0; i < 4; i++) mid += (look ? t.Lenses[i].At.Origin : t.Berth(i).Origin) / 4; if (_t.See(t.GlobalTransform * mid) is not { } p) return;
        string words = look ? R.S.Worlds.Any(w => w.Passes.Count > 0) ? "Take another lens" : "Take a lens" : "Take a craft"; float w2 = Wide(words, Hud.SansBold, 25) + 40, k = Ease("hint", 1, 3, 0), up = Px(t.GlobalTransform * mid, look ? 0.30f : 0.36f); var o = new Vector2(Mathf.Clamp(p.X + (look ? -80 : 190), w2 / 2 + 30, Size.X - w2 / 2 - 30), p.Y - up * (look ? 1 : 0.62f)); var was = Alpha; Alpha = was * k;
        Path(new[] { o + new Vector2(look ? 24 : -w2 / 2, look ? 22 : 0), p + new Vector2(look ? 0 : Px(t.GlobalTransform * mid, 0.10f), -Px(t.GlobalTransform * mid, look ? 0.10f : 0.07f)) }, Amber with { A = 0.7f }, 1.6f); Back(new Rect2(o.X - w2 / 2, o.Y - 24, w2, 46), 0.72f, true); Text(new Vector2(o.X, o.Y + 8), words, Hud.SansBold, 25, Amber, HorizontalAlignment.Center); Alpha = was;
    }

    void RingWords()
    {
        var def = R.Data.Scans[(Scan)_t.Lens]; var c = R.ScanCost((Scan)_t.Lens); var m = Pad ? Size / 2 : GetViewport().GetMousePosition(); if (_t.Ring == Vector3.Zero) { Tag(new Vector2(Size.X / 2, Size.Y * 0.13f), def.Name, def.Gives, Amber); return; }
        int n = R.WouldLearn((Scan)_t.Lens, _t.Ring.X, _t.Ring.Y, _t.Ring.Z).Count(); var p = m + new Vector2(34, -46); p.X = Mathf.Min(p.X, Size.X - 260); Back(new Rect2(p.X - 12, p.Y - 20, 236, n > 0 ? 62 : 36), 0.55f); Cost(p, c.fuel, c.days, false, true); if (n > 0) Text(p + new Vector2(0, 34), n == 1 ? "crosses one trace" : $"crosses {n} traces", Hud.Sans, 19, Amber);
    }

    void Keys(List<(string key, string words)> parts, float x, float y)
    {
        float w = parts.Sum(q => (q.key == "" ? 0 : Mathf.Max(24, Wide(q.key, Hud.SansBold, 17) + 14) + 10) + Wide(q.words, Hud.Sans, 19) + 34) - 34; x -= w / 2; if (parts.Count > 0) Back(new Rect2(x - 20, y - 27, w + 40, 42), 0.58f); foreach (var (key, words) in parts) { if (key != "") { float k = Mathf.Max(24, Wide(key, Hud.SansBold, 17) + 14); KeyCap(new Vector2(x + k / 2, y - 6), key, Pale); x += k + 10; } x += Text(new Vector2(x, y), words, Hud.Sans, 19, Pale with { A = 0.85f }) + 34; } Alpha = _a;
    }

    void Foot(bool lens, bool held, bool card)
    {
        float y = Size.Y - 44, x = Size.X / 2; Alpha = _a * 0.9f; var parts = new List<(string key, string words)>(); string back = Pad ? Cap("cancel") : "Right button"; if (lens) { if (Pad) { parts.Add((Cap("steer"), "move the ring")); parts.Add(($"{Cap("prev")} {Cap("next")}", "turn it")); parts.Add((Cap("confirm"), "let it go")); } else { parts.Add(("", "Draw the ring across the globe and let go")); parts.Add(("Wheel", "turn it")); } parts.Add((back, "put it back")); } else if (held) { if (!card) parts.Add(("", "Set her down on a place")); parts.Add((back, "put her back")); } else if (!card) { if (R.S.Leaving) parts.Add(("", R.S.Teams.Count > 0 ? "Everyone is on their way up" : "Making ready to leave")); else if (R.S.HeadingFor < 0 && !Game.I.S.Flags.Contains("sv_turned")) parts.Add((Pad ? Cap("look") : "Drag", "turn the world")); if (R.Ahead().Any() && !D.Asked) parts.Add((Pad ? Cap("grab") : "Space", "let the days run")); parts.Add((Cap("leave"), "step back")); }
        Keys(parts, x, y);
        if (D.Rush) Glyph("Run", new Vector2(Size.X / 2, Size.Y - 92), 30, Amber);
    }

    // ---------------------------------------------------------------- over the small ground
    readonly List<(Vector2 at, string glyph, Color ink, float size, float strong)> _signs = new(); float _hurtA; static readonly Color Cold = new("#cfd8df");
    void Ground(TableGround g)
    {
        if (g.Waiting || g.Plan is not { } plan) { float wait = Ease("shaping", 1, 1.2f, 0); Alpha = _a * Mathf.Clamp(wait * 2 - 1, 0, 1); var o = new Vector2(Size.X / 2, Size.Y * 0.5f); Back(new Rect2(o.X - 190, o.Y - 30, 380, 58), 0.6f); Text(o + new Vector2(0, 8), "The place is taking shape", Hud.SansBold, 24, Amber, HorizontalAlignment.Center); return; }
        Alpha = _a * g.Show; float top = -Mathf.Pi / 2; Vector2? P(float x, float z, float over) => _t.See(g.On(x, z, over)); string Form(int id) { var f = plan.Spots.FirstOrDefault(s => s.Find.Id == id)?.Find; if (f == null) return ""; var n = R.Data.Forms[f.Form].Name; return char.ToUpper(n[0]) + n[1..]; } var last = g.Last; float fresh = Mathf.Clamp((2.6f - last.Age) * 3, 0, 1); var parts = new List<(string, string)>();
        void Clock_(Vector2 p, float r, float share, bool low) { Ring(p, r, Dim with { A = 0.35f }, 1.2f); Arc(p, r, top, top + Mathf.Tau * share, low ? Alert with { A = 0.7f + 0.3f * Mathf.Sin(Now * 9) } : Amber, 3.4f); }
        // what is there, good and bad: signs with their own dark ground, so that they can be read on ice as well as on ash
        void Sign(Vector2 at, string glyph, Color c, float size, float strong) { var was = Alpha; Alpha = was * strong; for (int i = 0; i < 3; i++) DrawCircle(at, size * (0.92f - i * 0.10f), Ink with { A = 0.26f * Alpha }, true, -1, true); Glyph(glyph, at, size, c, 2.0f); Alpha = was; }
        // a danger has its sign on the far edge of its ring, a find on the find; where two would lie on each other they make room
        var look = GetViewport().GetCamera3D().GlobalBasis.Z; var far_ = new Vector2(-look.X, -look.Z).Normalized(); _signs.Clear();
        foreach (var q in plan.Perils) if (q.Known) { float o = q.Kind == Hazard.Tide ? 0 : q.Round * 0.98f, x = q.X + far_.X * o, z = q.Z + far_.Y * o; plan.Keep(ref x, ref z, 0.97f); if (P(x, z, 0.012f) is not { } b) continue; bool now = q.Warn > 0 || q.Heat > 0.3f && q.Kind is Hazard.Vents or Hazard.Quakes or Hazard.Tide or Hazard.Storm; _signs.Add((b, q.Kind.ToString(), now ? Alert : Pale, 27, now ? 1 : 0.80f)); }
        foreach (var q in plan.Spots) if (q.Seen && g.Crawl?.Taken.Contains(q) != true && P(q.X, q.Z, 0.03f) is { } b) _signs.Add((b, q.Find.Form.ToString(), Amber, 25, 1));
        for (int k = 0; k < 6; k++) for (int i = 0; i < _signs.Count; i++) for (int j = i + 1; j < _signs.Count; j++) { var by = _signs[j].at - _signs[i].at; float l = by.Length(); if (l >= 44) continue; by = l < 1 ? new Vector2(1, 0) : by / l; by *= (44 - l) * 0.5f; _signs[i] = _signs[i] with { at = _signs[i].at - by }; _signs[j] = _signs[j] with { at = _signs[j].at + by }; }
        foreach (var (at, glyph, ink, size, strong) in _signs) Sign(at, glyph, ink, size, strong);
        if (g.Scout is { } s)
        {
            if (P(s.X, s.Z, 0.135f) is { } p) { Clock_(p, 50, s.Left / ScoutRun.Air, s.Left < 9); if (s.Shake > 0.25f) Tag(p + new Vector2(0, 64), "Rough air", "", Alert); }
            foreach (var q in plan.Spots) if (!q.Seen && s.Looked(q) is > 0.03f and var k && P(q.X, q.Z, 0.03f) is { } at) Arc(at, 24, top, top + Mathf.Tau * k, Pale, 2.6f);
            int n = s.Marked.Count; Tally(plan.Spots.Where(q => q.Seen).Select(q => q.Find.Form.ToString()).ToList(), plan.Perils.Where(q => q.Known).Select(q => q.Kind.ToString()).ToList()); parts.Add(Pad ? (Cap("steer"), "lead the light") : ("", "The light goes where you point")); parts.Add((Cap("leave"), n > 0 ? "call it back" : "give up"));
        }
        else if (g.Crawl is { } c)
        {
            if (P(c.X, c.Z, 0.02f) is { } p)
            {
                Clock_(p, 46, Mathf.Max(0, c.Left / CrawlRun.Charge), c.Left < 14); _hurtA = Mathf.Lerp(_hurtA, c.Harm, 0.12f); if (_hurtA > 0.01f) Arc(p, 39, top, top + Mathf.Tau * _hurtA, Alert, 3); if (c.Dig > 0.01f) Arc(p, 30, top, top + Mathf.Tau * c.Dig, Pale, 4); if (c.Cracks > 0.15f) Tag(p + new Vector2(0, 58), c.Cracks > 0.6f ? "Keep moving" : "The ice is cracking", "", Alert);
                if (plan.Perils.FirstOrDefault(q => q.Kind == Hazard.Quakes) is { } qk && (qk.Warn > 0.35f || qk.Heat > 0.1f)) Tag(p + new Vector2(0, 58), qk.Heat > 0.1f ? "Stand still" : "It is going to shake", "", Alert);
            }
            // what it carries, and when it is time
            float w = c.Cases * 62; var o = new Vector2(Size.X / 2 - w / 2, 58); Back(new Rect2(o.X - 16, o.Y - 14, w + 24, 66), 0.6f); for (int i = 0; i < c.Cases; i++) { var r = new Rect2(o.X + i * 62, o.Y, 50, 38); DrawRect(r, (i < c.Taken.Count ? Amber : Dim) with { A = 0.9f * Alpha }, false, 1.8f, true); if (i < c.Taken.Count) Glyph(c.Taken[i].Find.Form.ToString(), r.GetCenter(), 28, Amber); }
            float far = GroundPlan.Dist(c.X, c.Z, 0, 0) * 1.45f / c.Pace; if ((c.Taken.Count >= c.Cases || c.Left < far + 9) && !c.AtCraft && P(0, 0, 0.09f) is { } h) { float b = 0.65f + 0.35f * Mathf.Sin(Now * 6); var off = P(c.X, c.Z, 0.02f) is { } me && me.Y < h.Y + 10 && me.DistanceTo(h) < 150 ? new Vector2(0, 62) : new Vector2(0, -34); float hw = Wide("Bring it home", Hud.SansBold, 21); Back(new Rect2(h.X - hw / 2 - 12, h.Y + off.Y - 21, hw + 24, 32), 0.6f); Glyph("Home", h, 34, Amber with { A = b }, 2.2f); Text(h + off, "Bring it home", Hud.SansBold, 21, Amber with { A = b }, HorizontalAlignment.Center); }
            parts.Add(Pad ? (Cap("steer"), "lead it") : ("Hold", "it walks where you point")); parts.Add(("", "let go beside a find to take it")); parts.Add((Cap("leave"), "call it off"));
        }
        if (fresh > 0.01f)
        {
            Alpha = _a * g.Show * fresh; var spot = plan.Spots.FirstOrDefault(q => q.Find.Id == last.Id); var bad = plan.Perils.FirstOrDefault(q => (int)q.Kind == last.Id); switch (last.What)
            {
                case "find" or "took" when spot != null && P(spot.X, spot.Z, 0.085f) is { } p: Tag(p + new Vector2(0, -52), Form(last.Id), last.What == "took" ? "taken" : "", Amber); break;
                case "danger" when bad != null && P(bad.X, bad.Z, 0.10f) is { } p: { var n = R.Data.Hazards[bad.Kind].Name; Tag(p + new Vector2(0, -52), char.ToUpper(n[0]) + n[1..], "", Alert); break; }
                case "bitten": Low("Something took a bite out of it"); break; case "ice": Low("The ice broke under it"); break; case "hurt": Low("It is being hurt there"); break; case "full": Low(g.Crawl is { Cases: 1 } ? "The case is full" : "Both cases are full", false); break;
            }
        }
        Alpha = _a * g.Show; Keys2(parts);
    }
    void Low(string s, bool bad = true) { float w = Wide(s, Hud.SansBold, 25) + 44; Back(new Rect2(Size.X / 2 - w / 2, Size.Y * 0.80f - 30, w, 46), 0.72f); Text(new Vector2(Size.X / 2, Size.Y * 0.80f + 2), s, Hud.SansBold, 25, bad ? Alert : Amber, HorizontalAlignment.Center); }
    void Keys2(List<(string, string)> parts) => Keys(parts.Select(q => (key: q.Item1, words: q.Item2)).ToList(), Size.X / 2, Size.Y - 44);
    /// <summary>What has been found so far, as signs in a row: the good things and the bad ones.</summary>
    void Tally(List<string> good, List<string> bad)
    {
        int n = good.Count + bad.Count; if (n == 0) return; float w = n * 46 + (good.Count > 0 && bad.Count > 0 ? 20 : 0), x = Size.X / 2 - w / 2 + 23; Back(new Rect2(x - 37, 44, w + 28, 58), 0.6f); foreach (var f in good) { Glyph(f, new Vector2(x, 73), 30, Amber, 1.9f); x += 46; } if (good.Count > 0 && bad.Count > 0) { Line(new Vector2(x - 13, 54), new Vector2(x - 13, 92), Dim, 1.2f, 0); x += 20; } foreach (var f in bad) { Glyph(f, new Vector2(x, 73), 30, Alert, 1.9f); x += 46; }
    }

    /// <summary>Something is being done below, and there is no ground to show it on yet.</summary>
    void Doing(How how)
    {
        var o = new Vector2(Size.X / 2, Size.Y * 0.5f); float r = 74; Back(new Rect2(o.X - 230, o.Y - 128, 460, 256), 0.72f, true); Ring(o - new Vector2(0, 22), r, Dim, 2); Arc(o - new Vector2(0, 22), r, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * WorkShare, Amber, 3.4f); Glyph(how switch { How.Drone => "Drone", How.Crawler => "Crawler", _ => "Foot" }, o - new Vector2(0, 22), 62, Amber, 2.2f); Text(o + new Vector2(0, 98), how switch { How.Drone => "The scout is over it", How.Crawler => "The crawler goes where you send it", _ => "You are down there" }, Hud.Sans, 22, Pale, HorizontalAlignment.Center);
    }

    // ---------------------------------------------------------------- the card
    float _y; const float W = 560; float _x;
    void DrawCard()
    {
        // drawn twice: once to learn how tall it is
        _x = Size.X - W - 96; Alpha = 0; _y = 0; _dry = true; Body(); float h = _y + 26; _dry = false; float top = Mathf.Clamp(Size.Y * 0.47f - h / 2, 60, Size.Y - h - 90); _card = new Rect2(_x - 34, top - 30, W + 68, h + 34); Alpha = _a * _cardA; Back(_card, 0.80f, true);
        if (_t.Site != 0 && R.Site(_t.Site) is { } s && s.World == R.S.World && _t.Faces(s) > 0 && _t.See(_t.G.On(s.Lat, s.Lon, 0.02f)) is { } p) { var to = new Vector2(_card.Position.X, top + 12); if (to.X - p.X > 60) Path(new[] { p + new Vector2(Px(_t.G.On(s.Lat, s.Lon), 0.05f), 0), new Vector2(to.X - 34, to.Y), to }, Amber with { A = 0.7f }, 1.6f); }
        _y = top; Body(); Alpha = _a;
    }
    bool _dry; Vector2 P(float x = 0) => new(_x + x, _y);
    void Head(string s, string sub = "", Color? c = null) { Text(P() + new Vector2(0, 24), s, Hud.SansBold, 30, c ?? Amber); _y += 40; if (sub != "") { _y += Para(P(), sub, Hud.Sans, 20, W, Pale with { A = 0.85f }) + 8; } }
    void Gap(float g = 12) => _y += g;
    void Rule() { Line(P(), P(W), Amber with { A = 0.22f }, 1, 0); _y += 14; }
    void Row(string glyph, string words, Color c) { Glyph(glyph, P(15) + new Vector2(0, 15), 26, c); Text(P(44) + new Vector2(0, 22), words, Hud.Sans, 20, c); _y += 33; }
    /// <summary>One thing that can be done. The first one on a card is what Space does.</summary>
    void Do(string id, string glyph, string words, string note, Action act, string right = "", Color? rc = null, string under = "", float hold = 0)
    {
        float h = note == "" ? 50 : 68; var r = new Rect2(_x - 10, _y, W + 20, h); if (_main == "") _main = id; bool on = !_dry && SpotBox(id, r, act, hold); if (!_dry) { Back(r, on ? 0.95f : 0.35f, on); if (hold > 0 && HoldShare(id) is > 0 and var q) DrawRect(new Rect2(r.Position, new Vector2(r.Size.X * q, r.Size.Y)), Amber with { A = 0.18f * Alpha }, true); }
        var c = on ? Amber : Pale; Glyph(glyph, new Vector2(_x + 18, _y + h / 2), 30, c, 1.9f); Text(new Vector2(_x + 52, _y + (note == "" ? 32 : 29)), words, Hud.SansBold, 22, c); if (note != "") Text(new Vector2(_x + 52, _y + 54), note, Hud.Sans, 18, Pale with { A = 0.75f }); if (right != "") { Text(new Vector2(_x + W - 4, _y + (under == "" ? h / 2 + 9 : 30)), right, Hud.SansBold, 24, rc ?? Pale, HorizontalAlignment.Right); if (under != "") Text(new Vector2(_x + W - 4, _y + 54), under, Hud.Sans, 17, Pale with { A = 0.7f }, HorizontalAlignment.Right); } _y += h + 8;
    }

    void Body()
    {
        switch (_t.Showing)
        {
            case SurveyTable.Card.Site: SiteCard(); break; case SurveyTable.Card.Set: SetCard(); break; case SurveyTable.Card.Call: CallCard(); break; case SurveyTable.Card.Event: EventCard(); break; case SurveyTable.Card.World: WorldCard(); break; case SurveyTable.Card.Home: HomeCard(); break; case SurveyTable.Card.Fleet: FleetCard(); break; case SurveyTable.Card.Down: DownCard(); break;
        }
    }
    /// <summary>The signs of what could live there: bright when it is sure, faint when it is only possible.</summary>
    void Wants(SiteState s)
    {
        var l = Enum.GetValues<Want>().Select(w => (w, c: R.CouldFill(s, w))).Where(x => x.c != Could.No).ToList(); if (l.Count == 0) { Row("Cross", R.Holding(s.Kind) == null && s.TruthKnown ? "Nothing here would grow" : "Nothing that we need", Dim); return; } bool sure = l.Any(x => x.c == Could.Sure); float x = 0; foreach (var (w, c) in l) { Glyph("Want" + w, P(x + 20) + new Vector2(0, 22), 38, c == Could.Sure ? Amber : Amber with { A = 0.5f }, 2.1f); x += 56; }
        Text(P(x + 6) + new Vector2(0, 30), sure ? $"lives here{(R.Filled(l[0].w) != null ? ", and we have one" : "")}" : "might live here", Hud.Sans, 21, Pale); _y += 52;
    }
    void Dangers(Odds o, int most) { foreach (var r in o.Risks.Where(r => r.Hazard != null || r.Missing != null).Take(most)) { double mid = (r.Lo + r.Hi) / 2; if (r.Hazard is { } h) Row(h.ToString(), r.Text, mid >= 0.10 ? Alert : mid >= 0.04 ? Amber : Pale with { A = 0.75f }); else Row(r.Missing!.Value.ToString(), r.Text, Dim); } }

    void SiteCard()
    {
        if (R.Site(_t.Site) is not { } s) return; var team = R.TeamAt(s.Id); Head(R.SiteName(s.Id), s.TruthKnown ? R.Data.Truths[s.Truth].Learnt : "");
        if (s.Finds.Count == 0 && team == null) { Row("Cross", "There is nothing more here", Dim); return; } Wants(s); Rule(); var o = R.LookBefore(s, CraftFit.Standard); Dangers(o, 5); int good = s.Finds.Count(f => f.Marked); if (good > 0) Row("Flask", good == 1 ? "one find marked" : $"{good} finds marked", Pale); Gap(4);
        if (team != null) { Row("Standard", team.Phase switch { TeamPhase.Descending => "A crew is on its way down", TeamPhase.Climbing => "The crew is on its way up", TeamPhase.Holding => "The crew is waiting it out", _ => $"The crew calls in {Math.Max(1, team.Due - R.Today):0} days" }, Pale); return; }
        if (R.CanScout(s.Id).Ok) Do("scout", "Drone", "Fly the scout over it", "finds the dangers, marks what is good", _t.Scout, $"{R.C.ScoutFuel:0.#} fuel"); if (R.StageOf(s) == Found.Trace) Text(P() + new Vector2(0, 22), "One more way of looking, and we can land here", Hud.Sans, 19, Dim); else Text(P() + new Vector2(0, 22), R.Ready.Any() ? "Set a craft on it to go down" : "Every craft is away", Hud.Sans, 19, Dim); _y += 30;
    }
    void SetCard()
    {
        if (R.Site(_t.Site) is not { } s || R.CraftOf(_t.Held) is not { } c) return; var o = R.LookBefore(s, c.Fit); double mid = (o.Lo + o.Hi) / 2; Head(R.SiteName(s.Id), $"{R.Data.Fits[c.Fit].Name}: {R.Data.Fits[c.Fit].Note}"); Wants(s); Rule();
        Text(P() + new Vector2(0, 40), Share(o.Lo, o.Hi), Hud.SansBold, 42, Fear(mid)); Text(P() + new Vector2(0, 66), "something goes wrong", Hud.Sans, 18, Pale with { A = 0.8f }); Text(P(W * 0.55f) + new Vector2(0, 40), Share(o.FindLo, o.FindHi), Hud.SansBold, 42, Pale); Text(P(W * 0.55f) + new Vector2(0, 66), "they find something each time", Hud.Sans, 18, Pale with { A = 0.8f }); _y += 88; Dangers(o, 4); Gap(6);
        Do("crew", "Standard", "Send a crew", "", _t.SendCrew, $"{R.Data.Fits[c.Fit].Fuel:0.#} fuel", R.CanAfford(R.Data.Fits[c.Fit].Fuel) ? Pale : Alert); if (R.CanGoDown(s.Id, c.Id).Ok && Landfall.Worlds.Contains(s.World)) Do("self", "Foot", "Go down in her yourself", "from the hangar, starboard side", _t.GoDown); if (R.CanScout(s.Id).Ok) Do("scout", "Drone", "Fly the scout over it first", "", () => { _t.PutBack(); _t.Choose(s.Id); _t.Scout(); }, $"{R.C.ScoutFuel:0.#} fuel");
    }
    void Cases(TeamState t) { int all = R.Data.Fits[R.CraftOf(t.Craft)!.Fit].Cases; for (int i = 0; i < all; i++) { var r = new Rect2(_x + i * 52, _y + 2, 42, 30); DrawRect(r, (i < t.Finds.Count ? Amber : Dim) with { A = 0.9f * Alpha }, false, 1.6f, true); if (i < t.Finds.Count) Glyph(t.Finds[i].Form.ToString(), r.GetCenter(), 24, Amber); } Text(P(all * 52 + 10) + new Vector2(0, 24), t.Hurt ? "she is damaged" : t.Finds.Count == 0 ? "nothing in the cases yet" : "", Hud.Sans, 19, t.Hurt ? Alert : Dim); _y += 46; }
    void CallCard()
    {
        if (R.TeamAt(_t.Site) is not { Phase: TeamPhase.Calling } t || R.Site(t.Site) is not { } s) return; Head(R.SiteName(s.Id), t.News != "" ? t.News : "They are ready for your word.", t.BadNews ? Alert : null); Cases(t); Wants(s); Rule(); var o = R.LookNow(t); double mid = (o.Lo + o.Hi) / 2; Dangers(o, 3); Gap(4); bool more = s.Finds.Count > 0 && R.CasesLeft(t) > 0 && !R.S.Leaving;
        if (more) { Do("c0", "Push", "Once more", $"{Share(o.FindLo, o.FindHi)} they find something: {o.FindWhy}", () => _t.Order(Order.Push), Share(o.Lo, o.Hi), Fear(mid), "goes wrong"); if (R.CanGuide(t.Id).Ok) Do("c1", "Crawler", "Take them yourself", Landfall.Plays.Contains(How.Crawler) ? "through the crawler's eyes, two minutes" : "lead their crawler, a minute or so", _t.Guide); Do("c2", "Hold", "Wait", $"{R.C.Hold:0} days, and see", () => _t.Order(Order.Hold)); }
        double up = (o.LiftLo + o.LiftHi) / 2; Do("c3", "Lift", "Bring them up", more ? "" : s.Finds.Count == 0 ? "there is nothing more here" : "every case is full", () => _t.Order(Order.PullOut), up > 0.02 ? Share(o.LiftLo, o.LiftHi) : "", Fear(up), up > 0.02 ? "" : "");
    }
    void EventCard()
    {
        if (R.TeamAt(_t.Site) is not { Phase: TeamPhase.Deciding } t || R.Data.Event(t.Event) is not { } e) return; Head(R.SiteName(t.Site), e.Text); Gap(6); for (int i = 0; i < e.Choices.Count; i++) { var c = e.Choices[i]; int k = i; double r = R.ChoiceRisk(c, t); bool help = R.Helped(c, t); Do("c" + i, i == 0 ? "Push" : c.Safe ? "Home" : "Unknown", c.Label, c.Note, () => _t.Decide(k), r > 0.005 ? $"{r * 100:0}%" : "", Fear(r), r > 0.005 ? help ? "goes wrong, less for what we know" : "goes wrong" : ""); }
    }
    void FleetCard()
    {
        if (R.S.Runs.FirstOrDefault(r => r.Event != "") is not { } run || R.Data.Event(run.Event) is not { } e) return; Head(run.Who == "harvester" ? "The Harvester" : "The Forge", e.Text); Gap(6); for (int i = 0; i < e.Choices.Count; i++) { var c = e.Choices[i]; int k = i; double r = R.ChoiceRisk(c, null); Do("c" + i, c.Safe ? "Home" : "Push", c.Label, c.Note, () => _t.DecideFleet(k), r > 0.005 ? $"{r * 100:0}%" : "", Fear(r)); }
    }
    void WorldCard()
    {
        int w = _t.World; Head(WorldName[w], w switch { 0 => "Warm seas, low hills, and weather that never stops.", 1 => "Ice from end to end, and an ocean under it.", 2 => "One side always burning. The edge is only ash.", _ => "Nowhere to stand. The top of it is mostly fuel." });
        if (w == 3) { if (R.Run("harvester") is { } h) { Row("Harvester", $"The Harvester is back in {Math.Max(1, h.Due - R.Today):0} days", Pale); return; } if (R.S.Harvests >= R.C.HarvestRuns) { Row("Harvester", "Her scoops are worn through", Dim); return; } Do("harvest", "Harvester", "Send the Harvester", $"back in {R.HarvestTime:0} days", _t.Harvest, $"+{R.C.HarvestFuel:0} fuel", Amber); return; }
        var l = R.Data.Kinds.Where(k => k.World == w).Select(k => k.Want).Distinct().ToList(); float x = 0; foreach (var q in l) { bool f = R.Filled(q) != null; Glyph("Want" + q, P(x + 20) + new Vector2(0, 22), 38, f ? Dim : Amber, 2.1f); x += 56; } Text(P(x + 6) + new Vector2(0, 30), l.All(q => R.Filled(q) != null) ? "we have what lives there" : "could live there", Hud.Sans, 21, Pale); _y += 58; if (R.Passage(R.S.World, w) is not { } p) return;
        if (R.S.Teams.Count > 0) { Text(P() + new Vector2(0, 20), "Whoever is down here now has further to climb", Hud.Sans, 19, Dim); _y += 34; } Do("go", "Ship", "Take the ship there", "", _t.Travel, $"{p.Fuel:0.#} fuel, {p.Days:0} days", R.CanAfford(p.Fuel) ? Pale : Alert);
    }
    void HomeCard()
    {
        int n = R.FilledCount; Head("Go home?", n == 5 ? "All five places are filled." : n == 0 ? "The table is empty." : $"{n} of the five places {(n == 1 ? "is" : "are")} filled. The gate stays open for {R.DaysLeft:0} more days."); if (R.S.Teams.Count > 0) { Row("Lift", R.S.Teams.Count == 1 ? "One crew is brought up with what it has" : $"{R.S.Teams.Count} crews are brought up with what they have", Pale); } Gap(4); Do("stay", "Hold", "Stay a while longer", "", _t.Shut); Do("home", "Home", "Take it home", "hold it down", _t.GoHome, "", null, "", 1.1f);
    }
    void DownCard() { if (_t.Report is not { } r) return; Head(r.title, r.text); foreach (var (g, w) in r.rows) Row(g, w, g == "Flask" ? Amber : Pale); Gap(6); Do("ok", "Tick", "Good", "", _t.Shut); }
}
