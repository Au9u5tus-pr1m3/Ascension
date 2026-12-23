shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/prologue/tri.gdshaderinc"
uniform vec3 base : source_color = vec3(0.05, 0.048, 0.05); uniform vec3 warm : source_color = vec3(1.0, 0.62, 0.30); uniform float energy = 2.5; uniform float lit = 0.35; uniform float floor_h = 3.4; uniform float bay = 1.6; varying flat float sd;
void vertex() { wp = VERTEX; wn = NORMAL; sd = fract(sin(dot(MODEL_MATRIX[3].xz, vec2(12.98, 78.2))) * 437.58); }
void fragment() {
	vec3 n = normalize(wn); float al = abs(n.x) > abs(n.z) ? wp.z + 100.0 * sign(n.x) : wp.x + 300.0 * sign(n.z); vec2 g = vec2(al / bay, wp.y / floor_h), c = floor(g), f = fract(g); float h = fract(sin(dot(c + sd * 91.0, vec2(12.9898, 78.233))) * 43758.5453), h2 = fract(h * 91.7); float fl = fract(sin(c.y * 7.1 + sd * 50.0) * 437.5); float side = 1.0 - step(0.6, abs(n.y)); float pane = step(0.10, f.x) * step(f.x, 0.90) * step(0.28, f.y) * step(f.y, 0.88) * side; float on = step(1.0 - lit * (0.45 + 1.1 * fl), h);
	ALBEDO = mix(base * (0.6 + 0.8 * texture(noise, wp.xy * 0.02 + wp.z * 0.02).r), vec3(0.012, 0.013, 0.016), pane); ROUGHNESS = mix(0.8, 0.12, pane); SPECULAR = 0.6; EMISSION = mix(warm, vec3(0.65, 0.8, 1.0), step(0.80, h2)) * pane * on * energy * (0.25 + h2);
}
