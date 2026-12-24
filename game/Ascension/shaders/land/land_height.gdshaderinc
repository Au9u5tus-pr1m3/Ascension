// The shape of the ground, for anything that has to sit on it.
uniform sampler2D map_h : filter_linear, repeat_disable;
uniform sampler2D map_f : filter_linear, repeat_disable;
uniform sampler2D map_n : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D map_fn : filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D map_c : filter_linear, repeat_disable;       // life, wet, sand, bare rock

// The land beyond the walk is known every 16 metres only. It is pushed about by this many metres, so that its cliffs and shores are not drawn with a ruler. 0 leaves it alone.
uniform float land_warp = 0.0;
vec2 bent(vec2 p) {
	float k = land_warp * ease(484.0, 640.0, max(abs(p.x), abs(p.y))); if (k <= 0.0) return p;
	vec4 a = textureLod(noise4, p / 211.0, 0.0), b = textureLod(noise4, p / 59.0 + 0.37, 0.0); return p + ((a.rg - 0.5) * 1.6 + (b.ba - 0.5) * 0.7) * k;
}
float edge_of(vec2 p) { vec2 a = abs(p); return ease(470.0, 508.0, max(a.x, a.y)); }
// the maps hold their values at the corners of cells, not in the middle
float near_y(vec2 p) { return textureLod(map_h, ((p + 512.0) * 2.0 + 0.5) / 2049.0, 0.0).r; }
float far_y(vec2 p) {
	// a smooth surface through the coarse points
	p = bent(p); vec2 u = (p + 8192.0) / 16.0, i = floor(u), f = u - i; vec2 w0 = f * (-0.5 + f * (1.0 - 0.5 * f)), w1 = 1.0 + f * f * (-2.5 + 1.5 * f), w2 = f * (0.5 + f * (2.0 - 1.5 * f)), w3 = f * f * (-0.5 + 0.5 * f), w12 = w1 + w2, o = w2 / w12;
	vec2 a = (i - 0.5) / 1025.0, b = (i + 0.5 + o) / 1025.0, c = (i + 2.5) / 1025.0;
	float r = textureLod(map_f, vec2(b.x, a.y), 0.0).r * w12.x * w0.y + textureLod(map_f, vec2(a.x, b.y), 0.0).r * w0.x * w12.y + textureLod(map_f, b, 0.0).r * w12.x * w12.y + textureLod(map_f, vec2(c.x, b.y), 0.0).r * w3.x * w12.y + textureLod(map_f, vec2(b.x, c.y), 0.0).r * w12.x * w3.y;
	return r / (w12.x * w0.y + w0.x * w12.y + w12.x * w12.y + w3.x * w12.y + w12.x * w3.y);
}
float ground_y(vec2 p) { float e = edge_of(p); return e <= 0.0 ? near_y(p) : e >= 1.0 ? far_y(p) : mix(near_y(p), far_y(p), e); }
vec3 ground_n(vec2 p) {
	float e = edge_of(p); vec2 a = vec2(0.0);
	if (e < 1.0) a = texture(map_n, ((p + 512.0) * 2.0 + 0.5) / 2049.0).rg * (1.0 - e); if (e > 0.0) a += texture(map_fn, ((bent(p) + 8192.0) / 16.0 + 0.5) / 1025.0).rg * e;
	return vec3(a.x, sqrt(max(1.0 - dot(a, a), 0.02)), a.y);
}
