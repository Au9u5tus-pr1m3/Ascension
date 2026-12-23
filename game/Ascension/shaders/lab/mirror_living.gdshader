shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// The dark glass in the table, with the living world standing on its head in it.
#define LIVING
#define T_LIVING
#include "res://shaders/space/worlds.gdshaderinc"
#include "res://shaders/lab/globe.gdshaderinc"
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; lp = VERTEX; }
void fragment() {
	vec3 v = normalize(wp - CAMERA_POSITION_WORLD); vec4 a = texture(tex_masks, lp.xz * 0.9), b = texture(tex_masks, lp.xz * 3.1 + 0.3); float smudge = smoothstep(0.42, 0.9, a.r) * 0.6 + b.g * 0.4;
	vec3 n = normalize(vec3((a.r - 0.5) * 0.006 + (b.b - 0.5) * 0.003, 1.0, (a.b - 0.5) * 0.006)), rd = reflect(v, n); float nv = clamp(dot(-v, n), 0.0, 1.0), far = length(wp - CAMERA_POSITION_WORLD);
	float px = 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y) * (1.6 + far / max(length(middle - wp), 0.1)) * (1.4 + smudge * 2.0);
	vec4 w = whole_world((middle - wp) / radius, world_turn, rd, star, px, false); float f = mix(0.20, 0.92, pow(1.0 - nv, 3.0)) * (1.0 - 0.45 * smudge);
	ALBEDO = vec3(0.0055, 0.0060, 0.0072) + smudge * 0.004; METALLIC = 0.0; SPECULAR = 0.6; ROUGHNESS = 0.05 + smudge * 0.16; EMISSION = min(w.rgb * bright * f, vec3(12.0));
}
