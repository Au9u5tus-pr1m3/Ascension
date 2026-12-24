using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>What he does with his hands on the ground: from the mouse and keys, a controller, or a script that plays for him.</summary>
public static class LandKeys
{
    public static bool Auto, Scan, Hold, Jet; static bool _click, _drop, _stop;
    public static void Press() => _click = true; public static void PressDrop() => _drop = true; public static void PressStop() => _stop = true;
    static bool Once(ref bool b) { var v = b; b = false; return v; }
    static bool Hit(string a) => Input.IsActionJustPressed(Nm.Of(a)); static bool Down(string a) => Input.IsActionPressed(Nm.Of(a));
    /// <summary>Right button: the scanner is up.</summary>
    public static bool Scanning => Auto ? Scan : Input.IsActionPressed(Nm.Of("grab_alt"));
    /// <summary>Left button: his right hand. On a controller the trigger, or the button that took hold of the thing.</summary>
    public static bool Clicked => Auto ? Once(ref _click) : Hit("grab") || Pads.On && Hit("confirm"); public static bool Held => Auto ? Hold : Trigger || Pads.On && Down("confirm");
    /// <summary>The left button or the right trigger alone, where the other button has work of its own.</summary>
    public static bool Trigger => Auto ? Hold : Down("grab");
    /// <summary>On a controller one button works things and lights the jets. Before a thing he can use it is the hand's; the left shoulder is always the jets'.</summary>
    public static bool Jets => Auto ? Jet : !Pads.On ? Down("confirm") : Down("prev") || (_jets = Down("confirm") && !Pads.Spent && (_jets || Hit("confirm") && Noah.I is not { Aimed: not null }));
    static bool _jets; /// <summary>Held through the ride down, to be there at once.</summary>
    public static bool Skip => Auto ? Jet : Down("confirm");
    public static bool Drop => Auto ? Once(ref _drop) : Hit("alt");
    /// <summary>He wants to get up from what he is doing.</summary>
    public static bool Stop => Auto ? Once(ref _stop) : Leave || Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")).Length() > 0.6f;
    /// <summary>E, for whoever has nothing else to use here: get out of it. On a controller B.</summary>
    public static bool Leave => !Auto && Hit(Pads.On ? "leave" : "use");
    public static void Clear() { Auto = Scan = Hold = Jet = _click = _drop = _stop = false; } /// <summary>Forget presses that came too early.</summary>
    public static void Clear_() => _click = _drop = _stop = false;
}

/// <summary>Atlas in his ear on the ground. Lines are in data/lines_land.json; each is said once a landing unless it is asked for again.</summary>
public static class LandTalk
{
    sealed record L(string Who, string Text, string When); static Dictionary<string, L>? _own; static readonly HashSet<string> _said = new(), _used = new(); static ulong _last; static bool _back;
    /// <summary>The world he is on: living, ice or ember. A set of lines may have sisters for one world (ld_cloud_1, ld_cloud_ember_1): there the sisters stand in its place.</summary>
    public static string Where = "";
    public static void Fresh(string where = "") { _said.Clear(); _used.Clear(); Where = where; _back = where != "" && Game.I.S.Heard.Contains("land_seen_" + char.ToUpperInvariant(where[0]) + where[1..]); }
    /// <summary>Sets where the world's own lines only come first, and the general ones after them.</summary>
    static readonly HashSet<string> Both = new() { "ld_board", "ld_ramp" };
    static Dictionary<string, L> Own { get { if (_own != null) return _own; _own = new(); const string p = "res://data/lines_land.json"; if (Godot.FileAccess.FileExists(p)) { using var d = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(p)); foreach (var e in d.RootElement.EnumerateArray()) _own[e.GetProperty("id").GetString()!] = new(e.GetProperty("who").GetString()!, e.GetProperty("text").GetString()!, e.TryGetProperty("when", out var w) ? w.GetString() ?? "" : ""); } return _own; } }
    /// <summary>"first": never again once it was said. "again": only where he has stood before.</summary>
    static string When(string id) => Own.TryGetValue(id, out var l) ? l.When : "";
    public static bool Has(string id) => Say.I.Has(id) || Own.ContainsKey(id);
    static List<string> Of(string set) { var l = new List<string>(); void Add(string id) { if (Has(id) && (_back || When(id) != "again")) l.Add(id); } Add(set); for (int i = 1; i < 13; i++) Add($"{set}_{i}"); return l; }
    /// <summary>
    /// The line of a set (id_1, id_2, ...) to say now: one he has never heard in this game. When he has heard them all: none, if it is a thing one says once in a game; else the set starts again,
    /// but never twice on one landing unless it has to be said (a warning). The first line of a set comes first, the others in any order.
    /// </summary>
    static string? Pick(string set, bool ever, bool again)
    {
        var heard = Game.I.S.Heard; var here = Where == "" ? new List<string>() : Of($"{set}_{Where}"); var all = here.Count == 0 || Both.Contains(set) ? Of(set) : new List<string>(); var whole = here.Concat(all).ToList(); if (whole.Count == 0) return null;
        bool first = !(here.Count > 0 ? here : all).Any(heard.Contains); var fresh = here.Where(i => !heard.Contains(i)).ToList(); if (fresh.Count == 0) fresh = all.Where(i => !heard.Contains(i)).ToList();
        if (fresh.Count == 0) { if (ever) return null; whole.RemoveAll(i => When(i) == "first"); foreach (var i in whole) heard.Remove(i); fresh = whole.Where(i => !_said.Contains(i)).ToList(); if (fresh.Count == 0) { if (!again || whole.Count == 0) return null; fresh = whole; } }
        var pick = first ? fresh[0] : fresh[Random.Shared.Next(fresh.Count)]; _said.Add(pick); heard.Add(pick); return pick;
    }
    static Task Line(string id) { _last = Time.GetTicksMsec(); if (Say.I.Has(id)) return Say.I.Line(id); if (Own.TryGetValue(id, out var l)) return Say.I.Raw(l.Who, l.Text); GD.PushWarning($"[land] no line {id}"); return Task.CompletedTask; }
    /// <summary>Something from this set, once on this landing (or, with ever, only while he has not heard all of it in this game).</summary>
    public static bool Once(string set, bool ever = false) { if (!_used.Add(set) || Pick(set, ever, false) is not { } id) return false; _ = Line(id); return true; }
    /// <summary>The same for a line that belongs to this very moment: it waits a breath for whoever is speaking, then speaks anyway.</summary>
    public static async void Now(string set, double wait = 2.2, bool ever = false) { if (!_used.Add(set) || Pick(set, ever, false) is not { } id) return; var t = (SceneTree)Engine.GetMainLoop(); while (Say.I.Busy && wait > 0) { await t.ToSignal(t, SceneTree.SignalName.ProcessFrame); if (!t.Paused) wait -= t.Root.GetProcessDeltaTime(); } if (Say.I.Busy) Say.I.Clear(); _ = Line(id); }
    /// <summary>Something from this set, as often as it is asked for. Quiet while someone speaks, unless it matters.</summary>
    public static bool Any(string set, bool now = false, bool ever = false) { if (!now && Say.I.Busy || Pick(set, ever, true) is not { } id) return false; _ = Line(id); return true; }
    /// <summary>Seconds since anything was said here.</summary>
    public static double Quiet => (Time.GetTicksMsec() - _last) / 1000.0;
}

/// <summary>What he has done down here at least once in this game. Whatever he knows already is not explained to him again.</summary>
public static class LandDid
{
    public static bool Yet(string what) => Game.I.S.Heard.Contains("land_did_" + what);
    public static void Now(string what) => Game.I.S.Heard.Add("land_did_" + what);
}

/// <summary>Seconds of the last frame, or none while the menu is open: the landing waits on frames, and frames go on when the game stands still.</summary>
public static class LandTime { public static float Of(Node n) => n.IsInsideTree() && n.GetTree().Paused ? 0 : (float)n.GetProcessDeltaTime(); }

/// <summary>
/// The few words the landing puts on the screen: what to do, the key for it, a hint. The ship's own are veiled while he is away, because the survey goes on writing there.
/// They look the same and stand in the same places.
/// </summary>
public partial class LandSign : CanvasLayer
{
    static LandSign? _i; static LandSign? I => _i != null && IsInstanceValid(_i) ? _i : null; Label _head = null!, _sub = null!, _key = null!, _text = null!, _hint = null!, _dot = null!; VBoxContainer _box = null!; TextureRect _shade = null!; HBoxContainer _ask = null!; string _to = "", _toSub = "", _k = "", _t = ""; float _a, _wait; bool _veil;
    /// <summary>Show nothing of it, for pictures.</summary>
    public static bool Bare;
    public override void _EnterTree() { _i = this; Layer = 49; _veil = Hud.I.Veil; Hud.I.Veil = true; }
    public override void _ExitTree() { if (_i == this) _i = null; Hud.I.Veil = _veil; }
    public override void _Ready()
    {
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore }; AddChild(root); root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _shade = new TextureRect { Texture = new GradientTexture2D { Gradient = new Gradient { InterpolationMode = Gradient.InterpolationModeEnum.Cubic, Offsets = new[] { 0f, 0.45f, 1f }, Colors = new[] { new Color(0.01f, 0.009f, 0.008f, 0.62f), new Color(0.01f, 0.009f, 0.008f, 0.34f), new Color(0.01f, 0.009f, 0.008f, 0) } }, Width = 128, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.22f, 0.5f), FillTo = new Vector2(1f, 0.5f) }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Position = new Vector2(-40, 20), Size = new Vector2(760, 116), MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = Colors.Transparent }; root.AddChild(_shade); _box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(56, 48), Modulate = Colors.Transparent }; root.AddChild(_box); _head = Hud.Text("", Hud.SansBold, 24, Hud.Pale, _box); _sub = Hud.Text("", Hud.Sans, 19, Hud.Pale with { A = 0.92f }, _box);
        _dot = Hud.Text("·", Hud.Sans, 30, Hud.Pale with { A = 0.55f }, root); Put(_dot, 0.5f, 0.5f, -10, -24, 20, 40, HorizontalAlignment.Center); _hint = Hud.Text("", Hud.Sans, 17, Hud.Pale with { A = 0.80f }, root); Put(_hint, 1, 1, -760, -58, 704, 24, HorizontalAlignment.Right);
        _ask = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; _ask.AddThemeConstantOverride("separation", 10); root.AddChild(_ask); _ask.AnchorLeft = _ask.AnchorRight = _ask.AnchorTop = _ask.AnchorBottom = 0.5f; _ask.OffsetLeft = 30; _ask.OffsetTop = 24; _ask.OffsetRight = 630; _ask.OffsetBottom = 56; _key = Hud.Text("E", Hud.SansBold, 20, new Color("#1a120a"), _ask);
        var key = new StyleBoxFlat { BgColor = Hud.Amber, ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 1, ContentMarginBottom = 2 }; key.SetCornerRadiusAll(4); _key.AddThemeStyleboxOverride("normal", key); _text = Hud.Text("", Hud.Sans, 21, Hud.Pale, _ask); _ask.Visible = false;
    }
    static void Put(Control c, float ax, float ay, float x, float y, float w, float h, HorizontalAlignment al) { c.AnchorLeft = c.AnchorRight = ax; c.AnchorTop = c.AnchorBottom = ay; c.OffsetLeft = x; c.OffsetTop = y; c.OffsetRight = x + w; c.OffsetBottom = y + h; if (c is Label l) l.HorizontalAlignment = al; }
    /// <summary>What there is to do. The words change only when the need does.</summary>
    public static void Goal(string head, string sub = "") { if (I is { } s) (s._to, s._toSub) = (head, sub); }
    public static string GoalNow => I?._to ?? "";
    /// <summary>A key and what it does here. Without one, the thing he looks at gives its own.</summary>
    public static void Ask(string key, string text) { if (I is { } s) (s._k, s._t) = (key, text); }
    public static void NoAsk() => Ask("", "");
    /// <summary>Its words stand over the black while something is being fetched.</summary>
    public static void OverBlack(bool on) { if (I is { } s) s.Layer = on ? 55 : 49; }
    public static void Hint(string text) { text = Pads.Fill(text); if (I is { } s && s._hint.Text != text) s._hint.Text = text; }
    public override void _Process(double delta)
    {
        float d = (float)delta; if (!Hud.I.Veil) Hud.I.Veil = true; if (_head.Text != _to || _sub.Text != _toSub) { _a = Mathf.MoveToward(_a, 0, d * 4); if (_a <= 0) { if (_to != "" && _head.Text != _to) Sfx.I.Play("ui_objective", -10, 1f, "Ui"); _head.Text = _to; _sub.Text = _toSub; _sub.Visible = _toSub != ""; } } else _a = Mathf.MoveToward(_a, _to != "" ? 1 : 0, d * 2);
        _box.Modulate = _shade.Modulate = new Color(1, 1, 1, _a); _shade.Visible = !Bare; var n = Noah.I; bool free = n != null && n.HasControl && n.CanUse; string k = _k, t = _t; if (t == "" && free && n!.Aimed is { } u && u.Label != "") (k, t) = ("[use]", u.Label); _ask.Visible = t != "" && !Bare; if (_ask.Visible) { k = Pads.Fill(k); t = Pads.Fill(t); if (_key.Text != k) _key.Text = k; if (_text.Text != t) _text.Text = t; } _dot.Visible = free && !Bare; _box.Visible = _hint.Visible = !Bare;
    }
}
