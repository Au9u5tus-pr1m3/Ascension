shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
// The thin amber line a crawler sweeps over a panel while it inspects it.
uniform float at = 0.5;
uniform float power = 1.0;
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float d = abs(UV.y - at);
	float line = exp(-d * d * 9000.0) * 2.2 + exp(-d * d * 260.0) * 0.12 * step(UV.y, at);
	float grid = 0.5 + 0.5 * step(0.92, fract(UV.x * 14.0));
	float edge = smoothstep(1.0, 0.8, abs(p.x)) * smoothstep(1.0, 0.8, abs(p.y));
	ALBEDO = vec3(1.0, 0.52, 0.13) * line * grid * edge * power;
}
