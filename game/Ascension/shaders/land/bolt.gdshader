shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Lightning: a white wire in a wide halo. UV.x across, UV2.x how far down, COLOR.a the strength of this branch.
uniform float power = 1.0; uniform vec3 halo = vec3(1.0, 0.72, 0.52);
void fragment() { float x = abs(UV.x * 2.0 - 1.0); float core = exp(-x * x * 260.0), h = exp(-x * 7.0) * 0.16; ALBEDO = (vec3(1.0, 0.97, 0.92) * core * 26.0 + halo * h * 5.0) * COLOR.a * power; ALPHA = 1.0; }
