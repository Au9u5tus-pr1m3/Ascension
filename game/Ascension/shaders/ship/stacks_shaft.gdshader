shader_type spatial;
render_mode unshaded, shadows_disabled, cull_disabled, blend_add, depth_draw_never, fog_disabled;
// A soft shaft of light from high above. One upright card that turns to the eye and fades where it meets things.
#include "res://shaders/ship/stacks_haze.gdshaderinc"
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float strength = 0.042;
uniform vec3 tint = vec3(0.55, 0.80, 1.05);
instance uniform float seed : instance_index(3) = 0.0;
varying vec3 wp;
void vertex() {
	vec3 o = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz; vec2 to = normalize(CAMERA_POSITION_WORLD.xz - o.xz + vec2(1e-3, 0.0)); float w = length(MODEL_MATRIX[0].xyz), h = length(MODEL_MATRIX[1].xyz);
	vec3 lean = normalize(MODEL_MATRIX[1].xyz); wp = o + vec3(to.y, 0.0, -to.x) * VERTEX.x * w + lean * VERTEX.y * h; POSITION = PROJECTION_MATRIX * VIEW_MATRIX * vec4(wp, 1.0);
}
void fragment() {
	float x = abs(UV.x - 0.5) * 2.0; float body = pow(1.0 - x, 1.6); float ribs = 0.55 + 0.45 * hzn(UV.x * 9.0 + seed * 7.0 + TIME * 0.02) + 0.35 * (hzn(UV.x * 27.0 - TIME * 0.03 + seed) - 0.5); float len = smoothstep(1.0, 0.0, UV.y) ; len = pow(1.0 - UV.y, 1.5) * smoothstep(0.0, 0.06, UV.y);
	float z = texture(depth_tex, SCREEN_UV).r; vec4 p = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float behind = -p.z / p.w, mine = -(VIEW_MATRIX * vec4(wp, 1.0)).z; float soft = clamp((behind - mine) / 5.0, 0.0, 1.0) * smoothstep(2.0, 9.0, mine);
	float d = distance(wp, CAMERA_POSITION_WORLD); ALBEDO = tint * strength * body * ribs * len * soft * exp(-d / 70.0);
}
