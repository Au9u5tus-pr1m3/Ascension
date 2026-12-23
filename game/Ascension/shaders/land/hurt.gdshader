shader_type canvas_item;
// What harm does to his sight: the picture tears into rows, loses its colour at the edges and drops out in blocks. fresh is a new wound, sight how badly he sees.
uniform sampler2D screen : hint_screen_texture, filter_linear, repeat_disable;
uniform float sight = 0.0; uniform float fresh = 0.0; uniform float frost = 0.0; uniform float out_ = 0.0; uniform float clock = 0.0; uniform vec2 from = vec2(0.0);
float h(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float e(float a, float b, float x) { x = clamp((x - a) / (b - a), 0.0, 1.0); return x * x * (3.0 - 2.0 * x); }
void fragment() {
	vec2 uv = SCREEN_UV, c = uv - 0.5; float edge = length(c * vec2(1.25, 1.0)) * 1.42, asp = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x; float t = floor(clock * 14.0), bad = clamp(sight * (0.35 + 0.9 * e(0.15, 0.95, edge)) + out_ * 1.4, 0.0, 1.6), torn = step(1.0 - 0.32 * bad - 0.25 * fresh, h(vec2(floor(uv.y * 54.0), t)));
	float slip = torn * (h(vec2(floor(uv.y * 54.0), t + 3.0)) - 0.5) * (0.05 * bad + 0.03 * fresh); vec2 bl = vec2(floor(uv.x * 26.0 * asp), floor(uv.y * 26.0)); float lost = step(1.0 - 0.34 * max(bad - 0.35, 0.0), h(bl + floor(clock * 6.0) * 0.37)); vec2 q = vec2(uv.x + slip, uv.y); float sp = (0.0015 + 0.010 * bad + 0.012 * fresh) * edge;
	vec3 col = vec3(textureLod(screen, q + c * sp, 0.0).r, textureLod(screen, q, 0.0).g, textureLod(screen, q - c * sp, 0.0).b); float g = dot(col, vec3(0.3, 0.55, 0.15)); col = mix(col, vec3(g) * vec3(1.05, 0.96, 0.86), clamp(bad * 0.75, 0.0, 0.85)); vec3 dull = textureLod(screen, (bl + 0.5) / vec2(26.0 * asp, 26.0), 3.0).rgb; col = mix(col, vec3(dot(dull, vec3(0.33))) * vec3(0.9, 0.6, 0.36) * 0.7, lost * clamp(bad, 0.0, 1.0));
	col *= 1.0 - 0.55 * bad * e(0.35, 1.05, edge); float seam = pow(max(1.0 - abs(sin(uv.y * 23.0 + sin(uv.x * 11.0 + clock * 0.7) * 1.7)), 0.0), 26.0) * e(0.62, 1.12, edge); col += vec3(1.0, 0.42, 0.10) * (fresh * (0.65 * e(0.42, 1.1, edge) + 0.9 * seam) + bad * seam * (0.35 + 0.2 * sin(clock * 6.0)));
	if (frost > 0.01) { float n = 0.0, k = 1.0; vec2 p = uv * vec2(asp, 1.0) * 9.0; for (int i = 0; i < 4; i++) { vec2 g2 = fract(p) - 0.5; n += k * (1.0 - 2.0 * min(abs(g2.x + g2.y * 0.6), abs(g2.y - g2.x * 0.4))); p = mat2(vec2(1.7, 1.1), vec2(-1.1, 1.7)) * p + 3.1; k *= 0.55; } float ice = e(1.12 - 0.62 * frost, 1.35, edge + 0.22 * (n - 1.0)); col = mix(col, mix(col * 1.25 + 0.05, vec3(0.62, 0.70, 0.76), 0.55) , ice * 0.85); }
	col *= 1.0 - e(0.55, 1.0, out_); COLOR = vec4(col, 1.0);
}
