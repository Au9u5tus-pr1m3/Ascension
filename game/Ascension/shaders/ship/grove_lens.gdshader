shader_type spatial;
render_mode unshaded, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
// The reading lens. It enlarges whatever solid thing is behind it. The archive tree is only light, so it never shows in here.
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform float power = 1.75;
uniform float radius = 0.172;
uniform vec3 shine : source_color = vec3(1.0, 0.90, 0.74);
varying vec3 c_view; varying vec3 lp; varying vec3 wn;
void vertex() { lp = VERTEX; c_view = (MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz; wn = normalize(mat3(MODEL_MATRIX) * NORMAL); if (VIEWPORT_SIZE.x == VIEWPORT_SIZE.y && VIEWPORT_SIZE.x > 32.0) VERTEX = vec3(0.0); }
void fragment() {
	vec4 c = PROJECTION_MATRIX * vec4(c_view, 1.0); vec2 cs = clamp(c.xy / c.w * 0.5 + 0.5, vec2(0.0), vec2(1.0)); vec2 d = SCREEN_UV - cs; float r = clamp(length(lp.yz) / radius, 0.0, 1.0); float away = clamp((-c_view.z - 0.25) / 1.6, 0.0, 1.0);
	float p = mix(power, 1.12, r * r * r) ; p = mix(p, 1.15, away * 0.5); vec4 a = texture(tex_masks, lp.yz * 2.2); vec2 warp = (a.rb - 0.5) * 0.0012; vec3 col; col.r = textureLod(screen, cs + d / (p * (1.0 + 0.004 * r)) + warp, 0.0).r; col.g = textureLod(screen, cs + d / p + warp, 0.0).g; col.b = textureLod(screen, cs + d / (p * (1.0 - 0.004 * r)) + warp, 0.0).b;
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); vec3 rw = reflect(-normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz), wn); float f = 0.03 + 0.7 * pow(1.0 - ndv, 4.0);
	col = col * vec3(0.97, 0.99, 0.95) * (1.0 - 0.35 * smoothstep(0.90, 1.0, r)) + shine * f * smoothstep(0.55, 0.95, rw.y) * 0.8 + shine * smoothstep(0.965, 0.985, r) * 0.10 + shine * smoothstep(0.80, 0.95, a.g) * 0.010;
	ALBEDO = col;
}
