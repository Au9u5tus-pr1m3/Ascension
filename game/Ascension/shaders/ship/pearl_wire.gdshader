// The silver set into his skin and the gold at his temple.
shader_type spatial;
render_mode cull_back;
uniform vec3 tint : source_color = vec3(0.93, 0.94, 0.96);
uniform float rough = 0.26;
uniform float metal = 0.40;
uniform float lift = 0.030;
uniform float heat = 0.0;
void fragment() {
	float rim = pow(1.0 - max(dot(normalize(NORMAL), VIEW), 0.0), 3.0); ALBEDO = tint; METALLIC = metal; ROUGHNESS = rough; SPECULAR = 0.7;
	EMISSION = tint * lift * (0.4 + rim) + mix(vec3(0.9, 0.30, 0.04), vec3(1.0, 0.22, 0.02), heat) * heat * heat * 3.2;
}
