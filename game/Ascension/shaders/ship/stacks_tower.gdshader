shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx, cull_back;
// Metal of the towers and walls. Lit by the haze above and by its own windows (baked into the model), so it needs no lamps; real lamps add to it.
// COLOR r = shade, g = wear on edges, b = random per part, a = light of the windows (square root). UV.x = which metal, UV.y = 1 where fine upright lines belong.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_scratch_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float sky = 1.7;
uniform float glow = 1.0;
varying vec3 wp;
varying vec3 wn;
varying vec3 lp;
varying vec3 ln;
const vec3 BASE[8] = vec3[](vec3(0.017, 0.0165, 0.0165), vec3(0.036, 0.0345, 0.034), vec3(0.055, 0.052, 0.048), vec3(0.20, 0.185, 0.165), vec3(0.34, 0.135, 0.050), vec3(0.26, 0.155, 0.060), vec3(0.32, 0.30, 0.26), vec3(0.008, 0.008, 0.008));
const vec2 KIND[8] = vec2[](vec2(0.45, 0.50), vec2(0.35, 0.44), vec2(1.0, 0.36), vec2(1.0, 0.33), vec2(1.0, 0.34), vec2(1.0, 0.34), vec2(0.0, 0.52), vec2(0.0, 0.75));

void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = mat3(MODEL_MATRIX) * NORMAL; lp = VERTEX; ln = NORMAL; }

void fragment() {
	int k = clamp(int(UV.x), 0, 7); vec3 n = normalize(wn), l = normalize(ln), v = normalize(CAMERA_POSITION_WORLD - wp);
	// a flat coordinate on whatever this is: round the tower and up it, or across a floor
	vec2 t = normalize(vec2(l.z, -l.x) + vec2(1e-4, 0.0)); float round_ = dot(lp.xz, t) + atan(lp.x, lp.z) * 5.0;
	vec2 q = (abs(l.y) > 0.7 ? lp.xz : vec2(round_, lp.y)) + vec2(COLOR.b * 7.3, COLOR.b * 3.1);
	vec4 big = texture(tex_masks, q * 0.21); vec4 fine = texture(tex_masks, q * 1.15); float drip = texture(tex_masks, vec2(q.y * 0.035, q.x * 0.62)).a;
	float d = distance(wp, CAMERA_POSITION_WORLD);
	vec3 col = BASE[k] * (0.72 + 0.56 * COLOR.b) * (0.80 + 0.40 * drip); float metal = KIND[k].x, rough = KIND[k].y + (big.r - 0.5) * 0.18 + (fine.b - 0.5) * 0.10;
	float wear = COLOR.g * smoothstep(0.24, 0.55, big.r * 0.55 + fine.r * 0.55) + smoothstep(0.72, 0.78, fine.b * 0.7 + big.b * 0.3) * 0.35 + fine.g * 0.16;
	col = mix(col, vec3(0.30, 0.262, 0.215), clamp(wear, 0.0, 1.0) * 0.85); metal = mix(metal, 1.0, wear); rough = mix(rough, 0.30, wear);
	float dirt = clamp((1.0 - COLOR.r) * 1.1 + (0.5 - big.r) * 0.3, 0.0, 1.0); col = mix(col, col * vec3(0.40, 0.34, 0.28), dirt * 0.8); rough = mix(rough, 0.85, dirt * 0.5); metal *= 1.0 - dirt * 0.4;
	if (d < 16.0) { vec2 b = (texture(tex_scratch_n, q * 1.15).xy * 2.0 - 1.0) * 0.16 * (1.0 - smoothstep(8.0, 16.0, d)); vec3 tw = normalize(cross(vec3(0.0, 1.0, 0.0), n) + vec3(1e-4, 0.0, 0.0)); n = normalize(n + tw * b.x + cross(n, tw) * b.y); }

	// fine upright lines: conduits and seams too small to model, some flat covers between them. They fade before they can shimmer
	if (UV.y > 0.5 && abs(l.y) < 0.35) {
		float amp = 0.0, tilt = 0.0, groove = 1.0; vec2 sz = vec2(4.6, 13.0);
		for (int i = 0; i < 2; i++) {
			float u = q.x * (i == 0 ? sz.x : sz.y) + float(i) * 0.37, id = floor(u), f = fract(u) - 0.5; float fade = 1.0 - smoothstep(0.18, 0.55, fwidth(u)); float kind = hz1(id * 1.7 + floor(lp.y / 4.0) * 5.0 + float(i) * 9.0);
			float a = step(i == 0 ? 0.45 : 0.62, kind) * fade; tilt += f * 2.0 * a * (i == 0 ? 0.75 : 0.6); groove *= 1.0 - (1.0 - smoothstep(0.50, 0.36, abs(f))) * a * 0.75; col *= 1.0 + (hz1(id * 3.1 + float(i)) - 0.5) * 0.5 * fade;
		}
		vec3 tw = normalize(cross(vec3(0.0, 1.0, 0.0), n) + vec3(1e-4, 0.0, 0.0)); n = normalize(n + tw * tilt); col *= groove; rough = mix(rough, 0.36, 0.4 * (1.0 - groove));
	}
	// its own light
	float ao = COLOR.r, warm = COLOR.a * COLOR.a * glow; float nv = clamp(dot(n, v), 0.0, 1.0); vec3 r = reflect(-v, n);
	float high = clamp(0.42 + wp.y / 62.0, 0.10, 1.0) * sky; vec3 up = vec3(0.30, 0.43, 0.56) * (0.12 + 0.88 * clamp(0.5 + 0.5 * n.y, 0.0, 1.0)) * high;
	vec3 f0 = mix(vec3(0.04), col, metal); vec3 fr = f0 + (max(vec3(1.0 - rough), f0) - f0) * pow(1.0 - nv, 5.0);
	vec3 amber = vec3(1.0, 0.38, 0.09);
	vec3 e = col * (1.0 - metal * 0.75) * (up + amber * warm * 16.0) + fr * stacks_mirror(r, rough) * (0.55 + 0.9 * high) * mix(ao, 1.0, 0.25) + fr * amber * warm * 7.0;
	e *= ao;
	vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); float keep = 1.0 - hz.a;
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	ALBEDO = col * keep; METALLIC = metal; ROUGHNESS = clamp(rough, 0.08, 1.0); SPECULAR = 0.5 * keep; AO = ao; AO_LIGHT_AFFECT = 0.4;
	EMISSION = e * keep + hz.rgb * hz.a;
}
