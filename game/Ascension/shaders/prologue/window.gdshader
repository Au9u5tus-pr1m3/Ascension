shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// One pane of a building. INSTANCE_CUSTOM.x = random, y = how likely the light is on.
uniform vec3 warm : source_color = vec3(1.0, 0.62, 0.30); uniform vec3 cool : source_color = vec3(0.62, 0.78, 1.0); uniform float energy = 1.6; uniform float rough = 0.10;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
varying flat vec2 k;
void vertex() { k = INSTANCE_CUSTOM.xy; }
void fragment() {
	float r = fract(k.x * 17.3), on = step(1.0 - k.y, k.x); vec2 u = UV; float blind = step(fract(k.x * 7.7) * 0.9, 1.0 - u.y) ; float cur = smoothstep(0.32, 0.18, min(u.x, 1.0 - u.x)) * step(0.5, fract(k.x * 3.3)); vec3 l = mix(warm, cool, step(0.72, r)); float inner = 0.35 + 0.65 * smoothstep(1.0, 0.2, u.y) ; inner *= 0.7 + 0.5 * texture(noise, u * 0.4 + r * 5.0).r; inner *= mix(1.0, 0.35, cur) * mix(0.25, 1.0, blind);
	ALBEDO = vec3(0.012, 0.014, 0.018); ROUGHNESS = rough + 0.1 * texture(noise, u * 0.7 + r).b; SPECULAR = 0.8; EMISSION = l * inner * on * energy * (0.35 + 0.9 * r);
}
