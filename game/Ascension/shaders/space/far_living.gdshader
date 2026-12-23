shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled;
// Beyond the gate, with the living world close by.
#define LIVING
#define ICE
#include "res://shaders/space/worlds.gdshaderinc"
#include "res://shaders/space/gate.gdshaderinc"
#include "res://shaders/space/frame.gdshaderinc"
uniform vec4 moon_at = vec4(0.0, 0.0, 1.0, 0.0);   // w above 0 when the moon is big enough to show its face
uniform mat3 moon_turn = mat3(1.0);
void fragment() {
	vec3 rd = normalize(look); float px = pixel_angle(PROJECTION_MATRIX, VIEWPORT_SIZE, rd, INV_VIEW_MATRIX);
	Ray k = plain(rd, px); bool home = false; vec3 col = vec3(0.0);
	if (gate_angle > 0.0 && dot(rd, gate_axis) > 0.55) {        // the way home still hangs behind us
		Bent b = bend(rd, px); k = b.ray; home = b.inside; col = rim_light(rd, px, b);
	}
	if (home) col += sky_home(k) + sun_home(k.d, px);
	else {
		col += sky_far(k) + star_far(rd, px);
		for (int i = 0; i < 4; i++) { vec4 o = far_world(i, rd, px); col = col * (1.0 - o.a) + o.rgb; }
	}
	if (moon_at.w > 0.0) { vec4 m = ice_world(moon_at.xyz, moon_turn, rd, star_dir, px, false); col = col * (1.0 - m.a) + m.rgb; }
	vec4 w = living_world(world_at, world_turn, rd, star_dir, px, 12, true); col = col * (1.0 - w.a) + w.rgb;
	ALBEDO = min(col * exposure, vec3(120.0));
}
