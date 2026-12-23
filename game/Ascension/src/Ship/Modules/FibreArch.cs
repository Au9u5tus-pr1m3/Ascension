using Godot;

namespace Ascension;

/// <summary>
/// Glass fibres arch over the path with light running through them. Twelve of them hang within reach at the splice bay.
/// The job that finds the dead one and joins it lives in its own station; the strands, plugs and sockets are moved from here.
/// </summary>
[Module("fibre_arch")]
public partial class FibreArch : ArkModule
{
    public const int Strands = 12;
    readonly GeometryInstance3D?[] _strand = new GeometryInstance3D?[Strands + 1], _ring = new GeometryInstance3D?[Strands + 1];
    readonly Node3D?[] _plug = new Node3D?[Strands + 1]; readonly Transform3D[] _home = new Transform3D[Strands + 1];
    readonly float[] _live = new float[Strands + 1], _want = new float[Strands + 1], _mark = new float[Strands + 1], _wantMark = new float[Strands + 1], _seat = new float[Strands + 1];
    readonly Vector3[] _off = new Vector3[Strands + 1];
    ShaderMaterial? _glass, _near; Node3D? _head, _arm; Basis _armHome; readonly List<(Node3D n, Basis home, float speed, float phase)> _rings = new();
    float[] _q = []; Vector3[] _at = []; float[] _yaw = []; float _t, _pos, _from, _to, _k = 1, _dur = 1, _wait = 2; readonly Random _r = new(33);

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        if (Keep.Load<Shader>("res://shaders/ship/fibre.gdshader") is { } sh)
        {
            _glass = new ShaderMaterial { Shader = sh }; _near = new ShaderMaterial { Shader = new Shader { Code = sh.Code.Replace("#define SWAY", "#define CLEAR").Replace("shadows_disabled;", "shadows_disabled, depth_prepass_alpha;") } };   // the twelve near ones are clear, and hold still so their shadows can be kept
            _near.SetShaderParameter(Nm.Of("radius"), 0.0034f); _near.SetShaderParameter(Nm.Of("spacing"), 1.1f); _near.SetShaderParameter(Nm.Of("speed"), 0.75f); _near.SetShaderParameter(Nm.Of("busy"), 0.95f); _near.SetShaderParameter(Nm.Of("tail"), 5.5f); _near.SetShaderParameter(Nm.Of("energy"), 4.2f);
        }
        if (Part("glass_fibres") is MeshInstance3D f && _glass != null) for (int i = 0; i < f.Mesh.GetSurfaceCount(); i++) f.SetSurfaceOverrideMaterial(i, _glass);
        for (int i = 1; i <= Strands; i++)
        {
            _strand[i] = Part($"mv_strand_{i:00}") as GeometryInstance3D; _plug[i] = Part($"mv_plug_{i:00}"); _ring[i] = Part($"glow_sock_{i:00}") as GeometryInstance3D;
            if (_strand[i] is MeshInstance3D s) { if (_near != null) for (int k = 0; k < s.Mesh.GetSurfaceCount(); k++) s.SetSurfaceOverrideMaterial(k, _near); s.CastShadow = GeometryInstance3D.ShadowCastingSetting.On; s.ExtraCullMargin = 0.4f; }
            if (_plug[i] is { } p) _home[i] = p.Transform;
            _live[i] = _want[i] = 1; _seat[i] = 1; Push(i);
        }
        for (int i = 1; Part($"mv_ring_{i}") is { } n; i++) _rings.Add((n, n.Basis, i % 2 == 0 ? 0.021f : -0.027f, i * 1.7f));
        foreach (var (n, _, _, _) in _rings) SpineGlow.Quiet(n);
        SpineGlow.Quiet(Part("mv_head")); SpineGlow.Quiet(Part("mv_head_arm")); SpineGlow.Relays(this);
        _head = Part("mv_head"); _arm = Part("mv_head_arm"); if (_arm != null) _armHome = _arm.Basis;
        if (Mark("rail_head") is { } rail && rail.Props.TryGetValue("pts", out var pts))
        {
            var rows = pts.EnumerateArray().Select(r => r.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray()).ToArray();
            _q = rows.Select(r => r[0]).ToArray(); _at = rows.Select(r => new Vector3(r[1], 0, r[2])).ToArray(); _yaw = rows.Select(r => Mathf.DegToRad(r[3])).ToArray(); _pos = _from = _to = 5.6f; Slide();
        }
        if (int.TryParse(Shot.I.Arg("dead"), out var n2) && n2 is >= 1 and <= Strands) Kill(n2);   // review pictures: --dead 7
    }

    // ---- what the job uses. Strands are numbered 1 to 12, left to right as you face the bay.
    /// <summary>The strand itself, for picking with the pointer.</summary>
    public Node3D? Strand(int i) => _strand[i];
    /// <summary>The plug at its end.</summary>
    public Node3D? Plug(int i) => _plug[i];
    /// <summary>Where plug i belongs, in world space. Its Z axis points out of the socket.</summary>
    public Transform3D Socket(int i) => _plug[i] is { } p ? p.GetParent<Node3D>().GlobalTransform * _home[i] : GlobalTransform;
    /// <summary>0 hangs loose, 1 is home.</summary>
    public float Seated(int i) => _seat[i];
    /// <summary>Is light running through strand i?</summary>
    public bool Live(int i) => _want[i] > 0.5f;

    /// <summary>Let the light through strand i, or stop it. It fades in and out by itself.</summary>
    public void SetLive(int i, float live) => _want[i] = live;
    /// <summary>Show that strand i is being looked at.</summary>
    public void SetMark(int i, float mark) => _wantMark[i] = mark;
    /// <summary>Move plug i between hanging loose (0) and home in its socket (1).</summary>
    public void SetSeat(int i, float seat) { _seat[i] = seat; _off[i] = Vector3.Zero; Push(i); }
    /// <summary>Hold plug i anywhere, in world space. The strand bends to follow.</summary>
    public void HoldPlug(int i, Vector3 world) { if (_plug[i] is not { } p) return; _seat[i] = 0; _off[i] = p.GetParent<Node3D>().ToLocal(world) - _home[i].Origin - Loose(i); Push(i); }
    /// <summary>Make strand i the dead one: no light, and its plug fallen out.</summary>
    public void Kill(int i) { SetLive(i, 0); SetSeat(i, 0); if (_plug[i] is { } p) Sfx.I.At("fibre_pick", p, -8, 0.8f, 8); }
    /// <summary>Join strand i: the plug goes home and the light comes back.</summary>
    public void Join(int i) { SetSeat(i, 1); SetLive(i, 1); if (_plug[i] is { } p) { Sfx.I.At("fibre_join", p, 0, 1, 12); Sfx.I.At("fibre_live", p, -3, 1, 14); } }
    /// <summary>How busy the whole arch is, 0 to 1. Turn it up when the samples are being read.</summary>
    public void SetTraffic(float busy) => _glass?.SetShaderParameter(Nm.Of("busy"), Mathf.Clamp(0.25f + 0.7f * busy, 0, 1));

    // Pulled out and hanging by its strand: a little below its socket, tail up.
    Vector3 Loose(int i) => _home[i].Basis * new Vector3((i % 3 - 1) * 0.014f, -0.060f, 0.075f);
    static readonly Vector3 Tail = new(0, 0, 0.092f);
    void Push(int i)
    {
        if (_plug[i] is not { } p) return;
        float s = _seat[i]; var o = Loose(i) * (1 - s) + _off[i];
        p.Transform = new Transform3D(_home[i].Basis * Basis.FromEuler(new Vector3(-0.75f * (1 - s), 0.22f * (i % 3 - 1) * (1 - s), 0)), _home[i].Origin + o);
        if (_strand[i] is not { } g) return;
        g.SetInstanceShaderParameter(Nm.Of("tug"), g.Basis.Inverse() * (p.Transform * Tail - _home[i] * Tail));
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        for (int i = 1; i <= Strands; i++)
        {
            _live[i] = Mathf.MoveToward(_live[i], _want[i], d * 1.8f); _mark[i] = Mathf.Lerp(_mark[i], _wantMark[i], 1 - Mathf.Exp(-d * 12f));
            _strand[i]?.SetInstanceShaderParameter(Nm.Of("live"), _live[i]); _strand[i]?.SetInstanceShaderParameter(Nm.Of("mark"), _mark[i]);
            _ring[i]?.SetInstanceShaderParameter(Nm.Of("level"), _live[i] * (0.30f + 0.10f * Mathf.Sin(_t * 2.1f + i * 1.9f)) + _mark[i] * 0.8f);
        }
        foreach (var (n, home, speed, phase) in _rings) n.Basis = home * new Basis(Vector3.Up, Mathf.Sin(_t * speed * 6f + phase) * 0.5f);
        Wander(d);
    }

    // The splicer head drifts along its rail, stops over a pedestal, bends down to look, and moves on.
    void Wander(float d)
    {
        if (_head == null || _q.Length < 2) return;
        if (_k < 1) { _k = Mathf.Min(1, _k + d / _dur); float e = _k * _k * (3 - 2 * _k); _pos = Mathf.Lerp(_from, _to, e); Slide(); if (_k >= 1) _wait = 3 + 5 * (float)_r.NextDouble(); }
        else if ((_wait -= d) < 0) { _from = _pos; _to = Mathf.Clamp(_pos + (float)(_r.NextDouble() * 7 - 3.5), _q[0], _q[^1]); _dur = 1.2f + Mathf.Abs(_to - _from) / 0.42f; _k = 0; if (Near) Sfx.I.At("arm_move", _head, -15, 0.7f, 9); }
        if (_arm != null) { float look = _k >= 1 ? 1 : 0.15f; _bend = Mathf.Lerp(_bend, look, 1 - Mathf.Exp(-d * 1.6f)); _arm.Basis = _armHome * Basis.FromEuler(new Vector3(-0.10f + 0.34f * _bend + 0.05f * Mathf.Sin(_t * 0.9f) * _bend, 0.45f * Mathf.Sin(_t * 0.37f) * _bend, 0)); }
    }
    float _bend;
    void Slide()
    {
        int i = 0; while (i < _q.Length - 2 && _q[i + 1] < _pos) i++;
        float f = Mathf.Clamp((_pos - _q[i]) / Mathf.Max(0.0001f, _q[i + 1] - _q[i]), 0, 1); var at = _at[i].Lerp(_at[i + 1], f);
        _head!.Position = new Vector3(at.X, _head.Position.Y, at.Z); _head.Rotation = new Vector3(0, Mathf.LerpAngle(_yaw[i], _yaw[i + 1], f), 0);
    }
}
