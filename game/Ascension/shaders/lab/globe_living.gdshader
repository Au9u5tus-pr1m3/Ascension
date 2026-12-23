shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_premul_alpha, depth_draw_never, cull_back;
// The living world, floating over the table.
#define LIVING
#define T_LIVING
#include "res://shaders/space/worlds.gdshaderinc"
#include "res://shaders/lab/globe.gdshaderinc"
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	vec3 rd = normalize(wp - CAMERA_POSITION_WORLD), c = (middle - CAMERA_POSITION_WORLD) / radius; float cs = max(dot(rd, -INV_VIEW_MATRIX[2].xyz), 0.15), px = 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y) * cs * sqrt(cs);
	vec4 w = whole_world(c, world_turn, rd, star, px, true); if (w.a <= 0.0 && lum(w.rgb) < 1e-5) discard;
	ALBEDO = min(w.rgb * bright, vec3(40.0)); ALPHA = clamp(w.a, 0.0, 1.0);
}
