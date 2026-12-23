shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Specks in the air, brightest when the star is behind them.
#include "air.gdshaderinc"
uniform vec3 tint = vec3(0.75, 0.66, 0.22);
varying float a; varying vec3 pos;
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(length(MODEL_MATRIX[0].xyz), 0.0, 0.0, 0.0), vec4(0.0, length(MODEL_MATRIX[1].xyz), 0.0, 0.0), vec4(0.0, 0.0, 1.0, 0.0), vec4(0.0, 0.0, 0.0, 1.0)); a = sin(clamp(INSTANCE_CUSTOM.y, 0.0, 1.0) * PI); pos = MODEL_MATRIX[3].xyz; }
void fragment() { float d = length(UV - 0.5) * 2.0; vec3 V = normalize(pos - CAMERA_POSITION_WORLD); float s = pow(max(dot(V, land_star.xyz), 0.0), 4.0); ALBEDO = tint * land_star_col.rgb * (0.12 + 1.5 * s) * land_star.w; ALPHA = a * exp(-d * d * 4.0) * ease(0.3, 1.2, length(pos - CAMERA_POSITION_WORLD)); }
