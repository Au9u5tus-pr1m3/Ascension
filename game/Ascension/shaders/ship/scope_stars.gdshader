shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled, blend_add, depth_draw_never;
// The stars too faint for an eye alone, which the telescope in the viewing rooms gathers. They lie on the sky behind everything, in the same places every time,
// thicker along the galaxy, and more of them come out the closer he looks.
#include "res://shaders/space/lib.gdshaderinc"
uniform sampler2D band_map : source_color, filter_linear_mipmap, repeat_enable;
uniform mat3 turn = mat3(1.0);          // ship frame to the galaxy's frame, as the sky has it
uniform vec4 disc = vec4(0.0, 0.0, 1.0, 2.0);        // the world outside: which way, and the cosine of its half width
uniform vec4 ring = vec4(0.0, 0.0, 1.0, 2.0);        // the gate, which bends the light round itself: no stars of mine there
uniform float rich = 1.0;
varying vec3 look;
void vertex() {
	vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; look = w - CAMERA_POSITION_WORLD; POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(w, 1.0)); POSITION.z = POSITION.w * 3e-7;
}
void fragment() {
	vec3 rd = normalize(look); float c = max(dot(rd, -INV_VIEW_MATRIX[2].xyz), 0.15), px = 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y) * c * sqrt(c);
	Ray k; k.d = turn * rd; vec3 er = normalize(cross(rd, abs(rd.y) < 0.9 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0))); k.er = turn * er; k.et = turn * cross(rd, er); k.ar = px; k.at = px; k.px = px;
	float b = asin(clamp(k.d.y, -1.0, 1.0)); float r = lum(textureLod(band_map, vec2(atan(k.d.x, k.d.z) * 0.15915494 + 0.5, clamp(0.5 - b * 0.63661977, 0.004, 0.996)), 2.0).rgb) * (1.0 - smoothstep(0.62, 0.785, abs(b)));
	vec3 col = star_layer(k, 331.0, 401, 0.16 + 1.2 * r, 0.0090, 1.0, 0.0) + star_layer(k, 641.0, 419, 0.13 + 1.3 * r, 0.0072, 0.7, 0.0) + star_layer(k, 1249.0, 433, 0.12 + 1.3 * r, 0.0056, 0.5, 0.0);
	float clear = smoothstep(disc.w, disc.w - 0.0022, dot(rd, disc.xyz)) * smoothstep(ring.w, ring.w - 0.0006, dot(rd, ring.xyz));
	ALBEDO = min(col * rich * clear, vec3(40.0));
}
