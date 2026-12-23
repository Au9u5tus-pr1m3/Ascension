shader_type spatial;
render_mode unshaded, shadows_disabled, cull_back;
// Small work lamps on rails, girders and galleries.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
uniform vec3 tint = vec3(1.0, 0.40, 0.075);
uniform float energy = 2.6;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() {
	float r = hz2(floor(wp.xz * 3.1) + floor(wp.y * 2.0)); vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD);
	ALBEDO = tint * energy * (0.6 + 0.5 * r) * (0.94 + 0.06 * sin(TIME * 2.0 + r * 40.0)) * pow(1.0 - hz.a, 0.7) + hz.rgb * hz.a;
}
