shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, world_vertex_coords;
// The archive tree: thin lines of cold light. NORMAL holds the way a line runs, UV.x which side of it, UV.y how far from root to tip.
// COLOR: r = which strand, g = how much of it survives, b = thickness, a = 0 line, 0.5 leaf, 1 falling leaf.
uniform vec3 tint : source_color = vec3(0.25, 0.95, 0.62);
uniform float energy = 1.0;
uniform float width = 0.0036;
uniform float min_px = 1.05;
uniform float level = 1.0;
uniform float ripple = 0.0;           // how far the news of something living has travelled, in metres
uniform float calm = 0.0;             // 0 failing, 1 steady
uniform float show = 1.0;             // drawn from the root up
uniform vec3 life_at = vec3(0.0);
uniform float life = 0.0;
uniform sampler2D tex_masks : hint_default_white, filter_linear_mipmap, repeat_enable;
varying float lit;
varying float edge;
varying float soft;
float hash(float x) { return fract(sin(x * 91.17) * 43758.5453); }
void vertex() {
	vec3 p = VERTEX; float id = COLOR.r; float kind = COLOR.a; float t = TIME;
	float fall = step(0.9, kind);
	if (fall > 0.5) { float k = fract(t * (0.022 + 0.02 * hash(id * 7.0)) + id * 13.0); float drop = k * (3.0 + 5.0 * hash(id * 3.0)); vec3 sw = vec3(sin(t * 0.9 + id * 40.0), 0.0, cos(t * 0.7 + id * 31.0)) * 0.35 * k; p += sw - vec3(0.0, drop, 0.0); lit = smoothstep(0.0, 0.08, k) * (1.0 - smoothstep(0.75, 1.0, k)) * 1.3; } else lit = 1.0;
	// a breath through the crown, more at the tips
	float tipw = UV.y * UV.y; p += vec3(sin(t * 0.35 + p.y * 0.5 + p.z * 0.3), 0.0, cos(t * 0.29 + p.y * 0.4 + p.x * 0.3)) * 0.035 * tipw * (1.0 - fall);
	// whole patches of the record are damaged and come and go
	float a = textureLod(tex_masks, p.xy * 0.060 + vec2(t * 0.0035, p.z * 0.03), 1.0).r; float b = textureLod(tex_masks, p.zy * 0.085 + vec2(-t * 0.005, p.x * 0.04), 1.0).r;
	float near = exp(-dot(p - life_at, p - life_at) / 9.0) * life; float hold = clamp(calm + near, 0.0, 1.0);
	float whole = smoothstep(0.30 - 0.12 * hold, 0.50 - 0.12 * hold, a * 0.6 + b * 0.5); lit *= mix(0.05, 1.0, whole);
	// each strand drops out for a moment, now and then
	float beat = hash(floor(t * 9.0 + id * 17.0) + id * 311.0); lit *= mix(1.0, 0.12, step(beat, 0.045 * (1.0 - hold))); lit *= 0.82 + 0.18 * sin(t * 2.1 + id * 60.0);
	// a reading head climbs it, again and again, and the lines jump sideways where it passes
	float scan = fract(t * 0.055) * 22.0 - 8.0; float d = p.y - scan; float band = exp(-d * d * 5.0); lit *= 1.0 + 2.2 * band; float tear = step(0.62, hash(floor(p.y * 3.0) + floor(t * 7.0))) * band * (1.0 - hold); p.x += tear * 0.09; p.z -= tear * 0.05;
	float glitch = step(0.988, hash(floor(t * 5.0))) * step(0.5, hash(floor(p.y * 1.7) + floor(t * 5.0) * 3.0)) * (1.0 - hold); p.x += glitch * 0.14; lit *= 1.0 + glitch * 0.8;
	lit *= COLOR.g * smoothstep(show * 1.08, show * 1.08 - 0.08, UV.y); lit *= 1.0 + near * 0.5;
	lit *= mix(1.0, smoothstep(1.05, 2.1, length(p - life_at)), life);     // the picture of a tree makes room for the living thing
	float rp = length(p - life_at) - ripple; lit *= 1.0 + 3.2 * exp(-rp * rp * 1.4) * step(0.01, ripple) * smoothstep(24.0, 12.0, ripple);
	vec3 v = CAMERA_POSITION_WORLD - p; float dist = length(v); vec3 s = cross(NORMAL, v); s /= max(length(s), 1e-5);
	float px = dist * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y); float want = width * COLOR.b; float w = max(want, px * min_px);
	lit *= level * clamp(want / w, 0.10, 1.0) * mix(0.10, 1.0, smoothstep(0.6, 7.5, dist)); soft = clamp(w / (px * 3.0), 0.0, 1.0);
	VERTEX = p + s * UV.x * w; edge = UV.x;
}
void fragment() {
	float e = abs(edge); float core = mix(1.0 - e * e * 0.6, exp(-e * e * 5.0), soft);
	ALBEDO = tint * energy * lit * core * (1.0 + 0.6 * smoothstep(0.35, 0.0, e) * soft);
	ALPHA = 1.0;
}
