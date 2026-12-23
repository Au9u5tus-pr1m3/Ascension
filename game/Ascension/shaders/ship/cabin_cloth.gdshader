shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Heavy woven wool on the walls, linen, blankets, paper. UV in metres; tile is the size of the weave picture.
#include "res://shaders/ship/cabin_room.gdshaderinc"
uniform vec3 base : source_color = vec3(0.3, 0.26, 0.22); uniform vec3 thread : source_color = vec3(0.4, 0.34, 0.28); uniform vec3 fuzz : source_color = vec3(0.9, 0.75, 0.6);
uniform float fuzz_amount = 0.35; uniform float tile = 0.18; uniform float depth = 0.6; uniform float blotch = 0.25; uniform float fold = 0.8; uniform float paper = 0.0; uniform float through = 0.0;
uniform sampler2D tex_weave : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D tex_weave_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
void vertex() { CARRY }
void fragment() {
	vec2 uv = UV / tile + vec2(COLOR.b * 3.7, COLOR.b * 7.1); vec4 t = texture(tex_weave, uv); vec4 big = texture(tex_masks, UV * 0.55 + COLOR.b * 5.0);
	vec3 col = mix(base, thread, clamp(t.g * 1.15 - 0.08, 0.0, 1.0)) * mix(1.0, 0.42 + 0.78 * t.r, depth) + fuzz * t.b * 0.05 * depth; col *= 1.0 + (big.r - 0.5) * blotch + (COLOR.b - 0.5) * 0.14; if (paper > 0.0) col = mix(base, thread, smoothstep(0.45, 0.85, big.r) * 0.6 + 0.4 * smoothstep(0.35, 0.8, texture(tex_masks, UV * vec2(1.0, 26.0)).a));
	float ao = clamp(COLOR.r, 0.0, 1.0); col *= mix(vec3(1.0), mix(vec3(0.34, 0.27, 0.21), vec3(1.0), smoothstep(0.0, 0.9, ao)), fold);
	vec3 nv = relief_uv(normalize(FRONT_FACING ? NORMAL : -NORMAL), VERTEX, UV, texture(tex_weave_n, uv).xy * 2.0 - 1.0, depth * 0.9); NORMAL = nv; vec3 nw = normalize((INV_VIEW_MATRIX * vec4(nv, 0.0)).xyz);
	float edge = pow(1.0 - clamp(dot(nv, VIEW), 0.0, 1.0), 2.8); vec3 L = room_light(nw, 1.4); ALBEDO = mix(col, col * 0.7 + fuzz * 0.22, edge * fuzz_amount); METALLIC = 0.0; ROUGHNESS = 0.95; SPECULAR = 0.15; AO = mix(1.0, ao, 0.9); AO_LIGHT_AFFECT = 0.5;
	EMISSION = ALBEDO * L + fuzz * edge * fuzz_amount * L * 0.10;
}
