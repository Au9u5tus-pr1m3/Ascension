using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Player settings, kept between games.</summary>
public static class Settings
{
    const string Path = "user://settings.cfg"; static readonly ConfigFile F = new(); static bool _loaded;
    public static float Master = 1, Music = 0.8f, Fx = 1, Voice = 1, Look = 1, Bright = 1; public static int Quality = 2; public static bool Full = true, InvertY;
    public static void Load()
    {
        if (_loaded) return; _loaded = true; if (F.Load(Path) == Error.Ok) { float G(string k, float d) => (float)F.GetValue("a", k, d).AsDouble(); Master = G("master", 1); Music = G("music", 0.8f); Fx = G("fx", 1); Voice = G("voice", 1); Look = G("look", 1); Bright = G("bright", 1); Quality = (int)G("quality", 2); Full = G("full", 1) > 0.5f; InvertY = G("invert", 0) > 0.5f; }
        Apply(false);
    }
    public static void Apply(bool save = true)
    {
        void V(string b, float v) { int i = AudioServer.GetBusIndex(b); if (i >= 0) { AudioServer.SetBusVolumeDb(i, Mathf.LinearToDb(Mathf.Max(0.0001f, v))); AudioServer.SetBusMute(i, v < 0.01f); } }
        V("Master", Master); V("Music", Music); V("Fx", Fx); V("Ship", Fx); V("Ui", Fx); V("Voice", Voice);
        if (!Shot.I.Active) { Gfx.Apply(Shot.I.GetViewport(), (Gfx.Level)Quality); DisplayServer.WindowSetMode(Full ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed); }
        Gfx.Brightness = Bright; if (!save) return; foreach (var (k, v) in new (string, float)[] { ("master", Master), ("music", Music), ("fx", Fx), ("voice", Voice), ("look", Look), ("bright", Bright), ("quality", Quality), ("full", Full ? 1 : 0), ("invert", InvertY ? 1 : 0) }) F.SetValue("a", k, v); F.Save(Path);
    }
}

/// <summary>A plain list of choices drawn in the game's own type, for the title, pause and settings.</summary>
public sealed partial class MenuList : Control
{
    public sealed class Item { public string Text = ""; public Action? Pick; public Func<string>? Value; public Action<int>? Turn; public bool Enabled = true, Info; public bool Can => Enabled && !Info; }
    public List<Item> Items = new(); public string Head = ""; public Vector2 At = new(110, 470); public bool Shown = true; public float Row = 54; int _on; float _a; bool _ptr; readonly List<Rect2> _r = new(); public float[] Glow = new float[24];
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; ProcessMode = ProcessModeEnum.Always; }
    public void Set(string head, List<Item> items) { Head = head; Items = items; _on = Mathf.Max(0, items.FindIndex(i => i.Can)); }
    public override void _Process(double delta)
    {
        float d = (float)delta; _a = Mathf.MoveToward(_a, Shown ? 1 : 0, d * 3.5f); Visible = _a > 0.01f; if (!Visible) return; QueueRedraw(); for (int i = 0; i < Items.Count; i++) Glow[i] = Mathf.Lerp(Glow[i], i == _on ? 1 : 0, 1 - Mathf.Exp(-d * 14)); if (!Shown || Items.Count == 0 || _a < 0.5f) return;
        int was = _on; if (Hit("fwd", "look_up")) { _ptr = false; Step(-1); } if (Hit("back", "look_down")) { _ptr = false; Step(1); }
        if (Input.GetLastMouseVelocity().Length() > 4) _ptr = true; bool over = false; var m = GetLocalMousePosition(); if (_ptr) for (int i = 0; i < _r.Count && i < Items.Count; i++) if (_r[i].HasPoint(m) && Items[i].Can) { _on = i; over = true; }
        if (was != _on) Sfx.I.Play("ui_move", -14, 1, "Ui"); var it = Items[_on]; int turn = Hit("left", "look_left") ? -1 : Hit("right", "look_right") ? 1 : 0; bool click = Input.IsActionJustPressed("grab") && over;
        if (it.Turn != null && (turn != 0 || click || Input.IsActionJustPressed("confirm") || Input.IsActionJustPressed("use"))) { it.Turn(turn != 0 ? turn : 1); Sfx.I.Play("ui_tick", -10, 1, "Ui"); return; }
        if (it.Pick != null && it.Enabled && (click || Input.IsActionJustPressed("confirm") || Input.IsActionJustPressed("use"))) { Sfx.I.Play("ui_select", -8, 1, "Ui"); it.Pick(); }
    }
    static bool Hit(string a, string b) => Input.IsActionJustPressed(a) || Input.IsActionJustPressed(b);
    void Step(int s) { for (int i = 0; i < Items.Count; i++) { _on = Mathf.PosMod(_on + s, Items.Count); if (Items[_on].Can) return; } }
    public override void _Draw()
    {
        float u = Size.Y / 1080f; _r.Clear(); if (Head != "") DrawString(Hud.SansBold, At * u + new Vector2(0, -44 * u), Head, HorizontalAlignment.Left, -1, (int)(34 * u), Hud.Pale with { A = _a });
        for (int i = 0; i < Items.Count; i++)
        {
            var it = Items[i]; float k = Mathf.Clamp(_a * 1.6f - i * 0.07f, 0, 1), g = Glow[i]; var p = (At + new Vector2(0, i * Row)) * u; _r.Add(new Rect2(p.X - 20 * u, p.Y - Row * 0.66f * u, 640 * u, Row * u)); var c = (it.Info ? Hud.Pale : Hud.Dim.Lerp(Hud.Amber, g)) with { A = k * (it.Enabled ? 1 : 0.35f) };
            if (g > 0.02f) DrawLine(p + new Vector2(-18 * u, -9 * u), p + new Vector2((-18 + 12 * g) * u, -9 * u), Hud.Amber with { A = k * g }, 2.5f * u, true);
            DrawString(Hud.Sans, p + new Vector2(8 * g * u, 0), it.Text, HorizontalAlignment.Left, -1, (int)(29 * u), Hud.Pale.Lerp(c, 0.75f) with { A = c.A }); if (it.Value != null) DrawString(Hud.Mono, p + new Vector2(330 * u, 0), it.Value(), HorizontalAlignment.Left, -1, (int)(23 * u), it.Info ? Hud.Amber with { A = k } : c);
        }
    }

    /// <summary>What the keys do, shared by the title and the pause menu.</summary>
    public static List<Item> ControlItems(Action back)
    {
        var l = new List<Item>(); foreach (var (t, k) in new[] { ("Walk", "W A S D"), ("Walk faster", "Shift"), ("Look, and work a job", "Mouse"), ("Use, sit down", "E"), ("Stand up, leave a job", "Q"), ("Ship map and sled", "Tab"), ("The ship from outside", "V"), ("Time faster, slower", "F, G") }) l.Add(new() { Text = t, Value = () => k, Info = true });
        l.Add(new() { Text = "Back", Pick = back }); return l;
    }

    /// <summary>The settings page, shared by the title and the pause menu.</summary>
    public static List<Item> SettingsItems(Action back)
    {
        string Pc(float v) => $"{v * 100:0}%"; Item Vol(string t, Func<float> g, Action<float> s, float max = 1f) => new() { Text = t, Value = () => Pc(g()), Turn = d => { float v = Mathf.Snapped(g() + d * 0.1f, 0.1f); s(v > max + 0.01f ? 0 : Mathf.Clamp(v, 0, max)); Settings.Apply(); } };
        return new()
        {
            new() { Text = "Graphics", Value = () => new[] { "Low", "Medium", "High", "Ultra" }[Mathf.Clamp(Settings.Quality, 0, 3)], Turn = d => { Settings.Quality = Mathf.PosMod(Settings.Quality + d, 4); Settings.Apply(); } },
            new() { Text = "Window", Value = () => Settings.Full ? "Full screen" : "Window", Turn = _ => { Settings.Full = !Settings.Full; Settings.Apply(); } },
            new() { Text = "Brightness", Value = () => Pc(Settings.Bright), Turn = d => { float v = Settings.Bright + d * 0.1f; Settings.Bright = v > 1.61f ? 0.7f : Mathf.Clamp(v, 0.7f, 1.6f); Settings.Apply(); } },
            Vol("Sound", () => Settings.Master, v => Settings.Master = v), Vol("Music", () => Settings.Music, v => Settings.Music = v), Vol("Ship and effects", () => Settings.Fx, v => Settings.Fx = v), Vol("Voices", () => Settings.Voice, v => Settings.Voice = v),
            new() { Text = "Look speed", Value = () => Pc(Settings.Look), Turn = d => { float v = Settings.Look + d * 0.1f; Settings.Look = v > 2.01f ? 0.3f : Mathf.Clamp(v, 0.3f, 2f); Settings.Apply(); } },
            new() { Text = "Up and down", Value = () => Settings.InvertY ? "Turned over" : "Normal", Turn = _ => { Settings.InvertY = !Settings.InvertY; Settings.Apply(); } },
            new() { Text = "Back", Pick = back },
        };
    }
}

/// <summary>Escape: stop the clock, change a setting, or leave.</summary>
public partial class PauseMenu : CanvasLayer
{
    ColorRect _veil = null!; MenuList _m = null!; bool _open; Input.MouseModeEnum _was; double _since;
    public override void _Ready() { Layer = 60; ProcessMode = ProcessModeEnum.Always; _veil = new ColorRect { Color = new Color(0.01f, 0.008f, 0.007f, 0.80f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore }; AddChild(_veil); _veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _m = new MenuList { Shown = false, At = new Vector2(150, 420) }; AddChild(_m); }
    void Main() => _m.Set("Paused", new() { new() { Text = "Carry on", Pick = Shut }, new() { Text = "Settings", Pick = () => _m.Set("Settings", MenuList.SettingsItems(Main)) }, new() { Text = "Controls", Pick = () => _m.Set("Controls", MenuList.ControlItems(Main)) }, new() { Text = "Save and go to the title", Pick = () => { Game.I.Save(); Shut(); Input.MouseMode = Input.MouseModeEnum.Confined; Director.I.Goto("res://scenes/title.tscn"); } }, new() { Text = "Save and quit", Pick = () => { Game.I.Save(); GetTree().Quit(); } } });
    void Shut() { _open = false; _m.Shown = false; _veil.Visible = false; GetTree().Paused = false; Input.MouseMode = _was; _since = 0; }
    public override void _Process(double d)
    {
        _since += d; if (!Input.IsActionJustPressed("menu")) return; if (_open) { Shut(); return; }
        // Escape belongs to whatever he is working at first
        if (_since < 0.2 || Director.I.Busy || Choose.IsOpen || ShipMap.I is { Shown: true } || Outside.I is { On: true } || (Noah.I is { } n && !n.HasControl && Helm.I is not { Active: true, Strapped: true } && PodEyes.I == null)) return;
        _open = true; _was = Input.MouseMode; GetTree().Paused = true; _veil.Visible = true; _m.Shown = true; Main(); Input.MouseMode = Input.MouseModeEnum.Confined;
    }
}
