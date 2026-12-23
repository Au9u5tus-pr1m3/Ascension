shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, diffuse_burley, specular_schlick_ggx, shadows_disabled;
// A clear swimmer. UV.x: 0 body, 1 rim of the veil. UV.y: 0 head, 1 tail, beyond that the threads it trails.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform vec3 clear_col : source_color = vec3(0.55, 0.78, 0.42);
uniform vec3 heart : source_color = vec3(1.0, 0.62, 0.22);
instance uniform float phase = 0.0;
instance uniform float beat = 1.0;     // how hard it is swimming
varying float v; varying float s; varying float mark; varying float power;
void vertex() {
	v = UV.x; s = UV.y; mark = COLOR.g; float w = TIME * 5.2 + phase; float stroke = sin(w - s * 3.6);
	float up = stroke * 0.34 * pow(v, 1.35) * beat + sin(w - s * 3.0) * 0.035 * s * beat; float tail = max(s - 0.96, 0.0); VERTEX.y += up + sin(w * 0.62 - s * 5.5) * 0.16 * tail; VERTEX.x *= mix(1.0, 0.86 + 0.14 * cos(w - s * 3.6), v); VERTEX.x += cos(w * 0.5 - s * 4.5) * 0.10 * tail; power = 0.5 + 0.5 * sin(TIME * 2.1 + phase);
}
void fragment() {
	float ndv = abs(dot(NORMAL, VIEW)); float rim = pow(1.0 - ndv, 2.0); float body = 1.0 - step(0.001, v); float gut = body * mark;
	vec3 col = mix(clear_col, vec3(0.9, 1.0, 0.75), mark * 0.5); ALBEDO = col * 0.35; ROUGHNESS = 0.22; SPECULAR = 0.35; BACKLIGHT = clear_col;
	EMISSION = clear_col * (0.04 + 0.40 * rim + 0.42 * mark * (1.0 - body)) + heart * gut * (0.7 + 1.2 * power);
	ALPHA = clamp(0.12 + rim * 0.60 + mark * 0.50 + body * 0.16 + step(1.0, s) * 0.3, 0.0, 1.0);
}
