shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// The line of light a ship leaves behind as it goes through a gate. Runs from the ship back along +Z (or ahead of it, when power is negative: a ship arriving).
uniform float back = 100.0;
uniform float wide = 4.0;
uniform float power = 1.0;
uniform vec3 tint = vec3(0.60, 0.80, 1.0);
varying float k; varying float side;
void vertex() {
	k = VERTEX.y + 0.5; side = VERTEX.x * 2.0; vec3 a = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz, along = normalize((MODEL_MATRIX * vec4(0.0, 0.0, 1.0, 0.0)).xyz) * sign(power); vec3 w = a + along * back * k;
	vec3 to = w - CAMERA_POSITION_WORLD, s = normalize(cross(along, to) + vec3(1e-5)); float px = 2.0 / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y) * length(to);
	w += s * side * max(wide, px * 1.6); POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(w, 1.0));
}
void fragment() { ALBEDO = tint * abs(power) * exp(-side * side * 3.5) * pow(1.0 - k, 1.6); }
