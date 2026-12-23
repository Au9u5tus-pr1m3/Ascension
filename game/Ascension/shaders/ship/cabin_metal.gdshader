shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// metal.gdshader for Noah's room: the same worn paint and bronze, plus the light that lies on the model.
#include "res://shaders/ship/cabin_room.gdshaderinc"
uniform vec3 base : source_color = vec3(0.3); uniform float metal = 0.0; uniform float rough = 0.5; uniform float scratch = 0.5; uniform float grime = 0.5; uniform float wear = 1.0;
uniform vec3 wear_color : source_color = vec3(0.5); uniform float wear_metal = 1.0; uniform float wear_rough = 0.3; uniform float scale = 1.0; uniform float bump = 0.6; uniform float brushed = 0.0; uniform float cast_ = 0.05; uniform float vary = 0.12; uniform float slab = 0.0; uniform float gleam = 0.5;
uniform sampler2D tex_cast_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
void vertex() { CARRY }
void fragment() {
	vec3 n = normalize(ln), f3 = facing(n), w = counts(f3); vec3 off = vec3(COLOR.b * 7.3, COLOR.b * 3.1, COLOR.b * 5.7), p = lp * scale + off;
	vec4 big = tri(tex_masks, p * 0.33, w), fine = tri(tex_masks, p * 1.35, w); vec3 g = tri_n(tex_scratch_n, p * 1.35, w) * bump * (0.10 + 0.20 * scratch) + tri_n(tex_cast_n, lp * 9.0 + off, w) * cast_ * 0.6; float streak = 0.5;
	if (brushed > 0.0) { vec4 s = texture(tex_masks, vec2(dot(p, f3.yzx) * 0.12, dot(p, f3.zxy) * 5.0)); streak = s.a; g += (s.a - 0.5) * brushed * 0.22 * f3.zxy; }
	float edge = COLOR.g * smoothstep(0.26, 0.56, big.r * 0.55 + fine.r * 0.55), chip = smoothstep(0.71, 0.76, fine.b * 0.72 + big.b * 0.28) * smoothstep(0.35, 0.75, big.r), sc = smoothstep(0.35, 0.85, fine.g) * scratch; float wr = clamp((edge + chip * 0.45) * wear + sc * 0.30 * max(wear, 0.4), 0.0, 1.0);
	vec3 col = base * (1.0 + (COLOR.b - 0.5) * 2.0 * vary + (big.r - 0.5) * 0.18 + (fine.r - 0.5) * 0.12); if (brushed > 0.0) col *= 0.84 + 0.32 * streak; col = mix(col, wear_color, wr);
	float m = mix(metal, wear_metal, wr), r = mix(rough + (big.r - 0.5) * 0.20 + (fine.b - 0.5) * 0.12 + (streak - 0.5) * 0.10, wear_rough, wr);
	float dirt = clamp((1.0 - COLOR.r) * 1.15 + (0.52 - big.r) * 0.26 + (0.45 - fine.r) * 0.10, 0.0, 1.0) * grime * (1.0 - wr * 0.6); col = mix(col, col * vec3(0.30, 0.245, 0.19), dirt); r = mix(r, 0.88, dirt * 0.65); m *= 1.0 - dirt * 0.45;
	if (slab > 0.0) { r += smoothstep(0.45, 0.8, big.b) * 0.10 - smoothstep(0.55, 0.9, big.r) * 0.10; col *= 0.9 + 0.25 * big.a; }      // the floor: polished where he walks
	vec3 nl = normalize(n + g), nw = normalize(mat3(MODEL_MATRIX) * nl); NORMAL = normalize((VIEW_MATRIX * vec4(nw, 0.0)).xyz); ALBEDO = col; METALLIC = clamp(m, 0.0, 1.0); ROUGHNESS = clamp(r, 0.06, 1.0); SPECULAR = 0.5; AO = mix(1.0, COLOR.r, 0.95); AO_LIGHT_AFFECT = 0.45;
	EMISSION = col * room_light(nw, 1.2) * mix(1.0, gleam, METALLIC);
}
