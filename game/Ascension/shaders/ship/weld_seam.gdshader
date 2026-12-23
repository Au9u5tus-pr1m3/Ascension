shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley, specular_schlick_ggx;
// A bead of weld laid along x. Bright where the arc is, cooling behind it, then a dark rippled seam.
uniform float head = 0.0;      // 0 to 1 along the seam
uniform float cool = 0.0;      // seconds since the arc went out
uniform float fade = 1.0;
uniform float len = 0.12;
uniform float seed = 0.0;
float h1(float n) { return fract(sin(n * 91.17 + seed) * 43758.5); }
void fragment() {
	vec2 p = vec2(UV.x, UV.y * 2.0 - 1.0);
	float wob = 0.10 * sin(p.x * 23.0 + seed) + 0.05 * sin(p.x * 61.0 + seed * 2.0);
	float w = 0.42 + 0.06 * sin(p.x * 90.0 + seed);
	float y = (p.y - wob) / w;
	float body = 1.0 - smoothstep(0.75, 1.0, abs(y));
	float laid = smoothstep(head + 0.01, head - 0.01, p.x) * smoothstep(0.0, 0.03, p.x);
	float scorch = exp(-y * y * 0.55) * laid * 0.75;
	float ph = (p.x * len * 520.0) + y * y * 1.6;     // the stack-of-coins ripple
	float rip = sin(ph * 2.0);
	vec3 n = normalize(vec3(cos(ph * 2.0) * 0.45, clamp(y, -1.0, 1.0) * 0.9, 1.0));
	NORMAL = normalize(TANGENT * n.x + BINORMAL * n.y + NORMAL * n.z);
	float age = cool + max(head - p.x, 0.0) * len / 0.012;       // the arc moves about 12 mm a second
	float heat = exp(-age * 0.55) * 1.15;
	vec3 hot = vec3(1.0, smoothstep(0.12, 0.8, heat) * 0.86, smoothstep(0.5, 1.1, heat) * 0.72) * heat * heat * 16.0;
	ALBEDO = mix(vec3(0.035, 0.03, 0.028), vec3(0.24, 0.225, 0.21) * (0.7 + 0.3 * rip), body);
	METALLIC = body * 0.9; ROUGHNESS = mix(0.85, 0.34, body); SPECULAR = 0.5;
	EMISSION = hot * body * laid + vec3(1.0, 0.25, 0.04) * heat * scorch * 0.25;
	ALPHA = clamp(max(body * laid, scorch * 0.8), 0.0, 1.0) * fade * smoothstep(0.0, 0.05, p.x) * smoothstep(1.0, 0.95, p.x);
}
