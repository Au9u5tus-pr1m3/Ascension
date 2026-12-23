shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_add, depth_draw_never, cull_disabled;
// The glare round the little star.
uniform vec3 tint : source_color = vec3(1.0, 0.80, 0.55);
uniform float power = 1.0;
void vertex() { float s = length(MODEL_MATRIX[0].xyz); MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * s, INV_VIEW_MATRIX[1] * s, INV_VIEW_MATRIX[2] * s, MODEL_MATRIX[3]); }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r = length(q), fade = pow(max(0.0, 1.0 - r), 2.0), a = atan(q.y, q.x); float ray = pow(abs(cos(a * 2.0 + 0.6)), 90.0) * 0.55 + pow(abs(cos(a * 3.0 + 0.2)), 140.0) * 0.30;
	ALBEDO = tint * power * fade * (0.022 / (0.020 + r * r * 3.0) + ray * 0.10 / (0.12 + r));
}
