shader_type spatial;
render_mode unshaded, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
// A ball of water held by nothing much. It bends what is inside and behind it, and turns the room upside down at its rim.
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform vec3 tint : source_color = vec3(0.80, 0.93, 0.80);
uniform vec3 sky : source_color = vec3(1.0, 0.93, 0.80);
uniform float lit = 1.0;
varying vec3 c_view; varying float rad; varying vec3 wn;
void vertex() { vec3 n = VERTEX; float t = TIME; float w = sin(n.x * 5.0 + t * 1.7) * sin(n.y * 6.0 - t * 1.3) * sin(n.z * 5.5 + t * 1.1); VERTEX *= 1.0 + w * 0.012 + 0.006 * sin(t * 2.2 + n.y * 3.0); NORMAL = normalize(NORMAL + vec3(cos(n.x * 5.0 + t * 1.7), -cos(n.y * 6.0 - t * 1.3), cos(n.z * 5.5 + t * 1.1)) * 0.05); c_view = (MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz; rad = length(MODEL_MATRIX[0].xyz); wn = normalize(mat3(MODEL_MATRIX) * NORMAL); if (VIEWPORT_SIZE.x == VIEWPORT_SIZE.y && VIEWPORT_SIZE.x > 32.0) VERTEX = vec3(0.0); }
void fragment() {
	vec4 c = PROJECTION_MATRIX * vec4(c_view, 1.0); vec2 cs = c.xy / c.w * 0.5 + 0.5; vec2 d = SCREEN_UV - cs; float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); float r = sqrt(max(0.0, 1.0 - ndv * ndv));
	float bend = mix(0.74, -0.9, smoothstep(0.62, 1.0, r)); vec3 col; vec2 k = clamp(cs + d * bend, vec2(0.002), vec2(0.998)); col.r = textureLod(screen, cs + d * (bend - 0.010), r * 1.2).r; col.g = textureLod(screen, k, r * 1.2).g; col.b = textureLod(screen, cs + d * (bend + 0.012), r * 1.2).b;
	col *= mix(vec3(1.0), tint, 0.55); float f = 0.025 + 0.975 * pow(1.0 - ndv, 5.0);
	vec3 rw = reflect(-normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz), wn); float lampy = smoothstep(0.90, 0.985, rw.y) * 2.6 + smoothstep(0.2, 1.0, rw.y) * 0.16; float dance = texture(tex_masks, wn.xz * 0.9 + TIME * 0.03).r * texture(tex_masks, wn.zx * 1.3 - TIME * 0.021).r;
	col += sky * lit * (f * (0.10 + lampy) + smoothstep(0.20, 0.48, dance) * smoothstep(0.1, -0.75, wn.y) * 0.34 * (1.0 - r * 0.6)) + vec3(0.55, 0.85, 0.35) * 0.018 * lit;
	ALBEDO = col;
}
