shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
// One spark: a thin streak that cools from white to red.
varying float life;
varying float rnd;
void vertex() { life = INSTANCE_CUSTOM.y; rnd = fract(float(INSTANCE_ID) * 0.6180339); }
void fragment() {
	float x = abs(UV.x * 2.0 - 1.0), y = UV.y;
	float a = (1.0 - smoothstep(0.0, 1.0, x)) * smoothstep(0.0, 0.12, y) * (1.0 - smoothstep(0.15, 1.0, y));
	float k = 1.0 - life;
	vec3 c = mix(vec3(1.0, 0.18, 0.02), mix(vec3(1.0, 0.62, 0.20), vec3(1.0, 0.95, 0.85), smoothstep(0.6, 1.0, k)), smoothstep(0.1, 0.6, k));
	ALBEDO = c * a * k * (7.0 + 9.0 * rnd) * (0.6 + 0.4 * sin(life * 60.0 + rnd * 40.0));
}
