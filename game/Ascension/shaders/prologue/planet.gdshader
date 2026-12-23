shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Earth from Praj's first prologue: the same angle, the same light, the same slow turn. The film shows the middle strip of that 16:9 picture.
// Everything is mixed in screen colours, as it was there, and turned into light only at the end.
uniform sampler2D surface : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D clouds : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D height : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D bath : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float desert = 0.0;
uniform vec2 centre = vec2(0.320, 0.897); // of the whole screen
uniform float radius = 0.677;             // of the screen's height
uniform float longitude = 43.0;
uniform float latitude = -30.0;
uniform float roll = 21.0;
uniform float spin = 0.0;                 // degrees turned so far
uniform vec3 sunlight = vec3(0.74, 0.76, -0.025);

vec2 globe(vec3 n) {
	float t = radians(roll), a = radians(latitude);
	vec2 xy = mat2(vec2(cos(t), -sin(t)), vec2(sin(t), cos(t))) * n.xy;
	vec2 yz = mat2(vec2(cos(a), -sin(a)), vec2(sin(a), cos(a))) * vec2(xy.y, n.z);
	return vec2(0.5 + (atan(xy.x, yz.y) + radians(longitude - spin)) / TAU, 0.5 - asin(clamp(yz.x, -1.0, 1.0)) / PI);
}
vec3 hash23(vec2 p) { vec3 h = fract(p.xyx * vec3(0.1031, 0.1030, 0.0973)); h += dot(h, h.yzx + 33.33); return fract((h.xxy + h.yzz) * h.zyx); }
float stars(vec2 p, float size) {
	vec3 h = hash23(floor(p)); vec2 d = (fract(p) - 0.18 - 0.64 * h.xy) * size; float r2 = dot(d, d) / (0.5 + 2.0 * pow(h.z, 28.0));
	return (exp(-r2) + 0.07 * exp(-r2 * 0.16)) * pow(h.z, 21.0);
}
vec3 veil(vec2 uv) { vec2 o = uv * vec2(16.0 / 9.0, 1.0) - vec2(1.04, -0.23); return vec3(0.024, 0.036, 0.055) + vec3(0.094, 0.134, 0.212) * exp(-1.65 * dot(o, o)); }
vec3 space(vec2 q) { return vec3(0.84, 0.9, 1.0) * (stars(q * 57.0, 24.0) * 0.34 + stars(q * 15.0 + 17.0, 42.0) * 0.73 + stars(q * 5.0 + 10.0, 58.0) * 0.6); }

float weather(vec2 uv) { float b = texture(clouds, uv).r, w = texture(clouds, uv + vec2(-0.278, 0.168)).r; return b + (1.0 - b) * w * 0.435 * (1.0 - smoothstep(0.60, 0.78, uv.y)); }

vec3 living(vec3 n, vec3 sun) {
	float mu = dot(n, sun), day = smoothstep(-0.24, 0.68, mu), edge = 1.0 - n.z;
	vec3 land = texture(surface, globe(n)).rgb; float water = 1.0 - smoothstep(0.02, 0.075, max(land.r, land.g));
	vec3 ocean = vec3(0.012, 0.103, 0.228) + land * vec3(0.17, 0.48, 0.64), terrain = land * vec3(0.80, 0.86, 0.76) + vec3(0.025, 0.062, 0.105);
	terrain += smoothstep(0.005, 0.065, land.g - max(land.r, land.b)) * vec3(0.092, 0.165, 0.022);
	vec3 ground = mix(terrain, ocean, water); float spec = max(dot(n, normalize(sun + vec3(0.0, 0.0, 1.0))), 0.0);
	ground += water * vec3(0.88, 0.95, 1.0) * (0.88 * pow(spec, 95.0) + 0.27 * pow(spec, 11.0));
	// ridges of cloud are lit from the sun's side, and shade the sea beneath
	vec2 xy = n.xy / 1.002; vec3 cn = vec3(xy, sqrt(max(0.0, 1.0 - dot(xy, xy)))); vec2 uv = globe(cn), st = globe(normalize(cn + 0.00165 * sun)) - uv;
	float density = weather(uv), forward = weather(uv + st), back = weather(uv - st), shadow = weather(globe(normalize(n + 0.0025 * sun / max(mu, 0.24))));
	float relief = clamp(0.735 + (back - forward) * 1.68, 0.24, 1.47), cover = smoothstep(0.0, 0.565, density);
	vec3 cloud = mix(vec3(0.663, 0.76, 0.91), vec3(0.92, 0.96, 1.0), day) * (0.635 + 0.365 * density) * relief;
	vec3 albedo = mix(ground * (1.0 - 0.67 * shadow), cloud, cover);
	vec3 lit = albedo * smoothstep(-0.28, 0.36, mu) * (0.39 + 0.61 * max(mu, 0.0)) + cloud * cover * smoothstep(-0.45, 0.45, mu) * 0.26;
	lit += terrain * (1.0 - water) * (1.0 - cover) * 0.14 * smoothstep(-0.31, 0.08, mu) + vec3(0.30, 0.28, 0.22) * pow(spec, 72.0) * cover + vec3(0.052, 0.155, 0.275) * day * (0.35 + edge);
	lit = mix(lit, vec3(0.026, 0.37, 0.77), pow(edge, 3.0) * day);
	return min(lit, vec3(0.65)) + 0.35 * (1.0 - exp(-max(lit - 0.65, vec3(0.0)) / 0.35));
}

float grain(vec2 p) { vec2 i = floor(p), f = smoothstep(vec2(0.0), vec2(1.0), fract(p)); return mix(mix(hash23(i).x, hash23(i + vec2(1, 0)).x, f.x), mix(hash23(i + vec2(0, 1)).x, hash23(i + vec2(1, 1)).x, f.x), f.y) - 0.5; }
float km(vec2 uv) { return texture(height, uv).r * 6.4 + (texture(bath, uv).r - 1.0) * 8.0; }

vec3 dry(vec3 n, vec3 sun) {
	vec2 uv = globe(n); float mu = dot(n, sun), h = km(uv), depth = max(-h, 0.0), basin = smoothstep(0.003, 0.086, depth), coast = texture(surface, uv).r; vec2 q = uv * vec2(360.0, 180.0);
	float dust = grain(q * 0.43) + 0.52 * grain(q * 1.8) + 0.25 * grain(q * 6.0) + 0.14 * grain(q * 18.0);
	float outcrops = grain(q * 0.14) + 0.42 * grain(q * 1.27), salt = smoothstep(3.35, 5.95, depth + 0.76 * dust) * smoothstep(-0.42, 0.56, outcrops + 0.23 * dust);
	vec3 rock = mix(vec3(0.48, 0.203, 0.085), vec3(0.97, 0.685, 0.38), clamp(0.12 + coast * 0.89 + dust * 0.34, 0.0, 1.0));
	vec3 silt = mix(vec3(0.91, 0.764, 0.555), vec3(0.628, 0.413, 0.254), smoothstep(0.15, 4.65, depth)) + dust * vec3(0.18, 0.178, 0.152), land = mix(rock, silt, basin);
	float wind = q.x * 1.85 + q.y + 1.1 * grain(q * 0.71) + outcrops, ridges = abs(sin(wind * 6.3 + 2.6 * grain(q * 1.41)));
	land *= 1.0 + (ridges - 0.6) * smoothstep(-0.03, 0.42, grain(q * 0.34)) * (1.0 - smoothstep(1.0, 3.0, h)) * 0.16; land = mix(land, vec3(0.95, 0.818, 0.634) + dust * 0.115, salt * 0.85);
	land *= clamp(1.0 + (km(globe(normalize(n - sun * 0.00088))) - km(globe(normalize(n + sun * 0.00088)))) * 0.895, 0.37, 1.44);
	vec3 lit = land * smoothstep(-0.28, 0.36, mu) * (0.33 + 0.67 * max(mu, 0.0)) * 1.105;
	return mix(lit, vec3(0.74, 0.536, 0.34), 0.46 * smoothstep(-0.24, 0.68, mu) * (0.13 + 0.87 * pow(1.0 - n.z, 2.0)));
}

void vertex() { POSITION = vec4(VERTEX.xy * 2.0, 0.5, 1.0); }
void fragment() {
	vec2 uv = vec2(SCREEN_UV.x, 0.5 + (SCREEN_UV.y - 0.5) * (16.0 / 9.0) * VIEWPORT_SIZE.y / VIEWPORT_SIZE.x);
	vec2 p = (uv - centre) * vec2(16.0 / 9.0, -1.0) / radius; float r = length(p); vec3 sun = normalize(sunlight); float dist = abs(1.0 - r);
	vec3 sky = veil(uv), col = sky + space(uv * vec2(16.0 / 9.0, 1.0)); float px = fwidth(r);
	vec2 b = p / max(r, 1.0); vec3 n = vec3(b, sqrt(max(0.0, 1.0 - dot(b, b)))); vec3 g = desert > 0.5 ? dry(n, sun) : living(n, sun); // worked out everywhere, so that the maps keep their sharpness right up to the edge
	col = mix(col, g + sky * (0.86 - 0.47 * smoothstep(-0.15, 0.75, dot(n, sun))), smoothstep(0.0, px, 1.0 - r));
	// wide blue scatter and one bright line of cyan on the side of the sun
	vec3 halo = vec3(0.067, 0.189, 0.36) * exp(-dist * 12.0) + vec3(0.01, 0.134, 0.30) * exp(-dist * 65.0) + vec3(0.136, 0.515, 0.37) * exp(-dist * 168.0);
	if (desert > 0.5) halo = vec3(0.24, 0.148, 0.078) * exp(-dist * 223.0) + vec3(0.078, 0.041, 0.017) * exp(-dist * 41.0);
	col = clamp(col + halo * smoothstep(-0.23, 0.98, dot(p / max(r, 0.001), sun.xy)), vec3(0.0), vec3(1.0));
	ALBEDO = mix(pow((col + 0.055) / 1.055, vec3(2.4)), col / 12.92, lessThan(col, vec3(0.04045)));
}
