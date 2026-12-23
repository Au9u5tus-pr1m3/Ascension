using Godot;

namespace Ascension;

/// <summary>Three nested rings round a heavy rotor. They turn on their own slow counts; out of balance, they shiver.</summary>
[Module("gyroscope")]
public partial class Gyroscope : ArkModule
{
    public static Gyroscope? I { get; private set; }
    public override void _EnterTree() => I = this; public override void _ExitTree() { if (I == this) I = null; }
    /// <summary>How badly each ring shivers, outer to inner, 0 to 1.</summary>
    public readonly float[] Wobble = { 0, 0, 0 };
    /// <summary>The way each ring faces in its own space, and the middle of its rim.</summary>
    public static readonly Vector3[] Axis = { Vector3.Right, new Vector3(0.8f, 0.1f, 0.25f).Normalized(), new Vector3(0.45f, 0.75f, -0.2f).Normalized() }; public static readonly float[] Rim = { 1.81f, 1.515f, 1.27f };
    readonly Node3D?[] _ring = new Node3D?[3]; readonly Basis[] _home = new Basis[3]; Node3D? _rotor; Basis _rotor0; float _t; Vector3 _spin = Vector3.Up; readonly FastNoiseLite _n = new() { Frequency = 1 };
    public Node3D? Ring(int i) => _ring[i];
    /// <summary>0 lets the rings turn freely; 1 holds them still for the job.</summary>
    public float Held;

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; var names = new[] { "mv_outer", "mv_middle", "mv_inner" }; for (int i = 0; i < 3; i++) { _ring[i] = Part(names[i]); if (_ring[i] is { } r) _home[i] = r.Basis; } _rotor = Part("mv_rotor"); if (_rotor != null) _rotor0 = _rotor.Basis; _spin = new Vector3(0.35f, 1, 0.1f).Normalized();
        if (Game.I != null && Game.I.Stage >= Core.Stage.Cruise && !Game.I.S.Jobs.Done(Core.Job.Gyroscope)) { Wobble[0] = 0.35f; Wobble[1] = 0.45f; Wobble[2] = 0.4f; }
    }
    float _turn;
    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; _turn += d * (1 - Held); float q = _turn;
        float[] a = { 0.10f * Mathf.Sin(q * 0.11f), 0.16f * Mathf.Sin(q * 0.083f + 1.1f), 0.22f * Mathf.Sin(q * 0.067f + 2.3f) };
        Vector3[] hinge = { Vector3.Back, Axis[1].Cross(Vector3.Back).Normalized(), Axis[2].Cross(Vector3.Right).Normalized() };
        for (int i = 0; i < 3; i++) { if (_ring[i] is not { } r) continue; float w = Wobble[i] + (i > 0 ? 0.3f * Wobble[i - 1] : 0), hz = 5.2f + i * 1.7f; var shake = new Vector3(_n.GetNoise2D(_t * hz * 2, i * 40), _n.GetNoise2D(_t * hz * 2.3f, i * 40 + 13), Mathf.Sin(_t * hz * Mathf.Tau) * 0.5f) * 0.030f * w; r.Basis = _home[i] * new Basis(hinge[i], a[i]) * Basis.FromEuler(shake); }
        if (_rotor != null) _rotor.Basis = _rotor0 * new Basis(_spin, _t * 0.55f % Mathf.Tau);
    }
}
