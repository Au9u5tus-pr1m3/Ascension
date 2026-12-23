shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/prologue/tri.gdshaderinc"
uniform vec3 base : source_color = vec3(0.045, 0.047, 0.050); uniform float tile = 0.6; uniform float gloss = 0.14; uniform float vents = 0.18;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = vec3(0.0, 1.0, 0.0); }
void fragment() {
	vec2 p = wp.xz, c = floor(p / tile), f = (fract(p / tile) - 0.5) * tile; float h = fract(sin(dot(c, vec2(12.98, 78.23))) * 43758.5), e = tile * 0.5 - max(abs(f.x), abs(f.y)); float w = fwidth(p.x) + fwidth(p.y); float j = 1.0 - smoothstep(0.002, 0.005 + w, e); vec4 a = texture(noise, p * 0.23), b = texture(noise, p * 2.3 + h * 3.0); float vent = step(h, vents) * step(0.05, e); vec2 s = abs(fract(p * vec2(9.0, 46.0)) - 0.5); float slot = vent * (1.0 - smoothstep(0.24, 0.24 + w * 30.0, s.y)) * step(s.x, 0.42); slot = mix(slot, 0.42 * vent, smoothstep(0.004, 0.016, w));
	vec3 col = base * (0.7 + 0.5 * h) * (0.75 + 0.5 * a.r); float sc = smoothstep(0.55, 0.95, texture(noise, p * vec2(0.8, 0.25)).a) * 0.4; col = mix(col, vec3(0.002), clamp(j * 0.9 + slot, 0.0, 1.0)); vec2 g = (vec2(h, fract(h * 17.0)) - 0.5) * 0.012 + (b.ra - 0.5) * 0.018; float bev = smoothstep(0.012, 0.0, e) * (1.0 - j); g += sign(f) * bev * 0.25 * step(vec2(tile * 0.5 - 0.012), abs(f));
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3(g.x, 1.0, g.y)), 0.0)).xyz); ALBEDO = col; ROUGHNESS = clamp(gloss + 0.20 * a.b * a.r + 0.25 * sc + 0.5 * slot, 0.04, 1.0); METALLIC = 0.1; SPECULAR = 0.65;
}
