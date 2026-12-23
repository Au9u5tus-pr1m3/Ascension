using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// The first room. A husk of a pod with a frosted lens, a machine arm that warms the glass, four claws and a lifting door.
/// The waking scene drives it through the public members; on its own it breathes, sways and opens the room door for Noah.
/// </summary>
[Module("waking_pod")]
public partial class WakingPod : ArkModule
{
    public static WakingPod? I { get; private set; }
    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }

    /// <summary>1 = glass thick with frost, 0 = clear. Eases by itself.</summary>
    public float Frost { get; set; } = 1f;
    /// <summary>0 dark with one lamp, 1 normal. Eases by itself.</summary>
    public float RoomLight { get; set; } = 1f;
    /// <summary>The two sliding leaves.</summary>
    public bool RoomDoorOpen { get; set; }
    /// <summary>Once true, the room door opens by itself when Noah is near.</summary>
    public bool RoomDoorFree;
    /// <summary>World space, looking out of the pod.</summary>
    public Transform3D EyeInPod => At("eye_pod");
    public Transform3D StandOutside => At("stand_pod");
    public bool PodIsOpen => _pod > 0.5f;

    Node3D? _door, _glass, _handle, _arm, _a1, _a2, _a3, _body, _left, _right; readonly Node3D?[] _latch = new Node3D?[4]; readonly Basis[] _latchHome = new Basis[4]; Vector3 _leftHome, _rightHome;
    float _t, _frost = 1, _light = 1, _pod, _podKick, _handleTurn, _back, _slide, _steamRate; readonly float[] _claw = new float[4]; bool _slideWas, _awayRun, _releaseRun;
    readonly List<GpuParticles3D> _steam = new(); GpuParticles3D? _breath; OmniLight3D? _ring, _inside; SpotLight3D? _key, _bodyLight; float _keyE, _bodyE, _insideE; readonly List<float> _lampE = new(); ShaderMaterial? _ice; Image? _wiped; ImageTexture? _wipedTex; CollisionShape3D? _block;
    (float yaw, float a1, float a2) _work, _fold; Basis _headWork = Basis.Identity, _headFold = Basis.Identity;
    static readonly string[] Cold = ["mv_pod_door", "cold_rim", "cold_lines", "mv_pod_handle", "mv_pod_latch_1", "mv_pod_latch_2", "mv_pod_latch_3", "mv_pod_latch_4"];

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _door = Part("mv_pod_door"); _glass = Part("mv_pod_glass"); _handle = Part("mv_pod_handle"); _arm = Part("mv_arm"); _a1 = Part("mv_arm_1"); _a2 = Part("mv_arm_2"); _a3 = Part("mv_arm_3"); _body = Part("mv_body"); _left = Part("mv_room_door_l"); _right = Part("mv_room_door_r");
        for (int i = 0; i < 4; i++) { _latch[i] = Part($"mv_pod_latch_{i + 1}"); _latchHome[i] = _latch[i]?.Basis ?? Basis.Identity; }
        _leftHome = _left?.Position ?? default; _rightHome = _right?.Position ?? default;
        _key = GetNodeOrNull<SpotLight3D>("spot_key"); _bodyLight = GetNodeOrNull<SpotLight3D>("spot_body"); _inside = GetNodeOrNull<OmniLight3D>("omni_pod"); _keyE = _key?.LightEnergy ?? 0; _bodyE = _bodyLight?.LightEnergy ?? 0; _insideE = _inside?.LightEnergy ?? 0; foreach (var l in Lamps) _lampE.Add(l.Energy);
        // the arm: where it works, and how it folds away against the dome
        if (Mark("arm_pose") is { } p) { _work = (p.F("yaw"), p.F("a1"), p.F("a2")); _fold = (-142f, 84f, 170f); }
        if (_a3 != null) { _headWork = _a3.Basis; var fore = Yaw(_fold.yaw) * Tilt(_fold.a1) * Tilt(_fold.a2); _headFold = fore.Inverse() * StarSide.AlongY(new Vector3(-0.25f, -1f, 0.35f)); _ring = new OmniLight3D { Position = new Vector3(0, 0.27f, 0), LightColor = new Color("#ffb878"), LightEnergy = 1.1f, OmniRange = 2.4f, OmniAttenuation = 1.3f, ShadowEnabled = true, LightSpecular = 0.5f, LightVolumetricFogEnergy = 0.8f }; _a3.AddChild(_ring); }
        MakeIce();
        for (int i = 1; i <= 3; i++) if (Mark($"fx_steam_{i}") is { } m) { var s = StarSide.Steam(this, m.At.Origin, i == 3 ? new Vector3(0, -0.6f, 0.9f) : new Vector3(Mathf.Sign(m.At.Origin.X) * 0.3f, 0.15f, 1f), 0.9f, 34, 1.9f, 0.34f, 0.20f); s.Emitting = false; _steam.Add(s); }
        _breath = StarSide.Steam(this, new Vector3(0, 0.14f, -4.45f), new Vector3(0, -0.05f, 0.5f), 0.16f, 22, 3.6f, 0.42f, 0.10f, new Vector3(0.36f, 0.02f, 0.06f));
        var wall = new StaticBody3D { Name = "leaf_block" }; _block = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.5f, 2.2f, 0.12f) }, Position = new Vector3(0, 1.1f, -0.3f) }; wall.AddChild(_block); AddChild(wall);
        // a game picked up later starts with him already out
        if (Game.I != null && Game.I.Stage is > Stage.Waking || Shot.I.Arg("pod") == "open") Awake(); if (Shot.I.Arg("pod") == "dark") { RoomLight = _light = 0; } if (Shot.I.Arg("pod") == "wiped") { RoomLight = _light = 0; _back = 1; _ = WipeGlass(0.4f); } Pose(0);
    }

    /// <summary>Everything as it stands once he has left the pod.</summary>
    public void Awake() { Frost = _frost = 0.05f; RoomLight = _light = 1; _back = 1; _pod = 1; _handleTurn = 1; for (int i = 0; i < 4; i++) _claw[i] = 1; RoomDoorFree = true; _awayRun = _releaseRun = true; }

    static Basis Yaw(float deg) => new(Vector3.Up, Mathf.DegToRad(deg));
    static Basis Tilt(float deg) => new(Vector3.Right, Mathf.DegToRad(deg));

    // ---------------------------------------------------------------- the waking scene
    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return (float)(GetProcessDeltaTime() * Say.Pace); }
    async Task Over(float s, Action<float> f) { float t = 0; while (t < 1) { t = Mathf.Min(1, t + await Frame() / s); f(t); } }

    /// <summary>The machine arm draws back from the glass and folds itself up under the dome.</summary>
    public async void ArmAway()
    {
        if (_awayRun) return; _awayRun = true; if (_a2 != null) Sfx.I.At("arm_move", _a2, -3, 0.94f); bool again = false;
        try { await Over(4.2f, k => { _back = k; if (!again && k > 0.45f) { again = true; if (_a2 != null) Sfx.I.At("arm_move", _a2, -7, 1.04f); } }); } catch (ObjectDisposedException) { }
    }

    /// <summary>Clears a smeared patch at eye height as his palm crosses.</summary>
    public async Task WipeGlass(float seconds)
    {
        if (_wiped == null || _wipedTex == null) return; var from = _glass != null && Mark("hand_glass") is { } h ? h.At.Origin - new Vector3(0, 1.63f, 0) : new Vector3(-0.06f, -0.03f, 0); float was = 0;
        await Over(Mathf.Max(0.3f, seconds), k =>
        {
            for (float q = was; q <= k; q += 0.012f) Smear(from.X + 0.15f * Mathf.Sin(q * Mathf.Tau * 1.5f), from.Y + 0.035f + 0.05f * Mathf.Sin(q * Mathf.Tau), 0.052f, 0.078f); was = k; _wipedTex.Update(_wiped);
        });
        Frost = Mathf.Min(Frost, 0.66f);
    }

    /// <summary>One of the ship's crawlers comes over the pod, looks in at him, and goes.</summary>
    public async void CrawlerLook()
    {
        try
        {
            var c = new Crawler { Name = "visitor", Pace = 0.42f, Stance = 0.72f }; AddChild(c); await Frame(); var g = GlobalTransform; var n = g.Basis.Orthonormalized();
            Vector3 On(float x, float y, float up = 0) => g * new Vector3(x, y, -4.86f + Husk(x, y) + up); Vector3 Nm(float x, float y) => n * HuskNormal(x, y);
            var a = new Track(); a.Add(g * new Vector3(0.98f, 2.62f, -4.98f), n * Vector3.Back); a.Add(g * new Vector3(0.80f, 2.35f, -4.98f), n * Vector3.Back); a.Add(On(0.36f, 2.10f), Nm(0.36f, 2.10f)); a.Add(On(0.16f, 2.00f), Nm(0.16f, 2.00f)); a.Add(On(0.05f, 1.90f), Nm(0.05f, 1.90f));
            c.Watch = EyeInPod.Origin; c.Place(g * new Vector3(0.98f, 2.62f, -4.98f), n * Vector3.Back, n * new Vector3(-0.4f, -1f, 0)); c.Walk(a); await Until(() => c.Arrived, 7);
            c.Stand(); c.Chirp(-6); await Pause(2.4f); c.Chirp(-9); await Pause(0.5f); c.Pace = 0.95f;
            var b = new Track(); b.Add(c.Spot, c.Upward); b.Add(On(-0.16f, 2.02f), Nm(-0.16f, 2.02f)); b.Add(On(-0.38f, 2.12f), Nm(-0.38f, 2.12f)); b.Add(g * new Vector3(-0.84f, 2.42f, -4.98f), n * Vector3.Back); b.Add(g * new Vector3(-1.05f, 2.95f, -4.98f), n * Vector3.Back); c.Walk(b); await Until(() => c.Arrived, 6); c.QueueFree();
        }
        catch (ObjectDisposedException) { }
        catch (Exception e) { GD.Print($"[pod] no visitor: {e.Message}"); }
    }
    async Task Until(Func<bool> f, float most) { while (most > 0 && !f()) most -= await Frame(); }
    async Task Pause(float s) { while (s > 0) s -= await Frame(); }

    /// <summary>The handle turns, four claws draw back in order, the seal lets go and the front swings clear. It stays open.</summary>
    public async Task ReleasePod()
    {
        if (_releaseRun) return; _releaseRun = true; if (!_awayRun) ArmAway(); var at = _door ?? this;
        await Over(0.5f, k => _handleTurn = StarSide.Ease(k)); Sfx.I.At("pod_release", at, 0, 1, 12);
        // timed to the sound: latches at 0, 0.34 and 0.64 s, the seal tears at 0.8, the gas follows
        await Over(1.06f, k => { float t = k * 1.06f; for (int i = 0; i < 4; i++) { float s = i switch { 0 => 0, 1 => 0.34f, 2 => 0.62f, _ => 0.68f }; _claw[i] = StarSide.Seg(t, s, s + 0.24f); } _podKick = StarSide.Seg(t, 0.80f, 1.0f); });
        foreach (var s in _steam) s.Emitting = true; _steamRate = 1; await Pause(0.75f); Sfx.I.At("pod_open", at, 0, 1, 12);
        await Over(2.42f, k => { _pod = k; if (k > 0.3f) foreach (var s in _steam) s.Emitting = false; }); Frost = 0; if (_breath != null) _breath.AmountRatio = 0.5f;
    }

    // ---------------------------------------------------------------- every frame
    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.1f); _t += d; float h = d * (float)Say.Pace;
        _frost = Mathf.MoveToward(_frost, Mathf.Clamp(Frost, 0, 1), h * 0.30f); _light = Mathf.MoveToward(_light, Mathf.Clamp(RoomLight, 0, 1), h * 0.38f); _steamRate = Mathf.MoveToward(_steamRate, 0, h * 0.2f);
        if (RoomDoorFree && Noah.I != null && IsInstanceValid(Noah.I)) { var q = GlobalTransform.AffineInverse() * Noah.I.GlobalPosition; bool near = Mathf.Abs(q.X) < 1.6f && q.Z > -2.35f && q.Z < 1.9f; RoomDoorOpen = near; }
        if (RoomDoorOpen != _slideWas) { _slideWas = RoomDoorOpen; if (_left != null && IsVisibleInTree()) Sfx.I.At(RoomDoorOpen ? "door_open" : "door_close", _left, -3); }
        _slide = Mathf.MoveToward(_slide, RoomDoorOpen ? 1 : 0, h / 1.05f); if (_block != null) _block.Disabled = _slide > 0.55f;
        if (_test && GetViewport().GetCamera3D() is { } cam) foreach (var c in cam.GetChildren()) if (c is BodyLamp b) b.Visible = false;
        Pose(d);
    }
    readonly bool _test = Shot.I.Arg("pod") != "";

    void Pose(float d)
    {
        // pod door: lifts off its seal, then swings up over his head and settles
        float k = StarSide.Ease(_pod), settle = _pod >= 1 ? 0 : Mathf.Sin(Mathf.Clamp((_pod - 0.72f) / 0.28f, 0, 1) * Mathf.Pi) * 0.030f; if (_door != null) _door.Basis = new Basis(Vector3.Right, -Mathf.DegToRad(2.4f * _podKick * (1 - k) + 88f * k) - settle);
        if (_handle != null) _handle.Basis = new Basis(Vector3.Right, Mathf.DegToRad(52f * _handleTurn));
        for (int i = 0; i < 4; i++) if (_latch[i] is { } l) l.Basis = _latchHome[i] * new Basis(Vector3.Up, -Mathf.DegToRad(104f * _claw[i]));
        if (_left != null) _left.Position = _leftHome + new Vector3(0.755f * StarSide.Ease(_slide), 0, 0); if (_right != null) _right.Position = _rightHome - new Vector3(0.755f * StarSide.Ease(_slide), 0, 0);
        if (_body != null) _body.Rotation = _body.Rotation with { X = 0.010f * Mathf.Sin(_t * 0.61f), Z = 0.012f * Mathf.Sin(_t * 0.47f + 1) };

        // the arm
        if (_arm != null && _a1 != null && _a2 != null && _a3 != null)
        {
            float reach = StarSide.Seg(_back, 0, 0.72f), ride = StarSide.Seg(_back, 0.22f, 1f), wrist = StarSide.Seg(_back, 0.12f, 0.8f), live = 0.6f * (1 - _back) + 0.25f;
            float sway = Mathf.Sin(_t * 0.83f) * live, dip = Mathf.Sin(_t * 1.31f + 2) * live;
            _arm.Basis = Yaw(-88f * ride); _a1.Basis = Yaw(Mathf.Lerp(_work.yaw, _fold.yaw, reach) + sway * 0.4f) * Tilt(Mathf.Lerp(_work.a1, _fold.a1, reach) + dip * 0.35f); _a2.Basis = Tilt(Mathf.Lerp(_work.a2, _fold.a2, reach) - dip * 0.5f); _a3.Basis = new Basis(_headWork.GetRotationQuaternion().Slerp(_headFold.GetRotationQuaternion(), wrist));
        }

        // light
        float one = 0.32f; for (int i = 0; i < Lamps.Count && i < _lampE.Count; i++) Lamps[i].Energy = _lampE[i] * (i == 0 ? Mathf.Lerp(one, 1, _light) : _light);
        float flick = 0.94f + 0.06f * Mathf.Sin(_t * 23f) * Mathf.Sin(_t * 7.1f); if (_key != null) _key.LightEnergy = _keyE * _light; if (_bodyLight != null) _bodyLight.LightEnergy = _bodyE * _light; StarSide.Level(Part("glow_boss"), _light);
        if (_ring != null) _ring.LightEnergy = Mathf.Lerp(1.1f, 0.32f, StarSide.Seg(_back, 0.3f, 1)) * flick; StarSide.Level(Part("glow_arm"), Mathf.Lerp(0.95f, 0.40f, StarSide.Seg(_back, 0.3f, 1)) * flick);
        if (_inside != null) { _inside.LightEnergy = _insideE * Mathf.Lerp(1f, 0.55f, _light); _inside.LightColor = new Color("#b4cfe8").Lerp(new Color("#ffdcb4"), _light * 0.7f); }
        StarSide.Level(Part("glow_door"), 0.7f + 0.45f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(_t * 1.9f), 3) + 2f * _steamRate);

        // cold
        _ice?.SetShaderParameter("frost", _frost); foreach (var n in Cold) if (Part(n) is GeometryInstance3D g) g.SetInstanceShaderParameter("frost", Mathf.Clamp(_frost * 0.52f, 0, 0.6f));
    }

    // ---------------------------------------------------------------- the lens
    /// <summary>The husk's front, as art/mod_waking_pod.py draws it.</summary>
    static float Husk(float x, float y) => -0.06f + 0.34f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(x / 0.66f, 2))) + 0.16f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((y - 1.17f) / 1.34f, 4)));
    static Vector3 HuskNormal(float x, float y) { const float e = 0.01f; return new Vector3(-(Husk(x + e, y) - Husk(x - e, y)) / (2 * e), -(Husk(x, y + e) - Husk(x, y - e)) / (2 * e), 1).Normalized(); }

    void MakeIce()
    {
        if (_glass is not GeometryInstance3D g) return;
        _wiped = Image.CreateEmpty(192, 192, false, Image.Format.R8); _wiped.Fill(Colors.Black); _wipedTex = ImageTexture.CreateFromImage(_wiped);
        _ice = new ShaderMaterial { Shader = new Shader { Code = Ice } }; _ice.SetShaderParameter("wiped", _wipedTex);
        foreach (var (slot, f) in new[] { ("tex_masks", "tex_masks"), ("tex_n", "tex_scratch_n") }) { var p = $"res://assets/textures/{f}.png"; if (ResourceLoader.Exists(p)) _ice.SetShaderParameter(slot, GD.Load<Texture2D>(p)); }
        g.MaterialOverride = _ice; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }
    void Smear(float x, float y, float rx, float ry)
    {
        if (_wiped == null) return; const float span = 0.72f; int w = 192; int x0 = (int)((x - rx) / span * w + w / 2f), x1 = (int)((x + rx) / span * w + w / 2f), y0 = (int)((y - ry) / span * w + w / 2f), y1 = (int)((y + ry) / span * w + w / 2f);
        for (int j = Math.Max(0, y0); j <= Math.Min(w - 1, y1); j++) for (int i = Math.Max(0, x0); i <= Math.Min(w - 1, x1); i++)
        {
            float u = ((i - w / 2f) / w * span - x) / rx, v = ((j - w / 2f) / w * span - y) / ry, r = u * u + v * v; if (r > 1) continue; float add = (1 - r) * 0.20f; float now = _wiped.GetPixel(i, j).R; _wiped.SetPixel(i, j, new Color(Mathf.Min(1, now + add), 0, 0));
        }
    }

    const string Ice = @"
shader_type spatial;
render_mode depth_draw_never, cull_back, specular_schlick_ggx;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D wiped : hint_default_black, filter_linear, repeat_disable;
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform float frost : hint_range(0.0, 1.0) = 1.0;
varying vec3 lp;
void vertex() { lp = VERTEX; }
float fern(vec2 p) {
	// needles that branch: two folded streak fields over a slow swirl
	vec4 s = texture(tex_masks, p * 0.55);
	vec2 q = p + (s.rb - 0.5) * 0.10;
	float a = texture(tex_masks, vec2(q.x * 1.1 + q.y * 3.7, q.y * 0.9 - q.x * 0.3)).a;
	float b = texture(tex_masks, vec2(q.x * 3.3 - q.y * 2.2, q.y * 2.4 + q.x * 1.6)).b;
	return clamp(s.r * 0.40 + a * 0.38 + b * 0.30, 0.0, 1.0);
}
void fragment() {
	vec2 uv = lp.xy;
	float rim = length(uv * vec2(3.45, 3.75));
	float grow = fern(uv * 2.2);
	float fine = texture(tex_masks, uv * 17.0).g * 0.5 + texture(tex_masks, uv * 9.0 + 0.3).r * 0.5;
	float hold = 0.62 * (1.0 - smoothstep(0.35, 1.05, rim)) + 0.46 * (1.0 - grow);
	float f = smoothstep(hold - 0.22, hold + 0.24, frost * 1.42);
	float w = texture(wiped, uv / 0.72 + 0.5).r;
	float streak = texture(tex_masks, vec2(uv.y * 5.0 + sin(uv.x * 9.0) * 0.12, uv.x * 0.35 + 0.2)).a;
	float gone = smoothstep(0.10, 0.62, w * (0.62 + 0.78 * streak));
	float lip = smoothstep(0.02, 0.22, w) * (1.0 - smoothstep(0.22, 0.62, w));
	f = clamp(f * (1.0 - 0.94 * gone) + lip * 0.25 * f, 0.0, 1.0);
	float wet = gone * smoothstep(0.62, 0.72, texture(tex_masks, uv * vec2(11.0, 7.0) + 0.61).b);
	vec2 bend = (texture(tex_n, uv * 5.0).xy - 0.5) * (0.012 + 0.085 * f) + (texture(tex_n, uv * 2.0).xy - 0.5) * (0.03 * f + 0.05 * wet);
	float lod = mix(0.6, 6.2, f) * (0.86 + 0.28 * fine) - wet * 0.4;
	vec3 back = textureLod(screen, SCREEN_UV + bend, max(lod, 0.0)).rgb;
	back = mix(back, textureLod(screen, SCREEN_UV - bend * 1.7, max(lod + 1.0, 0.0)).rgb, 0.35 * f);
	float body = f * (0.45 + 0.75 * grow) * (0.7 + 0.5 * fine);
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	vec3 n = normalize(vec3((texture(tex_n, uv * 7.0).xy * 2.0 - 1.0) * (0.10 + 0.75 * f), 1.0));
	NORMAL_MAP = n * 0.5 + 0.5;
	ALBEDO = vec3(0.70, 0.80, 0.88) * body * 0.85;
	METALLIC = 0.0;
	ROUGHNESS = mix(0.10, 0.72, f);
	SPECULAR = mix(0.25, 0.32, f);
	BACKLIGHT = vec3(0.42, 0.46, 0.50) * body;
	EMISSION = back * mix(vec3(0.95, 0.97, 0.98), vec3(0.66, 0.74, 0.80) * (0.72 + 0.5 * grow), f) + vec3(0.55, 0.72, 0.9) * 0.0016 * f * (1.0 - ndv * 0.4);
}";
}

/// <summary>Small helpers shared by the starboard stops.</summary>
static class StarSide
{
    public static float Ease(float t) { t = Mathf.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>Eased progress through the part of t between a and b.</summary>
    public static float Seg(float t, float a, float b) => Ease((t - a) / Mathf.Max(1e-4f, b - a));
    public static void Level(Node3D? n, float v) { if (n is GeometryInstance3D g) g.SetInstanceShaderParameter("level", v); }
    /// <summary>A turn whose +Y points along a direction.</summary>
    public static Basis AlongY(Vector3 d) { d = d.Normalized(); var u = Mathf.Abs(d.Y) > 0.97f ? Vector3.Right : Vector3.Up; var x = u.Cross(d).Normalized(); return new Basis(x, d, x.Cross(d)); }
    /// <summary>Two-link reach, in degrees: turn, first link from upright, second link from the first.</summary>
    public static (float Yaw, float A1, float A2) Reach(Vector3 s, Vector3 t, float l1, float l2)
    {
        var d = t - s; float h = new Vector2(d.X, d.Z).Length(), r = Mathf.Clamp(Mathf.Sqrt(h * h + d.Y * d.Y), Mathf.Abs(l1 - l2) + 0.01f, l1 + l2 - 0.001f), f = Mathf.Atan2(h, d.Y);
        float b = Mathf.Acos(Mathf.Clamp((l1 * l1 + r * r - l2 * l2) / (2 * l1 * r), -1, 1)), c = Mathf.Acos(Mathf.Clamp((r * r - l1 * l1 - l2 * l2) / (2 * l1 * l2), -1, 1)); return (Mathf.RadToDeg(Mathf.Atan2(d.X, d.Z)), Mathf.RadToDeg(f - b), Mathf.RadToDeg(c));
    }

    static ImageTexture? _puff; static readonly QuadMesh Quad = new() { Size = Vector2.One };
    static ImageTexture Puff()
    {
        if (_puff != null) return _puff; var n = new FastNoiseLite { Frequency = 0.035f, FractalOctaves = 4, Seed = 7 }; var img = Image.CreateEmpty(96, 96, true, Image.Format.Rgba8);
        for (int y = 0; y < 96; y++) for (int x = 0; x < 96; x++) { float r = new Vector2(x - 47.5f, y - 47.5f).Length() / 47.5f, a = Mathf.Pow(Mathf.Clamp(1 - r, 0, 1), 1.4f) * Mathf.Clamp(0.55f + n.GetNoise2D(x, y) * 1.3f, 0, 1); img.SetPixel(x, y, new Color(1, 1, 1, a)); }
        img.GenerateMipmaps(); return _puff = ImageTexture.CreateFromImage(img);
    }
    /// <summary>Steam or cold breath: soft, dim, fades where it meets a surface.</summary>
    public static GpuParticles3D Steam(Node3D parent, Vector3 at, Vector3 dir, float speed, int count, float life, float size, float strength, Vector3? box = null, string tint = "#cfc6ba")
    {
        var fade = new GradientTexture1D { Gradient = new Gradient { Offsets = [0f, 0.12f, 0.5f, 1f], Colors = [new Color(1, 1, 1, 0), new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0)] } }; var grow = new CurveTexture { Curve = new Curve() }; grow.Curve.AddPoint(new Vector2(0, 0.25f)); grow.Curve.AddPoint(new Vector2(1, 1f));
        var p = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box ?? new Vector3(0.02f, 0.02f, 0.02f), Direction = dir.Normalized(), Spread = 16, InitialVelocityMin = speed * 0.6f, InitialVelocityMax = speed * 1.3f, DampingMin = speed * 0.35f, DampingMax = speed * 0.6f, Gravity = new Vector3(0, speed > 0.4f ? 0.05f : -0.03f, 0), ScaleMin = size * 0.6f, ScaleMax = size * 1.35f, AngleMin = -180, AngleMax = 180, AngularVelocityMin = -14, AngularVelocityMax = 14, ColorRamp = fade, ScaleCurve = grow, Color = new Color(tint) with { A = strength } };
        var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, VertexColorUseAsAlbedo = true, AlbedoColor = new Color(0.34f, 0.32f, 0.30f), AlbedoTexture = Puff(), ProximityFadeEnabled = true, ProximityFadeDistance = 0.22f, DisableReceiveShadows = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var g = new GpuParticles3D { Amount = count, Lifetime = life, ProcessMaterial = p, DrawPass1 = Quad, MaterialOverride = m, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-2.5f, -2, -2.5f), new Vector3(5, 5, 5)), LocalCoords = false }; parent.AddChild(g); return g;
    }
    static readonly QuadMesh Streak = new() { Size = new Vector2(0.006f, 0.055f) };
    /// <summary>A burst of hot metal. Call Restart() to throw it.</summary>
    public static GpuParticles3D Sparks(Node3D parent, Vector3 at, Vector3 dir, int count = 26, float speed = 2.4f, float life = 0.55f, bool once = true)
    {
        var fade = new GradientTexture1D { Gradient = new Gradient { Offsets = [0f, 0.5f, 1f], Colors = [new Color(1, 0.86f, 0.6f), new Color(1, 0.45f, 0.12f), new Color(0.5f, 0.08f, 0.01f, 0)] } };
        var p = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.01f, Direction = dir.Normalized(), Spread = 38, InitialVelocityMin = speed * 0.3f, InitialVelocityMax = speed, Gravity = new Vector3(0, -6.5f, 0), ScaleMin = 0.5f, ScaleMax = 1.2f, ColorRamp = fade };
        var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = true, AlbedoColor = new Color(7, 5, 3), CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        var g = new GpuParticles3D { Amount = count, Lifetime = life, OneShot = once, Explosiveness = once ? 0.92f : 0.1f, Emitting = false, ProcessMaterial = p, DrawPass1 = Streak, MaterialOverride = m, TransformAlign = GpuParticles3D.TransformAlignEnum.ZBillboardYToVelocity, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-2, -2, -2), new Vector3(4, 4, 4)) }; parent.AddChild(g); return g;
    }
}
