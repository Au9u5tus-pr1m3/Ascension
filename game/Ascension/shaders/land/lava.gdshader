shader_type spatial;
render_mode world_vertex_coords, cull_back;
// Running rock: a black skin in plates that drift, pull apart and go under, and what shows between them. UV: along the river and across it, in metres; UV2.x: 1 for the river, 0 for the lake.
#include "air.gdshaderinc"
#include "ember.gdshaderinc"
uniform float tile[6]; uniform float speed = 0.55; uniform float bright = 1.0; varying vec3 pos; varying float lit; varying float run;
void vertex() { pos = VERTEX; run = UV2.x; }
float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
// plates seen from above: x how near the edge, y the plate's own number
vec2 plates(vec2 p, float jit) { vec2 i = floor(p), f = p - i; float d1 = 9.0, d2 = 9.0, id = 0.0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { vec2 o = vec2(float(a), float(b)), c = i + o; vec2 q = o + 0.5 + (vec2(hash(c), hash(c + 17.3)) - 0.5) * jit - f; float d = dot(q, q); if (d < d1) { d2 = d1; d1 = d; id = hash(c + 5.1); } else if (d < d2) d2 = d; } return vec2(sqrt(d2) - sqrt(d1), id); }
vec4 skin(vec2 q, float phase, float grow) {       // rgb slope and height, a heat
	vec4 wn = textureLod(noise4, q / 17.0, 0.0); vec2 v = q + (wn.rg - 0.5) * 3.4; vec2 a = plates(v / 3.1, 0.92), b = plates(v / 1.15 + 7.0, 0.9); float gap = mix(0.05, 0.20, grow) * (0.45 + 1.2 * wn.b), big = ease(gap, gap * 0.22, a.x), small = ease(0.10, 0.02, b.x) * ease(0.35, 0.8, a.y) * 0.62; float open_ = ease(0.86, 0.97, a.y) * ease(0.06, 0.22, a.x) * 0.75; return vec4(0.0, 0.0, ease(0.0, 0.25, a.x), max(max(big, small), open_) + 0.10 * (1.0 - a.y));
}
void fragment() {
	vec3 P = pos; float dist = length(P - CAMERA_POSITION_WORLD); vec2 u = run > 0.5 ? UV : P.xz; float mid = run > 0.5 ? clamp(1.0 - abs(UV.y) / 5.0, 0.0, 1.0) : 1.0; float v = run > 0.5 ? speed * (0.25 + 0.75 * sqrt(mid)) : 0.05;
	// two copies of the skin, each carried a while and then laid afresh, so that it shears without tearing
	float T = 26.0, t0 = land_clock / T, f0 = fract(t0), f1 = fract(t0 + 0.5); vec2 way = vec2(1.0, 0.0); vec4 s0 = skin(u - way * v * f0 * T + floor(t0) * 7.7, f0, f0), s1 = skin(u - way * v * f1 * T + floor(t0 + 0.5) * 5.3 + 31.0, f1, f1); float k = abs(f0 * 2.0 - 1.0); vec4 s = mix(s0, s1, k);
	vec4 n = texture(noise4, u / 2.1 + land_clock * 0.01), nb = texture(noise4, P.xz / 41.0); float bank = run > 0.5 ? ease(0.30, 0.0, mid) : 0.0; float heat = s.a * (0.72 + 0.5 * n.r) * mix(0.82, 1.12, nb.g) + 0.16 * bank * n.g; { // from high up: the same picture must not lie beside itself in rows, so it is turned, bent and laid at sizes that share no measure
		vec2 w = P.xz + (texture(noise4, P.xz / 2310.0).rg - 0.5) * 620.0 + (texture(noise4, P.zx / 6170.0 + 0.3).ba - 0.5) * 1500.0; vec4 g1 = texture(noise4, mat2(vec2(0.80, 0.60), vec2(-0.60, 0.80)) * w / 347.0 + land_clock * 0.0003), g2 = texture(noise4, mat2(vec2(0.45, -0.893), vec2(0.893, 0.45)) * w / 1270.0 + 0.4), g3 = texture(noise4, mat2(vec2(-0.29, 0.957), vec2(-0.957, -0.29)) * w / 103.0), g4 = texture(noise4, w / 5300.0 + 0.7); float hi = ease(1200.0, 5000.0, dist); float vein = max(ease(0.040 + 0.03 * hi, 0.006, abs(g1.r - 0.5)) * (1.0 - 0.6 * hi), max(0.9 * ease(0.034 + 0.03 * hi, 0.006, abs(g2.g - 0.5)), 0.7 * ease(0.05, 0.01, abs(g3.b - 0.5)) * (1.0 - hi))) * ease(0.30, 0.62, mix(g2.r * 0.6 + g1.b * 0.5, g4.r * 1.05, 0.35 + 0.45 * hi)); heat = mix(heat, 0.055 + 0.62 * vein + 0.10 * ease(0.5, 0.75, g1.g), ease(70.0, 340.0, dist)); } heat *= 0.94 + 0.06 * sin(land_clock * 1.3 + P.x * 0.5);
	vec3 nt = texture(tex_n, vec3(u / 2.6, 0.0)).rgb; vec3 N = normalize(vec3((nt.r * 2.0 - 1.0) * 0.7, 1.0, (nt.g * 2.0 - 1.0) * 0.7)); lit = star_on(P, dist);
	ALBEDO = vec3(0.020, 0.017, 0.018) * (0.7 + 0.8 * n.b); ROUGHNESS = mix(0.36, 0.7, n.a); SPECULAR = 0.5; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); EMISSION = molten(heat) * bright * 1.35 + vec3(0.10, 0.012, 0.001) * (1.0 - s.z) * 0.6; FOG = air_to(P, CAMERA_POSITION_WORLD);
}
void light() { float nl = max(dot(NORMAL, LIGHT), 0.0), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.03), nv = max(dot(NORMAL, VIEW), 0.03); DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * nl; SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 20.0) * (0.04 + 0.96 * pow(max(1.0 - lh, 0.0), 5.0)); }
