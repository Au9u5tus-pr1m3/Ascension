shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// The ship's metal (shaders/metal.gdshader), standing in the open air of the Stacks: the same surfaces, plus haze, the pale light from above, and the lamps baked in for when it is seen from far away.
// Vertex colour: r = baked shade in corners, g = wear (1 on bevels), b = random per part, a = lamp light falling here (square root).
#include "res://shaders/ship/stacks_haze.gdshaderinc"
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
uniform float air = 1.0;                                           // light from the haze above
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_scratch_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_pattern_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
instance uniform float far_lamps : hint_range(0.0, 2.0), instance_index(0) = 0.6;       // light of the lamps baked into the model: higher when the few real ones are off
varying vec3 lp;
varying vec3 ln;
varying vec3 wp;
void vertex() { lp = VERTEX; ln = NORMAL; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
vec4 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy) * w.x + texture(t, p.xz + 0.37) * w.y + texture(t, p.xy + 0.71) * w.z; }
vec3 tri_n(sampler2D t, vec3 p, vec3 w) {
	vec2 a = texture(t, p.zy).xy * 2.0 - 1.0; vec2 b = texture(t, p.xz + 0.37).xy * 2.0 - 1.0; vec2 c = texture(t, p.xy + 0.71).xy * 2.0 - 1.0;
	return vec3(0.0, a.y, a.x) * w.x + vec3(b.x, 0.0, b.y) * w.y + vec3(c.x, c.y, 0.0) * w.z;
}
// one direction of the tread's raised grid: slope at x, and how much is bar
vec2 bars(float x, float px) { float f = fract(x) - 0.5, s = sign(f), a = abs(f); float soft = clamp(1.0 - px * 2.2, 0.0, 1.0); return vec2(s * (smoothstep(0.30, 0.37, a) - smoothstep(0.40, 0.47, a)) * soft, mix(0.28, smoothstep(0.33, 0.40, a), soft)); }
void fragment() {
	vec3 n = normalize(ln); vec3 w = pow(abs(n), vec3(5.0)); w /= (w.x + w.y + w.z); vec3 off = vec3(COLOR.b * 7.3, COLOR.b * 3.1, COLOR.b * 5.7); vec3 p = lp * scale + off;
	vec4 big = tri(tex_masks, p * 0.33, w); vec4 fine = tri(tex_masks, p * 1.35, w); vec3 g = tri_n(tex_scratch_n, p * 1.35, w) * bump * (0.10 + 0.20 * scratch); float streak = 0.5, raised = 0.0;
	if (pattern == 1) { vec4 s = texture(tex_masks, vec2(dot(p, w.yzx) * 0.12, dot(p, w.zxy) * 5.0) * pattern_scale); streak = s.a; g += (s.a - 0.5) * pattern_strength * 0.22 * w.zxy; }
	else if (pattern == 2 || pattern == 3 || pattern == 5 || pattern == 6) g += tri_n(tex_pattern_n, lp * pattern_scale + off, w) * pattern_strength * (pattern == 6 ? 0.6 : 1.0);
	else if (pattern == 7) { float s = UV.x * pattern_scale * 6.2831853; vec4 str = texture(tex_masks, vec2(UV.x * 3.0, UV.y * 0.25)); vec3 t = normalize(cross(n, vec3(0.31, 0.77, 0.55))); g += t * (cos(s) * 0.45 + (str.a - 0.5) * 0.7) * pattern_strength; streak = 0.5 + 0.35 * sin(s) + (str.a - 0.5) * 0.6; }
	else if (pattern == 8) {  // a tread: raised bars both ways, worn bright on top
		vec2 q = (w.y > 0.5 ? lp.xz : (w.x > w.z ? lp.zy : lp.xy)) * pattern_scale; vec2 px = fwidth(q); vec2 bx = bars(q.x, px.x), by = bars(q.y, px.y); raised = max(bx.y, by.y); vec2 sl = -vec2(bx.x * (1.0 - by.y * 0.8), by.x * (1.0 - bx.y * 0.8)) * 0.9 * pattern_strength; g += w.y > 0.5 ? vec3(sl.x, 0.0, sl.y) : (w.x > w.z ? vec3(0.0, sl.y, sl.x) : vec3(sl.x, sl.y, 0.0)); streak = raised;
	}
	float edge = COLOR.g * smoothstep(0.26, 0.56, big.r * 0.55 + fine.r * 0.55); float chip = smoothstep(0.71, 0.76, fine.b * 0.72 + big.b * 0.28) * smoothstep(0.35, 0.75, big.r) * (1.0 - smoothstep(0.0007, 0.0018, length(fwidth(lp))));          // chips smaller than a dot or two on the screen would only glitter
	float sc = smoothstep(0.35, 0.85, fine.g) * scratch; float wr = clamp((edge + chip * 0.55) * wear + sc * 0.34 * max(wear, 0.4) + raised * 0.42 * smoothstep(0.25, 0.7, big.r + fine.r * 0.4 - 0.1), 0.0, 1.0);
	vec3 col = base * (1.0 + (COLOR.b - 0.5) * 2.0 * vary + (big.r - 0.5) * 0.16 + (fine.r - 0.5) * 0.10); if (pattern == 1 || pattern == 7) col *= 0.82 + 0.36 * streak; if (pattern == 8) col *= 0.45 + 0.75 * raised; col = mix(col, wear_color, wr);
	float m = mix(metal, wear_metal, wr), r = mix(rough + (big.r - 0.5) * 0.18 + (fine.b - 0.5) * 0.12 + (streak - 0.5) * 0.10, wear_rough, wr);
	float dirt = clamp((1.0 - COLOR.r) * 1.15 + (0.52 - big.r) * 0.26 + (0.45 - fine.r) * 0.10, 0.0, 1.0) * grime * (1.0 - wr * 0.6); col = mix(col, col * vec3(0.30, 0.245, 0.19), dirt); r = clamp(mix(r, 0.88, dirt * 0.65), 0.06, 1.0); m = clamp(m * (1.0 - dirt * 0.45), 0.0, 1.0);
	vec3 nw = normalize(mat3(MODEL_MATRIX) * normalize(n + g)), v = normalize(CAMERA_POSITION_WORLD - wp); float ao = COLOR.r;
	// pale light from above, and what the metal mirrors of the hall
	float high = clamp(0.42 + wp.y / 62.0, 0.10, 1.0) * air; vec3 up = vec3(0.30, 0.43, 0.56) * (0.10 + 0.90 * clamp(0.5 + 0.5 * nw.y, 0.0, 1.0)) * high; vec3 f0 = mix(vec3(0.04), col, m); vec3 fr = f0 + (max(vec3(1.0 - r), f0) - f0) * pow(1.0 - clamp(dot(nw, v), 0.0, 1.0), 5.0);
	vec3 e = col * (1.0 - m * 0.75) * up * 0.8 + fr * stacks_mirror(reflect(-v, nw), r) * 1.25 * air * mix(ao, 1.0, 0.2); float lamp = COLOR.a * COLOR.a * far_lamps; e += (col * (1.0 - m * 0.6) * 9.0 + fr * 2.5) * vec3(1.0, 0.60, 0.28) * lamp; e *= mix(1.0, ao, 0.95);
	vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); hz.a *= smoothstep(4.0, 14.0, distance(wp, CAMERA_POSITION_WORLD)); float keep = 1.0 - hz.a;
	NORMAL = normalize((VIEW_MATRIX * vec4(nw, 0.0)).xyz); ALBEDO = col * keep; METALLIC = m; ROUGHNESS = r; SPECULAR = 0.5 * keep; AO = mix(1.0, ao, 0.95); AO_LIGHT_AFFECT = 0.45; EMISSION = e * keep + hz.rgb * hz.a;
	if (clear > 0.0) { CLEARCOAT = clear * keep; CLEARCOAT_ROUGHNESS = 0.12 + 0.2 * big.r; }
}
