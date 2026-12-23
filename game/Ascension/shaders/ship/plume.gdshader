shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
// Fusion exhaust. A cone lit by how much gas the eye looks through, with standing shock diamonds near the nozzle and streaks that run aft.
uniform float power = 0.0;
uniform float radius = 5.0;
uniform float reach = 90.0;
uniform float seed = 0.0;
uniform float core = 0.0;          // 0 soft outer sheath, 1 the bright core
uniform vec3 near_col : source_color = vec3(0.84, 0.94, 1.0);
uniform vec3 far_col : source_color = vec3(0.30, 0.58, 1.0);
varying float along;
float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7)) + seed) * 43758.5453); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1.0, 0.0)), f.x), mix(h(i + vec2(0.0, 1.0)), h(i + vec2(1.0, 1.0)), f.x), f.y); }
void vertex() {
	along = UV.y; float k = mix(0.35, 1.0, power);
	VERTEX.z *= k; VERTEX.xy *= 1.0 + 0.012 * sin(TIME * 41.0 + VERTEX.z * 0.3 + seed) * power;
}
void fragment() {
	float ndv = clamp(dot(normalize(NORMAL), VIEW), 0.0, 1.0), t = along, m = t * reach / radius;
	float thick = pow(ndv, mix(1.7, 1.1, core));
	float run = TIME * mix(5.0, 9.0, core);
	float around = UV.x * 14.0;
	float n = noise(vec2(around, m * 0.55 - run)) * 0.6 + noise(vec2(around * 2.3, m * 1.4 - run * 1.7)) * 0.4;
	float fall = exp(-t * mix(3.6, 4.6, core)) * smoothstep(1.0, 0.55, t);
	float sp = m / 2.3 - 0.12, d = fract(sp); float dia = exp(-pow((d - 0.5) * 3.1, 2.0)) * exp(-m * 0.30) * smoothstep(0.35, 1.0, ndv);
	float b = thick * fall * mix(0.62 + 0.76 * n, 0.85 + 0.3 * n, core);
	vec3 col = mix(near_col, far_col, clamp(t * 1.9 + (1.0 - ndv) * 0.55 - core * 0.25, 0.0, 1.0));
	float lip = smoothstep(0.0, 0.012, t);
	ALBEDO = (col * b * mix(0.85, 2.4, core) + near_col * dia * core * 1.5) * power * power * lip;
}
