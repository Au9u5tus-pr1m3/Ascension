using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// His bed. He lies down, his eyes shut, and the weeks go by in the windows until something needs him (SLP-01 to SLP-06).
/// Seen from beside the bed as he lies down and while he sleeps, and out of his own eyes as they shut and open.
/// </summary>
public partial class Sleeper : Station
{
    public static Sleeper? I { get; private set; }
    bool _asleep, _wake; string _why = ""; SleepCard? _card; double _from; float _in; Vector2 _look; Lids? _lids; ArkModule? _room; double _nap;
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    public bool Asleep => _asleep;
    /// <summary>How long the rest of the voyage takes to go by, in seconds.</summary>
    public const float NightSeconds = 15f;
    public override void _Ready() { Cabin.OnUse = name => { if (name is not ("bunk" or "bed")) return false; Lie(); return true; }; Expedition.I!.Needed += w => { if (_asleep) { _why = w; _wake = true; } }; }
    static bool Can => Game.I.Stage is Stage.Cruise or Stage.Homeward && Expedition.I is { MaySleep: true };
    static NoahBody? Body => NoahBody.Real ? NoahBody.I : null;

    Transform3D Mark(string a, string b) => _room!.Mark(a) != null ? _room.At(a) : _room.At(b);
    Transform3D Side => Mark("view_bed_side", "view_bunk");
    Transform3D Pillow { get { if (Body is { } b && b.Stance != "") return b.Head; return _room!.At("view_bunk"); } }

    public async void Lie()
    {
        if (Active || Ark.I?.Places.TryGetValue("cabin", out _room) != true) return; Locked = true; _look = Vector2.Zero; _in = Body != null ? 0 : 1; Hud.I.NoPrompt(); Open(Body != null ? Side : _room!.At("view_bunk"), 50, 1.8f); Pointer.Mode = Input.MouseModeEnum.Captured; Sfx.I.Play("cloth", -6);
        try
        {
            if (Body is { } b) { b.Take("sit_edge", _room!.At("bed_edge"), 1.7f); await Hold(1.9); Sfx.I.Play("cloth", -4); b.Take("lie", _room.At("bed_lie"), 2.6f); await Hold(2.7); await Over(1.7f, k => _in = Soft(k)); } else await Hold(2.0);
            if (!Can) { Hud.I.Hint("[leave]  get up"); Locked = false; return; }      // nothing to sleep towards: he only rests, and gets up when he likes
            await Night();
        }
        catch (ObjectDisposedException) { }
    }

    async Task Night()
    {
        // if they are in the middle of a talk he hears it out first, lying there (Space goes on to the next line)
        if (Say.I.Busy) { Say.I.MaySkip = true; Hud.I.Hint("[confirm]  next line"); while (Say.I.Busy) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Say.I.MaySkip = false; Hud.I.Hint(""); }
        Say.I.Queue("sl_down"); _wake = false; _why = ""; var c = Game.I.S.Clock; Hud.I.Clean = true; Hud.I.AddChild(_lids = new Lids()); await Hold(1.6);
        await Over(1.3f, k => Shut(0.62f * Soft(k))); await Over(0.7f, k => Shut(0.62f - 0.34f * Soft(k))); await Hold(0.5); await Over(1.5f, k => Shut(0.28f + 0.72f * Soft(k))); await Hold(0.9);
        // the weeks, from beside the bed
        _in = Body != null ? 0 : 1; _from = c.Days; _asleep = true; Hud.I.AddChild(_card = new SleepCard()); double left = (Expedition.CruiseEnd - Game.I.S.FlightProgress) * (Game.I.Stage == Stage.Homeward ? Gate4.TravelDays : Expedition.PlanDays), full = Math.Max(1, left / Math.Max(1e-6, c.DaysPerSecond) / (NightSeconds - 2)); double t = 0; _nap = 0; var stage = Game.I.Stage;
        await Hold(0.2); _ = Over(1.6f, k => Shut(1 - Soft(k)));
        while (!_wake && Game.I.Stage == stage)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (GetTree().Paused) continue; double d = GetProcessDeltaTime() * Say.Pace; t += d; c.Boost = full * Math.Min(1, t / 3) * Say.Pace; _nap = c.Days - _from; _card.Days = _nap; Cabin.Drift = (float)(_nap * 0.010);
            if (t > 2.5 && Input.IsActionJustPressed(Nm.Of("leave"))) { _why = "early"; break; } if (t > 90) break;
        }
        c.Boost = 1; await Over(0.9f, k => Shut(Soft(k))); _card.Leave(); _asleep = false; _in = 1; Cabin.Drift = 0; await Hold(1.0);
        // awake
        S.Flags.Add("woken"); Say.I.Clear(); Say.I.Queue(_why switch { "gate" => "sl_gate", "home" => "sl_home", "job" => "sl_job", _ => "sl_early" }); await Over(0.9f, k => Shut(1 - 0.45f * Soft(k))); await Over(0.5f, k => Shut(0.55f + 0.35f * Soft(k))); await Over(1.3f, k => Shut(0.90f * (1 - Soft(k)))); _lids.QueueFree(); _lids = null; Hud.I.Clean = false; await Hold(0.8);
        await Up();
    }
    static GameState S => Game.I.S;

    async Task Up()
    {
        Locked = true; Hud.I.Hint(""); if (_room == null) { Close(); return; }
        if (Body is { } b) { b.Take("sit_edge", _room.At("bed_edge"), 1.8f); await Hold(2.0); var at = _room.At("use_bunk"); Noah.I.Place(at.Origin with { Y = _room.GlobalPosition.Y + 0.02f }, Mathf.RadToDeg(at.Basis.GetEuler().Y), 0); b.Take("stand", new Transform3D(new Basis(Vector3.Up, at.Basis.GetEuler().Y), at.Origin with { Y = _room.GlobalPosition.Y }), 1.3f); await Hold(1.3); }
        Seconds = 0.7f; Locked = false; Close();
    }

    protected override void Closing() { Hud.I.Hint(""); Body?.Free(0.4f); if (Body is { } b) b.Whole = false; }
    void Shut(float k) { if (_lids != null) _lids.Shut = k; if (Body is { } b) b.Eyes = 1 - k; }
    static float Soft(float t) => t * t * (3 - 2 * t);
    async Task Hold(double s) { double t = 0; while (t < s) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!GetTree().Paused) t += GetProcessDeltaTime() * Say.Pace; } }
    async Task Over(float s, Action<float> f) { double t = 0; while (t < 1) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (GetTree().Paused) continue; t = Math.Min(1, t + GetProcessDeltaTime() * Say.Pace / s); f((float)t); } }

    public override void _Input(InputEvent e) { if (Active && !_asleep && _in > 0.9f && e is InputEventMouseMotion m && Pointer.Mode == Input.MouseModeEnum.Captured) _look = new Vector2(Mathf.Clamp(_look.X - m.Relative.X * 0.0016f * Settings.Look, -1.1f, 1.1f), Mathf.Clamp(_look.Y - m.Relative.Y * 0.0016f * Settings.Look, -0.7f, 0.7f)); }
    public override void _Process(double delta)
    {
        if (Active && !_asleep && _in > 0.9f) { var s = Pads.Look; _look = new Vector2(Mathf.Clamp(_look.X - s.X * (float)delta * 1.6f, -1.1f, 1.1f), Mathf.Clamp(_look.Y - s.Y * (float)delta * 1.2f, -0.7f, 0.7f)); }
        if (Active && !Leaving && _room != null)
        {
            var p = Pillow; var eyes = new Transform3D(p.Basis * Basis.FromEuler(new Vector3(_look.Y, _look.X, 0)), p.Origin); ViewAt = _in <= 0 ? Side : _in >= 1 ? eyes : Side.InterpolateWith(eyes, _in); ViewFov = Mathf.Lerp(46, 62, _in); if (Body is { } b) b.Whole = Cam.GlobalPosition.DistanceTo(b.Head.Origin) > 0.34f;
        }
        base._Process(delta);
    }
    protected override void Work(float d) { if (!_asleep && !Locked && Input.IsActionJustPressed(Nm.Of("leave"))) _ = Up(); }
}

/// <summary>His own eyelids, from the inside: dark, soft-edged, a little curved.</summary>
public sealed partial class Lids : ColorRect
{
    public float Shut { get; set; } ShaderMaterial _m = null!;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; ZIndex = -1;
        _m = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/ui/lids.gdshader") }; Material = _m;
    }
    public override void _Process(double d) => _m.SetShaderParameter(Nm.Of("shut"), Mathf.Clamp(Shut, 0, 1));
}

/// <summary>The days going by along a thin line, low in the picture.</summary>
public sealed partial class SleepCard : Control
{
    public double Days; float _a, _t; bool _out;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Leave() => _out = true;
    public override void _Process(double d) { _t += (float)d; _a = Mathf.MoveToward(_a, _out ? 0 : 1, (float)d * 0.9f); QueueRedraw(); if (_out && _a <= 0) QueueFree(); }
    public override void _Draw()
    {
        float u = Size.Y / 1080f; var c = new Vector2(Size.X / 2, Size.Y - 262 * u); float w = 620 * u;
        DrawLine(c - new Vector2(w / 2, 0), c + new Vector2(w / 2, 0), Hud.Pale with { A = 0.22f * _a }, 1.2f * u, true); for (int i = -16; i <= 16; i++) { float x = c.X + (i - (float)(Days % 1)) * 20 * u; if (Mathf.Abs(x - c.X) > w / 2) continue; bool wk = Mathf.PosMod(i + Math.Floor(Days), 7) < 0.5; DrawLine(new Vector2(x, c.Y - (wk ? 11 : 5) * u), new Vector2(x, c.Y), Hud.Pale with { A = (wk ? 0.7f : 0.35f) * _a * (1 - Mathf.Abs(x - c.X) / (w / 2)) }, 1.3f * u, true); }
        DrawLine(c + new Vector2(0, -18 * u), c + new Vector2(0, 9 * u), Hud.Amber with { A = _a }, 2.2f * u, true); string s = $"{Days:0} days"; DrawStringOutline(Hud.Mono, new Vector2(0, c.Y + 50 * u), s, HorizontalAlignment.Center, Size.X, (int)(28 * u), (int)(9 * u), new Color(0, 0, 0, 0.5f * _a)); DrawString(Hud.Mono, new Vector2(0, c.Y + 50 * u), s, HorizontalAlignment.Center, Size.X, (int)(28 * u), Hud.Pale with { A = _a });
        if (_t > 3) DrawString(Hud.Sans, new Vector2(0, c.Y + 84 * u), Pads.Fill("[leave] to wake now"), HorizontalAlignment.Center, Size.X, (int)(17 * u), Hud.Dim with { A = _a * 0.8f });
    }
}

public partial class Cabin
{
    /// <summary>How far the sky has turned in his windows while he slept, in radians. The room adds it to its own turn.</summary>
    public static float Drift { get; set; }
}
