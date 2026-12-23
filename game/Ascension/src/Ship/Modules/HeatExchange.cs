using Godot;

namespace Ascension;

/// <summary>
/// The finned drum and the valve board. Five valves (1 to 5) join six ducts (1 to 6):
/// 1 lets duct 1 into 2, 2 lets 1 into 3, 3 lets 1 into 4, 4 lets 2 and 3 out by 5, 5 lets 3 and 4 out by 6.
/// The job that uses them calls the public methods; left alone, the board drifts gently.
/// </summary>
[Module("heat_exchange")]
public partial class HeatExchange : ArkModule
{
    public static HeatExchange? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    public const int Valves = 5, Ducts = 6;
    /// <summary>Set true while a job is running the board, so the idle drift stops.</summary>
    public bool Held { get; set; }
    /// <summary>Ducts joined by each valve: from, to. Valves 4 and 5 are fed by two ducts.</summary>
    public static readonly (int[] From, int To)[] Net = [([1], 2), ([1], 3), ([1], 4), ([2, 3], 5), ([3, 4], 6)];

    readonly Node3D?[] _wheel = new Node3D?[Valves], _needle = new Node3D?[Valves]; readonly Basis[] _wheelHome = new Basis[Valves], _needleHome = new Basis[Valves]; readonly float[] _open = [0.6f, 0.5f, 0.6f, 0.7f, 0.7f], _openNow = new float[Valves], _heat = new float[Valves], _heatNow = new float[Valves], _heatV = new float[Valves], _duct = new float[Ducts], _ductNow = new float[Ducts]; readonly GeometryInstance3D?[] _pipe = new GeometryInstance3D?[Ducts]; float _t; Node3D? _drum; readonly List<GpuParticles3D> _steam = new(); readonly FastNoiseLite _n = new() { Frequency = 0.05f, Seed = 3 };

    /// <summary>Turn a valve, 1 to 5. 0 is shut, 1 fully open: one and a half turns.</summary>
    public void SetValve(int i, float open) { if (i >= 1 && i <= Valves) _open[i - 1] = Mathf.Clamp(open, 0, 1); }
    public float Valve(int i) => i >= 1 && i <= Valves ? _open[i - 1] : 0;
    /// <summary>Gauge beside valve i, 0 to 1.2. The amber marks start at 0.72 of the dial, which is level 0.85.</summary>
    public void SetHeat(int i, float level) { if (i >= 1 && i <= Valves) _heat[i - 1] = Mathf.Clamp(level, 0, 1.2f); }
    /// <summary>How hot a duct looks, 1 to 6: 0 cold copper, 0.15 a dull glow, 0.6 red hot, 1.5 blinding.</summary>
    public void SetDuct(int i, float glow) { if (i >= 1 && i <= Ducts) _duct[i - 1] = Mathf.Clamp(glow, 0, 2f); }
    /// <summary>The wheel itself, for turning by hand, and where the hand goes.</summary>
    public Node3D? Wheel(int i) => i >= 1 && i <= Valves ? _wheel[i - 1] : null;
    public Transform3D HandAt(int i) => At($"hand_valve_{i}");
    /// <summary>A burst of steam at the board when something is opened under pressure.</summary>
    public void Vent() { foreach (var s in _steam) { s.Emitting = true; s.Restart(); } if (_steam.Count > 0) Sfx.I.At("rcs_puff", _steam[0], -8, 0.7f, 9); }

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        for (int i = 0; i < Valves; i++) { _wheel[i] = Part($"mv_valve_{i + 1}"); _needle[i] = Part($"mv_heat_needle_{i + 1}"); _wheelHome[i] = _wheel[i]?.Basis ?? Basis.Identity; _needleHome[i] = _needle[i]?.Basis ?? Basis.Identity; _openNow[i] = _open[i]; _heat[i] = _heatNow[i] = 0.35f + 0.04f * i; }
        for (int i = 0; i < Ducts; i++) _pipe[i] = Part($"mv_duct_{i + 1}") as GeometryInstance3D; _drum = Part("mv_drum");
        if (Mark("fx_steam_1") is { } m) { var s = StarSide.Steam(this, m.At.Origin, new Vector3(-1, 0.5f, 0), 0.8f, 26, 1.4f, 0.30f, 0.20f); s.OneShot = true; s.Explosiveness = 0.5f; s.Emitting = false; _steam.Add(s); }
        if (Mark("fx_steam_2") is { } q) StarSide.Steam(this, q.At.Origin, Vector3.Up, 0.12f, 12, 4f, 0.5f, 0.09f, new Vector3(0.1f, 0.02f, 0.5f)); Pose(1);
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d; if (_drum != null) _drum.RotateY(d * 0.16f);
        if (!Held) for (int i = 0; i < Ducts; i++) _duct[i] = i == 0 ? 0.022f + 0.012f * Mathf.Sin(_t * 0.4f) : 0;
        Pose(d);
    }
    void Pose(float d)
    {
        for (int i = 0; i < Valves; i++)
        {
            _openNow[i] = Mathf.Lerp(_openNow[i], _open[i], 1 - Mathf.Exp(-d * 9)); if (_wheel[i] is { } w) w.Basis = _wheelHome[i] * new Basis(Vector3.Back, -_openNow[i] * Mathf.Tau * 1.5f);
            float want = _heat[i] + (Held ? 0.006f : 0.025f) * _n.GetNoise2D(_t * 30, i * 40) * 2; _heatV[i] += ((want - _heatNow[i]) * 60 - _heatV[i] * 9) * Mathf.Min(d, 0.05f); _heatNow[i] += _heatV[i] * Mathf.Min(d, 0.05f); if (d >= 1) { _heatNow[i] = want; _heatV[i] = 0; }
            if (_needle[i] is { } n) n.Basis = _needleHome[i] * new Basis(Vector3.Back, -Mathf.DegToRad(250) * Mathf.Clamp(_heatNow[i] * 0.72f / 0.85f, 0, 1.04f));
        }
        for (int i = 0; i < Ducts; i++) { _ductNow[i] = Mathf.Lerp(_ductNow[i], _duct[i], 1 - Mathf.Exp(-d * 2.2f)); _pipe[i]?.SetInstanceShaderParameter(Nm.Of("heat"), _ductNow[i] * (1 + 0.04f * Mathf.Sin(_t * 3.1f + i))); }
    }
}
