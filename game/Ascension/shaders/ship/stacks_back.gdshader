shader_type spatial;
render_mode unshaded, shadows_disabled, cull_back;
// The end of the hollows is no wall but more of the same: three more rows of towers, each further into the haze, worked out for every pixel so they slide past each other as he walks.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
uniform vec3 facing = vec3(0.0);                                  // for a pocket seen through one window: the way it is looked into, and where its first row stands
uniform float reach = 0.0;
varying vec3 wp;
varying vec3 wn;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = mat3(MODEL_MATRIX) * NORMAL; }

// a row of towers standing on the plane where dot(p, n) = d. Returns colour and cover
vec4 row(vec3 eye, vec3 dir, vec3 n, float d, float s) {
	vec3 hit = eye + dir * min(400.0, (dot(eye, n) - d) / max(0.03, dot(dir, -n))); float x = (abs(n.x) > 0.5 ? hit.z : hit.x) + s * 31.7, y = hit.y;
	float pitch = 15.5, i = floor(x / pitch); float r = 4.6 + 2.6 * hz1(i + s * 3.0), c = (i + 0.5 + 0.34 * (hz1(i * 1.7 + s) - 0.5)) * pitch; float u = (x - c) / r;
	float yy = y + hz1(i * 2.3 + s) * 16.0, seg = floor(yy / 8.0), fy = fract(yy / 8.0); float drum = step(0.42, hz1(seg * 1.9 + i * 7.0 + s)) * smoothstep(0.24, 0.30, fy) * smoothstep(0.74, 0.70, fy);
	float ring = smoothstep(0.012, 0.0, abs(fract(yy / 2.7) - 0.5) - 0.01); float w = 1.0 + 0.24 * drum; float a = abs(u); if (a > w) return vec4(0.0);
	float ang = asin(clamp(u / w, -1.0, 1.0)); float px = max(fwidth(hit.y), 0.001);
	// fluting, then windows
	float fl = 0.70 + 0.30 * sin(ang * 34.0 + 3.0 * sin(ang * 11.0)) * smoothstep(0.30, 0.05, px); vec3 col = vec3(0.0070, 0.0078, 0.0084) * fl * (1.0 + drum * 0.5) + vec3(0.004, 0.006, 0.008) * a * a;
	vec2 g = vec2(ang * r * w / 0.34, yy / 0.21); vec2 id = floor(g), f = fract(g); float slot = floor(ang * r / 1.05), patch = floor(yy / 1.45 + hz1(slot + i * 3.0) * 7.0); float band = drum * (step(abs(fy - 0.40), 0.04) + step(abs(fy - 0.62), 0.028)) + (1.0 - drum) * max(step(0.80, hz2(vec2(slot + i * 17.0 + s * 5.0, patch))), step(0.88, hz1(slot * 1.7 + i * 5.0 + s)) * step(abs(fract(ang * r / 1.05) - 0.5), 0.16));
	float on = step(0.52, hzn(id.x * 0.23 + id.y * 5.1 + s * 9.0 + i * 3.0)) * step(0.25, hz2(id + i * 7.0)); float cell = mix(step(0.14, f.x) * step(f.x, 0.86) * step(0.18, f.y) * step(f.y, 0.82), 0.46, smoothstep(0.10, 0.30, px));
	col += vec3(1.30, 0.36, 0.02) * band * on * cell * (0.5 + 0.8 * hz2(id * 1.3 + 4.0)) * smoothstep(1.0, 0.8, a / w);
	vec4 hz = haze_to(hit, eye); return vec4(col * pow(1.0 - hz.a, 0.8) + hz.rgb * hz.a, 1.0);
}
void fragment() {
	vec3 eye = CAMERA_POSITION_WORLD, dir = normalize(wp - eye), n = normalize(wn); vec3 c = haze_colour(eye.y * 0.35 + (eye.y + dir.y * 90.0) * 0.65) * 1.42;
	bool pocket = dot(facing, facing) > 0.5; float d = dot(wp, n); if (pocket) { n = -facing; d = -reach; }
	if (pocket || abs(n.y) < 0.5) { vec4 a = row(eye, dir, n, d - 34.0, 3.0); if (a.a > 0.0) c = a.rgb; a = row(eye, dir, n, d - 17.0, 2.0); if (a.a > 0.0) c = a.rgb; a = row(eye, dir, n, d - 4.5, 1.0); if (a.a > 0.0) c = a.rgb; }
	ALBEDO = c;
}
