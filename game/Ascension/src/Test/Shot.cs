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
    double _t, _next, _dieAt; int _n; Camera3D? _cam; readonly System.Text.StringBuilder _log = new(); ulong _t0;

    public override void _EnterTree()
    {
        I = this; ProcessMode = ProcessModeEnum.Always; ProcessPriority = 1000;
        var a = OS.GetCmdlineUserArgs().ToList();
        if (a.Count == 0 && Godot.FileAccess.FileExists("res://autotest.txt")) a = Godot.FileAccess.GetFileAsString("res://autotest.txt").Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        for (int i = 0; i < a.Count; i++) if (a[i].StartsWith("--")) Args[a[i][2..]] = i + 1 < a.Count && !a[i + 1].StartsWith("--") ? a[++i] : "1";
        _dieAt = Args.ContainsKey("gpu") || Args.ContainsKey("play") || Args.ContainsKey("shot") || Args.ContainsKey("views") ? F(Arg("max", "170")) : 0;
        Gfx.ShotMode = (Args.ContainsKey("shot") || Args.ContainsKey("views")) && !Args.ContainsKey("gpu");
        if (Args.TryGetValue("haste", out var h)) Say.Haste = F(h);
        if (Args.TryGetValue("stage", out var s) && Enum.TryParse<Stage>(s, true, out var st)) CallDeferred(nameof(ForceStage), (int)st);
        _next = Args.TryGetValue("shot-time", out var t) ? F(t) : 1.0;
        _t0 = Time.GetTicksMsec();
    }

    void ForceStage(int s) => Game.I.S.Stage = (Stage)s;
    public override void _Ready()
    {
        Gfx.Apply(GetViewport(), Gfx.Level.High);
        if (Args.ContainsKey("gpu")) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        if (Args.TryGetValue("window", out var w)) { DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed); var p = w.Split('x'); DisplayServer.WindowSetSize(new Vector2I(int.Parse(p[0]), int.Parse(p[1]))); }
    }
    public static double F(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    public string Arg(string k, string d = "") => Args.TryGetValue(k, out var v) ? v : d;

    /// <summary>Write a line to the review log (saved beside the pictures).</summary>
    public void Log(string s) { _log.AppendLine($"{_t,8:0.00} {s}"); GD.Print(s); }

    public override void _Process(double delta)
    {
        // a review run never outlives its welcome on Praj's PC
        if (_dieAt > 0 && (Time.GetTicksMsec() - _t0) / 1000.0 > _dieAt) { _dieAt = 0; Log("TIME LIMIT reached"); SaveLog(Args.ContainsKey("play") ? "res://captures/play.png" : Arg("shot", "res://captures/views.png")); GetTree().Quit(); return; }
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

    public void Grab(string path)
    {
        var img = GetViewport().GetTexture().GetImage();
        if (path.StartsWith("res://") || path.StartsWith("user://")) path = ProjectSettings.GlobalizePath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (path.EndsWith(".jpg")) img.SaveJpg(path, 0.92f); else img.SavePng(path);
        Log($"[shot] {path} at {_t:0.00}s, draw calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}, tris {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}, vram {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576} MB, wall {(Time.GetTicksMsec() - _t0) / 1000.0:0.0}s");
    }

    public void SaveLog(string beside) { try { var p = beside.StartsWith("res://") ? ProjectSettings.GlobalizePath(beside) : beside; File.WriteAllText(Path.ChangeExtension(p, ".log"), $"gpu {RenderingServer.GetVideoAdapterName()}\n{_log}"); } catch { } }
}
