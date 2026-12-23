shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;
// Thick quiet glass. Lamps don't burn a spot into it; you see the room in it only at a slant, and a little of every hand that has touched it.
uniform vec3 tint : source_color = vec3(0.82, 0.90, 0.92);
uniform float haze = 0.010;
uniform float body = 0.0;            // colour of the glass itself, for thick shielded panes
uniform float slant = 0.34;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp; varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; }
void fragment() {
	vec3 w = pow(abs(normalize(ln)), vec3(5.0)); w /= (w.x + w.y + w.z);
	vec4 a = texture(tex_masks, lp.zy * 0.7) * w.x + texture(tex_masks, lp.xz * 0.7) * w.y + texture(tex_masks, lp.xy * 0.7) * w.z; vec4 b = texture(tex_masks, lp.zy * 2.3 + 0.3) * w.x + texture(tex_masks, lp.xz * 2.3) * w.y + texture(tex_masks, lp.xy * 2.3) * w.z;
	float f = pow(1.0 - clamp(abs(dot(NORMAL, VIEW)), 0.0, 1.0), 4.0); float smudge = smoothstep(0.50, 0.92, a.r) * 0.6 + b.g * 0.4;
	ALBEDO = tint * mix(0.02, 0.10, body); METALLIC = 0.0; ROUGHNESS = 0.05 + smudge * 0.12; ALPHA = clamp(haze + body * 0.10 + f * slant + smudge * haze * 1.3, 0.0, 1.0);
}
