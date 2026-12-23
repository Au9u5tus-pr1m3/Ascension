using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Three knife breakers send the spare power to the engines (1), the sensors (2) or the lab (3), behind one main isolator.
/// The job that uses them lives in its own station; everything it needs to move is here.
/// </summary>
[Module("switchgear")]
public partial class Switchgear : ArkModule
{
    /// <summary>Degrees the lever stands away from its contacts when open.</summary>
    public const float OpenAngle = -70f;
    public const int Breakers = 3;
    readonly Node3D?[] _lever = new Node3D?[4], _cyl = new Node3D?[4], _ram = new Node3D?[4], _needle = new Node3D?[4];
    readonly Basis[] _leverHome = new Basis[4], _cylHome = new Basis[4], _ramHome = new Basis[4], _needleHome = new Basis[4];
    readonly Vector3[] _grip = new Vector3[4];
    readonly GeometryInstance3D?[] _lampOn = new GeometryInstance3D?[4];
    readonly OmniLight3D?[] _flash = new OmniLight3D?[4];
    readonly float[] _closed = new float[4], _load = new float[4], _shown = new float[4], _arc = new float[4];
    Node3D? _isolator, _drum; Basis _isoHome, _drumHome; float _iso = 1, _t, _drumAt, _drumTo, _drumWait = 2;
    readonly Random _r = new(64);

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        for (int i = 1; i <= Breakers; i++)
        {
            _lever[i] = Part($"mv_breaker_{i}"); _cyl[i] = Part($"mv_cyl_{i}"); _ram[i] = Part($"mv_ram_{i}"); _needle[i] = Part($"mv_needle_{i}"); _lampOn[i] = Part($"glow_stat_{i}") as GeometryInstance3D;
            if (_lever[i] is { } l) { _leverHome[i] = l.Basis; if (Mark($"hand_breaker_{i}") is { } h) _grip[i] = l.Transform.AffineInverse() * h.At.Origin; }
            if (_cyl[i] is { } c) _cylHome[i] = c.Basis; if (_ram[i] is { } a) _ramHome[i] = a.Basis; if (_needle[i] is { } n) _needleHome[i] = n.Basis;
            if (Mark($"fx_arc_{i}") is { } fx) { var o = new OmniLight3D { Name = $"arc_{i}", Position = fx.At.Origin + fx.At.Basis.Z * 0.12f, LightColor = new Color("#a9c8ff"), LightEnergy = 0, OmniRange = 3.2f, OmniAttenuation = 1.3f, Visible = false }; AddChild(o); _flash[i] = o; }
        }
        for (int i = 1; i <= Breakers; i++) SpineGlow.Quiet(_needle[i]);
        SpineGlow.Quiet(Part("mv_drum")); SpineGlow.Relays(this);
        _isolator = Part("mv_isolator"); if (_isolator != null) _isoHome = _isolator.Basis;
        _drum = Part("mv_drum"); if (_drum != null) _drumHome = _drum.Basis;
        var route = Game.I?.S.Jobs.Power ?? PowerRoute.None;
        for (int i = 1; i <= Breakers; i++) { SetBreaker(i, (int)route == i ? 1 : 0); SetLoad(i, (int)route == i ? 0.72f : 0.06f); }
        SetIsolator(1);
        if (int.TryParse(Shot.I.Arg("breaker"), out var r) && r is >= 1 and <= Breakers) { SetBreaker(r, 1); SetLoad(r, 0.7f); }   // review pictures: --breaker 2
    }

    /// <summary>How far breaker i (1 to 3) is closed, 0 to 1.</summary>
    public float Closed(int i) => _closed[i];

    /// <summary>Move breaker i: 0 is standing open, 1 is home in its contacts. The ram behind it follows.</summary>
    public void SetBreaker(int i, float closed)
    {
        _closed[i] = closed; if (_lever[i] is not { } l) return;
        l.Basis = _leverHome[i] * new Basis(Vector3.Right, Mathf.DegToRad(OpenAngle) * (1 - closed));
        _lampOn[i]?.SetInstanceShaderParameter(Nm.Of("level"), closed > 0.97f && _iso > 0.9f ? 1.3f : 0.03f);
        if (_cyl[i] is not { } c || _ram[i] is not { } r) return;
        // the ram and its cylinder always point at each other
        var pin = l.Transform * r.Position; var d = pin - c.Position; var side = _leverHome[i].X; float turn = Angle(c, i, d, side);
        c.Basis = new Basis(side, turn) * _cylHome[i];
        r.Basis = (l.Basis.Inverse() * new Basis(side, turn) * _leverHome[i]) * _ramHome[i];
    }
    float Angle(Node3D c, int i, Vector3 now, Vector3 side)
    {
        var home = (_leverHome[i] * _ram[i]!.Position + _lever[i]!.Position) - c.Position;
        return home.SignedAngleTo(now, side);
    }

    /// <summary>The main isolator: 1 live, 0 turned off and safe.</summary>
    public void SetIsolator(float on)
    {
        _iso = on; if (_isolator != null) _isolator.Basis = _isoHome * new Basis(Vector3.Back, Mathf.DegToRad(90) * (1 - on));
        for (int i = 1; i <= Breakers; i++) _lampOn[i]?.SetInstanceShaderParameter(Nm.Of("level"), _closed[i] > 0.97f && on > 0.9f ? 1.3f : 0.03f);
    }
    public float Isolator => _iso;
    /// <summary>The end of the isolator's handle, wherever it is turned just now.</summary>
    public Vector3 Knob { get { var h = At("hand_isolator").Origin; if (_isolator is not { } n) return h; var p = n.GetParent<Node3D>().GlobalTransform; return p * (n.Position + n.Basis * _isoHome.Inverse() * (p.AffineInverse() * h - n.Position)); } }

    /// <summary>What the gauge under breaker i should read, 0 to 1. The needle swings there by itself.</summary>
    public void SetLoad(int i, float load) => _load[i] = load;

    /// <summary>A flash and a crack at the contacts of breaker i.</summary>
    public void Arc(int i, float strength = 1f)
    {
        _arc[i] = Mathf.Max(_arc[i], strength); if (_flash[i] is { } f) Sfx.I.At("breaker_arc", f, -2 + 4 * strength, 0.95f + 0.1f * (float)_r.NextDouble(), 16);
    }

    /// <summary>Where Noah's hand holds lever i just now, in world space.</summary>
    public Transform3D Grip(int i) => _lever[i] is { } l ? l.GlobalTransform * new Transform3D(Basis.Identity, _grip[i]) : GlobalTransform;
    /// <summary>The hinge of lever i in world space. Its X axis is the axis it turns on.</summary>
    public Transform3D Hinge(int i) => _lever[i] is { } l ? l.GetParent<Node3D>().GlobalTransform * new Transform3D(_leverHome[i], l.Position) : GlobalTransform;

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        for (int i = 1; i <= Breakers; i++)
        {
            float want = _load[i] * _iso + 0.012f * Mathf.Sin(_t * (9.1f + i) + i * 2f) * Mathf.Sin(_t * 1.7f + i) + 0.004f * Mathf.Sin(_t * 47f + i);
            _shown[i] = Mathf.Lerp(_shown[i], want, 1 - Mathf.Exp(-d * 6f));
            if (_needle[i] is { } n) n.Basis = _needleHome[i] * new Basis(Vector3.Back, Mathf.DegToRad(Mathf.Lerp(60, -60, Mathf.Clamp(_shown[i], -0.03f, 1.05f))));
            if (_flash[i] is { } f) { _arc[i] = Mathf.Max(0, _arc[i] - d * 5.5f); f.Visible = _arc[i] > 0.01f; f.LightEnergy = _arc[i] * _arc[i] * (3.5f + 5f * (float)_r.NextDouble()); }
        }
        // the cam drum steps round, clicking the relays over
        if (_drum == null) return;
        _drumWait -= d; if (_drumWait < 0) { _drumTo += Mathf.Tau / 12f * _r.Next(1, 4); _drumWait = 1.6f + 3.5f * (float)_r.NextDouble(); if (Near) Sfx.I.At("dial_tick", _drum, -14, 0.7f, 7); }
        _drumAt = Mathf.Lerp(_drumAt, _drumTo, 1 - Mathf.Exp(-d * 14f)); _drum.Basis = _drumHome * new Basis(Vector3.Right, _drumAt);
    }
}
