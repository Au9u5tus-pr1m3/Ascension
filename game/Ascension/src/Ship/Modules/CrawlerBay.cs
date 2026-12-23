using Godot;

namespace Ascension;

/// <summary>Where the small workers sleep. When one folds itself into an alcove the charging head comes down onto its back.</summary>
[Module("crawler_bay")]
public partial class CrawlerBay : ArkModule
{
    public static CrawlerBay? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    sealed class Bay { public Node3D? Head; public Vector3 Home; public float Down, Want, Travel = 0.16f; public bool Held; public SpotLight3D? Light; public float LightE; public Vector3 Seat; }
    readonly Bay[] _b = new Bay[4]; Node3D? _tools; float _t, _check, _turn, _turnWant, _turnWait = 3; readonly QuietLook _look = new(); readonly List<Crawler> _own = new();

    /// <summary>Bring the charging head of alcove 1 to 4 down, or send it up. Overrides the automatic docking.</summary>
    public void Dock(int alcove, bool down) { if (alcove is >= 1 and <= 4) { _b[alcove - 1].Held = true; _b[alcove - 1].Want = down ? 1 : 0; } }
    public void Release(int alcove) { if (alcove is >= 1 and <= 4) _b[alcove - 1].Held = false; }
    public bool Charging(int alcove) => alcove is >= 1 and <= 4 && _b[alcove - 1].Down > 0.95f;

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        for (int i = 0; i < 4; i++) { var b = _b[i] = new Bay { Head = Part($"mv_charge_{i + 1}"), Light = GetNodeOrNull<SpotLight3D>($"spot_dock_{i + 1}"), Travel = Mark($"charge_{i + 1}")?.F("travel", 0.16f) ?? 0.16f, Seat = Mark($"perch_{i + 1:00}")?.At.Origin ?? default }; b.Home = b.Head?.Position ?? default; b.LightE = b.Light?.LightEnergy ?? 0; }
        _tools = Part("mv_carousel"); AddChild(_look); AddUse("dock", "Look in", () => _look.Open(At("view_dock"), 46, 1.0f));
        Residents(Ark.I == null ? [1, 3, 4, 7, 8] : [2, 3, 7]);
        if (Shot.I.Arg("dock") != "") { _ = TryDock(1); _ = TryDock(2); }
    }
    /// <summary>Review only (--dock 1): work the heads of an alcove by hand, let go, and write down what they did.</summary>
    async Task TryDock(int i)
    {
        async Task Hold(float t) => await ToSignal(GetTree().CreateTimer(t), SceneTreeTimer.SignalName.Timeout);
        await Hold(1); Dock(i, true); await Hold(2); bool down = Charging(i); Dock(i, false); await Hold(2); bool up = !Charging(i); Release(i); await Hold(2.4f); Shot.I.Log($"[crawler_bay] dock {i}: came down {down}, went up {up}, charging after release {Charging(i)}");
    }
    /// <summary>A few robots that are always here, long asleep. Their docks are taken off the list the working crawlers use.</summary>
    void Residents(int[] docks)
    {
        foreach (int i in docks)
        {
            if (Mark($"perch_{i:00}") is not { } m) continue; Markers.Remove(m.Name);
            var c = new Crawler { Name = $"resident_{i}", Stance = 0.7f }; AddChild(c); var g = GlobalTransform * m.At; if (CrawlNet.Of(Id)?.Docks.GetValueOrDefault(m.Name) is { } dock) c.Take(dock, GlobalTransform); else c.Place(g.Origin, g.Basis.Y, -g.Basis.Z); c.Sleep(); _own.Add(c);
        }
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d; if ((_check -= d) <= 0) { _check = 0.4f; Look(); }
        foreach (var b in _b)
        {
            float was = b.Down; b.Down = Mathf.MoveToward(b.Down, b.Want, d / 1.6f); if (b.Head == null) continue; b.Head.Position = b.Home - new Vector3(0, b.Travel * StarSide.Ease(b.Down) + 0.004f * Mathf.Sin(_t * 1.3f + b.Seat.Z) * (1 - b.Down), 0);
            if (was < 1 && b.Down >= 1 && Near && IsVisibleInTree()) Sfx.I.At("clamp", b.Head, -22, 1.2f, 6); if (b.Light != null) b.Light.LightEnergy = b.LightE * (0.72f + 0.28f * b.Down);
        }
        // the carousel shows the next tool every few seconds
        if ((_turnWait -= d) <= 0) { _turnWait = 4.5f + 3 * Mathf.Abs(Mathf.Sin(_t)); _turnWant += Mathf.Tau / 8; if (Near && IsVisibleInTree() && _tools != null) Sfx.I.At("crawl_servo", _tools, -26, 0.6f, 6); }
        _turn = Mathf.Lerp(_turn, _turnWant, 1 - Mathf.Exp(-d * 3.2f)); if (_tools != null) _tools.Basis = new Basis(Vector3.Up, _turn);
        for (int i = 1; i <= 2; i++) StarSide.Level(Part($"glow_ceil_{i}"), 0.5f + 0.5f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(_t * 1.1f + i * 2), 2));
    }
    void Look()
    {
        IEnumerable<Crawler> all = CrawlerLife.I != null && IsInstanceValid(CrawlerLife.I) ? _own.Concat(CrawlerLife.I.All) : _own;
        foreach (var b in _b) { if (b.Held) continue; var seat = GlobalTransform * b.Seat; b.Want = all.Any(c => IsInstanceValid(c) && c.Now == Crawler.Mode.Sleep && c.Spot.DistanceSquaredTo(seat) < 0.09f) ? 1 : 0; }
    }
}
