using Godot;

namespace Ascension;

/// <summary>
/// Dresses small moving machines: the hand and the crawlers. Their models carry all surfaces in one mesh per part (material "multi",
/// surface number in vertex alpha), so a robot of thirty parts is thirty draw calls. Values are read from Mats, so tuning there reaches here.
/// </summary>
public static class FineMats
{
    static readonly string[] Order = { "pale", "graphite", "steel", "dark", "brass", "copper", "amber", "rubber", "foil", "fibre", "ceramic", "gun", "hull", "hull_pale", "winding", "deck" };   // as in art/parts_ext.py
    static readonly Dictionary<(float, float, float), ShaderMaterial> Cache = new();
    static StandardMaterial3D? _lens;
    /// <summary>fine: how much smaller scratches and chips are drawn (4 suits a hand, 2 a machine a metre across). bump: depth of the surface grain. tone: overall lightness.</summary>
    public static void Dress(Node root, float fine, float bump = 1f, float tone = 1f)
    {
        if (root is MeshInstance3D mi && mi.Mesh != null)
        {
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                var n = mi.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; if (n == "" && mi.Mesh is ArrayMesh am) n = am.SurfaceGetName(i);
                mi.SetSurfaceOverrideMaterial(i, n.StartsWith("multi") ? Multi(fine, bump, tone) : n.StartsWith("screen") ? _lens ??= new StandardMaterial3D { AlbedoColor = new Color(0.006f, 0.005f, 0.004f), Roughness = 0.16f, MetallicSpecular = 0.18f } : Mats.Get(n == "" ? "graphite" : n));
            }
            if (mi.Name.ToString().StartsWith("glow_")) mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            mi.GIMode = GeometryInstance3D.GIModeEnum.Disabled;
        }
        foreach (var c in root.GetChildren()) Dress(c, fine, bump, tone);
    }
    /// <summary>How much dust lies on machines dressed with these settings.</summary>
    public static void Dust(float fine, float bump, float tone, float dust) => Multi(fine, bump, tone).SetShaderParameter(Nm.Of("dust"), dust);
    /// <summary>How knocked about the paint is: 0 as the ship's own panels, 0.1 a working machine.</summary>
    public static void Nicks(float fine, float bump, float tone, float amount) => Multi(fine, bump, tone).SetShaderParameter(Nm.Of("nicks"), amount);
    static ShaderMaterial Multi(float fine, float bump, float tone)
    {
        if (Cache.TryGetValue((fine, bump, tone), out var hit)) return hit;
        return Cache[(fine, bump, tone)] = Build("weld_robot", _ => fine, bump, tone, 1.5f);
    }
    /// <summary>A material holding every surface in the table. fine gives the detail size for each surface name.</summary>
    public static ShaderMaterial Build(string shader, Func<string, float> size, float bump, float tone, float paintWear)
    {
        int k = Order.Length; Vector4[] a = new Vector4[k], b = new Vector4[k], c = new Vector4[k], d = new Vector4[k], e = new Vector4[k]; var m = new ShaderMaterial { Shader = Keep.Load<Shader>($"res://shaders/ship/{shader}.gdshader") };
        for (int i = 0; i < k; i++)
        {
            float fine = size(Order[i]);
            if (Mats.Get(Order[i]) is not ShaderMaterial s) continue;
            float F(string n, float x = 0) { var v = s.GetShaderParameter(n); return v.VariantType is Variant.Type.Float or Variant.Type.Int ? (float)v.AsDouble() : x; }
            Color C(string n) { var v = s.GetShaderParameter(n); return (v.VariantType == Variant.Type.Color ? v.AsColor() : Colors.Gray).SrgbToLinear(); }
            Color q = C("base"), w = C("wear_color"); bool paint = Order[i] == "amber";
            a[i] = new(q.R * tone, q.G * tone, q.B * tone, F("metal")); b[i] = new(F("rough", 0.5f), F("scratch", 0.5f) * (paint ? paintWear : 1f), F("grime", 0.5f), F("wear", 1) * (paint ? paintWear : 1f)); c[i] = new(w.R * tone, w.G * tone, w.B * tone, F("wear_metal", 1));
            d[i] = new(F("wear_rough", 0.3f), F("scale", 1) * fine, F("bump", 0.6f) * bump, F("vary", 0.1f)); e[i] = new(F("pattern"), F("pattern_scale", 1) * fine, F("pattern_strength") * bump, F("clear"));
        }
        m.SetShaderParameter(Nm.Of("m_base"), a); m.SetShaderParameter(Nm.Of("m_surf"), b); m.SetShaderParameter(Nm.Of("m_worn"), c); m.SetShaderParameter(Nm.Of("m_more"), d); m.SetShaderParameter(Nm.Of("m_pat"), e);
        foreach (var (slot, file) in new[] { ("tex_masks", "tex_masks"), ("tex_scratch_n", "tex_scratch_n"), ("tex_pattern_n", "pat_cast_n") }) { var f = $"res://assets/textures/{file}.png"; if (ResourceLoader.Exists(f)) m.SetShaderParameter(slot, Keep.Load<Texture2D>(f)); }
        return m;
    }
}

/// <summary>
/// Noah's right hand and forearm. Put this node where the wrist should be: -Z along the fingers, +Y the back of the hand.
/// Pose() bends the fingers; the forearm finds its own way back towards the elbow.
/// Poses: rest, rest_on, point, grip, pinch, flat, wipe, lever (and open, fist).
/// </summary>
public partial class HandRig : Node3D
{
    /// <summary>One pose, in degrees. Fingers 1 to 4: bend at the knuckle, spread, bend at the middle and end joints.
    /// Thumb: swing across, lift away, roll, then its two bends. Wrist: up, across, roll. Shift moves the hand, in millimetres.</summary>
    sealed record P(float[] F1, float[] F2, float[] F3, float[] F4, float[] Thumb, float[] Wrist, float[] Shift, float Life = 1f);

    static readonly Dictionary<string, P> Poses = new()
    {
        ["rest"]    = new([16, 1, 26, 14], [22, 0, 31, 17], [28, -1, 34, 19], [33, -3, 34, 20], [4, 0, 0, 12, 16], [-5, 0, 0], [0, 0, 0]),
        ["rest_on"] = new([13, 5, 21, 12], [14, 1, 23, 13], [17, -3, 25, 14], [22, -9, 26, 15], [-4, 8, 0, 8, 14], [7, 0, 0], [0, 0, 0]),
        ["point"]   = new([4, 0, 7, 4], [58, 0, 76, 40], [66, -1, 80, 42], [70, -3, 78, 42], [26, -8, 6, 26, 32], [-3, 0, 0], [0, 0, 0], 0.7f),
        ["grip"]    = new([46, 1, 66, 38], [50, 0, 68, 40], [54, -1, 68, 40], [58, -4, 66, 38], [34, 2, 14, 22, 34], [4, 0, 0], [0, 0, 0], 0.4f),
        ["pinch"]   = new([44, -2, 44, 22], [34, 0, 40, 20], [28, -2, 36, 18], [24, -5, 32, 18], [27, 2, 12, 12, 20], [2, 0, 0], [0, 0, 0], 0.6f),
        ["flat"]    = new([-5, 6, 3, 1], [-5, 1, 3, 1], [-4, -5, 3, 1], [-3, -13, 4, 2], [-14, 14, -6, 0, 0], [0, 0, 0], [0, 0, 0], 0.5f),
        ["wipe"]    = new([-2, 3, 8, 5], [-1, 0, 9, 6], [1, -2, 10, 6], [3, -6, 11, 7], [-8, 6, -4, 5, 8], [3, 0, 0], [0, 0, 0], 0.6f),
        ["lever"]   = new([42, 2, 56, 28], [48, 0, 60, 32], [54, -1, 62, 34], [60, -3, 60, 34], [12, -12, 4, 10, 10], [6, 0, 0], [0, 0, 0], 0.4f),
        ["open"]    = new([-8, 8, 2, 0], [-8, 1, 2, 0], [-7, -6, 2, 0], [-6, -15, 2, 0], [-22, 18, -6, -6, -4], [4, 0, 0], [0, 0, 0]),
        ["fist"]    = new([78, 0, 92, 52], [82, 0, 94, 54], [84, 0, 94, 54], [84, -2, 90, 50], [44, -6, 14, 30, 46], [-2, 0, 0], [0, 0, 0], 0.4f),
    };
    public static IEnumerable<string> PoseNames => Poses.Keys;

    /// <summary>The pose being held or reached.</summary>
    public string Current { get; private set; } = "rest";
    /// <summary>True when the model is there.</summary>
    public bool Loaded { get; private set; }
    /// <summary>True while the fingers are still travelling.</summary>
    public bool Moving => _t < 1f;
    /// <summary>Where the elbow is, in the world. Leave empty and it hangs below and right of the camera.</summary>
    public Vector3? Elbow;
    /// <summary>Small living motion, 0 to 1. Also scales the sweep of "wipe".</summary>
    public float Alive = 1f;
    /// <summary>A push or squeeze on top of the pose, 0 to 1: a finger pressing, a hand tightening on a bar.</summary>
    public float Press;
    /// <summary>Play the small servo sound when the hand changes pose.</summary>
    public bool Sounds = true;

    const int N = 28;       // 4 fingers x 4, thumb 5, wrist 3, shift 3, life 1
    readonly float[] _from = new float[N], _to = new float[N], _now = new float[N];
    readonly Node3D?[,] _finger = new Node3D?[5, 3]; readonly Basis[,] _home = new Basis[5, 3];
    Node3D? _hand, _arm; Transform3D _handHome, _armHome; float _t = 1f, _dur = 0.25f; double _clock; Quaternion _armTurn = Quaternion.Identity; bool _armSet; ulong _lastSound;

    public override void _Ready()
    {
        const string path = "res://assets/models/props/hand.glb";
        if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } scene) { GD.Print("[hand] no model yet"); return; }
        var model = scene.Instantiate<Node3D>(); AddChild(model); FineMats.Dress(model, 3.4f, 0.7f, 0.80f); FineMats.Nicks(3.4f, 0.7f, 0.80f, 0.07f); Quiet(model);
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _hand = model.FindChild("mv_hand", true, false) as Node3D; _arm = model.FindChild("mv_arm", true, false) as Node3D;
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) { var n = model.FindChild($"mv_f{f}_{j + 1}", true, false) as Node3D; _finger[f, j] = n; if (n != null) _home[f, j] = n.Transform.Basis; }
        if (_hand != null) _handHome = _hand.Transform; if (_arm != null) _armHome = _arm.Transform;
        Loaded = _hand != null; Fill(Poses["rest"], _to); Array.Copy(_to, _now, N); Array.Copy(_to, _from, N); Apply();
    }
    static void Quiet(Node n) { if (n is GeometryInstance3D g) g.LodBias = 4f; foreach (var c in n.GetChildren()) Quiet(c); }

    static void Fill(P p, float[] a)
    {
        p.F1.CopyTo(a, 0); p.F2.CopyTo(a, 4); p.F3.CopyTo(a, 8); p.F4.CopyTo(a, 12); p.Thumb.CopyTo(a, 16); p.Wrist.CopyTo(a, 21); p.Shift.CopyTo(a, 24); a[27] = p.Life;
    }

    /// <summary>Move the fingers to a named pose. Unknown names fall back to rest.</summary>
    public void Pose(string name, float seconds = 0.25f)
    {
        if (!Poses.TryGetValue(name, out var p)) { GD.PushWarning($"[hand] no pose '{name}'"); name = "rest"; p = Poses[name]; }
        if (name == Current && _t >= 1f) return;
        Current = name; Array.Copy(_now, _from, N); Fill(p, _to); _t = 0; _dur = Mathf.Max(0.01f, seconds);
        float travel = 0; for (int i = 0; i < 24; i++) travel += Mathf.Abs(_to[i] - _from[i]);
        ulong ms = Time.GetTicksMsec();
        if (Sounds && Visible && IsInsideTree() && travel > 60 && ms - _lastSound > 140 && Sfx.I != null) { _lastSound = ms; Sfx.I.Play("servo_hand", Mathf.Lerp(-22f, -15f, Mathf.Clamp(travel / 700f, 0, 1)), (float)GD.RandRange(0.93, 1.08)); }
    }
    /// <summary>Jump straight to a pose, for a first frame or a cut.</summary>
    public void Snap(string name) { bool s = Sounds; Sounds = false; Pose(name, 0.01f); Sounds = s; _t = 1; Array.Copy(_to, _now, N); _armSet = false; Apply(); }

    // Fingers do not all start together: the index leads, the little finger follows.
    static float Late(int i) => i < 16 ? (i / 4) * 0.07f : i < 21 ? 0.04f : 0f;
    static float Ease(float x) { x = Mathf.Clamp(x, 0, 1); float s = x * x * x * (x * (x * 6 - 15) + 10); return s + Mathf.Sin(x * Mathf.Pi) * x * x * 0.045f * (1 - x) * 4f; }

    public override void _Process(double delta)
    {
        if (!Loaded || !IsVisibleInTree()) return;
        float d = (float)delta; _clock += delta;
        if (_t < 1f)
        {
            _t = Mathf.Min(1f, _t + d / _dur);
            for (int i = 0; i < N; i++) { float l = Late(i); _now[i] = Mathf.Lerp(_from[i], _to[i], Ease((_t - l) / (1f - 0.25f))); }
            if (_t >= 1f) Array.Copy(_to, _now, N);
        }
        Apply();
    }

    float Drift(float speed, float seed) => (Mathf.Sin((float)(_clock * speed) + seed * 7.13f) + 0.6f * Mathf.Sin((float)(_clock * speed * 1.71) + seed * 3.7f) + 0.35f * Mathf.Sin((float)(_clock * speed * 2.93) + seed * 11.9f)) * 0.5f;

    void Apply()
    {
        if (_hand == null) return;
        float life = Alive * _now[27], press = Mathf.Clamp(Press, 0, 1); bool pressing = Current is "point" or "pinch", squeezing = Current is "grip" or "lever" or "fist";
        for (int f = 1; f <= 4; f++)
        {
            int o = (f - 1) * 4; float idle = Drift(0.8f + f * 0.07f, f) * 1.1f * life, tick = Mathf.Pow(Mathf.Max(0, Drift(0.33f, f * 2.3f)), 6f) * 5f * life;
            float sq = squeezing ? press * 5f : pressing && f == 1 ? press * 4f : 0;
            Set(f, 0, _now[o] + idle + tick + sq, _now[o + 1] + Drift(0.5f, f + 9) * 0.5f * life); Set(f, 1, _now[o + 2] + idle * 0.8f + tick * 0.7f + sq * 1.2f, 0); Set(f, 2, _now[o + 3] + idle * 0.5f + sq * 0.8f, 0);
        }
        if (_finger[0, 0] is { } th) th.Transform = new Transform3D(_home[0, 0] * new Basis(Vector3.Forward, Mathf.DegToRad(-_now[18])) * new Basis(Vector3.Up, Mathf.DegToRad(_now[17] + Drift(0.4f, 21) * 0.6f * life)) * new Basis(Vector3.Right, Mathf.DegToRad(-_now[16] - Drift(0.6f, 20) * 0.8f * life - (squeezing ? press * 4 : pressing ? press * 2 : 0))), th.Transform.Origin);
        Set(0, 1, _now[19] + Drift(0.7f, 22) * 0.8f * life, 0); Set(0, 2, _now[20] + Drift(0.7f, 23) * 0.8f * life + (squeezing ? press * 4 : 0), 0);

        float sweep = Current == "wipe" ? Mathf.Clamp(_t * 1.2f, 0, 1) * Alive : 0, w = (float)_clock * 5.2f;
        var shift = new Vector3(_now[24], _now[25], _now[26]) * 0.001f + new Vector3(Drift(0.45f, 31), Drift(0.6f, 32), Drift(0.5f, 33)) * 0.0011f * life + new Vector3(Mathf.Sin(w) * 0.055f, 0, Mathf.Cos(w * 0.5f) * 0.018f) * sweep + (pressing ? new Vector3(0, 0, -0.006f * press) : Vector3.Zero);
        var turn = Basis.FromEuler(new Vector3(Mathf.DegToRad(_now[21] + Drift(0.5f, 41) * 0.6f * life), Mathf.DegToRad(_now[22] + Drift(0.4f, 42) * 0.5f * life - Mathf.Sin(w) * 9f * sweep), Mathf.DegToRad(_now[23] + Drift(0.45f, 43) * 0.6f * life)));
        _hand.Transform = new Transform3D(_handHome.Basis * turn, _handHome.Origin + shift);
        if (_arm != null) { var q = AimArm(shift); _arm.Transform = new Transform3D(new Basis(q) * _armHome.Basis, _armHome.Origin + shift); Upper(_armHome.Origin + shift + q * new Vector3(0, 0, 0.288f)); }
    }

    Node3D? _upper; MeshInstance3D? _elbow;
    /// <summary>When he reaches far, the forearm alone would end in mid-air: an elbow and an upper arm carry on to the shoulder, out of the picture.</summary>
    void Upper(Vector3 end)
    {
        if (!IsInsideTree() || GetViewport()?.GetCamera3D() is not { } c) return; var seen = c.GlobalTransform.AffineInverse() * (GlobalTransform * end); bool on = Elbow == null && seen.Z < -0.03f;
        if (!on) { if (_upper != null) { _upper.Visible = false; _elbow!.Visible = false; } return; }
        if (_upper == null)
        {
            _upper = (Node3D)_arm!.Duplicate(); _upper.Name = "upper"; AddChild(_upper); _elbow = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.0445f, Height = 0.089f, RadialSegments = 40, Rings = 20 }, MaterialOverride = Mats.Get("dark") }; AddChild(_elbow);
        }
        var s = GlobalTransform.AffineInverse() * (c.GlobalTransform * new Vector3(0.27f, -0.42f, 0.14f)); var v = end - s; float len = v.Length(); if (len < 0.02f) return; v /= len; float k = Mathf.Max(0.2f, len / 0.296f);
        var x = (Mathf.Abs(v.Y) < 0.95f ? Vector3.Up : Vector3.Right).Cross(v).Normalized(); _upper.Visible = _elbow!.Visible = true; _upper.Transform = new Transform3D(new Basis(x * 1.06f, v.Cross(x) * 1.06f, v * k), s - v * (0.007f * k)); _elbow.Position = end;
    }

    void Set(int f, int j, float bend, float spread)
    {
        if (_finger[f, j] is not { } n) return;
        n.Transform = new Transform3D(_home[f, j] * new Basis(Vector3.Up, Mathf.DegToRad(spread)) * new Basis(Vector3.Right, Mathf.DegToRad(-bend)), n.Transform.Origin);
    }

    /// <summary>Turn the forearm so it runs back to the elbow, within what a wrist can do.</summary>
    Quaternion AimArm(Vector3 shift)
    {
        Vector3? e = Elbow;
        if (e == null && IsInsideTree() && GetViewport()?.GetCamera3D() is { } c) e = c.GlobalTransform * new Vector3(0.30f, -0.44f, 0.12f);
        if (e == null || !IsInsideTree()) return Quaternion.Identity;
        var d = GlobalTransform.AffineInverse() * e.Value - shift; if (d.LengthSquared() < 1e-6f) return _armTurn; d = d.Normalized();
        float a = Mathf.Acos(Mathf.Clamp(d.Z, -1, 1)); const float most = 1.13f;    // 65 degrees
        var axis = Vector3.Back.Cross(d); var q = axis.LengthSquared() < 1e-8f ? Quaternion.Identity : new Quaternion(axis.Normalized(), Mathf.Min(a, most));
        _armTurn = _armSet ? _armTurn.Normalized().Slerp(q.Normalized(), 0.35f).Normalized() : q; _armSet = true; return _armTurn;
    }

    /// <summary>World position of a fingertip pad: 0 thumb to 4 little finger. For touching things exactly.</summary>
    public Vector3 Tip(int finger) => _finger[Mathf.Clamp(finger, 0, 4), 2] is { } n ? n.GlobalTransform * new Vector3(0, -0.004f, finger == 0 ? -0.025f : -0.021f) : GlobalPosition;
}
