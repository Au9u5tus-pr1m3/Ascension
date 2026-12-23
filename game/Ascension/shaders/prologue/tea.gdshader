shader_type spatial;
render_mode unshaded, cull_back, shadows_disabled;
// Tea with the window behind it: long paths go deep red, thin edges stay amber.
uniform vec3 light : source_color = vec3(1.0, 0.66, 0.34); uniform float energy = 0.95; uniform sampler2D noise : filter_linear_mipmap, repeat_enable; uniform float clock = 0.0;
varying float h;
void vertex() { h = VERTEX.y; }
void fragment() {
	vec3 nw = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz; float nv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); float path = 0.12 + 0.88 * nv; vec3 c = exp(-vec3(0.50, 1.40, 3.4) * path * 1.15);
	float side = NORMAL.x; float hot = exp(-pow((side + 0.45) * 3.0, 2.0)) * 0.9 + exp(-pow((side - 0.62) * 5.0, 2.0)) * 0.5; float low = smoothstep(0.010, 0.055, h); float caus = pow(texture(noise, vec2(nw.x * 0.35 + clock * 0.01, h * 9.0)).g, 3.0);
	c *= light * energy * (0.35 + 0.85 * low) * (0.55 + 0.75 * hot + 0.5 * caus); if (nw.y > 0.6) c = light * vec3(1.0, 0.50, 0.20) * energy * 0.55;
	ALBEDO = c;
}
