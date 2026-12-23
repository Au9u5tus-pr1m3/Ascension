shader_type spatial;
render_mode world_vertex_coords, cull_back, specular_occlusion_disabled;
// The ground of the ember world: glass that froze as it ran, clinker, ash, and fire in the cracks near the river.
#include "air.gdshaderinc"
#include "land_height.gdshaderinc"
#include "ember.gdshaderinc"
uniform float tile[6]; uniform float high[6]; uniform float rough_of[6]; uniform float lod_k = 1.5; uniform int dbg = 0; uniform vec4 lid = vec4(0.0);   // the crossing: xy its middle, z how far it reaches
varying vec3 pos; varying float lit; varying float fuzz; varying float glassy;

void vertex() {
	float s = length(MODEL_MATRIX[0].xyz), d = length(vec3(VERTEX.xz - land_cam.xz, land_cam.w)), edge = lod_k * 64.0 * s, m = s > 200.0 ? 0.0 : ease(0.76, 0.95, d / edge); vec2 odd = fract(UV * 0.5) * 2.0; VERTEX.xz -= odd * s * m; vec2 p = VERTEX.xz; VERTEX.y = ground_y(p); NORMAL = vec3(0.0, 1.0, 0.0);
	if (d < 34.0) { vec4 c = textureLod(map_c, p / 1024.0 + 0.5, 0.0); vec3 n = ground_n(p); float k = 1.0 - ease(18.0, 34.0, d), lv = log2(max(s * 1024.0 / 2.0, 1.0)) - 1.0; int g = c.a > 0.5 ? 2 : c.b > 0.5 ? 3 : c.r > 0.5 ? 5 : c.g > 0.4 ? 0 : 4; if (1.0 - n.y > 0.36) g = 1; float h = textureLod(tex_n, vec3(p / tile[g], float(g)), max(lv, 1.0)).b - 0.5; VERTEX.y += h * high[g] * k * 0.75; }
	pos = VERTEX;
}
void layer(int i, vec2 p, vec2 gx, vec2 gy, float k, float off, out vec3 c, out vec3 t) {
	float s = 1.0 / tile[i]; c = vec3(0.0); t = vec3(0.0); float f = float(i);
	if (k < 0.99) { c = textureGrad(tex_a, vec3(p * s, f), gx * s, gy * s).rgb * (1.0 - k); vec3 q = textureGrad(tex_n, vec3(p * s, f), gx * s, gy * s).rgb; t = vec3(q.rg * 2.0 - 1.0, q.b) * (1.0 - k); }
	if (k > 0.01) { mat2 r = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)); s *= 0.23; vec2 q = r * p * s; c += textureGrad(tex_a, vec3(q, f), r * gx * s, r * gy * s).rgb * k; vec3 a = textureGrad(tex_n, vec3(q, f), r * gx * s, r * gy * s).rgb; t += vec3((a.rg * 2.0 - 1.0) * r, a.b) * k; }
	if (off > 0.01) { c = mix(c, textureLod(tex_a, vec3(0.5, 0.5, f), 8.0).rgb, off); t = mix(t, vec3(0.0, 0.0, 0.5), off); }
}
void fragment() {
	vec3 P = pos; float dist = length(P - CAMERA_POSITION_WORLD); vec2 p = P.xz; vec3 V = (P - CAMERA_POSITION_WORLD) / dist, N0 = ground_n(p), gX = dFdx(P), gY = dFdy(P); float far = edge_of(p), slope = 1.0 - N0.y; vec4 nz = texture(noise4, p / 57.0), nb = texture(noise4, p / 403.0 + 0.3), nk = texture(noise4, p / 2900.0 + 0.6), cov = texture(map_c, p / 1024.0 + 0.5);
	if (far > 0.0) { vec4 f = vec4(0.0, ease(0.40, 0.60, nz.r * 0.6 + nb.g * 0.4), ease(0.46, 0.66, nz.b * 0.6 + nb.b * 0.45) * (1.0 - ease(0.10, 0.30, slope)), ease(0.50, 0.66, nz.g * 0.6 + nb.r * 0.4)); cov = mix(cov, f, far); }
	float w[6]; float left = 1.0, wall = ease(0.26, 0.44, slope + 0.10 * (nz.g - 0.5)), life = ease(0.34, 0.66, cov.r + 0.35 * (nz.b - 0.5)), clinker = ease(0.34, 0.62, cov.a + 0.30 * (nz.g - 0.5)), ash = ease(0.30, 0.66, cov.b + 0.40 * (nz.a - 0.5)), glass = ease(0.28, 0.56, cov.g + 0.30 * (nz.r - 0.5));
	float fd = far_from_fire(p); float hot = exp(-max(fd - 0.4, 0.0) / 3.4), onlid = lid.z > 0.0 ? ease(lid.z, lid.z * 0.6, length(p - lid.xy)) : 0.0; float above = over_fire(P); hot *= mix(exp(-max(above - 0.25, 0.0) / 0.85), 1.0, onlid); life *= 1.0 - ease(14.0, 6.0, fd); ash *= 1.0 - 0.8 * onlid; clinker *= 1.0 - onlid;
	w[1] = wall * (1.0 - onlid); left -= w[1]; w[5] = life * left; left -= w[5]; w[2] = clinker * left; left -= w[2]; w[3] = ash * left; left -= w[3]; w[0] = glass * left * (1.0 - onlid) * (1.0 - ease(5.0, 1.5, fd)); left -= w[0]; w[4] = max(left, 0.0);
	float k = mix(0.30 * ease(0.42, 0.62, nz.a), 1.0, ease(26.0, 90.0, dist)), off = ease(300.0, 1200.0, dist) * 0.80; vec3 lc[6], lt[6]; float lb[6], best = 0.0;
	for (int i = 0; i < 6; i++) {
		lb[i] = 0.0; if (w[i] < 0.03) continue; vec3 c, t;
		if (i == 1) {
			vec2 b = pow(abs(N0.xz), vec2(4.0)); b /= b.x + b.y + 1e-5; vec3 c1 = vec3(0.0), t1 = vec3(0.0), c2 = vec3(0.0), t2 = vec3(0.0); float kk = ease(60.0, 190.0, dist);
			if (b.x > 0.05) layer(1, vec2(P.z, -P.y), vec2(gX.z, -gX.y), vec2(gY.z, -gY.y), kk, off, c1, t1); if (b.y > 0.05) layer(1, vec2(P.x + 37.0, -P.y), vec2(gX.x, -gX.y), vec2(gY.x, -gY.y), kk, off, c2, t2);
			c = c1 * b.x + c2 * b.y; vec3 q = vec3(0.0, -t1.y, t1.x) * b.x + vec3(t2.x, -t2.y, 0.0) * b.y; t = vec3(q.xz, t1.z * b.x + t2.z * b.y); lb[i] = w[i] * (0.35 + t.z);
		} else { layer(i, p, gX.xz, gY.xz, i == 0 ? ease(60.0, 170.0, dist) : i == 4 ? mix(k, 0.0, max(onlid, hot)) : k, off, c, t); lb[i] = w[i] * (0.30 + t.z); }
		if (i == 3) c *= vec3(1.68, 1.44, 1.52); lc[i] = c; lt[i] = t; best = max(best, lb[i]);
	}
	vec4 nw = texture(noise4, vec2(P.x + P.z * 0.93, P.y * 1.5 + P.z * 0.2) / 8.3 + nb.rg * 0.4); vec3 col = vec3(0.0), bump = vec3(0.0); float sum = 0.0, hgt = 0.0, rgh = 0.0, gl = 0.0, green = 0.0, crust = 0.0, split = 0.0;
	for (int i = 0; i < 6; i++) { if (lb[i] <= 0.0) continue; float b = max(lb[i] - best + 0.14, 0.0); sum += b; if (i == 0) gl = b; if (i == 5) green = b; if (i == 4) crust = b; split += b * (i == 1 ? max(ease(0.050, 0.004, abs(nw.g - 0.5)) * ease(0.36, 0.56, nz.a), ease(0.040, 0.004, abs(nw.r - 0.5)) * ease(0.44, 0.60, nz.b)) : i == 4 ? ease(0.56, 0.86, lt[i].z) : i == 2 ? ease(0.16, 0.03, lt[i].z) : ease(0.24, 0.08, lt[i].z) * 0.8); col += lc[i] * b; bump += vec3(lt[i].x, 0.0, lt[i].y) * b; hgt += lt[i].z * b; rgh += rough_of[i] * b; }
	col /= sum; bump /= sum; hgt /= sum; rgh /= sum; gl /= sum; green /= sum; crust /= sum; split /= sum;
	float old = ease(0.44, 0.70, nb.g * 0.55 + nk.g * 0.55); col *= mix(1.0, 0.56, old); col = mix(col, col * vec3(1.35, 0.86, 0.66), ease(0.50, 0.74, nb.b * 0.6 + nk.b * 0.45) * 0.7 * (1.0 - green)); vec3 N = normalize(N0 + bump * mix(0.9, 1.3, ease(20.0, 120.0, dist)));
	// a skin of ash dulls the glass, more in some places than in others
	float dull = ease(0.42, 0.72, nz.b * 0.6 + nb.r * 0.4) * (1.0 - 0.6 * gl * ease(0.3, 0.6, nz.a)); rgh = mix(rgh, 0.72, dull * 0.55 * (1.0 - green)); col = mix(col, vec3(0.105, 0.088, 0.076), dull * 0.28 * (1.0 - green));
	// fire: in the cracks beside the river and all over its lid, brighter where a crack is deep; and its light on everything near
	vec4 fl = fire_at(P, above * 0.8); float crack = split, beat = 0.75 + 0.25 * sin(land_clock * 0.7 + nz.r * 14.0 + p.x * 0.4); float heat = crack * max(hot * 0.95, onlid * 1.12) * beat; vec3 glow = molten(heat * (0.62 + 0.38 * texture(noise4, p / 3.7 + land_clock * 0.004).r * 1.4)) * 0.85;
	// thin fires far off on the night side, along old cracks
	if (dist > 380.0) { float ln = ease(0.018, 0.0, abs(nk.r - 0.5)) * ease(0.50, 0.64, nk.b) + 0.7 * ease(0.022, 0.0, abs(nb.r - 0.5)) * ease(0.58, 0.70, nk.a); glow += molten(0.34 + 0.3 * nz.r) * ln * ease(380.0, 900.0, dist) * 0.42 * (cone.w > 0.0 ? ease(cone.w * 0.9, cone.w * 1.3, length(p - cone.xy)) : 1.0); if (cone.w > 0.0) { vec2 th = threads(P); glow += molten(th.x) * ease(0.05, 0.3, th.x) * 1.15 + FIRE * th.y * (0.05 + col) * 0.9; } }
	float in_ = max(dot(N, fl.xyz) * 0.72 + 0.28, 0.0) * (1.0 - onlid * 0.4); float open = open_sky(P), cave = mix(0.55, 1.0, ease(0.05, 0.5, hgt)); fuzz = green; glassy = gl; lit = star_on(P, dist);
	vec3 R = reflect(V, N); float sheen = pow(max(dot(R, normalize(fl.xyz * vec3(1.0, 0.25, 1.0))), 0.0), mix(26.0, 4.0, rgh)) * (0.04 + 0.96 * pow(max(1.0 - max(dot(N, -V), 0.0), 0.0), 5.0)) * (1.0 - rgh);
	ALBEDO = col; ROUGHNESS = rgh; METALLIC = 0.0; SPECULAR = 0.55; AO = min(open, 1.0) * cave; AO_LIGHT_AFFECT = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); FOG = air_to(P, CAMERA_POSITION_WORLD);
	EMISSION = called(P) + glow + col * cloud_light(N, AO) + FIRE * fl.w * (col * in_ * cave * 1.5 + sheen * 1.6) + vec3(0.36, 0.60, 0.075) * 0.012 * green * ease(0.35, 0.8, hgt) * (0.7 + 0.3 * sin(land_clock * 0.6 + p.x * 0.7 + nz.r * 9.0));
	if (dbg > 0) { ALBEDO = vec3(0.0); FOG = vec4(0.0); SPECULAR = 0.0; EMISSION = dbg == 1 ? vec3(w[1], w[0], w[5]) : dbg == 2 ? N0 * 0.5 + 0.5 : dbg == 3 ? vec3(w[2], w[3], w[4]) : vec3(fl.w); }
}
void light() {
	float nl = max(dot(NORMAL, LIGHT), 0.0), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.02), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.018), through = pow(max(dot(-LIGHT, VIEW), 0.0), 3.0) * 0.55 + 0.12; DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (nl + fuzz * through * ease(-0.5, 0.4, dot(NORMAL, LIGHT)));
	SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 34.0) * (0.045 + 0.955 * pow(max(1.0 - lh, 0.0), 5.0)) * SPECULAR_AMOUNT;
}
