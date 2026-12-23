using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// A world small enough to walk round, floating over the table in the lab. It is drawn by the same code as the one outside the glass,
/// so both are plainly the same place, and what the survey knows is painted on its ground. Knows nothing of the rules:
/// it shows what it is told to show.
/// </summary>
public partial class LabGlobe : Node3D
{
    /// <summary>Radius of a rocky world here, and of the giant, which needs room for its rings.</summary>
    public const float Wide = 0.65f, WideGiant = 0.34f; public const int MaxBands = 24, MaxSites = 8;
    static readonly string[] Names = { "living", "ice", "ember", "giant" };
    static readonly Dictionary<string, string[]> Needs = new()
    {
        ["living"] = new[] { "living_map=living", "living_data", "living_clouds", "detail_tile=detail" }, ["ice"] = new[] { "ice_map=ice", "ice_height", "detail_tile=detail" },
        ["ember"] = new[] { "ember_map=ember", "ember_data", "detail_tile=detail" }, ["giant"] = new[] { "giant_map=giant", "ring_strip=rings", "detail_tile=detail" },
    };
    /// <summary>The light a world throws into the room.</summary>
    static readonly Color[] Glow = { new(0.42f, 0.60f, 0.74f), new(0.74f, 0.82f, 0.90f), new(1.0f, 0.42f, 0.16f), new(0.92f, 0.72f, 0.48f) };

    readonly ShaderMaterial?[] _globe = new ShaderMaterial?[4], _mirror = new ShaderMaterial?[4]; MeshInstance3D _sky = null!, _core = null!; OmniLight3D _shine = null!; float _clock; MeshInstance3D? _glass;
    /// <summary>Which world it is.</summary>
    public int World { get; private set; }
    public float Radius => (World == 3 ? WideGiant : Wide) * Size;
    /// <summary>1 as it should be; smaller while the whole system is on show.</summary>
    public float Size = 1;
    /// <summary>The world's own frame to the room's: how it is turned.</summary>
    public Basis Turn = Basis.Identity;
    /// <summary>Towards the little star, in the room.</summary>
    public Vector3 Star = new Vector3(0.5f, 0.42f, -0.757f).Normalized();
    /// <summary>0 nothing there, 1 a whole world.</summary>
    public float Whole = 1;
    public float Bright = 0.92f;
    /// <summary>How far the clouds have drifted round, in degrees to the east. Storms ride with them.</summary>
    public float Drift;
    /// <summary>How strongly each layer shows: air, heat, echo, night.</summary>
    public Vector4 Layers = Vector4.One;

    // ---- what is painted on it, in the world's own frame
    public struct Band { public Vector3 Pole, From; public float Width, Gone; public Vector4 Kind; }
    public readonly List<Band> Bands = new();
    public struct Place { public Vector3 At; public float Shown; public Vector4 Know; public bool Landing; public float Time, Calling, Chosen, Team, Spent; }
    public readonly List<Place> Places = new();
    /// <summary>The ring in his hand: its pole, and the sine of half its width. 0 when he holds none.</summary>
    public Vector3 AimPole = Vector3.Up; public float AimWidth, AimHot = 1;
    /// <summary>Forecast of the storms, 0 to 1, and how far east they will come, in degrees.</summary>
    public float StormShow, StormFar = 35; public readonly List<(float lat, float lon, float reach)> Storms = new();
    public Texture2D? Likely; public float LikelyShow;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; ProcessPriority = 550;
        // a black ball inside gives depth, shadow and movement; the world itself is painted over it
        _core = new MeshInstance3D { Name = "Core", Mesh = new SphereMesh { Radius = 0.985f, Height = 1.97f, RadialSegments = 96, Rings = 48 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = Colors.Black, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Layers = 1 | LabTable.Casts }; AddChild(_core);
        _sky = new MeshInstance3D { Name = "World", Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 64, Rings = 32 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; AddChild(_sky);
        _shine = new OmniLight3D { Name = "Shine", OmniRange = 4.2f, OmniAttenuation = 1.1f, LightSpecular = 0.25f, LightVolumetricFogEnergy = 0.4f, ShadowEnabled = false }; AddChild(_shine); SpaceMap.Build(); Show(World);
    }

    /// <summary>The dark glass under the world, which mirrors it.</summary>
    public void Mirror(MeshInstance3D glass) { _glass = glass; glass.MaterialOverride = Make(_mirror, "mirror", World); }

    ShaderMaterial Make(ShaderMaterial?[] set, string kind, int i)
    {
        if (set[i] is { } had) return had; var m = new ShaderMaterial { Shader = Keep.Load<Shader>($"res://shaders/lab/{kind}_{Names[i]}.gdshader") }; if (kind == "globe") m.RenderPriority = -20;
        foreach (var n in Needs[Names[i]]) { var p = n.Split('='); var f = $"res://assets/textures/space/{p[^1]}.{(p[^1] == "rings" ? "png" : "jpg")}"; if (ResourceLoader.Exists(f)) m.SetShaderParameter(p[0], Keep.Load<Texture2D>(f)!); }
        if (kind == "mirror" && ResourceLoader.Exists("res://assets/textures/tex_masks.png")) m.SetShaderParameter(Nm.Of("tex_masks"), Keep.Load<Texture2D>("res://assets/textures/tex_masks.png")!);
        var v = SpaceMap.Vantages[i]; m.SetShaderParameter(Nm.Of("light_col"), v.Tint * v.Light); if (i == 1) m.SetShaderParameter(Nm.Of("vents"), SpaceMap.Vents); return set[i] = m;
    }

    /// <summary>Change which world it is, at once.</summary>
    public void Show(int world) { World = Mathf.Clamp(world, 0, 3); if (_sky == null) return; _sky.MaterialOverride = Make(_globe, "globe", World); if (_glass != null) _glass.MaterialOverride = Make(_mirror, "mirror", World); }

    // ------------------------------------------------ places
    public static Vector3 Dir(double lat, double lon) => SpaceMap.LatLon((float)lat, (float)lon);
    public Vector3 Middle => GlobalPosition;
    /// <summary>A place on its ground in the room, this far above it in radii.</summary>
    public Vector3 On(double lat, double lon, float up = 0) => Middle + Turn * Dir(lat, lon) * Radius * (1 + up);
    public Vector3 On(Vector3 dir, float up = 0) => Middle + Turn * dir * Radius * (1 + up);
    /// <summary>How squarely a place faces the eye: 1 in the middle, 0 at the edge, below 0 behind.</summary>
    public float Facing(Vector3 dir, Vector3 eye) { var n = Turn * dir; return n.Dot((eye - Middle - n * Radius).Normalized()); }
    /// <summary>Where a ray meets the ground, as a direction in the world's own frame. Null when it misses.</summary>
    public Vector3? Hit(Vector3 from, Vector3 dir) { dir = dir.Normalized(); var c = Middle - from; float b = c.Dot(dir), d = Radius * Radius - (c - dir * b).LengthSquared(); if (b < 0 || d < 0) return null; return (Turn.Transposed() * ((from + dir * (b - Mathf.Sqrt(d)) - Middle) / Radius)).Normalized(); }
    /// <summary>The same, but a ray that misses gives the nearest place on the edge.</summary>
    public Vector3 Near(Vector3 from, Vector3 dir) { if (Hit(from, dir) is { } h) return h; dir = dir.Normalized(); var c = Middle - from; var n = (dir * c.Dot(dir) - c).Normalized(); return (Turn.Transposed() * (n * 0.999f - dir * 0.04f)).Normalized(); }
    /// <summary>Turned so that a place faces the eye, with north up.</summary>
    public Basis Facing(double lat, double lon, Vector3 eye)
    {
        var z = (eye - Middle).Normalized(); var up = (Vector3.Up - z * z.Y).Normalized(); var x = up.Cross(z); var room = new Basis(x, up, z); var n = Dir(lat, lon); var e = new Vector3(n.Z, 0, -n.X).Normalized(); var world = new Basis(e, n.Cross(e), n); return (room * world.Transposed()).Orthonormalized();
    }

    readonly Vector4[] _bp = new Vector4[MaxBands], _bf = new Vector4[MaxBands], _bk = new Vector4[MaxBands], _sa = new Vector4[MaxSites], _sk = new Vector4[MaxSites], _sl = new Vector4[MaxSites], _sm = new Vector4[MaxSites], _w = new Vector4[6], _storm = new Vector4[6];
    static Vector4 V(Vector3 v, float w) => new(v.X, v.Y, v.Z, w);

    public override void _Process(double delta)
    {
        _clock += (float)delta; if (_clock > 7200) _clock -= 7200; float r = Radius, reach = World switch { 1 => 1.16f, 3 => 2.46f, _ => 1.12f }; _core.Basis = Turn.Scaled(Vector3.One * r * (Whole > 0.55f ? 1 : 0.001f)); _core.Visible = _sky.Visible = Whole > 0.001f; _sky.Scale = Vector3.One * r * reach;
        int nb = Math.Min(Bands.Count, MaxBands); for (int i = 0; i < nb; i++) { var b = Bands[Bands.Count - nb + i]; _bp[i] = V(b.Pole, b.Width); _bf[i] = V(b.From, b.Gone); _bk[i] = b.Kind; }
        for (int i = 0; i < MaxSites; i++) { if (i >= Places.Count) { _sa[i] = default; continue; } var p = Places[i]; _sa[i] = V(p.At, p.Shown); _sk[i] = p.Know; _sl[i] = new(p.Landing ? 1 : 0, p.Time, p.Calling, p.Chosen); _sm[i] = new(p.Team, p.Spent, 0, 0); }
        for (int i = 0; i < 6; i++) { _w[i] = i < Storms.Count ? V(Dir(Storms[i].lat, Storms[i].lon), Mathf.DegToRad(Storms[i].reach)) : default; var s = SpaceMap.Storms[World] is { } l && i < l.Length ? l[i] : default; if (World == 0 && s.W > 0) { var q = new Basis(Vector3.Up, Mathf.DegToRad(Drift)) * new Vector3(s.X, s.Y, s.Z); s = V(q, s.W); } _storm[i] = s; }
        Feed(_globe[World]); if (_glass != null) Feed(_mirror[World]);
        var c = Glow[World]; _shine.LightColor = c; _shine.LightEnergy = 0.85f * Whole * Bright * Size; _shine.Position = Star * r * 0.4f;
    }

    void Feed(ShaderMaterial? m)
    {
        if (m == null) return; void S(string n, Variant v) => m.SetShaderParameter(n, v); int nb = Math.Min(Bands.Count, MaxBands);
        S("clock", _clock); S("radius", Radius); S("middle", Middle); S("world_turn", Turn.Transposed()); S("star", Star); S("star_dir", Star); S("bright", Bright); S("whole", Whole); S("cloud_drift", -Drift / 360f); S("scan_kind", 0); S("storm_at", _storm);
        S("bands", nb); S("band_pole", _bp); S("band_from", _bf); S("band_kind", _bk); S("layers", Layers); S("aim_pole", V(AimPole, AimWidth)); S("aim_hot", AimHot); S("site_at", _sa); S("site_know", _sk); S("site_look", _sl); S("site_more", _sm); S("storm_way", _w); S("storm_show", StormShow); S("storm_far", Mathf.DegToRad(StormFar)); if (Likely != null) S("like_map", Likely); S("like_show", LikelyShow);
    }
}
