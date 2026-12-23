shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Black water a hand deep. Rings run out where drops land.
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform float fill = 0.0;
varying vec3 lp;
void vertex() { lp = VERTEX; }
void fragment() {
	if (fill < 0.02) discard; vec2 g = vec2(0.0); float t = TIME;
	for (int i = 0; i < 4; i++) { float k = float(i); float per = 2.3 + k * 0.9; float n = floor(t / per + k * 0.37); float age = fract(t / per + k * 0.37) * per; vec2 c = (vec2(fract(sin(n * 12.98 + k * 7.0) * 437.5), fract(sin(n * 78.2 + k * 3.0) * 137.7)) - 0.5) * 0.24; vec2 d = lp.xz - c; float r = length(d); float x = r - age * 0.075; g += normalize(d + 1e-5) * cos(x * 420.0) * exp(-x * x * 9000.0) * exp(-age * 1.5) * 0.55; }
	vec2 m = vec2(texture(tex_masks, lp.xz * 1.3 + t * 0.006).r, texture(tex_masks, lp.zx * 1.1 - t * 0.005).r) - 0.5; g += m * 0.03;
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3(g.x, 1.0, g.y)), 0.0)).xyz); ALBEDO = vec3(0.004, 0.006, 0.003); METALLIC = 0.0; ROUGHNESS = 0.03; SPECULAR = 0.9; ALPHA = 1.0;
}
