shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled, world_vertex_coords;
// Points of the archive tree: where the record holds a leaf but no shape for it. UV is the corner, UV2.x how far up, COLOR as for the lines.
uniform vec3 tint : source_color = vec3(0.25, 0.95, 0.62);
uniform float energy = 1.0;
uniform float size = 0.013;
uniform float min_px = 1.25;
uniform float level = 1.0;
uniform float ripple = 0.0;           // how far the news of something living has travelled, in metres
uniform vec3 life_at = vec3(0.0);
uniform float life = 0.0;
uniform float calm = 0.0;
uniform float show = 1.0;
uniform sampler2D tex_masks : hint_default_white, filter_linear_mipmap, repeat_enable;
varying float lit;
varying vec2 uv;
float hash(float x) { return fract(sin(x * 91.17) * 43758.5453); }
void vertex() {
	vec3 p = VERTEX; float id = COLOR.r + COLOR.b * 0.0039; float t = TIME; p += vec3(sin(t * 0.35 + p.y * 0.5 + p.z * 0.3), 0.0, cos(t * 0.29 + p.y * 0.4 + p.x * 0.3)) * 0.035; p += vec3(sin(t * 1.3 + id * 900.0), sin(t * 1.1 + id * 500.0), cos(t * 1.2 + id * 700.0)) * 0.008;
	float a = textureLod(tex_masks, p.xy * 0.060 + vec2(t * 0.0035, p.z * 0.03), 1.0).r; float b = textureLod(tex_masks, p.zy * 0.085 + vec2(-t * 0.005, p.x * 0.04), 1.0).r;
	lit = mix(0.12, 1.0, smoothstep(0.22, 0.46, a * 0.6 + b * 0.5)); float tw = hash(floor(t * 3.0 + id * 200.0) + id * 77.0); lit *= mix(1.0, 0.25, step(tw, 0.14 * (1.0 - calm))) * (0.7 + 0.3 * sin(t * 1.7 + id * 400.0));
	float scan = fract(t * 0.055) * 22.0 - 8.0; float d = p.y - scan; lit *= 1.0 + 3.0 * exp(-d * d * 5.0); lit *= COLOR.g * smoothstep(show * 1.08, show * 1.08 - 0.08, UV2.x);
	lit *= mix(1.0, smoothstep(0.9, 2.0, length(p - life_at)), life);
	float rp = length(p - life_at) - ripple; lit *= 1.0 + 3.2 * exp(-rp * rp * 1.4) * step(0.01, ripple) * smoothstep(24.0, 12.0, ripple);
	vec3 v = CAMERA_POSITION_WORLD - p; float dist = length(v); float px = dist * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y); float w = max(size, px * min_px); lit *= clamp(size * size / (w * w) * 1.6, 0.12, 1.0) * level * mix(0.15, 1.0, smoothstep(0.6, 6.0, dist));
	vec3 r = INV_VIEW_MATRIX[0].xyz, u = INV_VIEW_MATRIX[1].xyz; VERTEX = p + (r * UV.x + u * UV.y) * w; uv = UV;
}
void fragment() { float r = length(uv); ALBEDO = tint * energy * lit * smoothstep(1.0, 0.0, r) * (0.6 + 1.6 * smoothstep(0.4, 0.0, r)); ALPHA = 1.0; }
