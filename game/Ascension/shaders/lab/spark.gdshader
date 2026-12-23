shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_add, depth_draw_never, cull_disabled;
// A small light: a craft on its way down, the ship itself, a spark. Turns to the eye.
instance uniform vec4 ink : source_color = vec4(1.0, 0.72, 0.42, 1.0);
instance uniform float power = 1.0;
instance uniform float long = 1.0;       // stretched along its own x
void vertex() { float s = length(MODEL_MATRIX[0].xyz); MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * s * long, INV_VIEW_MATRIX[1] * s, INV_VIEW_MATRIX[2] * s, MODEL_MATRIX[3]); }
void fragment() { vec2 q = UV * 2.0 - 1.0; float r = length(q), fade = pow(max(0.0, 1.0 - r), 2.0); ALBEDO = ink.rgb * power * fade * (0.045 / (0.030 + r * r * 2.6)); }
