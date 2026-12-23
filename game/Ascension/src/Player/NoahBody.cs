using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// Noah's own body: the man in concepts/noah, whole, from the crown of his head to his bare feet. He walks with the player, sits, lies,
/// and reaches for what he is asked to touch. Seen from inside (first person) his head is left out of the picture but not out of
/// mirrors and shadows; seen from outside he is whole.
/// </summary>
/// <remarks>
/// Places: "sit" and "sit_edge" take the middle of the seat's surface, "lie" the middle of the mattress with -Z towards the feet,
/// everything else the floor between his feet. -Z is always the way he faces.
/// </remarks>
public partial class NoahBody : Node3D
{
    public static NoahBody? I { get; private set; }
    /// <summary>How high his eyes are when he stands, and how tall he is, in metres.</summary>
    public const float EyeHeight = 1.74f, Tall = 1.86f;
    /// <summary>Stairs: his capsule climbs a plain ramp on layer 1; his feet look for the real steps on this layer first (collision layer 5). Nothing else collides with it.</summary>
    public const uint Footing = 1u << 4;
    /// <summary>He is drawn on this layer, so that things which must not show him (reflection probes, drawn once) can leave it out.</summary>
    public const uint Seen = 1u << 15;

    Transform3D _at = Transform3D.Identity, _from = Transform3D.Identity; float _t = 1, _dur = 0.6f; string _stance = ""; Vector3? _look; Node3D _fig = null!; bool _whole; float _eyes = 1;
    readonly Transform3D?[] _hand = new Transform3D?[2]; readonly float[] _reach = new float[2], _reachTime = { 0.35f, 0.35f };
    Skeleton3D? _skel; NoahRig? _rig; NoahLook? _skin; MeshInstance3D? _headM, _bodyM; readonly MeshInstance3D?[] _armM = new MeshInstance3D?[2], _eyeM = new MeshInstance3D?[2]; readonly Vector3[] _eyeAt = new Vector3[2];
    /// <summary>True as soon as the real body may be shown: it switches on the scenes that look at him from outside (the chair, the bed). False before that.</summary>
    public static bool Real { get; private set; } = false;
    /// <summary>The two skin materials, for tuning.</summary>
    public IEnumerable<ShaderMaterial> Skins => _skin == null ? [] : [_skin.Head, _skin.Skin];
    /// <summary>True when the model is there.</summary>
    public bool Loaded => _rig != null;

    /// <summary>Hold a whole-body stance at a place until Free: "stand", "sit", "sit_edge", "lie", "pod", "table", "crouch", "kneel", "ride".</summary>
    public void Take(string stance, Transform3D at, float seconds = 0.6f) { bool same = _stance == stance; _from = _fig != null && IsInsideTree() ? _fig.GlobalTransform : at; _stance = stance; _at = at.Orthonormalized(); if (!same) { _t = 0; _dur = Mathf.Max(0.01f, seconds); } }
    /// <summary>Move the place he holds (a chair that glides, a lift that rises) without starting the stance again.</summary>
    public void Carry(Transform3D at) => _at = at.Orthonormalized();
    /// <summary>Back to walking.</summary>
    public void Free(float seconds = 0.6f) { if (_stance == "") return; if (IsInsideTree()) _from = _fig.GlobalTransform; _stance = ""; _t = 0; _dur = Mathf.Max(0.01f, seconds); }
    /// <summary>The stance he holds, or "" when he is free to walk.</summary>
    public string Stance => _stance;
    /// <summary>True once he has got into the stance, or is walking again.</summary>
    public bool Settled => _t >= 1;

    /// <summary>Put a hand somewhere in the world, or null to let it hang. -Z runs along the fingers, +Y comes out of the back of the hand.
    /// His arms never stretch: he leans and turns to get there, and leaves it alone when it is out of reach.</summary>
    public void HandTo(bool left, Transform3D? at, string pose = "rest_on", float seconds = 0.35f) { int i = left ? 0 : 1; _hand[i] = at; _reachTime[i] = Mathf.Max(0.01f, seconds); }
    /// <summary>True when that hand has arrived.</summary>
    public bool HandThere(bool left) => _hand[left ? 0 : 1] != null && _reach[left ? 0 : 1] > 0.98f;
    /// <summary>Carry something in a hand while he walks, or null to put it away. "raise": forearm up in front, so it is in his own picture. "low": hanging at his side.
    /// The thing's own -Z is where it aims.</summary>
    public void Hold(bool left, Node3D? thing, string how = "raise") { int i = left ? 0 : 1; _held[i] = thing; _how[i] = how; if (thing != null && !thing.IsInsideTree()) AddChild(thing); }
    readonly Node3D?[] _held = new Node3D?[2]; readonly string[] _how = { "raise", "raise" };
    /// <summary>Harm, 0 to 1: the silver seams heat from dull amber to orange, and he walks stiffly.</summary>
    public float Strain { get => _strain; set { _strain = Mathf.Clamp(value, 0, 1); if (_skin != null) _skin.Heat = _strain; } }
    float _strain;
    /// <summary>Turn head and eyes to a point, or null to look where he likes.</summary>
    public void LookAt(Vector3? point) => _look = point;
    /// <summary>Lids: 1 open, 0 shut.</summary>
    public float Eyes { get => _eyes; set => _eyes = Mathf.Clamp(value, 0, 1); }
    /// <summary>Where his eyes are, in the world, looking along -Z.</summary>
    public Transform3D Head { get; private set; } = Transform3D.Identity;
    /// <summary>True: head and all, for a camera outside him. False: seen from his own eyes.</summary>
    public bool Whole { get => _whole; set { _whole = value; Parts(); } }

    public override void _EnterTree() { I = this; TopLevel = true; }
    public override void _ExitTree() { if (I == this) I = null; }

    public override void _Ready()
    {
        ProcessPriority = 50; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _fig = new Node3D { Name = "Figure" }; AddChild(_fig); Load(); Parts();
    }

    void Load()
    {
        const string path = "res://assets/models/props/noah.glb"; if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } scene) { GD.Print("[noah] no body yet"); return; }
        var model = scene.Instantiate<Node3D>(); _fig.AddChild(model); _skel = Find<Skeleton3D>(model); if (_skel == null) { GD.Print("[noah] the model has no skeleton"); return; }
        _rig = new NoahRig(_skel); _skin = new NoahLook();
        foreach (var m in All<MeshInstance3D>(model)) { _skin.Dress(m); m.Layers = Seen; m.GIMode = GeometryInstance3D.GIModeEnum.Disabled; m.LodBias = 3f; string n = m.Name; if (n.StartsWith("noah_head")) _headM = m; else if (n.StartsWith("noah_arm_l")) _armM[0] = m; else if (n.StartsWith("noah_arm_r")) _armM[1] = m; else if (n.StartsWith("noah_eye")) _eyeM[0] = m; else _bodyM = m; }
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path.Replace(".glb", ".json"))); var e = doc.RootElement.GetProperty("eyes"); for (int s = 0; s < 2; s++) { var a = e.GetProperty(s == 0 ? "L" : "R"); _eyeAt[s] = new Vector3((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble()); }
        if (_eyeM[0] is { } eye) { eye.TopLevel = false; eye.GetParent().RemoveChild(eye); _fig.AddChild(eye); var o = (MeshInstance3D)eye.Duplicate(); _fig.AddChild(o); _eyeM[1] = o; _skin.Dress(o); foreach (var x in _eyeM) x!.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        var mv = NoahMoves.Load(); _pose = new Quaternion[mv.Bones.Length]; _map = mv.Bones.Select(b => _rig.Has(b) ? _rig[b] : -1).ToArray();      // the engine keeps bones in an order of its own
    }
    static T? Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) if (Find<T>(c) is { } r) return r; return null; }
    static IEnumerable<T> All<T>(Node n) where T : Node { if (n is T t) yield return t; foreach (var c in n.GetChildren()) foreach (var r in All<T>(c)) yield return r; }
    void Parts() { if (_headM != null) _headM.CastShadow = _whole ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; foreach (var e in _eyeM) if (e != null) e.Visible = _whole; }

    Quaternion[] _pose = []; int[] _map = [];
    public override void _Process(double delta)
    {
        float d = (float)delta; _t = Mathf.Min(1, _t + d / _dur); float k = _t * _t * (3 - 2 * _t); var n = Noah.I;
        Transform3D to; if (_stance == "") { if (n == null || !IsInstanceValid(n)) return; to = new Transform3D(new Basis(Vector3.Up, n.Look.X), n.IsInsideTree() ? n.GetGlobalTransformInterpolated().Origin : n.Position); }
        else to = _stance switch { "lie" => _at * new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2), new Vector3(0, 0.16f, 0.93f)), "sit" or "sit_edge" => _at * new Transform3D(Basis.Identity, new Vector3(0, -0.45f, 0)), _ => _at };
        _fig.GlobalTransform = _t >= 1 ? to : _from.InterpolateWith(to, k); for (int i = 0; i < 2; i++) _reach[i] = Mathf.MoveToward(_reach[i], _hand[i] == null ? 0 : 1, d / _reachTime[i]);
        Pose();
        var eye = _fig.GlobalTransform * new Vector3(0, _stance is "sit" or "sit_edge" ? 1.24f : EyeHeight, -0.09f); var b = _fig.GlobalBasis; if (_look is { } p && (p - eye).LengthSquared() > 0.01f && Mathf.Abs((p - eye).Normalized().Y) < 0.99f) b = Basis.LookingAt((p - eye).Normalized(), Vector3.Up); Head = new Transform3D(b.Orthonormalized(), eye);
        for (int i = 0; i < 2; i++) if (_held[i] is { } h && IsInstanceValid(h)) { float s = i == 0 ? -1 : 1; h.GlobalTransform = _how[i] == "low" || n == null ? _fig.GlobalTransform * new Transform3D(new Basis(Vector3.Right, -1.2f), new Vector3(s * 0.27f, 0.78f, -0.05f)) : n.Eye.GlobalTransform * new Transform3D(Basis.Identity, new Vector3(s * 0.20f, -0.19f, -0.46f)); }
    }

    void Pose()
    {
        if (_rig is not { } r || _skel == null) return; var clip = NoahMoves.Load()[Shot.I.Arg("clip", "stand")]; if (clip != null) { clip.At(0, _pose, out var hips); for (int i = 0; i < _map.Length; i++) if (_map[i] >= 0) r.Q[_map[i]] = _pose[i]; r.Hips = hips; } r.Solve(); r.Push(_skel);
        for (int s = 0; s < 2; s++) if (_eyeM[s] is { } e) { var hd = r.Head; var t = r.G[hd] * r.RestG[hd].Inverse(); e.Transform = new Transform3D(new Basis(t), r.P[hd] + t * (_eyeAt[s] - r.RestP[hd])); }
    }
}
