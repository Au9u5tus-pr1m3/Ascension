shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// Something very small, let go by something alive.
varying float a;
void vertex() { float s = length(MODEL_MATRIX[0].xyz); MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); VERTEX *= s; float z = -(VIEW_MATRIX * MODEL_MATRIX[3]).z; float px = z * 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y); float w = max(s, px * 1.6); VERTEX *= w / s; a = COLOR.a * clamp(s * s / (w * w) * 1.5, 0.1, 1.0) * smoothstep(0.12, 0.5, z) * (0.55 + 0.45 * sin(TIME * 1.7 + float(INSTANCE_ID) * 2.4)); }
void fragment() { float r = length(UV * 2.0 - 1.0); ALBEDO = COLOR.rgb * a * (smoothstep(1.0, 0.0, r) * 0.7 + smoothstep(0.35, 0.0, r) * 2.2); ALPHA = 1.0; }
