shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// The short hair of the ground. Bends in the wind, lies down under his feet, shrinks away in the distance.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform float far_out = 30.0; uniform float near_in = 0.0;
varying vec4 c; varying vec2 rnd;
void vertex() {
	vec3 base = NODE_POSITION_WORLD; float tall = length(MODEL_MATRIX[1].xyz) * 0.3; rnd = INSTANCE_CUSTOM.xy; c = COLOR; vec3 v = VERTEX; float r = COLOR.r, d = length(base - land_cam.xyz), k = ease(far_out, far_out * 0.78, d) * (near_in > 0.0 ? ease(near_in * 0.78, near_in, d) : 1.0); v = base + (v - base) * k;
	vec3 to = base - land_feet.xyz; float f = length(to.xz), step_ = ease(0.75, 0.15, f) * land_feet.w * step(abs(to.y), 0.6); float h = max(v.y - base.y, 0.0); v.xz += normalize(to.xz + vec2(0.001)) * h * step_ * 0.8; v.y -= h * step_ * 0.75; VERTEX = blown(v, base, r * (1.0 - step_), tall, COLOR.g + rnd.x); pos = VERTEX; NORMAL = normalize(NORMAL + vec3(0.0, 0.8, 0.0));
}
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD); if (too_near(dist, FRAGCOORD.xy, 0.2, 0.55)) discard; float g = texture(noise4, pos.xz / 37.0).g; vec3 col = hue(0.15 + 0.55 * c.a + 0.35 * (g - 0.5), 0.08 + 0.45 * ease(0.45, 1.0, c.r) * (0.4 + rnd.y) + 0.25 * ease(0.5, 0.8, g)); soft_ = 0.75; float bead = step(1.5, UV.y); col = mix(col, vec3(0.42, 0.36, 0.07), bead); glow_through = mix(vec3(0.26, 0.40, 0.036), vec3(0.74, 0.58, 0.09), ease(0.35, 1.0, c.r) * (0.30 + 0.55 * rnd.y)) * c.b * 0.60 * (0.25 + 0.75 * c.a);
	lit = star_on(pos, dist); ALBEDO = col; ROUGHNESS = 0.55; SPECULAR = 0.25; NORMAL = FRONT_FACING ? NORMAL : normalize(mix(-NORMAL, NORMAL, 0.6)); AO = open_sky(pos) * (0.25 + 0.75 * c.a); FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
