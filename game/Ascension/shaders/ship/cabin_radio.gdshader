shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;
// The little screen on the chair: what is playing, drawn as a trembling line of amber.
uniform float level = 0.0; uniform float power = 1.0; uniform float station = 0.0; uniform vec3 amber : source_color = vec3(1.0, 0.58, 0.18);
float h1(float x) { return fract(sin(x * 91.7) * 4375.5); } float n1(float x) { float i = floor(x), f = fract(x); return mix(h1(i), h1(i + 1.0), f * f * (3.0 - 2.0 * f)); }
void fragment() {
	vec2 p = UV * vec2(1.0, -1.0) + vec2(0.0, 1.0); float t = TIME * 0.35; float x = p.x * 9.0 + t * 1.2 + station * 13.0; float env = 0.10 + pow(n1(x * 0.8), 2.5) * (0.35 + 1.3 * level); env *= smoothstep(0.0, 0.08, p.x) * smoothstep(1.0, 0.92, p.x);
	float y = 0.0; for (int i = 0; i < 4; i++) { float f = 17.0 * pow(1.9, float(i)); y += (n1(p.x * f + TIME * (3.0 + float(i) * 2.0)) - 0.5) / (1.0 + float(i) * 0.4); } y = 0.46 + y * env * 0.62; float w = fwidth(p.y) * 0.9 + 0.004; float d = abs(p.y - y); float line = exp(-d * d / (w * w * 1.4)) + 0.32 * exp(-d * 22.0); float bars = step(abs(p.y - 0.46), env * 0.32) * step(0.5, fract(p.x * 60.0)) * 0.10;
	float top = 0.0; if (p.y > 0.83 && p.y < 0.93) { float c = floor(p.x * 44.0); top = step(0.45, h1(c + floor(station) * 7.0)) * step(0.25, fract(p.x * 44.0)) * step(0.08, p.x) * step(p.x, 0.62) * step(0.5, h1(floor(c / 7.0) + 3.0) + 0.3) * 0.5; } float scan = 0.88 + 0.12 * sin(FRAGCOORD.y * 2.1); float grid = (step(0.985, fract(p.x * 8.0)) + step(0.97, fract(p.y * 4.0))) * 0.035;
	ALBEDO = (vec3(0.010, 0.0075, 0.005) + amber * (line * 2.3 + bars + top + grid) * scan) * mix(0.12, 1.0, power);
}
