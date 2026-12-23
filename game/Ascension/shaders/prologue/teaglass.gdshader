shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, specular_schlick_ggx;
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform vec3 tint : source_color = vec3(1.0, 0.95, 0.88); uniform float bend = 0.10; uniform float fill = 0.0; uniform vec3 glowc : source_color = vec3(1.0, 0.28, 0.03); uniform float glow = 1.0;
void fragment() {
	float nv = clamp(dot(NORMAL, VIEW), 0.0, 1.0), f = pow(1.0 - nv, 4.0); vec2 off = NORMAL.xy * bend * (0.35 + (1.0 - nv));
	vec3 back = textureLod(screen, clamp(SCREEN_UV + off * vec2(0.42, 1.0) * vec2(-1.0, 1.0), vec2(0.002), vec2(0.998)), 1.5).rgb;
	vec3 c = back * tint * mix(0.92, 0.35, pow(1.0 - nv, 2.0));
	if (fill > 0.5) { float d = pow(nv, 0.55); vec3 ab = pow(glowc, vec3(0.35 + 1.5 * d)); c = max(back, vec3(0.05)) * ab * 1.35 + glowc * glow * (0.10 + 0.55 * pow(1.0 - d, 1.5)); }
	float rim = pow(1.0 - nv, 5.0); float e1 = exp(-pow((NORMAL.x + 0.80) * 9.0, 2.0)) + 0.7 * exp(-pow((NORMAL.x - 0.86) * 11.0, 2.0)); ALBEDO = vec3(0.0); EMISSION = c * (1.0 - f * 0.4) + vec3(1.0, 0.66, 0.34) * (rim * 0.55 + e1 * 0.42) * (1.0 - fill); ROUGHNESS = 0.03; SPECULAR = 0.7; ALPHA = 1.0;
}
