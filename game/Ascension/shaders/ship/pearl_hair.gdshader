// Brows and lashes.
shader_type spatial;
render_mode cull_disabled, diffuse_burley;
uniform vec3 tint : source_color = vec3(0.25, 0.195, 0.158);
void fragment() { NORMAL = FRONT_FACING ? NORMAL : -NORMAL; ALBEDO = tint; ROUGHNESS = 0.55; SPECULAR = 0.25; }
