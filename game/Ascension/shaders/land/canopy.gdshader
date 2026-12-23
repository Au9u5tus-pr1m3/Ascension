shader_type spatial;
render_mode blend_mix, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, unshaded;
// The lander's window, from inside and out: clear, a little scratched, with whatever the way down throws at it: fire, cloud, rain, frost, dust.
#include "air.gdshaderinc"
uniform float fire = 0.0; uniform float cloud = 0.0; uniform float wet = 0.0; uniform float frost = 0.0; uniform float dust = 0.0; uniform float flow = 1.0; uniform vec3 shine = vec3(0.0); uniform vec3 hot = vec3(1.0, 0.36, 0.07); uniform sampler2D masks : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 o; varying vec3 n; varying vec3 w; varying vec3 e;
void vertex() { o = VERTEX; n = NORMAL; w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; e = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz; }
float drop(vec2 p, float t, out vec2 s) { vec2 i = floor(p), f = fract(p) - 0.5; float h = fract(sin(dot(i, vec2(12.9898, 78.233))) * 43758.5453), k = fract(h * 57.0 + t * (0.15 + 0.2 * h)); vec2 c = (vec2(h, fract(h * 31.0)) - 0.5) * 0.6; float r = 0.10 + 0.16 * fract(h * 91.0), d = length((f - c) * vec2(1.0, 0.75)); s = (f - c) / r; return ease(r, r * 0.72, d) * (1.0 - k) * step(0.35, fract(h * 17.0)); }
void fragment() {
	vec3 V = normalize(o - e), N = normalize(n); if (dot(N, V) > 0.0) N = -N; float f = pow(1.0 - abs(dot(N, V)), 4.0); vec2 q = abs(N.y) > 0.6 ? o.xz : abs(N.x) > 0.5 ? o.zy : o.xy; float t = land_clock * flow; vec4 m = texture(masks, q * 0.45);
	vec3 c = shine * (0.04 + 0.5 * f); float a = 0.02 + 0.10 * f; c += shine * 0.35 * m.r * 0.25; a += 0.03 * m.r;
	// fire: sheets that run back from the nose, white where they are thick
	if (fire > 0.001) {
		float back = -o.z; vec2 u = vec2(atan(o.x, o.y - 2.3) * 1.1, back * 0.35); vec4 n1 = texture(noise4, u * vec2(0.55, 0.28) + vec2(0.0, t * 1.05)), n2 = texture(noise4, u * vec2(1.7, 0.7) + vec2(0.13, t * 2.1)), n3 = texture(noise4, u * vec2(4.1, 1.3) + vec2(-0.2, t * 3.9)); float s = n1.r * 0.5 + n2.g * 0.32 + n3.r * 0.18, front_ = ease(1.8, 4.4, back);
		float k = ease(0.98 - fire * 0.80, 1.16 - fire * 0.42, s + 0.32 * front_), core = ease(0.45, 1.05, k * (0.65 + 0.55 * n2.b) + 0.25 * (fire - 0.5)); vec3 fc = mix(hot * 1.6, vec3(1.0, 0.80, 0.52) * 6.0, core * core); c = mix(c, fc * (0.35 + 1.5 * k), clamp(k * 1.2 + 0.25 * fire, 0.0, 1.0)); a = max(a, clamp(k * 1.05 + 0.42 * fire * fire, 0.0, 0.985)); c += hot * fire * 0.55; }
	// cloud: white going past, thick and thin
	if (cloud > 0.001) { vec2 u = q * 0.22 + vec2(0.0, t * 0.55); float k1 = texture(noise4, u).r * 0.6 + texture(noise4, u * 2.7 + vec2(0.3, t * 0.7)).g * 0.4, k = ease(1.0 - cloud * 1.15, 1.35 - cloud * 1.05, k1 + 0.15); vec3 L = sky_at(vec3(0.0, 1.0, 0.0)) * 0.9 + sky_at(normalize(vec3(land_star.x, 0.25, land_star.z))) * 0.42; float lum = max(dot(L, vec3(0.33)), 0.05); vec3 cc = mix(L, vec3(lum), 0.6) * (0.72 + 0.5 * k1); c = mix(c, cc, k * (1.0 - clamp(fire * 1.2, 0.0, 1.0))); a = max(a, k * mix(0.96, 1.0, ease(0.9, 1.0, cloud))); }
	if (wet > 0.001) { vec2 s1, s2; float up = max(N.y, 0.0); vec2 g = vec2(0.0, t * 0.9 * (1.0 - up)); float d = max(drop(q * 13.0 + g, land_clock, s1), drop(q * 27.0 + g * 1.7 + 3.1, land_clock * 1.4, s2)) * wet; float gl = ease(0.2, 0.9, dot(normalize(s1 + 0.001), vec2(-0.5, 0.8))); c = mix(c, sky_at(vec3(0.0, 1.0, 0.0)) * (0.5 + 1.4 * gl), d * 0.8); a = max(a, d * 0.55); }
	if (frost > 0.001) { float ed = texture(noise4, q * 1.7).r * 0.6 + texture(noise4, q * 5.3).b * 0.4, k = ease(1.05 - frost, 1.25 - frost * 0.7, ed + 0.25 * m.g); c = mix(c, vec3(0.60, 0.68, 0.74) * 0.5, k); a = max(a, k * 0.75); }
	if (dust > 0.001) { float k = texture(noise4, q * 0.9 + vec2(t * 0.8, 0.0)).r; c = mix(c, vec3(0.24, 0.20, 0.16) * sky_at(vec3(0.0, 1.0, 0.0)) * 3.0, dust); a = max(a, dust * ease(0.2, 0.7, k + dust * 0.5) * 0.95); }
	ALBEDO = c; ALPHA = clamp(a, 0.0, 1.0);
}
