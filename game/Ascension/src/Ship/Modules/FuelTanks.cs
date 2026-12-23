using Godot;

namespace Ascension;

/// <summary>Between the tanks: pumps that keep the cold in, gauges that tremble, and lights that show how much is left.</summary>
[Module("fuel_tanks")]
public partial class FuelTanks : ArkModule
{
    public static FuelTanks? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    sealed class Tank { public Node3D? Fly, Needle; public Basis FlyHome, NeedleHome; public readonly List<Node3D> Bars = new(); public float Spin, Rate; }
    readonly List<Tank> _k = new(); float _t, _shown = -1; readonly FastNoiseLite _n = new() { Frequency = 0.05f }; readonly QuietLook _look = new();

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        for (int i = 1; i <= 5; i++) { var k = new Tank { Fly = Part($"mv_fly_{i}"), Needle = Part($"mv_needle_{i}"), Rate = 2.6f + 0.7f * (i % 3) }; k.FlyHome = k.Fly?.Basis ?? Basis.Identity; k.NeedleHome = k.Needle?.Basis ?? Basis.Identity; for (int b = 1; Part($"glow_level_{i}_{b}") is { } n; b++) k.Bars.Add(n); _k.Add(k); }
        foreach (var m in Markers.Values.Where(x => x.Name.StartsWith("fx_steam_"))) StarSide.Steam(this, m.At.Origin, new Vector3(0, -0.4f, 0) + new Vector3(-Mathf.Sign(m.At.Origin.X), 0, 0) * 0.3f, 0.10f, 14, 4.2f, 0.46f, 0.10f, new Vector3(0.05f, 0.05f, 0.05f), "#c3ccd2");
        Satin(this); AddChild(_look); AddUse("tank", "Rest a hand on the tank", () => _look.Open(At("view_tank"), 58, 1.1f));
    }

    /// <summary>These tanks stand an arm's length from Noah's own lamp: give their winding a finer, duller lacquer than the rest of the ship's.</summary>
    static void Satin(Node n)
    {
        if (Mats.Get("fibre") is not ShaderMaterial shared) return; var m = (ShaderMaterial)shared.Duplicate(); m.SetShaderParameter(Nm.Of("clear"), 0.16f); m.SetShaderParameter(Nm.Of("rough"), 0.43f); m.SetShaderParameter(Nm.Of("pattern_scale"), 3.3f); m.SetShaderParameter(Nm.Of("pattern_strength"), 0.60f);
        void Go(Node q) { if (q is MeshInstance3D mi && mi.Mesh != null) for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++) if (mi.GetSurfaceOverrideMaterial(i) == shared) mi.SetSurfaceOverrideMaterial(i, m); foreach (var c in q.GetChildren()) Go(c); }
        Go(n);
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d; float fuel = Game.I != null ? Mathf.Clamp((float)Game.I.S.Stores.Fuel / 100f, 0, 1) : 0.9f; _shown = _shown < 0 ? fuel : Mathf.MoveToward(_shown, fuel, d * 0.05f);
        for (int i = 0; i < _k.Count; i++)
        {
            var k = _k[i]; k.Spin += d * k.Rate * (1 + 0.12f * Mathf.Sin(_t * 0.3f + i)); if (k.Fly != null) k.Fly.Basis = k.FlyHome * new Basis(Vector3.Back, k.Spin * (i % 2 == 0 ? 1 : -1));
            float level = Mathf.Clamp(_shown * 5 - (4 - i), 0, 1) * 0.35f + _shown * 0.65f; if (k.Needle != null) k.Needle.Basis = k.NeedleHome * new Basis(Vector3.Back, -Mathf.DegToRad(250) * Mathf.Clamp(level * 0.72f + 0.012f * _n.GetNoise2D(_t * 60, i * 50), 0, 1));
            for (int b = 0; b < k.Bars.Count; b++) { float on = Mathf.Clamp(level * k.Bars.Count - b, 0, 1); bool last = on > 0 && level * k.Bars.Count - b <= 1.001f; StarSide.Level(k.Bars[b], 0.03f + on * (last ? 0.7f + 0.5f * Mathf.Sin(_t * 2.2f) : 1f)); }
        }
    }
}
