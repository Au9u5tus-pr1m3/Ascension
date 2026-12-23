using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>A point of light over the table: the ship on its orbit, a craft on its way, a spark.</summary>
public partial class Spark : MeshInstance3D
{
    static QuadMesh? _q; static ShaderMaterial? _m;
    public Spark() { Mesh = _q ??= new QuadMesh { Size = Vector2.One }; MaterialOverride = _m ??= new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/spark.gdshader")!, RenderPriority = 11 }; CastShadow = ShadowCastingSetting.Off; GIMode = GIModeEnum.Disabled; ExtraCullMargin = 0.2f; Visible = false; }
    public void Set(Vector3 at, float size, Color ink, float power) { bool on = power > 0.01f && size > 0.0005f; Visible = on; if (!on) return; GlobalPosition = at; Scale = Vector3.One * size; SetInstanceShaderParameter("ink", ink); SetInstanceShaderParameter("power", power); }
}

/// <summary>One craft on its way between the ship and the ground, as a light with a short tail. It flares where it meets the air.</summary>
public partial class LightRun : Node3D
{
    const int N = 16; readonly Spark[] _s = new Spark[N]; public int Team; public bool Seen; static readonly Color Cool = new("#cfe0ff"), Warm = new("#ffb468"), Hot = new("#ff7a30");
    public override void _Ready() { for (int i = 0; i < N; i++) AddChild(_s[i] = new Spark()); }
    static Vector3 At(LabGlobe g, Vector3 ship, Vector3 site, float u) { float e = u * u * (3 - 2 * u); var d = ship.Slerp(site, e).Normalized(); return g.Middle + d * g.Radius * (1.004f + 0.30f * Mathf.Pow(1 - u, 1.7f)); }
    /// <summary>ship and site are directions in the room; t is how far the whole trip has got.</summary>
    public void Show(LabGlobe g, Vector3 ship, Vector3 site, float t, bool down)
    {
        for (int i = 0; i < N; i++)
        {
            float lag = i * 0.011f, u = down ? t - lag : 1 - t + lag; if (u < 0 || u > 1 || t <= 0 || t >= 1) { _s[i].Visible = false; continue; }
            float k = 1 - i / (float)N, burn = down ? Mathf.Exp(-Mathf.Pow((u - 0.86f) / 0.07f, 2)) : 0, lift = !down ? Mathf.Exp(-Mathf.Pow((u - 0.97f) / 0.06f, 2)) : 0; var c = Cool.Lerp(Warm, Mathf.Clamp(burn * 1.4f + lift, 0, 1)).Lerp(Hot, burn * 0.5f * (1 - k));
            _s[i].Set(At(g, ship, site, u), (i == 0 ? 0.075f : 0.050f * k) * (1 + burn * 1.5f + lift), c, (i == 0 ? 2.4f : 0.75f * k * k) * (1 + burn * 1.8f + lift));
        }
    }
    public void Hush() { foreach (var s in _s) s.Visible = false; }
}

/// <summary>One of the other worlds, small, hanging over the far side of the table. What lives there is shown by the signs of the five.</summary>
public partial class WorldBead : Node3D
{
    static readonly string[] Maps = { "living", "ice", "ember", "giant" }; static readonly Color[] Air = { new("#7fb4ff"), new("#bcd8f0"), new("#ff8a4a"), new("#ffd9a0") };
    public int World { get; private set; } public float Size { get; private set; } public float Lift; float _lift, _near; ShaderMaterial _m = null!; ShaderMaterial? _r; MeshInstance3D _ball = null!; readonly MeshInstance3D[] _sign = new MeshInstance3D[3]; readonly Want[] _want = new Want[3]; int _n; LabTable _t = null!;
    public WorldBead() { }
    public WorldBead(int world, LabTable t) { World = world; _t = t; Size = world switch { 1 => 0.060f, 2 => 0.075f, 3 => 0.088f, _ => 0.090f }; }
    public override void _Ready()
    {
        _m = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/bead.gdshader")! }; var map = $"res://assets/textures/space/{Maps[World]}.jpg"; if (ResourceLoader.Exists(map)) _m.SetShaderParameter("map", Keep.Load<Texture2D>(map)!); _m.SetShaderParameter("air", Air[World]); _m.SetShaderParameter("hot", World == 2 ? 1f : 0f);
        _ball = new MeshInstance3D { Mesh = new SphereMesh { Radius = Size, Height = Size * 2, RadialSegments = 40, Rings = 20 }, MaterialOverride = _m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; AddChild(_ball);
        if (World == 3) { _r = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/bead_ring.gdshader")! }; if (ResourceLoader.Exists("res://assets/textures/space/rings.png")) _r.SetShaderParameter("strip", Keep.Load<Texture2D>("res://assets/textures/space/rings.png")!); AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * Size * 4.5f }, MaterialOverride = _r, RotationDegrees = new Vector3(-72, 0, 14), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }); }
        foreach (var w in SurveyDirector.Data.Kinds.Where(k => k.World == World).Select(k => k.Want).Distinct().Take(3)) { _want[_n] = w; _sign[_n] = Signs.Make("Want" + w, 0.052f); AddChild(_sign[_n]); _n++; }
        if (World == 3) { _sign[_n] = Signs.Make("Tank", 0.052f); AddChild(_sign[_n]); _n++; }
    }
    /// <summary>What it could still give: the signs of places that are filled go dark.</summary>
    public void Show(Func<Want, bool> filled, bool visible, float d)
    {
        _near = Mathf.MoveToward(_near, visible ? 1 : 0, d * 1.6f); Visible = _near > 0.01f; if (!Visible) return; _lift = Mathf.Lerp(_lift, Lift, 1 - Mathf.Exp(-d * 9)); _ball.RotateY(d * 0.12f); Scale = Vector3.One * Mathf.Max(0.001f, _near * (1 + 0.22f * _lift)); _m.SetShaderParameter("star", _t.Globe.Star); _m.SetShaderParameter("lift", _lift); _r?.SetShaderParameter("lift", _lift);
        for (int i = 0; i < _n; i++) { _sign[i].Position = new Vector3(0, -Size - 0.045f, 0); bool f = World != 3 && filled(_want[i]); Signs.Set(_sign[i], Hud.Amber, _near * (f ? 0.12f : 0.42f + 0.5f * _lift)); float x = (i - (_n - 1) / 2f) * 0.060f; if (GetViewport()?.GetCamera3D() is { } c) _sign[i].GlobalPosition = GlobalPosition - Vector3.Up * (Size * 1.15f + 0.042f) + c.GlobalBasis.X * x; }
    }
}

/// <summary>The real craft, seen through the lab's windows: down from the bay, past the glass with its engines lit, and away towards the place it is going to. Or back.</summary>
public partial class LanderPass : Node3D
{
    Node3D? _ship; OmniLight3D _glow = null!; float _t; bool _down; float _dur; Vector3 _far; Vector3 _was; bool _spoke;
    /// <summary>Start one. site is the direction of the place in the room's own sky.</summary>
    public static void Fly(LabWindows hall, Vector3 site, bool down) { var p = new LanderPass { _down = down, _far = site.Normalized(), _dur = down ? 9.5f : 9f, Name = "Lander" }; hall.AddChild(p); }
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _ship = Exterior.Ship("descender", _down ? 0.75f : 0.6f); if (_ship == null) { QueueFree(); return; } AddChild(_ship); _glow = new OmniLight3D { LightColor = new Color("#a9c8ff"), LightEnergy = 0, OmniRange = 19, OmniAttenuation = 0.8f, ShadowEnabled = false, LightVolumetricFogEnergy = 0.5f, Position = new Vector3(0, 0, 4.5f) }; _ship.AddChild(_glow); _was = At(0); Move(0);
    }
    /// <summary>In the hall's own space. It leaves from over the bow side, falls past the second window and shrinks towards the ground.</summary>
    Vector3 At(float k)
    {
        Vector3 a = new(-15.5f, 10.5f, -7.5f), b = new(-19f, 3.0f, 0.5f), c = new(-46f, -7f, 7f), d = new Vector3(-6, 1.6f, 7.9f) + _far * 900; float u = Mathf.Pow(k, 1.55f), v = Mathf.Pow(k, 5.5f); var p = a * ((1 - u) * (1 - u)) + b * (2 * u * (1 - u)) + c * (u * u); return p.Lerp(d, v);
    }
    void Move(float d)
    {
        _t += d; float k = Mathf.Clamp(_t / _dur, 0, 1); if (!_down) k = 1 - k; var p = At(k); var v = (At(Mathf.Min(1, k + 0.004f)) - At(Mathf.Max(0, k - 0.004f))) * (_down ? 1 : -1); if (v.LengthSquared() < 1e-6f) v = Vector3.Forward; v = v.Normalized(); var up = (Vector3.Up + v.Cross(Vector3.Up) * 0.25f).Normalized();
        _ship!.Transform = new Transform3D(Basis.LookingAt(v, Mathf.Abs(v.Dot(up)) > 0.98f ? Vector3.Right : up), p); float near = Mathf.Clamp(1.3f - (p - new Vector3(-9.4f, 2, 7.9f)).Length() / 30f, 0, 1); _glow.LightEnergy = 5.5f * near * Mathf.Clamp(_t * 1.5f, 0, 1) * Mathf.Clamp((_dur - _t) * 2, 0, 1);
    }
    public override void _Process(double delta) { if (_ship == null) return; Move((float)delta); if (_t >= _dur) QueueFree(); }
}
