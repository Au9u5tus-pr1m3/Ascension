shader_type spatial;
render_mode unshaded;
// The little screen on the back of a television camera. What it sees at the desk is not a person, only light.
uniform float energy = 1.0; uniform float clock = 0.0;
varying vec3 lp;
void vertex() { lp = VERTEX; }
void fragment() {
	vec2 q = vec2(0.5 - (lp.x + 0.05) / 0.20, 0.5 + (lp.y - 1.835) / 0.12), p = (q - vec2(0.5, 0.0)) * vec2(1.667, 1.0);
	p.x += 0.012 * sin(clock * 0.7) + 0.05; p.y += 0.008 * sin(clock * 0.9);
	vec2 g = fract(q * vec2(9.0, 5.0) + 0.5) - 0.5; float lamp = smoothstep(0.34, 0.10, length(g));
	vec3 c = vec3(0.050, 0.066, 0.090) + lamp * vec3(0.16, 0.19, 0.22);
	float head = smoothstep(0.03, -0.03, length((p - vec2(0.0, 0.67)) * vec2(1.28, 1.0)) - 0.125), body = smoothstep(0.03, -0.03, length(max(abs(p - vec2(0.0, 0.18)) - vec2(0.125, 0.20), 0.0)) - 0.10), her = max(head, body);
	c += vec3(0.50, 0.56, 0.64) * exp(-6.0 * max(0.0, length((p - vec2(0.0, 0.40)) * vec2(1.5, 0.85)) - 0.22)); c = mix(c, vec3(2.3, 2.35, 2.4), her);
	c = mix(c, vec3(0.020, 0.026, 0.034), smoothstep(0.17, 0.16, p.y) * smoothstep(0.40, 0.39, abs(p.x)));
	vec2 e = abs(q - 0.5); float line = step(0.392, max(e.x, e.y)) * step(max(e.x, e.y), 0.402) * step(0.30, min(e.x, e.y)); c += line * 0.75;
	c = mix(c, vec3(1.7, 0.10, 0.05), smoothstep(0.022, 0.014, length((q - vec2(0.90, 0.86)) * vec2(1.667, 1.0))) * step(0.5, fract(clock * 0.9)));
	c *= 0.88 + 0.12 * sin(q.y * 420.0); c *= 1.0 - 0.55 * smoothstep(0.40, 0.52, max(e.x, e.y));
	ALBEDO = c * energy;
}
