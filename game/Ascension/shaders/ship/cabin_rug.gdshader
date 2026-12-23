shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Fat loops of undyed wool. UV in metres.
#include "res://shaders/ship/cabin_room.gdshaderinc"
uniform vec3 dark : source_color = vec3(0.150, 0.105, 0.078); uniform vec3 pale : source_color = vec3(0.56, 0.44, 0.33); uniform vec3 fuzz : source_color = vec3(0.85, 0.68, 0.50); uniform float tile = 0.6; uniform float depth = 1.0;
uniform sampler2D tex_rug : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable; uniform sampler2D tex_rug_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
void vertex() { CARRY }
void fragment() {
	// sink into the pile a little, so the loops stand up when he looks along the floor
	vec3 v = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz); vec2 uv = UV; vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX); vec3 vv = -VIEW; vec3 n0 = normalize(NORMAL); vec2 d1 = dFdx(UV), d2 = dFdy(UV); float det = d1.x * d2.y - d1.y * d2.x; vec3 T = (dx * d2.y - dy * d1.y) / (abs(det) < 1e-12 ? 1.0 : det), B = (dy * d1.x - dx * d2.x) / (abs(det) < 1e-12 ? 1.0 : det); float dist = length(VERTEX); float nv0 = max(dot(-vv, n0), 0.12);
	if (dist < 6.0) { vec2 step_ = vec2(dot(vv, T), dot(vv, B)) / nv0 * 0.0085 * depth / 8.0; float h = 1.0; for (int i = 0; i < 8; i++) { if (textureLod(tex_rug, uv / tile, dist * 0.6).r > h) break; uv += step_; h -= 0.125; } }
	vec2 q = uv / tile; vec4 t = texture(tex_rug, q); vec4 slow = texture(tex_masks, UV * 0.23), mid = texture(tex_masks, UV * 1.1);
	vec3 col = mix(dark, pale, clamp(t.g + (slow.r - 0.5) * 0.22, 0.0, 1.0)) * (0.20 + 0.95 * t.r) * (0.90 + 0.20 * t.b) * (0.86 + 0.28 * mid.r); float ao = COLOR.r; col *= mix(vec3(0.35, 0.28, 0.22), vec3(1.0), smoothstep(0.0, 0.8, ao));
	vec3 nv = relief_uv(n0, VERTEX, UV, texture(tex_rug_n, q).xy * 2.0 - 1.0, 1.0); NORMAL = nv; vec3 nw = normalize((INV_VIEW_MATRIX * vec4(nv, 0.0)).xyz); float edge = pow(1.0 - clamp(dot(nv, VIEW), 0.0, 1.0), 3.0); vec3 L = room_light(nw, 1.5); ALBEDO = mix(col, fuzz * 0.30, edge * 0.25 * t.r); ROUGHNESS = 0.97; SPECULAR = 0.10; METALLIC = 0.0; AO = mix(1.0, ao, 0.9) * mix(0.5, 1.0, t.r); AO_LIGHT_AFFECT = 0.5; EMISSION = ALBEDO * L;
}
