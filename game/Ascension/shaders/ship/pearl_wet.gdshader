// What is wet about his eye: the light edge of the lower lid. The colour comes with the mesh.
shader_type spatial;
render_mode cull_back;
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
void fragment() {
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
	ALBEDO = COLOR.rgb; ROUGHNESS = 0.13; SPECULAR = 0.65;
}
