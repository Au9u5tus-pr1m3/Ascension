shader_type spatial;
render_mode unshaded, fog_disabled, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
// Motes drifting past the hull, wrapped in a block of space that goes along with the camera.
uniform float travel = 0.0;
uniform float speed = 2.0;
uniform float gain = 1.0;
uniform vec3 to_star = vec3(0.0, 1.0, 0.0);
uniform vec3 tint = vec3(0.8, 0.9, 1.0);
const vec3 SIZE = vec3(96.0, 64.0, 130.0);
varying float bright;
float sq1(float x) { return x * x; }
void vertex() {
	vec3 cam = CAMERA_POSITION_WORLD; vec4 r = INSTANCE_CUSTOM;
	vec3 p = r.xyz * SIZE + vec3(0.0, 0.0, travel); p += vec3(sin(TIME * 0.05 + r.w * 40.0), cos(TIME * 0.043 + r.w * 71.0), 0.0) * 1.2;
	p = mod(p - cam + SIZE * 0.5, SIZE) - SIZE * 0.5 + cam;
	// keep clear of the ship itself
	bool hull = abs(p.x) < 39.0 && p.y > -13.0 && p.y < 15.0 && p.z > -13.0 && p.z < 150.0;
	bool glass = abs(p.x) < 9.0 && p.y > -5.0 && p.y < 9.0 && p.z > -40.0 && p.z < 0.0;
	vec3 to = p - cam; float dist = length(to); vec3 v = to / max(dist, 0.001);
	float px = 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y) * dist;       // one pixel at this distance
	float size = mix(0.008, 0.030, r.w * r.w * r.w), shown = max(size, px * 0.62), streak = speed / 60.0 * 0.75;
	vec3 along = vec3(0.0, 0.0, 1.0); vec3 side = normalize(cross(v, along) + vec3(1e-4, 0.0, 0.0)), up = normalize(cross(side, v));
	float len = shown + streak * abs(dot(up, along)) * 0.5;
	vec3 w = p + side * VERTEX.x * shown * 3.0 + up * VERTEX.y * (len * 3.0);
	float mu = dot(v, to_star), phase = 0.30 + 1.6 * pow(max(mu, 0.0), 6.0);
	bright = (hull || glass) ? 0.0 : gain * phase * (0.25 + 0.95 * r.w) * min(1.0, (size * size) / (shown * shown) * 8.0) * sqrt(shown / len) * smoothstep(0.6, 3.0, dist) * sq1(1.0 - smoothstep(9.0, 34.0, dist));      // only what is near: further out it would pass for stars
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(w, 1.0)); if (bright <= 0.0) POSITION = vec4(2.0, 2.0, 2.0, 1.0);
}
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float d = exp(-dot(q, q) * 4.5);
	ALBEDO = tint * bright * d * 2.2;
}
