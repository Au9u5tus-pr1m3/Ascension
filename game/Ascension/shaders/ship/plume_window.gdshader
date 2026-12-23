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
	vec3 c2 = warm * energy * lit * mix(0.25, 1.0, frame) * inside;
	if (COLOR.g > 0.5) {
		// a room behind the glass: a lamp line under the ceiling, racks and machines dark against the far wall
		vec3 v = normalize(VIEW); vec2 u = UV + vec2(-v.x, -v.y) * 0.10 / max(v.z, 0.25); u = clamp(u, 0.0, 1.0);
		float n = 4.0 + floor(a * 3.0), i = floor(u.x * n), f = fract(u.x * n), k = fract(sin(i * 12.98 + r * 91.7) * 43758.5453), k2 = fract(k * 57.31);
		float tall = 0.16 + 0.58 * k * step(0.25, k2), rack = smoothstep(0.012, 0.0, u.y - tall) * step(0.07, f) * step(f, 0.72 + 0.25 * k2);
		float spark = rack * step(0.80, fract(sin(floor(u.y * 26.0) * 7.1 + i * 31.0 + floor(f * 7.0) * 3.3 + r * 11.0) * 4375.85)) * 0.7;
		float wall = mix(0.10, 0.62, smoothstep(0.05, 0.95, u.y)) + 0.35 * exp(-pow((u.x - 0.5) * 2.2, 2.0)) * u.y; float lamp = exp(-pow((u.y - 0.93) * 26.0, 2.0)) * 3.4;
		c2 = warm * (wall * (1.0 - 0.86 * rack) + lamp + spark) * (0.45 + 0.75 * b) * smoothstep(0.0, 0.02, min(e.x, e.y)) * energy * 0.42;
	}
	ALBEDO = c2;
}
