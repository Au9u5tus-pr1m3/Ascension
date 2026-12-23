// A world small enough to walk round. The same worlds as outside the glass, drawn by the same code, with what the table knows painted on the ground.
// Include after worlds.gdshaderinc. The file that includes this has defined exactly one of T_LIVING, T_ICE, T_EMBER, T_GIANT.
uniform float radius = 0.65;
uniform float reach = 1.16;                     // how far the drawing goes, in radii: air, plumes, rings
uniform vec3 star = vec3(0.5, 0.42, -0.757);    // towards the little star, in the room
uniform vec3 middle = vec3(0.0, 1.73, 0.0);     // the world's middle, in the room
uniform float bright = 1.0;
uniform float whole = 1.0;                      // 0 nothing there, 1 a whole world: it gathers out of points of light
// ---- where somebody has looked: up to 24 bands
uniform int bands = 0;
uniform vec4 band_pole[24];                     // the band's pole in the world's own frame; w half width, as a sine
uniform vec4 band_from[24];                     // where its sweep began; w how far round it has got, 0 to 1
uniform vec4 band_kind[24];                     // which layers it has, one in each channel
uniform vec4 layers = vec4(1.0);                // how strongly each layer shows: air, heat, echo, night
uniform vec4 aim_pole = vec4(0.0);              // the ring in his hand; w half width, 0 when there is none
uniform float aim_hot = 1.0;
// ---- places
uniform vec4 site_at[8];                        // direction; w 0 hidden to 1 shown
uniform vec4 site_know[8];                      // what each layer has said of it: 0 nothing, 0.5 blurred, 1 clear
uniform vec4 site_look[8];                      // x 1 a landing site, 0 a trace; y time gone by, 0 to 1, or below 0; z calling; w chosen
uniform vec4 site_more[8];                      // x a team is there; y spent; z pulse; w which way its marks are turned
// ---- weather to come
uniform vec4 storm_way[6];                      // where a storm is now; w its reach, 0 none
uniform float storm_show = 0.0;
uniform float storm_far = 0.6;                  // how far along its belt it will come in the time shown, in radians
// ---- where that would live
uniform sampler2D like_map : filter_linear, repeat_enable, hint_default_black;
uniform float like_show = 0.0;
varying vec3 wp;

const vec3 HOT = vec3(1.0, 0.20, 0.05);
float line(float d, float w) { return 1.0 - smoothstep(w, w * 1.0 + max(fwidth(d), 1e-5) * 1.3, abs(d)); }

// height of the ground, its warmth, and the light it makes at night, for the layers
void ground_facts(vec3 q, float px, out float high, out float warm, out vec3 night) {
	vec2 uv = globe(q); high = 0.5; warm = 0.3; night = vec3(0.0); float l = lod_of(px, 4096.0) + 0.4;
#ifdef T_LIVING
	vec3 d = textureLod(living_data, uv, max(l, 1.0)).rgb, soft = textureLod(living_data, uv, max(l, 3.5)).rgb; high = d.r * (1.0 - smoothstep(0.3, 0.7, d.g)) + 0.10 * vnoise(q * 9.0);
	warm = sat(0.50 - 0.62 * sq(q.y) + (1.0 - soft.g) * 0.17 - soft.r * 0.60 + 0.26 * (vnoise(q * 4.0) - 0.5) + 0.12 * (vnoise(q * 11.0) - 0.5) + 0.10);
	float n = tri(detail_tile, q, 3.0, px).r * 0.55 + tri(detail_tile, q, 11.0, px).r * 0.5; night = LIFE * d.b * smoothstep(0.40, 0.78, n) * 0.55;
#endif
#ifdef T_ICE
	high = textureLod(ice_height, uv, max(l, 1.0)).r; vec3 sf = textureLod(ice_map, uv, max(l, 3.5)).rgb; warm = 0.16 + (sf.r - sf.b) * 1.2; float v = 0.0;
	for (int i = 0; i < 8; i++) v = max(v, exp(-sq(length(q - vents[i].xyz) / 0.05))); warm = sat(warm + v * 0.75); night = vec3(0.24, 0.34, 0.5) * (v * 0.35 + smoothstep(0.55, 0.9, sf.r - sf.b + 0.4) * 0.10);
#endif
#ifdef T_EMBER
	vec3 d = textureLod(ember_data, uv, max(l, 1.0)).rgb; high = d.r; warm = sat(0.34 + d.g * 0.95 + textureLod(ember_data, uv, l + 3.6).g * 0.6 - 0.1 * d.r); night = vec3(0.9, 0.16, 0.02) * sq(d.g) * 0.5;
#endif
#ifdef T_GIANT
	vec3 a = textureLod(giant_map, uv, max(l, 1.0)).rgb; high = lum(a); warm = sat(0.30 + 0.55 * lum(a) - 0.25 * sq(q.y));
#endif
}

// Everything the table knows, laid on the lit ground. nv: how squarely we look at it. px: size of a pixel on the ground.
vec3 paint(vec3 col, vec3 q, float nv, float px, bool fine) {
	vec4 m = vec4(0.0); float rim = 0.0, front = 0.0, edge = smoothstep(0.02, 0.22, nv);
	for (int i = 0; i < bands; i++) {
		vec4 b = band_pole[i]; float h = dot(q, b.xyz), in_ = 1.0 - smoothstep(b.w - px * 1.5, b.w + px * 1.5, abs(h)); if (in_ <= 0.0) continue;
		float go = band_from[i].w; if (go < 1.0) {
			vec3 e = band_from[i].xyz; float a = atan(dot(q, cross(b.xyz, e)), dot(q, e)); a = a < 0.0 ? a + TAU_ : a; float left = go * TAU_ - a;
			front += in_ * (exp(-sq(left / 0.020)) + 0.30 * exp(-max(left, 0.0) * 7.0) * step(0.0, left)); in_ *= smoothstep(0.0, 0.05, left);
		}
		m = max(m, band_kind[i] * in_); rim = max(rim, in_ * line(abs(h) - b.w + px * 2.0, px * 0.6));
	}
	vec4 k = m * layers; float any = max(max(k.x, k.y), max(k.z, k.w));
	if (any > 0.0) {
		float high, warm; vec3 night; ground_facts(q, px, high, warm, night);
		// the ground goes quiet where somebody has looked, so what was seen can be read
		vec3 base = mix(col, vec3(lum(col)) * vec3(0.60, 0.66, 0.72), 0.62 * any); base = base / (1.0 + lum(base) * 1.7 * any) * mix(1.0, 0.62, any); vec3 o = base;
		if (k.y > 0.0) {
			vec3 h = mix(mix(vec3(0.0), vec3(0.055, 0.012, 0.003), smoothstep(0.18, 0.46, warm)), mix(vec3(0.42, 0.105, 0.014), vec3(1.25, 0.86, 0.48), smoothstep(0.70, 0.96, warm)), smoothstep(0.46, 0.80, warm));
			o += (h * (0.50 + 0.50 * nv) * 1.15 + mix(AMBER, PALE, 0.5) * iso(warm * 6.0) * 0.16 * edge) * k.y;
		}
		if (k.x > 0.0) {
			float p = pressure(q), lat = asin(clamp(q.y, -1.0, 1.0)), lon = atan(q.x, q.z); float t = 0.0;
			if (fine) { vec2 w = vec2(lon * 0.15915494 * 7.0 - clock * 0.006 * cos(lat * 5.0), lat * 0.31830989 * 6.0 + p * 0.55); float lf = log2(max(px * 7.0 * 0.16 * float(textureSize(detail_tile, 0).x), 1.0)); t = smoothstep(0.57, 0.80, textureLod(detail_tile, w * vec2(0.8, 3.2), lf * 0.7).r); }
			o += (PALE * t * 0.16 + AMBER * iso(p * 9.0) * 0.42) * edge * k.x;
		}
		if (k.z > 0.0) {
			float deep = 1.0 - smoothstep(0.16, 0.44, high); vec3 a = abs(q); vec2 g = a.x > a.y && a.x > a.z ? q.yz : a.y > a.z ? q.xz : q.xy; vec2 c = fract(g * 74.0) - 0.5; float dotw = 0.10 + 0.30 * deep;
			o += (PALE * iso(high * 13.0) * 0.36 + PALE * (1.0 - smoothstep(dotw - 0.06, dotw + 0.06, length(c))) * 0.17 * smoothstep(0.012, 0.004, px)) * edge * k.z;
		}
		if (k.w > 0.0) o = o * mix(1.0, 0.52, k.w) + night * 2.1 * k.w * (0.8 + 0.2 * sin(clock * 0.9 + q.x * 30.0));
		col = o;
	}
	col += mix(AMBER, PALE, 0.55) * rim * 0.24 * edge + mix(AMBER, vec3(1.0, 0.92, 0.80), 0.5) * front * 1.5 * edge;
	// the ring in his hand, and the ground it would cover
	if (aim_pole.w > 0.0) {
		float h = dot(q, aim_pole.xyz), in_ = 1.0 - smoothstep(aim_pole.w - px, aim_pole.w + px, abs(h)); vec3 a = abs(q);
		float hatch = 0.5 + 0.5 * sin(h * 260.0); col = mix(col, col * 0.80 + AMBER * 0.055 * (0.6 + 0.4 * hatch), in_ * aim_hot); col += (AMBER * line(abs(h) - aim_pole.w, px * 0.7) * 0.85 + vec3(1.0, 0.86, 0.66) * line(h, px * 0.9) * 1.1) * edge * aim_hot;
	}
	// where that would live: a dust of small lights, thicker where it is likelier
	if (like_show > 0.0) {
		float d = texture(like_map, globe(q)).r; vec3 s, r, r2;
		for (int j = 0; j < 2; j++) if (d > 0.01 && sky_cell(q, j == 0 ? 54.0 : 83.0, 401 + j * 40, min(d * 0.62, 1.0), s, r, r2)) { float e = length(q - s); col += mix(AMBER, vec3(1.0, 0.90, 0.72), r.z) * exp(-sq(e / max(0.0042, px * 1.1))) * (0.7 + 0.5 * sin(clock * (1.1 + r.z) + r.x * 40.0)) * 1.25 * like_show * edge; }
		col += AMBER * d * 0.035 * like_show;
	}
	// storms: how far each one reaches now, and the way it is going
	if (storm_show > 0.0) for (int i = 0; i < 6; i++) if (storm_way[i].w > 0.0) {
		vec4 s = storm_way[i]; float d = 2.0 * asin(clamp(length(q - s.xyz) * 0.5, 0.0, 1.0)), lat = asin(clamp(q.y, -1.0, 1.0)), la = asin(clamp(s.y, -1.0, 1.0)), dl = mod(atan(q.x, q.z) - atan(s.x, s.z) + 9.42477796, TAU_) - PI_;
		float turn = atan(dot(q - s.xyz, east_of(s.xyz)), q.y - s.y), dash = step(0.35, fract(turn * 5.0 / TAU_ * 4.0 + clock * 0.05)); col += mix(HOT, AMBER, 0.45) * line(d - s.w, px * 0.9) * dash * 0.95 * storm_show * edge;
		if (dl > 0.0 && dl < storm_far) { float along = dl / storm_far; col += mix(HOT, AMBER, 0.55) * line(lat - la, px * 0.9) * step(0.45, fract(along * 14.0)) * (1.0 - along * 0.75) * 0.9 * storm_show * edge; }
	}
	// the places
	for (int i = 0; i < 8; i++) {
		vec4 s = site_at[i]; if (s.w <= 0.0) continue; vec3 v = q - s.xyz; float d = length(v); if (d > 0.21) continue;
		vec3 ea = east_of(s.xyz), no = cross(s.xyz, ea); float a = atan(dot(v, no), dot(v, ea)); vec4 L = site_look[i], M = site_more[i], K = site_know[i]; float r = mix(0.030, 0.052, L.x) * (1.0 + 0.16 * L.w), w = max(px * 0.85, 0.0011), g = 0.0;
		vec3 ink = mix(mix(AMBER, vec3(1.0, 0.84, 0.62), L.w * 0.6), HOT * 1.5, L.z); float shown = s.w * edge * mix(1.0, 0.35, M.y);
		col *= 1.0 - 0.46 * s.w * (1.0 - smoothstep(r * 0.9, r * 1.35, d));          // a little shade under the mark, so it reads on cloud
		if (L.x < 0.5) g += line(d - 0.0100, w * 0.8) * 0.9 + line(d - 0.030, w * 0.7) * step(0.62, fract(a / TAU_ * 8.0)) * 0.8;       // a trace
		else {
			float qa = fract(a / TAU_ + 0.125) * 4.0, f = abs(fract(qa) - 0.5); int n = int(floor(qa)); float kn = n == 0 ? K.y : n == 1 ? K.x : n == 2 ? K.w : K.z;      // four quarters, one for each layer
			float arc = step(f, 0.44), on = kn > 0.75 ? 1.0 : kn > 0.25 ? step(0.45, fract(a / TAU_ * 44.0)) : 0.0; g += line(d - r, w * mix(0.55, 1.25, step(0.25, kn))) * arc * mix(0.30, 1.0, on);
			g += L.w * line(d - r * 1.34, w * 0.8) * step(0.5, fract((a / TAU_ + clock * 0.03) * 3.0)) * 0.9;
			if (L.y >= 0.0) { float t = fract(0.25 - a / TAU_); g += line(d - r * 1.20, w * 1.3) * step(t, L.y) * 1.2 + line(d - r * 1.20, w * 0.5) * 0.25; }
			g += M.x * (exp(-sq(d / max(0.0052, px * 1.4))) * 3.2 * (0.75 + 0.25 * sin(clock * 3.0 + float(i))) + line(d - 0.0125, w * 0.8) * 0.7);
		}
		if (M.z > 0.0) { float t = fract(clock * 0.75); g += line(d - r * (1.0 + 2.2 * t), w * 1.4) * (1.0 - t) * 1.6 * M.z; }
		col += ink * g * 1.25 * shown;
	}
	return col;
}

vec4 whole_world(vec3 c, mat3 turn, vec3 rd, vec3 s, float px, bool fine) {
	vec4 w;
#ifdef T_LIVING
	w = living_world(c, turn, rd, s, px, fine ? 12 : 6, fine);
#endif
#ifdef T_ICE
	w = ice_world(c, turn, rd, s, px, fine);
#endif
#ifdef T_EMBER
	w = ember_world(c, turn, rd, s, px);
#endif
#ifdef T_GIANT
	w = giant_world(c, turn, rd, s, px); w.a = max(w.a, 0.0);
#endif
	Look k = look_at_globe(turn * c, turn * rd, px, 1.0);
	// the side away from the star is never quite black: the room is not
	if (k.any && k.cover > 0.0) {
		vec3 q = k.p; float away = 1.0 - smoothstep(-0.30, 0.16, dot(q, turn * s)), nv = max(dot(q, -(turn * rd)), 0.0), l = lod_of(px * k.t / sqrt(max(nv, 0.05)), 4096.0) + 0.3;
#ifdef T_LIVING
		vec3 al = textureLod(living_map, globe(q), l).rgb + vec3(0.010, 0.022, 0.036);
#endif
#ifdef T_ICE
		vec3 al = textureLod(ice_map, globe(q), l).rgb * 0.7;
#endif
#ifdef T_EMBER
		vec3 al = textureLod(ember_map, globe(q), l).rgb;
#endif
#ifdef T_GIANT
		vec3 al = textureLod(giant_map, globe(q), l).rgb * 0.8;
#endif
		w.rgb += al * vec3(0.115, 0.098, 0.086) * away * (0.30 + 0.70 * nv) * k.cover;
	}
	if (k.any && k.cover > 0.0) { vec3 q = k.p; float nv = max(dot(q, -(turn * rd)), 0.02), foot = px * k.t / sqrt(nv); w.rgb = mix(w.rgb, paint(w.rgb, q, nv, foot, fine), k.cover); }
	if (whole < 1.0) {                                     // it comes together out of points of light, and goes the same way
		vec3 q = k.any ? k.p : normalize(turn * (rd * dot(rd, c) - c)); float n = 0.55 * vnoise(q * 9.0) + 0.30 * vnoise(q * 27.0) + 0.15 * vnoise(q * 80.0), at = whole * 1.12 - 0.06, in_ = smoothstep(n - 0.02, n + 0.02, at), e = exp(-sq((n - at) / 0.035)) * step(0.001, whole) * (k.any ? 1.0 : 0.0);
		w *= in_; w.rgb += mix(AMBER, vec3(1.0, 0.9, 0.75), 0.4) * e * 0.9;
		vec3 s1, r, r2; if (k.any && sky_cell(q, 90.0, 733, 0.5, s1, r, r2)) w.rgb += vec3(1.0, 0.80, 0.52) * exp(-sq(length(q - s1) / max(0.0045, px * 1.3))) * smoothstep(0.0, 0.25, whole) * (1.0 - in_) * 2.4 * r.z;
	}
	return w;
}
