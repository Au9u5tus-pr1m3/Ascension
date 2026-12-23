shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled;
// Home: Neptune, its rings, the Sun far off, and the gate as a point of odd light. Also the empty cruise.
#define NEPTUNE
#include "res://shaders/space/worlds.gdshaderinc"
#include "res://shaders/space/gate.gdshaderinc"
#include "res://shaders/space/frame.gdshaderinc"
uniform bool with_neptune = true;
void fragment() {
	vec3 rd = normalize(look); float px = pixel_angle(PROJECTION_MATRIX, VIEWPORT_SIZE, rd, INV_VIEW_MATRIX);
	Ray k = plain(rd, px); vec3 col = vec3(0.0); bool through = false;
	if (gate_angle > 0.0 && dot(rd, gate_axis) > 0.97) { Bent b = bend(rd, px); k = b.ray; through = b.inside; col = rim_light(rd, px, b); }
	col += (through ? vec3(0.05, 0.027, 0.012) : sky_home(k)) + sun_home(rd, px);
	if (with_neptune) {
		vec4 n = neptune(world_at, world_turn, rd, sun_dir, px); col = col * (1.0 - n.a) + n.rgb;
		if (ring_gain > 0.0) { Look g = look_at_globe(world_at, rd, px, 1.0); float veil; vec3 r = neptune_rings(plain(rd, px), world_at, world_turn, sun_dir, g.t, g.cover, veil); col = col * (1.0 - veil) + r; }
	}
	ALBEDO = min(col * exposure, vec3(120.0));
}
