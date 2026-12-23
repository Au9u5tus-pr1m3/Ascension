shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_mix, depth_draw_never, cull_disabled;
// The giant's rings on a flat square: inner edge at 0.60 of its half width.
uniform sampler2D strip : source_color, filter_linear_mipmap, repeat_disable;
uniform float lift = 0.0;
void fragment() { float r = length(UV * 2.0 - 1.0), t = (r - 0.60) / 0.40; if (t < 0.0 || t > 1.0) discard; vec4 c = texture(strip, vec2(t, 0.5)); ALBEDO = c.rgb * (0.75 + 0.5 * lift); ALPHA = c.a * 0.85; }
