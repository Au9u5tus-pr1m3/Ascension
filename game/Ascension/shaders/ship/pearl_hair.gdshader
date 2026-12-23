// Brows and lashes.
shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform vec3 tint : source_color = vec3(0.25, 0.195, 0.158);
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
void fragment() {
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
 NORMAL = FRONT_FACING ? NORMAL : -NORMAL; ALBEDO = tint; ROUGHNESS = 0.55; SPECULAR = 0.25; }
