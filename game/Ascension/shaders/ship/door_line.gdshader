shader_type spatial;
render_mode unshaded, shadows_disabled, blend_add, depth_draw_never, fog_disabled;
// The thin line of light in a door's seam and over it. Its uv runs in metres along the line, and from side to side across it.
// Dim amber at rest; a bright spark climbs it when this is the way to go; steady red when the way is shut.
// The same shader draws the line itself (soft = 0) and, on a wider strip just above the metal, the light it throws on both sides (soft = 1).
uniform vec3 amber : source_color = vec3(1.0, 0.52, 0.13);
uniform vec3 red : source_color = vec3(1.0, 0.05, 0.015);
uniform float energy = 3.6;
uniform float soft : hint_range(0.0, 1.0) = 0.0;
instance uniform float level : hint_range(0.0, 6.0), instance_index(2) = 0.3;
instance uniform float run : hint_range(0.0, 1.0), instance_index(5) = 0.0;
instance uniform float shut : hint_range(0.0, 1.0), instance_index(6) = 0.0;
void fragment() {
	float behind = fract((TIME * 1.9 - UV.x) / 2.7) * 2.7;               // metres behind the last spark
	float spark = exp(-behind * 2.6) * 2.6 + exp(-behind * 16.0) * 3.0;
	float y = abs(UV.y - 0.5) * 2.0;                                      // 0 in the middle, 1 at the edge
	float core = 0.72 + 0.28 * smoothstep(1.0, 0.3, y);
	float halo = (exp(-y * 9.0) * 0.34 + exp(-y * 2.6) * 0.11) * smoothstep(1.0, 0.6, y);
	float slow = 0.88 + 0.12 * sin(TIME * 1.3 + UV.x * 1.7);
	vec3 col = mix(amber, red, shut);
	ALBEDO = (col * level * slow + (col + vec3(0.10, 0.12, 0.10) * (1.0 - soft)) * spark * run * (1.0 - shut)) * energy * mix(core, halo, soft);
}
