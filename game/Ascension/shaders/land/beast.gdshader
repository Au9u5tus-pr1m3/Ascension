shader_type spatial;
render_mode cull_disabled;
// Things that are only ever seen as shapes: nearly black, edged by the light behind them, and gone into dark mist when one comes close.
#include "air.gdshaderinc"
uniform float seen = 1.0; uniform float near_out = 9.0; varying vec3 pos; varying float lit;
void vertex() { pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD); vec4 n = texture(noise4, pos.xz / 2.6 + vec2(pos.y / 3.0, land_clock * 0.09)); float k = seen * mix(1.0, ease(near_out * 0.35, near_out, dist), 0.93); if (n.r * 0.7 + n.b * 0.3 > k * 1.05) discard;
	ALBEDO = vec3(0.012, 0.011, 0.010); ROUGHNESS = 0.55; SPECULAR = 0.3; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; lit = star_on(pos, dist); AO = 0.4; FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
void light() { float nl = max(dot(NORMAL, LIGHT), 0.0), rim = pow(max(1.0 - max(dot(NORMAL, VIEW), 0.0), 0.0), 3.0) * pow(max(dot(-VIEW, LIGHT), 0.0), 2.0); DIFFUSE_LIGHT += LIGHT_COLOR / PI * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0) * (nl + rim * 5.0); }
