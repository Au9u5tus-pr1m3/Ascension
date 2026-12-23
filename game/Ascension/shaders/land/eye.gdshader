shader_type canvas_item;
// The picture a machine sends: a round lens, a little too sharp, with lines in it. It tears when the signal goes.
uniform sampler2D screen : hint_screen_texture, filter_linear, repeat_disable; uniform float loss = 0.0; uniform float clock = 0.0; uniform float bend = 0.10; uniform vec3 tint = vec3(1.0, 0.965, 0.90); uniform float open_ = 1.0; uniform float grain = 0.035;
float ease_(float x) { x = clamp((x - 0.55) / 0.45, 0.0, 1.0); return x * x * (3.0 - 2.0 * x); }
float h(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
void fragment() {
	vec2 u = SCREEN_UV * 2.0 - 1.0; float asp = SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x; float r2 = dot(u, u); vec2 k = u * (1.0 - bend + bend * r2 * 0.62) * 0.985;
	float row = floor(SCREEN_UV.y * 90.0), t = floor(clock * 14.0), tear = step(1.0 - loss * 0.55, h(vec2(row, t))) * (h(vec2(row, t + 3.0)) - 0.5) * 0.35 * loss; k.x += tear; float roll = loss > 0.6 ? fract(clock * 0.7) * (loss - 0.6) * 1.6 : 0.0; k.y = mod(k.y + 1.0 + roll, 2.0) - 1.0;
	vec2 c = k * 0.5 + 0.5, e = k * (0.0014 + 0.004 * r2 + 0.012 * loss); vec3 col = vec3(texture(screen, c + e).r, texture(screen, c).g, texture(screen, c - e).b); float l = dot(col, vec3(0.3, 0.55, 0.15));
	col = mix(vec3(l), col, 0.88) * tint; col *= 0.94 + 0.06 * sin(SCREEN_UV.y / SCREEN_PIXEL_SIZE.y * 2.0943); float n = h(SCREEN_UV * 913.0 + fract(clock) * 7.0); col += (n - 0.5) * (grain + 0.5 * loss * loss); col = mix(col, vec3(n * 0.5) * tint, ease_(loss));
	vec2 q = abs(u); float corner = length(max(q - vec2(1.0 - 0.16 / asp, 0.84), 0.0) / vec2(0.16 / asp, 0.16)); float edge = 1.0 - smoothstep(0.86, 1.0, corner); float vig = 1.0 - 0.42 * pow(r2 * 0.5, 1.6); float iris = smoothstep(open_ * 1.5, open_ * 1.5 - 0.05, length(u * vec2(asp, 1.0)) * 0.72);
	COLOR = vec4(col * vig * edge * mix(1.0, iris, step(open_, 0.999)), 1.0);
}
