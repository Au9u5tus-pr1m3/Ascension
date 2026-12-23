shader_type spatial;
render_mode unshaded, shadows_disabled;
// Hot metal and burning throats: dull when idle, white-blue or orange when driven.
uniform vec3 cold : source_color = vec3(1.0, 0.36, 0.10);
uniform vec3 hot : source_color = vec3(0.45, 0.72, 1.0);
uniform float idle = 0.4;
uniform float peak = 16.0;
uniform float level = 0.0;
uniform float swim = 1.0;
varying vec3 lp;
void vertex() { lp = VERTEX; }
void fragment() {
	float f = 1.0 + swim * level * (0.10 * sin(TIME * 37.0 + lp.x * 2.0) + 0.08 * sin(TIME * 23.0 + lp.y * 3.0));
	float r = 0.55 + 0.45 * COLOR.b;
	vec3 c = mix(cold * idle * r, hot * peak * f, smoothstep(0.0, 1.0, level));
	c += vec3(1.0, 0.95, 0.9) * smoothstep(0.5, 1.0, level) * peak * 0.35 * f;
	ALBEDO = c;
}
