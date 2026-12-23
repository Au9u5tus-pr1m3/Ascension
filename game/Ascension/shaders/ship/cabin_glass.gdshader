shader_type spatial;
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, specular_disabled;
// The great panes: nearly nothing, but the lit room floats in them at a slant, and there is a breath of dust near the frames.
uniform float haze = 0.006; uniform float shine = 1.0; uniform vec3 half_size = vec3(1.15, 1.52, 0.0);
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp; void vertex() { lp = VERTEX; }
void fragment() {
	vec4 a = texture(tex_masks, lp.xy * 0.45), b = texture(tex_masks, lp.xy * 1.9); float nv = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), f = pow(1.0 - nv, 5.0); vec2 e = half_size.xy - abs(lp.xy); float rim = exp(-max(min(e.x, e.y), 0.0) * 14.0); float smudge = smoothstep(0.50, 0.92, a.r) * 0.5 + b.g * 0.35;
	ALBEDO = vec3(0.0); METALLIC = 0.0; ROUGHNESS = 0.03 + smudge * 0.05; SPECULAR = 0.5 * shine; ALPHA = clamp(haze * (0.4 + smudge + rim * 3.0) + f * 0.5, 0.0, 1.0); EMISSION = vec3(0.030, 0.034, 0.040) * haze * (0.5 + smudge + rim * 4.0);
}
