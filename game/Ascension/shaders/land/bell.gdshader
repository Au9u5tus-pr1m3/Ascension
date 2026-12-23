shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Night bells: hang and swing, and light up as the day goes.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform float night = 0.25; varying vec4 c; varying float rnd;
void vertex() {
	vec3 base = NODE_POSITION_WORLD; float tall = length(MODEL_MATRIX[1].xyz); rnd = fract(base.x * 0.731 + base.z * 0.417 + base.y * 0.13); c = COLOR; vec3 v = VERTEX; float h = max(base.y - v.y, 0.0), g = textureLod(noise4, (base.xz - land_wind.xy * land_wind.w) / 60.0, 0.0).r; float a = (0.05 + land_wind.z * 0.55 * g) + sin(land_clock * 2.6 / sqrt(max(tall, 0.2)) + rnd * 6.28) * (0.03 + 0.16 * land_wind.z * g), b = sin(land_clock * 2.1 / sqrt(max(tall, 0.2)) + rnd * 17.0) * (0.02 + 0.10 * land_wind.z); vec3 d = vec3(land_wind.x, 0.0, land_wind.y); v += d * sin(a) * h + cross(d, vec3(0.0, 1.0, 0.0)) * sin(b) * h; v.y += (1.0 - cos(a)) * h; VERTEX = v; pos = v;
}
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD), heart = step(1.9, UV.y), beat = 0.72 + 0.28 * sin(land_clock * (0.7 + 0.5 * rnd) + rnd * 40.0); if (too_near(dist, FRAGCOORD.xy, 0.35, 1.0)) discard; float rib = pow(abs(cos(UV.x * PI)), 14.0) * (1.0 - heart), lip = ease(0.8, 1.0, UV.y) * (1.0 - heart); float dark = 1.0 - open_sky(pos) * 0.6; float on = night * beat * (0.4 + 0.6 * step(0.25, rnd));
	vec3 warm = mix(vec3(0.62, 0.78, 0.13), vec3(0.95, 0.80, 0.22), rnd * 0.6); ALBEDO = mix(hue(0.8, 0.25 + 0.3 * lip), hue(0.2, 0.2), rib * 0.7); EMISSION = warm * on * mix(0.55 * ease(1.0, 0.25, UV.y) + 0.12, 6.0, heart) * (1.0 - 0.6 * rib); soft_ = 0.4; glow_through = vec3(0.62, 0.62, 0.10) * (1.0 - 0.7 * rib) * c.b * 0.7; lit = star_on(pos, dist); ROUGHNESS = 0.35; SPECULAR = 0.4; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = open_sky(pos); FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
