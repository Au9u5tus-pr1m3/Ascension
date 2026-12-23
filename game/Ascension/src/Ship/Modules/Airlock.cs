using Godot;

namespace Ascension;

/// <summary>
/// The inspection hatch. For the job here: markers view_airlock (eye), hand_airlock, use_airlock; outside, way_hull_01..09 are the
/// crawler's steps over the hull (linked), weld_hull_1..3 the places that need patching, mv_crawl_lid the lid it comes out of.
/// </summary>
[Module("airlock")]
public partial class Airlock : ArkModule
{
    /// <summary>0 shut, 1 swung wide into the bay.</summary>
    public float Hatch { get; private set; }
    /// <summary>Where the hatch should be. It unlocks, swings and locks at its own pace.</summary>
    public float HatchWant { get; set; }
    /// <summary>Turns of the hand wheel. Set by the job, or by the hatch as it opens.</summary>
    public float Wheel { get; set; }
    /// <summary>Safety line paid out, in metres; turns the reel.</summary>
    public float Line { get; set; }
    /// <summary>The little lid the crawler uses, 0 shut to 1 open.</summary>
    public float CrawlLid { get; set; }
    /// <summary>Turns the beacon on (someone, or something, is outside).</summary>
    public bool Outside { get; set; }
    /// <summary>0 to 1 each. Pressure in here, pressure beyond, power to the crawler.</summary>
    public readonly float[] Gauge = { 0.74f, 0.06f, 0.52f };

    Node3D? _hatch, _wheel, _latch, _reel, _beacon, _glow, _lid; Basis _hatch0, _wheel0, _reel0, _lid0; readonly Node3D?[] _needle = new Node3D?[3]; readonly Basis[] _needle0 = new Basis[3]; float _t, _line, _lamp; SpotLight3D? _flash; int _step;

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model != null) PortSide.Reskin(Model, PortSide.Pane);
        _hatch = Part("mv_hatch"); _wheel = Part("mv_hatch_wheel"); _latch = Part("mv_hatch_latch"); _reel = Part("mv_reel"); _beacon = Part("mv_beacon"); _glow = Part("glow_beacon"); _lid = Part("mv_crawl_lid");
        if (_hatch != null) _hatch0 = _hatch.Basis; if (_wheel != null) _wheel0 = _wheel.Basis; if (_reel != null) _reel0 = _reel.Basis; if (_lid != null) _lid0 = _lid.Basis;
        for (int i = 0; i < 3; i++) { _needle[i] = Part($"mv_needle_{i + 1}"); if (_needle[i] is { } n) _needle0[i] = n.Basis; }
        if (_beacon != null) { _flash = new SpotLight3D { LightColor = new Color("#ff9a3a"), LightEnergy = 0, SpotRange = 5, SpotAngle = 26, Position = _beacon.Position, LightVolumetricFogEnergy = 2f, ShadowEnabled = false }; AddChild(_flash); }
        PortSide.Level(_glow, 0.05f);
        _look = new QuietLook(); AddChild(_look); if (Mark("use_airlock") != null) Use = AddUse("airlock", "Look outside", () => { if (OnUse?.Invoke() == true) return; _look.Open(At("view_airlock"), 64, 1.0f); });
    }
    QuietLook _look = null!;
    /// <summary>The use point at the hatch, so the job can change its label or switch it off.</summary>
    public UsePoint? Use { get; private set; }
    /// <summary>Return true to take over when Noah steps up to the hatch. Otherwise he just looks out.</summary>
    public static Func<bool>? OnUse;

    /// <summary>Where the crawler can walk outside, in order, in world space.</summary>
    public List<Transform3D> HullPath() => Markers.Values.Where(m => m.Name.StartsWith("way_hull_")).OrderBy(m => m.Name, StringComparer.Ordinal).Select(m => GlobalTransform * m.At).ToList();
    public List<Transform3D> Patches() => Markers.Values.Where(m => m.Name.StartsWith("weld_hull_")).OrderBy(m => m.Name, StringComparer.Ordinal).Select(m => GlobalTransform * m.At).ToList();

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d;
        if (Mathf.Abs(HatchWant - Hatch) > 0.0005f)
        {
            // wheel first, then the weight of the door
            bool opening = HatchWant > Hatch; if (opening && Hatch <= 0.001f && Wheel < 1.5f) { if (_step == 0) { _step = 1; Sfx.I.At("hatch_unlock", _hatch ?? this, -4); } Wheel = Mathf.MoveToward(Wheel, 1.5f, d * 0.9f); }
            else { if (_step != 2 && opening) { _step = 2; Sfx.I.At("hatch_open", _hatch ?? this, -3); } if (_step != 3 && !opening) { _step = 3; Sfx.I.At("hatch_close", _hatch ?? this, -3); } Hatch = Mathf.MoveToward(Hatch, HatchWant, d * 0.34f); }
        }
        else if (Hatch <= 0.001f && HatchWant <= 0 && _step != 0) { Wheel = Mathf.MoveToward(Wheel, 0, d * 0.9f); if (Wheel <= 0.001f) _step = 0; }
        if (_hatch != null) _hatch.Basis = new Basis(Vector3.Up, Mathf.DegToRad(-104 * PortSide.Ease(Hatch))) * _hatch0;
        if (_wheel != null) _wheel.Basis = new Basis(Vector3.Right, -Wheel * Mathf.Tau) * _wheel0;
        _line = Mathf.Lerp(_line, Line, 1 - Mathf.Exp(-d * 3)); if (_reel != null) _reel.Basis = new Basis(Vector3.Right, _line / 0.19f + 0.004f * Mathf.Sin(_t * 0.7f)) * _reel0;
        if (_lid != null) _lid.Basis = new Basis(new Vector3(0, 0, 0) == Vector3.Zero ? Vector3.Right : Vector3.Up, Mathf.DegToRad(-112 * PortSide.Ease(CrawlLid))) * _lid0;
        for (int i = 0; i < 3; i++) if (_needle[i] is { } n) { float shake = 0.006f * Mathf.Sin(_t * (7 + i * 3)) * Mathf.Sin(_t * 1.3f + i); n.Basis = _needle0[i] * new Basis(Vector3.Back, -Mathf.DegToRad(-130 + 260 * Mathf.Clamp(Gauge[i] + shake, 0, 1))); }
        _lamp = Mathf.MoveToward(_lamp, Outside || Hatch > 0.02f ? 1 : 0, d * 1.5f); float turn = _t * 2.1f; if (_beacon != null) _beacon.Rotation = new Vector3(0, turn, 0); PortSide.Level(_glow, 0.05f + 1.6f * _lamp);
        if (_flash != null) { _flash.LightEnergy = 5f * _lamp; _flash.Visible = Near && _lamp > 0.01f; _flash.Rotation = new Vector3(-0.38f, turn, 0); }
    }
}
