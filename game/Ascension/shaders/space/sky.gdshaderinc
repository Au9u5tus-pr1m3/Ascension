// The two skies, the Sun with its swarm, the far star, and the ring of bent light.
#include "res://shaders/space/lib.gdshaderinc"

uniform sampler2D band_home : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D band_far : source_color, filter_linear_mipmap, repeat_enable;
uniform mat3 home_sky = mat3(1.0);     // ship frame to the galaxy's frame
uniform mat3 far_sky = mat3(1.0);
uniform vec3 sun_dir = vec3(0.0, 0.0, 1.0);
uniform float sun_power = 1.0;
uniform vec3 star_dir = vec3(0.0, 0.0, 1.0);
uniform float star_size = 0.006;       // angular radius of the far star
uniform float star_power = 1.0;
uniform float shimmer = 0.0;           // engines running
uniform float band_gain = 1.0;
uniform float home_gain = 1.0;         // our own galaxy, brighter once there is nothing else to look at

vec3 band(sampler2D tex, vec3 g, Ray k) {
	float b = asin(clamp(g.y, -1.0, 1.0));
	vec2 uv = vec2(atan(g.x, g.z) * 0.15915494 + 0.5, 0.5 - b * 0.63661977);
	float l = max(0.0, log2(sqrt(k.ar * k.at) * float(textureSize(tex, 0).x) * 0.15915494));
	vec3 m = textureLod(tex, vec2(uv.x, clamp(uv.y, 0.004, 0.996)), l).rgb;
	return m * (1.0 - smoothstep(0.62, 0.785, abs(b)));
}

vec3 sky_home(Ray k) {
	vec3 g = home_sky * k.d;
	Ray q = k; q.d = g; q.er = home_sky * k.er; q.et = home_sky * k.et;
	vec3 m = band(band_home, g, k); float r = lum(m);
	vec3 c = pow(m, vec3(1.35)) * vec3(0.94, 0.98, 1.08) * 0.038 * band_gain * home_gain;
	float tw = 1.0 + shimmer * 0.35 * (vnoise(vec3(g * 60.0) + clock * 7.0) - 0.5);
	c += star_layer(q, 13.0, 11, 0.50, 0.085, 22.0, 0.00022) * tw;
	c += star_layer(q, 37.0, 23, 0.32 + 0.4 * r, 0.030, 5.0, 0.00018) * tw;
	c += star_layer(q, 89.0, 37, 0.14 + 1.1 * r, 0.0135, 1.6, 0.00015);
	c += star_layer(q, 171.0, 53, 0.03 + 1.3 * r, 0.0085, 0.8, 0.00012);
	return c;
}

vec3 sky_far(Ray k) {
	vec3 g = far_sky * k.d;
	Ray q = k; q.d = g; q.er = far_sky * k.er; q.et = far_sky * k.et;
	vec3 m = band(band_far, g, k); float r = lum(m);
	vec3 c = pow(m, vec3(1.30)) * 0.060 * band_gain;
	c += star_layer(q, 14.0, 211, 0.50, 0.095, 22.0, 0.00022);
	c += star_layer(q, 39.0, 223, 0.34 + 0.5 * r, 0.033, 5.0, 0.00018);
	c += star_layer(q, 91.0, 237, 0.16 + 1.2 * r, 0.0150, 1.6, 0.00015);
	c += star_layer(q, 173.0, 253, 0.04 + 1.4 * r, 0.0095, 0.8, 0.00012);
	// a tight young cluster and a small companion galaxy: marks that this is somewhere else
	vec3 cl = normalize(vec3(-0.42, 0.50, -0.75)); float d = length(g - cl);
	if (d < 0.10) c += (star_layer(q, 230.0, 271, 0.55 * exp(-sq(d / 0.030)), 0.10, 5.0, 0.0001) * vec3(0.72, 0.86, 1.15)) + vec3(0.010, 0.017, 0.030) * exp(-sq(d / 0.030)) * 0.6;
	vec3 gx = normalize(vec3(0.55, 0.62, 0.56)); vec3 u = normalize(cross(gx, vec3(0.3, 1.0, 0.2))), v = cross(gx, u);
	vec2 e = vec2(dot(g, u), dot(g, v)); e = vec2(e.x * 0.8 + e.y * 0.6, (e.y * 0.8 - e.x * 0.6) * 2.7);
	if (dot(g, gx) > 0.9 && dot(e, e) < 0.09) { float rr = length(e); float arm = 0.6 + 0.4 * cos(2.0 * (atan(e.y, e.x) - 5.5 * log(rr + 0.01))); c += (vec3(1.0, 0.80, 0.56) * exp(-rr / 0.011) * 0.30 + vec3(0.62, 0.74, 1.0) * exp(-rr / 0.040) * arm * 0.032); }
	return c;
}

// A star too bright to look at: hard core, tight glare, thin rays.
vec3 glare(vec3 d, vec3 s, float px, float size, float core, float wide, vec3 col) {
	float c = dot(d, s);
	if (c < 0.2) return vec3(0.0);
	vec3 u = normalize(cross(s, vec3(0.21, 1.0, 0.07))), v = cross(u, s); vec2 p = vec2(dot(d, u), dot(d, v)); float a2 = dot(p, p), a = sqrt(a2);
	float disc = size > px * 0.6 ? 1.0 - smoothstep(size - px * 0.7, size + px * 0.7, a) : 0.0, pt = exp(-0.5 * a2 / sq(max(px * 0.85, size * 0.75)));
	float halo = wide * (0.34 * 0.0000040 / (a2 + 0.0000040) + 0.030 * 0.00025 / (a2 + 0.00025) + 0.0042 * 0.012 / (a2 + 0.012));
	float ray = 0.0; float w = max(px * 0.45, 0.00035);
	for (int i = 0; i < 3; i++) { float t = 0.35 + float(i) * 1.0471976; vec2 q = vec2(p.x * cos(t) + p.y * sin(t), p.y * cos(t) - p.x * sin(t)); ray += exp(-0.5 * sq(q.y / w)) * exp(-abs(q.x) / (0.010 + 0.004 * float(i))); }
	return col * (core * max(disc, pt) + halo + ray * wide * 0.050);
}

// Thirty astronomical units out, the swarm round the Sun is only a web of glints a few degrees across.
vec3 swarm(vec3 d, float px) {
	vec3 u = normalize(cross(sun_dir, vec3(0.12, 1.0, 0.05))), v = cross(u, sun_dir);
	vec2 p = vec2(dot(d, u), dot(d, v)); float a = length(p);
	if (dot(d, sun_dir) < 0.9 || a > 0.056) return vec3(0.0);
	vec3 c = vec3(0.0);
	for (int i = 0; i < 6; i++) {
		vec3 r = rnd3(ivec3(i, 71, 3)); float squash = mix(0.10, 0.86, fract(float(i) * 0.618 + 0.1)), node = float(i) * 0.71 + r.y * 0.5, rad = mix(0.013, 0.047, float(i) / 5.0);
		vec2 q = vec2(p.x * cos(node) + p.y * sin(node), -p.x * sin(node) + p.y * cos(node)), e = vec2(q.x, q.y / squash); float l = length(e);
		float slope = length(vec2(e.x, e.y / squash)) / max(l, 1e-5), w = abs(l - rad) / (slope * px);         // true distance to the ellipse, in pixels
		float n = floor(TAU_ * rad / (px * 5.0)), ph = (atan(e.y, e.x) / TAU_ + 0.5) * n + clock * 0.03, id = floor(ph); vec3 b = rnd3(ivec3(int(id), i, 9));
		float bead = exp(-0.5 * sq((fract(ph) - 0.5) * 5.0 / 0.8)) * pow(b.x, 5.0) * (0.6 + 0.4 * sin(clock * (0.5 + b.y) + b.z * 20.0));
		c += mix(vec3(1.0, 0.90, 0.74), vec3(1.0, 0.66, 0.36), b.y) * exp(-0.5 * sq(w / 0.62)) * (0.040 + 1.5 * bead);
	}
	return c * 0.30;
}

vec3 sun_home(vec3 d, float px) { return (glare(d, sun_dir, px, 0.0, 70.0, 2.4, vec3(1.0, 0.97, 0.92)) + swarm(d, px)) * sun_power; }
vec3 star_far(vec3 d, float px) { return glare(d, star_dir, px, star_size, 46.0, 9.0, vec3(1.0, 0.56, 0.24)) * star_power; }
