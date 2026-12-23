shader_type spatial;
render_mode unshaded, shadows_disabled, cull_back;
// Hundreds of small amber windows as one pattern. UV counts cells. The ship is thinking: runs of cells wake, dim and pass a thought on.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
uniform float energy = 1.0;
instance uniform float seed : instance_index(3) = 0.0;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec2 id = floor(UV), f = fract(UV); float s = seed + floor(wp.y * 0.25) * 3.7;
	// lit in runs: five to ten cells, a gap, three more
	float run = 0.58 * hzn(id.x * 0.23 + s * 17.3 + id.y * 5.1) + 0.42 * hzn(id.y * 0.29 + s * 9.1 + floor(id.x * 0.2) * 3.3), here = hz2(id + s * 13.0);
	float slow = hzn(TIME * 0.07 + hz1(floor(id.x * 0.125) + s) * 50.0 + id.y);
	float on = smoothstep(0.47, 0.54, run + (slow - 0.5) * 0.22) * step(0.20, here);
	// a thought climbs the tower now and then
	float wave = pow(max(0.0, sin(wp.y * 0.16 - TIME * 0.55 + s * 2.1)), 14.0);
	float beat = 0.86 + 0.14 * sin(TIME * (0.7 + here * 2.6) + here * 40.0); if (here > 0.93) beat *= 0.35 + 0.65 * step(0.25, fract(TIME * (0.21 + here * 0.3) + here * 9.0));
	float bright = (0.45 + 0.95 * hz1(here * 7.7 + id.y)) * beat * (1.0 + wave * 0.9);
	// one cell: glass in a frame, brightest where its own lamp sits
	vec2 e = abs(f - 0.5) * 2.0; vec2 fw = fwidth(UV); float cell = (1.0 - smoothstep(0.72, 0.72 + max(fw.x * 2.0, 0.05), e.x)) * (1.0 - smoothstep(0.64, 0.64 + max(fw.y * 2.0, 0.06), e.y)); float inner = 0.62 + 0.55 * (1.0 - e.x * e.x) * (0.5 + 0.5 * f.y);
	float far = smoothstep(0.35, 0.95, max(fw.x, fw.y)); float lit = mix(cell * inner * on * bright, 0.24 * smoothstep(0.38, 0.62, hzn(id.x * 0.08 + s * 17.3)) , far);
	vec3 v = normalize(CAMERA_POSITION_WORLD - wp), n = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); float fr = 0.05 + 0.6 * pow(1.0 - clamp(dot(n, v), 0.0, 1.0), 5.0);
	vec3 c = mix(vec3(1.30, 0.345, 0.016), vec3(1.95, 0.70, 0.085), clamp(lit * 0.8 - 0.35, 0.0, 1.0)) * lit * energy + vec3(0.0075, 0.0060, 0.0050) * cell + stacks_mirror(reflect(-v, n), 0.2) * fr * cell * 0.35 + vec3(0.004);
	vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); ALBEDO = c * pow(1.0 - hz.a, 0.8) + hz.rgb * hz.a;
}
