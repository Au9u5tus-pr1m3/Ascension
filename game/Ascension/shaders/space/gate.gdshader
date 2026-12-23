shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled;
// The gate from either side, and the whole crossing.
#define LIVING
#include "res://shaders/space/worlds.gdshaderinc"
#include "res://shaders/space/gate.gdshaderinc"
#include "res://shaders/space/frame.gdshaderinc"
uniform bool homeward = false;       // true when the far side is where we are and home is inside the ring
uniform float world_show = 0.0;      // the new world, hidden until the far sky opens
uniform vec3 neptune_dir = vec3(0.0, 0.0, 1.0);
vec3 side(Ray k, bool far) {
	if (far) {
		vec3 c = sky_far(k); c += star_far(k.d, max(k.px, sqrt(k.ar * k.at) * 0.5));
		if (world_show > 0.0) { vec4 w = living_world(world_at, world_turn, k.d, star_dir, max(k.ar, k.at), 12, true); c = c * (1.0 - w.a * world_show) + w.rgb * world_show; }
		return c;
	}
	return sky_home(k) + sun_home(k.d, k.px);
}
void fragment() {
	vec3 rd = normalize(look); float px = pixel_angle(PROJECTION_MATRIX, VIEWPORT_SIZE, rd, INV_VIEW_MATRIX);
	Bent b = bend(rd, px);
	vec3 col = side(b.ray, b.inside != homeward); float up = throat_gain(b); if (up > 1.0) col *= 1.0 + (up - 1.0) * exp(-lum(col) * 2.5);
	col = col * b.dim * (b.inside ? in_gain : out_gain) * hush + rim_light(rd, px, b);
	ALBEDO = min(col * exposure, vec3(120.0));
}
