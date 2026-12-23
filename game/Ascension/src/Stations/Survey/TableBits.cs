using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>A point of light over the table: the ship on its orbit, a craft on its way, a spark.</summary>
public partial class Spark : MeshInstance3D
{
    static QuadMesh? _q; static ShaderMaterial? _m;
    public Spark() { Mesh = _q ??= new QuadMesh { Size = Vector2.One }; MaterialOverride = _m ??= new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/spark.gdshader")!, RenderPriority = 11 }; CastShadow = ShadowCastingSetting.Off; GIMode = GIModeEnum.Disabled; ExtraCullMargin = 0.2f; Visible = false; }
    public void Set(Vector3 at, float size, Color ink, float power) { bool on = power > 0.01f && size > 0.0005f; Visible = on; if (!on) return; GlobalPosition = at; Scale = Vector3.One * size; SetInstanceShaderParameter(Nm.Of("ink"), ink); SetInstanceShaderParameter(Nm.Of("power"), power); }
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
        _m = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/bead.gdshader")! }; var map = $"res://assets/textures/space/{Maps[World]}.jpg"; if (ResourceLoader.Exists(map)) _m.SetShaderParameter(Nm.Of("map"), Keep.Load<Texture2D>(map)!); _m.SetShaderParameter(Nm.Of("air"), Air[World]); _m.SetShaderParameter(Nm.Of("hot"), World == 2 ? 1f : 0f);
        _ball = new MeshInstance3D { Mesh = new SphereMesh { Radius = Size, Height = Size * 2, RadialSegments = 40, Rings = 20 }, MaterialOverride = _m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; AddChild(_ball);
        if (World == 3) { _r = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/bead_ring.gdshader")! }; if (ResourceLoader.Exists("res://assets/textures/space/rings.png")) _r.SetShaderParameter(Nm.Of("strip"), Keep.Load<Texture2D>("res://assets/textures/space/rings.png")!); AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * Size * 4.5f }, MaterialOverride = _r, RotationDegrees = new Vector3(-72, 0, 14), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }); }
        foreach (var w in SurveyDirector.Data.Kinds.Where(k => k.World == World).Select(k => k.Want).Distinct().Take(3)) { _want[_n] = w; _sign[_n] = Signs.Make("Want" + w, 0.052f); AddChild(_sign[_n]); _n++; }
        if (World == 3) { _sign[_n] = Signs.Make("Tank", 0.052f); AddChild(_sign[_n]); _n++; }
    }
    /// <summary>What it could still give: the signs of places that are filled go dark.</summary>
    public void Show(Func<Want, bool> filled, bool visible, float d)
    {
        _near = Mathf.MoveToward(_near, visible ? 1 : 0, d * 1.6f); Visible = _near > 0.01f; if (!Visible) return; _lift = Mathf.Lerp(_lift, Lift, 1 - Mathf.Exp(-d * 9)); _ball.RotateY(d * 0.12f); Scale = Vector3.One * Mathf.Max(0.001f, _near * (1 + 0.22f * _lift)); _m.SetShaderParameter(Nm.Of("star"), _t.Globe.Star); _m.SetShaderParameter(Nm.Of("lift"), _lift); _r?.SetShaderParameter(Nm.Of("lift"), _lift);
        for (int i = 0; i < _n; i++) { _sign[i].Position = new Vector3(0, -Size - 0.045f, 0); bool f = World != 3 && filled(_want[i]); Signs.Set(_sign[i], Hud.Amber, _near * (f ? 0.12f : 0.42f + 0.5f * _lift)); float x = (i - (_n - 1) / 2f) * 0.060f; if (GetViewport()?.GetCamera3D() is { } c) _sign[i].GlobalPosition = GlobalPosition - Vector3.Up * (Size * 1.15f + 0.042f) + c.GlobalBasis.X * x; }
    }
}

/// <summary>The real craft, seen through the lab's windows: out from under the bow, past the glass with its engines lit, behind the globe, and away over the face of the world until it is one more spark. Or back.</summary>
public partial class LanderPass : Node3D
{
    Node3D? _ship; Node3D _heard = null!; OmniLight3D _glow = null!; readonly Spark[] _burn = new Spark[2]; float _t; bool _down; float _dur; Vector3 _far;
    /// <summary>Start one. site is the direction of the place in the room's own sky.</summary>
    public static void Fly(LabWindows hall, Vector3 site, bool down) { var p = new LanderPass { _down = down, _far = site.Normalized(), _dur = down ? 7.4f : 7.0f, Name = "Lander" }; hall.AddChild(p); }
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _ship = Exterior.Ship("descender", _down ? 0.75f : 0.6f); if (_ship == null) { QueueFree(); return; } AddChild(_ship);
        _glow = new OmniLight3D { LightColor = new Color("#a9c8ff"), LightEnergy = 0, OmniRange = 44, OmniAttenuation = 0.6f, ShadowEnabled = false, LightVolumetricFogEnergy = 0.4f, Position = new Vector3(0, 0, 4.5f) }; _ship.AddChild(_glow); for (int i = 0; i < 2; i++) AddChild(_burn[i] = new Spark()); AddChild(_heard = new Node3D { Name = "Heard" }); Move(0); Sfx.I.At(_down ? "craft_drop" : "craft_climb", _heard, -6, 1, 40);
    }
    // as he sees it from the table: how far to the right of the middle window, how high, how far away
    static readonly (float at, float az, float el, float far)[] Way = { (0, 39, 6, 27), (0.12f, 31.5f, -1.5f, 29), (0.28f, 25, -4.9f, 33), (0.44f, 17.5f, -6.0f, 46), (0.56f, 7, -6.6f, 84), (0.65f, -6, -6.9f, 170), (0.74f, -15.5f, -7.1f, 340), (0.88f, -20.5f, -7.6f, 800), (1, -23, -8.2f, 1700) };
    static float Bend(float a, float b, float c, float d, float t) => 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    static readonly Vector3 Eye = LabWindows.TableAt + new Vector3(3.30f, 2.55f, 0);      // there is no air out there: she is heard in the pane he sees her through
    /// <summary>In the hall's own space.</summary>
    static Vector3 At(float k)
    {
        int i = 0; while (i < Way.Length - 2 && k > Way[i + 1].at) i++; var (a, b, c, d) = (Way[Math.Max(0, i - 1)], Way[i], Way[i + 1], Way[Math.Min(Way.Length - 1, i + 2)]); float t = Mathf.Clamp((k - b.at) / (c.at - b.at), 0, 1);
        float az = Mathf.DegToRad(Bend(a.az, b.az, c.az, d.az, t)), el = Mathf.DegToRad(Bend(a.el, b.el, c.el, d.el, t)), far = Mathf.Exp(Bend(Mathf.Log(a.far), Mathf.Log(b.far), Mathf.Log(c.far), Mathf.Log(d.far), t)); return LabWindows.TableAt + new Vector3(3.30f, 2.55f, 0) + new Vector3(-Mathf.Cos(el) * Mathf.Cos(az), Mathf.Sin(el), -Mathf.Cos(el) * Mathf.Sin(az)) * far;
    }
    void Move(float d)
    {
        _t += d; float s = Mathf.Clamp(_t / _dur, 0, 1), k = _down ? s : 1 - s; var p = At(k); _heard.Position = Eye + (p - Eye).Normalized() * 6; var v = (At(Mathf.Min(1, k + 0.004f)) - At(Mathf.Max(0, k - 0.004f))) * (_down ? 1 : -1); if (v.LengthSquared() < 1e-6f) v = Vector3.Forward; v = v.Normalized(); var up = (Vector3.Up + v.Cross(Vector3.Up) * 0.35f).Normalized();
        _ship!.Transform = new Transform3D(Basis.LookingAt(v, Mathf.Abs(v.Dot(up)) > 0.98f ? Vector3.Right : up), p); float dist = p.DistanceTo(new Vector3(-9.4f, 2, 7.9f)), show = Mathf.Clamp(_t * 1.5f, 0, 1) * Mathf.Clamp((_dur - _t) * 1.4f, 0, 1); _glow.LightEnergy = 2.6f * Mathf.Clamp(1.35f - dist / 40f, 0, 1) * show;
        // from far off the engines are all there is to see
        var back = GlobalTransform * (p - v * 4.3f); float flick = 1 + 0.12f * Mathf.Sin(_t * 41) + 0.08f * Mathf.Sin(_t * 67); _burn[0].Set(back, Mathf.Max(2.4f, dist * 0.030f) * flick, new Color("#bcd4ff"), 1.5f * show); _burn[1].Set(back, Mathf.Max(0.9f, dist * 0.010f), new Color("#ffffff"), 2.6f * show); _ship.Visible = dist < 500;
    }
    public override void _Process(double delta) { if (_ship == null) return; Move((float)delta); if (_t >= _dur) QueueFree(); }
}
