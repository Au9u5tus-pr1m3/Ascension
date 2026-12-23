shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled, shadows_disabled;
uniform vec3 low : source_color = vec3(1.0, 0.48, 0.18); uniform vec3 mid : source_color = vec3(0.75, 0.33, 0.22); uniform vec3 top : source_color = vec3(0.13, 0.11, 0.18); uniform vec3 sun_dir = vec3(0.0, 0.08, -1.0); uniform vec3 sun_color : source_color = vec3(1.0, 0.62, 0.28);
uniform float energy = 2.0; uniform float sun_size = 0.022; uniform float sun_energy = 14.0; uniform float glow = 1.0; uniform float clouds = 0.6; uniform float horizon = 0.0; uniform float clock = 0.0; uniform float band = 1.0;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
varying vec3 d;
void vertex() { d = (MODEL_MATRIX * vec4(VERTEX, 0.0)).xyz; }
void fragment() {
	vec3 v = normalize(d); float h = v.y - horizon; float a = atan(v.x, -v.z);
	vec3 c = mix(low, mid, smoothstep(0.0, 0.16 * band, h)); c = mix(c, top, smoothstep(0.06 * band, 0.62 * band, h));
	float n = texture(noise, vec2(a * 0.42 + clock * 0.0012, h * 2.3)).r, m = texture(noise, vec2(a * 1.1 - clock * 0.002, h * 7.0 + 0.3)).g;
	float cl = smoothstep(0.46, 0.80, n * 0.75 + m * 0.35) * smoothstep(0.0, 0.10, h) * clouds; float sd = max(dot(v, normalize(sun_dir)), 0.0);
	vec3 clc = mix(mid * 0.45, sun_color * 1.3, pow(sd, 5.0)); c = mix(c, clc, cl * 0.8);
	c += sun_color * glow * (0.55 * pow(sd, 6.0) + 1.2 * pow(sd, 60.0) + 2.0 * pow(sd, 500.0)); float ang = acos(clamp(dot(v, normalize(sun_dir)), -1.0, 1.0));
	c += sun_color * sun_energy * (1.0 - smoothstep(sun_size * 0.92, sun_size, ang)) * (1.0 - 0.6 * cl);
	c = mix(c, low * 0.9, 1.0 - smoothstep(-0.02, 0.012, h)); ALBEDO = c * energy;
}
