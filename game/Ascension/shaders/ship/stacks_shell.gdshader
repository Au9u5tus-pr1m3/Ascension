shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx, cull_back;
// The closed hull that swells into the aft port hollow: one smooth dark skin without a seam. It only shows what stands round it.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
varying vec3 wp;
varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = mat3(MODEL_MATRIX) * NORMAL; }
void fragment() {
	vec3 n = normalize(wn), v = normalize(CAMERA_POSITION_WORLD - wp); float nv = clamp(dot(n, v), 0.0, 1.0); vec3 r = reflect(-v, n);
	float high = clamp(0.45 + wp.y / 50.0, 0.1, 1.0); vec3 f = vec3(0.10, 0.098, 0.095) + 0.75 * pow(1.0 - nv, 5.0);
	vec3 e = vec3(0.030, 0.029, 0.029) * vec3(0.30, 0.43, 0.56) * (0.2 + 0.8 * clamp(0.5 + 0.5 * n.y, 0.0, 1.0)) * high * 1.6 + stacks_mirror(r, 0.42) * f * 1.5;
	vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); float keep = 1.0 - hz.a;
	ALBEDO = vec3(0.030, 0.029, 0.029) * keep; METALLIC = 0.0; ROUGHNESS = 0.42; SPECULAR = 0.6 * keep; EMISSION = e * keep + hz.rgb * hz.a;
}
