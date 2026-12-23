shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Flowers of frost: ferns of ice so thin that the star shines through them.
#include "air.gdshaderinc"
uniform float far_out = 70.0; varying vec3 pos; varying float lit; varying float id; varying float t_;
void vertex() { vec3 base = NODE_POSITION_WORLD; float k = ease(far_out, far_out * 0.8, length(base - land_cam.xyz)); vec3 to = base - land_feet.xyz; float f = ease(0.55, 0.2, length(to.xz)) * land_feet.w; VERTEX = base + (VERTEX - base) * k * vec3(1.0, 1.0 - 0.85 * f, 1.0); pos = VERTEX; id = COLOR.g; t_ = COLOR.r; }
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD), x = abs(UV.x * 2.0 - 1.0), s = UV.y * 11.0 - x * 2.6, barb = abs(fract(s) - 0.5) * 2.0, thin = 0.10 + 0.05 * id; float in_ = x < thin ? 1.0 : ease(0.30, 0.62, barb + 0.25 * (1.0 - x)); in_ *= ease(1.0, 0.86, x + 0.25 * barb); if (dist < 22.0 && in_ < 0.5) discard; if (dist < 0.5) discard;
	lit = star_on(pos, dist); vec3 c = mix(vec3(0.50, 0.66, 0.74), vec3(0.86, 0.93, 0.95), t_ * 0.6 + 0.4 * barb); ALBEDO = c; ROUGHNESS = 0.35; SPECULAR = 0.6; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = 0.45 + 0.55 * t_; FOG = air_to(pos, CAMERA_POSITION_WORLD); EMISSION = called(pos);
}
void light() {
	float nl = dot(NORMAL, LIGHT), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0), vl = max(dot(-VIEW, LIGHT), 0.0); vec3 h = normalize(VIEW + LIGHT); float nh = max(dot(NORMAL, h), 0.0); DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (max(nl, 0.0) * 0.6 + 0.30 * abs(nl) + 0.9 * pow(vl, 4.0)); SPECULAR_LIGHT += LIGHT_COLOR / PI * att * pow(nh, 90.0) * 2.0 * SPECULAR_AMOUNT;
}
