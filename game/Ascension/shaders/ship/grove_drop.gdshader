shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, shadows_disabled;
// A falling drop: mostly the lamp it reflects.
void fragment() { float n = clamp(dot(NORMAL, VIEW), 0.0, 1.0); ALBEDO = vec3(1.0, 0.94, 0.80) * (0.08 + 0.9 * pow(1.0 - n, 2.0) + 1.2 * smoothstep(0.9, 1.0, NORMAL.y)); ALPHA = 0.8; }
