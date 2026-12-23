// The light behind Noah's jaw: a smooth hollow of dark bronze, and low in it, towards the front, one soft streak of light. It breathes very slowly.
// COLOR.g: how near the hot height, COLOR.b: 0 at the front edge of the slot, 1 at the back.
shader_type spatial;
render_mode cull_back;
uniform float level = 1.0;
uniform float heat = 0.0;
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
void fragment() {
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
	float a = COLOR.b, hot = COLOR.g, rim = smoothstep(0.0, 0.22, a) * smoothstep(1.0, 0.66, a);
	float streak = exp(-pow((a - 0.36) / 0.17, 2.0)) * hot * hot;
	vec3 c = vec3(0.78, 0.255, 0.026) * mix(0.050, 0.52, pow(hot, 0.75)) * mix(0.30, 1.0, rim) + vec3(1.0, 0.50, 0.105) * streak * 1.05 + vec3(1.0, 0.80, 0.42) * pow(streak, 3.0) * 1.35;
	NORMAL = normalize(mix(NORMAL, VIEW, 0.6)); ALBEDO = vec3(0.10, 0.040, 0.011); ROUGHNESS = 0.45; SPECULAR = 0.2; EMISSION = c * level * (1.0 + heat * 1.5) * (0.95 + 0.05 * sin(TIME * 0.9));
}
