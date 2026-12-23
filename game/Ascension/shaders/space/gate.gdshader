shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled, shadows_disabled;
// The gate from either side, and the whole crossing.
#define LIVING
#define ICE
#include "res://shaders/space/worlds.gdshaderinc"
#include "res://shaders/space/gate.gdshaderinc"
#include "res://shaders/space/frame.gdshaderinc"
#include "res://shaders/space/jump.gdshaderinc"
uniform bool homeward = false;       // true when the far side is where we are and home is inside the ring
uniform float world_show = 0.0;      // the new world, hidden until the far sky opens
uniform vec4 moon_at = vec4(0.0, 0.0, 1.0, 0.0);
uniform mat3 moon_turn = mat3(1.0);
// Repeated images of a star at the rim are small, so its glare must shrink with them. Deep in the throat the glare is let through: it lights the hoops.
float squeeze(Ray k) { return mix(clamp(sq(k.px) / (k.ar * k.at), 0.0, 1.0), 1.0, smoothstep(0.6, 6.0, wind_in)); }
vec3 side(Ray k, bool far) {
	if (far) {
		vec3 c = sky_far(k); c += star_far(k.d, max(k.px, sqrt(k.ar * k.at) * 0.5)) * squeeze(k);
		if (world_show > 0.0) {
			for (int i = 0; i < 4; i++) { vec4 o = far_world(i, k.d, k.px); c = c * (1.0 - o.a * world_show) + o.rgb * world_show * squeeze(k); }
			if (moon_at.w > 0.0) { vec4 m = ice_world(moon_at.xyz, moon_turn, k.d, star_dir, k.px, false); c = c * (1.0 - m.a * world_show) + m.rgb * world_show; }
			vec4 w = living_world(world_at, world_turn, k.d, star_dir, max(k.ar, k.at), 12, true); c = c * (1.0 - w.a * world_show) + w.rgb * world_show; }
		return c;
	}
	return sky_home(k) + sun_home(k.d, k.px) * squeeze(k);
}
// How much of the real sky shows, by how far from the way ahead one looks.
float mixing(float t) { if (jump <= 0.0) return 1.0; float open = mouth * 1.35 - 0.12; return max(1.0 - jump, (1.0 - smoothstep(open - 0.10, open + 0.02, t)) * step(0.0001, mouth)); }
void fragment() {
	vec3 rd = normalize(look); float px = pixel_angle(PROJECTION_MATRIX, VIEWPORT_SIZE, rd, INV_VIEW_MATRIX); vec3 col = vec3(0.0);
	if (jump < 1.0 || mouth > 0.0) {
		Bent b = bend(rd, px);
		col = side(b.ray, b.inside != homeward); float up = throat_gain(b); if (up > 1.0) col *= 1.0 + (up - 1.0) * exp(-lum(col) * 2.5);
		col = col * b.dim * hush + rim_light(rd, px, b);
		// the mouth of the way out: the new sky is clear in the middle first and spreads to the edges
		if (jump > 0.0) { float t = acos(clamp(dot(rd, jump_axis), -1.0, 1.0)) / PI_; col *= mixing(t); }
	}
	if (jump > 0.0) { float t = acos(clamp(dot(rd, jump_axis), -1.0, 1.0)) / PI_; col += the_jump(rd, px) * (1.0 - mixing(t)); }
	if (flare > 0.0) col += burst(rd);
	ALBEDO = min(col * exposure, vec3(120.0));
}
