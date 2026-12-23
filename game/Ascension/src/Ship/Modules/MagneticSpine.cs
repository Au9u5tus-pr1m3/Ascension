using Godot;

namespace Ascension;

/// <summary>Seven copper coils hold the ship's field. It swells and falls like breath: the tie-rods give, the springs answer, and two heads ride round the windings looking for faults.</summary>
[Module("magnetic_spine")]
public partial class MagneticSpine : ArkModule
{
    /// <summary>How hard the coils are working. 1 at rest, about 2 while the engines burn.</summary>
    public float Field = 1f;
    readonly List<(Node3D rod, Vector3 home, Vector3 axis, Node3D? a, Node3D? b, float phase)> _rods = new();
    readonly List<(Node3D node, Basis home, GeometryInstance3D? lamp, float at0)> _heads = new();
    readonly float[] _pos = new float[2], _to = new float[2], _speed = new float[2], _wait = { 1, 4 };
    readonly List<(Light3D light, float energy)> _spots = new(); float _t; readonly Random _r = new(78);

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        for (int i = 1; Part($"mv_rod_{i:00}") is { } n; i++) _rods.Add((n, n.Position, n.Basis.Y, Part($"mv_spring_{i:00}a"), Part($"mv_spring_{i:00}b"), (i - 1) / 2 * 0.55f + (i % 2) * 0.2f));
        for (int i = 1; i <= 2; i++) if (Part($"mv_head_{i}") is { } h) { float a = Mark($"head_{i}")?.F("a", 90) ?? 90; _heads.Add((h, h.Basis, Part($"glow_head_{i}") as GeometryInstance3D, a)); _pos[i - 1] = _to[i - 1] = a; }
        foreach (var n in Parts("mv_")) SpineGlow.Quiet(n);
        SpineGlow.Relays(this);
        foreach (var c in GetChildren()) if (c is SpotLight3D s && s.Name.ToString().StartsWith("spot_")) _spots.Add((s, s.LightEnergy));
    }

    /// <summary>The field right now, about -1 to 1, for anything that wants to breathe with it. x is how far down the spine.</summary>
    public float Breath(float x) => Mathf.Sin(_t * 0.95f - x) * 0.75f + Mathf.Sin(_t * 1.9f - x * 2f) * 0.25f;

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d * (0.7f + 0.3f * Field);
        foreach (var (rod, home, axis, a, b, ph) in _rods)
        {
            float s = Breath(ph) * 0.0085f * Mathf.Min(2, Field) + Mathf.Sin(_t * 55f + ph * 9f) * 0.0004f * Field; rod.Position = home + axis * s;
            if (a != null) a.Scale = new Vector3(1, 1 + s * 9f, 1); if (b != null) b.Scale = new Vector3(1, 1 - s * 9f, 1);
        }
        for (int i = 0; i < _heads.Count; i++)
        {
            var (n, home, lamp, at0) = _heads[i];
            if (Mathf.Abs(_to[i] - _pos[i]) < 0.05f) { _speed[i] = 0; if ((_wait[i] -= d) < 0) { _to[i] = 6 + 168 * (float)_r.NextDouble(); _wait[i] = 2.5f + 4 * (float)_r.NextDouble(); if (Near) Sfx.I.At("arm_move", n, -16, 0.6f, 8); } }
            else { float want = Mathf.Clamp(_to[i] - _pos[i], -11f, 11f); _speed[i] = Mathf.MoveToward(_speed[i], want, d * 14f); _pos[i] += _speed[i] * d; }
            n.Basis = home * new Basis(Vector3.Back, Mathf.DegToRad(_pos[i] - at0));
            lamp?.SetInstanceShaderParameter(Nm.Of("level"), Mathf.Abs(_speed[i]) > 0.5f ? 1.0f : 0.45f + 0.35f * Mathf.Sin(_t * 7f + i));
        }
        foreach (var (l, e) in _spots) l.LightEnergy = e * (1 + 0.05f * Breath(l.Position.Z * 0.24f));
    }
}
