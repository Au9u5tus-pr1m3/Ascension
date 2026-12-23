// The light under his ears: a deep narrow cleft, dark amber at its walls, and down its middle one soft line of light. It breathes very slowly.
// COLOR.g: how near the hot height, COLOR.b: 0 at the front edge of the cleft, 1 at the back.
shader_type spatial;
render_mode cull_back;
uniform float level = 1.0;
uniform float heat = 0.0;
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
void fragment() {
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
	float a = COLOR.b, hot = COLOR.g, wall = smoothstep(0.0, 0.30, a) * smoothstep(1.0, 0.70, a), line = exp(-pow((a - 0.5) / 0.13, 2.0));
	vec3 c = vec3(0.30, 0.078, 0.007) * mix(0.10, 0.75, hot) * mix(0.18, 1.0, wall) + vec3(1.0, 0.43, 0.075) * line * hot * 1.05 + vec3(1.0, 0.74, 0.34) * line * line * line * line * hot * hot * 0.85;
	NORMAL = normalize(mix(NORMAL, VIEW, 0.6)); ALBEDO = vec3(0.10, 0.040, 0.011); ROUGHNESS = 0.45; SPECULAR = 0.2; EMISSION = c * level * (1.0 + heat * 1.5) * (0.95 + 0.05 * sin(TIME * 0.9));
}
