shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Earth, ray traced on a full screen card so the limb is a perfect curve. The desert uses the same camera and map.
uniform sampler2D surface : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D clouds : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D height : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bath : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform float desert = 0.0;
uniform vec3 centre = vec3(0.0, 0.0, -4.0);
uniform float spin = 0.0; uniform float longitude = 43.0; uniform float latitude = -30.0; uniform float roll = 21.0;
uniform vec3 sun = vec3(0.72, 0.68, 0.10);
uniform float clock = 0.0;
const float AIR = 1.022;
vec3 h3(vec2 p) { vec3 h = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973)); h += dot(h, h.yzx + 33.33); return fract((h.xxy + h.yzz) * h.zyx); }
vec2 sphere(vec3 o, vec3 d, float r) { float b = dot(o, d), c = dot(o, o) - r * r, h = b * b - c; if (h < 0.0) return vec2(1e9, -1e9); h = sqrt(h); return vec2(-b - h, -b + h); }
vec3 geo(vec3 n) { float t = radians(roll); vec2 xy = mat2(vec2(cos(t), -sin(t)), vec2(sin(t), cos(t))) * n.xy; float a = radians(latitude); vec2 yz = mat2(vec2(cos(a), -sin(a)), vec2(sin(a), cos(a))) * vec2(xy.y, n.z); return vec3(xy.x, yz.x, yz.y); }
vec2 guv(vec3 n) { vec3 g = geo(n); return vec2(0.5 + (atan(g.x, g.z) + radians(longitude - spin)) / TAU, 0.5 - asin(clamp(g.y, -1.0, 1.0)) / PI); }
vec4 T(sampler2D s, vec2 uv, vec2 dx, vec2 dy) { return textureGrad(s, uv, dx, dy); }
float weather(vec2 uv, vec2 dx, vec2 dy) { vec2 w = vec2(clock * 0.00010, 0.0); float b = T(clouds, uv + w, dx, dy).r; float c = T(clouds, uv * 1.0 + vec2(-0.278, 0.168) - w * 0.6, dx, dy).r; float d = T(clouds, uv * 3.0 + vec2(0.13, 0.41), dx * 3.0, dy * 3.0).r; float s = b + (1.0 - b) * c * 0.40 * (1.0 - smoothstep(0.60, 0.78, uv.y)); return clamp(s * (0.86 + 0.34 * d) + s * (1.0 - s) * (d - 0.4) * 0.5, 0.0, 1.0); }
float km(vec2 uv, vec2 dx, vec2 dy) { return T(height, uv, dx, dy).r * 6.4 + (T(bath, uv, dx, dy).r - 1.0) * 8.0; }
// optical depth of the air from a point towards the sun, in units that suit the thin shell used here
vec3 air_light(vec3 o, vec3 d, float t0, float t1, vec3 s, vec3 beta, float mie, out vec3 trans) {
	vec3 sum = vec3(0.0), od = vec3(0.0); float dt = (t1 - t0) / 14.0; float mu = dot(d, s); float pr = 0.75 * (1.0 + mu * mu); float g = 0.76; float pm = 0.119 * (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * mu, 1.5) * 4.0;
	for (int i = 0; i < 14; i++) {
		vec3 p = o + d * (t0 + dt * (float(i) + 0.5)); float r = length(p); float hh = max(r - 1.0, 0.0) / (AIR - 1.0); float den = exp(-hh * 4.6) * (1.0 - smoothstep(0.85, 1.0, hh)); float c = dot(p / r, s);
		float path = 1.0 / (max(c, 0.0) + 0.09 * exp(-max(c, 0.0) * 9.0) + 0.012) * smoothstep(-0.24, 0.05, c); float shade = smoothstep(-0.20, 0.06, c);
		od += beta * den * dt; vec3 tr = exp(-od - beta * den * path * 0.0052 * 1.0); sum += tr * den * dt * shade * (beta * pr + vec3(mie) * pm);
	}
	trans = exp(-od); return sum;
}
void vertex() { POSITION = vec4(VERTEX.xy * 2.0, 0.5, 1.0); }
void fragment() {
	vec4 q = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, 1.0, 1.0); vec3 d = normalize(q.xyz / q.w); vec3 o = -centre; vec3 s = normalize(sun);
	vec3 col = vec3(0.0); vec2 hit = sphere(o, d, 1.0), sh = sphere(o, d, AIR);
	vec3 up = normalize(d); vec2 sp = vec2(atan(up.x, -up.z), asin(up.y)); 
	for (int i = 0; i < 3; i++) { float sc = (i == 0) ? 620.0 : (i == 1) ? 300.0 : 130.0; vec2 p = sp * sc + float(i) * 37.0; vec3 h = h3(floor(p)); vec2 e = (fract(p) - 0.2 - 0.6 * h.xy) * (i == 2 ? 9.0 : 6.0); col += mix(vec3(0.75, 0.85, 1.0), vec3(1.0, 0.86, 0.7), h.y) * exp(-dot(e, e) * 1.6) * pow(h.z, i == 2 ? 150.0 : 260.0) * (i == 2 ? 1.5 : 0.6); }
	float mw = texture(noise, sp * vec2(0.35, 0.5) + 0.2).r * texture(noise, sp * 1.3).b; col += vec3(0.010, 0.012, 0.018) * mw * exp(-pow((sp.y - 0.12 - sp.x * 0.45) * 5.0, 2.0)) * 1.4;
	float px = fwidth(length(cross(o, d))); float edge = clamp((1.0 - length(cross(o, d))) / max(px, 1e-6), 0.0, 1.0);
	vec3 n0 = normalize(o + d * (edge > 0.0 && hit.x < 1e8 ? hit.x : -dot(o, d))); vec2 uv = guv(n0); vec2 dx = dFdx(uv), dy = dFdy(uv); if (abs(dx.x) > 0.3) dx = vec2(0.0005, 0.0); if (abs(dy.x) > 0.3) dy = vec2(0.0, 0.0005);
	if (hit.x < 1e8 && edge > 0.0) {
		vec3 n = n0; float mu = dot(n, s); vec3 lit;
		float day = smoothstep(-0.10, 0.22, mu) * (0.30 + 0.95 * max(mu, 0.0)); vec3 sunc = mix(vec3(1.0, 0.42, 0.18), vec3(1.0, 0.965, 0.91), smoothstep(-0.02, 0.34, mu)); vec3 view = -d;
		if (desert < 0.5) {
			vec3 land = T(surface, uv, dx, dy).rgb; float water = 1.0 - smoothstep(0.02, 0.075, max(land.r, land.g)); float e = 0.0006;
			float hc = T(height, uv, dx, dy).r; float he = T(height, guv(normalize(n + s * e * 1.6)), dx, dy).r, hw = T(height, guv(normalize(n - s * e * 1.6)), dx, dy).r; float rel = clamp(1.0 + (hw - he) * 7.0, 0.45, 1.6);
			vec3 ground = land * vec3(1.02, 1.0, 0.86) * rel; float forest = smoothstep(0.005, 0.06, land.g - max(land.r, land.b)); ground += forest * vec3(0.010, 0.055, 0.006) + vec3(0.012, 0.014, 0.012);
			float dep = 1.0 - T(bath, uv, dx, dy).r; vec3 sea = mix(vec3(0.006, 0.080, 0.105), vec3(0.0018, 0.016, 0.050), smoothstep(0.0, 0.30, dep)); sea += vec3(0.0, 0.05, 0.045) * exp(-dep * 40.0);
			vec3 base = mix(ground, sea, water); float cl = weather(uv, dx, dy); vec2 su = guv(normalize(n + s * 0.0042 / max(mu, 0.22))); float cs = weather(su, dx, dy); base *= 1.0 - 0.72 * smoothstep(0.12, 0.75, cs) * smoothstep(0.0, 0.2, mu);
			lit = base * day * sunc * 1.9;
			vec2 wv = (texture(noise, uv * vec2(900.0, 450.0)).ra - 0.5) * 0.05 + (texture(noise, uv * vec2(70.0, 35.0)).rg - 0.5) * 0.06; vec3 wn = normalize(n + vec3(wv, 0.0)); float sp1 = max(dot(reflect(-s, wn), view), 0.0); float fres = 0.02 + 0.98 * pow(1.0 - max(dot(n, view), 0.0), 5.0);
			lit += water * sunc * smoothstep(0.0, 0.15, mu) * (1.0 - smoothstep(0.05, 0.6, cl)) * (pow(sp1, 22.0) * 0.55 + pow(sp1, 160.0) * 2.2 + pow(sp1, 5.0) * 0.07) * (0.55 + 2.0 * fres);
			float ce = weather(guv(normalize(n + s * 0.0019)), dx, dy), cw = weather(guv(normalize(n - s * 0.0019)), dx, dy); float cr = clamp(0.80 + (cw - ce) * 1.9, 0.28, 1.55); float cov = smoothstep(0.06, 0.66, cl);
			vec3 cc = vec3(0.90, 0.93, 0.98) * (0.55 + 0.6 * cl) * cr; vec3 clit = cc * (smoothstep(-0.16, 0.24, mu) * (0.24 + 0.95 * max(mu, 0.0))) * sunc * 1.45 + vec3(0.03, 0.05, 0.09) * smoothstep(-0.25, 0.1, mu); lit = mix(lit, clit, cov);
			float nt = 1.0 - smoothstep(-0.16, 0.03, mu); vec3 cit = texture(noise, uv * vec2(46.0, 23.0)).rga; float town = smoothstep(0.60, 0.92, cit.x) * smoothstep(0.45, 0.8, texture(noise, uv * vec2(240.0, 120.0)).b) * smoothstep(0.5, 0.9, texture(noise, uv * vec2(700.0, 350.0)).a); float coast = smoothstep(0.55, 0.0, hc * 3.0);
			lit += vec3(1.0, 0.62, 0.28) * town * coast * (1.0 - water) * nt * (1.0 - cov * 0.8) * 0.45;
		} else {
			float h = km(uv, dx, dy); float depth = max(-h, 0.0); float basin = smoothstep(0.003, 0.10, depth); float co = T(surface, uv, dx, dy).r; vec2 g = uv * vec2(360.0, 180.0);
			float du = texture(noise, g * 0.012).r - 0.5, d2 = texture(noise, g * 0.05).r - 0.5, d3 = texture(noise, g * 0.21).g - 0.5, d4 = texture(noise, g * 0.8).a - 0.5; float dust = du + 0.6 * d2 + 0.35 * d3 + 0.18 * d4;
			vec3 rock = mix(vec3(0.30, 0.105, 0.040), vec3(0.72, 0.43, 0.20), clamp(0.10 + co * 0.95 + dust * 0.5, 0.0, 1.0)); vec3 silt = mix(vec3(0.62, 0.45, 0.275), vec3(0.22, 0.115, 0.065), smoothstep(0.10, 4.6, depth)) * (1.0 + dust * 0.5);
			vec3 land = mix(rock, silt, basin); float salt = smoothstep(3.4, 5.6, depth + 1.1 * dust) * smoothstep(-0.15, 0.55, d2 * 1.6 + d3); land = mix(land, vec3(0.62, 0.50, 0.37), salt * 0.55); land = mix(land, vec3(0.075, 0.032, 0.022), smoothstep(5.2, 6.6, depth + 0.9 * dust) * 0.72);
			float shore = exp(-pow((depth - 0.12) * 9.0, 2.0)); land = mix(land, vec3(0.85, 0.74, 0.58), shore * 0.35); float e = 0.00062; float f = km(guv(normalize(n + s * e)), dx, dy), b = km(guv(normalize(n - s * e)), dx, dy); land *= clamp(1.0 + (b - f) * 0.85, 0.30, 1.6);
			lit = land * day * sunc * 1.55; float st = texture(noise, uv * vec2(5.0, 9.0) + vec2(clock * 0.0006, 0.0)).r; float st2 = texture(noise, uv * vec2(16.0, 40.0) + st * 0.2).g; float storm = smoothstep(0.52, 0.86, st) * (0.5 + 0.7 * st2); lit = mix(lit, vec3(0.66, 0.40, 0.21) * day * sunc * 1.25, storm * 0.42);
		}
		vec3 tr; vec3 beta = desert > 0.5 ? vec3(3.4, 5.2, 8.4) * 0.40 : vec3(4.6, 11.0, 26.0) * 0.52; vec3 al = air_light(o, d, max(sh.x, 0.0), hit.x, s, beta, desert > 0.5 ? 2.6 : 0.8, tr);
		vec3 airc = al * (desert > 0.5 ? vec3(3.0, 1.75, 0.95) : vec3(1.75, 1.95, 2.15)); col = mix(col, lit * tr + airc, edge);
	}
	if (edge < 1.0 && sh.x < 1e8) { vec3 tr; vec3 beta = desert > 0.5 ? vec3(3.4, 5.2, 8.4) * 0.40 : vec3(4.6, 11.0, 26.0) * 0.52; vec3 al = air_light(o, d, max(sh.x, 0.0), sh.y, s, beta, desert > 0.5 ? 2.6 : 0.8, tr); vec3 airc = al * (desert > 0.5 ? vec3(3.0, 1.75, 0.95) : vec3(1.75, 1.95, 2.15)); col = mix(col * tr + airc, col, edge); }
	ALBEDO = max(col, vec3(0.0));
}
