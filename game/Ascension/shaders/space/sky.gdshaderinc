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
	vec3 c = pow(m, vec3(1.25)) * 0.030 * band_gain;
	float tw = 1.0 + shimmer * 0.35 * (vnoise(vec3(g * 60.0) + clock * 7.0) - 0.5);
	c += star_layer(q, 15.0, 11, 0.42, 0.95, 26.0, 0.00022) * tw;
	c += star_layer(q, 41.0, 23, 0.34 + 0.4 * r, 0.24, 9.0, 0.00016) * tw;
	c += star_layer(q, 97.0, 37, 0.16 + 1.3 * r, 0.085, 6.0, 0.00012);
	c += star_layer(q, 171.0, 53, 0.04 + 1.6 * r, 0.045, 4.0, 0.0001);
	return c;
}

vec3 sky_far(Ray k) {
	vec3 g = far_sky * k.d;
	Ray q = k; q.d = g; q.er = far_sky * k.er; q.et = far_sky * k.et;
	vec3 m = band(band_far, g, k); float r = lum(m);
	vec3 c = pow(m, vec3(1.15)) * 0.062 * band_gain;
	c += star_layer(q, 17.0, 211, 0.40, 1.00, 24.0, 0.00022);
	c += star_layer(q, 44.0, 223, 0.36 + 0.5 * r, 0.27, 9.0, 0.00016);
	c += star_layer(q, 101.0, 237, 0.20 + 1.4 * r, 0.09, 6.0, 0.00012);
	c += star_layer(q, 173.0, 253, 0.06 + 1.7 * r, 0.05, 4.0, 0.0001);
	// a tight young cluster and a small companion galaxy: marks that this is somewhere else
	vec3 cl = normalize(vec3(-0.42, 0.50, -0.75)); float d = length(g - cl);
	if (d < 0.10) c += (star_layer(q, 230.0, 271, 0.55 * exp(-sq(d / 0.030)), 0.55, 8.0, 0.0001) * vec3(0.72, 0.86, 1.15)) + vec3(0.010, 0.017, 0.030) * exp(-sq(d / 0.030)) * 0.6;
	vec3 gx = normalize(vec3(0.55, 0.62, 0.56)); vec3 u = normalize(cross(gx, vec3(0.3, 1.0, 0.2))), v = cross(gx, u);
	vec2 e = vec2(dot(g, u), dot(g, v)); e = vec2(e.x * 0.8 + e.y * 0.6, (e.y * 0.8 - e.x * 0.6) * 2.7);
	if (dot(g, gx) > 0.9 && dot(e, e) < 0.09) { float rr = length(e); float arm = 0.6 + 0.4 * cos(2.0 * (atan(e.y, e.x) - 5.5 * log(rr + 0.01))); c += (vec3(1.0, 0.80, 0.56) * exp(-rr / 0.011) * 0.30 + vec3(0.62, 0.74, 1.0) * exp(-rr / 0.040) * arm * 0.032); }
	return c;
}

// A star too small or too bright to look at: hard core, soft glare, fine short spikes.
vec3 glare(vec3 d, vec3 s, float px, float size, float core, float wide, vec3 col) {
	float c = dot(d, s);
	if (c < 0.2) return vec3(0.0);
	float a = length(d - s), disc = 1.0 - smoothstep(size - px * 0.8, size + px * 0.8, a);
	float pt = exp(-0.5 * sq(a / max(px * 0.95, size * 0.8)));
	float halo = wide * (0.0000085 / (a * a + 0.0000085) * 0.55 + 0.00055 / (a * a + 0.012) * 0.10);
	return col * (core * max(disc, pt * 0.7) + halo);
}

// Thirty astronomical units out, the swarm round the Sun is only a web of glints two degrees across.
vec3 swarm(vec3 d, float px) {
	vec3 u = normalize(cross(sun_dir, vec3(0.12, 1.0, 0.05))), v = cross(u, sun_dir);
	vec2 p = vec2(dot(d, u), dot(d, v)); float a = length(p);
	if (dot(d, sun_dir) < 0.9 || a > 0.050) return vec3(0.0);
	vec3 c = vec3(0.0);
	for (int i = 0; i < 9; i++) {
		vec3 r = rnd3(ivec3(i, 71, 3)); float inc = mix(0.12, 1.45, r.x), node = r.y * PI_, rad = mix(0.010, 0.036, pow(float(i) / 8.0, 0.8));
		vec2 q = vec2(p.x * cos(node) + p.y * sin(node), -p.x * sin(node) + p.y * cos(node)); float squash = max(cos(inc), 0.05);
		vec2 e = vec2(q.x, q.y / squash); float l = length(e), w = abs(l - rad) * squash / max(px, 1e-5);
		float line = exp(-0.5 * sq(w / 0.75)), ph = atan(e.y, e.x) + clock * 0.004 / rad * 0.02;
		float n = 150.0 * rad / 0.02; float id = floor(ph / TAU_ * n), bead = rnd3(ivec3(int(id), i, 9)).x;
		c += vec3(1.0, 0.86, 0.66) * line * (0.10 + 0.95 * pow(bead, 7.0) * (0.7 + 0.3 * sin(clock * (0.6 + bead) + id)));
	}
	return c * 0.16 * smoothstep(0.0012, 0.006, a);
}

vec3 sun_home(vec3 d, float px) { return (glare(d, sun_dir, px, 0.0, 95.0, 2.1, vec3(1.0, 0.965, 0.91)) + swarm(d, px)) * sun_power; }
vec3 star_far(vec3 d, float px) {
	vec3 col = vec3(1.0, 0.60, 0.28);
	vec3 c = glare(d, star_dir, px, star_size, 60.0, 5.5, col);
	return c * star_power;
}
