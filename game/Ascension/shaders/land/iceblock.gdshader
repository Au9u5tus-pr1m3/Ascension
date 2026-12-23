shader_type spatial;
render_mode world_vertex_coords, specular_occlusion_disabled;
// Ice that stands on its own: blocks, plates, teeth, the choir. White where it broke, blue where one looks into it, and it glows when the star is behind it.
#include "air.gdshaderinc"
#include "ice.gdshaderinc"
uniform float tile[6]; uniform float size = 1.0; uniform float glassy = 0.45; uniform float rime = 1.0; uniform float beds = 0.0; uniform float far_out = 0.0; uniform float sing = 0.0; uniform float thin = 1.0;   // glassy: how clear; rime: frost on top; sing: how far the choir is awake
varying vec3 pos; varying vec3 nor; varying float lit; varying float frosty; varying float deep_; varying float away; varying vec4 c; varying float who;
void vertex() { vec3 base = NODE_POSITION_WORLD; if (far_out > 0.0) { float k = ease(far_out, far_out * 0.8, length(base - land_cam.xyz)); VERTEX = base + (VERTEX - base) * k; } pos = VERTEX; nor = NORMAL; c = COLOR; who = fract(base.x * 0.137 + base.z * 0.291); }
void take(float i, vec2 p, vec2 gx, vec2 gy, out vec3 a, out vec3 n) { a = textureGrad(tex_a, vec3(p, i), gx, gy).rgb; n = textureGrad(tex_n, vec3(p, i), gx, gy).rgb; n.xy = n.xy * 2.0 - 1.0; }
void fragment() {
	vec3 P = pos, N0 = normalize(nor), gX = dFdx(P), gY = dFdy(P), V = normalize(P - CAMERA_POSITION_WORLD); float dist = length(P - CAMERA_POSITION_WORLD); vec4 nz = texture(noise4, P.xz / 23.0 + P.y / 40.0), nb = texture(noise4, (P.xz + P.y * 0.7) / 4.1 + who); vec3 w = pow(abs(N0), vec3(6.0)); w /= w.x + w.y + w.z;
	float up = N0.y; vec3 col = vec3(0.0), bump = vec3(0.0); float hgt = 0.0, side = beds > 0.5 ? 1.0 : 0.0, s1 = 1.0 / (tile[side > 0.5 ? 1 : 0] * size), s0 = 1.0 / (tile[4] * size); vec3 a, n;
	if (w.x > 0.02) { take(side, vec2(P.z, -P.y) * s1, vec2(gX.z, -gX.y) * s1, vec2(gY.z, -gY.y) * s1, a, n); col += a * w.x; hgt += n.z * w.x; bump += vec3(0.0, -n.y, n.x) * w.x; }
	if (w.z > 0.02) { take(side, vec2(P.x + 3.1, -P.y) * s1, vec2(gX.x, -gX.y) * s1, vec2(gY.x, -gY.y) * s1, a, n); col += a * w.z; hgt += n.z * w.z; bump += vec3(n.x, -n.y, 0.0) * w.z; }
	if (w.y > 0.02) { take(side > 0.5 ? 4.0 : 0.0, P.xz * (side > 0.5 ? s0 : s1), gX.xz * s0, gY.xz * s0, a, n); col += a * w.y; hgt += n.z * w.y; bump += vec3(n.x, 0.0, n.y) * w.y; }
	// clear or milky, piece by piece; edges are white where they broke
	float clear = clamp(glassy * (0.55 + 0.9 * nz.r) * (1.0 - 0.5 * ease(0.55, 0.75, c.g)), 0.0, 1.0), edge = ease(0.54, 0.74, c.g), hollow = 1.0 - ease(0.15, 0.55, c.g); vec3 milk = mix(vec3(0.46, 0.60, 0.67), vec3(0.72, 0.80, 0.83), nb.r); col = mix(vec3(dot(col, vec3(0.3, 0.55, 0.15))) * vec3(0.90, 1.0, 1.05), col, 0.45); col = mix(col * 0.62 + milk * 0.40, mix(col, vec3(0.10, 0.27, 0.38), 0.45) * 0.62, clear); col = mix(col, vec3(0.80, 0.87, 0.89), edge * 0.62); col *= mix(1.0, 0.62, hollow) * (0.86 + 0.28 * c.b); col = mix(col, col * vec3(0.95, 0.72, 0.55), ease(0.62, 0.82, nz.b) * 0.5 * (1.0 - clear));
	vec3 N = normalize(N0 + bump * 0.75); float rgh = mix(0.46, 0.13, clear);
	// frost lies on what faces up
	float top = rime * ease(0.42, 0.78, up + 0.40 * (nb.g - 0.5) + 0.2 * (nz.a - 0.5)); if (top > 0.02) { float sm = 1.0 / tile[3]; vec3 a3, n3; take(3.0, P.xz * sm, gX.xz * sm, gY.xz * sm, a3, n3); col = mix(col, a3 * 0.92, top); N = normalize(mix(N, normalize(N0 + vec3(n3.x, 0.0, n3.y) * 0.8), top)); rgh = mix(rgh, 0.80, top); }
	if (clear > 0.1) { vec3 R = reflect(V, N); vec3 seen = globe_in(R, 0.10 + rgh) + vec3(0.0010, 0.0014, 0.0022) * land_star_col.g + (R.y < 0.0 ? vec3(0.30, 0.38, 0.42) * land_star_col.g * max(land_star.y, 0.0) * 0.8 : vec3(0.0)); RADIANCE = vec4(seen, clear * (1.0 - top)); }
	lit = star_on(P, dist); frosty = top; deep_ = mix(0.35, 1.0, clear) * thin * (0.45 + 0.9 * edge + 0.35 * c.r) * (1.0 - 0.45 * top); away = dist; ALBEDO = col; ROUGHNESS = rgh; SPECULAR = 0.5; AO = c.r * mix(0.65, 1.0, hgt) * mix(1.0, open_sky(P), 0.6); AO_LIGHT_AFFECT = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); FOG = air_to(P, CAMERA_POSITION_WORLD);
	EMISSION = called(P) + INNER * 0.05 * globe_shine(vec3(0.0, 1.0, 0.0)) * deep_ + sing * vec3(0.10, 0.34, 0.46) * (0.35 + 0.65 * pow(max(1.0 - abs(dot(N, -V)), 0.0), 2.0)) * (0.6 + 0.4 * sin(land_clock * 2.3 + who * 40.0 + P.y * 1.7));
}
void light() {
	float nl0 = dot(NORMAL, LIGHT), nl = max(nl0, 0.0), at0 = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.02), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.004), vl = max(dot(-LIGHT, VIEW), 0.0);
	// light goes through: wrapped round the side away from the star, strongest looking towards it. A block is in its own shadow there, so part of that shadow is let go
	float at1 = LIGHT_IS_DIRECTIONAL ? mix(ATTENUATION, 1.0, 0.45 * deep_ * ease(0.25, -0.5, nl0)) * lit : ATTENUATION; float round_ = ease(-1.0, 0.75, nl0) * 0.55 + 0.75 * pow(vl, 3.0) * ease(0.2, -0.5, nl0);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * (at0 * nl * (1.0 - 0.35 * deep_) + at1 * deep_ * round_ * INNER * 0.95 / max(ALBEDO, vec3(0.07)));
	float s = min(ggx(nh, a) * smith(nl, nv, a) * PI, 60.0) * (0.02 + 0.98 * pow(max(1.0 - lh, 0.0), 5.0)); if (LIGHT_IS_DIRECTIONAL && frosty > 0.05 && away < 40.0) s += frosty * grains(pos.xz + pos.y * 0.6, normalize((INV_VIEW_MATRIX * vec4(h, 0.0)).xyz), normalize(nor), away) * 26.0 * ease(40.0, 18.0, away); SPECULAR_LIGHT += LIGHT_COLOR / PI * at0 * nl * s * SPECULAR_AMOUNT;
}
