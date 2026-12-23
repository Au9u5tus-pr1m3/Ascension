shader_type spatial;
render_mode unshaded, fog_disabled, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
// Burning air behind a craft: white hot, then orange, then a dim ember line.
void fragment() {
	float x = abs(UV.x * 2.0 - 1.0); float core = exp(-x * x * 16.0);
	vec3 hot = mix(vec3(0.55, 0.10, 0.02), mix(vec3(1.0, 0.42, 0.10), vec3(1.0, 0.86, 0.66), COLOR.g), COLOR.g * 0.7 + 0.3);
	ALBEDO = hot * (core * 3.6 + 0.35 * exp(-x * x * 2.0)) * COLOR.a;
}
