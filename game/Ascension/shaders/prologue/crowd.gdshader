shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;
#include "res://shaders/prologue/dress.gdshaderinc"
// Skinning for crowds. INSTANCE_CUSTOM: first frame, frame count, phase, turns a second. COLOR as in figure.gdshader.
uniform sampler2D bones : filter_nearest, repeat_disable;
uniform float clock = 0.0;
varying float part; varying float seed; varying vec3 rest; varying float open; varying float worn;
vec4 row(int b, int r, int f) { return texelFetch(bones, ivec2(b * 3 + r, f), 0); }
void vertex() {
	float n = max(INSTANCE_CUSTOM.y, 1.0); float fr = fract(INSTANCE_CUSTOM.z + clock * INSTANCE_CUSTOM.w) * n; int s = int(INSTANCE_CUSTOM.x + 0.5);
	int f0 = s + int(fr), f1 = s + int(mod(floor(fr) + 1.0, n)); float k = fract(fr);
	vec4 a = vec4(0.0), b = vec4(0.0), c = vec4(0.0); ivec4 bi = ivec4(CUSTOM0 + 0.5);
	for (int i = 0; i < 4; i++) { float w = CUSTOM1[i]; if (w > 0.003) { a += mix(row(bi[i], 0, f0), row(bi[i], 0, f1), k) * w; b += mix(row(bi[i], 1, f0), row(bi[i], 1, f1), k) * w; c += mix(row(bi[i], 2, f0), row(bi[i], 2, f1), k) * w; } }
	rest = VERTEX; vec4 v = vec4(VERTEX, 1.0); VERTEX = vec3(dot(a, v), dot(b, v), dot(c, v)); NORMAL = normalize(vec3(dot(a.xyz, NORMAL), dot(b.xyz, NORMAL), dot(c.xyz, NORMAL)));
	part = COLOR.g; open = COLOR.r; worn = COLOR.a; seed = fract(sin(float(INSTANCE_ID) * 12.9898 + INSTANCE_CUSTOM.z * 7.1) * 43758.5453);
}
void fragment() {
	vec4 n = texture(noise, rest.xy * 1.7 + seed * 3.0); vec3 t = 1.0 + (fract(vec3(seed * 7.3, seed * 13.7, seed * 29.1)) - 0.5) * vec3(0.8, 0.6, 0.8) * tint_vary;
	vec3 col = cloth * t * (0.6 + 0.9 * fract(seed * 5.3) * tint_vary + 0.4 * (1.0 - tint_vary)) * (0.84 + 0.32 * worn); float r = 0.84; float sp = 0.26;
	if (part > 0.12) { col = legs * (0.7 + 0.6 * fract(seed * 11.0)) * (0.84 + 0.32 * worn); }
	if (part > 0.38) { col = skin; r = 0.58; sp = 0.4; }
	if (part > 0.55) { col = vec3(0.012); r = 0.07; sp = 0.5; }
	if (part > 0.68) { col = vec3(0.020, 0.014, 0.010) * (0.6 + fract(seed * 17.0) * 2.0) * (0.7 + 0.6 * worn); r = 0.52; sp = 0.35; }
	if (part > 0.83) { col = vec3(0.018); r = 0.45; }
	if (part > 0.95) { col = hard; r = 0.40; sp = 0.5; }
	col *= (0.75 + 0.5 * n.r) * mix(0.60, 1.0, open); r = mix(r, r * 0.72, wet * (0.55 + 0.45 * n.b));
	ALBEDO = col; ROUGHNESS = clamp(r + (n.a - 0.5) * 0.15, 0.05, 1.0); SPECULAR = sp * mix(0.35, 1.0, open); AO = open; AO_LIGHT_AFFECT = 0.4;
	float fz = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0); RIM = part < 0.38 ? 0.3 : 0.0; RIM_TINT = 0.3;
	EMISSION = inside_color * lit_from_inside * (0.35 + 1.4 * fz);
}
