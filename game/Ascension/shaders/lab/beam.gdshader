shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_add, depth_draw_never, cull_disabled;
// The light under the scout, seen from the side: thickest at the lens, gone before it meets the ground.
uniform vec4 ink : source_color = vec4(1.0, 0.86, 0.66, 1.0); uniform float power = 1.0;
varying float down;
void vertex() { down = 0.5 - VERTEX.y; }
void fragment() { float side = pow(abs(dot(normalize(NORMAL), normalize(VIEW))), 1.6); ALBEDO = ink.rgb * power * side * pow(1.0 - clamp(down, 0.0, 1.0), 1.4) * smoothstep(0.0, 0.08, down); }
