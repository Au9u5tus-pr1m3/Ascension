using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// One sample on the bench, grown in code from its form and its seed. It lies still until something is done to it.
/// The bench sets what is happening to it; what it does in return is the evidence.
/// </summary>
public partial class SampleBody : Node3D
{
    public Form Form { get; private set; }
    /// <summary>Slow living movement, 0 to 1.</summary>
    public float Wake;
    /// <summary>Straining towards <see cref="Target"/>, 0 to 1. Only something dangerous does this.</summary>
    public float Reach;
    public float Press, Swell, Heat, Glow, Dead, Burn, Frost;
    /// <summary>Where the tool is, in world space.</summary>
    public Vector3 Target;
    /// <summary>Height of its top above the bench when at rest.</summary>
    public float Top { get; private set; } = 0.16f;
    readonly List<ShaderMaterial> _mats = new(); readonly List<(Node3D node, Transform3D rest, float phase)> _hinges = new(), _swim = new(); Rng _r = null!; float _clock; Node3D _turn = null!; static Shader? _flesh, _glass, _motes, _shade; static StandardMaterial3D? _water, _brim; static Texture2D? _noise;
    static readonly (string skin, string deep, string glow)[] Palettes = { ("#b9a7c9", "#3d2350", "#d9a6ff"), ("#d8c3a2", "#6a3a1e", "#ffb765"), ("#93a9c4", "#1d2c4d", "#8fc3ff"), ("#c98f7e", "#5a1a1c", "#ff8a5c"), ("#d9d3cb", "#4b4252", "#ffe0b0"), ("#8c7fa8", "#201a3a", "#b79cff"), ("#c7a35e", "#4a2a12", "#ffc56a") };
    Color _skin, _deep, _glowC;

    public static SampleBody Grow(Form form, ulong look)
    {
        var b = new SampleBody { Form = form, _r = new Rng(look ^ 0x5EEDUL) }; var p = Palettes[b._r.Int(0, Palettes.Length)]; float shift = (float)b._r.Range(-0.03, 0.03);
        Color Turn(string h) { var c = new Color(h); c.ToHsv(out float hu, out float s, out float v); return Color.FromHsv(Mathf.PosMod(hu + shift, 1), s, v); }
        b._skin = Turn(p.skin); b._deep = Turn(p.deep); b._glowC = Turn(p.glow); b._turn = new Node3D(); b.AddChild(b._turn);
        switch (form) { case Form.Spore: b.Spore(); break; case Form.Film: b.Film(); break; case Form.Shell: b.Shell(); break; case Form.Seed: b.Seed(); break; case Form.Swimmer: b.Swimmer(); break; case Form.Frond: b.Frond(); break; case Form.Crystal: b.Crystal(); break; case Form.Thread: b.Thread(); break; default: b.Lantern(); break; }
        return b;
    }

    /// <summary>Turn the sample on its stage.</summary>
    public void Spin(float angle) => _turn.Rotation = new Vector3(0, angle, 0);
    /// <summary>The way it is turned now.</summary>
    public float Angle => _turn.Rotation.Y;

    public override void _Process(double delta)
    {
        float d = (float)delta; _clock += d; var local = _turn.GlobalTransform.AffineInverse() * Target;
        foreach (var m in _mats) { m.SetShaderParameter(Nm.Of("clock"), _clock); m.SetShaderParameter(Nm.Of("wake"), Wake); m.SetShaderParameter(Nm.Of("reach"), Reach); m.SetShaderParameter(Nm.Of("press"), Press); m.SetShaderParameter(Nm.Of("swell"), Swell); m.SetShaderParameter(Nm.Of("heat"), Heat); m.SetShaderParameter(Nm.Of("glow"), Glow); m.SetShaderParameter(Nm.Of("dead"), Dead); m.SetShaderParameter(Nm.Of("burn"), Burn); m.SetShaderParameter(Nm.Of("frost"), Frost); m.SetShaderParameter(Nm.Of("target"), local); }
        // shells open on a slow count when they wake, and snap when they are dangerous
        foreach (var (n, rest, side) in _hinges) { float open = Wake * (0.16f + 0.13f * Mathf.Sin(_clock * 1.5f)) + Reach * (0.62f * Mathf.Pow(Mathf.Abs(Mathf.Sin(_clock * 4.2f)), 0.35f)) + Swell * 0.25f - Press * 0.05f; n.Transform = rest * new Transform3D(new Basis(Vector3.Right, -open * side), Vector3.Zero); }
        foreach (var (n, rest, ph) in _swim)
        {
            // still ones float where they are; living ones go round; dangerous ones turn on the tool
            float a = _clock * (0.55f + ph * 0.25f) + ph * 6.3f; var ring = new Vector3(Mathf.Cos(a) * (0.040f + 0.022f * ph), 0.026f + 0.026f * ph + 0.008f * Mathf.Sin(a * 1.7f), Mathf.Sin(a) * (0.040f + 0.022f * ph)); var at = rest.Origin.Lerp(ring, Smooth(Wake)); var facing = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            var look = local - at; look.Y *= 0.4f; if (Reach > 0.01f) { var edge = look.Normalized() * (0.056f + 0.012f * Mathf.Sin(_clock * 11 + ph * 9)); edge.Y = 0.036f + 0.024f * ph; at = at.Lerp(edge, Smooth(Reach)); facing = LabRig.Turn(facing, look.Normalized(), Reach); }
            float awake = Mathf.Max(Wake, Reach); var b = Basis.LookingAt(facing.LengthSquared() > 0.01f ? facing : Vector3.Forward, Vector3.Up); var q = rest.Basis.GetRotationQuaternion().Slerp(b.GetRotationQuaternion(), Smooth(awake)); n.Transform = new Transform3D(new Basis(q).Scaled(rest.Basis.Scale), at);
        }
    }
    static float Smooth(float x) { x = Mathf.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    // ================================================================ surfaces
    static Texture2D Noise()
    {
        if (_noise != null) return _noise; var n = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.022f, FractalOctaves = 4, Seed = 7 }; var a = n.GetSeamlessImage(256, 256); n.Seed = 21; n.Frequency = 0.05f; n.NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular; n.CellularReturnType = FastNoiseLite.CellularReturnTypeEnum.Distance2Sub; n.FractalOctaves = 1; var b = n.GetSeamlessImage(256, 256);
        var o = Image.CreateEmpty(256, 256, false, Image.Format.Rgb8); for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) o.SetPixel(x, y, new Color(a.GetPixel(x, y).R, b.GetPixel(x, y).R, a.GetPixel((x * 3) & 255, (y * 3) & 255).R)); o.GenerateMipmaps(); return _noise = ImageTexture.CreateFromImage(o);
    }

    const string Moves = @"
uniform float clock; uniform float wake; uniform float reach; uniform float press; uniform float swell; uniform float heat; uniform float glow; uniform float dead; uniform float burn; uniform float frost; uniform vec3 target; uniform int mode; uniform float tall = 0.16;
varying vec3 op; varying float tip; varying float rnd; varying float lunge;
vec3 move(vec3 p, vec3 n, vec2 uv, vec2 u2, out float go) {
	float t = clock, w = u2.x, r = u2.y;
	if (mode == 0) {            // stands and sways: fronds, threads, arms
		float a = w * w; p.x += (sin(t * 1.15 + r * 6.3 + w * 3.0) + 0.5 * sin(t * 2.1 + r * 17.0)) * 0.020 * a * wake; p.z += (cos(t * 0.9 + r * 9.1 + w * 2.6) + 0.4 * sin(t * 1.7 + r * 5.0)) * 0.018 * a * wake; p.y += sin(t * 1.4 + r * 8.0) * 0.006 * a * wake;
	} else if (mode == 1) {     // a sheet that ripples
		float k = sin(length(p.xz) * 62.0 - t * 2.4 + r * 3.0) * 0.55 + sin(p.x * 48.0 + t * 1.3) * 0.45; p += n * k * 0.0085 * wake * (0.35 + 0.65 * w); p.y += wake * 0.020 * w * w * (0.6 + 0.4 * sin(t * 1.1 + atan(p.x, p.z) * 2.0));
	} else if (mode == 2) {     // breathes
		p += n * (0.5 + 0.5 * sin(t * 1.6)) * 0.007 * wake * (0.4 + 0.6 * w);
	} else if (mode == 3) {     // a bell that pumps
		float s = sin(t * 2.0 - w * 2.2), g = wake * 0.17 * s * w; p.xz *= 1.0 - g; p.y += wake * 0.010 * s;
	}
	// straining: the free ends go for the tool in jerks
	vec3 to = target - p; float far = length(to); float jerk = 0.62 + 0.38 * sin(t * 13.0 + r * 31.0) * sin(t * 5.3 + r * 7.0); go = reach * jerk * w;
	p += to / max(far, 0.02) * min(far * 0.8, 0.085) * go;
	float low = clamp(p.y / max(tall, 0.01), 0.0, 1.0); p.y *= 1.0 - press * 0.46; p.xz *= 1.0 + press * 0.20 * (1.0 - abs(low * 2.0 - 1.0) * 0.5);
	p += n * swell * (0.016 + 0.008 * sin(t * 7.0 + r * 12.0 + w * 9.0)) + p * swell * 0.16; p.y *= 1.0 - dead * 0.10 * w;
	return p;
}";

    static Shader FleshShader => _flesh ??= new Shader { Code = "shader_type spatial;\nrender_mode cull_disabled, diffuse_burley, specular_schlick_ggx;\n" + Moves + @"
uniform vec3 skin : source_color; uniform vec3 deep : source_color; uniform vec3 glow_col : source_color; uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float rough = 0.34; uniform float veins = 0.6; uniform float bands = 0.0; uniform float thin = 0.5; uniform float grain = 6.0; uniform float wet = 0.7; uniform float spots = 0.0;
void vertex() { tip = UV2.x; rnd = UV2.y; op = VERTEX; float go; VERTEX = move(VERTEX, NORMAL, UV, UV2, go); lunge = go; }
void fragment() {
	vec3 w = pow(abs(normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz)), vec3(3.0)); w /= w.x + w.y + w.z; vec3 q = op * grain;
	vec3 a = texture(noise_tex, q.zy).rgb * w.x + texture(noise_tex, q.xz + 0.3).rgb * w.y + texture(noise_tex, q.xy + 0.7).rgb * w.z; vec3 b = texture(noise_tex, UV * 2.3 + rnd * 7.0).rgb;
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0), rim = pow(1.0 - ndv, 2.6);
	float vein = smoothstep(0.16, 0.02, b.g) * veins, band = bands * (0.5 + 0.5 * sin(UV.y * 74.0 + a.r * 7.0)) * smoothstep(0.02, 0.2, UV.y), spot = spots * smoothstep(0.62, 0.70, b.r) ;
	vec3 col = mix(skin, deep, clamp(vein * 0.8 + band * 0.65 + (0.55 - a.r) * 0.75 + spot * 0.7, 0.0, 1.0)); col = mix(col, skin * 1.18, tip * 0.25);
	float grey = dot(col, vec3(0.34, 0.5, 0.16)); col = mix(col, vec3(grey) * vec3(0.78, 0.74, 0.70), dead * 0.85); col = mix(col, col * 0.16 + vec3(0.02, 0.008, 0.004), clamp(heat - 0.82, 0.0, 1.0) * 4.5);
	float beat = 0.5 + 0.5 * sin(clock * 1.7 - tip * 2.4 + rnd * 0.8);
	vec3 e = glow_col * (vein * 0.9 + 0.28 * tip + spot * 1.4 + rim * 0.35) * (glow * (0.35 + 0.65 * beat) * 2.6 + wake * 0.16 * beat) * (1.0 - dead); e += vec3(1.0, 0.33, 0.10) * lunge * (0.35 + vein * 1.6) * 0.9; e += vec3(1.0, 0.30, 0.06) * pow(clamp(heat, 0.0, 1.2), 3.0) * 0.22 * (0.4 + rim);
	float edge = burn * 1.25 - (a.r * 0.75 + b.b * 0.35); if (edge > 0.0) discard; e += vec3(1.0, 0.42, 0.10) * smoothstep(-0.13, 0.0, edge) * step(0.001, burn) * 9.0; col *= 1.0 - smoothstep(-0.3, -0.06, edge) * step(0.001, burn) * 0.9;
	float fr = smoothstep(1.0 - frost, 1.18 - frost, a.r * 0.5 + b.r * 0.5 + 0.06) * step(0.001, frost); col = mix(col, vec3(0.80, 0.86, 0.90), fr * 0.9);
	ALBEDO = col; ROUGHNESS = clamp(mix(rough + (a.b - 0.5) * 0.22, 0.85, max(dead * 0.7, fr)), 0.20, 1.0); SPECULAR = 0.36; METALLIC = 0.0; CLEARCOAT = wet * 0.55 * (1.0 - dead) * (1.0 - fr); CLEARCOAT_ROUGHNESS = 0.26; BACKLIGHT = mix(deep, skin, 0.6) * thin * (1.0 - fr); RIM = 0.35 * (1.0 - dead); RIM_TINT = 0.6; EMISSION = e;
	NORMAL_MAP = vec3(0.5 + (a.r - 0.5) * 0.5, 0.5 + (b.b - 0.5) * 0.5, 1.0); NORMAL_MAP_DEPTH = 0.55;
}" };

    /// <summary>Clear flesh and crystal: seen by its edges and by what is inside it.</summary>
    static Shader GlassShader => _glass ??= new Shader { Code = "shader_type spatial;\nrender_mode cull_disabled, specular_schlick_ggx, depth_draw_always;\n" + Moves + @"
uniform vec3 skin : source_color; uniform vec3 deep : source_color; uniform vec3 glow_col : source_color; uniform sampler2D noise_tex : filter_linear_mipmap, repeat_enable; uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform float bend = 0.05; uniform float body = 0.25; uniform float seams = 0.0; uniform float rough = 0.06; uniform float fine = 0.13; uniform float veil = 0.0; uniform float shine = 1.0;
void vertex() { tip = UV2.x; rnd = UV2.y; op = VERTEX; float go; VERTEX = move(VERTEX, NORMAL, UV, UV2, go); lunge = go; }
void fragment() {
	float ndv = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), f = pow(1.0 - ndv, 3.0); vec3 n1 = texture(noise_tex, op.xy * 7.0 + rnd).rgb, n2 = texture(noise_tex, op.zy * 5.0 - rnd + clock * 0.012 * wake).rgb;
	vec3 behind = textureLod(screen, SCREEN_UV - NORMAL.xy * bend * (0.4 + 0.6 * n1.r), (rough + dead * 0.4 + frost * 0.6) * 6.0).rgb;
	// something lives in the seams
	float seam = smoothstep(fine, fine * 0.12, n1.g) * seams * mix(1.0, smoothstep(0.44, 0.60, n2.r), veil), run = 0.5 + 0.5 * sin(clock * 1.3 + op.y * 34.0 + n2.r * 9.0), wild = step(0.55, fract(n2.b * 3.0 + clock * 2.3));
	vec3 e = glow_col * seam * ((0.05 + wake * (0.25 + 1.1 * run) + glow * (0.5 + 2.2 * run)) * (1.0 - dead)) + vec3(1.0, 0.30, 0.08) * seam * wild * reach * 5.0 + vec3(1.0, 0.30, 0.06) * pow(heat, 3.0) * 0.25;
	// two soft windows of light to catch on its faces: the warm lamp above and the cold one beside it
	vec3 rw = (INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL * sign(dot(NORMAL, VIEW) + 0.0001)), 0.0)).xyz; float up = smoothstep(0.35, 0.95, rw.y), side = smoothstep(0.55, 0.95, abs(rw.x)); vec3 sheen = (vec3(1.0, 0.90, 0.76) * up * (0.10 + 0.9 * f) + vec3(0.62, 0.74, 0.90) * side * (0.03 + 0.35 * f)) * shine * (1.0 - dead * 0.7) * 0.55;
	e += sheen + glow_col * glow * f * 0.7 * (1.0 - dead) + vec3(1.0, 0.33, 0.10) * lunge * f * 0.8;
	float edge = burn * 1.25 - (n1.r * 0.7 + n2.r * 0.4); if (edge > 0.0) discard; e += vec3(1.0, 0.42, 0.10) * smoothstep(-0.12, 0.0, edge) * step(0.001, burn) * 9.0;
	vec3 tint = mix(vec3(1.0), skin, 0.55 + 0.35 * f); float milk = clamp(body * (0.5 + 0.8 * n2.r) + dead * 0.45 + frost * 0.8 * n1.r, 0.0, 0.95);
	ALBEDO = mix(vec3(0.0), mix(skin, vec3(0.75, 0.8, 0.84), max(frost, dead * 0.5)), milk) * 0.8; EMISSION = behind * tint * (1.0 - milk) * (1.0 - f * 0.55) + e + deep * f * 0.10; ROUGHNESS = clamp(rough + dead * 0.4 + frost * 0.5, 0.14, 1.0); SPECULAR = 0.42; METALLIC = 0.0;
}" };

    /// <summary>Clear things still throw half a shadow. An unseen copy casts it, moving as the seen one moves.</summary>
    static Shader ShadeShader => _shade ??= new Shader { Code = "shader_type spatial;\nrender_mode cull_disabled, unshaded;\n" + Moves + @"
void vertex() { float go; VERTEX = move(VERTEX, NORMAL, UV, UV2, go); op = VERTEX; tip = go; rnd = 0.0; lunge = go; }
void fragment() { if (fract((floor(FRAGCOORD.x) + floor(FRAGCOORD.y)) * 0.5) < 0.25 || burn > 0.75) discard; ALBEDO = vec3(0.0); }" };

    static Shader MoteShader => _motes ??= new Shader { Code = "shader_type spatial;\nrender_mode diffuse_burley, specular_schlick_ggx;\n" + Moves + @"
uniform vec3 skin : source_color; uniform vec3 deep : source_color; uniform vec3 glow_col : source_color; varying float r1;
void vertex() {
	vec4 c = INSTANCE_CUSTOM; r1 = c.x; float t = clock * (0.35 + 0.5 * c.y); vec3 base = MODEL_MATRIX[3].xyz; vec3 at = vec3(0.0);
	float a = c.x * 6.283 + t * wake * 1.1, rad = mix(0.012, 0.074, sqrt(c.y)), h = 0.035 + c.z * 0.115; float lift = max(wake, max(reach, swell)) ; rad *= 1.0 + 0.22 * wake * sin(clock * 0.9 + c.z * 5.0); vec3 up = vec3(cos(a) * rad, h + 0.012 * wake * sin(t * 3.0 + c.x * 20.0), sin(a) * rad);
	vec3 rest = vec3(cos(c.x * 6.283) * rad * 1.05, 0.006 + 0.030 * (1.0 - sqrt(c.y)) * c.z, sin(c.x * 6.283) * rad * 1.05); at = mix(rest, up, clamp(lift * 1.6 - c.z * 0.6, 0.0, 1.0));
	vec3 to = target - at; float stream = reach * smoothstep(0.0, 0.8, fract(c.w + clock * (0.35 + 0.3 * c.x))); at += to * stream * 0.86 + vec3(sin(clock * 9.0 + c.x * 40.0), cos(clock * 8.0 + c.y * 40.0), sin(clock * 7.0 + c.z * 40.0)) * 0.006 * reach; at.xz *= 1.0 + press * 0.7 + swell * 0.8; at.y *= 1.0 - press * 0.6;
	VERTEX = VERTEX * (0.7 + 0.9 * c.w) * (1.0 - smoothstep(0.55, 1.0, burn + c.x * 0.3)) + at; lunge = reach * stream;
}
void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); vec3 col = mix(deep, skin, 0.35 + 0.65 * r1); float g = dot(col, vec3(0.3, 0.5, 0.2)); col = mix(col, vec3(g) * 0.8, dead * 0.9); ALBEDO = mix(col, vec3(0.8, 0.86, 0.9), frost * 0.8); ROUGHNESS = 0.6; BACKLIGHT = skin * 0.6; RIM = 0.4;
	EMISSION = glow_col * (glow * (0.4 + 1.6 * (0.5 + 0.5 * sin(clock * 1.7 + r1 * 1.4))) + wake * 0.12) * (1.0 - dead) + vec3(1.0, 0.33, 0.1) * lunge * 1.4 + vec3(1.0, 0.4, 0.1) * burn * 6.0;
}" };

    /// <summary>Darker skin, for a place where the lamps are strong.</summary>
    public void Shade(float k) { foreach (var m in _mats) foreach (var n in new[] { "skin", "deep" }) if (m.GetShaderParameter(n) is { VariantType: Variant.Type.Color } v) { var c = v.AsColor(); m.SetShaderParameter(n, new Color(c.R * k, c.G * k, c.B * k, c.A)); } }

    ShaderMaterial Skin(Shader s, int mode, params (string k, Variant v)[] more)
    {
        var m = new ShaderMaterial { Shader = s }; m.SetShaderParameter(Nm.Of("mode"), mode); m.SetShaderParameter(Nm.Of("skin"), _skin); m.SetShaderParameter(Nm.Of("deep"), _deep); m.SetShaderParameter(Nm.Of("glow_col"), _glowC); m.SetShaderParameter(Nm.Of("noise_tex"), Noise()); foreach (var (k, v) in more) m.SetShaderParameter(k, v); _mats.Add(m); return m;
    }
    MeshInstance3D Put(Mesh mesh, Material m, Node3D? on = null, Transform3D? at = null) { var i = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Transform = at ?? Transform3D.Identity, ExtraCullMargin = 0.3f }; (on ?? _turn).AddChild(i); return i; }
    void Clear(Mesh mesh, ShaderMaterial skin, ShaderMaterial shade, Node3D? on = null) { Put(mesh, skin, on).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; Put(mesh, shade, on).CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; }
    static StandardMaterial3D Wet(float alpha, float rim) => new() { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.60f, 0.71f, 0.74f, alpha), Roughness = 0.16f, MetallicSpecular = 0.5f, RimEnabled = rim > 0, Rim = rim, RimTint = 0.1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = 1 };
    float R(double a, double b) => (float)_r.Range(a, b);

    // ================================================================ building
    static List<Vector3> Curve(int n, Func<float, Vector3> f) { var l = new List<Vector3>(n); for (int i = 0; i < n; i++) l.Add(f(i / (float)(n - 1))); return l; }

    // ================================================================ the nine forms
    void Spore()
    {
        Top = 0.13f; var w = new Weave(); int caps = _r.Int(3, 6);
        for (int c = 0; c < caps; c++) { float a = c * 2.4f + R(0, 1), d = c == 0 ? 0 : R(0.026, 0.05), h = c == 0 ? 0.078f : R(0.026, 0.056), rr = h * R(0.42, 0.56); var o = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); var lean = new Vector3(R(-0.012, 0.012), 0, R(-0.012, 0.012)); w.Tube(Curve(9, k => o + lean * k * k + Vector3.Up * h * k), k => rr * (0.20f - 0.07f * k), 10, 0, 0.3f, R(0, 1)); int first = w.Count; const int rows = 15, sides = 30; float rn = R(0, 1); for (int i = 0; i < rows; i++) { float k = i / (float)(rows - 1), th = k * 2.05f; for (int s = 0; s <= sides; s++) { float q = s * Mathf.Tau / sides, rad = rr * Mathf.Sin(th) * (1 + 0.05f * Mathf.Cos(q * 9) * k); w.Add(o + lean + new Vector3(Mathf.Cos(q) * rad, h + rr * 0.62f * Mathf.Cos(th) + rr * 0.16f, Mathf.Sin(q) * rad), new Vector2(s / (float)sides, k), 0.35f + 0.3f * k, rn); } } w.Grid(first, sides + 1, rows); }
        Put(w.Mesh(), Skin(FleshShader, 2, ("spots", 1.0f), ("veins", 0.25f), ("grain", 9f), ("rough", 0.55f), ("wet", 0.15f), ("thin", 0.7f), ("tall", Top)));
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = new SphereMesh { Radius = 0.0019f, Height = 0.0038f, RadialSegments = 7, Rings = 4 }, InstanceCount = 520 }; for (int i = 0; i < 520; i++) { mm.SetInstanceTransform(i, Transform3D.Identity); mm.SetInstanceCustomData(i, new Color(R(0, 1), R(0, 1), R(0, 1), R(0, 1))); }
        _turn.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Skin(MoteShader, 0), CustomAabb = new Aabb(new Vector3(-0.4f, -0.1f, -0.4f), new Vector3(0.8f, 0.7f, 0.8f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    void Film()
    {
        Top = 0.075f; var w = new Weave(); const int rings = 44, sides = 120; float p1 = R(0, 6), p2 = R(0, 6), p3 = R(0, 6); int first = w.Count;
        for (int i = 0; i < rings; i++) { float k = i / (float)(rings - 1); for (int s = 0; s <= sides; s++) { float a = s * Mathf.Tau / sides, edge = 0.098f * (1 + 0.16f * Mathf.Sin(a * 2 + p1) + 0.10f * Mathf.Sin(a * 3 + p2) + 0.045f * Mathf.Sin(a * 7 + p3)), r = edge * k; float fold = Mathf.Sin(a * 5 + p2 + k * 2.4f) * 0.017f * k * k + Mathf.Sin(a * 11 + p1 - k * 5) * 0.0065f * k * k * k; float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r, y = 0.020f + 0.034f * Mathf.Exp(-k * k * 3.2f) + fold + 0.007f * Mathf.Sin(x * 60 + p3) * (1 - k); w.Add(new Vector3(x, Mathf.Max(0.003f, y), z), new Vector2(a / Mathf.Tau * 3, k), k, 0.37f); } }
        w.Grid(first, sides + 1, rings); Put(w.Mesh(), Skin(FleshShader, 1, ("veins", 1.0f), ("thin", 1.1f), ("grain", 7f), ("rough", 0.20f), ("wet", 1.0f), ("tall", Top)));
        var d = new Weave(); for (int i = 0; i < 9; i++) { float a = R(0, 6.28), r = R(0.012, 0.07), s = R(0.003, 0.0075); var o = new Vector3(Mathf.Cos(a) * r, 0.030f - r * 0.1f, Mathf.Sin(a) * r); int f2 = d.Count; for (int y = 0; y < 8; y++) for (int x = 0; x <= 14; x++) { float th = y / 7f * 1.9f, q = x * Mathf.Tau / 14; d.Add(o + new Vector3(Mathf.Sin(th) * Mathf.Cos(q) * s, Mathf.Cos(th) * s * 0.7f, Mathf.Sin(th) * Mathf.Sin(q) * s), new Vector2(q, th), 0.1f, 0.5f); } d.Grid(f2, 15, 8); } Put(d.Mesh(), Skin(GlassShader, 1, ("body", 0.05f), ("bend", 0.04f)));
    }

    void Shell()
    {
        Top = 0.105f; float size = R(0.088, 0.102); int ribs = _r.Int(9, 15); var m = Skin(FleshShader, 9, ("bands", 0.9f), ("veins", 0.12f), ("thin", 0.08f), ("grain", 10f), ("rough", 0.26f), ("wet", 0.55f), ("tall", Top)); var pearl = Skin(FleshShader, 9, ("bands", 0.15f), ("veins", 0.1f), ("thin", 0.2f), ("rough", 0.12f), ("wet", 1f), ("tall", Top)); pearl.SetShaderParameter(Nm.Of("skin"), new Color("#e9dfd2")); pearl.SetShaderParameter(Nm.Of("deep"), _skin);
        ArrayMesh Valve(float inset) { var w = new Weave(); const int cols = 97, rows = 34; for (int y = 0; y < rows; y++) { float k = y / (float)(rows - 1); for (int x = 0; x < cols; x++) { float u = x / (float)(cols - 1) * 2 - 1, a = u * 1.22f, len = size * (0.10f + 0.95f * k) * (1 - 0.10f * u * u), rib = Mathf.Cos(a / 1.22f * Mathf.Pi * ribs) * 0.0034f * Mathf.Pow(k, 0.8f) * (inset > 0 ? 0.5f : 1); float dome = Mathf.Sin(Mathf.Clamp(k * 1.04f, 0, 1) * Mathf.Pi * 0.98f) * 0.30f * size * Mathf.Pow(Mathf.Max(0, 1 - u * u), 0.55f) + 0.0012f; w.Add(new Vector3(Mathf.Sin(a) * len, dome + rib - inset * dome * 0.16f + 0.0007f * Mathf.Sin(k * 60), -Mathf.Cos(a) * len + size * 0.12f), new Vector2(u * 0.5f + 0.5f, k), k * 0.2f, 0.4f); } } w.Grid(0, cols, rows); return w.Mesh(); }
        var outer = Valve(0); var inner = Valve(1); var stand = new Node3D { Transform = new Transform3D(new Basis(Vector3.Right, 0.42f), new Vector3(0, 0.020f, 0.030f)) }; _turn.AddChild(stand);
        foreach (int side in new[] { 1, -1 }) { var hinge = new Node3D(); stand.AddChild(hinge); var rest = new Transform3D(side > 0 ? Basis.Identity : new Basis(Vector3.Back, Mathf.Pi), Vector3.Zero); hinge.Transform = rest; _hinges.Add((hinge, rest, 1)); Put(outer, m, hinge); Put(inner, pearl, hinge, new Transform3D(Basis.Identity, new Vector3(0, -0.0008f, 0))); }
        var body = new Weave(); body.Turned(k => (size * 0.42f * Mathf.Sin(k * Mathf.Pi) + 0.0004f, (k - 0.5f) * size * 0.30f), 18, 30, k => k, 0.6f, (a, k) => 0.14f * Mathf.Sin(a * 6) * Mathf.Sin(k * Mathf.Pi)); Put(body.Mesh(), Skin(FleshShader, 2, ("veins", 0.8f), ("thin", 1f), ("wet", 1f), ("rough", 0.15f)), stand, new Transform3D(Basis.Identity, new Vector3(0, 0, -size * 0.42f)));
    }

    void Seed()
    {
        Top = 0.085f; var m = Skin(FleshShader, 2, ("bands", 0.55f), ("veins", 0.5f), ("grain", 14f), ("rough", 0.42f), ("wet", 0.35f), ("thin", 0.12f), ("tall", Top)); int n = _r.Int(3, 6);
        for (int i = 0; i < n; i++)
        {
            float s = i == 0 ? 1 : R(0.34, 0.6), a = i * 2.1f + R(0, 0.8), d = i == 0 ? 0 : R(0.056, 0.082); var w = new Weave(); float ph = R(0, 6), pinch = R(1.25, 1.7);
            w.Turned(k => { float y = k * 2 - 1; return (0.030f * s * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(y), pinch)), 0.62f) + 0.0002f, y * 0.052f * s); }, 46, 56, k => k * 0.25f, R(0, 1), (q, k) => 0.055f * Mathf.Sin(q * 7 + k * 5 + ph) * Mathf.Sin(k * Mathf.Pi) + 0.022f * Mathf.Sin(q * 19 + ph) - 0.16f * Mathf.Exp(-Mathf.Pow(Mathf.Wrap(q - 1.2f, -Mathf.Pi, Mathf.Pi) * 7, 2)) * Mathf.Sin(k * Mathf.Pi));
            var b = new Basis(Vector3.Up, R(0, 6)) * new Basis(Vector3.Right, i == 0 ? 1.18f : R(1.3, 1.62)); Put(w.Mesh(), m, null, new Transform3D(b, new Vector3(Mathf.Cos(a) * d, 0.029f * s + (i == 0 ? 0.008f : 0), Mathf.Sin(a) * d)));
            if (i < 2) { var h = new Weave(); for (int q = 0; q < 7; q++) { float an = q * 0.9f, ln = R(0.02, 0.036) * s; var dir = new Vector3(Mathf.Cos(an) * 0.6f, 1, Mathf.Sin(an) * 0.6f).Normalized(); h.Tube(Curve(7, k => new Vector3(0, 0.050f * s, 0) + dir * ln * k + new Vector3(0, -0.012f * k * k * s, 0)), k => 0.0011f * s * (1 - 0.85f * k), 5, 0.3f, 1, R(0, 1)); } Put(h.Mesh(), Skin(FleshShader, 0, ("thin", 0.8f), ("rough", 0.6f), ("wet", 0f)), null, new Transform3D(b, new Vector3(Mathf.Cos(a) * d, 0.029f * s + (i == 0 ? 0.008f : 0), Mathf.Sin(a) * d))); }
        }
    }

    void Swimmer()
    {
        Top = 0.10f; int n = _r.Int(4, 8); var body = new Weave(); body.Tube(Curve(26, k => new Vector3(0, 0, -0.030f + 0.060f * k)), k => 0.0085f * Mathf.Pow(Mathf.Sin(Mathf.Clamp(k * 0.93f + 0.05f, 0, 1) * Mathf.Pi), 0.7f), 18, 0, 1, 0.5f, 1.45f);
        foreach (int side in new[] { -1, 1 }) { int f = body.Count; for (int y = 0; y < 9; y++) for (int x = 0; x < 9; x++) { float u = x / 8f, v = y / 8f; body.Add(new Vector3(0.0007f * Mathf.Sin(u * 14), side * (0.006f + v * 0.017f * Mathf.Sin(u * 2.7f + 0.2f)), 0.010f + u * 0.036f + v * 0.010f), new Vector2(u, v), u, 0.5f); } body.Grid(f, 9, 9); } var mesh = body.Mesh();
        var gut = new Weave(); gut.Tube(Curve(12, k => new Vector3(0, 0.001f, -0.020f + 0.028f * k)), k => 0.0032f * Mathf.Sin(Mathf.Clamp(k, 0.04f, 0.96f) * Mathf.Pi), 9, 0, 0.6f, 0.5f); var gm = gut.Mesh(); var clear = Skin(GlassShader, 4, ("body", 0.26f), ("bend", 0.03f), ("seams", 0.6f)); var cast = Skin(ShadeShader, 4); var dark = Skin(FleshShader, 2, ("veins", 0.8f), ("wet", 1f), ("thin", 0.6f));
        for (int i = 0; i < n; i++) { var b = new Node3D(); _turn.AddChild(b); float s = R(0.50, 0.82), a = i * Mathf.Tau / n + R(0, 0.7), r = R(0.012, 0.034); var rest = new Transform3D((new Basis(Vector3.Up, R(0, 6)) * new Basis(Vector3.Back, 1.25f)).Scaled(Vector3.One * s), new Vector3(Mathf.Cos(a) * r, 0.020f + 0.0045f * i, Mathf.Sin(a) * r)); b.Transform = rest; _swim.Add((b, rest, R(0, 1))); Clear(mesh, clear, cast, b); Put(gm, dark, b); }
        // the bowl they came in
        var bowl = new Weave(); bowl.Turned(k => { float t = k * 1.9f; return (0.100f * Mathf.Pow(Mathf.Sin(Mathf.Min(t, 1.571f)), 0.8f) + 0.0005f + (t > 1.571f ? (t - 1.571f) * 0.006f : 0), 0.004f + 0.074f * (1 - Mathf.Cos(Mathf.Min(t, 1.571f))) + Mathf.Max(0, t - 1.571f) * 0.055f); }, 30, 72, k => 0, 0.2f); Put(bowl.Mesh(), Mats.Get("glass")).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var brim = new Weave(); brim.Turned(k => (0.0972f * k + 0.0002f, 0.0745f + 0.0016f * Mathf.Pow(k, 14)), 26, 72, k => k, 0.3f, (_, k) => 0); Put(brim.Mesh(), _brim ??= Wet(0.20f, 0.9f)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        var water = new Weave(); water.Turned(k => { float t = k * 1.53f; return (0.0975f * Mathf.Pow(Mathf.Sin(t), 0.8f) + 0.0002f, 0.0055f + 0.0718f * (1 - Mathf.Cos(t))); }, 24, 60, k => k, 0.3f); Put(water.Mesh(), _water ??= Wet(0.10f, 0.3f)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    void Frond()
    {
        Top = 0.20f; int stems = _r.Int(2, 4); var w = new Weave();
        for (int s = 0; s < stems; s++)
        {
            float h = s == 0 ? 0.185f : R(0.09, 0.15), yaw = s * 2.3f + R(0, 0.8), lean = R(0.02, 0.06), rn = R(0, 1); var side = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)); var foot = side * (s == 0 ? 0 : 0.018f);
            // a stalk that curls over at the top like a question
            Vector3 P(float k) { float curl = Mathf.Max(0, k - 0.62f) / 0.38f; var p = foot + Vector3.Up * h * Mathf.Min(k, 0.62f) / 0.62f * 0.80f + side * lean * k * k; float a = curl * 5.2f, r = h * 0.115f * (1 - 0.62f * curl); return p + side * (r * Mathf.Sin(a) + h * 0.02f * curl) + Vector3.Up * r * (1 - Mathf.Cos(a)) * 1.05f; }
            w.Tube(Curve(54, P), k => 0.0044f * (1 - 0.68f * k), 11, 0, 1, rn); int leaves = 15; for (int i = 0; i < leaves; i++) { float k = 0.16f + 0.60f * i / leaves; var root = P(k); foreach (int g in new[] { -1, 1 }) { float ln = h * (0.34f - 0.20f * Mathf.Abs(k - 0.38f) * 2) * R(0.88, 1.08); var outw = (side.Cross(Vector3.Up) * g + side * 0.28f + Vector3.Up * 0.34f).Normalized(); int f = w.Count; const int L = 12, C = 5; for (int y = 0; y < L; y++) { float v = y / (float)(L - 1), wide = ln * 0.145f * Mathf.Pow(Mathf.Sin(Mathf.Clamp(v * 0.94f + 0.05f, 0, 1) * Mathf.Pi), 0.75f); var c = root + outw * ln * v + Vector3.Down * ln * 0.34f * v * v; for (int x = 0; x < C; x++) { float u = x / (float)(C - 1) * 2 - 1; w.Add(c + side * u * wide + Vector3.Up * (u * u * wide * 0.5f), new Vector2(u * 0.5f + 0.5f, v), Mathf.Clamp(k * 0.55f + v * 0.5f, 0, 1), rn + i * 0.03f); } } w.Grid(f, C, L); } }
        }
        Put(w.Mesh(), Skin(FleshShader, 0, ("veins", 0.55f), ("thin", 1.2f), ("grain", 8f), ("rough", 0.36f), ("wet", 0.5f), ("tall", Top)));
        var root2 = new Weave(); root2.Turned(k => (0.034f * Mathf.Pow(1 - k, 0.45f) + 0.0003f, 0.016f * k), 14, 40, k => 0, 0.8f, (a, k) => 0.20f * Mathf.Sin(a * 5 + 1) + 0.09f * Mathf.Sin(a * 13)); Put(root2.Mesh(), Skin(FleshShader, 2, ("grain", 16f), ("rough", 0.8f), ("wet", 0f), ("veins", 0.2f)));
    }

    void Crystal()
    {
        Top = 0.17f; var w = new Weave(); int n = _r.Int(7, 12);
        for (int c = 0; c < n; c++)
        {
            float a = c * 2.4f + R(0, 0.6), d = c == 0 ? 0 : 0.016f + 0.0052f * c, h = c == 0 ? 0.158f : R(0.045, 0.125) * (1 - 0.02f * c), r = h * R(0.12, 0.17) + 0.004f; var axis = new Vector3(Mathf.Cos(a) * d * 9.5f, 1, Mathf.Sin(a) * d * 9.5f).Normalized(); var o = new Vector3(Mathf.Cos(a) * d, -0.004f, Mathf.Sin(a) * d); var x = axis.Cross(Vector3.Right).Normalized(); var z = axis.Cross(x); float tw = R(0, 1), rn = R(0, 1), cut = R(0.72, 0.84), skew = R(-0.35, 0.35);
            Vector3 Q(int s, float k, float rr) { float q = s * Mathf.Tau / 6 + tw; return o + axis * h * (k + (k > 0.6f && k < 0.99f ? 0.06f * Mathf.Cos(q + skew * 6) : 0)) + (x * Mathf.Cos(q) + z * Mathf.Sin(q)) * r * rr; }
            // flat faces, each with its own corners, so the edges stay sharp
            for (int s = 0; s < 6; s++) { int f = w.Count; w.Add(Q(s, 0, 1.08f), new Vector2(s / 6f, 0), 0, rn); w.Add(Q(s + 1, 0, 1.08f), new Vector2((s + 1) / 6f, 0), 0, rn); w.Add(Q(s, cut, 1), new Vector2(s / 6f, cut), 0.5f, rn); w.Add(Q(s + 1, cut, 1), new Vector2((s + 1) / 6f, cut), 0.5f, rn); w.Tri(f, f + 1, f + 2); w.Tri(f + 1, f + 3, f + 2); var tip = o + axis * h + x * r * skew * 0.4f; f = w.Count; w.Add(Q(s, cut, 1), new Vector2(s / 6f, cut), 0.5f, rn); w.Add(Q(s + 1, cut, 1), new Vector2((s + 1) / 6f, cut), 0.5f, rn); w.Add(tip, new Vector2(s / 6f, 1), 1, rn); w.Tri(f, f + 1, f + 2); }
        }
        Clear(Faceted(w), Skin(GlassShader, 5, ("body", 0.12f), ("bend", 0.085f), ("seams", 1.3f), ("fine", 0.055f), ("veil", 0.9f), ("shine", 1.5f), ("rough", 0.05f), ("tall", Top)), Skin(ShadeShader, 5, ("tall", Top)));
        var bed = new Weave(); bed.Turned(k => (0.074f * Mathf.Pow(1 - k, 0.5f) + 0.0003f, 0.022f * k), 18, 60, k => 0, 0.3f, (a, k) => 0.16f * Mathf.Sin(a * 3 + 2) + 0.10f * Mathf.Sin(a * 8) + 0.05f * Mathf.Sin(a * 21 + k * 9)); var rock = Skin(FleshShader, 9, ("grain", 13f), ("rough", 0.7f), ("wet", 0.1f), ("veins", 0.35f), ("thin", 0f)); rock.SetShaderParameter(Nm.Of("skin"), new Color("#4b4540")); rock.SetShaderParameter(Nm.Of("deep"), new Color("#1b1715")); Put(bed.Mesh(), rock);
    }
    /// <summary>Crystal keeps one normal per face.</summary>
    static ArrayMesh Faceted(Weave w) { var st = new SurfaceTool(); st.CreateFrom(w.Mesh(), 0); st.Deindex(); st.GenerateNormals(); st.GenerateTangents(); return st.Commit(); }

    void Thread()
    {
        Top = 0.10f; var w = new Weave(); int n = _r.Int(5, 8);
        for (int i = 0; i < n; i++) { float p1 = R(0, 6.28), p2 = R(0, 6.28), p3 = R(0, 6.28), r = R(0.038, 0.072), rn = R(0, 1), turns = R(1.4, 2.6), hgt = R(0.02, 0.05), thick = R(0.0022, 0.0042); int k2 = _r.Int(2, 4); w.Tube(Curve(130, k => { float a = k * turns * Mathf.Tau + p1, q = r * (0.45f + 0.55f * Mathf.Cos(a * 0.37f + p2)); return new Vector3(Mathf.Cos(a) * q, 0.006f + hgt * (0.5f + 0.5f * Mathf.Sin(a * k2 * 0.5f + p3)) + 0.045f * Mathf.Pow(k, 6), Mathf.Sin(a) * q); }), k => thick * Mathf.Pow(Mathf.Sin(Mathf.Clamp(k, 0.012f, 0.988f) * Mathf.Pi), 0.35f) * (1 + 0.10f * Mathf.Sin(k * 260)), 9, 0.15f, 1, rn); }
        Put(w.Mesh(), Skin(FleshShader, 0, ("bands", 0.6f), ("veins", 0.2f), ("thin", 0.8f), ("grain", 11f), ("rough", 0.28f), ("wet", 0.8f), ("tall", Top)));
    }

    void Lantern()
    {
        Top = 0.20f; const float hang = 0.105f; float r = R(0.050, 0.060); int lobes = _r.Int(6, 11); var w = new Weave();
        w.Turned(k => { float th = (1 - k) * 1.86f; return (r * Mathf.Sin(th) * (th > 1.5f ? 1 + (th - 1.5f) * 0.10f : 1) + 0.0003f, hang + r * 1.18f * Mathf.Cos(th)); }, 40, 96, k => 1 - k, 0.4f, (a, k) => 0.045f * Mathf.Cos(a * lobes) * (1 - k) + 0.02f * Mathf.Cos(a * lobes * 2) * Mathf.Pow(1 - k, 4)); Clear(w.Mesh(), Skin(GlassShader, 3, ("body", 0.24f), ("bend", 0.045f), ("seams", 0.5f), ("rough", 0.10f), ("tall", Top)), Skin(ShadeShader, 3, ("tall", Top)));
        var core = new Weave(); core.Turned(k => (r * 0.36f * Mathf.Sin(k * Mathf.Pi) * (1.1f - 0.4f * k) + 0.0003f, hang + (k - 0.25f) * r * 1.0f), 24, 36, k => k * 0.5f, 0.7f, (a, k) => 0.16f * Mathf.Sin(a * 4 + k * 6)); Put(core.Mesh(), Skin(FleshShader, 2, ("veins", 1f), ("thin", 1.4f), ("rough", 0.2f), ("wet", 1f)));
        var arms = new Weave(); int n = lobes + 4; for (int i = 0; i < n; i++) { float a = i * Mathf.Tau / n + R(-0.1, 0.1), rr = i % 3 == 0 ? r * 0.3f : r * 0.88f, ln = R(0.075, 0.118), p = R(0, 6); var o = new Vector3(Mathf.Cos(a) * rr, hang - r * 0.30f, Mathf.Sin(a) * rr); var outw = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); arms.Tube(Curve(34, k => o + Vector3.Down * ln * k * 0.84f + outw * (0.014f * Mathf.Sin(k * 5 + p) + 0.018f * k * k)), k => (i % 3 == 0 ? 0.0036f : 0.0019f) * (1 - 0.75f * k) * (1 + 0.22f * Mathf.Sin(k * 60)), 7, 0.05f, 1, R(0, 1), i % 3 == 0 ? 0.35f : 1); } Put(arms.Mesh(), Skin(FleshShader, 0, ("veins", 0.3f), ("thin", 1.3f), ("rough", 0.25f), ("wet", 1f), ("tall", Top)));
    }
}
