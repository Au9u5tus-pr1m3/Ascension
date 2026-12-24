using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// Noah's own body: the man in concepts/noah, whole, from the crown of his head to his bare feet. He walks with the player, sits, lies,
/// and reaches for what he is asked to touch. Seen from inside (first person) his head is left out of the picture but not out of
/// mirrors and shadows; seen from outside he is whole.
/// </summary>
/// <remarks>
/// Places: "sit", "sit_edge" and "ride" take the middle of the seat's surface, "lie" the middle of the mattress with -Z towards the feet,
/// everything else the floor between his feet. -Z is always the way he faces. "ride" is a seat with a plate for his feet that carries them along.
/// The parts: NoahWalk (gaits and feet), NoahArms (look, breath, hands), NoahRig (bones), NoahLook (surfaces).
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
    /// <summary>True as soon as the real body may be shown: it switches on the scenes that look at him from outside (the chair, the bed). False before that.</summary>
    public static bool Real { get; private set; } = false;

    Transform3D _at = Transform3D.Identity, _figAt = Transform3D.Identity; float _t = 1, _dur = 0.6f; string _stance = "", _fromStance = ""; Vector3? _look; Node3D _fig = null!; bool _whole, _snap, _walkIn, _drawn; float _eyes = 1, _strain;
    Vector3 _rootAt, _walkFrom; float _walkYaw, _lead = 0.10f, _own; Skeleton3D? _skel; NoahRig? _rig; NoahLook? _skin; MeshInstance3D? _headM, _bodyM; readonly MeshInstance3D?[] _armM = new MeshInstance3D?[2], _eyeM = new MeshInstance3D?[2]; readonly Vector3[] _eyeAt = new Vector3[2]; int[] _map = [];
    Quaternion[] _fq = []; Vector3 _fHip; Quaternion _fRot = Quaternion.Identity; readonly Vector3[] _fAnk = new Vector3[2]; readonly Quaternion[] _fFoot = new Quaternion[2];
    /// <summary>The two skin materials, for tuning.</summary>
    public IEnumerable<ShaderMaterial> Skins => _skin == null ? [] : [_skin.Head, _skin.Skin];
    /// <summary>True when the model is there.</summary>
    public bool Loaded => _rig != null;

    static bool Walks(string s) => s is "" or "stand";
    /// <summary>Hold a whole-body stance at a place until Free: "stand", "sit", "ride", "sit_edge", "lie", "pod", "table", "crouch", "kneel".</summary>
    public void Take(string stance, Transform3D at, float seconds = 0.6f)
    {
        at = at.Orthonormalized(); if (_stance == stance) { _at = at; if (stance != "stand") return; } bool walk = Walks(stance) && Walks(_stance); if (walk) { _walkFrom = _rootAt; _walkYaw = _rootYaw; _walkIn = _drawn && _rootAt.DistanceTo(at.Origin) < 6; _snap = false; } else { Remember(); _walkIn = false; if (Walks(stance)) _hasWas = false; }
        _fromStance = _stance; _stance = stance; _at = at; _t = 0; _dur = Mathf.Max(0.01f, seconds);
    }
    /// <summary>Move the place he holds (a chair that glides, a lift that rises) without starting the stance again.</summary>
    public void Carry(Transform3D at) => _at = at.Orthonormalized();
    /// <summary>Back to walking.</summary>
    public void Free(float seconds = 0.6f) { if (_stance == "") return; bool walk = Walks(_stance); if (!walk) { Remember(); _hasWas = false; } else _snap = false; _walkIn = false; _fromStance = _stance; _stance = ""; _t = walk ? 1 : 0; _dur = Mathf.Max(0.01f, seconds); }
    /// <summary>The stance he holds, or "" when he is free to walk.</summary>
    public string Stance => _stance;
    /// <summary>True once he has got into the stance, or is walking again.</summary>
    public bool Settled => _t >= 1;
    /// <summary>Harm, 0 to 1: the silver seams heat from dull amber to orange, and he walks stiffly.</summary>
    public float Strain { get => _strain; set { _strain = Mathf.Clamp(value, 0, 1); if (_skin != null) _skin.Heat = _strain; } }
    /// <summary>Turn head and eyes to a point, or null to look where he likes.</summary>
    public void LookAt(Vector3? point) => _look = point;
    /// <summary>Lids: 1 open, 0 shut.</summary>
    public float Eyes { get => _eyes; set => _eyes = Mathf.Clamp(value, 0, 1); }
    /// <summary>Where his eyes are, in the world, looking along -Z: the way his head lies on its own, before he turns it to look at something.</summary>
    public Transform3D Head { get; private set; } = Transform3D.Identity;
    /// <summary>True while a camera is so close that he would only be in its way.</summary>
    public bool Unseen => _veil > 0.985f;
    /// <summary>How far he is faded out, 0 to 1. When a wall pushes the camera up to his head it looks past him, not through him.</summary>
    public float Veil { get => _veil; set { value = Mathf.Clamp(value, 0, 1); if (value == _veil) return; _veil = value; if (_skin != null) _skin.Veil = value; } }
    float _veil;
    /// <summary>For the tests: every joint, from the place he holds.</summary>
    public IEnumerable<(string Name, Vector3 At)> Joints() => _rig is { } r ? Enumerable.Range(0, r.Count).Select(i => (r.Name[i], r.P[i])) : Array.Empty<(string, Vector3)>();
    /// <summary>True: head and all, for a camera outside him. False: seen from his own eyes.</summary>
    public bool Whole { get => _whole; set => _whole = value; }

    public override void _EnterTree() { I = this; TopLevel = true; }
    public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready() { ProcessPriority = 50; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; _fig = new Node3D { Name = "Figure" }; AddChild(_fig); foreach (var h in _h) { Array.Copy(Holds["rest"], h.Now, 21); Array.Copy(Holds["rest"], h.To, 21); } Load(); Real = Loaded && Shot.I.Arg("noah") != "0"; }      // --noah 0 plays without him, to compare

    void Load()
    {
        const string path = "res://assets/models/props/noah.glb"; if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } scene) { GD.Print("[noah] no body yet"); return; }
        var model = scene.Instantiate<Node3D>(); _fig.AddChild(model); _skel = Find<Skeleton3D>(model); if (_skel == null) { GD.Print("[noah] the model has no skeleton"); return; }
        var r = _rig = new NoahRig(_skel); _skin = new NoahLook();
        foreach (var m in All<MeshInstance3D>(model)) { _skin.Dress(m); m.Layers = Seen | BowMirror.Seen; m.GIMode = GeometryInstance3D.GIModeEnum.Disabled; m.LodBias = 100f; m.CustomAabb = new Aabb(-1.3f, -1.2f, -1.3f, 2.6f, 3.4f, 2.6f); string n = m.Name; if (n.StartsWith("noah_head")) _headM = m; else if (n.StartsWith("noah_arm_l")) _armM[0] = m; else if (n.StartsWith("noah_arm_r")) _armM[1] = m; else if (n.StartsWith("noah_eye")) _eyeM[0] = m; else _bodyM = m; }
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path.Replace(".glb", ".json"))); var e = doc.RootElement.GetProperty("eyes"); for (int s = 0; s < 2; s++) { var a = e.GetProperty(s == 0 ? "L" : "R"); _eyeAt[s] = new Vector3((float)a[0].GetDouble(), (float)a[1].GetDouble(), (float)a[2].GetDouble()); }
        if (_eyeM[0] is { } eye) { eye.CustomAabb = new Aabb(); eye.GetParent().RemoveChild(eye); _fig.AddChild(eye); var o = (MeshInstance3D)eye.Duplicate(); _fig.AddChild(o); _eyeM[1] = o; _skin.Dress(o); foreach (var x in _eyeM) x!.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        foreach (var m in new[] { _bodyM, _headM, _armM[0], _armM[1] }) if (m != null) Casters.Skinned(m);      // his shadow is drawn a dozen times a frame
        Lights(); var mv = NoahMoves.Load(); _map = mv.Bones.Select(b => r.Has(b) ? r[b] : -1).ToArray();      // the engine keeps bones in an order of its own
        for (int s = 0; s < 2; s++) for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) _fin[s, f, j] = r[$"f{f + 1}{j + 1}_{(s == 0 ? "L" : "R")}"]; _fq = new Quaternion[r.Count]; Array.Copy(r.Q, _fq, r.Count);
    }
    /// <summary>How strongly his own lights shine: rooms may turn them down for a dark scene. 1 is the ordinary measure.</summary>
    public static float Fill = 1;
    const uint Him = Seen | BowMirror.Seen; Node3D _stage = null!; SpotLight3D _key = null!; OmniLight3D _rim = null!, _soft = null!; readonly OmniLight3D[] _amber = new OmniLight3D[2];
    // much of the ship's light is painted on its walls and never reaches what moves, so he brings his own, which touches nothing but him:
    // a warm one from the front that models him, a cool one from behind that wakes the pearl, and the amber behind his jaw on neck and shoulder
    void Lights()
    {
        _stage = new Node3D { Name = "Lights", TopLevel = true }; AddChild(_stage); _key = new SpotLight3D { Position = new Vector3(-1.25f, 1.75f, -1.75f), SpotRange = 5.5f, SpotAngle = 34, SpotAngleAttenuation = 0.6f, SpotAttenuation = 0.7f, LightColor = new Color("#fff1e8"), LightSize = 0.22f, LightSpecular = 0.8f, ShadowEnabled = true, ShadowCasterMask = Seen, ShadowBias = 0.03f, ShadowNormalBias = 0.7f, ShadowOpacity = 0.72f, ShadowBlur = 2.2f, LightVolumetricFogEnergy = 0, LightCullMask = Him }; _stage.AddChild(_key); _key.Basis = Basis.LookingAt(new Vector3(0, 0.12f, 0) - _key.Position);
        OmniLight3D Add(Vector3 at, string c, float range, float spec) { var o = new OmniLight3D { Position = at, LightColor = new Color(c), OmniRange = range, OmniAttenuation = 0.9f, LightSpecular = spec, LightVolumetricFogEnergy = 0, LightCullMask = Him, ShadowEnabled = false }; _stage.AddChild(o); return o; }
        _rim = Add(new Vector3(1.15f, 1.35f, 1.55f), "#ffe8d8", 4.2f, 0.45f); _soft = Add(new Vector3(1.55f, 1.15f, -1.35f), "#f2e2d6", 4.2f, 0.8f); for (int s = 0; s < 2; s++) _amber[s] = Add(Vector3.Zero, "#ff8a26", 0.20f, 0.3f);
    }
    /// <summary>How much of his own light he keeps on the ground, where the sun and the sky light him: only enough for the strands to show in a storm.</summary>
    public static float Ashore = 1; int _where = -1;
    void Lit(NoahRig r, Transform3D fig)
    {
        var up = fig.Basis; float yaw = up.GetEuler().Y; _stage.GlobalTransform = new Transform3D(new Basis(Vector3.Up, yaw), fig * r.Hips); var land = LandWorld.I; int where = Stance == "pod" ? 0 : land == null ? 1 : 2;
        if (where != _where) { _where = where; _soft.Position = where == 0 ? new Vector3(0.9f, 0.2f, -1.7f) : new Vector3(1.55f, 1.15f, -1.35f); _rim.LightColor = new Color(where == 0 ? "#cfdbea" : "#ffe8d8"); foreach (var m in Skins) { m.SetShaderParameter(Nm.Of("cap"), where == 0 ? 9f : where == 1 ? 0.78f : 0.80f); m.SetShaderParameter(Nm.Of("sky"), where == 2 ? 0.75f : 1f); } }
        float k = Fill * (where == 0 ? 1 : where == 1 ? 0.68f : Ashore * (0.10f + 0.12f * Mathf.Max(land!.Look.Storm, land.Look.Dark))); _key.LightEnergy = 1.5f * k; _rim.LightEnergy = (where == 0 ? 1.05f : 0.95f) * k; _soft.LightEnergy = (where == 0 ? 0.28f : 0.66f) * k;
        for (int s = 0; s < 2; s++) { var t = HeadFree(r); _amber[s].GlobalPosition = fig * (r.P[r.Head] + t * (new Vector3(s == 0 ? -0.088f : 0.088f, 1.655f, -0.045f) - r.RestP[r.Head])); _amber[s].LightEnergy = 0.05f * _strain; }
    }
    static T? Find<T>(Node n) where T : Node { if (n is T t) return t; foreach (var c in n.GetChildren()) if (Find<T>(c) is { } r) return r; return null; }
    static IEnumerable<T> All<T>(Node n) where T : Node { if (n is T t) yield return t; foreach (var c in n.GetChildren()) foreach (var r in All<T>(c)) yield return r; }

    /// <summary>Keep the pose he is in, in the world, to move on from it.</summary>
    void Remember()
    {
        if (_rig is not { } r || !_drawn) { _snap = false; return; } _snap = true; Array.Copy(r.Q, _fq, r.Count); var fr = _figAt.Basis.GetRotationQuaternion(); _fHip = _figAt * r.Hips; _fRot = (fr * r.G[r.Root]).Normalized(); for (int s = 0; s < 2; s++) { _fAnk[s] = _figAt * r.P[r.Foot[s]]; _fFoot[s] = (fr * r.G[r.Foot[s]]).Normalized(); }
    }

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _clock += d; var n = Noah.I; bool player = n != null && IsInstanceValid(n) && n.IsInsideTree(); if (_rig is not { } r || _skel == null) return; _t = Mathf.Min(1, _t + d / _dur);
        bool arms = player && !_whole && _stance == "" && n!.AtStation; Transform3D fig; _own = Near(_own, _whole ? 0 : 1, _whole ? 18 : 7, d);
        if (arms) fig = FromTheEye(r, n!.Eye.GlobalTransform, d);
        else if (Walks(_stance))
        {
            _h[0].Shut = _h[1].Shut = false;
            Vector3 at; float look; bool air = false; if (_stance == "stand") { float k = Ease(_t), ay = _at.Basis.GetEuler().Y; at = _walkIn ? _walkFrom.Lerp(_at.Origin, k) : _at.Origin; look = _walkIn ? Mathf.LerpAngle(_walkYaw, ay, Ease(Mathf.Min(1, _t * 1.25f))) : ay; }
            else if (player) { at = n!.GetGlobalTransformInterpolated().Origin; look = n.Look.X; air = n.Airborne; } else if (Drive is { } dr) { at = dr.At; look = dr.Yaw; air = dr.Air; } else return;
            _rootAt = at; Stride(at, look, air, d); WalkPose(r, d); r.Solve(); var b = new Basis(Vector3.Up, _rootYaw); fig = new Transform3D(b, at + b.Z * (_lead * _own)); Feet(r, fig, d);
        }
        else { _h[0].Shut = _h[1].Shut = false; fig = _at; Held(r, fig); _rootAt = fig.Origin; _rootYaw = fig.Basis.GetEuler().Y; }
        if (_snap) { if (_t < 1) Across(r, fig); else _snap = false; }
        var eye = EyeMiddle(r); if (Walks(_stance)) _lead = Near(_lead, Mathf.Clamp(-eye.Z, 0.02f, 0.22f), 1.5f, d); Head = new Transform3D((fig.Basis * new Basis(HeadFree(r))).Orthonormalized(), fig * eye);
        Gaze(r, fig, d); Hands(r, fig, d); r.Solve(); r.Push(_skel); _fig.GlobalTransform = _figAt = fig; Eyeballs(r, fig); Carried(r, fig); Lit(r, fig); Show(player, arms); _drawn = true;
    }

    /// <summary>A stance as it was built, with his feet on whatever floor is there.</summary>
    void Held(NoahRig r, Transform3D fig)
    {
        var m = NoahMoves.Load(); if (m[_stance] is not { } c) { WalkPose(r, 0); r.Solve(); return; } var hips = r.RestAt[0]; Blend(c, 0, 1, r, ref hips); r.Hips = hips; r.Solve(); if (_stance == "lie") Rested(r); if (_stance is "ride" or "lie") return; bool seat = _stance.StartsWith("sit"); var inv = fig.AffineInverse();
        for (int s = 0; s < 2; s++) { var a = r.P[r.Foot[s]]; var w = fig * a; float add; if (seat) { if (!Floor(w with { Y = fig.Origin.Y - 0.28f }, 0.17f, 0.50f, out var hit, out _)) continue; add = hit.Y + r.FootHigh - w.Y; } else { if (!Floor(w with { Y = fig.Origin.Y }, 0.35f, 0.40f, out var hit, out _)) continue; add = hit.Y - fig.Origin.Y; } if (Mathf.Abs(add) < 0.002f) continue; var g = r.G[r.Foot[s]]; var h = r.G[r.Shin1[s]] * Vector3.Right; r.Leg(s, inv * (w + Vector3.Up * add), g, h); }
        r.Solve();
    }

    /// <summary>On his back the mattress carries him. The man it was recorded from lay on a floor with his knees drawn up a little, and was slighter: heels, elbows and hands come down on to the blanket.</summary>
    static void Rested(NoahRig r)
    {
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; var h = r.P[r.Leg1[s]]; float x = r.P[r.Foot[s]].X; r.Leg(s, new Vector3(x, 0.058f, h.Z - (r.Thigh + r.Shin) * 0.985f), r.G[r.Foot[s]], r.G[r.Shin1[s]] * Vector3.Right);
            r.Arm(s, new Vector3(side * 0.365f, 0.046f, r.P[r.Hand[s]].Z - 0.01f), r.G[r.Hand[s]], new Vector3(side, -0.8f, 0));
        }
        r.Solve();
    }

    /// <summary>From the pose he was in to the one he takes: the hips along their own path, the back bowing to keep the balance, one foot after the other.</summary>
    void Across(NoahRig r, Transform3D fig)
    {
        float t = _t, e = Ease(t); var fr = fig.Basis.GetRotationQuaternion(); var inv = fig.AffineInverse(); var hip = fig * r.Hips; var rot = (fr * r.G[r.Root]).Normalized(); var ank = new Vector3[2]; var foot = new Quaternion[2]; for (int s = 0; s < 2; s++) { ank[s] = fig * r.P[r.Foot[s]]; foot[s] = (fr * r.G[r.Foot[s]]).Normalized(); }
        bool lie = _stance == "lie" || _fromStance == "lie", up = !lie && hip.Y > _fHip.Y + 0.18f, down = !lie && hip.Y < _fHip.Y - 0.18f; static float Cut(float x, float a, float b) => Ease(Mathf.Clamp((x - a) / (b - a), 0, 1)); float ky = up ? Cut(t, 0.20f, 0.94f) : down ? Cut(t, 0.06f, 0.92f) : e, kx = up ? Cut(t, 0, 0.82f) : down ? Cut(t, 0, 0.88f) : e;
        for (int i = 0; i < r.Count; i++) if (i != r.Root) r.Q[i] = NoahRig.Mix(_fq[i], r.Q[i], e);
        var p = new Vector3(Mathf.Lerp(_fHip.X, hip.X, kx), Mathf.Lerp(_fHip.Y, hip.Y, ky) + (lie ? Mathf.Sin(t * Mathf.Pi) * 0.035f : 0), Mathf.Lerp(_fHip.Z, hip.Z, kx)); r.Hips = inv * p; r.Q[r.Root] = (fr.Inverse() * _fRot.Normalized().Slerp(rot.Normalized(), e)).Normalized(); r.Solve();
        if (up || down) { float bow = Mathf.Sin(Mathf.Clamp(up ? t * 1.12f : t, 0, 1) * Mathf.Pi); void Lean(int b, float a) { r.Nudge(b, NoahRig.About((r.G[r.Root] * r.RestG[r.Root].Inverse()).Normalized() * Vector3.Right, a * bow)); r.Solve(); } Lean(r.Root, -0.27f); Lean(r.Spine1, -0.09f); Lean(r.Spine2, -0.08f); Lean(r.Spine3, -0.06f); Lean(r.Neck1, 0.14f); Lean(r.Neck2, 0.14f); }
        for (int s = 0; s < 2; s++)
        {
            float far = _fAnk[s].DistanceTo(ank[s]), k = far < 0.035f ? e : lie ? s == 1 ? Cut(t, 0.06f, 0.80f) : Cut(t, 0.18f, 0.94f) : s == 0 ? Cut(t, 0.02f, 0.52f) : Cut(t, 0.36f, 0.88f); var a = _fAnk[s].Lerp(ank[s], k); if (far >= 0.035f && !lie) a.Y += Mathf.Sin(k * Mathf.Pi) * Mathf.Min(0.10f, 0.03f + far * 0.12f);
            if (lie && far >= 0.035f)      // over the edge of the bed, not through it: up first and then across, or across first and then down
            { float w0 = s == 1 ? 0.06f : 0.18f, w1 = s == 1 ? 0.80f : 0.94f, w = w1 - w0; bool rise = ank[s].Y > _fAnk[s].Y; float kh = rise ? Cut(t, w0 + 0.26f * w, w1) : Cut(t, w0, w0 + 0.70f * w), kv = rise ? Cut(t, w0, w0 + 0.52f * w) : Cut(t, w0 + 0.46f * w, w1); a = new Vector3(Mathf.Lerp(_fAnk[s].X, ank[s].X, kh), Mathf.Lerp(_fAnk[s].Y, ank[s].Y, kv) + Mathf.Sin(kv * Mathf.Pi) * 0.10f, Mathf.Lerp(_fAnk[s].Z, ank[s].Z, kh)); k = kh; }
            r.Leg(s, inv * a, (fr.Inverse() * _fFoot[s].Normalized().Slerp(foot[s].Normalized(), k)).Normalized(), r.G[r.Shin1[s]] * Vector3.Right);
        }
        r.Solve();
    }

    Vector3 _sh; float _shYaw; int _shOf = -1;
    /// <summary>
    /// At a job the camera is his eyes. What is near he reaches from his own shoulder, below and beside the picture. What the picture shows from further off
    /// he reaches from just outside its edge: the arm comes in from his side at its true size, and nothing of it is stretched. The view itself never moves.
    /// </summary>
    Transform3D FromTheEye(NoahRig r, Transform3D cam, float d)
    {
        var hips = r.RestAt[0]; _idle += d; if (NoahMoves.Load()["idle"] is { } idle) Blend(idle, _idle, 1, r, ref hips); r.Hips = hips; r.Solve(); _hasWas = false; var f = -cam.Basis.Z; float yaw = Mathf.Abs(f.Y) > 0.98f ? _rootYaw : Mathf.Atan2(-f.X, -f.Z); int s = _h[1].Want != null ? 1 : _h[0].Want != null ? 0 : -1;
        // from one hand to the other: his shoulders stay where they are until the hand that let go is out of the picture, and only then does the other arm come in from its own side
        if (s >= 0 && _shOf >= 0 && _shOf != s && _h[_shOf] is { Want: null, Thing: null, Reach: > 0.02f }) { _h[s].Shut = true; s = -1; }
        if (s >= 0)
        {
            var h = _h[s]; float side = s == 0 ? -1 : 1; var w = cam.AffineInverse() * h.Want!.Value.Origin; float own = yaw; bool ok = ShoulderAt(r, w, side, h.Reach > 0.05f, out var S, out bool aside);
            if (ok && aside) { var to = cam.Basis * (w - S); if (new Vector2(to.X, to.Z).Length() > 0.08f) own = Mathf.LerpAngle(yaw, Mathf.Atan2(-to.X, -to.Z), 0.6f); }
            h.Shut = !ok; if (ok) { bool fresh = _shOf != s || h.Reach < 0.02f; float k = fresh ? 1 : 1 - Mathf.Exp(-9 * d); _sh = _sh.Lerp(S, k); _shYaw = fresh ? own : Mathf.LerpAngle(_shYaw, own, k); _shOf = s; }
        }
        else if (_shOf >= 0 && _h[_shOf].Reach <= 0.001f) _shOf = -1;
        _rootYaw = yaw; var b = new Basis(Vector3.Up, _shOf >= 0 ? _shYaw : yaw); return _shOf < 0 ? new Transform3D(b, cam.Origin - b * EyeMiddle(r)) : new Transform3D(b, cam * _sh - b * r.P[r.Arm1[_shOf]]);
    }
    /// <summary>Where his shoulder is while he reaches for a wrist place w, both as the eye sees them: his own, leaning in as far as it takes while it stays out of the picture, or else just beyond the edge.</summary>
    bool ShoulderAt(NoahRig r, Vector3 w, float side, bool shown, out Vector3 S, out bool aside)
    {
        float full = r.UpperArm + r.ForeArm; S = new Vector3(side * 0.195f, -0.257f, 0.077f); aside = false; float over = w.DistanceTo(S) - full * 0.93f; if (over <= 0) return true; var to = (w - S).Normalized(); if (over <= 0.22f) { S += to * over; return true; }
        var v = GetViewport().GetVisibleRect().Size; float tv = Mathf.Tan(Mathf.DegToRad(GetViewport().GetCamera3D()?.Fov ?? 60) / 2), th = tv * v.X / Mathf.Max(1, v.Y); if (over < 0.55f && Clear(S + to * over, side, tv, th) > (shown ? 0.05f : 0.08f)) { S += to * over; return true; }
        aside = true; var like = (new Vector3(0.55f * side, -0.70f, 0.46f).Normalized() - to).Normalized(); foreach (float k in shown ? new[] { 0.80f, 0.88f, 0.96f, 0.985f } : new[] { 0.80f, 0.88f, 0.955f }) if (Beside(w, side, tv, th, full * k, shown ? 0.04f : 0.07f, like, out S)) return true; return false;
    }
    /// <summary>For a job: where his shoulder will be when that hand reaches for this place in the world, so the hand can lie in line with the arm.</summary>
    public Vector3 Shoulder(bool left, Vector3 wrist) { if (_rig is not { } r || GetViewport()?.GetCamera3D() is not { } c) return wrist; var cam = c.GlobalTransform; return ShoulderAt(r, cam.AffineInverse() * wrist, left ? -1 : 1, true, out var S, out _) ? cam * S : cam * new Vector3(left ? -0.195f : 0.195f, -0.257f, 0.077f); }
    /// <summary>How far a point lies outside the picture on his own side or below it, in metres; less than nothing inside.</summary>
    static float Clear(Vector3 p, float side, float tv, float th) { float z = -p.Z, away = Mathf.Max((side * p.X - th * z) / Mathf.Sqrt(1 + th * th), (-p.Y - tv * z) / Mathf.Sqrt(1 + tv * tv)); return z < -0.05f ? Mathf.Max(away, -z) : away; }
    /// <summary>A place for his shoulder, one arm's length from the wrist and out of the picture: beyond the edge on his own side or below it, as near as may be to the way his arm would come.</summary>
    static bool Beside(Vector3 wrist, float side, float tv, float th, float arm, float clear, Vector3 like, out Vector3 at)
    {
        at = default; float best = -9; for (int i = 0; i < 260; i++) { float y = 1 - 2 * (i + 0.5f) / 260, q = Mathf.Sqrt(1 - y * y), a = 2.399963f * i; var u = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); float l = u.Dot(like); if (l < 0.10f || l <= best) continue; var p = wrist + u * arm; if (Clear(p, side, tv, th) < clear) continue; best = l; at = p; }
        return best > -9;
    }

    void Show(bool player, bool arms)
    {
        bool own = !_whole; Visible = Real && !Unseen; _stage.Visible = Visible && IsVisibleInTree(); if (!Visible) return; bool only = arms; if (_bodyM != null) _bodyM.Visible = !only; if (_headM != null) { _headM.Visible = !only; _headM.Layers = own ? BowMirror.Seen : Seen | BowMirror.Seen; } foreach (var e in _eyeM) if (e != null) { e.Visible = !only; e.Layers = own ? BowMirror.Seen : Seen | BowMirror.Seen; }
        for (int s = 0; s < 2; s++) if (_armM[s] is { } a) a.Visible = !only || _h[s].Reach > 0.01f || _h[s].Thing != null;
    }
}
