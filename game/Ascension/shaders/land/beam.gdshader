shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// The light that stands on the lander: seen from everywhere he can go, brighter as the sky goes dark.
#include "air.gdshaderinc"
uniform float power = 0.1; uniform float high = 130.0; uniform vec3 tint = vec3(1.0, 0.66, 0.34); varying vec3 pos; varying float up;
void vertex() { vec3 base = MODEL_MATRIX[3].xyz; vec3 to = CAMERA_POSITION_WORLD - base; float d = length(to.xz); vec3 side = normalize(vec3(to.z, 0.0, -to.x) + vec3(0.0001, 0.0, 0.0)); up = UV.y; pos = base + side * VERTEX.x * max(0.9, d * 0.0045) + vec3(0.0, VERTEX.y * high, 0.0); POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(pos, 1.0); }
void fragment() { float x = abs(UV.x * 2.0 - 1.0), core = exp(-x * x * 26.0) + exp(-x * 4.0) * 0.16 * (1.0 - x), h = 1.0 - UV.y; float dust = 0.7 + 0.6 * texture(noise4, vec2(pos.x * 0.02 + UV.x * 0.1, pos.y * 0.012 - land_clock * 0.03)).r; vec4 a = air_to(pos, CAMERA_POSITION_WORLD); ALBEDO = tint * core * pow(max(1.0 - h, 0.0), 1.4) * ease(0.0, 0.01, h) * dust * power * (1.0 - a.a * 0.75); }
