shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/prologue/tri.gdshaderinc"
// Board-marked concrete: planks, tie holes, water runs down from every ledge.
uniform vec3 base : source_color = vec3(0.23, 0.225, 0.215); uniform float board = 0.32; uniform float wet = 0.0; uniform float scale = 1.0; uniform float runs = 1.0; uniform float rough = 0.88; uniform vec3 run_tint : source_color = vec3(0.05, 0.045, 0.04);
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize(mat3(MODEL_MATRIX) * NORMAL); }
void fragment() {
	vec3 n = normalize(wn), w = weights(n), p = wp * scale; float along = abs(n.x) > abs(n.z) ? p.z : p.x; float up = 1.0 - smoothstep(0.55, 0.85, abs(n.y));
	vec4 a = tri(noise, p * 0.11, w), b = tri(noise, p * 0.83 + 0.3, w), f = tri(noise, p * 3.1, w); float bi = floor(p.y / board), by = fract(p.y / board); float br = fract(sin(bi * 41.3 + floor(along / 3.1) * 7.7) * 437.5); float seam = (1.0 - smoothstep(0.0, 0.05, min(by, 1.0 - by))) * up; float gr = texture(noise, vec2(along * 0.16 + br * 5.0, p.y * 3.4)).a; vec2 hq = vec2(fract(along / 1.55) - 0.5, fract(p.y / (board * 4.0)) - 0.5) * vec2(1.55, board * 4.0); float hole = (1.0 - smoothstep(0.022, 0.032, length(hq))) * up;
	float run = smoothstep(0.42, 0.85, texture(noise, vec2(along * 0.42, p.y * 0.018)).r) * (0.5 + 0.5 * texture(noise, vec2(along * 2.3, p.y * 0.03)).a) * up * runs; vec3 c = base * (0.70 + 0.55 * a.r) * (0.86 + 0.26 * br * up) * (0.86 + 0.28 * mix(b.r, gr, up)); c = mix(c, run_tint * (0.6 + 0.8 * b.r), clamp(run * 0.85, 0.0, 0.9)); c *= 1.0 - 0.55 * seam; c *= 1.0 - 0.8 * hole; c += COLOR.g * vec3(0.05) * smoothstep(0.4, 0.8, b.r);
	float wt = clamp(wet * (0.45 + 0.75 * run + 0.5 * smoothstep(0.4, 0.7, a.b)), 0.0, 1.0); c *= 1.0 - 0.45 * wt; float r = mix(rough + (f.a - 0.5) * 0.2, 0.22, wt);
	vec3 g = vec3(0.0); g.y += (by < 0.5 ? -1.0 : 1.0) * seam * 0.45; vec3 bump = (tri(noise, p * 0.83 + 0.31, w).rgb - b.rgb) * 9.0 + (tri(noise, p * 3.1 + 0.02, w).rgb - f.rgb) * 1.5; NORMAL = normalize((VIEW_MATRIX * vec4(normalize(n + bump * 0.30 * (1.0 - 0.6 * wt) + g), 0.0)).xyz);
	ALBEDO = c; ROUGHNESS = clamp(r, 0.08, 1.0); SPECULAR = 0.5; AO = COLOR.r * (1.0 - 0.5 * hole);
}
