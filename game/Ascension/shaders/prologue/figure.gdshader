shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;
#include "res://shaders/prologue/dress.gdshaderinc"
uniform float fuzz = 0.35;
uniform float veil = 0.0;
uniform float clock = 0.0;
uniform float spirit = 0.0; // 1: a person made of light, brightest within and soft at the edge
varying float part; varying vec3 rest;
void vertex() { part = COLOR.g; rest = VERTEX; }
void fragment() {
	vec4 n = texture(noise, rest.xy * 2.3 + rest.z), k = texture(noise, vec2(rest.x + rest.z, rest.y) * 9.0);
	vec3 col = cloth; float r = 0.86;
	if (part > 0.12) { col = legs; }
	if (part > 0.38) { col = skin; r = 0.85; }
	if (part > 0.68) { col = vec3(0.016, 0.010, 0.007); r = 0.45; }
	if (part > 0.83) { col = vec3(0.02); r = 0.4; }
	float nv = clamp(dot(NORMAL, VIEW), 0.0, 1.0), fz = pow(1.0 - nv, 2.6);
	ALBEDO = col * (0.75 + 0.5 * n.r) * (0.85 + 0.3 * k.a); ROUGHNESS = r; SPECULAR = part > 0.38 && part < 0.6 ? 0.12 : 0.3; RIM = fuzz; RIM_TINT = 0.4;
	EMISSION = inside_color * lit_from_inside * mix(0.25 + 1.6 * fz, 1.15, blank) * (part > 0.38 && part < 0.68 ? 1.5 : 1.0);
	if (spirit > 0.0) { float w = texture(noise, vec2(rest.x + rest.z, rest.y * 0.35 - clock * 0.12) * 0.9).g; EMISSION = mix(EMISSION, inside_color * (0.40 + 2.5 * smoothstep(0.05, 0.95, nv)) * (0.75 + 0.5 * w), spirit); ALBEDO *= 1.0 - 0.7 * spirit; RIM *= 1.0 - spirit; }
}
