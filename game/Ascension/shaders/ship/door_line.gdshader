shader_type spatial;
render_mode unshaded, shadows_disabled;
// The thin line of light in a door's seam and over it. Its uv runs in metres along the line.
// Dim amber at rest; a bright spark climbs it when this is the way to go; steady red when the way is shut.
uniform vec3 amber : source_color = vec3(1.0, 0.52, 0.13);
uniform vec3 red : source_color = vec3(1.0, 0.10, 0.04);
uniform float energy = 3.6;
instance uniform float level : hint_range(0.0, 6.0), instance_index(2) = 0.3;
instance uniform float run : hint_range(0.0, 1.0), instance_index(5) = 0.0;
instance uniform float shut : hint_range(0.0, 1.0), instance_index(6) = 0.0;
void fragment() {
	float behind = fract((TIME * 1.9 - UV.x) / 2.7) * 2.7;               // metres behind the last spark
	float spark = exp(-behind * 3.4) * 2.6 + exp(-behind * 22.0) * 3.0;
	float core = 0.72 + 0.28 * smoothstep(0.5, 0.15, abs(UV.y - 0.5));
	float slow = 0.88 + 0.12 * sin(TIME * 1.3 + UV.x * 1.7);
	vec3 col = mix(amber, red, shut);
	ALBEDO = (col * level * slow + (col + vec3(0.10, 0.12, 0.10)) * spark * run * (1.0 - shut)) * energy * core;
}
