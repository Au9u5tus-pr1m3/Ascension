using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// Autoload. Speaks lines from data/lines.json as captions, with a voice file if one exists at
/// assets/voice/{id}.ogg, .mp3 or .wav. Lines queue, so nobody talks over anybody.
/// </summary>
public partial class Say : Node
{
    public static Say I { get; private set; } = null!;
    public sealed record LineDef(string Id, string Who, string Text, string Note = "", double Gap = 0.35);
    readonly Dictionary<string, LineDef> _lines = new();
    readonly Queue<(LineDef line, TaskCompletionSource done, Func<bool>? still)> _queue = new();
    AudioStreamPlayer _voice = null!;
    bool _busy; int _epoch; TaskCompletionSource? _next; double _since;
    /// <summary>He is held where he is and can only listen: Space (or Enter) goes on to the next line. Off everywhere else, where that key has work of its own.</summary>
    public bool MaySkip;
    /// <summary>Speeds captions up in automated playthroughs.</summary>
    public static double Haste { get; set; } = 1.0;
    /// <summary>The same, for everything that already runs on game time: 1 whenever the engine itself has been sped up.</summary>
    public static double Pace => Engine.TimeScale > 1.01 ? 1 : Haste;

    public bool Busy => _busy || _queue.Count > 0;
    public bool Has(string id) => _lines.ContainsKey(id);
    /// <summary>A recorded voice is being heard (captions alone do not count).</summary>
    public bool Speaking => _voice.Playing;

    public override void _EnterTree()
    {
        I = this; ProcessMode = ProcessModeEnum.Always;
        _voice = new AudioStreamPlayer { Bus = "Voice" }; AddChild(_voice);
        foreach (var file in new[] { "lines.json", "lines_survey.json", "lines_jobs.json", "lines_ship.json", "lines_land.json" }) LoadFile("res://data/" + file);
    }

    void LoadFile(string path)
    {
        if (!Godot.FileAccess.FileExists(path)) return;
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                string S(string k) => e.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
                var gap = e.TryGetProperty("gap", out var g) ? g.GetDouble() : 0.35;
                _lines[S("id")] = new LineDef(S("id"), S("who"), S("text"), S("note"), gap);
            }
        }
        catch (Exception ex) { GD.PushError($"{path}: {ex.Message}"); }
    }

    /// <summary>Say a line and wait for it to finish.</summary>
    public Task Line(string id) => Line(id, null);
    Task Line(string id, Func<bool>? still)
    {
        if (!_lines.TryGetValue(id, out var l)) { GD.PushWarning($"[say] no line '{id}'"); return Task.CompletedTask; }
        var tcs = new TaskCompletionSource(); _queue.Enqueue((l, tcs, still)); if (!_busy) _ = Run(); return tcs.Task;
    }

    /// <summary>Queue several lines and wait for the last.</summary>
    public async Task Lines(params string[] ids) { Task last = Task.CompletedTask; foreach (var id in ids) last = Line(id); await last; }

    /// <summary>Queue lines without waiting.</summary>
    public void Queue(params string[] ids) { foreach (var id in ids) _ = Line(id); }

    /// <summary>Queue lines that only make sense for a while: each is left out if that has passed when its turn comes (he has run on to the next room).</summary>
    public void While(Func<bool> still, params string[] ids) { foreach (var id in ids) _ = Line(id, still); }

    /// <summary>Say the first line of a set not heard yet; start the set again when it is used up.</summary>
    public void OneOf(params string[] ids)
    {
        var fresh = ids.Where(i => !Game.I.S.Heard.Contains(i)).ToArray();
        if (fresh.Length == 0) { foreach (var i in ids) Game.I.S.Heard.Remove(i); fresh = ids; }
        var pick = fresh[Random.Shared.Next(fresh.Length)]; Game.I.S.Heard.Add(pick); Queue(pick);
    }

    /// <summary>A line made at run time (for example with a name in it). Shown, never voiced.</summary>
    public Task Raw(string who, string text) { var tcs = new TaskCompletionSource(); _queue.Enqueue((new LineDef("raw", who, text), tcs, null)); if (!_busy) _ = Run(); return tcs.Task; }

    public void Clear()
    {
        _epoch++; while (_queue.TryDequeue(out var q)) q.done.TrySetResult();
        _voice.Stop(); Hud.I.Caption("", ""); _busy = false;
    }

    /// <summary>
    /// The recording of a line, if there is one. A file dropped into a folder called "voice" beside Ascension.exe plays straight away,
    /// with nothing to rebuild: wk_1.mp3, wk_1.ogg or wk_1.wav for the line wk_1.
    /// </summary>
    static AudioStream? Recording(string id)
    {
        var beside = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".", "voice");
        foreach (var ext in new[] { ".mp3", ".ogg", ".wav" })
        {
            var p = Path.Combine(beside, id + ext); if (!File.Exists(p)) continue;
            try { AudioStream? a = ext switch { ".mp3" => AudioStreamMP3.LoadFromFile(p), ".ogg" => AudioStreamOggVorbis.LoadFromFile(p), _ => AudioStreamWav.LoadFromFile(p) }; if (a != null && a.GetLength() > 0.05) return a; GD.PushWarning($"[voice] could not read {id}{ext}"); } catch (Exception e) { GD.PushWarning($"[voice] {id}{ext}: {e.Message}"); }
        }
        foreach (var ext in new[] { ".ogg", ".mp3", ".wav" }) if (ResourceLoader.Exists($"res://assets/voice/{id}{ext}")) return Keep.Load<AudioStream>($"res://assets/voice/{id}{ext}");
        return null;
    }

    /// <summary>On to the next line. Not in the first third of a second, so that one press is one line.</summary>
    public void Skip() { if (_since > 0.33) { _voice.Stop(); _next?.TrySetResult(); } }
    public override void _Process(double delta) => _since += delta;
    public override void _UnhandledInput(InputEvent e) { if (MaySkip && _busy && !GetTree().Paused && e.IsActionPressed(Nm.Of("confirm"))) { Skip(); GetViewport().SetInputAsHandled(); } }
    async Task Rest(double seconds) => await ToSignal(GetTree().CreateTimer(seconds / Haste, true, false, true), SceneTreeTimer.SignalName.Timeout);

    async Task Run()
    {
        _busy = true; int epoch = _epoch;
        while (_queue.TryDequeue(out var item))
        {
            var (l, done, still) = item; if (still != null && !still()) { done.TrySetResult(); continue; } Game.I.S.Heard.Add(l.Id);
            double seconds = 1.1 + l.Text.Length * 0.052;
            if (Recording(l.Id) is { } a) { _voice.Stream = a; _voice.Play(); seconds = a.GetLength() + 0.15; if (Shot.I.Arg("play") != "") GD.Print($"[voice] {l.Id}: {a.GetType().Name}, {a.GetLength():0.0}s"); }
            Hud.I.Caption(l.Who, l.Text);
            if (Shot.I.Arg("says") != "") Shot.I.Log($"says {l.Id} in {Ark.I?.Here}, {seconds:0.0} s"); _since = 0; var next = _next = new TaskCompletionSource(); await Task.WhenAny(Rest(seconds), next.Task);
            if (epoch != _epoch) { done.TrySetResult(); return; }
            Hud.I.Caption("", "");
            await Rest(next.Task.IsCompleted ? Math.Min(l.Gap, 0.12) : l.Gap);
            done.TrySetResult();
            if (epoch != _epoch) return;
        }
        _busy = false;
    }
}
