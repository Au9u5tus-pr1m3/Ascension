shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform vec3 tint : source_color = vec3(1.0, 0.7, 0.4);
uniform float energy = 4.0;
instance uniform float level : hint_range(0.0, 6.0), instance_index(2) = 1.0;
varying vec3 lp;
void vertex() { lp = VERTEX; }
void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	ALBEDO = tint * energy * level * mix(0.55, 1.0, ndv);
}
