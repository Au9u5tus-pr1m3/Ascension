shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/prologue/tri.gdshaderinc"
uniform vec3 base : source_color = vec3(0.028, 0.029, 0.032); uniform float puddles = 0.55; uniform float rain = 1.0; uniform float clock = 0.0; uniform float lanes = 1.0; uniform float lane_gap = 4.0; uniform float slabs = 0.0; uniform float glossy = 0.05;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = vec3(0.0, 1.0, 0.0); }
vec2 ripple(vec2 p, float t) { vec2 g = vec2(0.0); for (int k = 0; k < 2; k++) { vec2 q = p * (k == 0 ? 2.6 : 4.1) + float(k) * 7.7; vec2 c = floor(q), f = fract(q) - 0.5; vec3 h = fract(sin(vec3(dot(c, vec2(12.9, 78.2)), dot(c, vec2(39.3, 11.1)), dot(c, vec2(73.1, 52.2)))) * 43758.5); vec2 d = f - (h.xy - 0.5) * 0.55; float r = length(d), l = fract(t * 1.35 + h.z); float w = sin((r - l * 0.42) * 62.0) * exp(-abs(r - l * 0.42) * 26.0) * (1.0 - l) * step(r, 0.46); g += d / max(r, 0.02) * w; } return g; }
void fragment() {
	vec2 p = wp.xz; vec4 a = texture(noise, p * 0.035), b = texture(noise, p * 0.21 + 0.4), f = texture(noise, p * 1.9), t = texture(noise, p * 7.0); float pud = smoothstep(0.62 - puddles * 0.38, 0.80 - puddles * 0.34, a.r * 0.75 + b.r * 0.32); vec3 c = base * (0.65 + 0.7 * b.r) * (0.75 + 0.5 * t.a); float r = mix(0.52 + 0.2 * f.a, 0.30, 0.6);
	float crack = smoothstep(0.93, 0.985, texture(noise, p * 0.13).g); c *= 1.0 - 0.6 * crack;
	if (lanes > 0.5) { float lx = abs(fract(p.x / lane_gap + 0.5) - 0.5) * lane_gap; float dash = step(fract(p.y / 6.0), 0.5); float m = (1.0 - smoothstep(0.055, 0.075, lx)) * dash; m = max(m, 1.0 - smoothstep(0.055, 0.075, abs(abs(p.x) - 7.3))); m *= smoothstep(0.30, 0.62, f.r * 0.6 + b.a * 0.5); c = mix(c, vec3(0.42, 0.41, 0.38), m * 0.75); }
	if (slabs > 0.0) { vec2 s = abs(fract(p / slabs) - 0.5) * slabs; float j = smoothstep(slabs * 0.5 - 0.016, slabs * 0.5 - 0.006, max(s.x, s.y)); c = mix(vec3(0.10, 0.099, 0.095) * (0.6 + 0.7 * b.r) * (0.8 + 0.4 * fract(sin(dot(floor(p / slabs), vec2(12.98, 78.2))) * 4375.5)), vec3(0.012), j); r += 0.05; }
	vec2 g = (vec2(texture(noise, p * 1.9 + vec2(0.01, 0.0)).r, texture(noise, p * 1.9 + vec2(0.0, 0.01)).r) - f.r) * 3.0 * (1.0 - pud); g += ripple(p, clock) * rain * (0.06 + 0.30 * pud); g += (texture(noise, p * 0.9 + clock * 0.05).ra - 0.5) * 0.02 * pud;
	c *= 1.0 - 0.55 * pud; r = mix(r, glossy, pud); NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3(-g.x, 1.0, -g.y)), 0.0)).xyz); ALBEDO = c; ROUGHNESS = clamp(r, 0.03, 1.0); SPECULAR = 0.6; METALLIC = 0.0;
}
