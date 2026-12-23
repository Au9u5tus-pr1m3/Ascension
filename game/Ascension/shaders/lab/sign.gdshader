shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_add, depth_draw_never, cull_disabled;
// A line drawing made of light. The picture holds, for every point, how far it is from the nearest stroke.
uniform sampler2D atlas : filter_linear_mipmap, repeat_disable;
uniform vec2 grid = vec2(12.0, 6.0);
uniform bool facing = true;
instance uniform vec2 cell = vec2(0.0);
instance uniform vec4 ink : source_color = vec4(1.0, 0.72, 0.40, 1.0);
instance uniform float glow = 1.0;
void vertex() {
	if (facing) {
		float s = length(MODEL_MATRIX[0].xyz); MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * s, INV_VIEW_MATRIX[1] * s, INV_VIEW_MATRIX[2] * s, MODEL_MATRIX[3]);
	}
}
void fragment() {
	vec2 u = (cell + clamp(UV, 0.012, 0.988)) / grid; float d = texture(atlas, u).r, w = max(fwidth(d) * 0.75, 0.004);
	float body = smoothstep(0.5 - w, 0.5 + w, d), halo = pow(clamp(d * 2.0, 0.0, 1.0), 3.0) * 0.16;
	ALBEDO = ink.rgb * (body * (1.0 + 0.9 * glow) + halo * glow) * min(glow, 1.0) * 1.35;
}
