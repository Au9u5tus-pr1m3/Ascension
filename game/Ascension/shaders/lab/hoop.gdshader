shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_add, depth_draw_never, cull_back;
// The ring he swings round the globe. While it is let go a bright head runs along it. Local y is the ring's pole; angle 0 is local x.
uniform vec3 tint : source_color = vec3(1.0, 0.72, 0.40);
uniform float level = 0.0;
uniform float go = 1.0;                  // how far the head has run, 0 to 1
uniform float turn = 1.0;                // which way it runs
varying vec3 lp;
void vertex() { lp = VERTEX; }
void fragment() {
	float a = atan(-lp.z, lp.x) * turn / 6.2831853; a = fract(a); float left = go - a, head = go < 1.0 ? exp(-abs(left) * 90.0) * 5.0 + step(0.0, left) * exp(-left * 9.0) * 1.2 : 0.0;
	float nv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); ALBEDO = tint * level * (0.30 + 0.85 * nv) * ((go < 1.0 ? 0.35 : 1.0) + head);
}
