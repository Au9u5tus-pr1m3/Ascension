using Godot;

namespace Ascension;

/// <summary>The end of the path. Ten dogs hold the great door against whatever is burning behind it; you can see it, very small, through the port.</summary>
[Module("reactor_shield")]
public partial class ReactorShield : ArkModule
{
    /// <summary>How hard the reactor is running. 1 at rest, 2 to 3 while the engines burn.</summary>
    public float Power = 1f;
    readonly List<(Node3D n, Basis home, float phase)> _dogs = new();
    Node3D? _lever, _needle, _tag; Basis _leverHome, _needleHome, _tagHome; GeometryInstance3D? _core; Light3D? _beam, _glow; float _beam0, _glow0, _t, _shown = 0.5f, _pull, _kick;
    readonly FastNoiseLite _n = new() { Seed = 98, Frequency = 0.9f };

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        foreach (var p in Parts("mv_dog_")) _dogs.Add((p, p.Basis, _dogs.Count * 0.63f));
        _lever = Part("mv_lever"); if (_lever != null) _leverHome = _lever.Basis;
        _needle = Part("mv_needle"); if (_needle != null) _needleHome = _needle.Basis;
        _tag = Part("mv_tag"); if (_tag != null) _tagHome = _tag.Basis;
        _core = Part("glow_core") as GeometryInstance3D;
        _beam = GetNodeOrNull<Light3D>("spot_core"); _glow = GetNodeOrNull<Light3D>("omni_core"); _beam0 = _beam?.LightEnergy ?? 0; _glow0 = _glow?.LightEnergy ?? 0;
        SpineGlow.Quiet(_needle); SpineGlow.Quiet(_tag); SpineGlow.Relays(this);
        AddUse("lever", "Try the lever", Try);
    }

    /// <summary>The lever moves a finger's width and stops. The door is not for Noah.</summary>
    public void Try()
    {
        if (_lever == null || _pull > 0) return;
        _pull = 1; Sfx.I.At("lever", _lever, -2, 0.7f, 12); _kick = 1;
    }

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        // a slow swell, a fine tremor that comes and goes, and now and then a knock from inside
        float swell = 0.5f + 0.5f * Mathf.Sin(_t * 0.42f), gust = Mathf.Max(0, _n.GetNoise1D(_t * 0.5f) * 1.8f), shake = (0.25f + gust) * Power; _kick = Mathf.Max(0, _kick - d * 1.6f);
        foreach (var (n, home, ph) in _dogs)
        {
            float a = 0.35f * Mathf.Sin(_t * 0.42f - ph) + shake * 0.16f * Mathf.Sin(_t * 61f + ph * 11f) + _kick * 0.5f * Mathf.Sin(_t * 38f + ph);
            n.Basis = home * new Basis(Vector3.Right, Mathf.DegToRad(a));
        }
        if (_needle != null) { _shown = Mathf.Lerp(_shown, 0.44f + 0.08f * swell + 0.18f * (Power - 1) + 0.03f * shake * Mathf.Sin(_t * 33f) + 0.05f * _kick, 1 - Mathf.Exp(-d * 9f)); _needle.Basis = _needleHome * new Basis(Vector3.Back, Mathf.DegToRad(Mathf.Lerp(135, -135, _shown))); }
        if (_tag != null) _tag.Basis = _tagHome * Basis.FromEuler(new Vector3(Mathf.DegToRad(2.4f * Mathf.Sin(_t * 1.9f) * (0.4f + gust) + 0.5f * shake * Mathf.Sin(_t * 44f)), 0, Mathf.DegToRad(3.1f * Mathf.Sin(_t * 2.3f + 1) * (0.4f + gust))));
        if (_pull > 0 && _lever != null) { _pull = Mathf.Max(0, _pull - d * 1.1f); float k = Mathf.Sin(Mathf.Min(1, (1 - _pull) * 2.2f) * Mathf.Pi * 0.5f) * Mathf.Min(1, _pull * 3f); _lever.Basis = _leverHome * new Basis(Vector3.Right, Mathf.DegToRad(-9f * k)); }
        float burn = (0.72f + 0.20f * swell + 0.22f * _n.GetNoise1D(_t * 7f)) * Power;
        _core?.SetInstanceShaderParameter(Nm.Of("level"), 0.20f * burn); if (_beam != null) _beam.LightEnergy = _beam0 * burn; if (_glow != null) _glow.LightEnergy = _glow0 * burn;
    }
}

/// <summary>Small helpers shared by the five stops of the spine.</summary>
static class SpineGlow
{
    static ShaderMaterial? _relay;
    /// <summary>The sealed relays wake and doze one by one, each at its own pace.</summary>
    public static void Relays(ArkModule m)
    {
        if (m.Part("glow_relays") is not MeshInstance3D r || Keep.Load<Shader>("res://shaders/ship/fibre.gdshader") is not { } sh) return;
        if (_relay == null) { _relay = new ShaderMaterial { Shader = sh }; _relay.SetShaderParameter(Nm.Of("mode"), 1); _relay.SetShaderParameter(Nm.Of("wave"), 0f); _relay.SetShaderParameter(Nm.Of("tint"), new Color(1f, 0.50f, 0.13f)); _relay.SetShaderParameter(Nm.Of("energy"), 2.4f); }
        for (int i = 0; i < r.Mesh.GetSurfaceCount(); i++) r.SetSurfaceOverrideMaterial(i, _relay);
    }
    /// <summary>Small things that never stop moving throw no shadow, so the lamps need not redraw theirs.</summary>
    public static void Quiet(Node3D? n) { if (n is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
}
