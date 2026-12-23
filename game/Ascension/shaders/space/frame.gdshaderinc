// The whole of space is one box round the camera, drawn at the very back of the picture.
uniform mat3 room = mat3(1.0);         // turns the whole of space for a room whose windows face away from the world
varying vec3 look;
void vertex() {
	vec3 w = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	look = room * (w - CAMERA_POSITION_WORLD);
	POSITION = PROJECTION_MATRIX * (VIEW_MATRIX * vec4(w, 1.0));
	POSITION.z = POSITION.w * 1e-7;      // depth runs backwards in Godot: 0 is the far end
}
// Radians one pixel covers at the middle of the picture, and less towards the edges.
float pixel_angle(mat4 proj, vec2 view, vec3 rd, mat4 inv_view) {
	float c = max(dot(rd, room * -inv_view[2].xyz), 0.15);
	return 2.0 / (abs(proj[1][1]) * view.y) * c * sqrt(c);
}
Ray plain(vec3 rd, float px) {
	Ray k; k.d = rd; k.er = normalize(cross(rd, abs(rd.y) < 0.9 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0))); k.et = cross(rd, k.er); k.ar = px; k.at = px; k.px = px; return k;
}
