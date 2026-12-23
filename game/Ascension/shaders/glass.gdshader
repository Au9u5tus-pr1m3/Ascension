shader_type spatial;
render_mode blend_premul_alpha, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled, fog_disabled;
// Real glass: what lies behind is dimmed a little, and the room is reflected on top, faint head-on and strong at a glance.
uniform vec3 tint : source_color = vec3(0.8, 0.9, 0.94);
uniform float rough = 0.05;
uniform float haze = 0.03;
uniform float shine = 1.0;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
instance uniform float clear_patch : hint_range(0.0, 1.0), instance_index(4) = 0.0;
varying vec3 lp;
varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; }
void fragment() {
	vec3 w = pow(abs(normalize(ln)), vec3(5.0)); w /= (w.x + w.y + w.z);
	vec4 a = texture(tex_masks, lp.zy * 0.4) * w.x + texture(tex_masks, lp.xz * 0.4) * w.y + texture(tex_masks, lp.xy * 0.4) * w.z;
	vec4 b = texture(tex_masks, lp.zy * 1.7) * w.x + texture(tex_masks, lp.xz * 1.7) * w.y + texture(tex_masks, lp.xy * 1.7) * w.z;
	float nv = clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0); float f = pow(1.0 - nv, 5.0);
	float smudge = smoothstep(0.45, 0.9, a.r) * 0.5 + b.g * 0.35;
	ALBEDO = vec3(0.0);
	METALLIC = 0.0;
	ROUGHNESS = clamp(rough + smudge * 0.10, 0.02, 1.0);
	SPECULAR = clamp(0.5 * shine, 0.0, 1.0);
	ALPHA = clamp(haze + f * 0.55 * shine + smudge * haze * 0.6, 0.0, 1.0);
	EMISSION = tint * haze * 0.012 * (0.5 + smudge);
	if (haze > 0.3 && VIEWPORT_SIZE.x != VIEWPORT_SIZE.y) {   // a reflection probe (always square) has no picture behind the glass to show
		vec3 back = textureLod(screen, SCREEN_UV + (b.rb - 0.5) * 0.02, rough * 9.0).rgb;
		EMISSION = back * tint * 0.95 + tint * 0.004; ALPHA = 1.0;
	}
}
