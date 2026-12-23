shader_type spatial;
render_mode unshaded, shadows_disabled;
// Every small window and lamp on the hull. Random per window from vertex blue: colour, strength, and now and then one goes dark.
uniform float energy = 4.0;
void fragment() {
	float r = COLOR.b, a = fract(r * 7.31), b = fract(r * 13.73), c = fract(r * 97.1);
	vec3 warm = mix(vec3(1.0, 0.42, 0.11), vec3(1.0, 0.72, 0.40), a);
	float lit = mix(0.22, 1.6, b * b) * step(0.05, c);
	float slot = floor(TIME * 0.06 + r * 31.0); lit *= 1.0 - 0.9 * step(0.97, fract(sin(slot * 12.99 + r * 78.2) * 43758.5));
	vec2 e = min(UV, 1.0 - UV); vec2 px = fwidth(UV) + 0.001; float frame = smoothstep(0.03, 0.03 + max(px.x, 0.05), e.x) * smoothstep(0.05, 0.05 + max(px.y, 0.08), e.y);
	float inside = 0.72 + 0.28 * smoothstep(0.15, 0.75, UV.y);
	ALBEDO = warm * energy * lit * mix(0.25, 1.0, frame) * inside;
}
