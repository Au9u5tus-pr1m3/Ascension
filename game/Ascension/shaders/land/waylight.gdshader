shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// The light of a way lamp as a point one can find from far away. When it is time to go they light one after another, towards the lander.
#include "air.gdshaderinc"
uniform float calling = 0.0; uniform vec3 tint = vec3(1.0, 0.56, 0.20); varying vec3 at; varying float on;
void vertex() {
	at = MODEL_MATRIX[3].xyz; float along = INSTANCE_CUSTOM.r, d = length(at - CAMERA_POSITION_WORLD), run = pow(max(sin((along / 34.0 + land_clock * 0.42) * TAU), 0.0), 7.0); on = 0.30 + 0.35 * land_mood.x + calling * (0.25 + 1.9 * run); float s = max(0.55 + 0.9 * calling * run, d * 0.0060 * (1.0 + 0.8 * calling * run)); on *= ease(430.0, 330.0, d) * mix(0.16, 1.0, ease(3.0, 22.0, d)); s *= mix(0.62, 1.0, ease(2.0, 14.0, d));
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(at, 1.0) + vec4(VERTEX.xy * s, 0.12, 0.0));
}
void fragment() { float r = length(UV - 0.5) * 2.0, core = exp(-r * r * 46.0), halo = pow(max(1.0 - r, 0.0), 3.0) * 0.11; vec4 a = air_to(at, CAMERA_POSITION_WORLD); ALBEDO = mix(tint, vec3(1.0, 0.86, 0.62), core) * (core * 2.6 + halo) * on * (1.0 - a.a * 0.8); }
