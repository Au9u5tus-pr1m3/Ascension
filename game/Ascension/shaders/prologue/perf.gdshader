shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
varying vec3 q;
void vertex() { q = VERTEX; }
void fragment() {
	vec2 u = UV; vec2 s = vec2(u.x, u.y * 1.0) * vec2(1.6, 1.6); s.x += 0.5 * mod(floor(s.y), 2.0); vec2 f = fract(s) - 0.5; float w = fwidth(s.x) + fwidth(s.y); float hole = 1.0 - smoothstep(0.34 - w, 0.34 + w, length(f)); hole = mix(hole, 0.36, smoothstep(0.5, 1.6, w)); float d = texture(noise, q.xy * 1.3).r;
	ALBEDO = mix(vec3(0.028, 0.029, 0.031) * (0.7 + 0.7 * d), vec3(0.001), hole); METALLIC = mix(0.6, 0.0, hole); ROUGHNESS = mix(0.34 + 0.2 * d, 0.9, hole); vec2 g = f * hole * (1.0 - smoothstep(0.4, 1.2, w)) * 1.2; NORMAL = normalize(NORMAL + vec3(g.x, -g.y, 0.0)); SPECULAR = 0.5 * (1.0 - hole);
}
