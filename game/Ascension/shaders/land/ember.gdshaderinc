// Black glass, and the light of running rock. Needs air.gdshaderinc first.
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;   // glass, wall, clinker, ash, crust, film
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D map_shore : filter_linear, repeat_disable;      // metres to the running rock / 64: inside it above 0
const vec3 HONEY = vec3(0.62, 0.235, 0.050);                      // what the star looks like through a thin edge of black glass
const vec3 FIRE = vec3(1.0, 0.300, 0.045);                        // light that running rock throws on what stands by it

/// The colour of rock by how hot it is, 0 black crust to 1 straight from below.
vec3 molten(float h) { h = clamp(h, 0.0, 1.0); return mix(vec3(0.42, 0.014, 0.0006), mix(vec3(1.7, 0.235, 0.012), vec3(4.4, 1.75, 0.36), ease(0.55, 1.0, h)), ease(0.12, 0.62, h)) * ease(0.02, 0.40, h); }
uniform vec4 cone = vec4(0.0, 0.0, 0.0, 0.0);                      // the mountain that burns: xz its middle, y how high its lip stands, w how wide it is
/// What the red clouds give back from above, and the last of the day from its own side: enough to see where one puts one's feet.
vec3 cloud_light(vec3 N, float open) {
	vec3 s = normalize(vec3(land_star.x, 0.0, land_star.z)); float up = N.y * 0.5 + 0.5, to = dot(N, s) * 0.5 + 0.5; return (vec3(0.34, 0.135, 0.150) * up * up + vec3(0.26, 0.075, 0.040) * to * to + vec3(0.075, 0.050, 0.125) * (1.0 - to)) * open * (1.0 - 0.45 * land_cloud.w);
}
/// Rock that runs down the mountain, in threads that find their own way: how hot, and in y how much it lights the slope beside it.
vec2 threads(vec3 p) {
	vec2 q = p.xz - cone.xy; float r = length(q) / cone.w; if (r > 1.25) return vec2(0.0); float bend = (textureLod(noise4, p.xz / 410.0, 0.0).r - 0.5) * 0.9 + (textureLod(noise4, p.xz / 130.0 + 0.4, 0.0).g - 0.5) * 0.35, a = (atan(q.y, q.x) / TAU + 0.5) * 13.0 + bend * ease(0.0, 0.5, r) * 1.15, k = mod(floor(a), 13.0), h = fract(sin(k * 91.7) * 4375.5), h2 = fract(sin(k * 37.3) * 917.3);
	float off = abs(fract(a) - 0.30 - 0.40 * h2) * r * cone.w * TAU / 13.0, len = h < 0.14 ? 0.0 : 0.30 + 0.95 * h2, wide = (5.0 + 9.0 * h) * (0.6 + 0.6 * ease(0.0, 0.6, r)), on = ease(len, len * 0.72, r) * ease(0.02, 0.05, r); float run = 0.62 + 0.38 * textureLod(noise4, vec2(k * 0.37, r * 3.1 - land_clock * 0.004), 0.0).b;
	return vec2(max(ease(wide, wide * 0.35, off) * on * run, ease(0.085, 0.050, r) * 0.95), max(exp(-off / 26.0) * on * 0.55, ease(0.20, 0.05, r)));
}
float far_from_fire(vec2 p) { vec2 a = abs(p); return max(a.x, a.y) < 510.0 ? max(-textureLod(map_shore, p / 1024.0 + 0.5, 0.0).r * 64.0, 0.0) : 64.0; }
/// Metres above the running rock that is nearest.
float over_fire(vec3 p) { vec2 a = abs(p.xz); return max(a.x, a.y) < 510.0 ? max(p.y - textureLod(map_shore, p.xz / 1024.0 + 0.5, 0.0).g, 0.0) : 40.0; }
/// Fire light on a place: how much, and in xyz the way it comes from.
vec4 fire_at(vec3 p, float up) {
	float d = far_from_fire(p.xz); if (d > 40.0) return vec4(0.0, 1.0, 0.0, 0.0); const float e = 2.0; vec2 g = vec2(far_from_fire(p.xz + vec2(e, 0.0)) - far_from_fire(p.xz - vec2(e, 0.0)), far_from_fire(p.xz + vec2(0.0, e)) - far_from_fire(p.xz - vec2(0.0, e))); float l = length(g); vec2 w = l > 0.02 ? -g / l : vec2(0.0);
	float r = sqrt(d * d + 2.2 + up * up); return vec4(normalize(vec3(w.x * d, -up * 0.6 + 0.25, w.y * d)), (0.92 + 0.08 * sin(land_clock * 2.7 + p.x * 0.31) * sin(land_clock * 1.9 + p.z * 0.27)) * 5.2 / (4.0 + r * r * 0.32 + r));
}
