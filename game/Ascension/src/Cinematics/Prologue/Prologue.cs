using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// The prologue: two minutes and thirteen seconds of film. The sound mix is the clock. The Earth at both ends is drawn live; what lies between is on the reel (PReel.cs),
/// which is kept in step with the mix, so any moment can be opened with "--at seconds".
/// Space pauses, C turns the captions on and off, holding Escape skips.
/// </summary>
public partial class Prologue : Node3D
{
    public const double Black = 0.8, Dry = 120.4, End = 132.4, Total = 133.0;
    internal static Prologue? Now; internal double T => _t; internal bool Rolling => _run && !_done; internal bool Over => _done; internal bool Subs => _subs;
    internal static float SkipHold; internal static bool PausedNow, Waiting;
    readonly ProFrame _f = new(); ProFilm _film = null!; AudioStreamPlayer _sound = null!; List<ProShot3> _shots = null!; readonly List<(double a, double b, string s)> _cues = new();
    double _t; int _shot = -2; string _cap = ""; bool _run, _paused, _done, _subs = true; double[]? _sheet; int _sheetAt, _sheetWait; string _sheetPath = "";

    internal sealed record ProShot3(double In, double Out, ProFilmSet Set, Action<ProFrame, float, double> Do);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; SkipHold = 0; PausedNow = Waiting = false; Game.I.HoldClock = true; Hud.I.Clean = true; Hud.I.Bars(1); if (!Test) Pointer.Mode = Input.MouseModeEnum.Hidden;
        _film = new ProFilm(); AddChild(_film); _shots = ProShotList.Make(_film);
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
        foreach (var n in new[] { "earth_surface.jpg", "earth_clouds.jpg", "earth_height.png", "earth_bath.png" }) ResourceLoader.LoadThreadedRequest("res://assets/textures/prologue/" + n);
        await Frames(2);
        foreach (var s in _shots.Select(s => s.Set).Distinct()) { if (!IsInsideTree() || _done) return; Ensure(s); s.Visible = false; _film.Titles.Tick(0); await Frames(1); Snap(); }
        foreach (var s in _shots) { if (!IsInsideTree() || _done) return; if (_shot >= 0) _shots[_shot].Set.Visible = false; _shot = _shots.IndexOf(s); s.Set.Visible = true; double t = (s.In + s.Out) / 2; Fill(s, t); _f.Fade = 0; _f.Flash = _f.Collapse = _f.Loss = _f.Damage = 0; _film.Titles.Tick(0); _film.Show(_f, t, 0.016, s.Set.Env); await Frames(1); Snap(); }
        _shots[_shot].Set.Visible = false; _shot = -2; await Frames(2); if (!IsInsideTree() || _done) return;
        _ready = (Time.GetTicksMsec() - t0) / 1000.0; GD.Print($"[prologue] ready in {_ready:0.0}s"); _run = true; Waiting = false; Early.First("ship", true); if (Probe || Shot.I.Args.ContainsKey("mute")) AudioServer.SetBusMute(0, true); _sound.Play((float)_t);
    }
    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    void Ensure(ProFilmSet s) { if (s.Ready_) return; s.Ready_ = true; _film.Stage.AddChild(s); s.Build(); }

    double AudioTime() => _sound.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix() - AudioServer.GetOutputLatency();

    public override void _Process(double delta)
    {
        if (_done) return;
        if (!Test && (_run || Waiting))      // while it loads, while it plays and while it is paused
        {
            SkipHold = Input.IsPhysicalKeyPressed(Key.Escape) || Pads.On && Input.IsActionPressed(Nm.Of("leave")) ? Mathf.Min(1, SkipHold + (float)delta / 1.1f) : Mathf.Max(0, SkipHold - (float)delta * 2.5f);
            if (SkipHold >= 1) { Finish(); return; }
        }
        if (!_run) { if (SkipHold > 0) _film.Titles.QueueRedraw(); return; }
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
        if (!_paused && (_t < 12 || _t > 74)) Read(_t is < 12 or > 121 ? 3 : 1);   // where the picture is still, or light
    }

    double _ready; double[]? _cost; int _costAt, _costMode, _costWait; double _costSum; readonly System.Text.StringBuilder _costLog = new(); static readonly string[] CostModes = { "all", "-ssao", "-volfog", "-ssr", "-glow", "-dof", "-msaa", "-shadow", "-cards", "scale.77" };
    /// <summary>"--cost 89,110" measures what each part of the picture costs on this card.</summary>
    void Cost()
    {
        double t = _cost![_costAt]; if (_costAt == 0 && _costMode == 0 && _costWait == 0) _costLog.AppendLine("   time " + string.Join(" ", CostModes.Select(m => m.PadLeft(8)))); Draw(t, 1 / 60.0); var st = _film.Stage; var s = _shots[_shot].Set; var e = (Godot.Environment)s.Env.Duplicate(); var m = CostModes[_costMode];
        if (m == "-ssao") e.SsaoEnabled = false; if (m == "-volfog") e.VolumetricFogEnabled = false; if (m == "-ssr") e.SsrEnabled = false; if (m == "-glow") e.GlowEnabled = false; if (m == "-dof") ((CameraAttributesPractical)_film.Eye.Attributes).DofBlurFarEnabled = ((CameraAttributesPractical)_film.Eye.Attributes).DofBlurNearEnabled = false;
        _film.Eye.Environment = e; st.Msaa3D = m == "-msaa" ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X; st.Scaling3DScale = m == "scale.77" ? 0.77f : 1f; if (_costWait == 0) { RenderingServer.ViewportSetMeasureRenderTime(st.GetViewportRid(), true); foreach (var l in s.FindChildren("*", "Light3D", true, false).OfType<Light3D>()) { if (!l.HasMeta(Nm.Of("sh"))) l.SetMeta(Nm.Of("sh"), l.ShadowEnabled); l.ShadowEnabled = m != "-shadow" && l.GetMeta(Nm.Of("sh")).AsBool(); } foreach (var c in s.FindChildren("*", "MultiMeshInstance3D", true, false).OfType<MultiMeshInstance3D>()) if (c.Multimesh.Mesh is QuadMesh) { if (!c.HasMeta(Nm.Of("v"))) c.SetMeta(Nm.Of("v"), c.Visible); c.Visible = m != "-cards" && c.GetMeta(Nm.Of("v")).AsBool(); } }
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

    static readonly ProLook Print = new(Vector3.One, Vector3.One, Vector3.One, 1f, 1f, 1f, 0.020f, 0f, 0f, 0f, 0f, 0f);      // the reel is finished: it only gets the grain
    void Draw(double t, double delta)
    {
        if (ProReel.Has(t))
        {
            if (_shot >= 0) _shots[_shot].Set.Visible = false; _shot = -3; var f = _f; f.Loss = f.Damage = f.Collapse = f.Flash = f.Ghost = f.SmearZoom = f.SmearRot = f.Barrel = f.Blur = f.Shake = f.Shutter = 0; f.Smear = Vector2.Zero; f.Fade = f.Gain = 1; f.Breathe = 1 / 1.004f; f.Pos = Vector3.Zero; f.At = Vector3.Forward; f.Up = Vector3.Up; f.Lens = 35; f.Near = 0.05f; f.Far = 100; f.ProLook = Print;
            var pic = _film.Reel.At(t, _paused || Test, Test); if (pic == null) f.Fade = 0; _film.Titles.Tick(t); _film.Show(f, t, delta, _shots[0].Set.Env ?? new Godot.Environment(), pic); return;
        }
        _film.Reel.Halt();
        int i = _shots.FindIndex(s => t >= s.In && t < s.Out);
        if (i != _shot) { if (_shot >= 0) _shots[_shot].Set.Visible = false; _shot = i; _film.Cut(); if (i >= 0) { Ensure(_shots[i].Set); _shots[i].Set.Visible = true; } }
        if (i < 0) { _f.Fade = 0; _f.Loss = _f.Damage = _f.Collapse = _f.Flash = 0; _film.Titles.Tick(t); _film.Show(_f, t, delta, _shots[0].Set.Env ?? new Godot.Environment()); return; }
        var s = _shots[i]; Fill(s, t); _film.Titles.Tick(t); _film.Show(_f, t, delta, s.Set.Env);
    }

    void Fill(ProShot3 s, double t)
    {
        var f = _f; f.Up = Vector3.Up; f.Roll = 0; f.Lens = 35; f.Focus = 4; f.Blur = 0.05f; f.Shake = 0.03f; f.Near = 0.05f; f.Far = 3000; f.Shutter = 0.016f; f.Barrel = 0.018f; f.Lod = 2f; f.Ghost = f.SmearZoom = f.SmearRot = f.Flash = f.Damage = f.Loss = f.Collapse = 0; f.Fade = f.Breathe = f.Gain = 1; f.Smear = Vector2.Zero; f.ProLook = s.Set.ProLook;
        s.Set.Tick(t); s.Do(f, (float)((t - s.In) / (s.Out - s.In)), t);
    }

    // "--probe name" plays the film with the sound muted and writes down how smoothly each shot ran and how far picture and sound drifted
    readonly Dictionary<int, (int n, double sum, double max, double gpu)> _note = new(); double _drift, _reelOff; int _was = -9;
    void Note(double delta)
    {
        if (_was != _shot) { _was = _shot; RenderingServer.ViewportSetMeasureRenderTime(_film.Stage.GetViewportRid(), true); }
        _note.TryGetValue(_shot, out var q); _note[_shot] = (q.n + 1, q.sum + delta, Math.Max(q.max, delta), Math.Max(q.gpu, RenderingServer.ViewportGetMeasuredRenderTimeGpu(_film.Stage.GetViewportRid()))); if (_sound.Playing && _t > 1) _drift = Math.Max(_drift, Math.Abs(AudioTime() - _t)); if (_shot == -3 && _t > ProReel.Pieces[0].In + 1) _reelOff = Math.Max(_reelOff, Math.Abs(_film.Reel.Off));
    }
    void SaveNote()
    {
        var b = new System.Text.StringBuilder(); b.AppendLine($"black screen before the film {_ready:0.0} s"); foreach (var (k, q) in _note.OrderBy(x => x.Key)) b.AppendLine($"{(k < 0 ? 0 : _shots[k].In),7:0.00} {(k == -3 ? "reel" : k < 0 ? "black" : _shots[k].Set.GetType().Name),-12} frames {q.n,4}  mean {q.sum / q.n * 1000,5:0.0} ms  worst {q.max * 1000,5:0.0} ms  gpu worst {q.gpu,5:0.0} ms");
        b.AppendLine($"the reel was at most {_reelOff * 1000:0} ms off and jumped {_film.Reel.Jumps} times"); b.AppendLine($"greatest drift between sound and picture {_drift * 1000:0} ms, window {GetWindow().Size}, stage {_film.Stage.Size} x {_film.Stage.Scaling3DScale:0.00}"); var dir = ProjectSettings.GlobalizePath("res://captures"); Directory.CreateDirectory(dir); File.WriteAllText($"{dir}/{Shot.I.Arg("probe")}.log", b.ToString());
    }

    void Captions()
    {
        var c = ""; if (_subs) foreach (var q in _cues) if (_t >= q.a && _t < q.b) { c = q.s; break; }
        if (c == _cap) return; _cap = c; Hud.I.Caption("", c == "" ? "" : "\n" + c);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_done || !_run || e is not InputEventKey { Pressed: true, Echo: false } k) { if (e is InputEventJoypadButton { Pressed: true } b && _run && !_done) { if (b.ButtonIndex is JoyButton.A or JoyButton.Start) Pause(); else if (b.ButtonIndex == JoyButton.Y) { _subs = !_subs; Captions(); } } return; }
        switch (k.PhysicalKeycode)
        {
            case Key.Space: Pause(); break;
            case Key.C: _subs = !_subs; Captions(); break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }
    // ---- the ship is read from the disk while the film plays, so that it stands soon after the last picture ----
    static readonly string[] Shelves = { "res://assets/models/ark", "res://assets/models/props", "res://assets/models/ext", "res://assets/textures", "res://assets/textures/space" };
    static readonly Queue<string> _toRead = new(); static readonly List<string> _reading = new(); static bool _listed;
    static void List()
    {
        if (_listed) return; _listed = true;
        foreach (var d in Shelves) if (DirAccess.DirExistsAbsolute(d)) foreach (var f in DirAccess.GetFilesAt(d).Select(f => f.EndsWith(".import") ? f[..^7] : f).Distinct()) if (f.EndsWith(".glb") || f.EndsWith(".png") || f.EndsWith(".jpg")) _toRead.Enqueue(d + "/" + f);
    }
    /// <summary>Takes in what has been read and asks for more, "hands" files at a time. True when there is nothing left to read.</summary>
    static bool Read(int hands)
    {
        List(); for (int i = _reading.Count - 1; i >= 0; i--)
        {
            var p = _reading[i]; var st = ResourceLoader.LoadThreadedGetStatus(p); if (st == ResourceLoader.ThreadLoadStatus.InProgress) continue; _reading.RemoveAt(i);
            if (st == ResourceLoader.ThreadLoadStatus.Loaded) { var got = ResourceLoader.LoadThreadedGet(p); Keep.Load<Resource>(p); GC.KeepAlive(got); break; }   // one a frame
        }
        while (_reading.Count < hands && _toRead.Count > 0) { var p = _toRead.Dequeue(); if (ResourceLoader.LoadThreadedRequest(p) == Error.Ok) _reading.Add(p); }
        return _toRead.Count == 0 && _reading.Count == 0;
    }
    bool _leaving;
    /// <summary>The film is over or skipped: if the ship is not read yet, the cursor blinks in the dark until it is.</summary>
    async void Leave()
    {
        _leaving = true; Waiting = true; while (IsInsideTree() && !Read(6)) { _film.Titles.Tick(0); await Frames(1); }
        while (IsInsideTree() && Director.I.Busy) await Frames(1);   // it would not listen
        if (!IsInsideTree()) return; Waiting = false; Director.I.AfterPrologue();
    }

    /// <summary>For tests: go to a moment of the film, sound and all.</summary>
    internal void Jump(double t) { _t = t; if (_sound.Playing) _sound.Seek((float)t); }
    void Pause() { _paused = !_paused; PausedNow = _paused; _sound.StreamPaused = _paused; }

    void Finish()
    {
        if (_done) return; _done = true; Waiting = false; _sound.Stop(); Hud.I.Caption("", ""); Hud.I.Clean = false; Hud.I.Bars(0); _f.Fade = 0; _f.Loss = _f.Damage = _f.Collapse = _f.Flash = 0; if (_shot >= 0) _shots[_shot].Set.Visible = false; _film.Show(_f, _t, 1, _shots[0].Set.Env ?? new Godot.Environment()); Game.I.HoldClock = false; SkipHold = 0; PausedNow = false; Pointer.Mode = Input.MouseModeEnum.Captured;
        if (Probe) SaveNote();
        if (Test || Probe) { GetTree().Quit(); return; }
        if (Shot.I.Args.ContainsKey("after")) GetTree().Root.AddChild(new ProAfter());
        Leave();
    }
    public override void _EnterTree()
    {
        Now = this; if (Shot.I.Arg("film") != "" && ProWatch.I == null) GetTree().Root.CallDeferred(Node.MethodName.AddChild, new ProWatch()); if (Shot.I.Arg("skips") != "" && ProSkips.I == null) GetTree().Root.CallDeferred(Node.MethodName.AddChild, new ProSkips());
    }
    public override void _ExitTree() { if (Now == this) Now = null; Game.I.HoldClock = false; Hud.I.Clean = false; Waiting = false; }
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

/// <summary>What the two scripted runs of the film write down: beside the pictures, or where "--out" says.</summary>
internal static class ProNote
{
    public static string Dir => Shot.I.Arg("out") is { Length: > 0 } o ? o : ProjectSettings.GlobalizePath("res://captures");
    public static void Picture(Node n, string name) => n.GetViewport().GetTexture()?.GetImage()?.SaveJpg($"{Dir}/{name}.jpg", 0.9f);
    /// <summary>How bright the screen is, 0 to 1, from a small copy of it.</summary>
    public static float Light(Node n) { if (n.GetViewport().GetTexture()?.GetImage() is not { } i || i.IsEmpty()) return 1; i.Resize(48, 27, Image.Interpolation.Bilinear); float s = 0; for (int y = 0; y < 27; y++) for (int x = 0; x < 48; x++) s += i.GetPixel(x, y).Luminance; return s / (48 * 27); }
}

/// <summary>"--film NAME" watches one whole run at its own pace, from Begin to the pod: loading, the slowest second, and how long the screen stays dark at the hand-over.</summary>
internal sealed partial class ProWatch : Node
{
    public static ProWatch? I; readonly System.Text.StringBuilder _b = new(); double _open, _roll = -1, _first = -1, _over = -1, _ship = -1, _seen = -1, _sec, _worst, _worstAt, _low = 1e9, _lowAt, _tick; int _n; bool _shot; string Name_ => Shot.I.Arg("film");
    static double Clock => Time.GetTicksUsec() / 1e6; void Log(string s) { _b.AppendLine($"{Clock,7:0.0} s  {s}"); File.WriteAllText($"{ProNote.Dir}/film_{Name_}.log", _b.ToString()); }
    // where a long frame spends its time: between the last physics step, the last script and the picture
    double _mark = -1; string _what = ""; int[] _pipes = new int[5];
    void Mark(string now) { double t = Clock; if (_over >= 0 && _mark >= 0 && t - _mark > 0.12) { var p = Pipes(); Log($"      {t - _mark:0.00} s between {_what} and {now}; pipelines made: mesh {p[1] - _pipes[1]}, surface {p[2] - _pipes[2]}, draw {p[3] - _pipes[3]}, special {p[4] - _pipes[4]}; {Shot.Doing}"); } _pipes = Pipes(); _mark = Clock; _what = now; }
    static int[] Pipes() => Enumerable.Range(6, 5).Select(i => (int)RenderingServer.GetRenderingInfo((RenderingServer.RenderingInfo)i)).ToArray();
    public override void _PhysicsProcess(double delta) => Mark("the scripts of a physics step");
    void Marks() { RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePreDraw, Callable.From(() => Mark("the start of drawing"))); RenderingServer.Singleton.Connect(RenderingServer.SignalName.FramePostDraw, Callable.From(() => Mark("the end of drawing"))); }
    readonly List<(double t, string s)> _doing = new(); volatile bool _stop;
    void Spy() { var t = new System.Threading.Thread(() => { string was = ""; while (!_stop) { var d = Shot.Doing; if (d != was) { was = d; lock (_doing) _doing.Add((Clock, d)); } System.Threading.Thread.Sleep(15); } }) { IsBackground = true }; t.Start(); }
    void Told(double from) { lock (_doing) { var l = _doing.Where(x => x.t >= from - 0.05).ToList(); var sum = new Dictionary<string, double>(); for (int i = 0; i < l.Count; i++) { double d = (i + 1 < l.Count ? l[i + 1].t : Clock) - l[i].t; sum[l[i].s] = sum.GetValueOrDefault(l[i].s) + d; } foreach (var (k, v) in sum.OrderByDescending(x => x.Value).Take(14)) Log($"      {v,5:0.0} s  {k}"); } }
    public override void _Ready() { I = this; ProcessMode = ProcessModeEnum.Always; ProcessPriority = 900; _open = Clock; Spy(); Marks(); Log("the film's scene is open, the screen is black"); }
    public override void _Process(double delta)
    {
        Mark("the last script of a frame"); double t = Clock; if (_over < 0 && Prologue.Now is { } p)
        {
            if (!p.Rolling) return; if (_roll < 0) { _roll = t; Log($"the film rolls, {t - _open:0.0} s after its scene opened"); return; }
            if (_first < 0 && p.T > Prologue.Black && ProNote.Light(this) > 0.004f) { _first = t; Log($"first picture, {t - _open:0.0} s after the scene opened, at {p.T:0.0} s of the film"); if (Shot.I.Arg("roll") != "") { Drive.Finish(this, $"first picture {t - _open:0.0} s after the film's scene opened"); SetProcess(false); } return; }
            _n++; _sec += delta; if (delta > _worst) { _worst = delta; _worstAt = p.T; } if (_sec >= 1) { double f = _n / _sec; if (f < _low) { _low = f; _lowAt = p.T; } _n = 0; _sec = 0; }
            if (p.T > Prologue.Total - 0.1) { _over = t; Log($"the film is over after {t - _roll:0.0} s. Slowest second {_low:0} frames, at {_lowAt:0} s. Longest single frame {_worst * 1000:0} ms, at {_worstAt:0.0} s"); } return;
        }
        if (_over < 0) return; if (_ship < 0) { if (ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy) { _ship = t; Log($"the ship stands, {t - _over:0.0} s after the film, stage {Game.I.Stage}, at {Ark.I!.Here}"); } return; }
        _tick += delta; if (_seen < 0) { if (_tick < 0.1) return; _tick = 0; if (ProNote.Light(this) > 0.006f) { _seen = t; Log($"something can be seen, {t - _over:0.0} s after the film"); Told(_over); _stop = true; ProNote.Picture(this, $"film_{Name_}_wake"); } else if (t - _ship > 25) { Log("PROBLEM: dark for 25 s"); GetTree().Quit(); } return; }
        if (!_shot && t - _seen > 4) { _shot = true; ProNote.Picture(this, $"film_{Name_}_pod"); } if (t - _seen > 9) { Log($"nine seconds later: {Engine.GetFramesPerSecond():0} frames a second, stage {Game.I.Stage}, video memory {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB. FILM DONE"); SetProcess(false); GetTree().Quit(); }
    }
    public override void _ExitTree() => I = null;
}

/// <summary>"--skips load,2,30,125" holds Escape at each of those moments and sees whether the pod is there afterwards.</summary>
internal sealed partial class ProSkips : Node
{
    public static ProSkips? I; readonly System.Text.StringBuilder _b = new(); void Log(string s) { _b.AppendLine($"{Time.GetTicksMsec() / 1000.0,7:0.0} s  {s}"); File.WriteAllText($"{ProNote.Dir}/skips.log", _b.ToString()); }
    static void Key(bool down) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Godot.Key.Escape, Keycode = Godot.Key.Escape, Pressed = down });
    async Task<bool> Until(Func<bool> f, double max) { var t = Time.GetTicksMsec(); while (!f()) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if ((Time.GetTicksMsec() - t) / 1000.0 > max) return false; } return true; }
    async Task Wait(double s) { var t = Time.GetTicksMsec(); await Until(() => (Time.GetTicksMsec() - t) / 1000.0 >= s, s + 5); }
    public override async void _Ready()
    {
        I = this; ProcessMode = ProcessModeEnum.Always; int good = 0; var list = Shot.I.Arg("skips").Split(',');
        for (int i = 0; i < list.Length; i++)
        {
            var at = list[i]; if (i > 0) { Game.I.NewGame(); Director.I.Goto("res://scenes/prologue.tscn", 0.2f, 0f); await Until(() => Prologue.Now != null, 20); }
            await Until(() => !Director.I.Busy, 20); if (at == "load") await Until(() => Prologue.Waiting, 20); else { if (!await Until(() => Prologue.Now is { Rolling: true }, 40)) { Log($"{at}: PROBLEM, the film did not start"); break; } await Wait(0.3); if (at != "paused") Prologue.Now!.Jump(Shot.F(at)); await Wait(0.4); if (at == "paused") { Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Godot.Key.Space, Keycode = Godot.Key.Space, Pressed = true }); await Wait(0.1); Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Godot.Key.Space, Keycode = Godot.Key.Space, Pressed = false }); await Wait(0.3); } }
            var film = Prologue.Now; var t = Time.GetTicksMsec(); Key(true); bool left = await Until(() => film is not { Rolling: true } && !(film is not null && GodotObject.IsInstanceValid(film) && !film.Over), 6); double hold = (Time.GetTicksMsec() - t) / 1000.0; Key(false); t = Time.GetTicksMsec();
            bool ship = await Until(() => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 40); double ark = (Time.GetTicksMsec() - t) / 1000.0; bool ok = left && ship && Game.I.Stage == Ascension.Core.Stage.Waking; if (ok) good++; Log($"{at}: held {hold:0.0} s, the ship stands {ark:0.0} s later, stage {Game.I.Stage}" + (ok ? " ok" : " PROBLEM")); await Wait(1.0);
        }
        Log($"SKIPS DONE, {good} of {list.Length}"); GetTree().Quit();
    }
    public override void _ExitTree() => I = null;
}
