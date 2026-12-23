shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
#include "res://shaders/three.gdshaderinc"
// Vertex colour: r = baked shade in corners, g = wear (1 on bevels), b = random per part.
uniform vec3 base : source_color = vec3(0.3);
uniform float metal = 0.0;
uniform float rough = 0.5;
uniform float scratch = 0.5;
uniform float grime = 0.5;
uniform float wear = 1.0;
uniform vec3 wear_color : source_color = vec3(0.5);
uniform float wear_metal = 1.0;
uniform float wear_rough = 0.3;
uniform float scale = 1.0;
uniform float bump = 0.6;
uniform int pattern = 0;
uniform float pattern_scale = 1.0;
uniform float pattern_strength = 0.0;
uniform float vary = 0.12;
uniform float clear = 0.0;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_scratch_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_pattern_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
instance uniform float heat : hint_range(0.0, 4.0), instance_index(0) = 0.0;
instance uniform float frost : hint_range(0.0, 1.0), instance_index(1) = 0.0;
varying vec3 lp;
varying vec3 ln;

void vertex() { lp = VERTEX; ln = NORMAL; }

// Smooth noise for rime. A stored picture shows its little squares when it is stretched this far, a hand's breadth before his eyes.
// Whole numbers, because every corner has to come out the same from all eight cells that share it: with fractions the card rounds them differently, and the ice broke off along straight lines.
float rime_h(ivec3 p) { uvec3 q = uvec3(p) * uvec3(1597334673u, 3812015801u, 2798796415u); uint n = (q.x ^ q.y ^ q.z) * 1597334677u; n = (n ^ (n >> 15u)) * 2246822519u; return float(n ^ (n >> 13u)) * 2.3283064e-10; }
float rime_n(vec3 p) {
	vec3 b = floor(p), f = p - b; ivec3 i = ivec3(b); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(rime_h(i), rime_h(i + ivec3(1, 0, 0)), f.x), mix(rime_h(i + ivec3(0, 1, 0)), rime_h(i + ivec3(1, 1, 0)), f.x), f.y),
		mix(mix(rime_h(i + ivec3(0, 0, 1)), rime_h(i + ivec3(1, 0, 1)), f.x), mix(rime_h(i + ivec3(0, 1, 1)), rime_h(i + ivec3(1, 1, 1)), f.x), f.y), f.z);
}

void fragment() {
	vec3 n = normalize(ln);
	vec3 w = facing(n), c3 = counts(w);
	vec3 off = vec3(COLOR.b * 7.3, COLOR.b * 3.1, COLOR.b * 5.7);
	vec3 p = lp * scale + off;
	vec4 big = tri(tex_masks, p * 0.33, c3);
	vec4 fine = tri(tex_masks, p * 1.35, c3);
	vec3 g = tri_n(tex_scratch_n, p * 1.35, c3) * bump * (0.10 + 0.20 * scratch);

	float streak = 0.5;
	if (pattern == 1) {
		vec4 s = texture(tex_masks, vec2(dot(p, w.yzx) * 0.12, dot(p, w.zxy) * 5.0) * pattern_scale);
		streak = s.a;
		g += (s.a - 0.5) * pattern_strength * 0.22 * w.zxy;
	} else if (pattern == 2 || pattern == 3 || pattern == 5 || pattern == 6) {
		g += tri_n(tex_pattern_n, lp * pattern_scale + off, c3) * pattern_strength * (pattern == 6 ? 0.6 : 1.0);
	} else if (pattern == 4) {
		float s = lp.z * pattern_scale * 6.2831853;
		float up = smoothstep(0.8, 0.95, n.y) * (1.0 - smoothstep(0.5, 2.0, fwidth(s)));
		g.z += cos(s) * 0.55 * pattern_strength * up;
		streak = 0.5 + 0.5 * sin(s) * up;
	} else if (pattern == 7) {
		float s = UV.x * pattern_scale * 6.2831853;
		vec4 str = texture(tex_masks, vec2(UV.x * 3.0, UV.y * 0.25));
		vec3 t = normalize(cross(n, vec3(0.31, 0.77, 0.55)));
		g += t * (cos(s) * 0.45 + (str.a - 0.5) * 0.7) * pattern_strength;
		streak = 0.5 + 0.35 * sin(s) + (str.a - 0.5) * 0.6;
	}

	float edge = COLOR.g * smoothstep(0.26, 0.56, big.r * 0.55 + fine.r * 0.55);
	float chip = smoothstep(0.71, 0.76, fine.b * 0.72 + big.b * 0.28) * smoothstep(0.35, 0.75, big.r);
	float sc = smoothstep(0.35, 0.85, fine.g) * scratch;
	float wr = clamp((edge + chip * 0.55) * wear + sc * 0.34 * max(wear, 0.4), 0.0, 1.0);

	vec3 col = base * (1.0 + (COLOR.b - 0.5) * 2.0 * vary + (big.r - 0.5) * 0.16 + (fine.r - 0.5) * 0.10);
	if (pattern == 1 || pattern == 7) col *= 0.82 + 0.36 * streak;
	if (pattern == 4) col *= 0.55 + 0.6 * streak;
	col = mix(col, wear_color, wr);
	float m = mix(metal, wear_metal, wr);
	float r = mix(rough + (big.r - 0.5) * 0.18 + (fine.b - 0.5) * 0.12 + (streak - 0.5) * 0.10, wear_rough, wr);

	float dirt = clamp((1.0 - COLOR.r) * 1.15 + (0.52 - big.r) * 0.26 + (0.45 - fine.r) * 0.10, 0.0, 1.0) * grime * (1.0 - wr * 0.6);
	col = mix(col, col * vec3(0.30, 0.245, 0.19), dirt);
	r = mix(r, 0.88, dirt * 0.65);
	m *= 1.0 - dirt * 0.45;

	if (frost > 0.0) {      // one coat over the seams between the pieces, so without the offset every piece has
		vec3 q = lp * scale + 11.0; float cover = 0.5 + (rime_n(q * 8.0) * 0.46 + rime_n(q * 21.0) * 0.30 + rime_n(q * 57.0) * 0.16 + rime_n(q * 151.0) * 0.08 - 0.5) * 1.5;
		float fr = smoothstep(1.0 - frost, 1.0 - frost + 0.40, cover + COLOR.g * 0.25 + (1.0 - COLOR.r) * 0.2);
		fr = max(fr, 0.26 * smoothstep(0.05, 0.45, frost) * (0.7 + 0.6 * (cover - 0.5)));      // a thin film where the rime has not grown yet: cold metal, never a black hole
		col = mix(col, vec3(0.78, 0.84, 0.88), fr * 0.85); r = mix(r, 0.75, fr); m *= 1.0 - fr;
		g = g * (1.0 - fr * 0.88) + (vec3(fine.r, big.b, fine.b) - 0.42) * fr * 0.50;      // the ice fills the scratches and has a grain of its own
	}

	vec3 nl = normalize(n + g);
	NORMAL = normalize((VIEW_MATRIX * vec4(mat3(MODEL_MATRIX) * nl, 0.0)).xyz);
	ALBEDO = col;
	METALLIC = clamp(m, 0.0, 1.0);
	ROUGHNESS = clamp(r, 0.06, 1.0);
	SPECULAR = 0.5;
	AO = mix(1.0, COLOR.r, 0.95);
	AO_LIGHT_AFFECT = 0.45;
	if (clear > 0.0) { CLEARCOAT = clear; CLEARCOAT_ROUGHNESS = 0.12 + 0.2 * big.r; }
	EMISSION = vec3(1.0, 0.28, 0.06) * heat * (0.4 + 0.6 * COLOR.g + 0.4 * fine.r);
}
