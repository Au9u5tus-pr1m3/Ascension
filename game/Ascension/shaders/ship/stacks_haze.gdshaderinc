// The air of the Stacks. Every surface in the hollows takes its distance from here, so towers, walks and glass sink into the same haze.
uniform float haze_far = 38.0;                                     // metres at which two thirds of a thing is lost
uniform vec3 haze_low = vec3(0.0170, 0.0212, 0.0245);
uniform vec3 haze_mid = vec3(0.0245, 0.0325, 0.0395);
uniform vec3 haze_top = vec3(0.0440, 0.0670, 0.0890);
uniform float haze_gain = 1.0;

vec3 haze_colour(float y) {
	float t = clamp(y / 36.0, -1.0, 1.0), s = abs(t); s = s * s * (3.0 - 2.0 * s);
	return mix(haze_mid, t > 0.0 ? haze_top : haze_low, s) * haze_gain;
}
// colour and amount of haze between the eye and a point
vec4 haze_to(vec3 p, vec3 eye) {
	float l = distance(p, eye), a = 1.0 - exp(-pow(l / haze_far, 1.35));
	return vec4(haze_colour(eye.y * 0.35 + p.y * 0.65) * (0.80 + 0.62 * a), a);
}
// what a smooth surface mirrors here: pale haze overhead, dark below, a warm line of windows all round
vec3 stacks_mirror(vec3 r, float rough) {
	vec3 up = mix(vec3(0.030, 0.040, 0.050), vec3(0.135, 0.205, 0.275), smoothstep(-0.1, 1.0, r.y));
	vec3 c = mix(vec3(0.008, 0.009, 0.010), up, smoothstep(-0.35 - rough * 0.5, 0.25 + rough * 0.5, r.y));
	float a = atan(r.x, r.z); float w = smoothstep(0.55, 1.0, sin(a * 5.0 + 1.3) * 0.5 + sin(a * 13.0) * 0.3 + 0.35);
	return c + vec3(0.30, 0.135, 0.035) * w * exp(-pow((r.y + 0.06) / (0.10 + rough * 0.35), 2.0)) * (1.0 - rough * 0.6);
}
float hz1(float n) { return fract(sin(n * 91.345) * 47453.5453); }
float hz2(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float hzn(float x) { float i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(hz1(i), hz1(i + 1.0), f); }
