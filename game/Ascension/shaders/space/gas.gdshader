shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// One short burst of cold gas from a steering jet: it leaves fast, spreads, thins and is gone. The far end runs ahead while the near end still blows.
uniform float age = 9.0;           // seconds since the valve opened
uniform float hold = 0.6;          // how long it stays open
uniform float speed = 30.0;        // metres a second
uniform float reach = 26.0;
uniform float seed = 0.0;
uniform vec3 tint = vec3(0.80, 0.90, 1.0);
varying float along; varying float turn;
float h(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7)) + seed) * 43758.5453); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h(i), h(i + vec3(1, 0, 0)), f.x), mix(h(i + vec3(0, 1, 0)), h(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h(i + vec3(0, 0, 1)), h(i + vec3(1, 0, 1)), f.x), mix(h(i + vec3(0, 1, 1)), h(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
void vertex() { along = UV.y * reach; turn = UV.x * 6.2831853; }
void fragment() {
	float z = along, front = speed * age * (1.0 - 0.18 * age), back = speed * max(age - hold, 0.0) * (1.0 - 0.18 * max(age - hold, 0.0));
	float here = smoothstep(front + 0.2, front - 1.5 - 0.35 * front, z) * smoothstep(back - 0.5, back + 1.0 + 0.4 * back, z);
	float ndv = abs(dot(normalize(NORMAL), VIEW)), thick = pow(ndv, 1.6);
	vec3 q = vec3(cos(turn) * 1.6, sin(turn) * 1.6, (z - speed * age) * 0.22);
	float curl = n3(q) * 0.50 + n3(q * 2.3 + 7.0) * 0.30 + n3(q * 5.3 + 3.0) * 0.20;
	float thin = 1.0 / (1.0 + z * 0.22) * exp(-max(age - hold, 0.0) * 1.7) * smoothstep(reach, reach * 0.35, z) * smoothstep(0.0, 0.25, z);
	float body = here * pow(ndv, 2.4) * thin * smoothstep(0.30, 0.92, curl + 0.10 * exp(-z * 0.2));
	ALBEDO = tint * (0.50 * body + 1.2 * exp(-z * 1.9) * step(age, hold) * thick);
}
