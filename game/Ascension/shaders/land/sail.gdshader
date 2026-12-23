shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Living sails: a thin web between ribs. The star shines through them.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform sampler2D web : filter_linear_mipmap_anisotropic, repeat_enable;     // veins, thickness, holes
varying vec4 c; varying float rnd;
void vertex() {
	vec3 base = NODE_POSITION_WORLD; float tall = length(MODEL_MATRIX[1].xyz); rnd = fract(base.x * 0.137 + base.z * 0.291); c = COLOR; vec3 v = VERTEX, n = NORMAL; float r = COLOR.r;
	float t = land_clock, g = textureLod(noise4, (base.xz - land_wind.xy * land_wind.w) / 95.0, 0.0).r; v += n * (sin(UV.y * 7.0 - t * 1.6 + UV.x * 5.0 + rnd * 9.0) * 0.016 + sin(UV.y * 17.0 - t * 3.7 + UV.x * 13.0) * 0.006) * tall * r * (0.3 + land_wind.z * (0.5 + g)) * COLOR.b; VERTEX = blown(v, base, r * 0.55, tall * 1.6, rnd); pos = VERTEX;
}
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD); if (too_near(dist, FRAGCOORD.xy, 0.6, 2.0)) discard; vec3 w = texture(web, UV).rgb; float thin = c.b, rib = 1.0 - step(0.02, thin); float edge = ease(0.86, 1.0, UV.y);
	float hole = mix(1.0, w.b, ease(0.62, 1.02, UV.y * (0.74 + 0.34 * rnd))) + 0.14 - 0.30 * edge * (0.3 + 0.8 * w.g); if (rib < 0.5) { ALPHA = hole; ALPHA_SCISSOR_THRESHOLD = 0.32; } else { ALPHA = 1.0; ALPHA_SCISSOR_THRESHOLD = 0.32; }
	float vein = max(w.r, rib); vec3 web_c = hue(0.35 + 0.6 * w.g + 0.25 * (rnd - 0.5), 0.04 + 0.45 * edge + 0.22 * rnd * UV.y); vec3 col = mix(web_c, hue(0.15, 0.30) * 0.75, vein * 0.8); col *= 0.55 + 0.45 * c.a;
	vec3 N = FRONT_FACING ? NORMAL : -NORMAL; soft_ = 0.35; float ripe = ease(0.55, 1.05, UV.y) * (0.35 + 0.65 * rnd); glow_through = mix(vec3(0.215, 0.400, 0.034), vec3(0.720, 0.560, 0.085), ripe) * (1.0 - vein * 0.90) * (0.25 + 0.75 * w.g) * mix(0.55, 1.0, thin) * 0.92;
	lit = star_on(pos, dist); ALBEDO = col; ROUGHNESS = 0.42; SPECULAR = 0.35; NORMAL = N; AO = open_sky(pos) * (0.6 + 0.4 * c.a); FOG = air_to(pos, CAMERA_POSITION_WORLD); BACKLIGHT = vec3(0.0);
}
