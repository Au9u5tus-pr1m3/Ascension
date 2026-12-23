shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// A frond that unrolls. At rest it is a straight stem one unit long; UV.y is where on the stem a point belongs, UV.x how far out along its leaflet.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform float clock = 0.0;             // set by the game. A shader that reads the engine's own clock makes every shadow map redraw every frame.
uniform vec3 deep : source_color = vec3(0.018, 0.060, 0.010);
uniform vec3 light : source_color = vec3(0.215, 0.40, 0.050);
uniform vec3 bead_col : source_color = vec3(1.0, 0.82, 0.30);
instance uniform float grow = 0.0;
instance uniform float phase = 0.0;
instance uniform float bend = 0.5;        // how far it arches over once it is open
instance uniform float lean = 0.15;       // how far it leaves the crown sideways
instance uniform float span = 0.5;
instance uniform float turn = 0.0;
varying float open_v; varying float along; varying float out_v; varying float rnd; varying float vein;
void vertex() {
	float s = UV.y; vec3 o = VERTEX - vec3(0.0, s, 0.0); float g = clamp(grow, 0.0, 1.0); float t = clock;
	float u = mix(-0.10, 1.12, smoothstep(0.03, 1.0, g)); float th = 0.0; vec2 p = vec2(0.0); const int N = 30; float ds = s / float(N); float up = smoothstep(0.0, 0.8, g);
	for (int i = 0; i <= N; i++) {      // the tip is wound inwards like a watch spring and lets go from below
		float q = (float(i) + (i < N ? 0.5 : 0.0)) * ds; if (i == N) q = s;
		float c = max(q - u, 0.0); th = lean * up * smoothstep(0.0, 0.25, q + 0.08) + bend * pow(q, 1.35) * 1.45 * up - 6.5 * c - 30.0 * c * c + (sin(t * 0.83 + phase + q * 2.2) * 0.055 + sin(t * 1.9 + phase * 2.3 + q * 5.0) * 0.018) * q * g;
		if (i < N) p += vec2(cos(th), sin(th)) * ds;
	}
	// still wound up: a thick juicy stem in a ruff of folded leaflets
	float f = smoothstep(u + 0.04, u - 0.20, s); vec3 shut = vec3(o.x * 0.20, abs(o.x) * 0.50 + o.y * 0.6, o.z * 0.5 - abs(o.x) * 0.16); float leaf = step(0.0001, UV.x) + step(0.5, COLOR.g);
	o = mix(shut, o, f) * mix(vec3(mix(2.6, 1.0, f), 1.0, mix(2.6, 1.0, f)), vec3(mix(0.55, 1.0, f)), clamp(leaf, 0.0, 1.0)); o.z += (sin(t * 1.7 + s * 13.0 + phase) * 0.010 * UV.x + abs(o.x) * UV.x * 0.22) * f;
	float L = span * mix(0.26, 1.0, smoothstep(0.0, 0.75, g)) * smoothstep(0.0, 0.06, g); vec3 T = vec3(0.0, cos(th), sin(th)); vec3 K = vec3(0.0, -sin(th), cos(th)); vec3 n = NORMAL;
	VERTEX = L * (vec3(0.0, p.x, p.y) + vec3(o.x, 0.0, 0.0) + T * o.y + K * o.z); NORMAL = normalize(vec3(n.x, 0.0, 0.0) + T * n.y + K * n.z);
	float ct = cos(turn), st = sin(turn); VERTEX = vec3(VERTEX.x * ct + VERTEX.z * st, VERTEX.y, -VERTEX.x * st + VERTEX.z * ct); NORMAL = vec3(NORMAL.x * ct + NORMAL.z * st, NORMAL.y, -NORMAL.x * st + NORMAL.z * ct);
	open_v = f; along = s; out_v = UV.x; rnd = COLOR.b; vein = COLOR.g;
}
void fragment() {
	float stem = 1.0 - step(0.0001, out_v); float bead = step(0.985, vein) * step(0.99, out_v);
	vec4 m = texture(tex_masks, vec2(along * 3.0 + rnd, out_v * 0.7 + rnd * 5.0));
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	vec3 col = mix(deep, light, clamp(0.16 + out_v * 0.40 + vein * 0.42 + (m.r - 0.5) * 0.35 + (1.0 - open_v) * 0.35, 0.0, 1.0)); col = mix(col, vec3(0.42, 0.30, 0.10), stem * 0.55 * (1.0 - along)); col *= 0.85 + rnd * 0.3; col = mix(col, light * vec3(1.45, 1.10, 0.75), (1.0 - open_v) * mix(0.35, 0.75, stem));
	vec3 d = beads(vec2(along * 90.0 + rnd * 9.0, out_v * 7.0), 0.16 * wet);
	ALBEDO = mix(col, bead_col * 0.6, bead);
	BACKLIGHT = light * vec3(1.25, 1.05, 0.40) * 0.85 * (1.0 - stem * 0.7) * (0.75 + 0.35 * m.r);
	ROUGHNESS = mix(mix(0.54, 0.38, wet) + (m.b - 0.5) * 0.18, 0.06, d.z); SPECULAR = 0.40;
	float pulse = 0.62 + 0.38 * sin(clock * 1.05 - along * 5.0 + phase);
	EMISSION = light * (0.020 + 0.075 * vein * (1.0 - stem)) * open_v + light * vec3(1.2, 1.0, 0.4) * 0.05 * pow(1.0 - ndv, 3.0) + bead_col * bead * (0.25 + 0.85 * pulse) * open_v;
}
