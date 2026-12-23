shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled;
// Home: Neptune, its rings, the Sun far off. Also the empty cruise.
#define NEPTUNE
#include "res://shaders/space/worlds.gdshaderinc"
#include "res://shaders/space/frame.gdshaderinc"
uniform bool with_neptune = true;
void fragment() {
	vec3 rd = normalize(look); float px = pixel_angle(PROJECTION_MATRIX, VIEWPORT_SIZE, rd, INV_VIEW_MATRIX);
	vec3 col = sky_home(plain(rd, px)) + sun_home(rd, px);
	if (with_neptune) {
		vec4 n = neptune(world_at, world_turn, rd, sun_dir, px); col = col * (1.0 - n.a) + n.rgb;
		Look k = look_at_globe(world_at, rd, px, 1.0); float veil; vec3 r = neptune_rings(world_at, rd, sun_dir, px, k.t, k.cover, veil); col = col * (1.0 - veil) + r;
	}
	ALBEDO = min(col * exposure, vec3(120.0));
}
