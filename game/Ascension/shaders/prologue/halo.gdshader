shader_type canvas_item;
render_mode unshaded;
uniform sampler2D pic : filter_linear, repeat_disable;
uniform vec2 px = vec2(0.005, 0.01);
void fragment() {
	vec3 s = vec3(0.0); float w = 0.0;
	for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++) {
		vec2 o = vec2(float(i), float(j)) * 1.7; float g = exp(-dot(o, o) / 16.0);
		vec3 c = min(texture(pic, UV + o * px).rgb, vec3(4.0)); float l = dot(c, vec3(0.3, 0.55, 0.15));
		s += c * smoothstep(0.35, 0.95, l) * g; w += g;
	}
	COLOR = vec4(s / w, 1.0);
}
