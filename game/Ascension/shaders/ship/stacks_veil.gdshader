shader_type spatial;
render_mode unshaded, shadows_disabled, cull_disabled, blend_mix, depth_draw_never;
// Haze in front of a slot in the wall of the hollows. Nothing at arm's length, thick from across the hall.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() { vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); ALBEDO = hz.rgb; ALPHA = hz.a * smoothstep(4.0, 14.0, distance(wp, CAMERA_POSITION_WORLD)); }
