shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Fronds that lean in the wind, and towards whoever comes near.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform float far_out = 160.0; uniform float shy = 1.0;
varying vec4 c; varying float rnd;
void vertex() {
	vec3 base = NODE_POSITION_WORLD; float tall = length(MODEL_MATRIX[1].xyz); rnd = fract(base.x * 0.137 + base.z * 0.291); c = COLOR; vec3 v = VERTEX; float r = COLOR.r;
	vec3 to = land_feet.xyz + vec3(0.0, 0.9, 0.0) - base; float d = length(to.xz), near = ease(7.0, 1.4, d) * land_feet.w * shy; vec3 dir = vec3(to.x, 0.0, to.z) / max(d, 0.3); float h = max(v.y - base.y, 0.0), a = near * r * 0.75; v += dir * sin(a) * h; v.y -= (1.0 - cos(a)) * h;
	VERTEX = blown(v, base, r * (1.0 - 0.5 * near), tall, COLOR.g + rnd); pos = VERTEX; float k = ease(far_out, far_out * 0.82, length(base - land_cam.xyz)); VERTEX = mix(base, VERTEX, k);
}
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD); if (too_near(dist, FRAGCOORD.xy, 0.45, 1.5)) discard; float mid = 1.0 - abs(UV.x * 2.0 - 1.0); vec3 col = hue(0.25 + 0.5 * c.a + 0.3 * (c.g - 0.5), 0.10 + 0.35 * ease(0.6, 1.0, c.r) + 0.25 * rnd) * (0.75 + 0.35 * ease(0.0, 0.4, mid));
	vec3 N = FRONT_FACING ? NORMAL : -NORMAL; soft_ = 0.5; glow_through = mix(vec3(0.27, 0.42, 0.038), vec3(0.66, 0.54, 0.085), c.r * 0.45 + 0.25 * rnd) * c.b * 0.62 * (0.6 + 0.4 * c.a); lit = star_on(pos, dist); ALBEDO = col; ROUGHNESS = 0.5; SPECULAR = 0.3; NORMAL = N; AO = open_sky(pos) * (0.35 + 0.65 * c.a); FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
