// Shared tools for everything outside the hull: randomness, stars, air, globe mapping.
// Convention: a direction d, the two sky axes (er, et) and how many radians of sky one screen pixel covers along
// each (ar, at). Bent light changes ar and at, so stars stay sharp points, brighten and smear the way a real lens does it.

const float TAU_ = 6.28318530718;
const float PI_ = 3.14159265359;

uniform float clock = 0.0;            // seconds, stops when the game is paused
uniform float exposure = 1.0;

uvec3 pcg(uvec3 v) {
	v = v * 1664525u + 1013904223u;
	v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
	v ^= v >> 16u;
	v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
	return v;
}
vec3 rnd3(ivec3 i) { return vec3(pcg(uvec3(i + ivec3(65536)))) * (1.0 / 4294967296.0); }
float rnd1(int i) { return rnd3(ivec3(i, 17, 5)).x; }

float vnoise(vec3 p) {
	vec3 f = floor(p); ivec3 i = ivec3(f); f = p - f; f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(rnd3(i).x, rnd3(i + ivec3(1, 0, 0)).x, f.x), mix(rnd3(i + ivec3(0, 1, 0)).x, rnd3(i + ivec3(1, 1, 0)).x, f.x), f.y),
		mix(mix(rnd3(i + ivec3(0, 0, 1)).x, rnd3(i + ivec3(1, 0, 1)).x, f.x), mix(rnd3(i + ivec3(0, 1, 1)).x, rnd3(i + ivec3(1, 1, 1)).x, f.x), f.y), f.z);
}
float sat(float x) { return clamp(x, 0.0, 1.0); }
float lum(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }
float sq(float x) { return x * x; }

// Black-body colour, roughly, normalised to a bright channel of 1.
vec3 heat_colour(float k) {
	k = clamp(k, 1000.0, 14000.0) / 100.0;
	vec3 c;
	c.r = k <= 66.0 ? 1.0 : 1.292936 * pow(k - 60.0, -0.1332);
	c.g = k <= 66.0 ? 0.3900816 * log(k) - 0.6318414 : 1.1298909 * pow(k - 60.0, -0.0755);
	c.b = k >= 66.0 ? 1.0 : (k <= 19.0 ? 0.0 : 0.5432068 * log(k - 10.0) - 1.1962540);
	c = clamp(c, 0.0, 1.0);
	return c * c;
}

// ------------------------------------------------------------------ stars
struct Ray {        // one screen pixel looking out
	vec3 d;         // where it looks
	vec3 er, et;    // two directions across the sky at that point
	float ar, at;   // sky covered by the pixel along each, in radians
	float px;       // the same with no lens in the way
};

uniform float star_smear = 1.0;       // how far bent light may draw a star out

// A grid on the six faces of a cube, with at most one point in each cell, kept clear of the edge. Returns the point.
bool sky_cell(vec3 d, float n, int seed, float density, out vec3 s, out vec3 r, out vec3 r2) {
	vec3 a = abs(d); int face; vec2 uv; s = d;
	if (a.x >= a.y && a.x >= a.z) { face = d.x > 0.0 ? 0 : 1; uv = d.yz / a.x; }
	else if (a.y >= a.z) { face = d.y > 0.0 ? 2 : 3; uv = d.xz / a.y; }
	else { face = d.z > 0.0 ? 4 : 5; uv = d.xy / a.z; }
	ivec3 c = ivec3(ivec2(floor((atan(uv) * (2.0 / PI_) + 0.5) * n)), face * 977 + seed);
	r = rnd3(c); r2 = rnd3(c + ivec3(0, 0, 311));
	if (r2.x > density) return false;
	r2.x /= density;
	vec2 t = tan(((vec2(c.xy) + 0.20 + 0.60 * r.xy) / n * 2.0 - 1.0) * (PI_ * 0.25));
	s = normalize(face < 2 ? vec3(face == 0 ? 1.0 : -1.0, t) : (face < 4 ? vec3(t.x, face == 2 ? 1.0 : -1.0, t.y) : vec3(t, face == 4 ? 1.0 : -1.0)));
	return true;
}
// One point of light on the screen: a fixed small dot, drawn out and brightened where the lens stretches the sky.
float dot_of_light(Ray k, vec3 s, float w, float smear) {
	vec3 e = s - k.d; float vr = w + sq(smear * star_smear / k.ar), vt = w + sq(smear * star_smear / k.at);
	return exp(-0.5 * (sq(dot(e, k.er) / k.ar) / vr + sq(dot(e, k.et) / k.at) / vt)) * clamp(sq(k.px) / (k.ar * k.at), 0.30, 9.0) * w / sqrt(vr * vt);
}

vec3 star_layer(Ray k, float n, int seed, float density, float flux, float cap, float smear) {
	float fade = 1.0 - smoothstep(0.10, 0.26, max(k.ar, k.at) * n / 1.5707963);
	if (fade <= 0.0) return vec3(0.0);
	vec3 s, r, r2; if (!sky_cell(k.d, n, seed, density, s, r, r2)) return vec3(0.0);
	float f = min(cap, flux * pow(r.z + 0.0004, -0.92));                      // many faint, few bright
	vec3 col = mix(vec3(1.0), heat_colour(mix(3100.0, 13000.0, pow(r2.y, 1.4))), 0.90);
	return col * (f * dot_of_light(k, s, 0.27 + 0.10 * min(f, 3.0), smear) * fade);
}

// Grains of ice: like stars, but each one tumbles and flashes.
vec3 glitter(Ray k, float n, int seed, float density, float flux) {
	float fade = 1.0 - smoothstep(0.12, 0.30, k.ar * n / 1.5707963);
	if (fade <= 0.0 || density <= 0.004) return vec3(0.0);
	vec3 s, r, r2; if (!sky_cell(k.d, n, seed, min(density, 1.0), s, r, r2)) return vec3(0.0);
	float flash = pow(0.5 + 0.5 * sin(clock * (0.25 + 1.6 * r2.z) + r2.y * 44.0), 9.0);
	float f = min(16.0, flux * pow(r.z + 0.002, -0.85) * (0.22 + 3.2 * flash));
	return mix(vec3(0.80, 0.90, 1.0), vec3(1.0, 0.72, 0.42), smoothstep(0.35, 0.95, r2.x)) * f * dot_of_light(k, s, 0.30 + 0.12 * min(f, 3.0), 0.0001) * fade;
}

// ------------------------------------------------------------------ air
// How much air lies towards the sun, for a round planet. x = distance from the centre in scale heights, c = cos of the angle.
float air_path(float x, float c) {
	float k = sqrt(1.5707963 * x);
	if (c >= 0.0) return k / ((k - 1.0) * c + 1.0);
	float s = sqrt(max(1.0 - c * c, 1e-5));
	return 2.0 * sqrt(1.5707963 * x * s) * exp(min(x - x * s, 24.0)) - k / ((k - 1.0) * -c + 1.0);
}

struct Air {
	vec3 ray;        // scattering straight down through the whole air, per colour
	vec3 absorb;     // colours the air takes away
	float haze;      // the same for haze
	vec3 haze_tint;
	float height;    // scale height in planet radii
	float haze_h;    // haze height as a share of that
	float g;         // how strongly haze throws light forwards
	float soft;      // light that has bounced more than once
};

// Light gathered along the ray from x0 to x1 (measured from the closest point), at closest distance r0 from the centre.
void march_air(Air a, vec3 closest, vec3 rd, float r0, float x0, float x1, vec3 sun, int steps, out vec3 glow, out vec3 pass) {
	float sig = sqrt(a.height * max(r0, 0.02));
	float u0 = asinh(x0 / sig), u1 = asinh(x1 / sig), du = (u1 - u0) / float(steps);
	float mu = dot(rd, sun);
	float pr = 0.0596831 * (1.0 + mu * mu);
	float g2 = a.g * a.g, pm = 0.1193662 * (1.0 - g2) * (1.0 + mu * mu) / ((2.0 + g2) * pow(1.0 + g2 - 2.0 * a.g * mu, 1.5));
	vec3 br = a.ray / a.height, ba = a.absorb / a.height; float bm = a.haze / (a.height * a.haze_h);
	vec3 od = vec3(0.0); glow = vec3(0.0);
	for (int i = 0; i < steps; i++) {
		float u = u0 + (float(i) + 0.5) * du, x = sig * sinh(u), dx = sig * cosh(u) * du;
		vec3 p = closest + rd * x; float r = length(p), h = max(r - 1.0, 0.0);
		float dr = exp(-h / a.height), dm = exp(-h / (a.height * a.haze_h)), c = dot(p, sun) / r;
		float path = air_path(r / a.height, c) * a.height, pathm = air_path(r / (a.height * a.haze_h), c) * a.height * a.haze_h;
		vec3 local = (br + ba) * dr + a.haze_tint * 0.0 + bm * dm;
		vec3 ts = (br + ba) * dr * path + bm * dm * pathm;
		vec3 tv = exp(-(od + local * dx * 0.5));
		vec3 sc = br * dr, sm = a.haze_tint * (bm * dm);
		vec3 lit = exp(-ts), soft = exp(-ts * 0.22) * a.soft;
		glow += tv * dx * (sc * (lit * pr + soft * 0.0796) + sm * (lit * pm + soft * 0.0796));
		od += local * dx;
	}
	pass = exp(-od);
}

// ------------------------------------------------------------------ globes
vec2 globe(vec3 q) { return vec2(atan(q.x, q.z) * 0.15915494 + 0.5, acos(clamp(q.y, -1.0, 1.0)) * 0.31830989); }
vec3 east_of(vec3 q) { return normalize(vec3(q.z, 1e-6, -q.x)); }
float lod_of(float foot, float width) { return max(0.0, log2(foot * width * 0.15915494)); }

// Fine structure from the repeating tile, laid on without seams from three sides.
vec3 tri(sampler2D tex, vec3 q, float scale, float foot) {
	vec3 w = pow(abs(q), vec3(6.0)); w /= w.x + w.y + w.z;
	float l = max(0.0, log2(foot * scale * float(textureSize(tex, 0).x)));
	return textureLod(tex, q.zy * scale, l).rgb * w.x + textureLod(tex, q.xz * scale + 0.37, l).rgb * w.y + textureLod(tex, q.xy * scale + 0.71, l).rgb * w.z;
}

struct Look {        // what one ray sees of a round body
	bool any;        // it meets the body or its air
	float cover;     // share of the pixel filled by solid ground
	float t;         // distance to the ground (or to the closest point)
	vec3 p;          // point on the unit globe
	vec3 closest;    // closest point to the centre
	float r0;        // distance of that point
};

// c = centre of the body as seen from the camera, in its own radii. px = radians per pixel. top = outer edge of the air.
Look look_at_globe(vec3 c, vec3 rd, float px, float top) {
	Look k; k.any = false; k.cover = 0.0; k.t = 0.0; k.p = vec3(0.0, 1.0, 0.0); k.closest = k.p; k.r0 = 1e9;
	float b = dot(c, rd);
	if (b <= 0.0) return k;
	vec3 q = rd * b - c; float r2 = dot(q, q);
	float edge = px * b;
	if (r2 > sq(top + edge)) return k;
	k.any = true; k.closest = q; k.r0 = sqrt(r2);
	k.cover = clamp(0.5 + (1.0 - k.r0) / edge, 0.0, 1.0);
	k.t = b - sqrt(max(0.0, 1.0 - r2));
	k.p = normalize(rd * k.t - c);
	return k;
}
