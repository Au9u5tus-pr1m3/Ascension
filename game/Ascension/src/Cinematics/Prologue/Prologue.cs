using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// The prologue: two minutes and thirteen seconds of film, played live. The sound mix is the clock. Every shot is a function of
/// the time in that mix, so the picture cannot drift and any moment can be opened with "--at seconds".
/// Space pauses, C turns the captions on and off, holding Escape skips.
/// </summary>
public partial class Prologue : Node3D
{
    public const double Black = 0.8, Dry = 120.4, End = 132.4, Total = 133.0;
    internal static float SkipHold; internal static bool PausedNow;
    readonly Frame _f = new(); Film _film = null!; AudioStreamPlayer _sound = null!; List<Shot3> _shots = null!; readonly List<(double a, double b, string s)> _cues = new();
    double _t; int _shot = -2; string _cap = ""; bool _run, _paused, _done, _subs = true; double[]? _sheet; int _sheetAt, _sheetWait; string _sheetPath = "";

    internal sealed record Shot3(double In, double Out, FilmSet Set, Action<Frame, float, double> Do);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; SkipHold = 0; PausedNow = false; Game.I.HoldClock = true; Hud.I.Clean = true; Hud.I.Bars(1); if (!Test) Input.MouseMode = Input.MouseModeEnum.Hidden;
        PKit.Reset(); People.Reset(); _film = new Film(); AddChild(_film); _shots = ShotList.Make(_film);
        _sound = new AudioStreamPlayer { Bus = "Master" }; AddChild(_sound); if (ResourceLoader.Exists("res://assets/audio/prologue/prologue.ogg")) _sound.Stream = GD.Load<AudioStream>("res://assets/audio/prologue/prologue.ogg");
        try { foreach (var c in JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/audio/prologue/captions.json")).RootElement.EnumerateArray()) _cues.Add((c[0].GetDouble(), c[1].GetDouble(), c[2].GetString() ?? "")); } catch (Exception e) { GD.PushWarning($"[prologue] captions: {e.Message}"); }
        if (Shot.I.Args.TryGetValue("at", out var at)) _t = Shot.F(at);
        if (Shot.I.Args.TryGetValue("sheet", out var sh)) { _sheet = sh.Split(',').Select(Shot.F).ToArray(); _sheetPath = Shot.I.Arg("into", "/tmp/prologue"); _t = _sheet[0]; }
        _f.Look = _shots[0].Set.Look; _f.Fade = 0; Load();
    }
    static bool Test => Shot.I.Active || Shot.I.Args.ContainsKey("sheet");

    /// <summary>Build every place behind black, let the graphics card see each one once, then roll.</summary>
    async void Load()
    {
        var t0 = Time.GetTicksMsec();
        if (Test) { _run = true; return; }
        foreach (var f in DirAccess.GetFilesAt("res://assets/models/prologue")) { var n = f.EndsWith(".import") ? f[..^7] : f; if (n.EndsWith(".glb")) ResourceLoader.LoadThreadedRequest("res://assets/models/prologue/" + n); }
        foreach (var n in new[] { "earth_surface.jpg", "earth_clouds.jpg", "earth_height.png", "earth_bath.png" }) ResourceLoader.LoadThreadedRequest("res://assets/textures/prologue/" + n);
        await Frames(2);
        foreach (var s in _shots.Select(s => s.Set).Distinct()) { if (!IsInsideTree()) return; Ensure(s); s.Visible = false; await Frames(1); }
        foreach (var s in _shots) { if (!IsInsideTree()) return; if (_shot >= 0) _shots[_shot].Set.Visible = false; _shot = _shots.IndexOf(s); s.Set.Visible = true; double t = (s.In + s.Out) / 2; Fill(s, t); _f.Fade = 0; _film.Show(_f, t, 0.016, s.Set.Env); await Frames(1); }
        _shots[_shot].Set.Visible = false; _shot = -2; await Frames(2); if (!IsInsideTree()) return;
        GD.Print($"[prologue] ready in {(Time.GetTicksMsec() - t0) / 1000.0:0.0}s"); _run = true; _sound.Play((float)_t);
    }
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    void Ensure(FilmSet s) { if (s.Ready_) return; s.Ready_ = true; _film.Stage.AddChild(s); s.Build(); }

    double AudioTime() => _sound.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix() - AudioServer.GetOutputLatency();

    public override void _Process(double delta)
    {
        if (_done || !_run) return;
        if (!Test && !_paused)
        {
            SkipHold = Input.IsPhysicalKeyPressed(Key.Escape) || Input.IsJoyButtonPressed(0, JoyButton.B) ? Mathf.Min(1, SkipHold + (float)delta / 1.1f) : Mathf.Max(0, SkipHold - (float)delta * 2.5f);
            if (SkipHold >= 1) { Finish(); return; }
        }
        double d = Math.Min(delta, 0.1);
        if (_sheet != null) { Sheet(); return; }
        if (!_paused)
        {
            _t += d;
            if (!Test && _sound.Playing) { double a = AudioTime(), e = a - _t; _t = Math.Abs(e) > 0.12 ? a : _t + e * Math.Min(1, delta * 5); }
        }
        if (_t >= Total) { Finish(); return; }
        Draw(_t, _paused ? 0.0001 : d); Captions();
    }

    /// <summary>Review pictures: "--sheet 2,14,40 --into res://captures --name pro" photographs those moments in one run and logs what each one costs.</summary>
    void Sheet()
    {
        if (_sheetAt == 0 && _sheetWait == 0 && (Director.I.Busy || Time.GetTicksMsec() < _sheetFrom)) { if (Director.I.Busy) _sheetFrom = Time.GetTicksMsec() + 1800; Ensure(_shots[0].Set); return; }
        Hud.I.FadeNow(0); int warm = int.Parse(Shot.I.Arg("warm", "26")); double t = _sheet![_sheetAt];
        if (_sheetWait == 0) RenderingServer.ViewportSetMeasureRenderTime(_film.Stage.GetViewportRid(), true);
        if (_sheetWait > warm)
        {
            var dir = _sheetPath.StartsWith("res://") ? ProjectSettings.GlobalizePath(_sheetPath) : _sheetPath; Directory.CreateDirectory(dir); var name = Shot.I.Arg("name", "pro"); GetViewport().GetTexture().GetImage().SaveJpg($"{dir}/{name}_{t * 100:00000}.jpg", 0.92f);
            _sheetLog.AppendLine($"{t,7:0.00}  gpu {RenderingServer.ViewportGetMeasuredRenderTimeGpu(_film.Stage.GetViewportRid()),6:0.0} ms  tris {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000,6}k  draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),5}  vram {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB  at {Time.GetTicksMsec() / 1000.0:0.0}s");
            _sheetAt++; _sheetWait = 0; _shot = -2;
            if (_sheetAt >= _sheet.Length) { File.WriteAllText($"{dir}/{name}.log", _sheetLog.ToString()); GD.Print(_sheetLog.ToString()); _done = true; GetTree().Quit(); return; }
            t = _sheet[_sheetAt]; foreach (var q in _shots) if (q.Set.Ready_) q.Set.Visible = false;
        }
        Draw(Math.Max(0, t - (warm - _sheetWait) / 60.0), 1 / 60.0); _sheetWait++;
    }
    readonly System.Text.StringBuilder _sheetLog = new(); ulong _sheetFrom;

    void Draw(double t, double delta)
    {
        int i = _shots.FindIndex(s => t >= s.In && t < s.Out);
        if (i != _shot) { if (_shot >= 0) _shots[_shot].Set.Visible = false; _shot = i; _film.Cut(); if (i >= 0) { Ensure(_shots[i].Set); _shots[i].Set.Visible = true; } }
        if (i < 0) { _f.Fade = 0; _f.Loss = _f.Damage = _f.Collapse = _f.Flash = 0; _film.Titles.Tick(t); _film.Show(_f, t, delta, _shots[0].Set.Env ?? new Godot.Environment()); return; }
        var s = _shots[i]; Fill(s, t); _film.Titles.Tick(t); _film.Show(_f, t, delta, s.Set.Env);
    }

    void Fill(Shot3 s, double t)
    {
        var f = _f; f.Up = Vector3.Up; f.Roll = 0; f.Lens = 35; f.Focus = 4; f.Blur = 0.05f; f.Shake = 0.25f; f.Near = 0.05f; f.Far = 3000; f.Shutter = 0.022f; f.Ghost = f.SmearZoom = f.SmearRot = f.Flash = f.Damage = f.Loss = f.Collapse = 0; f.Fade = f.Breathe = f.Gain = 1; f.Smear = Vector2.Zero; f.Look = s.Set.Look;
        PKit.Clock(t); s.Set.Tick(t); s.Do(f, (float)((t - s.In) / (s.Out - s.In)), t);
    }

    void Captions()
    {
        var c = ""; if (_subs) foreach (var q in _cues) if (_t >= q.a && _t < q.b) { c = q.s; break; }
        if (c == _cap) return; _cap = c; Hud.I.Caption("", c);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_done || !_run || e is not InputEventKey { Pressed: true, Echo: false } k) { if (e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.A or JoyButton.Start } && _run && !_done) Pause(); return; }
        switch (k.PhysicalKeycode)
        {
            case Key.Space: Pause(); break;
            case Key.C: _subs = !_subs; Captions(); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
    void Pause() { _paused = !_paused; PausedNow = _paused; _sound.StreamPaused = _paused; }

    void Finish()
    {
        if (_done) return; _done = true; _sound.Stop(); Hud.I.Caption("", ""); Hud.I.Clean = false; Hud.I.Bars(0); Hud.I.FadeNow(1); Game.I.HoldClock = false; SkipHold = 0; PausedNow = false; Input.MouseMode = Input.MouseModeEnum.Captured;
        if (Test) { GetTree().Quit(); return; }
        Director.I.AfterPrologue();
    }
    public override void _ExitTree() { Game.I.HoldClock = false; Hud.I.Clean = false; PKit.Reset(); People.Reset(); }
}
