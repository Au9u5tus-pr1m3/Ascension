shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Bits of glowing rock in the air: bright when they leave, red and gone as they cool.
#include "air.gdshaderinc"
varying float a; varying float age;
void vertex() { float s = length(MODEL_MATRIX[0].xyz); vec3 o = MODEL_MATRIX[3].xyz; age = clamp(INSTANCE_CUSTOM.y, 0.0, 1.0); float d = length(o - CAMERA_POSITION_WORLD); s *= max(1.0, d * 0.010) * (1.0 - 0.5 * age); MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], vec4(o, 1.0)); VERTEX *= s; a = ease(0.0, 0.05, age) * ease(1.0, 0.55, age); }
void fragment() { float d = length(UV - 0.5) * 2.0; vec3 c = mix(vec3(5.0, 2.3, 0.6), vec3(1.6, 0.18, 0.01), ease(0.05, 0.6, age)); ALBEDO = c * exp(-d * d * 5.0) * a; ALPHA = 1.0; }
