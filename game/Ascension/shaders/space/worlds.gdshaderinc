// Every world, painted on a mathematically round globe so the limb is always smooth.
// Each world function returns its colour, and in .a how much of the sky behind it is hidden.
#include "res://shaders/space/sky.gdshaderinc"

uniform sampler2D detail_tile : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 world_at = vec3(0.0, 0.0, -1.5);   // centre of the world in focus, from the camera, in its own radii
uniform mat3 world_turn = mat3(1.0);            // ship frame to the world's own frame
uniform vec3 light_col = vec3(1.0);             // star light arriving here
uniform int scan_kind = 0;                      // 1 atmosphere, 2 heat, 3 radio, 4 night
uniform float scan_amount = 0.0;
uniform vec3 scan_axis = vec3(1.0, 0.0, 0.0);   // the sweep runs along this, in the world's frame
uniform vec4 storm_at[6];                       // xyz direction, w size

const vec3 AMBER = vec3(1.0, 0.56, 0.17);
const vec3 PALE = vec3(0.80, 0.88, 0.95);

float map_lod(float foot, float nv) { return lod_of(foot / sqrt(max(nv, 0.06)), 4096.0) - 0.45; }

// Height map to a leaning surface normal. eps in texture units, k in radii per unit of height.
vec3 lean(sampler2D tex, vec2 uv, vec3 q, float l, float k, int ch) {
	float eps = exp2(max(l, 0.0)) / 4096.0, cl = max(sqrt(1.0 - q.y * q.y), 0.05);
	vec4 a = textureLod(tex, uv - vec2(eps, 0.0), l), b = textureLod(tex, uv + vec2(eps, 0.0), l), c = textureLod(tex, uv + vec2(0.0, eps * 2.0), l), d = textureLod(tex, uv - vec2(0.0, eps * 2.0), l);
	float ge = (b[ch] - a[ch]) / (2.0 * TAU_ * eps * cl), gn = (d[ch] - c[ch]) / (2.0 * TAU_ * eps);
	vec3 e = east_of(q);
	return -(e * ge + cross(q, e) * gn) * k;
}
// The same from the repeating tile, for ground too fine for the maps.
vec3 lean_tile(vec3 q, float scale, float foot, float k) {
	float eps = max(1.2 / (float(textureSize(detail_tile, 0).x) * scale), foot); vec3 e = east_of(q), n = cross(q, e);
	float h = tri(detail_tile, q, scale, foot).b;
	return -(e * (tri(detail_tile, q + e * eps, scale, foot).b - h) + n * (tri(detail_tile, q + n * eps, scale, foot).b - h)) / eps * k;
}

// ------------------------------------------------------------------ scans, drawn on the globe itself
float iso(float v) { v += 0.371; float w = max(fwidth(v), 1e-5) * 1.15; return (1.0 - smoothstep(0.0, w, abs(fract(v - 0.5) - 0.5))) * (1.0 - smoothstep(0.25, 0.6, w)); }

float pressure(vec3 q) {
	float p = 0.55 * vnoise(q * 2.1 + 3.0) + 0.28 * vnoise(q * 4.7 + 9.0) + 0.10 * vnoise(q * 10.0) + 0.12 * cos(asin(q.y) * 6.0);
	for (int i = 0; i < 6; i++) if (storm_at[i].w > 0.0) { float d = length(q - storm_at[i].xyz) / storm_at[i].w; p -= 0.52 * exp(-d * 1.5); }
	return p;
}

// warm: 0 cold to 1 hottest. night_glow: light the world makes by itself. Returns the new colour.
vec3 scan(vec3 col, vec3 q, vec3 s, float nv, float px, float warm, vec3 night_glow) {
	if (scan_kind == 0 || scan_amount <= 0.0) return col;
	float x = dot(q, scan_axis), xs = mix(-1.06, 1.06, scan_amount);
	float m = smoothstep(0.0, 0.05, xs - x) * smoothstep(0.0, 0.03, scan_amount), edge = exp(-sq((x - xs) / max(0.0016, px * 0.9))) + 0.20 * exp(-max(xs - x, 0.0) * 30.0) * step(x, xs);
	float limb = smoothstep(0.03, 0.30, nv);
	vec3 base = mix(col, vec3(lum(col)) * vec3(0.55, 0.62, 0.70), 0.75), o; base = base / (1.0 + lum(base) * 2.2) * 0.34;      // the ground stays readable underneath, but quiet
	if (scan_kind == 1) {
		float p = pressure(q), lat = asin(clamp(q.y, -1.0, 1.0)), lon = atan(q.x, q.z);
		vec2 w = vec2(lon * 0.15915494 * 7.0 - clock * 0.005 * cos(lat * 5.0), lat * 0.31830989 * 6.0 + p * 0.55);
		float l = log2(max(px * 7.0 * 0.16 * float(textureSize(detail_tile, 0).x), 1.0));
		float f = textureLod(detail_tile, w * vec2(0.8, 3.2), l * 0.7).r, th = smoothstep(0.57, 0.80, f);
		o = base + PALE * th * 0.085 * limb + AMBER * (iso(p * 12.0) * 0.36 + iso(p * 3.0) * 0.62) * limb + AMBER * 0.045 * smoothstep(0.60, 0.05, p);
	} else if (scan_kind == 2) {
		vec3 h = mix(mix(vec3(0.002, 0.003, 0.007), vec3(0.040, 0.010, 0.003), smoothstep(0.10, 0.40, warm)), mix(vec3(0.27, 0.080, 0.012), vec3(1.05, 0.74, 0.44), smoothstep(0.66, 0.97, warm)), smoothstep(0.36, 0.80, warm));
		o = base * 0.62 + h * (0.45 + 0.55 * nv) + mix(AMBER, PALE, 0.6) * (iso(warm * 12.0) * 0.17 + iso(warm * 3.0) * 0.32) * limb;
	} else if (scan_kind == 3) {
		o = base * 0.70;
		float lat = asin(clamp(q.y, -1.0, 1.0)) * 57.29578 / 15.0, lon = atan(q.x, q.z) * 57.29578 / 15.0;
		o += PALE * (iso(lat) + iso(lon) * smoothstep(0.985, 0.90, abs(q.y))) * 0.045 * limb;
		for (int i = 0; i < 4; i++) if (storm_at[i].w > 0.0) {
			float d = 2.0 * asin(clamp(length(q - storm_at[i].xyz) * 0.5, 0.0, 1.0)), ph = d * 15.0 - clock * 0.42 + float(i) * 1.7, burst = 0.45 + 0.55 * pow(0.5 + 0.5 * sin(clock * (0.8 + float(i) * 0.27) + float(i) * 2.0), 2.0), fall = exp(-d * 3.4) * burst;
			o += AMBER * (iso(ph) * 0.95 + 0.032 * smoothstep(0.45, 1.0, fract(ph))) * fall * limb + mix(AMBER, vec3(1.0), 0.65) * (exp(-sq(d / max(0.0045, px * 1.4))) * 3.0 + 0.10 * exp(-d / 0.020)) * burst;
		}
	} else {
		o = col * 0.020 + vec3(0.0030, 0.0046, 0.0075) * (0.35 + nv) + night_glow * 2.6 + PALE * iso(dot(q, s) * 0.5 + 0.5) * 0.09 * limb;      // the thin line is where day meets night
	}
	return mix(col, o, m) + mix(AMBER, vec3(1.0, 0.9, 0.75), 0.4) * edge * 0.85 * limb;
}

// Shells of air drawn above the limb during the atmosphere scan.
vec3 scan_shells(float r0, vec3 q, float px_r, float height) {
	if (scan_kind != 1 || scan_amount <= 0.0 || r0 < 1.0) return vec3(0.0);
	float m = smoothstep(0.0, 0.05, mix(-1.06, 1.06, scan_amount) - dot(q, scan_axis)); vec3 c = vec3(0.0); float az = atan(q.x + q.z, q.y);
	for (int i = 0; i < 4; i++) {
		float r = 1.0 + height * (3.2 + float(i) * 2.6), w = max(px_r * 0.7, height * 0.10), dash = i % 2 == 1 ? smoothstep(0.30, 0.36, fract(az * 26.0)) : 1.0;
		c += mix(AMBER, PALE, float(i) / 3.0) * exp(-0.5 * sq((r0 - r) / w)) * (0.85 - 0.17 * float(i)) * dash;
	}
	return c * m;
}

// Joins ground and air into one picture of a world.
vec4 join(Air a, Look k, vec3 rd, vec3 s, vec3 ground, float top, int steps, float gain) {
	float xs = sqrt(max(0.0, top * top - k.r0 * k.r0)), xh = -sqrt(max(0.0, 1.0 - k.r0 * k.r0));
	vec3 glow, pass; march_air(a, k.closest, rd, k.r0, -xs, mix(xs, xh, k.cover), s, steps, glow, pass);
	if (scan_kind > 0) glow *= mix(1.0, 0.30, scan_amount);
	return vec4(ground * pass * k.cover + glow * light_col * gain, 1.0 - (1.0 - k.cover) * lum(pass));
}

// ================================================================== Neptune
#ifdef NEPTUNE
uniform sampler2D neptune_map : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 ring_pole = vec3(0.0, 1.0, 0.0);   // in the ship frame
uniform float ring_gain = 1.0;

vec4 neptune(vec3 c, mat3 turn, vec3 rd0, vec3 s0, float px) {
	const float H = 0.0046, TOP = 1.0 + H * 9.0;
	vec3 rd = turn * rd0, cc = turn * c, s = turn * s0; Look k = look_at_globe(cc, rd, px, TOP);
	if (!k.any) return vec4(0.0);
	vec3 ground = vec3(0.0);
	if (k.cover > 0.0) {
		vec3 q = k.p, v = -rd; float mu = dot(q, s), nv = max(dot(q, v), 0.02), foot = px * k.t, l = map_lod(foot, nv); vec2 uv = globe(q);
		vec3 m = textureLod(neptune_map, uv, l).rgb;
		float ts = float(textureSize(detail_tile, 0).x), lf = max(0.0, log2(foot / sqrt(nv) * 0.32 * ts));
		vec2 w = uv + vec2(m.r * 0.012, m.g * 0.005);
		float f1 = textureLod(detail_tile, w * vec2(10.0, 14.0), lf + 0.9).r, f2 = textureLod(detail_tile, w * vec2(34.0, 45.0) + 0.3, lf + 2.6).r, f3 = textureLod(detail_tile, w * vec2(118.0, 143.0) + 0.6, lf + 4.3).r, f4 = textureLod(detail_tile, w * vec2(371.0, 452.0) + 0.1, lf + 6.0).r, f5 = textureLod(detail_tile, w * vec2(61.0, 173.0) + 0.8, lf + 4.0).r;
		float fine = (f1 - 0.5) * 0.10 + (f2 - 0.5) * 0.22 + (f3 - 0.5) * 0.32 + (f4 - 0.5) * 0.34 + (f5 - 0.5) * 0.30;
		float body = max(0.0, m.g * (1.0 + fine * 1.15) - 0.03), cl = 1.32 * body / (body + 0.32);
		float wisp = smoothstep(0.12, 0.70, m.g * 0.8 + 0.14 + fine * 1.1) * 0.13 * smoothstep(0.25, 0.75, vnoise(q * 5.0) * 0.6 + vnoise(q * 13.0) * 0.4);      // thin veil here and there between the bright clouds
		// clouds stand above the deck: they shade it on the side away from the sun
		vec3 e = east_of(q), n = cross(q, e); float cl2 = max(sqrt(1.0 - q.y * q.y), 0.1);
		vec2 toward = vec2(dot(s, e) / cl2 * 0.15915494, -dot(s, n) * 0.31830989) * min(0.0026 / max(mu, 0.12), 0.012);
		float sh = textureLod(neptune_map, uv + toward, l + 0.4).g, sh2 = textureLod(neptune_map, uv + toward * 0.30, l).g;
		float relief = clamp(1.0 + (m.g - sh2) * 1.7 + fine * 0.55, 0.35, 1.6) * mix(0.70, 1.0, smoothstep(0.15, 0.95, m.g + fine * 0.5)), tone = sat(m.r + fine * 0.34);
		vec3 deck = mix(vec3(0.0030, 0.0098, 0.0300), vec3(0.0120, 0.0440, 0.1120), smoothstep(0.15, 0.95, tone));
		deck = mix(deck, vec3(0.034, 0.092, 0.180), smoothstep(0.60, 1.0, tone) * 0.45);
		deck = mix(deck, vec3(0.0018, 0.0050, 0.0190), m.b * 0.86);
		deck *= 1.0 - 0.62 * smoothstep(0.05, 0.7, sh) * (1.0 - cl);
		float day = smoothstep(-0.04, 0.20, mu) * max(mu, 0.0) + 0.012 * smoothstep(-0.14, 0.10, mu);
		vec3 sunlight = exp(-vec3(0.030, 0.055, 0.110) * min(air_path(1.0 / H, max(mu, 0.0)), 30.0) * 0.55), white = vec3(0.50, 0.60, 0.70) * relief;
		ground = (mix(deck, white, sat(min(cl, 1.0) * 0.86 + wisp * (1.0 - min(cl, 1.0)))) * day * sunlight * 0.3183) * light_col;
	}
	Air a; a.ray = vec3(0.0034, 0.0118, 0.0350); a.absorb = vec3(0.0036, 0.0036, 0.0); a.haze = 0.0030; a.haze_tint = vec3(0.70, 0.86, 1.0); a.height = H; a.haze_h = 0.36; a.g = 0.70; a.soft = 0.30;
	return join(a, k, rd, s, ground, TOP, 14, 2.35);
}

// Neptune's rings: thin dust, and ice that catches the light one grain at a time.
vec3 neptune_rings(Ray k, vec3 c, mat3 turn, vec3 s, float solid_t, float hide, out float veil) {
	veil = 0.0; vec3 rd = k.d; float dn = dot(rd, ring_pole), t = dot(c, ring_pole) / (abs(dn) > 1e-5 ? dn : 1e-5);
	if (t <= 0.0 || (t > solid_t && hide > 0.5)) return vec3(0.0);
	vec3 p = rd * t - c; float r = length(p);
	if (r < 1.52 || r > 2.66) return vec3(0.0);
	float foot = k.px * t / max(abs(dn), 0.02), soft = foot * foot;                                       // strands thinner than a pixel fade, never flicker
	float den = 0.62 * exp(-sq((r - 2.02) / 0.105)) + 0.30 * exp(-sq((r - 1.74) / 0.075)) + 0.22 * exp(-sq((r - 2.36) / 0.10)) + 0.03;
	den += 0.9 * exp(-sq(r - 2.085) / (0.00012 + soft)) * inversesqrt(1.0 + soft / 0.00012) + 0.5 * exp(-sq(r - 1.80) / (0.00006 + soft)) * inversesqrt(1.0 + soft / 0.00006);
	den *= smoothstep(1.52, 1.66, r) * (1.0 - smoothstep(2.46, 2.66, r));
	vec3 q = turn * p; float az = atan(q.x, q.z);
	float clump = vnoise(vec3(cos(az) * 9.0, sin(az) * 9.0, r * 9.0)) * 0.62 + vnoise(vec3(cos(az) * 31.0, sin(az) * 31.0, r * 34.0)) * 0.38;
	den *= 0.18 + 2.7 * clump * clump;
	float mu = dot(rd, s), fwd = 0.40 + 3.4 * pow(sat(mu), 22.0) + 1.1 * pow(sat(mu), 5.0) + 0.3 * sat(-mu);
	float along = dot(p, s), shade = along < 0.0 ? smoothstep(0.985, 1.03, length(p - s * along)) : 1.0;   // the planet's shadow lies across the far part
	Ray g = k; g.d = turn * k.d; g.er = turn * k.er; g.et = turn * k.et;
	vec3 col = vec3(0.70, 0.80, 0.95) * den * 0.0042;
	col += glitter(g, 58.0, 901, den * 0.34, 0.050) * 1.5 + glitter(g, 113.0, 917, den * 0.62, 0.030) + glitter(g, 197.0, 933, den * 0.90, 0.020) + glitter(g, 311.0, 951, den, 0.014);
	veil = sat(den * 0.06) * ring_gain;
	return col * light_col * fwd * shade * ring_gain * 0.62 * smoothstep(0.0, 0.05, t);
}
#endif

// ================================================================== the living ocean world
#ifdef LIVING
uniform sampler2D living_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D living_data : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D living_clouds : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float cloud_drift = 0.0;

const vec3 LIFE = vec3(0.50, 0.92, 0.20);        // warm green, only ever for real life

float cloud_at(vec2 uv, float l, float fine) {
	vec3 c = textureLod(living_clouds, uv, l).rgb;
	return smoothstep(0.10, 0.92, c.r * (1.0 + fine * 0.9) + fine * 0.55 * smoothstep(0.02, 0.35, c.r));
}

vec4 living_world(vec3 c, mat3 turn, vec3 rd0, vec3 s0, float px, int steps, bool full) {
	const float H = 0.0044, TOP = 1.0 + H * 9.0;
	vec3 rd = turn * rd0, cc = turn * c, s = turn * s0; Look k = look_at_globe(cc, rd, px, TOP);
	if (!k.any) return vec4(0.0);
	Air a; a.ray = vec3(0.0088, 0.0215, 0.0540); a.absorb = vec3(0.0020, 0.0036, 0.0); a.haze = 0.0042; a.haze_tint = vec3(0.96, 0.97, 1.0); a.height = H; a.haze_h = 0.30; a.g = 0.76; a.soft = 0.30;
	vec3 ground = vec3(0.0), veil = vec3(0.0);
	if (k.cover > 0.0) {
		vec3 q = k.p, v = -rd; float mu = dot(q, s), nv = max(dot(q, v), 0.02), foot = px * k.t, l = map_lod(foot, nv), spread = foot / sqrt(nv); vec2 uv = globe(q);
		vec3 alb = textureLod(living_map, uv, l).rgb, dat = textureLod(living_data, uv, l).rgb; float water = smoothstep(0.30, 0.70, dat.g);
		vec3 d1 = vec3(0.5), d2 = vec3(0.5), d3 = vec3(0.5), N = q;
		if (full) {
			d1 = tri(detail_tile, q, 3.0, spread); d2 = tri(detail_tile, q, 11.0, spread); d3 = tri(detail_tile, q, 37.0, spread);
			N = normalize(q + (lean(living_data, uv, q, l, 0.0042, 0) + lean_tile(q, 17.0, spread, 0.00042)) * (1.0 - water));
			alb *= mix(1.0, 0.62 + 0.42 * d2.b + 0.42 * d3.b, 1.0 - water);
		}
		// clouds, seen slightly to one side because they float
		vec3 qc = normalize(q + v * (0.0034 / nv)); vec2 uc = globe(qc) + vec2(cloud_drift, 0.0);
		float fine = full ? (d1.g - 0.42) * 0.34 + (d2.g - 0.42) * 0.42 + (d3.g - 0.42) * 0.36 : 0.0;
		vec3 raw = textureLod(living_clouds, uc, l).rgb; float cl = cloud_at(uc, l, fine);
		vec3 e = east_of(q), n = cross(q, e); float cs = max(sqrt(1.0 - q.y * q.y), 0.1);
		vec2 toward = vec2(dot(s, e) / cs * 0.15915494, -dot(s, n) * 0.31830989);
		float near = cloud_at(uc + toward * 0.0024, l, fine * 0.6), rise = raw.r - textureLod(living_clouds, uc + toward * 0.0030, l).r, sh = cloud_at(uv + vec2(cloud_drift, 0.0) + toward * min(0.0036 / max(mu, 0.1), 0.016), l + 0.6, fine * 0.4);
		float relief = clamp(1.0 + rise * 3.4 + (cl - near) * 0.9 + fine * 0.9, 0.28, 1.5) * mix(0.64, 1.0, smoothstep(0.30, 1.0, raw.r + fine * 0.3));
		float cirrus = smoothstep(0.10, 0.9, raw.g) * 0.42 * (0.7 + fine);
		// light
		float path = min(air_path(1.0 / H, max(mu, 0.0)), 34.0); vec3 sunlight = exp(-vec3(0.013, 0.036, 0.080) * path) * light_col;
		float day = smoothstep(-0.02, 0.10, mu); vec3 sky = vec3(0.030, 0.060, 0.105) * smoothstep(-0.12, 0.30, mu) * light_col;
		float nl = max(dot(N, s), 0.0) * day;
		vec3 land = alb * 0.3183 * (sunlight * nl * (1.0 - 0.80 * sh) + sky * 0.9);
		vec3 sea = (alb * 0.27 + vec3(0.0010, 0.0098, 0.0112)) * sunlight * max(mu, 0.0) * (1.0 - 0.72 * sh) + alb * sky * 0.42;
		// the star's glint on open water, broken by wind lanes
		vec3 hv = normalize(v + s); float rough = 0.36 + 0.16 * (d1.r - 0.5) + 0.10 * (d2.r - 0.5), a2 = sq(rough * rough), nh = max(dot(q, hv), 0.0);
		float D = a2 / (PI_ * sq(nh * nh * (a2 - 1.0) + 1.0)), fr = 0.02 + 0.98 * pow(1.0 - max(dot(v, hv), 0.0), 5.0);
		sea += sunlight * D * fr / (4.0 * max(nv, 0.16)) * day * (1.0 - 0.85 * sh) * sq(sq(1.0 - cl)) * (1.0 - 0.8 * cirrus) * 0.42;
		sea += sky * (0.02 + 0.55 * pow(1.0 - nv, 5.0));
		ground = mix(land, sea, water);
		vec3 white = vec3(0.80, 0.83, 0.86) * 0.3183 * (sunlight * (max(mu, 0.0) * 0.90 + 0.06 * day) * relief + sky * 1.6);
		ground = mix(ground, white, sat(cirrus * (1.0 - cl)));
		ground = mix(ground, white * mix(1.0, 0.86, raw.b), cl * 0.965);
		// night: the sea glows where life is thick, storms flash, no lights of any makers
		float dark = smoothstep(0.10, -0.14, mu);
		vec3 ng = LIFE * dat.b * mix(0.22, 1.0, water) * smoothstep(0.42, 0.80, d1.r * 0.55 + d2.r * 0.5) * (1.0 - 0.93 * cl) * 0.085;
		for (int i = 0; i < 6; i++) if (storm_at[i].w > 0.0) {
			float tt = clock * 1.7 + float(i) * 3.1; vec3 r = rnd3(ivec3(int(floor(tt)), i, 77)); float f = fract(tt); vec3 at = normalize(storm_at[i].xyz + (r - 0.5) * storm_at[i].w * 1.3);
			ng += vec3(0.66, 0.74, 1.0) * exp(-length(q - at) / 0.014) * step(0.45, r.x) * exp(-f * 7.0) * (0.6 + 0.4 * sin(f * 60.0)) * (0.3 + cl) * 0.8;
		}
		// aurora: thin folded ribbons round the magnetic pole, rose and violet
		vec3 mp = normalize(vec3(0.16, 0.98, 0.10)) * sign(q.y); float colat = acos(clamp(dot(q, mp), -1.0, 1.0));
		if (colat < 0.60) {
			float slow = vnoise(vec3(q.xz * 6.0, clock * 0.035)), fold = slow * 0.085 + vnoise(vec3(q.xz * 21.0, clock * 0.07)) * 0.020; vec3 aur = vec3(0.0);
			for (int i = 0; i < 3; i++) {
				float x = colat - 0.300 - float(i) * 0.026 - fold * (1.0 - 0.25 * float(i)), on = smoothstep(0.42, 0.78, vnoise(vec3(q.xz * 9.0 + float(i) * 5.0, clock * 0.05))), rays = 0.45 + 0.75 * vnoise(vec3(q.xz * 190.0, clock * 0.30 + float(i) * 9.0));
				aur += (vec3(1.0, 0.34, 0.50) * exp(-sq(x / 0.0030)) * rays * 0.62 + vec3(0.40, 0.30, 0.95) * exp(-abs(x) / 0.0145) * step(x, 0.0) * 0.26 * rays + vec3(0.28, 0.18, 0.62) * exp(-abs(x) / 0.040) * 0.055) * on;
			}
			ng += aur * 0.36;
		}
		ground += ng * dark;
		if (full) { vec2 soft = textureLod(living_data, uv, max(l, 3.5)).rg; ground = scan(ground, q, s, nv, spread, sat(0.50 - 0.62 * sq(q.y) + 0.24 * mu + (1.0 - soft.g) * 0.15 - soft.r * 0.60 + 0.22 * (vnoise(q * 4.0) - 0.5) + 0.10 * (vnoise(q * 11.0) - 0.5)), ng); }
	}
	vec4 o = join(a, k, rd, s, ground, TOP, steps, 2.6);
		if (full) o.rgb += scan_shells(k.r0, normalize(k.closest), px * dot(cc, rd), H);
	return o;
}
#endif

// ================================================================== the ice moon
#ifdef ICE
uniform sampler2D ice_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ice_height : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 parent_dir = vec3(0.0, 1.0, 0.0);  // where the ocean world hangs, ship frame
uniform vec4 vents[8];                          // geysers: xyz direction on the moon, w height

vec4 ice_world(vec3 c, mat3 turn, vec3 rd0, vec3 s0, float px, bool full) {
	vec3 rd = turn * rd0, cc = turn * c, s = turn * s0; Look k = look_at_globe(cc, rd, px, full ? 1.16 : 1.0);
	if (!k.any) return vec4(0.0);
	vec4 o = vec4(0.0);
	if (k.cover > 0.0) {
		vec3 q = k.p, v = -rd; float mu = dot(q, s), nv = max(dot(q, v), 0.02), foot = px * k.t, l = map_lod(foot, nv), spread = foot / sqrt(nv); vec2 uv = globe(q);
		vec3 alb = textureLod(ice_map, uv, l).rgb, N = q; float hh = textureLod(ice_height, uv, l).r, fr = 0.5;
		if (full) {
			vec3 d1 = tri(detail_tile, q, 6.0, spread), d2 = tri(detail_tile, q, 27.0, spread); fr = d2.b;
			N = normalize(q + lean(ice_height, uv, q, l, 0.0064, 0) + lean_tile(q, 9.0, spread, 0.00036) + lean_tile(q, 41.0, spread, 0.00011));
			alb *= 0.90 + 0.12 * d1.b + 0.12 * d2.b;
		}
		// tall ridges throw shadow when the star is low
		vec3 e = east_of(q), n = cross(q, e); float cs = max(sqrt(1.0 - q.y * q.y), 0.1); vec2 toward = vec2(dot(s, e) / cs * 0.15915494, -dot(s, n) * 0.31830989); float sh = 0.0;
		if (full) for (int i = 1; i < 4; i++) sh = max(sh, textureLod(ice_height, uv + toward * float(i) * 0.0011, l).r - hh - float(i) * 0.035 * max(mu, 0.02) / 0.35);
		float day = smoothstep(-0.015, 0.035, mu), nl = max(dot(N, s), 0.0), lom = nl / max(nl + max(dot(N, v), 0.05), 0.1);
		vec3 light = light_col * day * mix(nl, lom * 1.25, 0.42) * (1.0 - 0.70 * smoothstep(0.0, 0.16, sh));
		vec3 col = alb * 0.3183 * light + alb * vec3(0.55, 0.72, 0.95) * 0.0045 * light_col * smoothstep(-0.05, 0.4, mu);
		float inner = pow(max(dot(N, normalize(s + v)), 0.0), 34.0) * 0.16 * day * (0.4 + fr); col += light_col * inner * alb;      // glaze
		vec3 pd = turn * parent_dir; col += alb * vec3(0.020, 0.036, 0.046) * max(dot(N, pd), 0.0);              // light sent back by the ocean world
		if (full) { vec3 sf = textureLod(ice_map, uv, max(l, 3.5)).rgb; float warm = 0.14 + 0.24 * max(mu, 0.0) + (sf.r - sf.b) * 1.1; float vent = 0.0;
			for (int i = 0; i < 8; i++) { float d = length(q - vents[i].xyz); vent = max(vent, exp(-sq(d / 0.05))); }
			col = scan(col, q, s, nv, spread, sat(warm + vent * 0.7), vec3(0.24, 0.34, 0.5) * vent * 0.10); }
		o = vec4(col * k.cover, k.cover);
	}
	if (full) {                                                                 // geysers: thin fans of ice dust standing on the limb
		float b = dot(cc, rd); vec3 jets = vec3(0.0);
		for (int i = 0; i < 8; i++) {
			vec3 g = vents[i].xyz; float ht = vents[i].w; vec3 w = -cc - g; float bd = dot(rd, g), den = 1.0 - bd * bd; if (den < 1e-4) continue;
			float dw = dot(rd, w), gw = dot(g, w), tr = (bd * gw - dw) / den, z = (gw - bd * dw) / den;
			if (tr < 0.0 || z < 0.0 || z > ht * 1.15 || (k.cover > 0.5 && tr > k.t + 0.02)) continue;
			vec3 at = rd * tr - cc; float dist = length(at - g * (1.0 + z)), y = z / ht, wd = 0.004 + 0.34 * z * (0.6 + 0.5 * y);
			vec3 sd = normalize(cross(g, vec3(0.3, 0.8, 0.5))); float n = vnoise(vec3(dot(at - g, sd) * 90.0, z * 34.0 - clock * 0.35, float(i) * 9.0)) * 0.6 + vnoise(vec3(dot(at - g, sd) * 220.0, z * 80.0 - clock * 0.8, float(i) * 5.0)) * 0.4;
			float fan = exp(-1.6 * sq(dist / wd)) * pow(1.0 - min(y / 1.15, 1.0), 1.7) * (0.35 + 1.1 * n) * (0.010 / (0.010 + z * 0.55)), lit = smoothstep(-0.10, 0.06, dot(normalize(at), s) + sqrt(max(0.0, 2.0 * z)));
			jets += vec3(0.80, 0.90, 1.0) * fan * lit;
		}
		float mu = dot(rd, s); o.rgb += jets * light_col * (0.10 + 0.55 * pow(sat(mu), 6.0));
		o.rgb += scan_shells(k.r0, normalize(k.closest), px * b, 0.004);
	}
	return o;
}
#endif

// ================================================================== the ember world
#ifdef EMBER
uniform sampler2D ember_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ember_data : filter_linear_mipmap_anisotropic, repeat_enable;

vec3 lava(float h) { return mix(vec3(0.55, 0.022, 0.001), mix(vec3(1.9, 0.30, 0.018), vec3(4.2, 1.85, 0.42), smoothstep(0.55, 1.0, h)), smoothstep(0.12, 0.62, h)) * smoothstep(0.03, 0.42, h); }

vec4 ember_world(vec3 c, mat3 turn, vec3 rd0, vec3 s0, float px) {
	const float H = 0.0066, TOP = 1.0 + H * 8.5;
	vec3 rd = turn * rd0, cc = turn * c, s = turn * s0; Look k = look_at_globe(cc, rd, px, TOP);
	if (!k.any) return vec4(0.0);
	vec3 ground = vec3(0.0);
	if (k.cover > 0.0) {
		vec3 q = k.p, v = -rd; float mu = dot(q, s), nv = max(dot(q, v), 0.02), foot = px * k.t, l = map_lod(foot, nv), spread = foot / sqrt(nv); vec2 uv = globe(q);
		vec3 alb = textureLod(ember_map, uv, l).rgb, dat = textureLod(ember_data, uv, l).rgb;
		vec3 d1 = tri(detail_tile, q, 7.0, spread), d2 = tri(detail_tile, q, 29.0, spread);
		vec3 N = normalize(q + lean(ember_data, uv, q, l, 0.0105, 0) + lean_tile(q, 13.0, spread, 0.0010) + lean_tile(q, 47.0, spread, 0.00030));
		alb *= 0.55 + 0.55 * d1.b + 0.45 * d2.b;
		float day = smoothstep(-0.02, 0.08, mu), path = min(air_path(1.0 / H, max(mu, 0.0)), 26.0); vec3 sunlight = exp(-vec3(0.030, 0.075, 0.19) * path) * light_col;
		ground = alb * 0.3183 * (sunlight * max(dot(N, s), 0.0) * day + vec3(0.12, 0.085, 0.045) * smoothstep(-0.15, 0.3, mu) * light_col);
		// sulphur cloud, torn into veils
		vec2 du = uv * vec2(9.0, 7.0) + vec2(clock * 0.0004, 0.0); float lf = max(0.0, log2(spread * 1.4 * float(textureSize(detail_tile, 0).x)));
		float hz = smoothstep(0.42, 0.95, dat.b * 0.85 + 0.62 * (textureLod(detail_tile, du, lf).r - 0.5) + 0.36 * (textureLod(detail_tile, du * 3.7 + 0.2, lf + 1.9).r - 0.5) + 0.12);
		// molten rock: cracks wander and breathe, a dark crust floats on them
		float hot = sat(dat.g * (1.10 + 0.55 * (d2.b - 0.5)) - 0.30 * (1.0 - d1.b) * (1.0 - dat.g)), beat = 0.86 + 0.14 * sin(clock * 0.35 + d1.r * 9.0 + q.x * 20.0);
		vec3 glow = lava(hot * beat); float near = textureLod(ember_data, uv, l + 3.6).g; glow += vec3(0.62, 0.085, 0.008) * sq(near) * 1.1;
		float dim = mix(1.0, 0.30, smoothstep(-0.05, 0.35, mu));
		ground += glow * (0.62 * dim) * (1.0 - 0.72 * hz);
		ground = mix(ground, vec3(0.62, 0.45, 0.17) * 0.3183 * (sunlight * (max(mu, 0.0) * 0.9 + 0.06 * day) + 0.03 * light_col * smoothstep(-0.1, 0.3, mu)) + vec3(0.16, 0.028, 0.004) * near * dim, hz * 0.66);
		vec3 flash = vec3(0.0);
		for (int i = 0; i < 6; i++) if (storm_at[i].w > 0.0) {
			float tt = clock * 1.35 + float(i) * 2.3; vec3 r = rnd3(ivec3(int(floor(tt)), i, 31)); float f = fract(tt); vec3 at = normalize(storm_at[i].xyz + (r - 0.5) * storm_at[i].w * 1.6); float d = length(q - at);
			float bolt = smoothstep(0.86, 0.97, 1.0 - abs(vnoise(q * 95.0 + float(i) * 7.0) * 0.62 + vnoise(q * 240.0) * 0.38 - 0.5) * 2.0);
			flash += vec3(0.78, 0.74, 1.0) * (exp(-d / 0.018) * 0.9 + bolt * exp(-sq(d / 0.05)) * 1.6) * step(0.35, r.x) * exp(-f * 6.0) * (0.65 + 0.35 * sin(f * 70.0)) * (0.35 + hz);
		}
		ground += flash * smoothstep(0.15, -0.10, mu) * 0.85;
		ground = scan(ground, q, s, nv, spread, sat(0.40 + 0.20 * mu + hot * 0.95 + near * 0.6 - 0.1 * dat.r), glow * 0.22 + flash * 0.3);
	}
	Air a; a.ray = vec3(0.090, 0.085, 0.060); a.absorb = vec3(0.004, 0.030, 0.130); a.haze = 0.055; a.haze_tint = vec3(1.0, 0.70, 0.30); a.height = H; a.haze_h = 0.62; a.g = 0.68; a.soft = 0.30;
	vec4 o = join(a, k, rd, s, ground, TOP, 12, 0.92);
	o.rgb += scan_shells(k.r0, normalize(k.closest), px * dot(cc, rd), H);
	return o;
}
#endif

// ================================================================== the banded giant
#ifdef GIANT
uniform sampler2D giant_map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ring_strip : source_color, filter_linear_mipmap, repeat_disable;
const float RI = 1.32, RO = 2.42;

vec4 ring_at(float r, float foot) {
	float x = (r - RI) / (RO - RI); if (x < 0.0 || x > 1.0) return vec4(0.0);
	return textureLod(ring_strip, vec2(x, 0.5), max(0.0, log2(foot / (RO - RI) * 2048.0)));
}

vec4 giant_world(vec3 c, mat3 turn, vec3 rd0, vec3 s0, float px) {
	const float H = 0.0034, TOP = 1.0 + H * 9.0;
	vec3 rd = turn * rd0, cc = turn * c, s = turn * s0; Look k = look_at_globe(cc, rd, px, TOP); vec4 o = vec4(0.0);
	if (k.any) {
		vec3 ground = vec3(0.0);
		if (k.cover > 0.0) {
			vec3 q = k.p, v = -rd; float mu = dot(q, s), nv = max(dot(q, v), 0.02), foot = px * k.t, l = map_lod(foot, nv), spread = foot / sqrt(nv); vec2 uv = globe(q);
			float lf = max(0.0, log2(spread * 0.32 * float(textureSize(detail_tile, 0).x))); vec3 alb = textureLod(giant_map, uv, l).rgb; vec2 w = uv + vec2(lum(alb) * 0.02, lum(alb) * 0.006);
			float f1 = textureLod(detail_tile, w * vec2(9.0, 15.0), lf + 1.0).r - 0.5, f2 = textureLod(detail_tile, w * vec2(31.0, 47.0) + 0.3, lf + 2.5).r - 0.5, f3 = textureLod(detail_tile, w * vec2(97.0, 131.0) + 0.3, lf + 4.0).r - 0.5;
			alb *= 1.0 + 0.34 * f1 + 0.30 * f2 + 0.22 * f3;
			// shadow of the rings, striped across the cloud tops
			float shade = 1.0, ty = -q.y / (abs(s.y) > 1e-4 ? s.y : 1e-4); if (ty > 0.0) shade = 1.0 - 0.90 * ring_at(length(q.xz + s.xz * ty), foot * 2.0 + 0.002).a;
			float day = smoothstep(-0.05, 0.16, mu) * (max(mu, 0.0) * 0.92 + 0.05), path = min(air_path(1.0 / H, max(mu, 0.0)), 26.0);
			ground = alb * 0.3183 * light_col * day * shade * exp(-vec3(0.018, 0.040, 0.085) * path) * 1.15;
			ground += alb * light_col * 0.0035 * smoothstep(-0.3, 0.1, q.y * sign(s.y));                          // light thrown back by the rings
			vec3 fl = vec3(0.0); for (int i = 0; i < 6; i++) if (storm_at[i].w > 0.0) { float tt = clock * 1.1 + float(i) * 1.9; vec3 r = rnd3(ivec3(int(floor(tt)), i, 51)); float f = fract(tt); vec3 at = normalize(storm_at[i].xyz + (r - 0.5) * storm_at[i].w * 2.0); fl += vec3(0.7, 0.78, 1.0) * exp(-length(q - at) / 0.010) * step(0.5, r.x) * exp(-f * 7.0); }
			ground += fl * smoothstep(0.1, -0.1, mu) * 0.6;
			ground = scan(ground, q, s, nv, spread, sat(0.30 + 0.55 * lum(alb) - 0.25 * sq(q.y) + 0.12 * mu), fl * 0.3);
		}
		Air a; a.ray = vec3(0.030, 0.052, 0.098); a.absorb = vec3(0.002, 0.010, 0.030); a.haze = 0.030; a.haze_tint = vec3(1.0, 0.90, 0.74); a.height = H; a.haze_h = 0.8; a.g = 0.66; a.soft = 0.3;
		o = join(a, k, rd, s, ground, TOP, 10, 0.9);
		o.rgb += scan_shells(k.r0, normalize(k.closest), px * dot(cc, rd), H);
	}
	// the rings
	float flat_y = abs(rd.y) > 1e-6 ? rd.y : 1e-6, t = cc.y / flat_y;
	if (t > 0.0 && !(k.cover > 0.5 && t > k.t)) {
		vec3 p = rd * t - cc; float r = length(p), foot = px * t / max(abs(rd.y), 0.03); vec4 g = ring_at(r, foot);
		if (g.a > 0.001) {
			float along = dot(p, s), shade = along < 0.0 ? smoothstep(0.988, 1.012, length(p - s * along)) : 1.0, mu = dot(rd, s);
			float same = sign(s.y) == sign(cc.y) ? 0.0 : 1.0;                    // are we on the lit side?
			float az = atan(p.x, p.z), grit = 0.86 + 0.28 * vnoise(vec3(r * 900.0, az * 60.0 / max(foot * 600.0, 1.0), 2.0));
			float back = g.a * (0.75 + 0.45 * sq(sat(-mu))), through = g.a * (1.0 - g.a) * 1.5 * (0.35 + 2.6 * pow(sat(mu), 8.0));
			vec3 col = g.rgb * light_col * 0.3183 * mix(through, back, same) * (0.35 + 0.65 * abs(s.y)) * 1.55 * shade * grit + g.rgb * light_col * g.a * 0.0018;
			float al = g.a * mix(0.94, 0.80, smoothstep(0.1, 0.6, abs(rd.y)));
			o = vec4(col + o.rgb * (1.0 - al), 1.0 - (1.0 - o.a) * (1.0 - al));
		}
	}
	return o;
}
#endif

// ================================================================== the other worlds, far off in the sky
uniform vec4 other_at[4];                       // centre in radii from the camera; w = kind (0 living, 1 ice, 2 ember, 3 giant), below 0 unused
uniform vec3 other_col[4];
uniform vec3 other_pole = vec3(0.3, 0.9, 0.2);

vec4 far_world(int i, vec3 rd, float px) {
	vec4 w = other_at[i]; if (w.w < -0.5) return vec4(0.0);
	float b = dot(w.xyz, rd); if (b <= 0.0) return vec4(0.0);
	vec3 q = rd * b - w.xyz; float r0 = length(q), edge = px * b; if (r0 > max(2.6, edge * 9.0)) return vec4(0.0);
	float phase = 0.5 + 0.5 * dot(-normalize(w.xyz), star_dir);
	if (edge > 0.55) {                                                          // too small for a disc: a steady bright point
		float a = r0 / edge; return vec4(other_col[i] * phase * (exp(-0.5 * a * a / 0.55) * 4.2 + 0.05 / (1.0 + a * a)) , 0.0);
	}
	vec4 o = vec4(0.0); float cover = clamp(0.5 + (1.0 - r0) / edge, 0.0, 1.0); vec3 p = normalize(rd * (b - sqrt(max(0.0, 1.0 - r0 * r0))) - w.xyz);
	if (cover > 0.0) {
		float mu = max(dot(p, star_dir), 0.0); vec3 alb = other_col[i];
		if (w.w > 2.5) alb *= 0.75 + 0.35 * sin(dot(p, other_pole) * 17.0) + 0.12 * sin(dot(p, other_pole) * 41.0);
		o = vec4(alb * mu * light_col * 0.3183 * cover, cover);
	}
	if (w.w > 2.5) {                                                            // the giant keeps its rings at any size
		float t = dot(w.xyz, other_pole) / dot(rd, other_pole); vec3 h = rd * t - w.xyz; float r = length(h);
		if (t > 0.0 && !(cover > 0.5 && t > b)) { float g = smoothstep(1.30, 1.42, r) * (1.0 - smoothstep(2.28, 2.42, r)) * (1.0 - 0.85 * exp(-sq((r - 1.98) / 0.05))); o = mix(o, vec4(vec3(0.62, 0.52, 0.40) * light_col * 0.16, 1.0), g * 0.8); }
	}
	return o;
}
