shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Old shell, long empty: ribbed, bleached above and stained below, mother of pearl inside.
#include "air.gdshaderinc"
varying vec3 pos; varying float lit; varying vec4 c; varying vec3 nor;
void vertex() { pos = VERTEX; c = COLOR; nor = NORMAL; }
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD), in_ = step(9.0, UV.y); vec4 n = texture(noise4, vec2(UV.x * 3.0, UV.y * 5.0) + pos.xz * 0.03), m = texture(noise4, pos.xz / 3.1 + pos.y / 5.0); float grow = 0.5 + 0.5 * sin(UV.y * 260.0 + n.r * 6.0), band = ease(0.35, 0.65, n.g);
	vec3 col = mix(vec3(0.42, 0.36, 0.28), vec3(0.72, 0.67, 0.57), band * 0.7 + grow * 0.25); col = mix(col, vec3(0.30, 0.19, 0.11), ease(0.55, 0.8, m.b) * 0.55); float up = nor.y; col *= mix(0.55, 1.0, ease(-0.4, 0.6, up)); vec3 V = normalize(CAMERA_POSITION_WORLD - pos); float f = dot(V, normalize(nor)); vec3 pearl = vec3(0.62, 0.58, 0.54) * (0.8 + 0.35 * cos(vec3(0.0, 2.1, 4.2) + f * 9.0 + n.r * 5.0) * 0.35); col = mix(col, pearl, in_); col = mix(col, vec3(0.20, 0.21, 0.05), ease(0.50, 0.75, up * 0.5 + m.r * 0.7) * 0.75 * (1.0 - in_));
	lit = star_on(pos, dist); ALBEDO = col * (0.5 + 0.5 * c.a) * (0.85 + 0.3 * grow * (1.0 - in_)); ROUGHNESS = mix(0.62, 0.22, in_); SPECULAR = 0.5; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = open_sky(pos) * c.a; FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
void light() { float nl = max(dot(NORMAL, LIGHT), 0.0), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.03), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.01); DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * nl; SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 30.0) * (0.04 + 0.96 * pow(max(1.0 - lh, 0.0), 5.0)) * SPECULAR_AMOUNT; }
