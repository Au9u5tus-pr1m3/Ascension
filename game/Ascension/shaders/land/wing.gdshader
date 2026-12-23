shader_type spatial;
render_mode cull_disabled, unshaded, shadows_disabled, fog_disabled;
// Wings a long way off: dark strokes that beat in bursts and then hang.
#include "air.gdshaderinc"
varying vec3 pos;
void vertex() { float p = INSTANCE_CUSTOM.r, x = UV.x, glide = ease(-0.2, 0.5, sin(land_clock * 0.55 + p * 1.7)); VERTEX.y += (sin(land_clock * 8.5 + p - x * 1.3) * 0.42 * glide + 0.14) * x; pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
void fragment() { vec4 a = air_to(pos, CAMERA_POSITION_WORLD); ALBEDO = mix(vec3(0.014, 0.012, 0.011), a.rgb, a.a); }
