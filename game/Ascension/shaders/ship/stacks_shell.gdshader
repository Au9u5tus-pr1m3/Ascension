shader_type spatial;
render_mode diffuse_lambert, specular_schlick_ggx, cull_back;
// The closed hull that swells into the aft port hollow: a smooth dark skin of large plates, close fitted, that shows what stands round it and says nothing about what is inside.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
varying vec3 wp;
varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = mat3(MODEL_MATRIX) * NORMAL; }
void fragment() {
	// plates laid like bricks, each a hair out of line with its neighbours: without them nobody could tell how large it is, or that it is finished at all
	vec2 g = vec2(wp.z / 3.6, atan((wp.y - 1.0) / 12.0, (wp.x + 31.0) / 18.0) * 6.5); float row = floor(g.y); g.x += 0.5 * mod(row, 2.0) + 0.17 * hz1(row); vec2 id = floor(g), q = fract(g), m = min(q, 1.0 - q) * vec2(3.6, 2.3);
	float fp = max(length(fwidth(wp)), 0.0004), seam = (1.0 - smoothstep(0.005, 0.009 + fp * 1.4, min(m.x, m.y))) * min(1.0, 0.030 / fp), a = hz2(id), b = hz2(id + 17.3), c = hz2(id + 5.1);
	float lamp = step(0.90, hz2(id + 31.0)) * (1.0 - smoothstep(0.012, 0.020 + fp, length((q - vec2(0.065, 0.12)) * vec2(3.6, 2.3)))) * min(1.0, 0.05 / fp), tone = (0.80 + 0.40 * b) * (1.0 - 0.72 * seam), rough = 0.34 + 0.17 * a;
	vec3 n = normalize(normalize(wn) + (vec3(a, b, c) - 0.5) * 0.045), v = normalize(CAMERA_POSITION_WORLD - wp); float nv = clamp(dot(n, v), 0.0, 1.0); vec3 r = reflect(-v, n);
	float high = clamp(0.45 + wp.y / 50.0, 0.1, 1.0); vec3 f = vec3(0.10, 0.098, 0.095) + 0.75 * pow(1.0 - nv, 5.0);
	vec3 e = vec3(0.030, 0.029, 0.029) * vec3(0.30, 0.43, 0.56) * (0.2 + 0.8 * clamp(0.5 + 0.5 * n.y, 0.0, 1.0)) * high * 1.6 + stacks_mirror(r, rough) * f * 1.5; e = e * tone + vec3(1.0, 0.52, 0.17) * lamp * 1.4;
	vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); float keep = 1.0 - hz.a;
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); ALBEDO = vec3(0.030, 0.029, 0.029) * keep * tone; METALLIC = 0.0; ROUGHNESS = rough; SPECULAR = 0.6 * keep; EMISSION = e * keep + hz.rgb * hz.a;
}
