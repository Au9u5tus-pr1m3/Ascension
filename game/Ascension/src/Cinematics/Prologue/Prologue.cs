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
    internal static Prologue? Now; internal double T => _t; internal bool Rolling => _run && !_done; internal bool Subs => _subs;
    internal static float SkipHold; internal static bool PausedNow, Waiting;
    readonly ProFrame _f = new(); ProFilm _film = null!; AudioStreamPlayer _sound = null!; List<ProShot3> _shots = null!; readonly List<(double a, double b, string s)> _cues = new();
    double _t; int _shot = -2; string _cap = ""; bool _run, _paused, _done, _subs = true; double[]? _sheet; int _sheetAt, _sheetWait; string _sheetPath = "";

    internal sealed record ProShot3(double In, double Out, ProFilmSet Set, Action<ProFrame, float, double> Do);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; SkipHold = 0; PausedNow = Waiting = false; Game.I.HoldClock = true; Hud.I.Clean = true; Hud.I.Bars(1); if (!Test) Input.MouseMode = Input.MouseModeEnum.Hidden;
        PKit.Reset(); ProPeople.Reset(); _film = new ProFilm(); AddChild(_film); _shots = ProShotList.Make(_film);
        _sound = new AudioStreamPlayer { Bus = "Master" }; AddChild(_sound); if (ResourceLoader.Exists("res://assets/audio/prologue/prologue.ogg")) _sound.Stream = Keep.Load<AudioStream>("res://assets/audio/prologue/prologue.ogg");
        try { foreach (var c in JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/audio/prologue/captions.json")).RootElement.EnumerateArray()) _cues.Add((c[0].GetDouble(), c[1].GetDouble(), c[2].GetString() ?? "")); } catch (Exception e) { GD.PushWarning($"[prologue] captions: {e.Message}"); }
        if (Shot.I.Args.TryGetValue("at", out var at)) _t = Shot.F(at);
        if (Shot.I.Args.TryGetValue("sheet", out var sh)) { _sheet = sh.Split(',').Select(Shot.F).ToArray(); _sheetPath = Shot.I.Arg("into", "/tmp/prologue"); _t = _sheet[0]; }
        if (Shot.I.Args.TryGetValue("cost", out var co)) { _cost = co.Split(',').Select(Shot.F).ToArray(); _t = _cost[0]; }
        _f.ProLook = _shots[0].Set.ProLook; _f.Fade = 0; Load();
    }
    static bool Probe => Shot.I.Args.ContainsKey("probe");
    static bool Test => (Shot.I.Active && !Shot.I.Args.ContainsKey("play")) || Shot.I.Args.ContainsKey("sheet") || Shot.I.Args.ContainsKey("cost");

    /// <summary>Build every place behind black, let the graphics card see each one once, then roll.</summary>
    async void Load()
    {
        var t0 = Time.GetTicksMsec(); int snap = 0;
        void Snap() { if (Shot.I.Args.ContainsKey("load")) GetViewport().GetTexture().GetImage().SaveJpg($"{ProjectSettings.GlobalizePath("res://captures")}/load_{snap++:00}.jpg", 0.8f); } // "--load 1": what is on the screen while it loads?
        if (Test) { _run = true; return; }
        Waiting = true;
        foreach (var f in DirAccess.GetFilesAt("res://assets/models/prologue")) { var n = f.EndsWith(".import") ? f[..^7] : f; if (n.EndsWith(".glb")) ResourceLoader.LoadThreadedRequest("res://assets/models/prologue/" + n); }
        foreach (var n in new[] { "earth_surface.jpg", "earth_clouds.jpg", "earth_height.png", "earth_bath.png" }) ResourceLoader.LoadThreadedRequest("res://assets/textures/prologue/" + n);
        await Frames(2);
        foreach (var s in _shots.Select(s => s.Set).Distinct()) { if (!IsInsideTree()) return; Ensure(s); s.Visible = false; _film.Titles.Tick(0); await Frames(1); Snap(); }
        foreach (var s in _shots) { if (!IsInsideTree()) return; if (_shot >= 0) _shots[_shot].Set.Visible = false; _shot = _shots.IndexOf(s); s.Set.Visible = true; double t = (s.In + s.Out) / 2; Fill(s, t); _f.Fade = 0; _f.Flash = _f.Collapse = _f.Loss = _f.Damage = 0; _film.Titles.Tick(0); _film.Show(_f, t, 0.016, s.Set.Env); await Frames(1); Snap(); }
        _shots[_shot].Set.Visible = false; _shot = -2; await Frames(2); if (!IsInsideTree()) return;
        _ready = (Time.GetTicksMsec() - t0) / 1000.0; GD.Print($"[prologue] ready in {_ready:0.0}s"); _run = true; Waiting = false; if (Probe || Shot.I.Args.ContainsKey("mute")) AudioServer.SetBusMute(0, true); _sound.Play((float)_t);
    }
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    void Ensure(ProFilmSet s) { if (s.Ready_) return; s.Ready_ = true; _film.Stage.AddChild(s); s.Build(); }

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
        if (_cost != null) { Cost(); return; }
        if (_sheet != null) { Sheet(); return; }
        if (!_paused)
        {
            _t += d;
            if (!Test && _sound.Playing) { double a = AudioTime(), e = a - _t; _t = Math.Abs(e) > 0.12 ? a : _t + e * Math.Min(1, delta * 5); }
        }
        if (_t >= Total || (Probe && _t >= Shot.F(Shot.I.Arg("until", "999")))) { Finish(); return; }
        Draw(_t, _paused ? 0.0001 : d); Captions(); if (Probe) Note(delta);
    }

    double _ready; double[]? _cost; int _costAt, _costMode, _costWait; double _costSum; readonly System.Text.StringBuilder _costLog = new(); static readonly string[] CostModes = { "all", "-ssao", "-volfog", "-ssr", "-glow", "-dof", "-msaa", "-shadow", "-cards", "scale.77" };
    /// <summary>"--cost 89,110" measures what each part of the picture costs on this card.</summary>
    void Cost()
    {
        double t = _cost![_costAt]; if (_costAt == 0 && _costMode == 0 && _costWait == 0) _costLog.AppendLine("   time " + string.Join(" ", CostModes.Select(m => m.PadLeft(8)))); Draw(t, 1 / 60.0); var st = _film.Stage; var s = _shots[_shot].Set; var e = (Godot.Environment)s.Env.Duplicate(); var m = CostModes[_costMode];
        if (m == "-ssao") e.SsaoEnabled = false; if (m == "-volfog") e.VolumetricFogEnabled = false; if (m == "-ssr") e.SsrEnabled = false; if (m == "-glow") e.GlowEnabled = false; if (m == "-dof") ((CameraAttributesPractical)_film.Eye.Attributes).DofBlurFarEnabled = ((CameraAttributesPractical)_film.Eye.Attributes).DofBlurNearEnabled = false;
        _film.Eye.Environment = e; st.Msaa3D = m == "-msaa" ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X; st.Scaling3DScale = m == "scale.77" ? 0.77f : 1f; if (_costWait == 0) { RenderingServer.ViewportSetMeasureRenderTime(st.GetViewportRid(), true); foreach (var l in s.FindChildren("*", "Light3D", true, false).OfType<Light3D>()) { if (!l.HasMeta("sh")) l.SetMeta("sh", l.ShadowEnabled); l.ShadowEnabled = m != "-shadow" && l.GetMeta("sh").AsBool(); } foreach (var c in s.FindChildren("*", "MultiMeshInstance3D", true, false).OfType<MultiMeshInstance3D>()) if (c.Multimesh.Mesh is QuadMesh) { if (!c.HasMeta("v")) c.SetMeta("v", c.Visible); c.Visible = m != "-cards" && c.GetMeta("v").AsBool(); } }
        _costWait++; if (_costWait > 10) _costSum += RenderingServer.ViewportGetMeasuredRenderTimeGpu(st.GetViewportRid()); if (_costWait < 26) return;
        if (_costMode == 0) _costLog.Append($"{t,7:0.0} "); _costLog.Append($"{_costSum / 16,8:0.0} "); _costSum = 0; _costWait = 0; if (++_costMode < CostModes.Length) return; _costMode = 0; _costLog.AppendLine(); if (++_costAt < _cost.Length) return;
        var dir = ProjectSettings.GlobalizePath("res://captures"); File.WriteAllText($"{dir}/cost.log", _costLog.ToString()); _done = true; GetTree().Quit();
    }

    /// <summary>Review pictures: "--sheet 2,14,40 --into res://captures --name pro" photographs those moments in one run and logs what each one costs.</summary>
    void Sheet()
    {
        if (_sheetAt == 0 && _sheetWait == 0 && (Director.I.Busy || Time.GetTicksMsec() < _sheetFrom)) { if (Director.I.Busy) _sheetFrom = Time.GetTicksMsec() + 1800; Ensure(_shots[0].Set); _shots[0].Set.Visible = false; return; }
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
        Draw(Math.Max(0, t - (warm - _sheetWait) / 60.0), 1 / 60.0); _sheetWait++; if (Shot.I.Args.ContainsKey("caps")) { _t = t; Captions(); } if (Shot.I.Args.ContainsKey("keys")) { SkipHold = 0.6f; PausedNow = true; }
    }
    readonly System.Text.StringBuilder _sheetLog = new(); ulong _sheetFrom;

    void Draw(double t, double delta)
    {
        int i = _shots.FindIndex(s => t >= s.In && t < s.Out);
        if (i != _shot) { if (_shot >= 0) _shots[_shot].Set.Visible = false; _shot = i; _film.Cut(); if (i >= 0) { Ensure(_shots[i].Set); _shots[i].Set.Visible = true; } }
        if (i < 0) { _f.Fade = 0; _f.Loss = _f.Damage = _f.Collapse = _f.Flash = 0; _film.Titles.Tick(t); _film.Show(_f, t, delta, _shots[0].Set.Env ?? new Godot.Environment()); return; }
        var s = _shots[i]; Fill(s, t); _film.Titles.Tick(t); _film.Show(_f, t, delta, s.Set.Env);
    }

    void Fill(ProShot3 s, double t)
    {
        var f = _f; f.Up = Vector3.Up; f.Roll = 0; f.Lens = 35; f.Focus = 4; f.Blur = 0.05f; f.Shake = 0.03f; f.Near = 0.05f; f.Far = 3000; f.Shutter = 0.016f; f.Barrel = 0.018f; f.Lod = 2f; f.Ghost = f.SmearZoom = f.SmearRot = f.Flash = f.Damage = f.Loss = f.Collapse = 0; f.Fade = f.Breathe = f.Gain = 1; f.Smear = Vector2.Zero; f.ProLook = s.Set.ProLook;
        PKit.Clock(t); s.Set.Tick(t); s.Do(f, (float)((t - s.In) / (s.Out - s.In)), t);
    }

    // "--probe name" plays the film with the sound muted and writes down how smoothly each shot ran and how far picture and sound drifted
    readonly Dictionary<int, (int n, double sum, double max, double gpu)> _note = new(); double _drift; int _was = -9;
    void Note(double delta)
    {
        if (_was != _shot) { _was = _shot; RenderingServer.ViewportSetMeasureRenderTime(_film.Stage.GetViewportRid(), true); }
        _note.TryGetValue(_shot, out var q); _note[_shot] = (q.n + 1, q.sum + delta, Math.Max(q.max, delta), Math.Max(q.gpu, RenderingServer.ViewportGetMeasuredRenderTimeGpu(_film.Stage.GetViewportRid()))); if (_sound.Playing && _t > 1) _drift = Math.Max(_drift, Math.Abs(AudioTime() - _t));
    }
    void SaveNote()
    {
        var b = new System.Text.StringBuilder(); b.AppendLine($"black screen before the film {_ready:0.0} s"); foreach (var (k, q) in _note.OrderBy(x => x.Key)) b.AppendLine($"{(k < 0 ? 0 : _shots[k].In),7:0.00} {(k < 0 ? "black" : _shots[k].Set.GetType().Name),-12} frames {q.n,4}  mean {q.sum / q.n * 1000,5:0.0} ms  worst {q.max * 1000,5:0.0} ms  gpu worst {q.gpu,5:0.0} ms");
        b.AppendLine($"greatest drift between sound and picture {_drift * 1000:0} ms, window {GetWindow().Size}, stage {_film.Stage.Size} x {_film.Stage.Scaling3DScale:0.00}"); var dir = ProjectSettings.GlobalizePath("res://captures"); Directory.CreateDirectory(dir); File.WriteAllText($"{dir}/{Shot.I.Arg("probe")}.log", b.ToString());
    }

    void Captions()
    {
        var c = ""; if (_subs) foreach (var q in _cues) if (_t >= q.a && _t < q.b) { c = q.s; break; }
        if (c == _cap) return; _cap = c; Hud.I.Caption("", c == "" ? "" : "\n" + c);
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
        if (Probe) SaveNote();
        if (Test || Probe) { GetTree().Quit(); return; }
        if (Shot.I.Args.ContainsKey("after")) GetTree().Root.AddChild(new ProAfter());
        Director.I.AfterPrologue();
    }
    public override void _EnterTree() => Now = this;
    public override void _ExitTree() { if (Now == this) Now = null; Game.I.HoldClock = false; Hud.I.Clean = false; PKit.Reset(); ProPeople.Reset(); }
}

/// <summary>"--at 131 --mute 1 --after name" checks the hand-over: it waits for the next scene, then photographs it and writes down where the player ended up.</summary>
internal sealed partial class ProAfter : Node
{
    double _t, _in;
    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;
    public override void _Process(double delta)
    {
        _t += delta; var now = GetTree().CurrentScene?.SceneFilePath ?? ""; if (now != "" && !now.EndsWith("prologue.tscn")) _in += delta; if (_in < 7 && _t < 45) return; SetProcess(false);
        var dir = ProjectSettings.GlobalizePath("res://captures"); var name = Shot.I.Arg("after", "after"); GetViewport().GetTexture().GetImage().SaveJpg($"{dir}/{name}.jpg", 0.9f);
        File.WriteAllText($"{dir}/{name}.log", $"scene {now}, stage {Game.I.Stage}, {_t:0.0} s after the film ended, {Engine.GetFramesPerSecond():0} fps, clean {Hud.I.Clean}, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB\n"); GetTree().Quit();
    }
}
