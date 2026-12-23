shader_type spatial;
render_mode blend_premul_alpha, unshaded, cull_front, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
// The breath of the ice moon: water that freezes as it leaves, thrown higher than any tower and falling back in curtains. One look-through from side to side of a tall box.
#include "air.gdshaderinc"
uniform sampler3D cloud3 : filter_linear_mipmap, repeat_enable; uniform sampler2D depth_ : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 foot = vec3(0.0); uniform float high = 240.0; uniform float power = 1.0; uniform float dense = 1.0; uniform int steps = 22; uniform float dusk = -1000.0;   // up to this height above its foot it stands in shadow
varying vec3 pos;
void vertex() { pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
float wide(float y) { return 0.9 + 0.055 * y + 0.00055 * y * y; }
float mass(vec3 q, out float fall) {
	float y = q.y / high; fall = 0.0; if (y < 0.0 || y > 1.0) return 0.0; float r = length(q.xz), w = wide(q.y); float top = mix(0.62, 1.0, power);
	// up through the middle. The pictures are only read where there can be something
	float jet = 0.0; if (r < 1.75 * w && y < top) {
		vec3 s = vec3(q.xz / w * 0.21, q.y * 0.0075 - land_clock * 0.16 / (0.35 + y)); vec4 n = textureLod(cloud3, s.xzy, 0.0), n2 = textureLod(cloud3, vec3(q.xz / w * 0.55, q.y * 0.021 - land_clock * 0.33).xzy, 0.0); float grain = ease(0.22, 0.78, n.r * 0.55 + n2.g * 0.50);
		jet = max(exp(-2.2 * r * r / (w * w)) - 0.0012, 0.0) * grain * pow(1.0 - y / top, 1.2) * 34.0 / (w * w + 6.0) * power;
	}
	// and back down round the outside, thin and wide
	float ro = w * 1.7 + 5.0, sh = (r - ro) / (0.55 * ro); if (abs(sh) < 1.75 && y < top) { vec4 m = textureLod(cloud3, vec3(q.xz / 46.0, q.y * 0.011 + land_clock * 0.045).xzy, 0.0); fall = max(exp(-sh * sh * 1.6) - 0.0074, 0.0) * ease(0.35, 0.8, m.r * 0.6 + m.b * 0.45) * ease(1.0, 0.55, y / top) * (0.10 + 0.25 * power) * 0.24 / (0.4 + ro * 0.045); }
	return (jet + fall) * ease(1.0, 0.80, y);
}
void fragment() {
	vec3 eye = CAMERA_POSITION_WORLD, d = normalize(pos - eye), e = eye - foot; vec4 u = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_, SCREEN_UV, 0.0).r, 1.0); float back = length(u.xyz / u.w); float R = wide(high) * 1.9 + 8.0;
	// the stretch of the ray inside an upright drum
	float a = dot(d.xz, d.xz), b = dot(e.xz, d.xz), k = dot(e.xz, e.xz) - R * R, q = b * b - a * k; if (q <= 0.0) discard; q = sqrt(q); float t0 = max((-b - q) / a, 0.0), t1 = min((-b + q) / a, back); if (abs(d.y) > 1e-4) { float y0 = -e.y / d.y, y1 = (high - e.y) / d.y; t0 = max(t0, min(y0, y1)); t1 = min(t1, max(y0, y1)); } if (t1 <= t0) discard;
	float j = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715)) + 0.61803 * mod(floor(land_clock * 60.0), 32.0))), dt = (t1 - t0) / float(steps), T = 1.0; vec3 S = vec3(0.0); float mu = dot(d, land_star.xyz), g = 0.62, ph = 0.42 + 1.9 * (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * mu, 1.5) * 0.25; vec3 star = land_star_col.rgb * land_star.w * ph, amb = sky_at(vec3(0.0, 1.0, 0.0)) * 1.2;
	// most of it is in a thin middle: take finer steps where the ray passes nearest to it
	float tm = clamp(-b / a, t0, t1);
	for (int i = 0; i < steps; i++) {
		float x = (float(i) + j) / float(steps) * 2.0 - 1.0, x2 = sign(x) * x * x * 0.75 + x * 0.25, t = x < 0.0 ? mix(tm, t0, -x2) : mix(tm, t1, x2), wt = (x < 0.0 ? tm - t0 : t1 - tm) * (1.5 * abs(x) + 0.25) * 2.0 / float(steps); vec3 p = e + d * t; float fall, m = mass(p, fall) * dense; if (m <= 0.0) continue; float o = 1.0 - exp(-m * wt * 0.42);
		float low = ease(0.0, 26.0, p.y); S += T * o * (star * mix(0.62, 1.0, low) * ease(dusk - 6.0, dusk + 20.0, p.y) + amb) * mix(vec3(0.86, 0.94, 1.0), vec3(1.0), low); T *= 1.0 - o; if (T < 0.02) break;
	}
	ALBEDO = S; ALPHA = 1.0 - T;
}
