shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/prologue/dress.gdshaderinc"
// Skinning for crowds. INSTANCE_CUSTOM: first frame, frame count, phase, cycles a second.
uniform sampler2D bones : filter_nearest, repeat_disable;
uniform float clock = 0.0;
varying float part; varying float seed; varying vec3 rest;
vec4 row(int b, int r, int f) { return texelFetch(bones, ivec2(b * 3 + r, f), 0); }
void vertex() {
	float n = max(INSTANCE_CUSTOM.y, 1.0); float fr = fract(INSTANCE_CUSTOM.z + clock * INSTANCE_CUSTOM.w) * n; int s = int(INSTANCE_CUSTOM.x + 0.5);
	int f0 = s + int(fr), f1 = s + int(mod(floor(fr) + 1.0, n)); float k = fract(fr);
	vec4 a = vec4(0.0), b = vec4(0.0), c = vec4(0.0); ivec4 bi = ivec4(CUSTOM0 + 0.5);
	for (int i = 0; i < 4; i++) { float w = CUSTOM1[i]; if (w > 0.003) { a += mix(row(bi[i], 0, f0), row(bi[i], 0, f1), k) * w; b += mix(row(bi[i], 1, f0), row(bi[i], 1, f1), k) * w; c += mix(row(bi[i], 2, f0), row(bi[i], 2, f1), k) * w; } }
	rest = VERTEX; vec4 v = vec4(VERTEX, 1.0); VERTEX = vec3(dot(a, v), dot(b, v), dot(c, v)); NORMAL = normalize(vec3(dot(a.xyz, NORMAL), dot(b.xyz, NORMAL), dot(c.xyz, NORMAL)));
	part = COLOR.g; seed = fract(sin(float(INSTANCE_ID) * 12.9898 + INSTANCE_CUSTOM.z * 7.1) * 43758.5453);
}
void fragment() {
	vec4 n = texture(noise, rest.xy * 1.7 + seed * 3.0); vec3 t = 1.0 + (fract(vec3(seed * 7.3, seed * 13.7, seed * 29.1)) - 0.5) * vec3(0.8, 0.6, 0.8) * tint_vary;
	vec3 col = cloth * t * (0.6 + 0.9 * fract(seed * 5.3) * tint_vary + 0.4 * (1.0 - tint_vary)); float r = 0.82; float m = 0.0;
	if (part > 0.12) { col = legs * (0.7 + 0.6 * fract(seed * 11.0)); }
	if (part > 0.38) { col = skin; r = 0.95; }
	if (part > 0.55) { col = vec3(0.012); r = 0.08; }
	if (part > 0.68) { col = vec3(0.018, 0.014, 0.011) * (1.0 + fract(seed * 17.0) * 2.0); r = 0.95; }
	if (part > 0.83) { col = vec3(0.02); r = 0.45; }
	if (part > 0.95) { col = hard; r = 0.42; }
	col *= 0.7 + 0.6 * n.r; r = mix(r, r * 0.74, wet * (0.55 + 0.45 * n.b));
	ALBEDO = col; ROUGHNESS = clamp(r + (n.a - 0.5) * 0.15, 0.05, 1.0); METALLIC = m; SPECULAR = part > 0.55 ? 0.5 : 0.28;
	float fz = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0); RIM = 0.35; RIM_TINT = 0.2;
	EMISSION = inside_color * lit_from_inside * (0.35 + 1.4 * fz);
}
