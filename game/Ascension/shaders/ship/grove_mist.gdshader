shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, diffuse_lambert_wrap, specular_disabled, shadows_disabled;
// Soft breath of cold or wet air. A ragged round puff that thins where it meets anything solid and right in front of the eye.
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float softness = 0.28;
uniform float glow = 0.05;
varying float seed;
void vertex() {
	mat4 v = mat4(normalize(INV_VIEW_MATRIX[0]), normalize(INV_VIEW_MATRIX[1]), normalize(INV_VIEW_MATRIX[2]), MODEL_MATRIX[3]);
	v = v * mat4(vec4(cos(INSTANCE_CUSTOM.x), -sin(INSTANCE_CUSTOM.x), 0.0, 0.0), vec4(sin(INSTANCE_CUSTOM.x), cos(INSTANCE_CUSTOM.x), 0.0, 0.0), vec4(0.0, 0.0, 1.0, 0.0), vec4(0.0, 0.0, 0.0, 1.0));
	float s = length(MODEL_MATRIX[0].xyz); VERTEX *= s; MODELVIEW_MATRIX = VIEW_MATRIX * v; seed = fract(float(INSTANCE_ID) * 0.618);
	NORMAL = vec3(0.0, 0.0, 1.0);
}
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p);
	float n = texture(tex_masks, UV * 0.33 + vec2(seed, TIME * 0.012)).r * 0.6 + texture(tex_masks, UV * 0.81 + vec2(-TIME * 0.019, seed * 3.0)).r * 0.4;
	float a = smoothstep(1.0, 0.1, r + (0.5 - n) * 0.9) * smoothstep(0.18, 0.72, n);
	float z = texture(depth_tex, SCREEN_UV).r; vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float behind = VERTEX.z - q.z / q.w;
	a *= clamp(behind / softness, 0.0, 1.0) * smoothstep(0.12, 0.6, -VERTEX.z);
	ALBEDO = COLOR.rgb; ALPHA = a * COLOR.a; EMISSION = COLOR.rgb * glow;
}
