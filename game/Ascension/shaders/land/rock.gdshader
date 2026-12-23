shader_type spatial;
render_mode world_vertex_coords;
// Rock that stands on its own: the same stone as the ground, seen from every side, with life where life would sit.
#include "air.gdshaderinc"
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float tile[7]; uniform float rough_of[7];
uniform float size = 1.0;            // how much larger the stone's grain is than on the ground
uniform float alive = 1.0; uniform float beds = 1.0; uniform float far_out = 0.0; uniform float columns = 0.0;
varying vec3 pos; varying vec3 nor; varying float lit; varying float fuzz; varying vec4 c;
void vertex() { vec3 base = NODE_POSITION_WORLD; if (far_out > 0.0) { float k = ease(far_out, far_out * 0.8, length(base - land_cam.xyz)); VERTEX = base + (VERTEX - base) * k; } pos = VERTEX; nor = NORMAL; c = COLOR; }
void take(float i, vec2 p, vec2 gx, vec2 gy, out vec3 a, out vec3 n) { a = textureGrad(tex_a, vec3(p, i), gx, gy).rgb; n = textureGrad(tex_n, vec3(p, i), gx, gy).rgb; n.xy = n.xy * 2.0 - 1.0; }
void fragment() {
	vec3 P = pos, N0 = normalize(nor), gX = dFdx(P), gY = dFdy(P); float dist = length(P - CAMERA_POSITION_WORLD); vec4 nz = texture(noise4, P.xz / 47.0 + P.y / 90.0), nb = texture(noise4, (P.xz + P.y * 0.7) / 9.0); vec3 w = pow(abs(N0), vec3(6.0)); w /= w.x + w.y + w.z;
	float up = N0.y, top = ease(0.45, 0.80, up + 0.35 * (nb.r - 0.5)); vec3 col = vec3(0.0), bump = vec3(0.0); float hgt = 0.0; float s1 = 1.0 / (tile[1] * size), s0 = 1.0 / (tile[0] * size); float side = beds > 0.5 ? 1.0 : 0.0; vec3 a, n;
	if (w.x > 0.02) { take(side, vec2(P.z, -P.y) * (side > 0.5 ? s1 : s0), vec2(gX.z, -gX.y) * (side > 0.5 ? s1 : s0), vec2(gY.z, -gY.y) * (side > 0.5 ? s1 : s0), a, n); col += a * w.x; hgt += n.z * w.x; bump += vec3(0.0, -n.y, n.x) * w.x; }
	if (w.z > 0.02) { take(side, vec2(P.x + 3.1, -P.y) * (side > 0.5 ? s1 : s0), vec2(gX.x, -gX.y) * (side > 0.5 ? s1 : s0), vec2(gY.x, -gY.y) * (side > 0.5 ? s1 : s0), a, n); col += a * w.z; hgt += n.z * w.z; bump += vec3(n.x, -n.y, 0.0) * w.z; }
	if (w.y > 0.02) { take(0.0, P.xz * s0, gX.xz * s0, gY.xz * s0, a, n); col += a * w.y; hgt += n.z * w.y; bump += vec3(n.x, 0.0, n.y) * w.y; }
	if (dist < 14.0) { float f = 5.3, k = ease(14.0, 5.0, dist) * 0.6; vec3 a2, n2; vec2 q = w.y > max(w.x, w.z) ? P.xz : w.x > w.z ? P.zy : P.xy, qx = w.y > max(w.x, w.z) ? gX.xz : w.x > w.z ? gX.zy : gX.xy, qy = w.y > max(w.x, w.z) ? gY.xz : w.x > w.z ? gY.zy : gY.xy; take(0.0, q * s0 * f, qx * s0 * f, qy * s0 * f, a2, n2); col *= mix(1.0, clamp(dot(a2, vec3(0.33)) / 0.075, 0.4, 1.8), k * 0.7); bump += (w.y > max(w.x, w.z) ? vec3(n2.x, 0.0, n2.y) : w.x > w.z ? vec3(0.0, n2.y, n2.x) : vec3(n2.x, n2.y, 0.0)) * k * 0.6; }
	vec3 N = normalize(N0 + bump * mix(1.0, 0.45, columns)); col *= 0.92 + 0.60 * nz.g; col = mix(col, col * vec3(1.20, 0.92, 0.74), ease(0.5, 0.75, nz.b) * 0.55); col *= 0.80 + 0.30 * c.b;
	// edges are rubbed pale, hollows hold dirt
	col *= mix(0.55, 1.0, ease(0.15, 0.55, c.g)) * (1.0 + 0.55 * ease(0.56, 0.75, c.g)); float rgh = 0.78, shade = c.r;
	// the sea's marks: a black line, pale barnacle above it, salt
	float line = land_sea.w * (1.0 - ease(-0.2, 1.4, P.y - land_sea.x - land_sea.z - 0.9 * (nb.b - 0.5))), band = land_sea.w * ease(1.0, 1.7, P.y + 1.1 * (nb.g - 0.5)) * (1.0 - ease(2.2, 3.4, P.y + 1.2 * (nb.r - 0.5))); col = mix(col, vec3(0.20, 0.185, 0.16), band * 0.45 * ease(0.40, 0.6, nb.a)); col *= mix(1.0, 0.40, line); rgh = mix(rgh, 0.30, line);
	float sit = alive * ease(0.44, 0.70, up * 0.62 + 0.38 * nz.r + 0.25 * (nb.b - 0.5) + 0.12 * (shade - 0.6)) * (1.0 - line) * (land_sea.w > 0.5 ? ease(1.6, 3.4, P.y) : 1.0); fuzz = 0.0;
	if (sit > 0.02) { float sm = 1.0 / tile[5]; vec3 a5, n5; take(5.0, P.xz * sm, gX.xz * sm, gY.xz * sm, a5, n5); float k = ease(0.25, 0.55, sit * 1.1 + (n5.z - hgt) * 0.45); col = mix(col, a5 * (0.7 + 0.6 * nz.g), k); N = normalize(mix(N, normalize(N0 + vec3(n5.x, 0.0, n5.y) * 0.9), k)); rgh = mix(rgh, 0.88, k); fuzz = k; }
	lit = star_on(P, dist); ALBEDO = col; ROUGHNESS = rgh; SPECULAR = 0.42; AO = shade * mix(0.6, 1.0, hgt) * mix(1.0, open_sky(P), 0.6); AO_LIGHT_AFFECT = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); FOG = air_to(P, CAMERA_POSITION_WORLD); EMISSION = called(P);
}
void light() {
	float nl = max(dot(NORMAL, LIGHT), 0.0), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.02), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.004);
	float soft = fuzz * (pow(max(dot(-LIGHT, VIEW), 0.0), 3.0) * 0.55 + 0.12) * ease(-0.5, 0.4, dot(NORMAL, LIGHT)); DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (nl * (1.0 - 0.35 * fuzz) + soft); SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 40.0) * (0.04 + 0.96 * pow(max(1.0 - lh, 0.0), 5.0)) * SPECULAR_AMOUNT * (1.0 - 0.7 * fuzz);
}
