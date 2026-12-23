using Godot;

namespace Ascension;

/// <summary>
/// Autoload. Plays sound by cue name. A cue is a file in assets/audio/ (ogg or wav); numbered
/// takes (step_grate_1, step_grate_2) are picked at random. Missing sounds are skipped quietly.
/// Play and At always end by themselves; only Loop, Bed and Swell go on, and they use their own copy of the sound.
/// A sound placed in one stop of the ship is not heard in another through a wall: see <see cref="Hearing"/>.
/// </summary>
public partial class Sfx : Node
{
    public static Sfx I { get; private set; } = null!;
    readonly Dictionary<string, List<AudioStream>> _cues = new();
    readonly HashSet<string> _missing = new();
    readonly Random _r = new();
    AudioStreamPlayer _musicA = null!, _musicB = null!;
    string _music = "";

    public override void _EnterTree()
    {
        I = this; ProcessMode = ProcessModeEnum.Always;
        _musicA = new AudioStreamPlayer { Bus = "Music", VolumeDb = -60 }; _musicB = new AudioStreamPlayer { Bus = "Music", VolumeDb = -60 };
        AddChild(_musicA); AddChild(_musicB);
        var dir = DirAccess.Open("res://assets/audio");
        if (dir == null) return;
        foreach (var raw in dir.GetFiles())
        {
            var f = raw.EndsWith(".import") ? raw[..^7] : raw;
            if (!(f.EndsWith(".ogg") || f.EndsWith(".wav") || f.EndsWith(".mp3"))) continue;
            var name = f[..f.LastIndexOf('.')];
            Register(name, f);
            int u = name.LastIndexOf('_');
            if (u > 0 && int.TryParse(name[(u + 1)..], out _)) Register(name[..u], f);
        }
    }

    readonly Dictionary<string, List<string>> _files = new();
    void Register(string cue, string file)
    {
        if (!_files.TryGetValue(cue, out var l)) _files[cue] = l = new();
        if (!l.Contains(file)) l.Add(file);
    }

    /// <summary>For listening tests: what it says yes to is not played (his own steps, while the ship is measured).</summary>
    public static Func<string, bool>? Deaf;

    public AudioStream? Find(string cue)
    {
        if (Deaf?.Invoke(cue) == true) return null;
        if (!_cues.TryGetValue(cue, out var list))
        {
            list = new();
            if (_files.TryGetValue(cue, out var files))
                foreach (var f in files) if (Keep.Load<AudioStream>($"res://assets/audio/{f}") is { } s) list.Add(s);
            _cues[cue] = list;
        }
        if (list.Count == 0) { if (_missing.Add(cue)) GD.Print($"[sfx] no sound for '{cue}'"); return null; }
        // never the same take twice running: the ear knows it at once
        if (list.Count == 1) return list[0]; int i; if (_last.TryGetValue(cue, out int was)) { i = _r.Next(list.Count - 1); if (i >= was) i++; } else i = _r.Next(list.Count); _last[cue] = i; return list[i];
    }
    readonly Dictionary<string, int> _last = new();
    /// <summary>What has several takes is also never quite the same height. What has only one may have to join another sound to the sample, so it is left alone.</summary>
    float Shade(string cue) => _cues.TryGetValue(cue, out var l) && l.Count > 1 ? 1 + 0.024f * ((float)_r.NextDouble() - 0.5f) : 1;

    /// <summary>When the game is paused its sounds stop where they are and go on from there; only the menu's own are still heard. What is timed to a picture would fall out of step otherwise.</summary>
    static ProcessModeEnum Halts(string bus) => bus == "Ui" ? ProcessModeEnum.Always : ProcessModeEnum.Pausable;
    /// <summary>For listening tests: told of every sound that begins, with its level and where it is.</summary>
    public static Action<string, float, string>? Told;

    /// <summary>Play once, not placed in the world.</summary>
    public AudioStreamPlayer? Play(string cue, float db = 0, float pitch = 1f, string bus = "Fx")
    {
        if (Find(cue) is not { } s) return null;
        var p = new AudioStreamPlayer { Stream = s, VolumeDb = db, PitchScale = pitch * Shade(cue), Bus = bus, ProcessMode = Halts(bus) };
        AddChild(p); p.Finished += p.QueueFree; p.Play(); Told?.Invoke(cue, db, bus);
        return p;
    }

    /// <summary>Play once at a place in the ship.</summary>
    public AudioStreamPlayer3D? At(string cue, Node3D where, float db = 0, float pitch = 1f, float range = 14f)
    {
        if (!where.IsInsideTree() || Find(cue) is not { } s) return null;
        float ear = Hearing.Of(Hearing.Place(where), where.GlobalPosition); if (ear < 0.03f) return null;
        // too far off to be heard at all: then there is no sense in playing it (a crawler takes three steps a second)
        if (GetViewport()?.GetCamera3D() is { } eye && eye.GlobalPosition.DistanceSquaredTo(where.GlobalPosition) > range * range * 1.2f) return null;
        var p = Make3D(s, db + Mathf.LinearToDb(ear), pitch * Shade(cue), range); where.AddChild(p); p.Finished += p.QueueFree; p.Play(); Told?.Invoke(cue, db + Mathf.LinearToDb(ear), $"at {where.GlobalPosition.DistanceTo(GetViewport()?.GetCamera3D()?.GlobalPosition ?? default):0.0} m in {Hearing.Place(where)}");
        return p;
    }

    /// <summary>A looping sound attached to something. Stop it by freeing the player.</summary>
    public AudioStreamPlayer3D? Loop(string cue, Node3D where, float db = 0, float range = 14f, float pitch = 1f)
    {
        // the bed of a place is played once, for the whole place (ArkScene). A marker that asks for it again would double it
        if (cue.StartsWith("bed_") && Hearing.Place(where) is "glass_bridge" or "cabin") return null;
        if (Find(cue) is not { } f) return null; var s = Round(f);
        var p = Make3D(s, db, pitch, range); p.Bus = "Ship"; p.VolumeDb = -80; where.AddChild(p); _machines.Add(new Machine { P = p, Db = db, Place = Hearing.Place(where), Where = where });
        p.Ready += () => p.Play((float)(_r.NextDouble() * Math.Max(0.01, s.GetLength())));
        if (p.IsInsideTree() && !p.Playing) p.Play((float)(_r.NextDouble() * Math.Max(0.01, s.GetLength())));
        return p;
    }

    // machines that hum: each is as loud as the way to it is open, and rests when nothing of it gets through
    sealed class Machine { public AudioStreamPlayer3D P = null!; public Node3D Where = null!; public string Place = ""; public float Db, Level = 0.003f; }
    readonly List<Machine> _machines = new(); float _listen;
    void Listen(float d)
    {
        for (int i = _machines.Count - 1; i >= 0; i--)
        {
            var m = _machines[i]; if (!IsInstanceValid(m.P) || !m.P.IsInsideTree()) { if (!IsInstanceValid(m.P)) _machines.RemoveAt(i); continue; }
            float want = Hearing.Of(m.Place, m.Where.GlobalPosition); if (want == m.Level) continue; m.Level = Mathf.MoveToward(m.Level, want, d * 1.6f);
            m.P.VolumeDb = m.Db + Mathf.LinearToDb(Mathf.Max(m.Level, 0.0001f)); bool rest = m.Level < 0.004f; if (m.P.StreamPaused != rest) m.P.StreamPaused = rest;
        }
    }

    /// <summary>A looping sound that is everywhere (room tone). It begins somewhere in the middle: he walks in and out of places all the time and would soon know the opening of each.</summary>
    public AudioStreamPlayer? Bed(string cue, float db = 0, string bus = "Ship")
    {
        if (Find(cue) is not { } s) return null;
        var p = new AudioStreamPlayer { Stream = Round(s), VolumeDb = db, Bus = bus, ProcessMode = Halts(bus) }; AddChild(p); p.Play((float)(_r.NextDouble() * Math.Max(0, s.GetLength() - 1))); Told?.Invoke(cue, db, bus + ", goes on");
        return p;
    }

    /// <summary>
    /// Several sounds one straight after another, joined to the sample, which no timer in the game can do. Each has to be cut for the next (see "Joins" in data/cues.md).
    /// A cue with a star goes round until the row is faded out.
    /// </summary>
    public AudioStreamPlayer? Row(float db, string bus, params string[] cues)
    {
        var l = new List<AudioStream>(); foreach (var c in cues) { bool round = c.EndsWith('*'); if (Find(c.TrimEnd('*')) is not { } s) return null; for (int i = 0; i < (round ? 8 : 1); i++) l.Add(s); }
        var row = new AudioStreamPlaylist { StreamCount = l.Count, Loop = false, Shuffle = false, FadeTime = 0.001f }; for (int i = 0; i < l.Count; i++) row.SetListStream(i, l[i]);
        var p = new AudioStreamPlayer { Stream = row, VolumeDb = db, Bus = bus, ProcessMode = Halts(bus) }; AddChild(p); p.Finished += p.QueueFree; p.Play(); Told?.Invoke(string.Join(" + ", cues), db, bus); return p;
    }

    /// <summary>A loop that swells up while something moves, everywhere. Hand it to Fade when the thing stops.</summary>
    public AudioStreamPlayer? Swell(string cue, float db = 0, float seconds = 0.7f, string bus = "Fx") { var p = Bed(cue, -40, bus); if (p != null) CreateTween().TweenProperty(p, "volume_db", db, seconds).SetEase(Tween.EaseType.Out); return p; }
    public void Fade(AudioStreamPlayer? p, float seconds = 0.5f) { if (p == null || !IsInstanceValid(p)) return; var t = CreateTween(); t.TweenProperty(p, "volume_db", -50f, seconds).SetEase(Tween.EaseType.In); t.TweenCallback(Callable.From(() => { if (IsInstanceValid(p)) p.QueueFree(); })); }

    static AudioStreamPlayer3D Make3D(AudioStream s, float db, float pitch, float range) => new()
    { Stream = s, VolumeDb = db, MaxDb = Mathf.Min(3, db + 4), PitchScale = pitch, MaxDistance = range, UnitSize = range * 0.22f, Bus = "Fx", AttenuationFilterCutoffHz = 9000, AttenuationFilterDb = -18 };

    /// <summary>A sound that never ends, for somebody who has a player of their own. The file itself is shared: whoever sets Loop on it sets it for the whole game.</summary>
    public AudioStream? Endless(string cue) => Find(cue) is { } s ? Round(s) : null;

    /// <summary>A copy of the sound that goes round. The file itself is shared by everyone who plays it once, so it must never be told to loop: that is how a scan of three seconds became a wind that never stopped.</summary>
    AudioStream Round(AudioStream s)
    {
        if (_round.TryGetValue(s, out var had)) return had; var c = (AudioStream)s.Duplicate();
        if (c is AudioStreamOggVorbis o) o.Loop = true;
        else if (c is AudioStreamMP3 m) m.Loop = true;
        else if (c is AudioStreamWav w) { w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; w.LoopEnd = (int)(w.GetLength() * w.MixRate); }
        return _round[s] = c;
    }
    readonly Dictionary<AudioStream, AudioStream> _round = new();

    /// <summary>Cross-fade the music. An empty name fades to silence. A looping piece rests for a while, then plays another of its takes.</summary>
    public void Music(string cue, float seconds = 3f, float db = 0f, bool loop = false)
    {
        if (cue == _music) return;
        _music = cue; _musicDb = db; _musicLoop = loop; _musicRest = -1;
        (_musicA, _musicB) = (_musicB, _musicA);
        var old = _musicB; var t = CreateTween(); t.TweenProperty(old, "volume_db", -60f, seconds).SetEase(Tween.EaseType.In); t.TweenCallback(Callable.From(() => { if (_musicA != old) old.Stop(); }));
        if (cue != "") Start(seconds);
    }
    float _musicDb; bool _musicLoop, _breath; double _musicRest = -1; Tween? _rise;
    void Start(float seconds) { if (Find(_music) is not { } s) return; _musicA.Stop(); _rise?.Kill(); _breath = false; _musicA.Stream = s; _musicA.VolumeDb = -40; _musicA.Play(); _rise = CreateTween(); _rise.TweenProperty(_musicA, "volume_db", _musicDb, seconds).SetEase(Tween.EaseType.Out); }
    public override void _Process(double delta)
    {
        if ((_listen += (float)delta) > 0.04f) { Listen(_listen); _listen = 0; } Follow((float)Math.Min(delta, 0.1)); Breathe((float)Math.Min(delta, 0.1));
        if (!_musicLoop || _music == "") return;
        // a piece is written as a circle; played once it would stop in the middle of its own last chord. So it breathes out
        if (_musicA.Playing) { _musicRest = -1; if (!_breath && _musicA.Stream is { } m && m.GetLength() - _musicA.GetPlaybackPosition() < 9) { _breath = true; _rise?.Kill(); _rise = CreateTween(); _rise.TweenProperty(_musicA, "volume_db", -60f, 8.8).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad); } return; }
        if (_musicRest < 0) _musicRest = _r.Next(6, 22); _musicRest -= delta; if (_musicRest <= 0) { _musicRest = -1; Start(2f); }
    }
}
