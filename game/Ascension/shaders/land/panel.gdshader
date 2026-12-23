shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Light thrown on the front glass.
uniform sampler2D sheet : source_color, filter_linear; uniform float power = 1.0;
void fragment() { vec4 c = texture(sheet, UV); float edge = smoothstep(0.0, 0.03, UV.x) * smoothstep(1.0, 0.97, UV.x); ALBEDO = c.rgb * 2.1 * power * edge + vec3(0.0010, 0.0016, 0.0020) * power; ALPHA = max(c.a, 0.02); }
