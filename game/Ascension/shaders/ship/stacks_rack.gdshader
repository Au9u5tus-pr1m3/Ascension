shader_type spatial;
render_mode unshaded, shadows_disabled, cull_back;
// Shelves of lit volumes behind glass: the ship's memory. UV.x in metres, UV.y in shelves. The depth is real to the eye: the ray is followed into the case.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
uniform float shelf = 0.375;                                       // height of a shelf in metres
uniform float deep = 0.17;                                         // from the glass to the backs of the volumes
uniform float energy = 1.0;
instance uniform float seed : instance_index(3) = 0.0;
varying vec3 wp;
varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = mat3(MODEL_MATRIX) * NORMAL; }

// one volume: x inside it from 0 to 1, its height, its glow
void volume(float x, float row, float s, out float fx, out float tall, out float glow, out float id) {
	float u = x * 24.0; float i = floor(u); float cut = 0.25 + 0.5 * hz1(i * 1.7 + row * 9.1 + s); fx = fract(u); if (fx < cut) { id = i * 2.0; fx /= cut; } else { id = i * 2.0 + 1.0; fx = (fx - cut) / (1.0 - cut); }
	float r = hz2(vec2(id, row) + s * 7.0); tall = 0.58 + 0.28 * r; float group = hzn(id * 0.085 + row * 3.7 + s * 5.0); float awake = smoothstep(0.34, 0.44, group);
	float read = pow(max(0.0, sin(x * 2.1 + row * 1.7 - TIME * 0.42 + s * 3.0)), 20.0); glow = awake * (0.20 + 0.75 * r * r) * (0.92 + 0.08 * sin(TIME * (1.0 + r * 3.0) + r * 30.0)) + read * awake * 0.8;
	if (hz1(id * 3.3 + row * 5.9 + s) < 0.10) { tall = 0.0; }
}
void fragment() {
	vec3 n = normalize(wn), w = normalize(CAMERA_POSITION_WORLD - wp); vec3 tx = normalize(cross(vec3(0.0, 1.0, 0.0), n)); vec3 dir = -vec3(dot(w, tx), w.y, dot(w, n)); dir.z = min(dir.z, -0.08);
	vec2 m = vec2(UV.x, UV.y * shelf); vec3 c = vec3(0.0); float s = seed;
	float row = floor(UV.y); float y0 = row * shelf;
	// where the ray meets the front of the volumes, 5 cm in; the shelf board or the board above may come first
	float front = 0.05; vec2 a = m + dir.xy / -dir.z * front; float fy = (a.y - y0) / shelf; float fx, tall, glow, id; vec3 warm = vec3(0.92, 0.250, 0.020);
	vec3 col;
	if (fy < 0.055 || fy > 0.975) { // the edge of a board
		col = vec3(0.030, 0.021, 0.013) * (0.6 + 1.6 * exp(-abs(fy - 0.5) * 2.0));
	} else {
		volume(a.x, row, s, fx, tall, glow, id); float top = 0.055 + tall * 0.92;
		if (fy < top && tall > 0.0) {
			float edge = smoothstep(0.0, 0.16, fx) * smoothstep(1.0, 0.84, fx); float h = (fy - 0.055) / (top - 0.055);
			float line = 1.0 - 0.45 * (step(abs(h - 0.16), 0.018) + step(abs(h - 0.80), 0.012)); // bands on the spine
			col = warm * glow * (0.35 + 0.65 * edge) * line * (0.65 + 0.5 * h) + vec3(0.020, 0.012, 0.006) * edge * (0.5 + h);
		} else {                           // over the volumes: the back of the case, lit from below by them
			vec2 b = m + dir.xy / -dir.z * deep; float by = clamp((b.y - y0) / shelf, 0.0, 1.0); volume(b.x, row, s, fx, tall, glow, id); col = warm * (0.020 + 0.085 * glow) * (1.0 - by * 0.6);
		}
		// a thin lamp under each board
		col += vec3(1.0, 0.36, 0.06) * 0.16 * smoothstep(0.80, 0.975, fy) * (0.4 + hzn(a.x * 1.7 + row * 2.3 + s));
	}
	vec2 fw = fwidth(UV); float far = smoothstep(0.10, 0.45, max(fw.x * 6.0, fw.y)); float g2 = smoothstep(0.34, 0.44, hzn(floor(UV.x * 24.0) * 0.17 + row * 3.7 + s * 5.0)); col = mix(col, warm * (0.04 + 0.26 * g2), far);
	// the glass in front
	float fr = 0.04 + 0.9 * pow(1.0 - clamp(dot(n, w), 0.0, 1.0), 5.0);
	col = col * energy * (1.0 - fr) + stacks_mirror(reflect(-w, n), 0.05) * fr * 1.3;
	vec4 hz = haze_to(wp, CAMERA_POSITION_WORLD); ALBEDO = col * pow(1.0 - hz.a, 0.85) + hz.rgb * hz.a;
}
