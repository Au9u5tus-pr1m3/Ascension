// The light behind Noah's jaw: deep amber, hottest low in the slot, moving slowly like something thick.
shader_type spatial;
render_mode cull_back;
uniform float level = 1.0;
uniform float heat = 0.0;
varying vec3 at;
float h3(vec3 p) { p = fract(p * vec3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return fract((p.x + p.y) * p.z); }
float n3(vec3 p) { vec3 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h3(i), h3(i + vec3(1, 0, 0)), f.x), mix(h3(i + vec3(0, 1, 0)), h3(i + vec3(1, 1, 0)), f.x), f.y), mix(mix(h3(i + vec3(0, 0, 1)), h3(i + vec3(1, 0, 1)), f.x), mix(h3(i + vec3(0, 1, 1)), h3(i + vec3(1, 1, 1)), f.x), f.y), f.z); }
void fragment() {
	float ring = clamp((UV.y - 0.206) / 0.048, 0.0, 1.0), low = COLOR.g; vec3 p = vec3(UV * vec2(260.0, 420.0), TIME * 0.12); float s = n3(p * vec3(0.8, 0.35, 1.0)) * 0.6 + n3(p * vec3(2.1, 0.8, 1.7)) * 0.4;
	float hot = pow(ring, 0.8) * mix(0.45, 1.25, low) * (0.65 + 0.7 * s); float facing = pow(max(dot(normalize(NORMAL), VIEW), 0.0), 0.7);
	vec3 c = mix(vec3(0.28, 0.055, 0.004), vec3(1.0, 0.36, 0.045), clamp(hot, 0.0, 1.0)); c = mix(c, vec3(1.0, 0.70, 0.26), smoothstep(0.85, 1.35, hot) * facing);
	ALBEDO = vec3(0.10, 0.04, 0.01); ROUGHNESS = 0.22; SPECULAR = 0.5; EMISSION = c * (0.35 + 1.9 * hot) * (0.55 + 0.45 * facing) * level * (1.0 + heat * 0.8) * (0.94 + 0.06 * sin(TIME * 0.9));
}
