shader_type spatial;
render_mode unshaded, shadows_disabled;
// The glass of a way lamp.
#include "air.gdshaderinc"
uniform float calling = 0.0; varying float on; varying vec3 n;
void vertex() { float along = INSTANCE_CUSTOM.r, run = pow(max(sin((along / 34.0 + land_clock * 0.42) * TAU), 0.0), 7.0); on = 1.0 + calling * 2.6 * run; n = NORMAL; }
void fragment() { float f = pow(max(dot(NORMAL, VIEW), 0.0), 0.7); ALBEDO = mix(vec3(1.0, 0.40, 0.10), vec3(1.0, 0.80, 0.50), f) * (1.2 + 2.6 * f) * on; }
