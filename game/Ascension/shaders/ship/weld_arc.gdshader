shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// The welding arc seen from anywhere: a white point, a tight blue halo and faint streaks.
uniform float power = 1.0;
uniform float seed = 0.0;
void vertex() {
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
	POSITION = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX + vec3(0.0, 0.0, 0.02), 1.0));
}
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p); float a = atan(p.y, p.x);
	float ray = pow(abs(sin(a * 3.0 + seed)), 40.0) + 0.6 * pow(abs(sin(a * 2.0 - seed * 1.7)), 60.0);
	float core = exp(-r * r * 260.0) * 26.0;
	float halo = 0.12 / (r * r * 90.0 + 0.12) * 1.6;
	float st = ray * exp(-r * 6.0) * 1.1;
	float edge = smoothstep(1.0, 0.35, r);
	ALBEDO = (vec3(1.0, 0.98, 0.94) * core + vec3(0.42, 0.66, 1.0) * (halo + st)) * power * edge;
}
