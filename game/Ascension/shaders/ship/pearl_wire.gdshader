// The silver set into his skin and the gold at his temple.
shader_type spatial;
render_mode cull_back;
uniform vec3 tint : source_color = vec3(0.93, 0.94, 0.96);
uniform float rough = 0.26;
uniform float metal = 0.40;
uniform float lift = 0.030;
uniform float heat = 0.0;
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
void fragment() {
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
	float rim = pow(1.0 - max(dot(normalize(NORMAL), VIEW), 0.0), 3.0); ALBEDO = tint; METALLIC = metal; ROUGHNESS = rough; SPECULAR = 0.7;
	EMISSION = tint * lift * (0.4 + rim) + mix(vec3(0.9, 0.30, 0.04), vec3(1.0, 0.22, 0.02), heat) * heat * heat * 3.2;
}
