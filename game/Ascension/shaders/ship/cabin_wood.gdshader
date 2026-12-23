shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Oiled walnut. The picture runs along each board (UV in metres); edges are rubbed pale, corners hold old wax.
#include "res://shaders/ship/cabin_room.gdshaderinc"
uniform vec3 early : source_color = vec3(0.42, 0.26, 0.16); uniform vec3 late : source_color = vec3(0.14, 0.075, 0.043); uniform vec3 bare : source_color = vec3(0.55, 0.36, 0.22);
uniform float polish = 0.5; uniform float worn = 0.6; uniform float figure = 0.68; uniform float vary = 0.30;
uniform sampler2D tex_wood : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D tex_wood_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
void vertex() { CARRY }
void fragment() {
	vec2 uv = UV / vec2(1.6, 0.8); vec4 t = texture(tex_wood, uv); vec3 n = normalize(ln), w = facing3(n); vec3 off = vec3(COLOR.b * 3.3, COLOR.b * 5.1, COLOR.b * 2.7); vec4 big = tri(tex_masks, lp * 0.5 + off, w), fine = tri(tex_masks, lp * 1.9 + off, w);
	vec3 col = mix(early, late, t.r * figure); col *= (0.66 + 0.68 * t.b) * (0.86 + 0.28 * t.a) * (1.0 + (COLOR.b - 0.5) * vary); col = mix(col, late * 0.32, t.g * 0.62);
	float rub = clamp(COLOR.g * smoothstep(0.30, 0.62, big.r * 0.6 + fine.r * 0.5) + smoothstep(0.35, 0.9, fine.g) * 0.16, 0.0, 1.0) * worn; col = mix(col, bare * (0.7 + 0.5 * t.a), rub * 0.62);
	float wax = clamp((1.0 - COLOR.r) * 1.1 + smoothstep(0.55, 0.25, big.r) * 0.25, 0.0, 1.0); col *= mix(vec3(1.0), vec3(0.36, 0.28, 0.22), wax * 0.75);
	vec3 nv = relief_uv(normalize(NORMAL), VERTEX, UV, texture(tex_wood_n, uv).xy * 2.0 - 1.0, 0.55); vec2 s2 = (texture(tex_scratch_n, UV * 1.3).xy * 2.0 - 1.0); nv = relief_uv(nv, VERTEX, UV, s2, 0.05); NORMAL = nv; vec3 nw = normalize((INV_VIEW_MATRIX * vec4(nv, 0.0)).xyz);
	ALBEDO = col; METALLIC = 0.0; SPECULAR = 0.45; ROUGHNESS = clamp(mix(0.62, 0.36, polish) + t.g * 0.2 + wax * 0.2 - rub * 0.05 + (big.b - 0.5) * 0.22, 0.22, 0.95); AO = mix(1.0, COLOR.r, 0.9); AO_LIGHT_AFFECT = 0.45;
	CLEARCOAT = 0.22 * polish; CLEARCOAT_ROUGHNESS = 0.36; EMISSION = col * room_light(nw, 1.3);
}
