shader_type spatial;
render_mode unshaded, shadows_disabled;
// shaders/glow.gdshader in the air of the Stacks.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
uniform vec3 tint : source_color = vec3(1.0, 0.7, 0.4);
uniform float energy = 4.0;
instance uniform float level : hint_range(0.0, 6.0), instance_index(2) = 1.0;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() { float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); ALBEDO = tint * energy * level * mix(0.55, 1.0, ndv) * pow(1.0 - hz.a, 0.7) + hz.rgb * hz.a; }
