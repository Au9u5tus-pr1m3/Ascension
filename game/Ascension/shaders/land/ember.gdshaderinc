// Black glass, and the light of running rock. Needs air.gdshaderinc first.
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;   // glass, wall, clinker, ash, crust, film
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D map_shore : filter_linear, repeat_disable;      // metres to the running rock / 64: inside it above 0
const vec3 HONEY = vec3(0.62, 0.235, 0.050);                      // what the star looks like through a thin edge of black glass
const vec3 FIRE = vec3(1.0, 0.300, 0.045);                        // light that running rock throws on what stands by it

/// The colour of rock by how hot it is, 0 black crust to 1 straight from below.
vec3 molten(float h) { h = clamp(h, 0.0, 1.0); return mix(vec3(0.42, 0.014, 0.0006), mix(vec3(1.7, 0.235, 0.012), vec3(4.4, 1.75, 0.36), ease(0.55, 1.0, h)), ease(0.12, 0.62, h)) * ease(0.02, 0.40, h); }
float far_from_fire(vec2 p) { vec2 a = abs(p); return max(a.x, a.y) < 510.0 ? max(-textureLod(map_shore, p / 1024.0 + 0.5, 0.0).r * 64.0, 0.0) : 64.0; }
/// Metres above the running rock that is nearest.
float over_fire(vec3 p) { vec2 a = abs(p.xz); return max(a.x, a.y) < 510.0 ? max(p.y - textureLod(map_shore, p.xz / 1024.0 + 0.5, 0.0).g, 0.0) : 40.0; }
/// Fire light on a place: how much, and in xyz the way it comes from.
vec4 fire_at(vec3 p, float up) {
	float d = far_from_fire(p.xz); if (d > 40.0) return vec4(0.0, 1.0, 0.0, 0.0); const float e = 2.0; vec2 g = vec2(far_from_fire(p.xz + vec2(e, 0.0)) - far_from_fire(p.xz - vec2(e, 0.0)), far_from_fire(p.xz + vec2(0.0, e)) - far_from_fire(p.xz - vec2(0.0, e))); float l = length(g); vec2 w = l > 0.02 ? -g / l : vec2(0.0);
	float r = sqrt(d * d + 2.2 + up * up); return vec4(normalize(vec3(w.x * d, -up * 0.6 + 0.25, w.y * d)), (0.92 + 0.08 * sin(land_clock * 2.7 + p.x * 0.31) * sin(land_clock * 1.9 + p.z * 0.27)) * 5.2 / (4.0 + r * r * 0.32 + r));
}
