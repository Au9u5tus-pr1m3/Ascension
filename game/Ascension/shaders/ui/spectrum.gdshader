shader_type canvas_item;
// Starlight spread into colour, with the gaps that elements leave in it. x runs from 380 to 780 nanometres.
uniform vec4 gaps[24];      // x = nanometres, y = depth, z = width, w = 1 when used
uniform float signal = 0.5; // 0 noise, 1 clean
uniform float reveal = 1.0; // sweeps in from the left
uniform float seed = 1.0;
uniform float dim = 1.0;
float h(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233)) + seed) * 43758.5453); }
// Colours a spectroscope shows: narrow blue, soft green, a slim band of yellow, a long red.
vec3 bump(float l, float c, float w) { return vec3(exp(-pow((l - c) / w, 2.0))); }
vec3 wave(float l) {
	vec3 c = vec3(0.0);
	c += vec3(0.42, 0.10, 0.95) * bump(l, 405.0, 24.0) * 0.75;
	c += vec3(0.10, 0.22, 1.00) * bump(l, 448.0, 26.0);
	c += vec3(0.04, 0.62, 0.95) * bump(l, 487.0, 17.0) * 0.9;
	c += vec3(0.10, 0.86, 0.36) * bump(l, 523.0, 26.0) * 0.95;
	c += vec3(0.78, 0.86, 0.12) * bump(l, 567.0, 18.0) * 0.95;
	c += vec3(1.00, 0.60, 0.10) * bump(l, 596.0, 18.0);
	c += vec3(1.00, 0.24, 0.07) * bump(l, 634.0, 30.0) * 1.1;
	c += vec3(0.78, 0.05, 0.05) * bump(l, 692.0, 46.0);
	c += vec3(0.34, 0.01, 0.03) * bump(l, 755.0, 34.0) * 0.7;
	return c;
}
void fragment() {
	float l = mix(380.0, 780.0, UV.x); vec3 c = wave(l);
	float body = exp(-pow((l - 640.0) / 260.0, 2.0)) * 0.95 + 0.16; c *= body;
	float cut = 1.0;
	for (int i = 0; i < 24; i++) { if (gaps[i].w < 0.5) continue; float seen = smoothstep(1.0 - signal - 0.25, 1.0 - signal + 0.15, gaps[i].y); cut *= 1.0 - gaps[i].y * seen * exp(-pow((l - gaps[i].x) / gaps[i].z, 2.0)); }
	float n = h(vec2(floor(UV.x * 1400.0), floor(TIME * 14.0))); float n2 = h(vec2(floor(UV.x * 420.0), 3.0));
	c *= cut * (1.0 - (1.0 - signal) * 0.55 * n) * (1.0 - (1.0 - signal) * 0.3 * n2);
	float grain = 0.94 + 0.06 * h(floor(UV * vec2(1400.0, 60.0)));
	float edge = smoothstep(0.0, 0.10, UV.y) * smoothstep(1.0, 0.90, UV.y); float sweep = smoothstep(reveal + 0.001, reveal - 0.01, UV.x);
	float head = exp(-pow((UV.x - reveal) * 90.0, 2.0)) * step(reveal, 0.999);
	COLOR = vec4(c * 1.25 * grain * dim * sweep + vec3(1.0, 0.75, 0.45) * head, edge * max(sweep, head) * 0.96);
}
