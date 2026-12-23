shader_type canvas_item;
// Eyelids seen from inside: two dark soft edges that meet a little below the middle.
uniform float shut = 0.0;
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float bow = 0.30 * p.x * p.x * (1.0 - shut * 0.7), soft = mix(0.42, 0.10, shut);
	float top = mix(-1.75, 0.16, shut) + bow, low = mix(1.75, 0.16, shut) - bow * 0.6;
	float a = max(smoothstep(top + soft, top - soft * 0.2, p.y), smoothstep(low - soft, low + soft * 0.2, p.y));
	COLOR = vec4(vec3(0.012, 0.004, 0.002) * (1.0 - shut), clamp(a + smoothstep(0.86, 1.0, shut), 0.0, 1.0));
}
