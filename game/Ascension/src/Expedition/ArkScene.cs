using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>The ship, whole: space outside, the paths inside, Noah, the crawlers, and the story that runs through it.</summary>
public partial class ArkScene : Node3D
{
    public static ArkScene? I { get; private set; }
    public Ark Ark { get; private set; } = null!; public SpaceView Space { get; private set; } = null!; public Expedition Story { get; private set; } = null!; public Flight Fly { get; private set; } = null!;
    Godot.Environment _env = null!; AudioStreamPlayer? _bed; string _bedName = ""; float _save;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; Cabin.OnUse = null; Game.I.HoldClock = false; if (_bed != null && IsInstanceValid(_bed)) _bed.QueueFree(); }

    public override void _Ready()
    {
        _env = Gfx.Interior(); AddChild(new WorldEnvironment { Environment = _env });
        Space = new SpaceView { Name = "Space" }; AddChild(Space); Ark = new Ark { Name = "Ark" }; AddChild(Ark);
        AddChild(new Noah { Name = "Noah", Position = Ark.Places.TryGetValue("glass_bridge", out var b) ? b.GlobalPosition + new Vector3(0.9f, 0.02f, -1.6f) : Vector3.Zero });
        Shot.Doing = "ship built, story next"; Fly = new Flight { Name = "Flight" }; AddChild(Fly); Story = new Expedition { Name = "Story", Ark = Ark, Space = Space, Fly = Fly }; AddChild(Story);
        AddChild(new Outside { Name = "Outside" }); AddChild(new Exterior { Name = "Exterior" }); AddChild(new ShipMap { Name = "Map" }); AddChild(new PauseMenu { Name = "Pause" }); AddChild(new Sleeper { Name = "Sleeper" }); AddChild(new Jobs { Name = "Jobs" });
        if (Shot.I.Arg("nocrawl") == "") { Shot.Doing = "crawlers"; AddChild(new CrawlerLife { Name = "Crawlers" }); } Shot.Doing = "the ship is up";
        Ark.Entered += p => Bed(p); if (Shot.I.Arg("play") != "" && Shot.I.Arg("saves") == "" && Shot.I.Arg("ui") == "" && Shot.I.Arg("perf") == "" && Shot.I.Arg("loop") == "" && Shot.I.Arg("pkeys") == "") AddChild(new Playthrough { Name = "Playthrough" });
        Callable.From(Story.Run).CallDeferred();
    }

    /// <summary>Room tone for wherever Noah is.</summary>
    void Bed(string place)
    {
        string want = place switch { "glass_bridge" or "crown" => "bed_bridge", "cabin" => "", "core_p2" or "core_s2" => "bed_core", "waking_pod" => "", "grove" => "bed_grove_empty", _ => place[0] is 'P' or 'S' || place.StartsWith("bridge_") || Ark.Places[place].Position.X is > 5 or < -5 ? "bed_flank" : "bed_spine" };
        if (want == _bedName) return; _bedName = want; if (_bed is { } old) { var t = CreateTween(); t.TweenProperty(old, "volume_db", -60f, 2.2); t.TweenCallback(Callable.From(old.QueueFree)); }
        _bed = want == "" ? null : Sfx.I.Bed(want, -40); if (_bed != null) CreateTween().TweenProperty(_bed, "volume_db", 0f, 2.0).SetEase(Tween.EaseType.Out);
    }

    public override void _Process(double delta)
    {
        // starlight only where there is glass, and only as far as can be seen through it
        bool outside = Outside.I is { On: true }; var here = Ark.Here; bool deep = !outside && here is "mind_archive" or "fibre_arch" or "J2" or "gyroscope" or "switchgear" or "magnetic_spine" or "J3" or "reactor_shield" or "core_p2" or "core_s2" or "fuel_tanks" or "grove"; bool wide = outside || here is "glass_bridge" or "crown" or "approach" or "J1" or "cabin" or "airlock" or "lab_windows" || here.StartsWith("bridge_");
        if (Space.SunShut != deep) { Space.SunShut = deep; if (deep) Space.Sun.Visible = false; } var split = wide ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits; if (Space.Sun.DirectionalShadowMode != split) { Space.Sun.DirectionalShadowMode = split; Space.Sun.DirectionalShadowMaxDistance = wide ? 190 : 46; Space.Sun.DirectionalShadowSplit1 = wide ? 0.06f : 0.22f; }
        // the air is dusty among the machines and clean behind the glass, where the stars have to stay sharp
        float dust = outside ? 0f : here switch { "glass_bridge" or "crown" => 0.0012f, "approach" => 0.010f, "cabin" => 0.012f, _ => Ark.Here.StartsWith("bridge_") ? 0.004f : 0.022f }; _env.VolumetricFogDensity = Mathf.Lerp(_env.VolumetricFogDensity, dust, 1 - Mathf.Exp(-(float)delta * 1.8f)); _env.VolumetricFogEnabled = Gfx.Quality != Gfx.Level.Low && _env.VolumetricFogDensity > 0.0004f;
        var c = Game.I.S.Clock; var st = Game.I.Stage; bool run = st is Stage.Cruise or Stage.Homeward or Stage.Survey;
        if (run && Noah.I is { } n && !GetTree().Paused)
        {
            int was = c.Speed; if (Input.IsActionJustPressed("faster")) c.Speed = c.Speed switch { 1 => 4, 4 => 16, _ => 16 }; if (Input.IsActionJustPressed("slower")) c.Speed = c.Speed switch { 16 => 4, _ => 1 };
            if (was != c.Speed) { Sfx.I.Play("ui_tick", -8, c.Speed switch { 1 => 0.85f, 4 => 1f, _ => 1.2f }, "Ui"); Hud.I.Toast(c.Speed == 1 ? "Time at its own pace" : $"Time ×{c.Speed}", 1.6f); }
        }
        var sol = c.SolAngle.ToString("0.000000000", System.Globalization.CultureInfo.InvariantCulture); string rad = $"{sol[..5]} {sol[5..8]} {sol[8..]}";
        string gate = st >= Stage.Plot && st < Stage.Homeward ? $"\nGate 4 closes in {Math.Max(0, Gate4.DaysLeft(c)):N0} days" : ""; Hud.I.ClockText($"{c.EarthYear:N2}", $"GY 21 · {rad}{gate}{(run && c.Speed > 1 ? $"\n×{c.Speed}" : "")}");
        _save += (float)delta; if (_save > 45) { _save = 0; if (st is not (Stage.Launch or Stage.Crossing or Stage.ReturnCrossing or Stage.Waking)) Game.I.Save(); }
    }
}

/// <summary>Sleep in the cabin: the days run by behind closed eyes until something needs him (SLP-01 to SLP-06).</summary>
public partial class Sleeper : Station
{
    public static Sleeper? I { get; private set; } bool _asleep, _wake; string _why = ""; SleepCard? _card; double _from;
    public override void _EnterTree() => I = this; public override void _ExitTree() { if (I == this) I = null; }
    public bool Asleep => _asleep;
    public override void _Ready() { Cabin.OnUse = name => { if (name != "bunk") return false; Lie(); return true; }; Expedition.I!.Needed += w => { if (_asleep) { _why = w; _wake = true; } }; }
    static bool Can => Game.I.Stage is Stage.Cruise or Stage.Homeward;
    public async void Lie()
    {
        if (Active || Ark.I?.Places.TryGetValue("cabin", out var m) != true) return; Open(m!.At("view_bunk"), 62, 1.8f); Sfx.I.Play("cloth", -4); if (!Can) return; Locked = true; await Hold(2.2); int pick = await Choose.Ask("Sleep", new("Until I'm needed", "Atlas wakes you for anything that matters."), new("Only lie here", "Watch the ceiling for a while.")); if (pick != 0) { Locked = false; Input.MouseMode = Input.MouseModeEnum.Confined; return; }
        Say.I.Queue("sl_down"); _wake = false; _why = ""; var c = Game.I.S.Clock; int speed = c.Speed; await Hud.I.Fade(1, 3f / (float)Say.Pace); Hud.I.Clean = true; _card = new SleepCard(); Hud.I.AddChild(_card); _from = c.Days; _asleep = true; await Hold(1.2);
        c.Speed = 1; double t = 0; var stage = Game.I.Stage; while (!_wake && Game.I.Stage == stage) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); double d = GetProcessDeltaTime(); t += d; c.Boost = 60 * Math.Min(1, t / 2.5) * Say.Pace; _card.Days = c.Days - _from; if (t > 1.5 && (Input.IsActionJustPressed("use") || Input.IsActionJustPressed("cancel"))) break; }
        c.Boost = 1; _asleep = false; _card.Leave(); await Hold(1.2); Hud.I.Clean = false; if (_why == "job") { Say.I.Clear(); Say.I.Queue("sl_job"); } else if (_why is "gate" or "home") Say.I.Queue("sl_gate"); await Hud.I.Fade(0, 2.4f / (float)Say.Pace); Locked = false; await Hold(0.6); if (Active) Close();
    }
    async Task Hold(double s) { double t = 0; while (t < s) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); t += GetProcessDeltaTime() * Say.Pace; } }
    protected override void Work(float d) { if (!_asleep && !Locked && Input.IsActionJustPressed("use")) Close(); }
}

/// <summary>What sleep looks like: a line of light, and the days going by along it.</summary>
public sealed partial class SleepCard : Control
{
    public double Days; float _a, _t; bool _out;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Leave() => _out = true;
    public override void _Process(double d) { _t += (float)d; _a = Mathf.MoveToward(_a, _out ? 0 : 1, (float)d * 0.9f); QueueRedraw(); if (_out && _a <= 0) QueueFree(); }
    public override void _Draw()
    {
        float u = Size.Y / 1080f; var c = Size / 2; var r = new RandomNumberGenerator { Seed = 7 }; for (int i = 0; i < 90; i++) { float x = Mathf.PosMod(r.Randf() * Size.X - (float)Days * (4 + 22 * r.Randf()) * u, Size.X), y = r.Randf() * Size.Y; DrawLine(new Vector2(x, y), new Vector2(x + (6 + 30 * r.Randf()) * u, y), new Color(0.55f, 0.62f, 0.75f, 0.10f * _a), 1, true); }
        float w = 520 * u; DrawLine(c - new Vector2(w / 2, 0), c + new Vector2(w / 2, 0), Hud.Pale with { A = 0.16f * _a }, 1, true); for (int i = -14; i <= 14; i++) { float x = c.X + (i - (float)(Days % 1)) * 20 * u; if (Mathf.Abs(x - c.X) > w / 2) continue; bool wk = Mathf.PosMod(i + Math.Floor(Days), 7) < 0.5; DrawLine(new Vector2(x, c.Y - (wk ? 10 : 5) * u), new Vector2(x, c.Y), Hud.Pale with { A = (wk ? 0.5f : 0.25f) * _a * (1 - Mathf.Abs(x - c.X) / (w / 2)) }, 1.2f, true); }
        DrawLine(c + new Vector2(0, -16 * u), c + new Vector2(0, 8 * u), Hud.Amber with { A = _a }, 2 * u, true); DrawString(Hud.Mono, new Vector2(0, c.Y + 52 * u), $"{Days:0} days", HorizontalAlignment.Center, Size.X, (int)(26 * u), Hud.Pale with { A = _a }); if (_t > 2) DrawString(Hud.Sans, new Vector2(0, Size.Y - 70 * u), "E to wake", HorizontalAlignment.Center, Size.X, (int)(17 * u), Hud.Dim with { A = _a * 0.8f });
    }
}
