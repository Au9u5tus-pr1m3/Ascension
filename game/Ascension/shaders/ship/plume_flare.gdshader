shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Glare round a burning nozzle, always facing the eye.
uniform float power = 0.0;
uniform vec3 tint : source_color = vec3(0.35, 0.62, 1.0);
void vertex() {
	float s = length(MODEL_MATRIX[0].xyz);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * s, INV_VIEW_MATRIX[1] * s, INV_VIEW_MATRIX[2] * s, MODEL_MATRIX[3]);
}
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p);
	float g = exp(-r * r * 26.0) * 2.2 + 0.030 / (r * r + 0.030) * 0.42 + exp(-abs(p.y) * 70.0) * exp(-abs(p.x) * 3.2) * 0.35;
	ALBEDO = mix(tint, vec3(1.0), exp(-r * r * 60.0) * 0.8) * g * smoothstep(1.0, 0.3, r) * power;
}
