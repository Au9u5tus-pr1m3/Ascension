using System.Globalization;
using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Autoload. Takes review pictures and runs scripted playthroughs from the command line:
///   -- --shot out.png [--shot-time s] [--cam x,y,z,rx,ry,rz[,fov]] [--stage Cruise] [--module id] [--every s --count n]
/// On Praj's PC the same options are read from res://autotest.txt, because the connector cannot pass arguments.
/// </summary>
public partial class Shot : Node
{
    public static Shot I { get; private set; } = null!;
    public Dictionary<string, string> Args { get; } = new();
    public bool Active => Args.ContainsKey("shot") || Args.ContainsKey("play") || Args.ContainsKey("views");
    int _child = -1, _again = 1, _nth; string _fresh = ""; double _childDie; string _exe = ""; string[] _exeArgs = []; double _look; System.Diagnostics.Process? _parent; double _t, _next, _dieAt; int _n; Camera3D? _cam; readonly System.Text.StringBuilder _log = new(); ulong _t0;

    /// <summary>What the game is busy with, for the watcher: if the picture ever freezes in a test, this says where.</summary>
    public static volatile string Doing = "starting"; static long _beat;
    void Watch(string to)
    {
        var t = new System.Threading.Thread(() =>
        {
            long last = -1; int still = 0, stuck = 0; string on = ""; while (true)
            {
                System.Threading.Thread.Sleep(1000);
                // pictures go on, but the way from one scene to the next does not
                if (Director.I is { Busy: true } && Doing == on) { if (++stuck is 20 or 60) try { File.AppendAllText(to, $"{DateTime.Now:HH:mm:ss} between two scenes for {stuck}s. Busy with: {Doing}\n"); } catch { } } else { stuck = 0; on = Doing; }
                long b = System.Threading.Interlocked.Read(ref _beat); if (b != last) { last = b; still = 0; continue; }
                if (++still is 8 or 30 or 90) try { File.AppendAllText(to, $"{DateTime.Now:HH:mm:ss} no new frame for {still}s, after {b} frames. Busy with: {Doing}\n"); } catch { }
            }
        }) { IsBackground = true, Name = "watcher" }; t.Start();
    }

    public override void _EnterTree()
    {
        I = this; ProcessMode = ProcessModeEnum.Always; ProcessPriority = 1000;
        var a = OS.GetCmdlineUserArgs().ToList();
        if (a.Count == 0 && Godot.FileAccess.FileExists("res://autotest.txt")) a = Godot.FileAccess.GetFileAsString("res://autotest.txt").Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        for (int i = 0; i < a.Count; i++) if (a[i].StartsWith("--")) Args[a[i][2..]] = i + 1 < a.Count && !a[i + 1].StartsWith("--") ? a[++i] : "1";
        if (Args.Count > 0) { Pointer.Loose = true; InputSetup.Only(FakePad.Device); Aside(); }
        if (Args.Count > 0 && !Args.ContainsKey("disk") && !Args.ContainsKey("kill") && Playing(-1)) { Yield("not started"); return; }
        if (Args.TryGetValue("kill", out var old))
        {
            // stop a game that an earlier test of ours started and that no longer answers
            try { using var z = System.Diagnostics.Process.GetProcessById(int.Parse(old)); if (z.ProcessName.StartsWith("Ascension")) { z.Kill(); GD.Print($"[shot] stopped {z.ProcessName} {old}"); } else GD.Print($"[shot] {old} is {z.ProcessName}, not ours"); } catch (Exception e) { GD.Print($"[shot] {old}: {e.Message}"); }
            Args.Clear(); Args["idle"] = "1"; GetTree().CallDeferred(SceneTree.MethodName.Quit); return;
        }
        if (Args.TryGetValue("exe", out var exe))
        {
            // try the finished, exported game (or "--exe self": this same project) as our own child, wait for it, and end when it does.
            // Its saves and caches go to a test folder beside the project, away from real saves and off drive C.
            var here = ProjectSettings.GlobalizePath("res://"); var data = Path.GetFullPath(here + Arg("data", "../test_data")); Directory.CreateDirectory(data); OS.SetEnvironment("APPDATA", data);
            var c = new List<string>(); if (exe == "self") c.AddRange(new[] { "--path", here }); c.AddRange(new[] { "--log-file", here + "captures/game.log", "--" });
            for (int i = 0; i < a.Count; i++) { if (a[i] is "--exe" or "--data") { i++; continue; } c.Add(a[i]); } c.AddRange(new[] { "--out", here + "captures", "--parent", System.Environment.ProcessId.ToString() });
            _again = int.Parse(Arg("starts", "1")); int si = c.IndexOf("--starts"); if (si >= 0) c.RemoveRange(si, 2); _exe = exe == "self" ? OS.GetExecutablePath() : here + exe; _exeArgs = c.ToArray(); if (_again > 1) File.WriteAllText(here + "captures/starts.log", ""); int fi = c.IndexOf("--fresh"); if (fi >= 0) { c.RemoveRange(fi, 2); _exeArgs = c.ToArray(); _fresh = data; Fresh(); }      // "--fresh 1": every start is the very first one, with no cache at all
            // no sound out of his speakers and no window in his way, from the first moment on ("--sound 1" lets a test be heard)
            var quiet = new List<string> { "--windowed", "--position", "30000,0" }; if (!c.Contains("--sound")) quiet.AddRange(new[] { "--audio-driver", "Dummy" }); _exeArgs = quiet.Concat(_exeArgs).ToArray(); DisplayServer.WindowSetMode(DisplayServer.WindowMode.Minimized);
            _child = OS.CreateProcess(_exe, _exeArgs); GD.Print($"[shot] started {exe} as {_child}"); Args.Clear(); Args["idle"] = "1"; _t0 = Time.GetTicksMsec(); _childDie = F(a.SkipWhile(x => x != "--max").Skip(1).FirstOrDefault() ?? "170") + 30; return;
        }
        if (Args.TryGetValue("parent", out var par)) try { _parent = System.Diagnostics.Process.GetProcessById(int.Parse(par)); } catch { GetTree().Quit(); }
        // in a test, beside the pictures; when somebody plays, in the game's own folder, so a freeze leaves a note to go by
        Watch(Args.ContainsKey("play") ? Arg("out") is { Length: > 0 } wo ? wo + "/frozen.log" : ProjectSettings.GlobalizePath("res://captures/frozen.log") : ProjectSettings.GlobalizePath("user://frozen.log"));
        _dieAt = Args.ContainsKey("gpu") || Args.ContainsKey("play") || Args.ContainsKey("shot") || Args.ContainsKey("views") ? F(Arg("max", "170")) : 0;
        Gfx.ShotMode = (Args.ContainsKey("shot") || Args.ContainsKey("views")) && !Args.ContainsKey("gpu");
        if (Args.TryGetValue("haste", out var h)) Say.Haste = F(h);
        if (Args.TryGetValue("stage", out var s) && Enum.TryParse<Stage>(s, true, out var st)) CallDeferred(nameof(ForceStage), (int)st);
        _next = Args.TryGetValue("shot-time", out var t) ? F(t) : 1.0;
        _t0 = Time.GetTicksMsec();
    }

    // Praj's PC is his. Our tests use the same graphics card, so when he has the finished game open they do not start, and one that is running ends within a few seconds.
    volatile bool _his; double _who, _mem; int _mems;
    /// <summary>Is the finished game open without us having started it? Then somebody plays.</summary>
    static bool Playing(long mine)
    {
        if (!OperatingSystem.IsWindows()) return false; bool any = false;
        try { foreach (var p in System.Diagnostics.Process.GetProcessesByName("Ascension")) using (p) any |= p.Id != System.Environment.ProcessId && p.Id != mine; } catch { } return any;
    }
    /// <summary>He plays something else, with a controller. The same holds then: the card is his ("--his 1" goes on all the same).</summary>
    public void HisPad() { if (Args.Count > 0 && Arg("his") == "" && Arg("idle") == "") _his = true; }
    void Yield(string what)
    {
        string t = $"PRAJ IS PLAYING, this or something else with a controller: this test was {what}"; GD.Print("[shot] " + t); if (_child > 0) OS.Kill(_child); _child = -1; var cap = Arg("out") is { Length: > 0 } o ? o + "/" : ProjectSettings.GlobalizePath("res://captures/");
        foreach (var f in new[] { "play.log", "live.log" }) try { File.AppendAllText(cap + f, t + "\n"); } catch { }
        Args.Clear(); Args["idle"] = "1"; GetTree().CallDeferred(SceneTree.MethodName.Quit);
    }

    void Fresh() { if (_fresh == "") return; var d = $"{_fresh}/cold_{DateTime.Now:HHmmss}"; Directory.CreateDirectory(d); OS.SetEnvironment("APPDATA", d); }
    void ForceStage(int s) => Game.I.S.Stage = (Stage)s;
    public override void _Ready()
    {
        // "--bat try.bat": does the start file work? A copy of it without its last line is run and what it says is written down
        if (Args.TryGetValue("bat", out var bat)) { var said = new Godot.Collections.Array(); int code = OS.Execute("cmd.exe", new[] { "/c", ProjectSettings.GlobalizePath("res://" + bat).Replace('/', '\\') }, said, true); Log($"{bat} ended with {code}: {string.Join(" | ", said.Select(x => x.AsString()))}"); SaveLog("res://captures/play.png"); GetTree().Quit(); return; }
        if (Args.ContainsKey("disk")) { DiskCheck.Run(); SaveLog("res://captures/live.png"); SaveLog("res://captures/play.png"); GetTree().Quit(); return; }
        Gfx.Apply(GetViewport(), Gfx.Level.High); GetTree().Root.SizeChanged += () => Gfx.Apply(GetTree().Root, Gfx.Quality);
        if (Args.ContainsKey("gpu")) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        // The engine throws away a sound's old settings two frames after they change, and the sound thread may still be reading them if frames are only a millisecond or two long
        // (a covered window, a loading screen). That ends the game without a word. A cap keeps two frames longer than any mixing step.
        else if (DisplayServer.GetName() != "headless") Engine.MaxFps = 200;
        if (DisplayServer.GetName() == "headless") GetTree().Root.Size = Arg("root", "1920x1080").Split('x') is [var rw, var rh] ? new Vector2I(int.Parse(rw), int.Parse(rh)) : new Vector2I(1920, 1080);      // --root 1728x1080 tries a 16:10 screen
        if (Args.TryGetValue("window", out var w)) { DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed); var p = w.Split('x'); DisplayServer.WindowSetSize(new Vector2I(int.Parse(p[0]), int.Parse(p[1]))); Aside(); }
    }
    /// <summary>The tests run on Praj's PC while he may be sitting at it. Their window takes no keys and stands beside his last screen, where it is in nobody's way; it draws there all the same.</summary>
    static void Aside()
    {
        if (!OperatingSystem.IsWindows() || DisplayServer.GetName() == "headless") return; DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed); DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.NoFocus, true);
        int right = 0; for (int i = 0; i < DisplayServer.GetScreenCount(); i++) right = Math.Max(right, DisplayServer.ScreenGetPosition(i).X + DisplayServer.ScreenGetSize(i).X); DisplayServer.WindowSetPosition(new Vector2I(right + 200, 0));
    }
    public static double F(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    public string Arg(string k, string d = "") => Args.TryGetValue(k, out var v) ? v : d;

    /// <summary>Where a review file really goes. An exported game cannot write beside itself, so tests name a folder with --out.</summary>
    string Real(string p) { if (Arg("out") is { Length: > 0 } o && p.StartsWith("res://captures")) return o + p["res://captures".Length..]; return p.StartsWith("res://") || p.StartsWith("user://") ? ProjectSettings.GlobalizePath(p) : p; }

    /// <summary>Write a line to the review log (saved beside the pictures).</summary>
    public void Log(string s) { _log.AppendLine($"{_t,8:0.00} {s}"); GD.Print(s); }

    public override void _Process(double delta)
    {
        System.Threading.Interlocked.Increment(ref _beat); if (Args.Count > 0 && (_who += delta) > 3) { _who = 0; long mine = _child; System.Threading.Tasks.Task.Run(() => { if (Playing(mine)) _his = true; }); } if (_his) { _his = false; Yield("stopped"); return; }
        if (_child > 0 && (Time.GetTicksMsec() - _t0) / 1000.0 > _childDie) { OS.Kill(_child); GD.Print("[shot] the game did not answer any more and was stopped"); }
        if (_child > 0 && !OS.IsProcessRunning(_child))
        {
            _child = -1; var cap = ProjectSettings.GlobalizePath("res://captures/"); if (_exeArgs.Length > 0 && _nth + _again > 1)
            {
                // "--starts 12": open and close the game again and again, and write down how each time went
                _nth++; string end = "closed without a word"; try { end = File.ReadAllLines(cap + "play.log").LastOrDefault(l => l.Trim() != "") ?? end; File.WriteAllText(cap + "play.log", ""); } catch { } File.AppendAllText(cap + "starts.log", $"{DateTime.Now:HH:mm:ss} start {_nth}: {(Time.GetTicksMsec() - _t0) / 1000.0:0}s, {end.Trim()}\n");
                if (--_again > 0) { Fresh(); _t0 = Time.GetTicksMsec(); _child = OS.CreateProcess(_exe, _exeArgs); return; } File.WriteAllText(cap + "play.log", "STARTS DONE");
            }
            GD.Print("[shot] the exported game has closed"); GetTree().Quit(); return;
        }
        // "--mem 2": every two seconds a line in mem.log about where the memory goes. Written at once, so it is there after a crash too
        if (Args.TryGetValue("mem", out var me) && (_mem += delta) > F(me)) { _mem = 0; try { if (_mems++ % int.Parse(Arg("blocks", "15")) == 2) File.AppendAllLines(Real("res://captures/mem.log"), DiskCheck.Blocks().Append(DiskCheck.Slots())); File.AppendAllText(Real("res://captures/mem.log"), $"{DateTime.Now:HH:mm:ss} {GetTree().CurrentScene?.Name} {Game.I?.Stage}: {DiskCheck.Parts()}\n"); } catch { } }
        if (Args.TryGetValue("weigh", out var wg) && Ark.I is { Here: not "" } && (_weigh += delta) > F(wg)) { _weigh = double.MinValue; Log(DiskCheck.Shapes()); }
        // stopping the run that started this game stops this game too
        if (_parent != null && (_look += delta) > 0.5) { _look = 0; if (_parent.HasExited) { SaveLog("res://captures/play.png"); GetTree().Quit(); return; } }
        // a review run never outlives its welcome on Praj's PC
        if (_dieAt > 0 && (Time.GetTicksMsec() - _t0) / 1000.0 > _dieAt) { _dieAt = 0; Log("TIME LIMIT reached"); SaveLog(Args.ContainsKey("play") ? "res://captures/play.png" : Arg("shot", "res://captures/views.png")); GetTree().Quit(); return; }
        if (Args.ContainsKey("play") && (_scan += delta) > 1.5) { _scan = 0; Broken(GetTree().Root); }
        if (!Args.TryGetValue("shot", out var path)) return;
        _t += delta;
        if (_cam == null && Args.TryGetValue("cam", out var c))
        {
            var v = c.Split(',').Select(x => (float)F(x)).ToArray();
            _cam = new Camera3D { Fov = v.Length > 6 ? v[6] : 62, Near = 0.03f, Far = 120000 };
            GetTree().Root.AddChild(_cam); _cam.GlobalPosition = new Vector3(v[0], v[1], v[2]); _cam.RotationDegrees = new Vector3(v[3], v[4], v[5]);
        }
        if (_cam != null && !_cam.Current) _cam.MakeCurrent();
        if (_t < _next) return;
        int count = int.Parse(Arg("count", "1"));
        Grab(count > 1 ? path.Insert(path.LastIndexOf('.'), $"_{_n:00}") : path);
        _n++; _next += F(Arg("every", "1"));
        if (_n >= count) { SaveLog(path); GetTree().Quit(); }
    }

    double _scan, _weigh; readonly HashSet<string> _bad = new();
    /// <summary>Names anything whose place has turned into nonsense, once each.</summary>
    void Broken(Node n)
    {
        if (n is Node3D d && !d.GlobalTransform.IsFinite()) { var p = n.GetPath().ToString(); if (_bad.Count < 12 && _bad.Add(p)) { Log($"PROBLEM: broken place at {p}, {n.GetType().Name}, own {d.Transform}"); SaveLog("res://captures/live.png"); } return; }
        foreach (var c in n.GetChildren()) Broken(c);
    }

    public void Grab(string path)
    {
        if (DisplayServer.GetName() == "headless") return; var img = GetViewport().GetTexture().GetImage();
        path = Real(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (path.EndsWith(".jpg")) img.SaveJpg(path, 0.92f); else img.SavePng(path);
        // a picture that is nearly all white means a bad number has got into the light
        var t = (Image)img.Duplicate(); t.Resize(48, 27, Image.Interpolation.Trilinear); int white = 0; for (int y = 0; y < 27; y++) for (int x = 0; x < 48; x++) if (t.GetPixel(x, y).Luminance > 0.93f) white++; if (white > 48 * 27 * 0.22f) Log($"PROBLEM: {100 * white / (48 * 27)}% of {Path.GetFileName(path)} is white");
        Log($"[shot] {path} at {_t:0.00}s, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, tris {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, vram {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB, wall {(Time.GetTicksMsec() - _t0) / 1000.0:0.0}s");
    }

    public void SaveLog(string beside) { try { var p = Real(beside); Directory.CreateDirectory(Path.GetDirectoryName(p)!); File.WriteAllText(Path.ChangeExtension(p, ".log"), $"gpu {RenderingServer.GetVideoAdapterName()}\n{_log}"); } catch { } }
}
