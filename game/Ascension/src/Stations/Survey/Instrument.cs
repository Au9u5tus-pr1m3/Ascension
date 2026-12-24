using Godot;

namespace Ascension;

/// <summary>
/// A sheet of fine amber lines over the view. Base for the survey and the lab.
/// Everything is redrawn each frame. Whatever can be pressed is named as it is drawn, and mouse, keys
/// and controller all move the same focus over those names, so nothing works on one and not another (UI-40).
/// </summary>
public abstract partial class Instrument : Control
{
    sealed record Hot(string Id, Vector2 At, float Reach, Vector2 Half, Action Do, float Hold, bool Quiet);
    readonly List<Hot> _hots = new(); readonly Dictionary<string, float> _ease = new(); readonly HashSet<string> _touched = new();
    protected static readonly Color Amber = Hud.Amber, Pale = Hud.Pale, Dim = Hud.Dim, Alert = Hud.Alert, Ink = new(0.02f, 0.016f, 0.012f);
    /// <summary>What the pointer or the stick is on, or empty.</summary>
    public string Focus { get; protected set; } = "";
    /// <summary>Words drawn in the last frame, not counting what somebody is saying (UI-11).</summary>
    public int Words { get; private set; }
    /// <summary>True when the player last used a controller.</summary>
    public static bool Pad => Pads.On;
    public bool Live = true;
    protected float Now, Delta; float _held; string _holding = ""; bool _mouse = true; int _count; double _repeat; float _alpha = 1;
    /// <summary>Multiplies the strength of everything drawn after it is set.</summary>
    protected float Alpha { get => _alpha; set => _alpha = Mathf.Clamp(value, 0, 1); }

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; ProcessPriority = 600; }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseMotion m && m.Relative.LengthSquared() > 0.4f && !Pad || e is InputEventMouseButton) _mouse = true;
        else if (e is InputEventJoypadButton || e is InputEventJoypadMotion j && Mathf.Abs(j.AxisValue) > 0.5f) _mouse = false;
        else if (e is InputEventKey { Pressed: true } k)
        {
            int n = k.PhysicalKeycode switch { Key.Key1 or Key.Kp1 => 1, Key.Key2 or Key.Kp2 => 2, Key.Key3 or Key.Kp3 => 3, Key.Key4 or Key.Kp4 => 4, _ => 0 };
            if (n > 0 && Live && IsVisibleInTree()) Digit(n);
        }
    }
    /// <summary>A number key was pressed.</summary>
    protected virtual void Digit(int n) { }
    /// <summary>The screen's own work each frame, before drawing.</summary>
    protected virtual void Think(float d) { }
    /// <summary>Draw everything.</summary>
    protected abstract void Paint();

    public override void _Process(double delta)
    {
        Delta = (float)Math.Min(delta, 0.1); Now += Delta; if (!IsVisibleInTree()) return;
        if (Live) Steer(); Think(Delta); QueueRedraw();
    }

    public override void _Draw() { _hots.Clear(); _count = 0; _alpha = 1; Paint(); Short(); Words = _count; foreach (var k in _ease.Keys.Where(k => !_touched.Contains(k)).ToArray()) _ease.Remove(k); _touched.Clear(); }

    string _short = ""; float _shortT;
    /// <summary>Somebody let go too soon of a thing that has to be held: say so, beside it.</summary>
    void Short()
    {
        _shortT -= Delta; if (_shortT <= 0 || _hots.FirstOrDefault(h => h.Id == _short) is not { } q) return; _alpha = Mathf.Clamp(_shortT * 3, 0, 1); const string say = "hold it down"; float w = Wide(say, Hud.SansBold, 20) + 24, x = Mathf.Clamp(q.At.X, w / 2 + 12, Size.X - w / 2 - 12), y = q.At.Y - (q.Half == Vector2.Zero ? q.Reach + 12 : q.Half.Y + 16);
        Plate(new Rect2(x - w / 2, y - 22, w, 32), 0.72f); Text(new Vector2(x, y), say, Hud.SansBold, 20, Amber, HorizontalAlignment.Center);
    }

    // ---------------------------------------------------------------- focus
    static bool Down(string a) => Input.IsActionPressed(a);
    bool Pressing => Down("use") || Down("confirm") && (!_mouse || SpaceFires) || (_mouse && Down("grab"));
    bool Pressed => Input.IsActionJustPressed(Nm.Of("confirm")) && (!_mouse || SpaceFires) || (_mouse && Input.IsActionJustPressed(Nm.Of("grab")));
    /// <summary>False where the space bar has another use while the mouse is in hand.</summary>
    protected virtual bool SpaceFires => true;

    void Steer()
    {
        var was = Focus; if (Pad) _mouse = false;
        // with a tool in his hand the stick and A belong to the tool. What he stood on before has the focus again when he puts it back
        if (Pad && Captured) { Focus = ""; _held = 0; _holding = ""; return; }
        if (_mouse)
        {
            var m = GetViewport().GetMousePosition(); Hot? best = null; float d0 = float.MaxValue;
            foreach (var h in _hots) { float d = Away(h, m); if (d <= h.Reach && d < d0) { d0 = d; best = h; } }
            Focus = best?.Id ?? "";
        }
        var step = new Vector2(Edge("right") - Edge("left"), Edge("back") - Edge("fwd"));
        var lean = Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")); _repeat -= Delta; if (lean.Length() < 0.4f) _repeat = 0.42; else if (_repeat <= 0) { step = lean; _repeat = 0.16; }
        if (Pad) step = Turning ? Pads.StepLeft : Pads.Flick;
        if (step != Vector2.Zero && !Captured) { _mouse = false; Move(step.Normalized()); }
        if (!_mouse && _hots.Count > 0 && _hots.All(h => h.Id != Focus)) Focus = _hots.FirstOrDefault(h => h.Id == _kept)?.Id ?? First()?.Id ?? "";
        if (Focus != "") _kept = Focus; if (Focus != was) { _held = 0; if (Focus != "" && _hots.FirstOrDefault(h => h.Id == Focus) is { Quiet: false }) Sfx.I.Play("ui_tick", -17, 1f, "Ui"); }
        var on = _hots.FirstOrDefault(h => h.Id == Focus);
        if (on == null) { _held = 0; _holding = ""; return; }
        if (Pressed) { if (on.Hold <= 0) { Fire(on); return; } _holding = on.Id; _held = 0; }
        if (_holding == on.Id && Pressing) { _held += Delta; if (_held >= on.Hold) { _held = 0; _holding = ""; _shortT = 0; Fire(on); } } else { if (_holding == on.Id && on.Hold > 0) { _short = on.Id; _shortT = 1.8f; } _held = 0; _holding = ""; }
    }
    string _kept = "";
    /// <summary>True where the right stick turns something, so that only the left one and the cross step from thing to thing.</summary>
    protected virtual bool Turning => false;
    /// <summary>True while the screen is using the stick for something else.</summary>
    protected virtual bool Captured => false;
    static float Edge(string a) => Input.IsActionJustPressed(a) ? 1 : 0;
    static float Away(Hot h, Vector2 p) { if (h.Half == Vector2.Zero) return p.DistanceTo(h.At); var q = (p - h.At).Abs() - h.Half; return q.X <= 0 && q.Y <= 0 ? 0 : new Vector2(Mathf.Max(q.X, 0), Mathf.Max(q.Y, 0)).Length() + (h.Reach > 0 ? 0 : 1e6f); }
    Hot? First() => _hots.FirstOrDefault(h => h.Id == Prefer) ?? _hots.MinBy(h => h.At.DistanceSquaredTo(Size * 0.5f));
    /// <summary>What the stick should start on when nothing has the focus.</summary>
    protected virtual string Prefer => "";
    void Move(Vector2 dir) { if (Beside(Focus, dir) is { } h) Focus = h.Id; }
    /// <summary>What a push that way leads to from there.</summary>
    Hot? Beside(string id, Vector2 dir)
    {
        var from = _hots.FirstOrDefault(h => h.Id == id)?.At ?? Size * 0.5f; Hot? best = null; float low = float.MaxValue;
        foreach (var h in _hots) { if (h.Id == id) continue; var v = h.At - from; float len = v.Length(); if (len < 1) continue; float dot = v.Dot(dir) / len; if (dot < 0.3f) continue; float cost = len * (1 + 3.4f * (1 - dot)); if (cost < low) { low = cost; best = h; } }
        return best;
    }
    /// <summary>For tests: every thing the stick can get to from here, with the first push of the shortest way to it.</summary>
    public Dictionary<string, Vector2> Ways()
    {
        var way = new Dictionary<string, Vector2>(); string start = _hots.Any(h => h.Id == Focus) ? Focus : First()?.Id ?? ""; if (start == "") return way; way[start] = Vector2.Zero; var next = new Queue<string>(); next.Enqueue(start);
        while (next.Count > 0) { var at = next.Dequeue(); for (int i = 0; i < 8; i++) { var dir = Vector2.Right.Rotated(i * Mathf.Pi / 4); if (Beside(at, dir) is { } h && !way.ContainsKey(h.Id)) { way[h.Id] = way[at] == Vector2.Zero ? dir : way[at]; next.Enqueue(h.Id); } } } return way;
    }
    void Fire(Hot h) { if (Rings(h.Id)) Sfx.I.Play("ui_select", -10, 1f, "Ui"); h.Do(); }
    /// <summary>False for things that make a sound of their own when they are taken hold of.</summary>
    protected virtual bool Rings(string id) => true;
    /// <summary>Press something by name, for keys with their own shortcut and for scripted playthroughs.</summary>
    public bool Press(string id) { var h = _hots.FirstOrDefault(x => x.Id == id); if (h == null) return false; Focus = id; Fire(h); return true; }
    /// <summary>Where something that can be pressed is drawn.</summary>
    public Vector2? Where(string id) => _hots.FirstOrDefault(h => h.Id == id)?.At;
    public bool Offers(string id) => _hots.Any(h => h.Id == id);
    /// <summary>Everything that can be pressed now.</summary>
    public IEnumerable<string> Offered => _hots.Select(h => h.Id);
    public void PointAt(string id) { _mouse = false; Focus = id; }

    /// <summary>Name something that can be pressed. Returns true when it has the focus.</summary>
    protected bool Spot(string id, Vector2 at, float reach, Action act, float hold = 0, bool quiet = false) { _hots.Add(new Hot(id, at, reach, Vector2.Zero, act, hold, quiet)); return Focus == id; }
    protected bool SpotBox(string id, Rect2 r, Action act, float hold = 0) { _hots.Add(new Hot(id, r.GetCenter(), 0, r.Size * 0.5f, act, hold, false)); return Focus == id; }
    /// <summary>0 to 1: how far a press-and-hold has got.</summary>
    protected float HoldShare(string id) => _holding == id && _hots.FirstOrDefault(h => h.Id == id) is { Hold: > 0 } h ? Mathf.Clamp(_held / h.Hold, 0, 1) : 0;

    /// <summary>A value that slides towards its target, remembered by name.</summary>
    protected float Ease(string key, float to, float speed = 9, float from = float.NaN)
    {
        _touched.Add(key); if (!_ease.TryGetValue(key, out var v)) v = float.IsNaN(from) ? to : from;
        v = Mathf.Lerp(v, to, 1 - Mathf.Exp(-Delta * speed)); if (Mathf.Abs(v - to) < 0.0005f) v = to; _ease[key] = v; return v;
    }

    // ---------------------------------------------------------------- lines
    Color A(Color c) => c with { A = c.A * _alpha };
    static Color Under(float a) => new(0, 0, 0, a);
    protected void Line(Vector2 a, Vector2 b, Color c, float w = 1.6f, float under = 0.5f) { if (under > 0) DrawLine(a, b, A(Under(under * c.A)), w + 3f, true); DrawLine(a, b, A(c), w, true); }
    protected void Arc(Vector2 o, float r, float from, float to, Color c, float w = 1.6f, float under = 0.5f)
    {
        if (Mathf.Abs(to - from) < 0.004f || r < 0.5f) return; int n = Math.Max(4, (int)(Mathf.Abs(to - from) * Mathf.Sqrt(r) * 2.2f) + 3);
        if (under > 0) DrawArc(o, r, from, to, n, A(Under(under * c.A)), w + 3f, true); DrawArc(o, r, from, to, n, A(c), w, true);
    }
    protected void Ring(Vector2 o, float r, Color c, float w = 1.6f, float under = 0.5f) => Arc(o, r, 0, Mathf.Tau, c, w, under);
    protected void Dot(Vector2 o, float r, Color c, float under = 0.5f) { if (under > 0) DrawCircle(o, r + 1.6f, A(Under(under * c.A)), true, -1, true); DrawCircle(o, r, A(c), true, -1, true); }
    protected void Path(Vector2[] p, Color c, float w = 1.6f, float under = 0.5f) { if (p.Length < 2) return; if (under > 0) DrawPolyline(p, A(Under(under * c.A)), w + 3f, true); DrawPolyline(p, A(c), w, true); }
    protected void Fill(Vector2[] p, Color c) { if (p.Length >= 3) DrawColoredPolygon(p, A(c)); }
    protected void Plate(Rect2 r, float strength = 0.62f) => DrawRect(r, A(Ink with { A = strength }), true);
    StyleBoxFlat? _box;
    /// <summary>A dark backing with soft corners, so that words can be read over anything.</summary>
    protected void Back(Rect2 r, float a, bool edge = false) { _box ??= new StyleBoxFlat { ShadowSize = 10, ShadowColor = new Color(0, 0, 0, 0.35f) }; _box.SetCornerRadiusAll(7); _box.SetBorderWidthAll(edge ? 1 : 0); _box.BorderColor = Amber with { A = 0.22f * Alpha }; _box.BgColor = new Color(0.014f, 0.012f, 0.010f, a * Alpha); _box.ShadowColor = new Color(0, 0, 0, 0.35f * Alpha); DrawStyleBox(_box, r); }
    /// <summary>Short ticks round part of a circle.</summary>
    protected void Ticks(Vector2 o, float r, float from, float to, int n, float len, Color c, float w = 1.2f) { for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(from, to, i / (float)n); var d = Vector2.FromAngle(a); Line(o + d * r, o + d * (r + len), c, w, 0.35f); } }
    /// <summary>A soft pool of light behind something.</summary>
    protected void Bloom(Vector2 o, float r, Color c, float strength) { for (int i = 5; i >= 1; i--) DrawCircle(o, r * i / 5f, A(c with { A = strength * 0.16f }), true, -1, true); }

    // ---------------------------------------------------------------- words
    static int CountWords(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetter));
    protected static float Wide(string s, Font f, int size) => f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    /// <summary>One line of text. <paramref name="at"/> is the left, middle or right end of its baseline.</summary>
    protected float Text(Vector2 at, string s, Font f, int size, Color c, HorizontalAlignment al = HorizontalAlignment.Left, bool counts = true)
    {
        if (s == "") return 0; float w = Wide(s, f, size); if (al == HorizontalAlignment.Center) at.X -= w / 2; else if (al == HorizontalAlignment.Right) at.X -= w; if (counts && c.A * _alpha > 0.2f) _count += CountWords(s);
        DrawStringOutline(f, at, s, HorizontalAlignment.Left, -1, size, 7, A(Under(0.55f * c.A))); DrawString(f, at, s, HorizontalAlignment.Left, -1, size, A(c)); return w;
    }
    protected static float Tall(string s, Font f, int size, float width) => s == "" ? 0 : f.GetMultilineStringSize(s, HorizontalAlignment.Left, width, size).Y;
    /// <summary>Text that wraps. <paramref name="at"/> is the top left corner. Returns its height.</summary>
    protected float Para(Vector2 at, string s, Font f, int size, float width, Color c, bool counts = true)
    {
        if (s == "") return 0; if (counts) _count += CountWords(s); var p = at + new Vector2(0, f.GetAscent(size));
        DrawMultilineStringOutline(f, p, s, HorizontalAlignment.Left, width, size, -1, 7, A(Under(0.5f * c.A))); DrawMultilineString(f, p, s, HorizontalAlignment.Left, width, size, -1, A(c)); return Tall(s, f, size, width);
    }
    /// <summary>The key or button for an action, as printed on the device in hand (UI-40).</summary>
    protected static string Cap(string action) => Pads.Cap(action);
    protected float CapWide(string s) => Mathf.Max(24, Wide(s, Hud.SansBold, 17) + 14);
    protected void KeyCap(Vector2 mid, string s, Color c) { float w = CapWide(s); var r = new Rect2(mid - new Vector2(w / 2, 13), new Vector2(w, 26)); DrawRect(r, A(Ink with { A = 0.7f }), true); DrawRect(r, A(c with { A = c.A * 0.8f }), false, 1.4f, true); Text(mid + new Vector2(0, 6), s, Hud.SansBold, 17, c, HorizontalAlignment.Center, false); }

    protected void Glyph(string name, Vector2 at, float size, Color c, float w = 1.7f, float under = 0.5f) => Glyphs.Draw(this, name, at, size, A(c), w, under * _alpha * c.A);
}

/// <summary>Small line drawings, written as strokes in a square from -1 to 1. A tilde makes a stroke smooth, o is a circle, a full stop is a dot.</summary>
public static class Glyphs
{
    static readonly Dictionary<string, string> Source = new()
    {
        // passes
        ["Atmosphere"] = "~-.92,-.22 -.2,-.22 .34,-.22 .58,-.46 .40,-.74 .13,-.62|~-.92,.12 .0,.12 .60,.12 .88,-.10 .76,-.38 .60,-.36|~-.92,.46 -.1,.46 .26,.46 .48,.68 .30,.90 .08,.78",
        ["Heat"] = "~0,.9 -.55,.6 -.6,.1 -.2,-.3 -.15,-.9 .3,-.45 .6,.1 .55,.6 0,.9|~0,.9 -.2,.6 0,.2 .2,.6 0,.9",
        ["Radio"] = ".0,-.80,.13|~-.34,-.44 0,-.28 .34,-.44|~-.62,-.12 0,.14 .62,-.12|~-.90,.22 0,.56 .90,.22|-.7,.86 -.3,.86|-.1,.86 .1,.86|.3,.86 .7,.86",
        ["Night"] = "~.35,-.85 -.35,-.75 -.85,-.1 -.6,.6 .05,.88 .7,.55 .1,.4 -.12,-.2 .35,-.85|..55,-.35,.09|..82,.1,.07",
        // what the five places in the Grove ask for
        ["WantWater"] = "~0,-.92 -.36,-.32 -.56,.14 -.50,.56 -.26,.82 0,.90 .26,.82 .50,.56 .56,.14 .36,-.32 0,-.92|~-.30,.28 -.24,.52 -.02,.64",
        ["WantLight"] = "o0,0,.36|0,-.58 0,-.93|.41,-.41 .66,-.66|.58,0 .93,0|.41,.41 .66,.66|0,.58 0,.93|-.41,.41 -.66,.66|-.58,0 -.93,0|-.41,-.41 -.66,-.66",
        ["WantHeat"] = "~0,.9 -.55,.6 -.6,.1 -.2,-.3 -.15,-.9 .3,-.45 .6,.1 .55,.6 0,.9|~0,.9 -.2,.6 0,.2 .2,.6 0,.9",
        ["WantDepth"] = "-.86,-.66 -.30,-.66|.30,-.66 .86,-.66|0,-.66 0,.84|-.40,.42 0,.84 .40,.42",
        ["WantDark"] = "~.30,-.88 -.38,-.76 -.86,-.12 -.64,.58 .02,.90 .72,.56 .10,.40 -.14,-.20 .30,-.88",
        // the table's own signs
        ["Tank"] = "~-.44,-.52 -.36,-.84 0,-.94 .36,-.84 .44,-.52|~-.44,.52 -.36,.84 0,.94 .36,.84 .44,.52|-.44,-.52 -.44,.52|.44,-.52 .44,.52|~-.44,.04 -.22,-.07 0,.04 .22,.15 .44,.04",
        ["Hours"] = "-.60,-.92 .60,-.92|-.60,.92 .60,.92|~-.46,-.92 -.42,-.50 -.07,0 -.42,.50 -.46,.92|~.46,-.92 .42,-.50 .07,0 .42,.50 .46,.92|.0,.64,.13",
        ["Drone"] = "o-.62,-.40,.27|o.62,-.40,.27|-.42,-.24 -.20,-.02|.42,-.24 .20,-.02|~-.26,-.02 0,-.16 .26,-.02 .20,.24 -.20,.24 -.26,-.02|~-.40,.92 0,.42 .40,.92",
        ["Crawler"] = "~-.42,-.08 0,-.42 .42,-.08 .30,.20 -.30,.20 -.42,-.08|-.40,0 -.74,-.22 -.92,.62|.40,0 .74,-.22 .92,.62|-.24,.18 -.48,.14 -.54,.76|.24,.18 .48,.14 .54,.76|.0,-.10,.09",
        ["Foot"] = "o0,-.72,.17|0,-.50 0,.10|0,.10 -.28,.90|0,.10 .30,.90|~-.44,-.02 -.22,-.32 0,-.38 .24,-.30 .46,0",
        ["Flask"] = "-.26,-.92 .26,-.92|-.16,-.92 -.16,-.30 -.62,.62|.16,-.92 .16,-.30 .62,.62|~-.62,.62 -.60,.84 -.40,.90 .40,.90 .60,.84 .62,.62|-.42,.26 .42,.26",
        ["Star"] = "o0,0,.22|0,-.40 0,-.95|.28,-.28 .52,-.52|.40,0 .95,0|.28,.28 .52,.52|0,.40 0,.95|-.28,.28 -.52,.52|-.40,0 -.95,0|-.28,-.28 -.52,-.52",
        // dangers
        ["Storm"] = "~.1,-.1 .3,.15 0,.35 -.35,.1 -.2,-.4 .35,-.5 .75,-.1|~-.1,.1 -.3,-.15 0,-.35 .35,-.1 .2,.4 -.35,.5 -.75,.1|~.75,-.1 .85,.3 .6,.7|~-.75,.1 -.85,-.3 -.6,-.7",
        ["Tide"] = "~-.95,.5 -.6,.25 -.3,.5 0,.25 .3,.5 .6,.25 .95,.5|~-.8,.0 -.4,-.55 .15,-.65 .5,-.3 .3,0 .05,-.15 .2,-.3|~-.95,.85 -.6,.6 -.3,.85 0,.6 .3,.85 .6,.6 .95,.85",
        ["ThinIce"] = "-.95,-.2 .95,-.2|-.1,-.2 .1,.1 -.2,.35 .05,.6 -.1,.95|.1,.1 .5,.3 .45,.6|-.2,.35 -.6,.45|-.5,-.55 .5,-.55",
        ["Vents"] = "-.9,.8 -.35,.8 -.15,.35|.9,.8 .35,.8 .15,.35|~0,.2 -.2,-.05 .15,-.35 -.1,-.65 .1,-.95|~-.4,.0 -.55,-.25 -.3,-.5|~.4,.0 .55,-.25 .3,-.5",
        ["Toxins"] = "~0,-.9 -.5,-.1 -.55,.4 0,.85 .55,.4 .5,-.1 0,-.9|-.2,.1 .2,.5|.2,.1 -.2,.5",
        ["Quakes"] = "-.95,.1 -.55,.1 -.38,-.35 -.12,.75 .12,-.85 .36,.45 .52,.1 .95,.1",
        ["Animals"] = "~-.95,.55 -.6,-.1 0,-.45 .55,-.2 .8,.25 .95,.05|~-.35,-.3 -.15,-.8 .1,-.42|.-.62,.22,.08|-.95,.75 .95,.75",
        ["Dust"] = ".-.7,-.4,.1|.-.2,-.6,.08|..35,-.45,.11|..8,-.55,.07|.-.85,.1,.07|.-.35,-.05,.1|..15,.05,.08|..6,-.05,.1|.-.6,.5,.09|.-.05,.45,.11|..45,.55,.08|..85,.4,.09",
        ["Cold"] = "0,-.95 0,.95|-.82,-.48 .82,.48|-.82,.48 .82,-.48|-.2,-.75 0,-.52 .2,-.75|-.2,.75 0,.52 .2,.75",
        // forms of life
        ["Spore"] = "o0,0,.3|.-.6,-.5,.11|..62,-.42,.1|..5,.62,.12|.-.55,.55,.1|.0,-.85,.08|..9,.15,.07|.-.92,.05,.07",
        ["Film"] = "~-.9,-.2 -.45,-.55 0,-.2 .45,.1 .9,-.25|~-.9,.35 -.45,0 0,.35 .45,.65 .9,.3|-.9,-.2 -.9,.35|.9,-.25 .9,.3",
        ["Shell"] = "~0,.8 -.75,.2 -.7,-.45 0,-.8 .7,-.45 .75,.2 0,.8|0,.8 -.35,-.7|0,.8 0,-.8|0,.8 .35,-.7",
        ["Seed"] = "~0,-.9 -.55,-.2 -.4,.55 0,.9 .4,.55 .55,-.2 0,-.9|~0,-.55 .12,0 0,.6",
        ["Swimmer"] = "~-.9,0 -.35,-.45 .3,-.3 .62,0 .3,.3 -.35,.45 -.9,0|.6,0 .95,-.42|.6,0 .95,.42|.-.5,-.06,.09",
        ["Frond"] = "~-.1,.95 0,.3 .05,-.3 .3,-.9|~.0,.3 -.45,.1 -.7,.25|~.02,.0 .5,-.1 .75,.1|~.05,-.3 -.35,-.5 -.6,-.4|~.15,-.6 .5,-.7 .7,-.55",
        ["Crystal"] = "0,-.95 .5,-.35 .5,.4 0,.95 -.5,.4 -.5,-.35 0,-.95|-.5,-.35 0,-.1 .5,-.35|0,-.1 0,.95",
        ["Thread"] = "~-.9,.5 -.4,.6 .1,.2 .3,-.35 0,-.65 -.3,-.35 -.1,.2 .4,.6 .9,.5",
        ["Lantern"] = "~-.6,.1 -.55,-.5 0,-.9 .55,-.5 .6,.1|~-.6,.1 -.3,.25 0,.1 .3,.25 .6,.1|~-.35,.25 -.45,.6 -.3,.95|~0,.2 .08,.6 -.05,.95|~.35,.25 .45,.6 .3,.95",
        // craft
        ["Standard"] = "0,-.85 .5,.25 -.5,.25 0,-.85|-.5,.25 -.8,.8|.5,.25 .8,.8|0,.25 0,.6",
        ["Armoured"] = "0,-.95 .62,.3 -.62,.3 0,-.95|0,-.5 .32,.1 -.32,.1 0,-.5|-.62,.3 -.85,.85|.62,.3 .85,.85",
        ["DeepSampler"] = "0,-.95 .45,-.05 -.45,-.05 0,-.95|-.45,-.05 -.75,.4|.45,-.05 .75,.4|0,-.05 0,.95|-.18,.7 0,.95 .18,.7",
        ["LongStay"] = "~-.5,.2 -.5,-.35 0,-.75 .5,-.35 .5,.2|-.5,.2 .5,.2|-.5,.2 -.8,.8|.5,.2 .8,.8|-.2,.2 -.2,-.1 .2,-.1 .2,.2",
        // the fleet
        ["Harvester"] = "-.9,-.5 -.2,-.2 .9,-.2 .9,.2 -.2,.2 -.9,.5|-.9,-.5 -.9,.5|.3,-.2 .3,.2",
        ["Forge"] = "-.45,-.75 .45,-.75 .85,0 .45,.75 -.45,.75 -.85,0 -.45,-.75|-.3,0 .3,0|0,-.3 0,.3",
        ["Fuel"] = "~0,-.9 -.5,-.1 -.5,.45 0,.85 .5,.45 .5,-.1 0,-.9",
        ["Metal"] = "-.8,.4 -.35,-.45 .35,-.45 .8,.4 -.8,.4|-.35,-.45 -.1,-.7 .6,-.7 .35,-.45|.6,-.7 .95,.1 .8,.4",
        ["Gate"] = "o0,0,.85|o0,0,.55", ["Ship"] = "0,-.95 .35,.1 .8,.5 .3,.45 0,.85 -.3,.45 -.8,.5 -.35,.1 0,-.95", ["Lost"] = "-.7,-.7 .7,.7|.7,-.7 -.7,.7", ["Run"] = "-.75,-.6 -.05,0 -.75,.6|.05,-.6 .75,0 .05,.6",
        ["Tick"] = "-.7,.05 -.2,.6 .75,-.6", ["Cross"] = "-.55,-.55 .55,.55|.55,-.55 -.55,.55", ["Mend"] = "~-.8,.8 -.1,.1 0,-.4 .35,-.8|.35,-.8 .2,-.35 .45,-.2 .85,-.4|~.85,-.4 .5,.0 .1,.1",
        ["Push"] = "0,-.9 0,.45|-.35,.1 0,.45 .35,.1|-.85,.8 -.3,.8|.3,.8 .85,.8", ["Hold"] = "-.32,-.6 -.32,.6|.32,-.6 .32,.6", ["Lift"] = "0,.45 0,-.9|-.35,-.55 0,-.9 .35,-.55|-.85,.8 .85,.8", ["Home"] = "-.8,.1 0,-.75 .8,.1|-.5,-.1 -.5,.75 .5,.75 .5,-.1", ["More"] = "0,-.6 0,.6|-.6,0 .6,0", ["Unknown"] = "~-.4,-.4 -.3,-.75 .05,-.85 .4,-.65 .35,-.25 .0,.05 .0,.35|.0,.75,.09",
        // lab
        ["Warm"] = "~-.55,.9 -.8,.35 -.35,-.1 -.6,-.75|~0,.9 -.25,.35 .2,-.1 -.05,-.75|~.55,.9 .3,.35 .75,-.1 .5,-.75", ["Light"] = "-.95,0 -.2,-.05|-.2,-.55 .35,.4 -.5,.4 -.2,-.55|.1,-.1 .95,-.45|.15,.0 .95,-.05|.22,.12 .95,.35",
        ["Press"] = "0,-.95 0,.15|-.3,-.15 0,.15 .3,-.15|~-.85,.55 -.4,.55 0,.4 .4,.55 .85,.55|-.6,.85 .6,.85", ["Dark"] = "~-.9,0 -.4,-.5 .4,-.5 .9,0 .4,.5 -.4,.5 -.9,0|-.75,.75 .75,-.75",
        ["Cradle"] = "~-.7,.75 -.75,-.3 0,-.9 .75,-.3 .7,.75|-.7,.75 .7,.75|~0,.5 -.15,.1 0,-.3|~0,.15 .3,0 .35,-.2", ["Archive"] = "-.75,-.8 .75,-.8 .75,.8 -.75,.8 -.75,-.8|-.75,-.27 .75,-.27|-.75,.27 .75,.27|-.15,-.53 .15,-.53|-.15,0 .15,0|-.15,.53 .15,.53",
        ["Furnace"] = "-.8,.85 -.8,-.5 -.45,-.85 .45,-.85 .8,-.5 .8,.85|-.95,.85 .95,.85|~0,.65 -.35,.4 -.3,0 0,-.45 .3,0 .35,.4 0,.65",
    };
    sealed class Drawing { public readonly List<Vector2[]> Strokes = new(); public readonly List<(Vector2 c, float r, bool fill)> Rounds = new(); }
    static readonly Dictionary<string, Drawing> Cache = new();
    static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);

    static Drawing Read(string name)
    {
        if (Cache.TryGetValue(name, out var hit)) return hit; var d = new Drawing(); Cache[name] = d; if (!Source.TryGetValue(name, out var src)) { GD.PushWarning($"No glyph '{name}'"); return d; }
        foreach (var raw in src.Split('|'))
        {
            if (raw[0] is 'o' or '.' && !raw.Contains(' ') && raw[1..].Split(',') is { Length: 3 } r) { d.Rounds.Add((new Vector2(F(r[0]), F(r[1])), F(r[2]), raw[0] == '.')); continue; }
            bool smooth = raw[0] == '~'; var p = (smooth ? raw[1..] : raw).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => { var q = x.Split(','); return new Vector2(F(q[0]), F(q[1])); }).ToArray();
            d.Strokes.Add(smooth ? Curve(p) : p);
        }
        return d;
    }
    static Vector2[] Curve(Vector2[] p)
    {
        var o = new List<Vector2>(); bool loop = p[0] == p[^1];
        for (int i = 0; i < p.Length - 1; i++) { var a = i > 0 ? p[i - 1] : loop ? p[^2] : p[0]; var d = i + 2 < p.Length ? p[i + 2] : loop ? p[1] : p[^1]; for (int k = 0; k < 6; k++) o.Add(p[i].CubicInterpolate(p[i + 1], a, d, k / 6f)); }
        o.Add(p[^1]); return o.ToArray();
    }
    public static bool Has(string name) => Source.ContainsKey(name);
    public static IEnumerable<string> Names => Source.Keys;
    /// <summary>The strokes and rounds of a drawing, in a square from -1 to 1, for those who draw it another way.</summary>
    public static (IReadOnlyList<Vector2[]> strokes, IReadOnlyList<(Vector2 c, float r, bool fill)> rounds) Shape(string name) { var d = Read(name); return (d.Strokes, d.Rounds); }
    public static void Draw(CanvasItem on, string name, Vector2 at, float size, Color c, float w, float under)
    {
        var d = Read(name); float s = size * 0.5f;
        if (under > 0.01f) { var k = new Color(0, 0, 0, under); foreach (var st in d.Strokes) on.DrawPolyline(st.Select(p => at + p * s).ToArray(), k, w + 3f, true); foreach (var (q, r, f) in d.Rounds) on.DrawCircle(at + q * s, r * s + 1.6f, k, f, f ? -1 : w + 3f, true); }
        foreach (var st in d.Strokes) on.DrawPolyline(st.Select(p => at + p * s).ToArray(), c, w, true);
        foreach (var (q, r, f) in d.Rounds) on.DrawCircle(at + q * s, Mathf.Max(r * s, f ? 1.1f : 1f), c, f, f ? -1 : w, true);
    }
}
