shader_type spatial;
render_mode blend_add, cull_disabled, depth_draw_never, unshaded, shadows_disabled, fog_disabled;
// Engine fire: a thin bright spear in a wider veil. The cone runs from 0 at the nozzle to 1 at its end in UV.y.
uniform float power = 1.0; uniform vec3 core = vec3(0.75, 0.86, 1.0); uniform vec3 veil = vec3(0.30, 0.46, 1.0); uniform sampler2D noise4 : filter_linear_mipmap, repeat_enable; global uniform float land_clock; varying float h;
void vertex() { h = UV.y; VERTEX.xz *= mix(1.0, 0.55 + 0.7 * power, h); VERTEX.y *= 0.35 + 0.75 * power; }
void fragment() { float v = pow(abs(dot(NORMAL, VIEW)), 1.6), n = texture(noise4, vec2(UV.x * 2.0, h * 0.8 - land_clock * 5.0)).r; float fall = pow(1.0 - h, 1.7), dia = 0.75 + 0.45 * pow(abs(sin(h * 21.0)), 3.0) * (1.0 - h); ALBEDO = (core * pow(v, 4.0) * 5.0 * dia + veil * v * 1.6 * (0.6 + 0.8 * n)) * fall * power * power; ALPHA = 1.0; }
