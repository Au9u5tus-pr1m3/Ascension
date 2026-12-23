shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/prologue/tri.gdshaderinc"
// Large rusted, painted or clad steel seen from a distance.
uniform vec3 paint : source_color = vec3(0.25, 0.25, 0.24); uniform vec3 rust : source_color = vec3(0.16, 0.055, 0.020); uniform float rusty = 0.4; uniform float scale = 0.2; uniform float rough = 0.55; uniform float metal = 0.2; uniform float panel = 0.0; uniform float runs = 1.0; uniform vec3 low_paint : source_color = vec3(0.12, 0.03, 0.02); uniform float waterline = -1e6; uniform float local_space = 1.0;
varying vec3 lp;
void vertex() { lp = VERTEX; wp = mix((MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz, VERTEX, local_space); wn = mix(normalize(mat3(MODEL_MATRIX) * NORMAL), NORMAL, local_space); }
void fragment() {
	vec3 n = normalize(wn), w = weights(n), p = wp * scale; vec4 a = tri(noise, p * 0.35, w), b = tri(noise, p * 1.9, w), f = tri(noise, p * 9.0, w); float al = abs(n.x) > abs(n.z) ? wp.z : wp.x; float run = texture(noise, vec2(al * scale * 1.6, wp.y * scale * 0.08)).r * (1.0 - smoothstep(0.6, 0.9, abs(n.y))) * runs; float r = smoothstep(0.62 - rusty * 0.45, 0.80 - rusty * 0.35, a.r * 0.45 + b.r * 0.35 + run * 0.38 + COLOR.g * 0.25); vec3 c = mix(paint, low_paint, step(lp.y, waterline)) * (0.75 + 0.45 * a.r) * (0.9 + 0.2 * f.a); vec3 rc = mix(rust, rust * vec3(2.6, 2.4, 2.0), b.g * b.g) * (0.55 + 0.9 * f.r); c = mix(c, rc, r); if (panel > 0.0) { float s = abs(fract(al / panel) - 0.5) * panel; c *= 0.80 + 0.2 * smoothstep(0.0, 0.10, panel * 0.5 - s); c *= 0.92 + 0.16 * fract(sin(floor(al / panel) * 37.7) * 437.5); }
	vec3 g = (tri(noise, p * 1.9 + 0.01, w).rgb - b.rgb) * 2.5 * r + (tri(noise, p * 9.0 + 0.02, w).rgb - f.rgb) * 0.7; NORMAL = normalize((VIEW_MATRIX * vec4(normalize(n + g), 0.0)).xyz); ALBEDO = c; METALLIC = metal * (1.0 - r); ROUGHNESS = clamp(mix(rough + (f.r - 0.5) * 0.2, 0.92, r), 0.1, 1.0); SPECULAR = 0.45;
}
