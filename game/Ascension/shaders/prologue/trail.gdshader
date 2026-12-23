shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// The light that stands where a face should be: a long exposure of something moving.
uniform float clock = 0.0; uniform vec3 tint : source_color = vec3(0.80, 0.90, 1.0); uniform float energy = 3.0; uniform sampler2D noise : filter_linear_mipmap, repeat_enable; uniform float power = 1.0;
varying float sd;
void vertex() { sd = INSTANCE_CUSTOM.x; float k = UV.y; float t = clock * 0.6 + sd * 20.0; VERTEX += vec3(sin(k * 5.0 + t) * 0.05 + sin(k * 11.0 - t * 1.3) * 0.02, sin(k * 4.0 + t * 0.8) * 0.02, cos(k * 6.0 + t * 0.7) * 0.05) * k * 1.6; }
void fragment() { float x = UV.x * 2.0 - 1.0; float th = texture(noise, vec2(UV.x * 0.55 + sd * 3.0, UV.y * 0.10 - clock * 0.10)).a; float th2 = texture(noise, vec2(UV.x * 1.4 + sd, UV.y * 0.05 - clock * 0.16)).a; float line = pow(th, 3.0) * 1.6 + pow(th2, 6.0) * 2.0; float a = (1.0 - x * x) * smoothstep(0.0, 0.10, UV.y) * pow(1.0 - UV.y, 1.6); ALBEDO = tint * energy; ALPHA = clamp(a * line * power, 0.0, 1.0); }
