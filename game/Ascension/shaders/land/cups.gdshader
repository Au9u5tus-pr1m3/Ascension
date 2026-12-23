shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Little cups with a wet floor.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform float far_out = 26.0; varying vec4 c; varying vec2 rnd;
void vertex() { vec3 base = NODE_POSITION_WORLD; rnd = INSTANCE_CUSTOM.xy; c = COLOR; float k = ease(far_out, far_out * 0.8, length(base - land_cam.xyz)); VERTEX = base + (blown(VERTEX, base, COLOR.r * 0.25, 0.2, COLOR.g + rnd.x) - base) * k; pos = VERTEX; }
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD), floor_ = step(0.95, UV.y), rim = ease(0.48, 0.60, UV.y) * (1.0 - ease(0.70, 0.80, UV.y)); vec3 col = mix(hue(0.35 + 0.4 * rnd.x, 0.10), hue(0.9, 0.45 + 0.4 * rnd.y), rim); col = mix(col, vec3(0.20, 0.10, 0.03), floor_ * 0.6) * (0.4 + 0.6 * c.a); soft_ = 0.4; glow_through = mix(vec3(0.26, 0.38, 0.04), vec3(0.72, 0.52, 0.09), 0.3 + 0.5 * rnd.y) * c.b * 0.8;
	lit = star_on(pos, dist); ALBEDO = col; ROUGHNESS = mix(0.45, 0.06, floor_); SPECULAR = 0.5; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = open_sky(pos) * (0.4 + 0.6 * c.a); FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
