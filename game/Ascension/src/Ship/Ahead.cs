using Godot;

namespace Ascension;

/// <summary>
/// Gets the ship ready in its first dark second, so that nothing stutters later when it is met for the first time.
/// It reads the sounds from disk on the engine's loading threads, makes the endless copies of the room tones,
/// and wakes every stop, and the Stacks between them, once in a small hidden picture, so the graphics card and the physics have already built all they need before a door opens on it.
/// </summary>
public partial class Ahead : Node
{
    readonly Queue<string> _todo = new(), _tones = new(); readonly List<string> _now = new(); readonly Queue<ArkModule> _stops = new(); readonly List<ArkModule> _shown = new(); SubViewport? _view; int _wait = 1, _hollows;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; const string at = "res://assets/audio";
        // the first save works out how to write down everything a game holds, which stopped the picture for a sixteenth of a second 45 seconds after every start: do it once now, and throw it away
        if (Game.I is { } game && typeof(Game).GetField("Json", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(null) is System.Text.Json.JsonSerializerOptions how) try { System.Text.Json.JsonSerializer.Serialize(game.S, how); } catch { }
        if (DirAccess.Open(at) is { } dir)
        {
            var l = dir.GetFiles().Select(f => f.EndsWith(".import") ? f[..^7] : f).Where(f => f.EndsWith(".ogg") || f.EndsWith(".wav")).Distinct().Where(f => !f.StartsWith("mus_")).ToList();      // music is long and fades in: it can wait
            foreach (var f in l) if (f.StartsWith("bed_") || f.StartsWith("water_")) _tones.Enqueue(f[..^4]);
            // what he meets in the first minute comes first
            foreach (var f in l.OrderBy(f => f.StartsWith("door_") ? 0 : f.StartsWith("bed_") ? 1 : f.StartsWith("step_") ? 2 : f.StartsWith("crawl_") || f.StartsWith("weld_") ? 3 : f.StartsWith("lift_") ? 4 : 5)) _todo.Enqueue($"{at}/{f}");
        }
        if (DisplayServer.GetName() == "headless" || Ark.I is not { } ark || GetViewport() is not { } main) return;
        // the same kind of picture as the real one, or the card would build the wrong things
        _view = new SubViewport { Size = new Vector2I(256, 144), World3D = main.World3D ?? main.FindWorld3D(), RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa3D = main.Msaa3D, UseTaa = main.UseTaa, Scaling3DMode = main.Scaling3DMode, Scaling3DScale = main.Scaling3DScale, PositionalShadowAtlasSize = 512 }; AddChild(_view);
        var c = new Camera3D { Fov = 95, Near = 1, Far = 400, Position = new Vector3(0, 110, 36), RotationDegrees = new Vector3(-90, 0, 0) }; _view.AddChild(c); c.MakeCurrent(); foreach (var m in ark.Places.Values) _stops.Enqueue(m);
    }

    public override void _Process(double delta)
    {
        Draw(); Read();
        if (_view == null && _todo.Count == 0 && _now.Count == 0 && _tones.Count == 0) QueueFree();
    }
    void Draw()
    {
        // each group stays awake for three frames: it is drawn, its own clockwork runs once, and its walls are handed to the physics
        if (_view == null || _wait-- > 0) return; foreach (var m in _shown) if (IsInstanceValid(m)) { if (Ark.I?.Drawn.Contains(m.Name.ToString()) != true) m.SetNear(false, false); foreach (var p in m.GetChildren()) if (p is ReflectionProbe r) r.Visible = true; } _shown.Clear();
        if (_hollows == 1) { _hollows = 2; if (Ark.I is { } a) Stacks.Show(new HashSet<string>(a.Drawn)); }
        if (_stops.Count == 0 && _hollows == 0 && Ark.I is { } ark)
        {
            // last the Stacks: five hundred pieces, which would else be made at the moment he opens the first door to a crossing
            _hollows = 1; _wait = 2; if (Stacks.I == null) ark.AddChild(new Stacks { Name = "Stacks" }); Stacks.I?.See(new HashSet<string>(ark.Places.Keys)); return;
        }
        if (_stops.Count == 0) { _view.QueueFree(); _view = null; return; } _wait = 2;
        while (_shown.Count < 6 && _stops.TryDequeue(out var m)) { if (m.Visible) continue; foreach (var p in m.GetChildren()) if (p is ReflectionProbe r) r.Visible = false; m.SetNear(false, true); _shown.Add(m); }        // a probe is taken once, and must not be taken now
    }
    void Read()
    {
        while (_now.Count < 6 && _todo.TryDequeue(out var p)) if (ResourceLoader.LoadThreadedRequest(p) == Error.Ok) _now.Add(p);
        for (int i = _now.Count - 1, got = 0; i >= 0 && got < 4; i--)
        {
            var s = ResourceLoader.LoadThreadedGetStatus(_now[i]); if (s == ResourceLoader.ThreadLoadStatus.InProgress) continue;
            if (s == ResourceLoader.ThreadLoadStatus.Loaded && ResourceLoader.LoadThreadedGet(_now[i]) != null) { Keep.Load<AudioStream>(_now[i]); got++; } _now.RemoveAt(i);
        }
        // a room tone is copied the first time it plays, which takes a tenth of a second: do that here, unheard
        if (_tones.TryPeek(out var t) && !_todo.Any(q => q.Contains(t)) && !_now.Any(q => q.Contains(t))) { _tones.Dequeue(); Sfx.I.Bed(t, -80)?.QueueFree(); }
    }
}
