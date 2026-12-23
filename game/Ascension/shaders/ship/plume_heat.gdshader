shader_type spatial;
render_mode unshaded, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
// The air-less shimmer round an exhaust: bends what is behind it.
uniform sampler2D screen : hint_screen_texture, filter_linear, repeat_disable;
uniform float power = 0.0;
uniform float seed = 0.0;
void vertex() { if (VIEWPORT_SIZE.x == VIEWPORT_SIZE.y && VIEWPORT_SIZE.x > 32.0) VERTEX = vec3(0.0); }
void fragment() {
	float ndv = clamp(dot(normalize(NORMAL), VIEW), 0.0, 1.0), t = UV.y, z = t * 26.0 - TIME * 9.0;
	vec2 w = vec2(sin(z * 2.1 + UV.x * 30.0 + seed) + sin(z * 3.7 - UV.x * 51.0), cos(z * 2.7 + UV.x * 40.0) + sin(z * 4.3 + UV.x * 23.0 + seed));
	float a = smoothstep(0.0, 0.5, ndv) * (1.0 - t) * smoothstep(0.0, 0.05, t) * power;
	ALBEDO = texture(screen, SCREEN_UV + w * 0.0022 * a).rgb; ALPHA = smoothstep(0.0, 0.25, a);
}
