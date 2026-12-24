shader_type spatial;
render_mode world_vertex_coords, cull_back;
// The ground: shape from the height maps, skin from six surfaces chosen by slope, water, sand and life.
#include "air.gdshaderinc"
#include "land_height.gdshaderinc"
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float tile[7];
uniform float high[7];
uniform float rough_of[7];
uniform vec3 far_life : source_color = vec3(0.36, 0.38, 0.14);
uniform float lod_k = 1.5; uniform int dbg = 0;
varying vec3 pos; varying float lit; varying float fuzz;

void vertex() {
	float s = length(MODEL_MATRIX[0].xyz), d = length(vec3(VERTEX.xz - land_cam.xz, land_cam.w)), edge = lod_k * 64.0 * s, m = s > 200.0 ? 0.0 : ease(0.76, 0.95, d / edge);
	vec2 odd = fract(UV * 0.5) * 2.0; VERTEX.xz -= odd * s * m; vec2 p = VERTEX.xz; VERTEX.y = ground_y(p);
	NORMAL = vec3(0.0, 1.0, 0.0);
	if (d < 34.0) {
		// stones and cushions really stand up near the feet
		vec4 c = textureLod(map_c, p / 1024.0 + 0.5, 0.0); vec3 n = ground_n(p); float k = (1.0 - ease(18.0, 34.0, d)), steep = ease(0.30, 0.55, 1.0 - n.y + 0.25 * c.a); float lv = log2(max(s * 1024.0 / 2.0, 1.0)) - 1.0;
		int g = c.b > 0.5 ? 3 : c.r > 0.5 ? 5 : 4; if (steep > 0.5) g = 0; float h = textureLod(tex_n, vec3(p / tile[g], float(g)), max(lv, 1.0)).b - 0.5; VERTEX.y += h * high[g] * k * 0.8;
	}
	pos = VERTEX;
}

void layer(int i, vec2 p, vec2 gx, vec2 gy, float k, float wide, float off, out vec3 c, out vec3 t) {
	float s = 1.0 / tile[i]; c = vec3(0.0); t = vec3(0.0); float f = float(i);
	if (k < 0.99) { c = textureGrad(tex_a, vec3(p * s, f), gx * s, gy * s).rgb * (1.0 - k); vec3 q = textureGrad(tex_n, vec3(p * s, f), gx * s, gy * s).rgb; t = vec3(q.rg * 2.0 - 1.0, q.b) * (1.0 - k); }
	if (k > 0.01) { mat2 r = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)); s *= 0.23; vec2 q = r * p * s; float one = k * (1.0 - wide); if (one > 0.01) { c += textureGrad(tex_a, vec3(q, f), r * gx * s, r * gy * s).rgb * one; vec3 a = textureGrad(tex_n, vec3(q, f), r * gx * s, r * gy * s).rgb; t += vec3((a.rg * 2.0 - 1.0) * r, a.b) * one; }
		// and from far off larger again: a whole hillside would show the same patch in rows
		float two = k * wide; if (two > 0.01) { r = mat2(vec2(0.28, -0.96), vec2(0.96, 0.28)); s *= 0.19; q = r * p * s; c += textureGrad(tex_a, vec3(q, f), r * gx * s, r * gy * s).rgb * two; vec3 a = textureGrad(tex_n, vec3(q, f), r * gx * s, r * gy * s).rgb; t += vec3((a.rg * 2.0 - 1.0) * r, a.b) * two; } }
	if (off > 0.01) { c = mix(c, textureLod(tex_a, vec3(0.5, 0.5, f), 8.0).rgb, off); t = mix(t, vec3(0.0, 0.0, 0.5), off); }
}

// noise on a wall, seen from the side that faces us most
vec4 along(vec3 P, vec2 b, float d, float wide, float y) { vec4 r = vec4(0.0); if (b.x > 0.02) r += b.x * texture(noise4, vec2((P.z + d) / wide, y)); if (b.y > 0.02) r += b.y * texture(noise4, vec2((P.x + d) / wide + 0.31, y)); return r; }

// rings where rain falls on standing water
vec3 drops(vec2 p) {
	vec2 o = vec2(0.0); for (int k = 0; k < 2; k++) { vec2 q = p * (k == 0 ? 3.1 : 4.7) + float(k) * 7.3, i = floor(q), f = fract(q) - 0.5; float h = fract(sin(dot(i, vec2(12.9898, 78.233))) * 43758.5453), t = fract(land_clock * (0.9 + 0.5 * h) + h * 7.0); vec2 c = (vec2(h, fract(h * 57.3)) - 0.5) * 0.5; float r = length(f - c), w = r - t * 0.42; o += (f - c) / max(r, 0.02) * sin(w * 46.0) * exp(-w * w * 420.0) * (1.0 - t); } return vec3(o.x, 0.0, o.y) * 0.55;
}
void fragment() {
	vec3 P = pos; float dist = length(P - CAMERA_POSITION_WORLD); vec2 p = P.xz; vec3 N0 = ground_n(p); vec3 gX = dFdx(P), gY = dFdy(P); float far = edge_of(p);
	vec4 nz = texture(noise4, p / 61.0), nb = texture(noise4, p / 437.0 + 0.3); float slope = 1.0 - N0.y; vec4 cov = texture(map_c, p / 1024.0 + 0.5);
	if (far > 0.0) { float up = P.y - land_sea.x; vec4 f = vec4(ease(0.40, 0.60, nb.r * 0.7 + nb.g * 0.5 - up / 900.0) * (1.0 - ease(0.10, 0.34, slope)) * ease(1.0, 4.0, up), 1.0 - ease(0.2, 2.0, up), (1.0 - ease(2.0, 5.0, up)) * (1.0 - ease(0.03, 0.12, slope)), ease(0.10, 0.26, slope + 0.10 * (nb.g - 0.5))); cov = mix(cov, f, far); }
	// what shows, before the stones have their say
	float cliff = ease(0.26, 0.46, slope + 0.10 * (nz.g - 0.5)), rock = max(cov.a, ease(0.12, 0.28, slope + 0.16 * (nz.r - 0.5))) * (1.0 - cliff), life = ease(0.30, 0.62, cov.r + 0.35 * (nz.b - 0.5)), sand = cov.b, shingle = ease(0.50, 0.64, nz.r * 0.6 + nb.b * 0.5) * ease(0.15, 0.6, sand + ease(0.5, 0.9, cov.g) * 0.8);
	float w[6]; float left = 1.0; float cr = min(cov.b, cov.a) * (1.0 - far) * (1.0 - ease(0.22, 0.45, slope)); cliff *= 1.0 - cr; sand *= 1.0 - cr; w[1] = cliff * (1.0 - 0.35 * life * ease(0.5, 0.2, slope)); left -= w[1]; w[5] = life * left * (1.0 - 0.5 * rock); left -= w[5]; w[0] = rock * left; left -= w[0]; w[2] = shingle * left; left -= w[2]; w[3] = sand * left; left -= w[3]; w[4] = max(left, 0.0);
	float k = mix(0.30 * ease(0.42, 0.62, nz.a), 1.0, ease(26.0, 90.0, dist)), wide = ease(110.0, 330.0, dist), off = ease(260.0, 1100.0, dist) * 0.85; vec3 col = vec3(0.0), tn = vec3(0.0); float top = 0.0, sum = 0.0, rgh = 0.0, hgt = 0.0, best = 0.0; vec3 lc[6], lt[6]; float lb[6];
	for (int i = 0; i < 6; i++) {
		lb[i] = 0.0; if (w[i] < 0.03) continue; vec3 c, t;
		if (i == 1) {
			// walls: seen from the side, beds level across the whole coast
			vec2 b = pow(abs(N0.xz), vec2(4.0)); b /= b.x + b.y + 1e-5; vec3 c1 = vec3(0.0), t1 = vec3(0.0), c2 = vec3(0.0), t2 = vec3(0.0); float kk = ease(45.0, 150.0, dist);
			if (b.x > 0.05) layer(1, vec2(P.z, -P.y), vec2(gX.z, -gX.y), vec2(gY.z, -gY.y), 0.0, 0.0, off, c1, t1); if (b.y > 0.05) layer(1, vec2(P.x + 37.0, -P.y), vec2(gX.x, -gX.y), vec2(gY.x, -gY.y), 0.0, 0.0, off, c2, t2);
			c = c1 * b.x + c2 * b.y; vec2 bx = b.xy; vec3 n1 = vec3(0.0, -t1.y, t1.x), n2 = vec3(t2.x, -t2.y, 0.0); vec3 q = n1 * bx.x + n2 * bx.y; t = vec3(q.xz, t1.z * bx.x + t2.z * bx.y);
			if (kk > 0.01) {
				// from far off: the same stone in large, broad beds of harder and softer rock, buttresses with dark clefts between them, stains that run down
				const float g = 0.17; vec3 a1 = vec3(0.0), s1 = vec3(0.0), a2 = vec3(0.0), s2 = vec3(0.0); if (b.x > 0.05) layer(1, vec2(P.z + 5.0, -P.y) * g, vec2(gX.z, -gX.y) * g, vec2(gY.z, -gY.y) * g, 0.0, 0.0, off * 0.5, a1, s1); if (b.y > 0.05) layer(1, vec2(P.x, -P.y) * g, vec2(gX.x, -gX.y) * g, vec2(gY.x, -gY.y) * g, 0.0, 0.0, off * 0.5, a2, s2);
				float hi = P.y + 7.0 * (nb.a - 0.5), r0 = along(P, b, 0.0, 71.0, hi / 520.0).r, r1 = along(P, b, 2.2, 71.0, hi / 520.0).r, st = along(P, b, 0.0, 19.0, hi / 300.0).b, bd = along(P, b, 0.0, 1400.0, hi / 39.0).g;
				float cleft = ease(0.34, 0.56, r0 + 0.25 * (st - 0.5)); vec3 cc = mix(c, a1 * b.x + a2 * b.y, 0.72); cc *= mix(0.40, 1.06, cleft) * (0.62 + 0.70 * bd) * (0.74 + 0.52 * st); cc *= mix(vec3(0.90, 0.95, 1.02), vec3(1.10, 0.96, 0.80), bd); c = mix(c, cc, kk);
				float turn = clamp((r0 - r1) * 5.5, -0.9, 0.9) * kk; vec2 qx = mix(q.xz, vec2(s2.x * bx.y, s1.x * bx.x) * 1.5, kk * 0.8) + vec2(turn * bx.y, turn * bx.x); t = vec3(qx, mix(t.z, s1.z * bx.x + s2.z * bx.y, kk * 0.8)); t.z *= mix(1.0, 0.45 + 0.55 * cleft, kk);
			} lt[i] = t; lc[i] = c; tn.y += 0.0; lb[i] = w[i] * (0.35 + t.z); best = max(best, lb[i]); continue;
		}
		layer(i, p, gX.xz, gY.xz, k, wide, off, c, t); lc[i] = c; lt[i] = t; lb[i] = w[i] * (0.30 + t.z); best = max(best, lb[i]);
	}
	vec3 bump = vec3(0.0); for (int i = 0; i < 6; i++) { if (lb[i] <= 0.0) continue; float b = max(lb[i] - best + 0.16, 0.0); sum += b; col += lc[i] * b; bump += vec3(lt[i].x, 0.0, lt[i].y) * b; hgt += lt[i].z * b; rgh += rough_of[i] * b; if (i == 5) top += b; }
	col /= sum; bump /= sum; hgt /= sum; rgh /= sum; top /= sum;
	// big slow changes of colour, so a kilometre of it never looks like one tile
	col *= 0.72 + 0.56 * nb.g * (0.6 + 0.8 * nz.r); col = mix(col, col * vec3(1.16, 0.94, 0.78), ease(0.45, 0.7, nb.b) * 0.5 * (1.0 - top));
	float grow = mix(0.9, 1.35, ease(20.0, 120.0, dist)); vec3 N = normalize(N0 + bump * grow);
	// the pools: stone that settled out of warm water, pale, banded, stained where things live on it
	float crust = ease(0.42, 0.60, cr + 0.12 * (nz.g - 0.5)); if (crust > 0.01) {
		vec3 pc, pt; layer(6, p, gX.xz, gY.xz, min(k, 0.75), 0.0, off, pc, pt); vec2 fp = p; float side = ease(0.12, 0.30, slope);
		if (side > 0.01) { // down the front of a basin the stone hangs in curtains
			vec2 b = pow(abs(N0.xz), vec2(4.0)); b /= b.x + b.y + 1e-5; vec3 c1 = vec3(0.0), t1 = vec3(0.0), c2 = vec3(0.0), t2 = vec3(0.0); const float hang = 0.45; if (b.x > 0.05) layer(6, vec2(P.z, -P.y * hang), vec2(gX.z, -gX.y * hang), vec2(gY.z, -gY.y * hang), min(k, 0.5), 0.0, off, c1, t1); if (b.y > 0.05) layer(6, vec2(P.x + 37.0, -P.y * hang), vec2(gX.x, -gX.y * hang), vec2(gY.x, -gY.y * hang), min(k, 0.5), 0.0, off, c2, t2);
			pc = mix(pc, c1 * b.x + c2 * b.y, side); vec3 q = vec3(0.0, -t1.y * hang, t1.x) * b.x + vec3(t2.x, -t2.y * hang, 0.0) * b.y; pt = mix(pt, vec3(q.xz, t1.z * b.x + t2.z * b.y), side); fp = mix(p, vec2(P.x + P.z, P.y * 0.5), side); }
		vec4 fl = texture(noise4, fp / 5.0), f2 = texture(noise4, fp / 1.3 + 0.2); float band = 0.5 + 0.5 * sin(P.y * 17.0 + nz.r * 9.0); pc *= mix(vec3(1.0), vec3(1.10, 0.86, 0.64), band * 0.6);
		float film_ = ease(0.50, 0.74, fl.r + 0.34 * (f2.g - 0.5) + 0.20 * (0.5 - pt.z)); pc = mix(pc, vec3(0.105, 0.135, 0.018) * (0.6 + 0.9 * f2.r), film_ * 0.85); pc *= 0.72 + 0.35 * nz.g;
		col = mix(col, pc, crust * (1.0 - 0.6 * top)); hgt = mix(hgt, pt.z, crust); rgh = mix(rgh, mix(0.50, 0.32, film_), crust); N = normalize(mix(N, normalize(N0 + vec3(pt.x, 0.0, pt.y) * grow), crust)); }
	// water: soaked ground is dark and shines, hollows hold a film
	float tide = land_sea.w * (1.0 - ease(-0.2, 1.0, P.y - land_sea.x - land_sea.z - 0.5 * (nz.b - 0.5))), wet = clamp(max(max(cov.g * 1.1 - 0.15 * nz.r, tide), land_mood.y * (0.62 + 0.5 * nz.r)), 0.0, 1.0), film = (1.0 - 0.6 * crust) * ease(0.55, 0.95, wet) * ease(0.62, 0.30, hgt + 0.25 * (nz.g - 0.5)) * ease(0.10, 0.02, slope) * (1.0 - 0.7 * top);
	col *= mix(1.0, mix(0.42, 0.74, crust), wet * (1.0 - 0.45 * top)); rgh = mix(rgh, mix(0.34, 0.62, top), wet); rgh = mix(rgh, 0.045, film); N = normalize(mix(N, N0, film * 0.94));
	if (land_mood.y > 0.05 && dist < 26.0) N = normalize(N + drops(p) * film * land_mood.y * ease(26.0, 8.0, dist));
	float open = open_sky(P), cave = mix(0.62, 1.0, ease(0.05, 0.5, hgt)); fuzz = top; lit = star_on(P, dist);
	ALBEDO = col; ROUGHNESS = rgh; METALLIC = 0.0; SPECULAR = mix(0.42, 0.5, wet); AO = min(open, 1.0) * mix(cave, 1.0, film); AO_LIGHT_AFFECT = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); vec4 a = air_to(P, CAMERA_POSITION_WORLD); FOG = a; EMISSION = called(P);
	if (dbg > 0) { ALBEDO = vec3(0.0); FOG = vec4(0.0); SPECULAR = 0.0; EMISSION = dbg == 1 ? vec3(w[1], w[0], w[5]) : dbg == 2 ? N0 * 0.5 + 0.5 : dbg == 3 ? vec3(w[2], w[3], w[4]) : vec3(fract(P.y), 0.0, 0.0); }
}

void light() {
	float nl = max(dot(NORMAL, LIGHT), 0.0), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.02), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.002);
	float through = pow(max(dot(-LIGHT, VIEW), 0.0), 3.0) * 0.55 + 0.12, soft = fuzz * through * ease(-0.5, 0.4, dot(NORMAL, LIGHT)); DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (nl * (1.0 - 0.35 * fuzz) + soft);
	SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 60.0) * (0.04 + 0.96 * pow(max(1.0 - lh, 0.0), 5.0)) * SPECULAR_AMOUNT * (1.0 - 0.7 * fuzz);
}
