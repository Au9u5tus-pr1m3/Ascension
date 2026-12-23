shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Shelves of living plate: hard underneath, soft and bright along the rim.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform float far_out = 210.0; varying vec4 c; varying float rnd;
void vertex() { vec3 base = NODE_POSITION_WORLD; rnd = fract(base.x * 0.137 + base.z * 0.291); c = COLOR; float k = ease(far_out, far_out * 0.8, length(base - land_cam.xyz)); VERTEX = base + (blown(VERTEX, base, COLOR.r * 0.10, 1.0, COLOR.g) - base) * k; pos = VERTEX; }
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD), r = UV.y, plate = step(0.2, c.b), ring = 0.5 + 0.5 * sin(r * 34.0 + c.g * 20.0), rim = ease(0.80, 1.0, r) * plate, ray = 0.5 + 0.5 * cos(UV.x * 90.0); if (too_near(dist, FRAGCOORD.xy, 0.4, 1.2)) discard; vec3 col = mix(vec3(0.115, 0.098, 0.060), hue(0.30 + 0.35 * ring * r, 0.12 + 0.25 * rnd), plate * (0.35 + 0.65 * r)); col = mix(col, vec3(0.52, 0.50, 0.20), rim * 0.65); col *= (0.80 + 0.20 * ray) * (0.45 + 0.55 * c.a);
	soft_ = 0.25; glow_through = mix(vec3(0.42, 0.44, 0.06), vec3(0.85, 0.72, 0.18), rim) * c.b * (0.4 + 0.6 * r) * 0.55 * plate; lit = star_on(pos, dist); ALBEDO = col; ROUGHNESS = 0.45; SPECULAR = 0.4; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = open_sky(pos) * (0.4 + 0.6 * c.a); FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
