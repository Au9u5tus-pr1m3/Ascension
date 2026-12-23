shader_type spatial;
render_mode blend_mix, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, unshaded;
// The lander's window, from inside and out: clear, a little scratched, with whatever the way down throws at it: fire, cloud, rain, frost, dust.
#include "air.gdshaderinc"
uniform float fire = 0.0; uniform float cloud = 0.0; uniform float wet = 0.0; uniform float frost = 0.0; uniform float dust = 0.0; uniform float flow = 1.0; uniform vec3 shine = vec3(0.0); uniform vec3 whiteout = vec3(0.0); uniform vec3 hot = vec3(1.0, 0.36, 0.07); uniform sampler2D masks : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 o; varying vec3 n; varying vec3 w; varying vec3 e;
void vertex() { o = VERTEX; n = NORMAL; w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; e = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz; }
float drop(vec2 p, float t, out vec2 s) { vec2 i = floor(p), f = fract(p) - 0.5; float h = fract(sin(dot(i, vec2(12.9898, 78.233))) * 43758.5453), k = fract(h * 57.0 + t * (0.15 + 0.2 * h)); vec2 c = (vec2(h, fract(h * 31.0)) - 0.5) * 0.6; float r = 0.10 + 0.16 * fract(h * 91.0), d = length((f - c) * vec2(1.0, 0.75)); s = (f - c) / r; return ease(r, r * 0.72, d) * (1.0 - k) * step(0.35, fract(h * 17.0)); }
void fragment() {
	vec3 V = normalize(o - e), N = normalize(n); if (dot(N, V) > 0.0) N = -N; float f = pow(max(1.0 - abs(dot(N, V)), 0.0), 4.0); vec2 q = abs(N.y) > 0.6 ? o.xz : abs(N.x) > 0.5 ? o.zy : o.xy; float t = land_clock * flow; vec4 m = texture(masks, q * 0.45);
	vec3 c = shine * (0.04 + 0.5 * f); float a = 0.02 + 0.10 * f; c += shine * 0.35 * m.r * 0.25; a += 0.03 * m.r;
	// fire: sheets that run back from the nose, white where they are thick
	if (fire > 0.001) {
		float back = -o.z, an = atan(o.x, o.y - 2.45) / TAU; vec4 n1 = texture(noise4, vec2(an * 2.0, back * 0.055 + t * 0.55)), n2 = texture(noise4, vec2(an * 5.0 + 0.13, back * 0.09 + t * 1.15)), n3 = texture(noise4, vec2(an * 13.0 - 0.2, back * 0.13 + t * 2.1)); float front_ = ease(1.9, 4.3, back), s = n1.r * 0.46 + n2.g * 0.34 + n3.r * 0.20;
		float k = ease(0.92 - fire * 0.62, 1.12 - fire * 0.30, s + 0.24 * front_), thread = ease(0.62, 0.80, n3.r * 0.55 + n2.g * 0.45) * k, core = ease(0.60, 1.0, s + 0.20 * front_) * fire; vec3 ember = hot * vec3(0.55, 0.42, 0.35), flame = vec3(1.0, 0.46, 0.13) * 1.25, white = vec3(1.0, 0.80, 0.54) * 2.6; float fold = ease(0.30, 0.72, n1.g * 0.55 + n2.r * 0.45); vec3 fc = mix(ember * mix(0.25, 1.1, fold), flame * mix(0.55, 1.35, fold), ease(0.15, 0.85, k)); fc = mix(fc, white, clamp(core * core * 0.85 + thread * 0.55 * fire, 0.0, 1.0)); fc *= 0.86 + 0.28 * sin(t * 31.0 + n1.b * 9.0) * n2.b;
		float veil = fire * fire * fire; c = mix(c, fc, clamp(max(k, veil), 0.0, 1.0)); a = max(a, clamp(max(k * (0.55 + 0.45 * fire), veil), 0.0, 1.0)); }
	// cloud: white going past, thick and thin
	if (cloud > 0.001) { vec2 u = q * 0.22 + vec2(0.0, t * 0.55); float k1 = texture(noise4, u).r * 0.6 + texture(noise4, u * 2.7 + vec2(0.3, t * 0.7)).g * 0.4, k = ease(1.0 - cloud * 1.15, 1.35 - cloud * 1.05, k1 + 0.15); vec3 L = sky_at(vec3(0.0, 1.0, 0.0)) * 0.9 + sky_at(normalize(vec3(land_star.x, 0.25, land_star.z))) * 0.42; float lum = max(dot(L, vec3(0.33)), 0.05); vec3 cc = mix(L, vec3(lum), 0.6) * (0.72 + 0.5 * k1) * mix(0.10, 1.0, ease(0.15, 0.9, cloud)); if (whiteout.g > 0.0) cc = whiteout * (0.62 + 0.62 * k1) * mix(0.25, 1.0, ease(0.10, 0.8, cloud)); c = mix(c, cc, k * (1.0 - clamp(fire * 1.2, 0.0, 1.0))); a = max(a, k * mix(0.96, 1.0, ease(0.9, 1.0, cloud))); }
	if (wet > 0.001) { vec2 s1, s2; float up = max(N.y, 0.0); vec2 g = vec2(0.0, t * 0.9 * (1.0 - up)); float d = max(drop(q * 13.0 + g, land_clock, s1), drop(q * 27.0 + g * 1.7 + 3.1, land_clock * 1.4, s2)) * wet; float gl = ease(0.2, 0.9, dot(normalize(s1 + 0.001), vec2(-0.5, 0.8))); c = mix(c, sky_at(vec3(0.0, 1.0, 0.0)) * (0.5 + 1.4 * gl), d * 0.8); a = max(a, d * 0.55); }
	if (frost > 0.001) { float ed = texture(noise4, q * 1.7).r * 0.6 + texture(noise4, q * 5.3).b * 0.4, k = ease(1.05 - frost, 1.25 - frost * 0.7, ed + 0.25 * m.g); c = mix(c, vec3(0.60, 0.68, 0.74) * 0.5, k); a = max(a, k * 0.75); }
	if (dust > 0.001) { float k = texture(noise4, q * 0.9 + vec2(t * 0.8, 0.0)).r; c = mix(c, whiteout.g > 0.0 ? whiteout * 0.55 * (0.6 + 0.8 * k) : vec3(0.24, 0.20, 0.16) * sky_at(vec3(0.0, 1.0, 0.0)) * 3.0, dust); a = max(a, dust * ease(0.2, 0.7, k + dust * 0.5) * 0.95); }
	ALBEDO = c; ALPHA = clamp(a, 0.0, 1.0);
}
