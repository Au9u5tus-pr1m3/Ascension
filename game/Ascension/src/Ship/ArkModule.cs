using System.Reflection;
using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>Links a behaviour class to a module id from the map.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ModuleAttribute(string id) : Attribute { public string Id { get; } = id; }

public sealed class Marker
{
    public string Name = ""; public Transform3D At; public Dictionary<string, JsonElement> Props = new();
    public float F(string k, float d = 0) => Props.TryGetValue(k, out var v) && v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble() : d;
    public string S(string k, string d = "") => Props.TryGetValue(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : d;
    public Vector3 V(string k, Vector3 d) => Props.TryGetValue(k, out var v) && v.ValueKind == JsonValueKind.Array ? new Vector3((float)v[0].GetDouble(), (float)v[1].GetDouble(), (float)v[2].GetDouble()) : d;
    public Color C(string k, Color d) => Props.TryGetValue(k, out var v) && v.ValueKind == JsonValueKind.String ? new Color(v.GetString()!) : d;
    public string[] L(string k) => Props.TryGetValue(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.GetString()!).ToArray() : [];
}

/// <summary>
/// One stretch of the ship. Loads its model and markers, makes its lights, sounds and effects,
/// and is the base class for modules that move or can be used.
/// </summary>
public partial class ArkModule : Node3D
{
    public string Id = "";
    public float Length;
    public readonly Dictionary<string, Marker> Markers = new();
    public readonly List<FloorLamp> Lamps = new();
    public Node3D? Model;
    /// <summary>True when Noah is in this stretch or the next one along.</summary>
    public bool Near { get; private set; } = true;
    readonly Dictionary<string, Node3D> _parts = new();
    readonly List<Light3D> _lights = new();

    static Dictionary<string, Type>? _types;
    public static ArkModule Create(string id)
    {
        _types ??= typeof(ArkModule).Assembly.GetTypes().Where(t => t.GetCustomAttribute<ModuleAttribute>() != null).ToDictionary(t => t.GetCustomAttribute<ModuleAttribute>()!.Id);
        var m = _types.TryGetValue(id, out var t) ? (ArkModule)Activator.CreateInstance(t)! : new ArkModule();
        m.Id = id; m.Name = id; return m;
    }

    public override void _Ready()
    {
        var path = $"res://assets/models/ark/{Id}.glb";
        Shot.Doing = "building " + Id; var p = ResourceLoader.Exists(path) ? Keep.Load<PackedScene>(path) : null;
        if (p != null)
        {
            Model = p.Instantiate<Node3D>(); AddChild(Model); Ends(); Mats.Dress(Model); Index(Model);
        }
        else GD.Print($"[ark] no model yet for {Id}");
        var json = $"res://assets/models/ark/{Id}.json";
        if (Godot.FileAccess.FileExists(json)) ReadMarkers(Godot.FileAccess.GetFileAsString(json));
        MakeLights();
        Built(); if (Model != null) Casters.Give(Model, "ark_" + Id);
    }

    /// <summary>The last stretch of every pipe that used to stop in the air, run into its wall (made by art/pipe_ends.py; run that again after a stop is built anew). No shadows: they lie against walls.</summary>
    void Ends()
    {
        var path = $"res://assets/models/ark/{Id}_ends.glb"; if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } p) return;
        var e = p.Instantiate<Node3D>(); e.Name = "ends"; foreach (var c in e.GetChildren()) { c.Name = "ends_" + c.Name; if (c is MeshInstance3D m) m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        Model!.AddChild(e);
    }

    void Index(Node n)
    {
        // the importer takes a name that ends in _wheel for the wheel of a car: it cuts the ending off and puts the part inside one. Give the part its name back
        if (n is VehicleWheel3D) { foreach (var c in n.GetChildren()) { c.Name = n.Name + "_wheel"; Index(c); } return; }
        if (n is Node3D d && !_parts.ContainsKey(n.Name)) _parts[n.Name] = d;
        if (n is MeshInstance3D mi) { mi.GIMode = GeometryInstance3D.GIModeEnum.Static; if (n.Name.ToString().StartsWith("glow_") || n.Name.ToString().Contains("glass")) mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        foreach (var c in n.GetChildren()) Index(c);
    }

    void ReadMarkers(string text)
    {
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement; if (root.TryGetProperty("length", out var l)) Length = (float)l.GetDouble();
        foreach (var m in root.GetProperty("markers").EnumerateArray())
        {
            Vector3 V(string k) { var a = m.GetProperty(k); return new((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble()); }
            var r = V("rot"); var mk = new Marker { Name = m.GetProperty("name").GetString()!, At = new Transform3D(Basis.FromEuler(new Vector3(Mathf.DegToRad(r.X), Mathf.DegToRad(r.Y), Mathf.DegToRad(r.Z))), V("pos")) };
            if (m.TryGetProperty("props", out var pr)) foreach (var kv in pr.EnumerateObject()) mk.Props[kv.Name] = kv.Value.Clone();
            Markers[mk.Name] = mk;
        }
    }

    void MakeLights()
    {
        foreach (var m in Markers.Values)
        {
            if (m.Name.StartsWith("lamp_")) { var lamp = new FloorLamp { Name = m.Name, Transform = m.At, Energy = m.F("energy", 1f), Glow = Part("glow_" + m.Name) as MeshInstance3D }; AddChild(lamp); Lamps.Add(lamp); }
            else if (m.Name.StartsWith("spot_"))
            {
                var s = new SpotLight3D { Name = m.Name, Transform = m.At, LightEnergy = m.F("energy", 3), SpotRange = m.F("range", 6), SpotAngle = m.F("angle", 40), SpotAngleAttenuation = 0.8f, LightColor = m.C("color", new Color("#ffe2c0")), ShadowEnabled = m.F("shadow", 1) > 0, LightSize = 0.04f, LightVolumetricFogEnergy = m.F("fog", 0.6f), ShadowBias = 0.03f, ShadowNormalBias = 0.6f, DistanceFadeEnabled = true, DistanceFadeShadow = 14f, DistanceFadeBegin = 40f, DistanceFadeLength = 5f };
                AddChild(s); _lights.Add(s);
            }
            else if (m.Name.StartsWith("omni_"))
            {
                var o = new OmniLight3D { Name = m.Name, Transform = m.At, LightEnergy = m.F("energy", 0.5f), OmniRange = m.F("range", 3), OmniAttenuation = 1.4f, LightColor = m.C("color", new Color("#ffdcb8")), ShadowEnabled = m.F("shadow", 0) > 0, LightSpecular = m.F("specular", 0.6f), LightVolumetricFogEnergy = m.F("fog", 0.3f) };
                AddChild(o); _lights.Add(o);
            }
            else if (m.Name.StartsWith("probe_"))
                AddChild(new ReflectionProbe { Name = m.Name, Transform = new Transform3D(Basis.Identity, m.At.Origin), Size = m.V("size", new Vector3(10, 6, 12)), Interior = true, BoxProjection = true, EnableShadows = false, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new Color(0.5f, 0.38f, 0.27f), AmbientColorEnergy = 0.05f, Intensity = m.F("intensity", 1.5f), MaxDistance = 30, BlendDistance = 1.5f, CullMask = 0xFFFFF & ~BowMirror.FloorOnly & ~NoahBody.Seen });
            else if (m.Name.StartsWith("snd_")) { var n = new Node3D { Name = m.Name, Transform = m.At }; AddChild(n); Sfx.I.Loop(m.S("cue"), n, m.F("db", 0), m.F("range", 12)); }
        }
    }

    /// <summary>Called once the model, markers and lights exist.</summary>
    protected virtual void Built() { }

    /// <summary>A named part of the model (moving parts are mv_name).</summary>
    public Node3D? Part(string name) => _parts.TryGetValue(name, out var p) ? p : null;
    public IEnumerable<Node3D> Parts(string prefix) => _parts.Where(k => k.Key.StartsWith(prefix)).OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Value);
    public Marker? Mark(string name) => Markers.TryGetValue(name, out var m) ? m : null;
    /// <summary>World position and facing of a marker.</summary>
    public Transform3D At(string marker) => Mark(marker) is { } m ? GlobalTransform * m.At : GlobalTransform;

    /// <summary>Make something in this module usable. The marker is use_{name}.</summary>
    public UsePoint? AddUse(string name, string label, Action onUse, float reach = 1.7f)
    {
        if (Mark("use_" + name) is not { } m) { GD.Print($"[ark] {Id} has no use_{name}"); return null; }
        var u = new UsePoint { Name = "use_" + name, Transform = m.At, Label = label, Used = onUse, Reach = reach, Hand = Mark("hand_" + name) is { } h ? GlobalTransform * h.At : null };
        AddChild(u); return u;
    }

    /// <summary>Turn detail on or off as Noah moves through the ship.</summary>
    public virtual void SetNear(bool near, bool visible)
    {
        // a stop that is not drawn keeps its floors and walls: whoever is put down in it stands there, and does not fall out of the ship
        if (!visible && ProcessMode != ProcessModeEnum.Disabled) foreach (var b in FindChildren("*", "StaticBody3D", true, false)) ((StaticBody3D)b).DisableMode = CollisionObject3D.DisableModeEnum.KeepActive;
        if (visible && !Visible) _shown = 0; Near = near; Visible = visible;
        ProcessMode = visible ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        if (near) return; _burning = 0;
        foreach (var l in _lights) l.Visible = false;
        foreach (var l in Lamps) l.SetNear(false);
    }
    int _burning = int.MaxValue, _shown = 9;
    /// <summary>Everything here is drawn and lit, and has been for a frame or two.</summary>
    public bool Warm => Visible && (!Near || _burning >= _lights.Count + Lamps.Count) && _shown > 2;
    /// <summary>Light a few more of the lamps, once a frame. Ark calls this for every stop that has to be lit.</summary>
    public void Kindle(int most)
    {
        if (_shown < 9) _shown++; if (!Near || _burning >= _lights.Count + Lamps.Count) return;
        for (; most > 0 && _burning < _lights.Count + Lamps.Count; most--, _burning++) if (_burning < Lamps.Count) Lamps[_burning].SetNear(true); else _lights[_burning - Lamps.Count].Visible = true;
    }
}

/// <summary>A small warm lamp set low in the wall. Brightens to lead the way.</summary>
public partial class FloorLamp : Node3D
{
    static readonly StringName LevelName = "level";
    public float Energy = 1f; public MeshInstance3D? Glow;
    /// <summary>0 idle, 1 calling Noah this way.</summary>
    public float Beckon;
    SpotLight3D _spot = null!; OmniLight3D _fill = null!; float _level = 1f, _flick;
    public static readonly Color Warm = new("#ffd9ae");

    public override void _Ready()
    {
        _spot = new SpotLight3D { RotationDegrees = new Vector3(-34, 0, 0), Position = new Vector3(0, 0, -0.03f), SpotRange = 4.6f, SpotAngle = 66, SpotAngleAttenuation = 0.55f, SpotAttenuation = 1.1f, LightColor = Warm, LightEnergy = 4.2f, ShadowEnabled = true, LightSize = 0.05f, ShadowBias = 0.02f, ShadowNormalBias = 0.5f, LightVolumetricFogEnergy = 0.8f, DistanceFadeEnabled = true, DistanceFadeShadow = 8f, DistanceFadeBegin = 34f, DistanceFadeLength = 4f };      // far down a stop a lamp keeps its light and loses its shadow
        _fill = new OmniLight3D { Position = new Vector3(0, 0.15f, -0.45f), OmniRange = 2.6f, OmniAttenuation = 1.5f, LightColor = Warm, LightEnergy = 0.35f, LightSpecular = 0.4f, LightVolumetricFogEnergy = 0f };
        AddChild(_spot); AddChild(_fill); _flick = GD.Randf() * 10;
    }
    public void SetNear(bool near) { if (_spot == null) return; _spot.Visible = near; _fill.Visible = near; }
    public override void _Process(double delta)
    {
        float want = Energy * (1f + Beckon * 1.6f);
        _level = Mathf.Lerp(_level, want, 1f - Mathf.Exp(-(float)delta * 5f));
        _spot.LightEnergy = 4.2f * _level; _fill.LightEnergy = 0.35f * _level;
        Glow?.SetInstanceShaderParameter(LevelName, 0.55f + 0.6f * _level);
    }
}

/// <summary>Something Noah can use by looking at it and pressing Use.</summary>
public partial class UsePoint : Node3D
{
    public static readonly List<UsePoint> All = new();
    public string Label = "Use"; public Action? Used; public float Reach = 1.7f; public bool Enabled = true; public Transform3D? Hand;
    /// <summary>Extra test before the prompt is offered.</summary>
    public Func<bool>? When;
    public bool Available => Enabled && IsVisibleInTree() && (When?.Invoke() ?? true);
    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() => All.Remove(this);
}
