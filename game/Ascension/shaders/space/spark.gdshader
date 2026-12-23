shader_type spatial;
render_mode unshaded, fog_disabled, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
// A small bright craft. Never smaller than a couple of pixels, so it can always be found.
uniform vec3 tint = vec3(0.8, 0.9, 1.0);
uniform float power = 1.0;
uniform float size = 1.6;       // least size in pixels
uniform float glow_m = 1.5;     // size in metres when close
void vertex() {
	vec3 c = MODEL_MATRIX[3].xyz; vec4 v = VIEW_MATRIX * vec4(c, 1.0); float px = 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y) * max(-v.z, 0.1);
	v.xy += VERTEX.xy * max(glow_m * 2.0, px * size * 9.0);
	POSITION = PROJECTION_MATRIX * v;
}
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r2 = dot(q, q);
	ALBEDO = tint * power * (exp(-r2 * 38.0) * 2.4 + 0.06 * max(0.0, 1.0 - sqrt(r2)) / (1.0 + r2 * 30.0));
}
