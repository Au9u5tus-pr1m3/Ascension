shader_type spatial;
render_mode cull_back;
// A round piece of a world, cut out like a cake and stood on the table. What nobody has looked at yet is dark glass with lines of equal height;
// where light has been, the ground has its own colours. The mesh is a disc of radius 1 with a wall round it: uv.x says which part this is.
uniform sampler2D land : filter_linear, repeat_disable;		// r: height in metres, g: level of still water there, or -1000
uniform sampler2D skin : filter_linear, repeat_disable;		// living: life, damp, sand, rock. ice: cracks, rust, snow, bare. ember: glow, sulphur, ash, bare
uniform sampler2D seen : filter_linear, repeat_disable;
uniform sampler2D noise_tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float metres = 220.0;	// from the middle to the edge
uniform float wide = 0.74;		// the same on the table
uniform float rise = 0.003;		// metres on the table for a metre of height
uniform float low = -10.0;
uniform float sea = -1000.0;
uniform float base = 0.035;
uniform float up = 1.0;			// 0 flat on the table, 1 risen
uniform float clock = 0.0;
uniform float shake = 0.0;
uniform float ghost = 1.0;		// how strongly the unseen part shows
uniform int world = 0;
uniform vec4 perils[6];			// x, z on the disc, radius, known 0 to 1
uniform vec4 beats[6];			// heat, warn, kind, swell
uniform int count = 0;
varying vec2 q; varying float ground; varying float water; varying float deep_at; varying float wall;

float high(vec2 p) { vec4 l = textureLod(land, p * 0.5 + 0.5, 0.0); return max(l.r, max(sea, l.g)); }
void vertex() {
	q = VERTEX.xz; wall = UV.x; vec4 l = textureLod(land, q * 0.5 + 0.5, 0.0); ground = l.r; water = max(sea, l.g); float y = base + (max(ground, water) - low) * rise;
	y += shake * 0.0030 * sin(length(q) * 46.0 - clock * 38.0);
	float foot = UV.y; deep_at = mix(y, 0.0, foot); VERTEX = vec3(q.x * wide, deep_at * up, q.y * wide);
	if (wall < 0.5) { float e = 1.0 / 96.0, k = rise * up / (2.0 * e * wide); NORMAL = normalize(vec3(-(high(q + vec2(e, 0.0)) - high(q - vec2(e, 0.0))) * k, 1.0, -(high(q + vec2(0.0, e)) - high(q - vec2(0.0, e))) * k)); }
	else NORMAL = normalize(vec3(q.x, 0.0, q.y));
}
float line_at(float v, float w) { float d = abs(fract(v - 0.5) - 0.5) / max(fwidth(v), 1e-5); return 1.0 - smoothstep(w * 0.4, w, d); }
void fragment() {
	vec2 m = q * metres; float n1 = texture(noise_tex, m / 61.0).r, n2 = texture(noise_tex, m / 17.0 + 0.3).r, n3 = texture(noise_tex, m / 5.3 + 0.7).r; vec4 s = texture(skin, q * 0.5 + 0.5); vec3 up_w = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; float steep = 1.0 - clamp(up_w.y, 0.0, 1.0);
	vec3 col; float rough = 0.86, spec = 0.35; vec3 glow = vec3(0.0); float depth = water - ground;
	if (world == 0) {
		vec3 soil = mix(vec3(0.115, 0.052, 0.030), vec3(0.175, 0.090, 0.052), n2), moss = mix(vec3(0.075, 0.090, 0.018), vec3(0.235, 0.215, 0.045), smoothstep(0.30, 0.72, n1 * 0.6 + n3 * 0.4)), rock = mix(vec3(0.045, 0.036, 0.030), vec3(0.125, 0.100, 0.080), n3), sand = mix(vec3(0.165, 0.120, 0.078), vec3(0.260, 0.205, 0.140), n2);
		col = mix(soil, moss, smoothstep(0.25, 0.75, s.r + (n3 - 0.5) * 0.5)); col = mix(col, sand, smoothstep(0.35, 0.8, s.b + (n2 - 0.5) * 0.4)); col = mix(col, rock, smoothstep(0.35, 0.75, max(s.a, steep * 1.9) + (n3 - 0.5) * 0.4)); col *= mix(1.0, 0.62, s.g * 0.7);
		float strata = 0.5 + 0.5 * sin(ground * 1.7 + n1 * 5.0); col *= mix(1.0, 0.70 + 0.45 * strata, smoothstep(0.25, 0.6, steep));
	} else if (world == 1) {
		vec3 snow = mix(vec3(0.60, 0.69, 0.76), vec3(0.86, 0.90, 0.93), n2), ice = mix(vec3(0.13, 0.33, 0.47), vec3(0.42, 0.62, 0.73), n1); col = mix(ice, snow, smoothstep(0.35, 0.85, s.b - steep * 0.8 + (n3 - 0.5) * 0.3)); col = mix(col, vec3(0.018, 0.115, 0.205), smoothstep(0.35, 0.95, s.r)); col = mix(col, vec3(0.340, 0.150, 0.085), smoothstep(0.42, 0.95, s.g + (n3 - 0.5) * 0.3) * 0.62); rough = mix(0.28, 0.75, s.b); spec = 0.5;
	} else {
		vec3 ash = mix(vec3(0.040, 0.034, 0.033), vec3(0.120, 0.102, 0.094), n2), dust = mix(vec3(0.225, 0.130, 0.055), vec3(0.420, 0.285, 0.145), n1); col = mix(ash, dust, smoothstep(0.42, 0.95, s.b + (n2 - 0.5) * 0.5)); col = mix(col, vec3(0.470, 0.380, 0.075), smoothstep(0.45, 1.0, s.g + (n3 - 0.5) * 0.4) * 0.75); col = mix(col, vec3(0.045, 0.038, 0.036), smoothstep(0.3, 0.7, steep * 1.8));
		float hot = smoothstep(0.34, 0.95, s.r + (n3 - 0.5) * 0.35); col = mix(col, vec3(0.012), hot); glow += vec3(1.0, 0.24, 0.035) * hot * hot * (2.2 + 1.1 * sin(clock * 1.4 + n1 * 9.0)) + vec3(0.9, 0.10, 0.01) * smoothstep(0.12, 0.5, s.r) * 0.10;
	}
	if (depth > 0.0) {
		vec3 shallow = world == 0 ? vec3(0.030, 0.255, 0.245) : world == 1 ? vec3(0.030, 0.150, 0.200) : vec3(0.330, 0.360, 0.040), far = world == 0 ? vec3(0.004, 0.040, 0.055) : world == 1 ? vec3(0.004, 0.022, 0.040) : vec3(0.075, 0.085, 0.012); float in_ = smoothstep(0.0, 0.5, depth);
		col = mix(col, mix(shallow, far, smoothstep(0.0, 11.0, depth)), in_ * 0.96); rough = mix(rough, 0.10 + 0.10 * n2, in_); spec = 0.5; float lap = depth * 0.9 + 0.55 * sin(clock * 0.9 + n1 * 12.0) + (n3 - 0.5) * 1.2; col = mix(col, vec3(0.80, 0.86, 0.86), (1.0 - smoothstep(0.10, 0.75, abs(lap - 0.35))) * 0.55 * in_);
	}
	// unseen ground: glass, and lines of equal height
	float light = texture(seen, q * 0.5 + 0.5).r, front = smoothstep(0.06, 0.40, light) * (1.0 - smoothstep(0.45, 0.85, light)); light = smoothstep(0.18, 0.62, light + (n3 - 0.5) * 0.12);
	float lines = line_at(max(ground, water) / 4.0, 1.5) * (depth > 0.0 ? 0.25 : 1.0), fine = line_at(ground, 1.1) * 0.22 * (depth > 0.0 ? 0.0 : 1.0); vec3 dark = depth > 0.0 ? vec3(0.006, 0.013, 0.017) : vec3(0.016, 0.017, 0.018);
	vec3 ink = vec3(1.0, 0.66, 0.34) * (lines * 0.34 + fine * 0.5) + vec3(0.62, 0.70, 0.76) * (depth > 0.0 ? 0.035 * line_at(q.y * 46.0, 1.2) : 0.0); col = mix(dark, col, light); glow = mix(ink * ghost, glow, light) + vec3(1.0, 0.72, 0.40) * front * 0.55; rough = mix(0.30, rough, light);
	if (wall > 0.5) {
		// the cut: layer on layer, and the water standing in it like green glass
		float at = deep_at / max(rise, 1e-5) + low - base / max(rise, 1e-5), band = texture(noise_tex, vec2(at * 0.021, 0.37)).r, wave = texture(noise_tex, vec2(atan(q.y, q.x) * 1.3, at * 0.012)).r; vec3 a = world == 0 ? vec3(0.090, 0.060, 0.044) : world == 1 ? vec3(0.150, 0.290, 0.370) : vec3(0.055, 0.044, 0.041), b = world == 0 ? vec3(0.170, 0.115, 0.080) : world == 1 ? vec3(0.500, 0.640, 0.720) : vec3(0.140, 0.095, 0.070);
		col = mix(a, b, smoothstep(0.35, 0.65, band * 0.7 + wave * 0.4)) * (0.45 + 0.55 * smoothstep(low - 6.0, max(ground, low + 4.0), at)); glow = vec3(0.0); rough = world == 1 ? 0.25 : 0.8; if (at > ground && depth > 0.05) { col = world == 2 ? vec3(0.16, 0.17, 0.03) : vec3(0.010, 0.090, 0.100); glow = col * 0.35; rough = 0.12; }
		if (world == 2) glow += vec3(1.0, 0.22, 0.03) * (1.0 - smoothstep(low - 9.0, low - 1.0, at)) * (0.5 + 0.5 * wave) * 0.8;
		glow += vec3(1.0, 0.70, 0.38) * smoothstep(1.6, 0.0, abs(at - max(ground, water)) * rise / 0.0016) * 0.25;
	} else {
		// what is dangerous, and when
		for (int i = 0; i < count; i++) {
			vec4 p = perils[i], b = beats[i]; if (p.w < 0.01) continue; float d = length(q - p.xy) / p.z, ang = atan(q.y - p.y, q.x - p.x); vec3 calm = vec3(1.0, 0.62, 0.30), hot = vec3(1.0, 0.20, 0.07), c = mix(calm, hot, clamp(max(b.x * 1.4, b.y), 0.0, 1.0)); float w = max(fwidth(d), 1e-4);
			if (b.z > 0.5 && b.z < 1.5) { float shore = 1.0 - smoothstep(0.0, 0.9, abs(ground - sea)); glow += c * shore * (0.25 + 1.1 * max(b.x, b.y)) * p.w; continue; }		// the tide has no round edge
			float dash = b.z > 1.5 ? 1.0 : step(0.35, fract(ang * 3.82 + clock * 0.05)); float ring = (1.0 - smoothstep(1.2 * w, 2.8 * w, abs(d - 1.0))) * dash, hatch = d < 1.0 ? line_at((q.x + q.y) * 26.0 + clock * 0.25, 1.5) : 0.0, close = b.y > 0.0 ? 1.0 - smoothstep(1.0 * w, 3.0 * w, abs(d - (1.0 - b.y))) : 0.0;
			glow += c * p.w * (ring * (0.8 + 1.3 * b.x) + hatch * (0.07 + 0.55 * b.x) + close * 0.9 + (d < 1.0 ? b.x * 0.10 : 0.0));
		}
	}
	ALBEDO = col; ROUGHNESS = rough; SPECULAR = spec; EMISSION = glow;
}
