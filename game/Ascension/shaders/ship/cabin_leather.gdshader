shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Hide that has been sat on for a very long time: fine grain, pale where it is rubbed, dark in the seams.
#include "res://shaders/ship/cabin_room.gdshaderinc"
uniform vec3 base : source_color = vec3(0.24, 0.115, 0.06); uniform vec3 rubbed : source_color = vec3(0.50, 0.29, 0.16); uniform float grain = 9.0; uniform float relief = 0.40; uniform float worn = 0.7; uniform float shine = 0.5; uniform float crease = 0.6;
uniform sampler2D tex_hide : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D tex_hide_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
void vertex() { CARRY }
void fragment() {
	vec3 n = normalize(ln), w = facing3(n); vec3 off = vec3(COLOR.b * 3.3, COLOR.b * 5.1, COLOR.b * 2.7); vec4 g1 = tri(tex_hide, lp * grain + off, w), g2 = tri(tex_hide, lp * 1.25 + off.zxy, w), big = tri(tex_masks, lp * 0.9 + off, w), fine = tri(tex_masks, lp * 3.0 + off, w);
	vec3 g = tri_n(tex_hide_n, lp * grain + off, w) * relief + tri_n(tex_hide_n, lp * 1.25 + off.zxy, w) * crease * 0.30 + tri_n(tex_scratch_n, lp * 2.2 + off, w) * 0.05;
	vec3 col = base * (0.62 + 0.76 * g2.a) * (0.82 + 0.30 * g1.r) * (1.0 + (COLOR.b - 0.5) * 0.20); float ao = clamp(COLOR.r, 0.0, 1.0); float rub = clamp(smoothstep(0.42, 0.86, big.r * 0.62 + g2.g * 0.40) * smoothstep(0.45, 0.95, ao) + smoothstep(0.35, 0.8, fine.g) * 0.22, 0.0, 1.0) * worn; col = mix(col, rubbed * (0.75 + 0.4 * g1.r), rub * 0.60);
	col *= 1.0 - g2.b * 0.5 * crease; col *= mix(vec3(0.22, 0.17, 0.14), vec3(1.0), smoothstep(0.0, 0.85, ao));
	vec3 nl = normalize(n + g), nw = normalize(mat3(MODEL_MATRIX) * nl); NORMAL = normalize((VIEW_MATRIX * vec4(nw, 0.0)).xyz); ALBEDO = col; METALLIC = 0.0; SPECULAR = 0.42; ROUGHNESS = clamp(mix(0.66, 0.40, shine) + (0.5 - g1.r) * 0.16 - rub * 0.10 + (big.b - 0.5) * 0.18, 0.24, 0.9); AO = mix(1.0, ao, 0.9); AO_LIGHT_AFFECT = 0.5;
	CLEARCOAT = 0.18 * shine; CLEARCOAT_ROUGHNESS = 0.42; EMISSION = col * room_light(nw, 1.2);
}
