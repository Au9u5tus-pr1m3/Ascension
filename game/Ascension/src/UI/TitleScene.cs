using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>The title: the empty chair, Neptune, and time.</summary>
public partial class TitleScene : Node3D
{
    Camera3D _cam = null!; MenuList _m = null!; float _t; TitleLettering _card = null!;
    public override void _Ready()
    {
        Early.First(Game.HasSave ? "ship" : "film"); Settings.Load(); AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); var v = new SpaceView(); AddChild(v); v.SetMode(SpaceView.Mode.Neptune); AddChild(ArkModule.Create("glass_bridge")); _cam = new Camera3D { Fov = 58, Near = 0.05f, Far = 120000 }; AddChild(_cam); _cam.MakeCurrent(); Pose(0);
        var layer = new CanvasLayer { Layer = 10 }; AddChild(layer); _card = new TitleLettering(); layer.AddChild(_card); _m = new MenuList { At = new Vector2(120, 610), Shown = false }; layer.AddChild(_m); Hud.I.Clean = true; Hud.I.ShowClock = false; Hud.I.Objective(""); Hud.I.Hint(""); Pointer.Mode = Input.MouseModeEnum.Confined; Main(); Sfx.I.Music("mus_title", 5, -1, true); _ = Hud.I.Fade(0, 3); GetTree().CreateTimer(1.6).Timeout += () => { if (IsInstanceValid(_m)) _m.Shown = true; }; if (Shot.I.Arg("play") != "" && Shot.I.Arg("saves") == "" && Shot.I.Arg("ui") == "" && Shot.I.Arg("perf") == "" && Shot.I.Arg("loop") == "" && Shot.I.Arg("pkeys") == "" && Shot.I.Arg("padtour") == "") AddChild(new TitleDriver());
    }
    void Main()
    {
        var l = new List<MenuList.Item>(); if (Game.HasSave) l.Add(new() { Text = "Continue", Pick = () => { _m.Shown = false; Hud.I.Clean = false; Director.I.Continue(); } }); l.Add(new() { Text = Game.HasSave ? "Start again" : "Begin", Pick = () => Fresh(Begin) });
        l.Add(new() { Text = "Skip the prologue", Pick = () => Fresh(Skip) }); l.Add(new() { Text = "Settings", Pick = () => _m.Set("Settings", MenuList.SettingsItems(Main)) }); l.Add(new() { Text = "Controls", Pick = () => _m.Set("Controls", MenuList.ControlItems(Main)) }); l.Add(new() { Text = "Quit", Pick = () => GetTree().Quit() }); _m.Set("", l);
    }
    /// <summary>A new game takes the place of the old one: ask first.</summary>
    void Fresh(System.Action go) { if (Game.HasSave) _m.Set("Start again and lose the old save?", new() { new() { Text = "No, go back", Pick = Main }, new() { Text = "Yes, start again", Pick = go } }); else go(); }
    void Skip() { _m.Shown = false; Hud.I.Clean = false; Game.I.NewGame(); Director.I.AfterPrologue(); }
    void Begin() { _m.Shown = false; Hud.I.Clean = false; Sfx.I.Music("", 1.5f); Director.I.StartNew(); }
    void Pose(float t) { float k = 0.5f - 0.5f * Mathf.Cos(t * 0.035f); var a = new Vector3(-2.6f, 1.25f, -0.9f); var b = new Vector3(-1.5f, 1.45f, -2.0f); _cam.Position = a.Lerp(b, k); _cam.LookAt(new Vector3(0.9f - 0.3f * k, 1.25f, -8.0f), Vector3.Up); _cam.ResetPhysicsInterpolation(); }
    public override void _Process(double d) { _t += (float)d; Pose(_t); _card.Small = _m.Items.Count > 6; _m.At = _m.Items.Count > 6 ? new Vector2(120, 380) : new Vector2(120, 610); }
}

sealed partial class TitleLettering : Control
{
    float _t, _s; public bool Small;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d) { _t += (float)d; _s = Mathf.MoveToward(_s, Small ? 1 : 0, (float)d * 4); QueueRedraw(); }
    public override void _Draw()
    {
        float u = Size.Y / 1080f; Hud.ShadeLeft(this, (1050 + 250 * _s) * u, 0.94f * Mathf.Clamp(_t / 2.5f, 0, 1));
        const string s = "ASCENSION"; float x = 118 * u; int fs = (int)(108 * u); for (int i = 0; i < s.Length; i++) { float k = Mathf.Clamp((_t - 0.4f - i * 0.16f) / 1.4f, 0, 1) * (1 - _s); k = k * k * (3 - 2 * k); var ch = s[i].ToString(); DrawString(Hud.SansBold, new Vector2(x, 420 * u), ch, HorizontalAlignment.Left, -1, fs, new Color(0.93f, 0.90f, 0.85f, k)); x += Hud.SansBold.GetStringSize(ch, HorizontalAlignment.Left, -1, fs).X + 15 * u; }
        float w = Mathf.Clamp((_t - 1.8f) / 2f, 0, 1) * (1 - _s); DrawLine(new Vector2(122 * u, 452 * u), new Vector2(122 * u + (x - 122 * u) * w * w * (3 - 2 * w), 452 * u), Hud.Amber with { A = 0.9f * (1 - _s) }, 2 * u, true);
    }
}
