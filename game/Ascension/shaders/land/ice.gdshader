shader_type spatial;
render_mode world_vertex_coords, cull_back, specular_occlusion_disabled;
// The ground of the ice moon: clear blue where it froze slowly, white where it broke, frost in the hollows, and life where the deep leaks through.
#include "air.gdshaderinc"
#include "land_height.gdshaderinc"
#include "ice.gdshaderinc"
uniform float tile[6]; uniform float high[6]; uniform float rough_of[6]; uniform float lod_k = 1.5; uniform int dbg = 0; uniform vec4 breath = vec4(0.0, 0.0, 0.0, 0.0);   // the vent: xy where, z how far its warmth reaches, w how strong it blows now
varying vec3 pos; varying float lit; varying float frosty; varying float clear_; varying float fuzz; varying vec3 Nw; varying float away;

void vertex() {
	float s = length(MODEL_MATRIX[0].xyz), d = length(vec3(VERTEX.xz - land_cam.xz, land_cam.w)), edge = lod_k * 64.0 * s, m = s > 200.0 ? 0.0 : ease(0.76, 0.95, d / edge); vec2 odd = fract(UV * 0.5) * 2.0; VERTEX.xz -= odd * s * m; vec2 p = VERTEX.xz; VERTEX.y = ground_y(p); NORMAL = vec3(0.0, 1.0, 0.0);
	if (d < 34.0) {
		// broken pieces really stand up near the feet
		vec4 c = textureLod(map_c, p / 1024.0 + 0.5, 0.0); vec3 n = ground_n(p); float k = 1.0 - ease(18.0, 34.0, d), lv = log2(max(s * 1024.0 / 2.0, 1.0)) - 1.0; int g = c.a > 0.5 ? 2 : c.g > 0.5 ? 0 : c.b > 0.5 ? 3 : 4; if (1.0 - n.y > 0.34) g = 1; float h = textureLod(tex_n, vec3(p / tile[g], float(g)), max(lv, 1.0)).b - 0.5; VERTEX.y += h * high[g] * k * (g == 0 ? 0.0 : 0.8);
	}
	pos = VERTEX;
}
void layer(int i, vec2 p, vec2 gx, vec2 gy, float k, float off, out vec3 c, out vec3 t) {
	float s = 1.0 / tile[i]; c = vec3(0.0); t = vec3(0.0); float f = float(i);
	if (i == 5) { // the threads of what lives here are finer than its picture: a little blurred they stay lines and do not fall into dots
		float lv = max(log2(max(length(gx), length(gy)) * s * 1024.0) + 0.3, 1.35); c = textureLod(tex_a, vec3(p * s, f), lv).rgb; vec3 q = textureLod(tex_n, vec3(p * s, f), lv).rgb; t = vec3(q.rg * 2.0 - 1.0, q.b); if (off > 0.01) { c = mix(c, textureLod(tex_a, vec3(0.5, 0.5, f), 8.0).rgb, off); t = mix(t, vec3(0.0, 0.0, 0.5), off); } return; }
	if (k < 0.99) { c = textureGrad(tex_a, vec3(p * s, f), gx * s, gy * s).rgb * (1.0 - k); vec3 q = textureGrad(tex_n, vec3(p * s, f), gx * s, gy * s).rgb; t = vec3(q.rg * 2.0 - 1.0, q.b) * (1.0 - k); }
	if (k > 0.01) { mat2 r = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)); s *= 0.23; vec2 q = r * p * s; c += textureGrad(tex_a, vec3(q, f), r * gx * s, r * gy * s).rgb * k; vec3 a = textureGrad(tex_n, vec3(q, f), r * gx * s, r * gy * s).rgb; t += vec3((a.rg * 2.0 - 1.0) * r, a.b) * k; }
	if (off > 0.01) { c = mix(c, textureLod(tex_a, vec3(0.5, 0.5, f), 8.0).rgb, off); t = mix(t, vec3(0.0, 0.0, 0.5), off); }
}
// the plates far out, where the ground itself is too coarse for them: metres to the nearest break, a number for the plate, and which way the break lies
vec2 h2(vec2 p) { return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.5453); }
vec4 plates(vec2 q) {
	vec2 i = floor(q), f = fract(q), mr = vec2(0.0), mg = vec2(0.0); float md = 9.0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { vec2 g = vec2(float(a), float(b)), r = g + h2(i + g) * 0.92 + 0.04 - f; float d = dot(r, r); if (d < md) { md = d; mr = r; mg = g; } }
	md = 9.0; vec2 way = vec2(1.0, 0.0); for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { vec2 g = mg + vec2(float(a), float(b)), r = g + h2(i + g) * 0.92 + 0.04 - f, u = r - mr; float l = dot(u, u); if (l < 1e-4) continue; u /= sqrt(l); float d = dot(0.5 * (mr + r), u); if (d < md) { md = d; way = u; } } return vec4(md, h2(i + mg + 7.7).x, way);
}
void fragment() {
	vec3 P = pos; float dist = length(P - CAMERA_POSITION_WORLD); vec2 p = P.xz; vec3 V = (P - CAMERA_POSITION_WORLD) / dist, N0 = ground_n(p), gX = dFdx(P), gY = dFdy(P); float far = edge_of(p), slope = 1.0 - N0.y;
	vec4 nz = texture(noise4, p / 57.0), nb = texture(noise4, p / 403.0 + 0.3), nk = texture(noise4, p / 2900.0 + 0.6), cov = texture(map_c, p / 1024.0 + 0.5);
	vec4 pl = vec4(9.0, 0.5, 1.0, 0.0); if (far > 0.0) { mat2 m1 = mat2(vec2(0.77, 0.64), vec2(-0.64, 0.77)); vec4 u1 = texture(noise4, m1 * p / 211.0), u2 = texture(noise4, (p.yx + 31.0) / 127.0), mx = u1 * 0.42 + u2 * 0.34 + nb * 0.24; pl = plates((p + 22.0 * (texture(noise4, p / 148.0).rg - 0.5) + 7.0 * (texture(noise4, p / 42.0 + 0.3).rg - 0.5)) / 58.0); vec4 f = vec4(0.0, ease(0.42, 0.62, mx.r * 0.72 + pl.y * 0.28) * (1.0 - ease(0.05, 0.16, slope)), ease(0.42, 0.62, mx.b), 0.8 * ease(0.47, 0.63, mx.g)); cov = mix(cov, f, far); }
	float w[6]; float left = 1.0, wall = ease(0.24, 0.42, slope + 0.10 * (nz.g - 0.5)) * (breath.z > 0.0 ? ease(breath.z * 0.55, breath.z * 1.2, length(p - breath.xy)) : 1.0), life = ease(0.30, 0.62, cov.r + 0.35 * (nz.b - 0.5)), clear = ease(0.34, 0.62, cov.g + 0.30 * (nz.r - 0.5)), frost = ease(0.30, 0.68, cov.b + 0.40 * (nz.a - 0.5)), rubble = ease(0.36, 0.62, cov.a + 0.30 * (nz.g - 0.5));
	w[1] = wall; left -= w[1]; w[5] = life * left; left -= w[5]; w[2] = rubble * left; left -= w[2]; w[3] = frost * left * (1.0 - 0.75 * clear); left -= w[3]; w[0] = clear * left; left -= w[0]; w[4] = max(left, 0.0);
	float k = mix(0.30 * ease(0.42, 0.62, nz.a), 1.0, ease(26.0, 90.0, dist)), off = ease(260.0, 1100.0, dist) * 0.97; vec3 lc[6], lt[6]; float lb[6], best = 0.0;
	for (int i = 0; i < 6; i++) {
		lb[i] = 0.0; if (w[i] < 0.03) continue; vec3 c, t;
		if (i == 1) {
			vec2 b = pow(abs(N0.xz), vec2(4.0)); b /= b.x + b.y + 1e-5; vec3 c1 = vec3(0.0), t1 = vec3(0.0), c2 = vec3(0.0), t2 = vec3(0.0); float kk = ease(60.0, 190.0, dist);
			if (b.x > 0.05) layer(1, vec2(P.z, -P.y), vec2(gX.z, -gX.y), vec2(gY.z, -gY.y), kk, off, c1, t1); if (b.y > 0.05) layer(1, vec2(P.x + 37.0, -P.y), vec2(gX.x, -gX.y), vec2(gY.x, -gY.y), kk, off, c2, t2);
			c = c1 * b.x + c2 * b.y; vec4 mb = texture(noise4, vec2(p.x + p.y, P.y * 1.7) / 31.0); float dp = ease(2.0, -16.0, P.y - ground_y(p + N0.xz * 9.0) * 0.0 + 6.0 * (mb.r - 0.5)); c = mix(c, textureLod(tex_a, vec3(0.5, 0.5, 1.0), 7.0).rgb * (0.55 + 0.9 * mb.g), 0.42 + 0.25 * mb.b); c *= mix(vec3(1.0), vec3(0.42, 0.74, 0.92), dp * 0.75); vec3 q = vec3(0.0, -t1.y, t1.x) * b.x + vec3(t2.x, -t2.y, 0.0) * b.y; t = vec3(q.xz, t1.z * b.x + t2.z * b.y); lb[i] = w[i] * (0.35 + t.z);
		} else { layer(i, p, gX.xz, gY.xz, i == 0 ? ease(40.0, 130.0, dist) : k, off, c, t); lb[i] = w[i] * (i == 0 ? 0.62 : 0.30 + t.z); }
		lc[i] = c; lt[i] = t; best = max(best, lb[i]);
	}
	float soft = mix(0.14, 0.75, ease(140.0, 600.0, dist)); vec3 col = vec3(0.0), bump = vec3(0.0); float sum = 0.0, hgt = 0.0, rgh = 0.0, cl = 0.0, fr = 0.0, green = 0.0;
	for (int i = 0; i < 6; i++) { if (lb[i] <= 0.0) continue; float b = max(lb[i] - best + soft, 0.0); sum += b; if (i == 0) { cl = b; } col += lc[i] * b; bump += vec3(lt[i].x, 0.0, lt[i].y) * b * (i == 0 ? 0.55 : 1.0); hgt += lt[i].z * b; rgh += rough_of[i] * b; if (i == 3) fr += b; if (i == 4) fr += b * 0.45; if (i == 5) green = b; }
	col /= sum; bump /= sum; hgt /= sum; rgh /= sum; cl /= sum; fr /= sum; green /= sum;
	// a kilometre of it never looks like one tile: cleaner here, older and stained there, and rust where the deep once came up
	{ float l = dot(col, vec3(0.25, 0.60, 0.15)); vec3 white = l * vec3(0.96, 1.02, 1.06) * 1.12; col = mix(col, white, (1.0 - green) * (1.0 - cl) * (1.0 - 0.6 * w[1]) * 0.80); }
	float old = ease(0.46, 0.70, nb.g * 0.55 + nk.g * 0.55), rust = ease(0.60, 0.80, nb.b * 0.6 + nk.b * 0.45 + 0.10 * nz.g) * (1.0 - ease(0.0, 0.7, cl)); col *= mix(1.10, 0.74, old); col = mix(col, col * vec3(0.66, 0.92, 1.06), ease(0.40, 0.64, nk.r * 0.6 + nb.a * 0.4) * 0.75 * (1.0 - green)); col = mix(col, col * vec3(1.02, 0.72, 0.52), rust * 0.40);
	if (far > 0.0) { vec4 ca = texture(noise4, p / 173.0 + 0.2), cb = texture(noise4, p / 71.0 + 0.7); float web = max(ease(0.030, 0.004, abs(ca.r - 0.5)), 0.8 * ease(0.034, 0.004, abs(cb.g - 0.5))) * ease(0.35, 0.6, ca.b + 0.25); col *= 1.0 - 0.52 * web * far; col += 0.10 * far * ease(0.060, 0.034, abs(ca.r - 0.5)) * (1.0 - web); }
	vec2 tilt = vec2(0.0); if (far > 0.0) { float e = pl.x * 58.0, px = max(length(gX), length(gY)), wide = 1.6 + 1.6 * nz.g + px * 0.7, on = ease(0.40, 0.56, nb.a * 0.6 + nz.b * 0.4), gap = 1.0 - ease(wide * 0.4, wide, e); col *= mix(1.0, mix(0.84, 1.12, pl.y), far * (1.0 - cl)); col *= 1.0 - (0.30 + 0.48 * on) * gap * far; tilt = pl.zw * (exp(-(e - 3.4) * (e - 3.4) / 5.0) * 0.34 * (1.0 - on) - gap * 0.45 * on) * far * ease(26.0, 6.0, px); }
	vec3 N = normalize(N0 + bump * mix(0.9, 1.3, ease(20.0, 120.0, dist)) + vec3(tilt.x, 0.0, tilt.y));
	// where it is clear one looks down into it, and it mirrors the sky
	float nv = max(dot(N, -V), 0.02); if (cl > 0.02) {
		vec3 Ns = normalize(N0 + bump * 0.35), body = into_ice(p, V, vec3(0.0, 1.0, 0.0), 1.0 / tile[0], gX.xz, gY.xz, dist, ease(0.45, 0.7, nz.b)); float gone = ease(60.0, 260.0, dist); body = mix(body, vec3(0.034, 0.098, 0.150) * (0.7 + 0.6 * nz.b), gone); col = mix(col, body, cl * 0.94); vec4 rp = texture(noise4, p / 2.3), rq = texture(noise4, p.yx / 0.61); Ns = normalize(Ns + vec3(rp.r + rq.g * 0.6 - 0.8, 0.0, rp.b + rq.a * 0.6 - 0.8) * 0.055 * ease(120.0, 10.0, dist)); N = normalize(mix(N, Ns, cl * 0.85)); rgh = mix(rgh, mix(0.07, 0.24, ease(0.35, 0.65, nz.a)), cl * (1.0 - 0.5 * ease(80.0, 500.0, dist))); nv = max(dot(N, -V), 0.02);
		vec3 R = reflect(V, N); R.y = abs(R.y) + 0.002; vec3 seen = globe_in(R, 0.05 + rgh * 1.3) + vec3(0.0010, 0.0014, 0.0022) * land_star_col.g; RADIANCE = vec4(seen, cl); }
	// warm breath has left frost and wet all round the vent
	float open = open_sky(P), cave = mix(0.55, 1.0, ease(0.05, 0.5, hgt)); frosty = clamp(fr * 1.2, 0.0, 1.0) * (1.0 - far * 0.5); clear_ = cl; fuzz = green; lit = star_on(P, dist); Nw = N; away = dist;
	ALBEDO = col; ROUGHNESS = rgh; METALLIC = 0.0; SPECULAR = 0.5; AO = min(open, 1.0) * mix(cave, 1.0, cl); AO_LIGHT_AFFECT = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); FOG = air_to(P, CAMERA_POSITION_WORLD); EMISSION = called(P) + vec3(0.36, 0.60, 0.075) * 0.018 * green * ease(0.35, 0.8, hgt) * (0.7 + 0.3 * sin(land_clock * 0.8 + p.x * 0.7 + nz.r * 9.0));
	if (dbg > 0) { ALBEDO = vec3(0.0); FOG = vec4(0.0); SPECULAR = 0.0; RADIANCE = vec4(0.0); EMISSION = dbg == 1 ? vec3(w[1], w[0], w[5]) : dbg == 2 ? N0 * 0.5 + 0.5 : vec3(w[2], w[3], w[4]); }
}
void light() {
	float nl0 = dot(NORMAL, LIGHT), nl = max(nl0, 0.0), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.02), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.003), F = 0.02 + 0.98 * pow(max(1.0 - lh, 0.0), 5.0);
	// some of the light goes in and comes out again blue, also a little round the corner
	float in_ = (1.0 - fuzz) * mix(0.20, 0.17, clear_), round_ = ease(-0.60, 0.70, nl0); DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (nl * (1.0 - in_ * 0.6) + in_ * round_ * INNER * (0.55 + 0.45 * pow(max(dot(-LIGHT, VIEW), 0.0), 3.0)) / max(ALBEDO, vec3(0.06)));
	float s = min(ggx(nh, max(a, 0.024)) * smith(nl, nv, max(a, 0.024)) * PI, 13.0) * F; if (LIGHT_IS_DIRECTIONAL && frosty > 0.05) { float d = away; if (d < 60.0) s += frosty * grains(pos.xz, normalize((INV_VIEW_MATRIX * vec4(h, 0.0)).xyz), Nw, d) * 26.0 * ease(60.0, 25.0, d); } SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * s * SPECULAR_AMOUNT;
}
