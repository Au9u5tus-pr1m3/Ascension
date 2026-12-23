shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Bindings. COLOR.b picks the colour of the cover; the back of the book takes one tile of cabin_spines (UV above zero), the rest is plain hide or cloth.
#include "res://shaders/ship/cabin_room.gdshaderinc"
uniform vec3 gold : source_color = vec3(0.78, 0.56, 0.27);
uniform sampler2D tex_spines : hint_default_black, filter_linear_mipmap_anisotropic, repeat_disable; uniform sampler2D tex_hide : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
const vec3 SHADES[9] = { vec3(0.028, 0.040, 0.034), vec3(0.020, 0.019, 0.020), vec3(0.085, 0.040, 0.021), vec3(0.090, 0.022, 0.016), vec3(0.200, 0.112, 0.056), vec3(0.420, 0.330, 0.215), vec3(0.022, 0.030, 0.046), vec3(0.120, 0.055, 0.024), vec3(0.290, 0.200, 0.120) };
void vertex() { CARRY }
void fragment() {
	int k = clamp(int(COLOR.b * 8.7 + 0.0), 0, 8); vec3 tint = SHADES[k]; vec3 n = normalize(ln), w = facing3(n); vec3 off = lp.zxy * 0.0 + COLOR.b * vec3(31.0, 17.0, 23.0); vec4 h = tri(tex_hide, lp * 5.0 + off, w), s2 = tri(tex_masks, lp * 1.3 + off, w); vec3 nv = normalize(NORMAL); float r = 0.60, gl = 0.0; float ao = COLOR.r;
	vec3 col = tint * (0.70 + 0.55 * h.a) * (0.84 + 0.26 * h.r) * (0.85 + 0.4 * s2.r);
	if (UV.x > -0.5) {
		vec4 t = texture(tex_spines, UV); vec2 px = vec2(1.0 / 2048.0); float hx = texture(tex_spines, UV + vec2(px.x * 1.5, 0.0)).b - texture(tex_spines, UV - vec2(px.x * 1.5, 0.0)).b, hy = texture(tex_spines, UV + vec2(0.0, px.y * 1.5)).b - texture(tex_spines, UV - vec2(0.0, px.y * 1.5)).b;
		nv = relief_uv(nv, VERTEX, UV * vec2(8.0, 4.0), vec2(-hx, hy) * 2.6, 1.0); float light_cover = smoothstep(0.18, 0.40, tint.r); col = mix(col, col * mix(0.42, 0.62, light_cover), t.g * 0.8); col = mix(col, tint * 2.2 + vec3(0.055, 0.036, 0.022), clamp(t.a * 0.52, 0.0, 1.0)); gl = t.r * (1.0 - light_cover * 0.35); vec3 ink = mix(gold, vec3(0.07, 0.045, 0.03), step(0.5, light_cover)); col = mix(col, ink * (light_cover > 0.5 ? 1.0 : 0.55), gl * 0.82); if (light_cover > 0.5) gl = 0.0; r = mix(0.58, 0.34, gl);
	} else { float e = smoothstep(0.55, 0.85, s2.r) * 0.3; col = mix(col, tint * 2.0 + 0.02, e); }
	col *= mix(vec3(0.30, 0.24, 0.20), vec3(1.0), smoothstep(0.0, 0.8, ao)); NORMAL = nv; vec3 nw = normalize((INV_VIEW_MATRIX * vec4(nv, 0.0)).xyz); ALBEDO = col; METALLIC = gl * 0.8; ROUGHNESS = r + (s2.b - 0.5) * 0.2; SPECULAR = 0.35; AO = mix(1.0, ao, 0.9); AO_LIGHT_AFFECT = 0.5; EMISSION = col * room_light(nw, 1.3) * (1.0 + gl * 0.8);
}
