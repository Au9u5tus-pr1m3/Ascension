shader_type spatial;
render_mode world_vertex_coords, specular_occlusion_disabled;
// Black glass that stands on its own: blades, blocks and splinters. A mirror for the sky, and at its thin edges honey-coloured when the star is behind it.
#include "air.gdshaderinc"
#include "ember.gdshaderinc"
uniform sampler2D map_h : filter_linear, repeat_disable;
float ground_low(vec3 p) { vec2 a = abs(p.xz); return max(a.x, a.y) < 510.0 ? textureLod(map_h, ((p.xz + 512.0) * 2.0 + 0.5) / 2049.0, 0.0).r : p.y; }
uniform float tile[6]; uniform float size = 1.0; uniform float glassy = 0.8; uniform float dust = 1.0; uniform float far_out = 0.0; uniform float thin = 1.0; uniform float stony = 0.0;   // stony: the old rock of a tunnel instead of glass
varying vec3 pos; varying vec3 nor; varying float lit; varying float edge_; varying vec4 c; varying float who;
void vertex() { vec3 base = NODE_POSITION_WORLD; if (far_out > 0.0) { float k = ease(far_out, far_out * 0.8, length(base - land_cam.xyz)); VERTEX = base + (VERTEX - base) * k; } pos = VERTEX; nor = NORMAL; c = COLOR; who = fract(base.x * 0.137 + base.z * 0.291); }
void take(float i, vec2 p, vec2 gx, vec2 gy, out vec3 a, out vec3 n) { a = textureGrad(tex_a, vec3(p, i), gx, gy).rgb; n = textureGrad(tex_n, vec3(p, i), gx, gy).rgb; n.xy = n.xy * 2.0 - 1.0; }
void fragment() {
	vec3 P = pos, N0 = normalize(nor), gX = dFdx(P), gY = dFdy(P), V = normalize(P - CAMERA_POSITION_WORLD); float dist = length(P - CAMERA_POSITION_WORLD); vec4 nz = texture(noise4, P.xz / 23.0 + P.y / 40.0), nb = texture(noise4, (P.xz + P.y * 0.7) / 4.1 + who); vec3 w = pow(abs(N0), vec3(6.0)); w /= w.x + w.y + w.z; vec3 col = vec3(0.0), bump = vec3(0.0), a, n; float hgt = 0.0, side = stony > 0.5 ? 1.0 : 0.0, s1 = 1.0 / (tile[stony > 0.5 ? 1 : 0] * size);
	if (w.x > 0.02) { take(side, vec2(P.z, -P.y) * s1, vec2(gX.z, -gX.y) * s1, vec2(gY.z, -gY.y) * s1, a, n); col += a * w.x; hgt += n.z * w.x; bump += vec3(0.0, -n.y, n.x) * w.x; }
	if (w.z > 0.02) { take(side, vec2(P.x + 3.1, -P.y) * s1, vec2(gX.x, -gX.y) * s1, vec2(gY.x, -gY.y) * s1, a, n); col += a * w.z; hgt += n.z * w.z; bump += vec3(n.x, -n.y, 0.0) * w.z; }
	if (w.y > 0.02) { take(0.0, P.xz * s1, gX.xz * s1, gY.xz * s1, a, n); col += a * w.y; hgt += n.z * w.y; bump += vec3(n.x, 0.0, n.y) * w.y; }
	float glass = clamp(glassy * (0.65 + 0.7 * nz.r), 0.0, 1.0) * (1.0 - stony), edge = ease(0.53, 0.72, c.g); vec3 N = normalize(N0 + bump * mix(0.8 + 0.5 * stony, 0.42, glass)); col *= mix(1.15, 0.55, glass) * mix(0.55, 1.0, ease(0.15, 0.55, c.g)); col = mix(col, vec3(0.115, 0.100, 0.098), edge * 0.35 * (1.0 - glass)) * mix(1.0, 0.40, stony); float rgh = mix(mix(0.58, 0.74, stony), 0.13, glass);
	float top = dust * ease(0.45, 0.80, N0.y + 0.40 * (nb.g - 0.5) + 0.2 * (nz.a - 0.5)); if (top > 0.02) { float sm = 1.0 / tile[3]; vec3 a3, n3; take(3.0, P.xz * sm, gX.xz * sm, gY.xz * sm, a3, n3); col = mix(col, a3 * 0.9, top); N = normalize(mix(N, normalize(N0 + vec3(n3.x, 0.0, n3.y) * 0.8), top)); rgh = mix(rgh, 0.86, top); }
	vec4 fl = fire_at(P, max(max(P.y - ground_low(P), 0.0), over_fire(P) * 0.8)); float in_ = max(dot(N, fl.xyz) * 0.72 + 0.28, 0.0); vec3 R = reflect(V, N); float sheen = pow(max(dot(R, fl.xyz), 0.0), mix(34.0, 4.0, rgh)) * (0.05 + 0.95 * pow(max(1.0 - max(dot(N, -V), 0.0), 0.0), 5.0)) * (1.0 - rgh);
	lit = star_on(P, dist); edge_ = (0.10 + 0.95 * edge + 0.30 * pow(max(1.0 - abs(dot(N0, V)), 0.0), 2.0)) * thin * glass * (1.0 - top); ALBEDO = col; ROUGHNESS = rgh; SPECULAR = 0.55; AO = c.r * mix(0.65, 1.0, hgt) * mix(1.0, open_sky(P), 0.6); AO_LIGHT_AFFECT = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); FOG = air_to(P, CAMERA_POSITION_WORLD); EMISSION = called(P) + col * cloud_light(N, AO) + FIRE * fl.w * (col * in_ * 1.5 + sheen * 2.2 + HONEY * edge_ * 0.10 * max(-dot(N, fl.xyz) * 0.5 + 0.5, 0.0));
}
void light() {
	float nl0 = dot(NORMAL, LIGHT), nl = max(nl0, 0.0), at0 = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.02), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.006), vl = max(dot(-LIGHT, VIEW), 0.0);
	float at1 = LIGHT_IS_DIRECTIONAL ? mix(ATTENUATION, 1.0, 0.55 * edge_ * ease(0.25, -0.5, nl0)) * lit : ATTENUATION; DIFFUSE_LIGHT += LIGHT_COLOR / PI * (at0 * nl + at1 * edge_ * (0.10 + 1.5 * pow(vl, 4.0)) * ease(0.35, -0.4, nl0) * HONEY / max(ALBEDO, vec3(0.02)));
	SPECULAR_LIGHT += LIGHT_COLOR / PI * at0 * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 60.0) * (0.045 + 0.955 * pow(max(1.0 - lh, 0.0), 5.0)) * SPECULAR_AMOUNT;
}
