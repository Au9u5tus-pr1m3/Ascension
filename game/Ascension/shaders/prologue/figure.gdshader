shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;
// The leads. COLOR: r how open the place is, g which part, b height, a how worn or how thin.
#include "res://shaders/prologue/dress.gdshaderinc"
uniform float fuzz = 0.35;
uniform float clock = 0.0;
uniform float knit = 0.0; // 0 plain weave, 1 a jumper
uniform float spirit = 0.0; // 1: a person made of light, brightest within and soft at the edge
uniform float face_glow = 0.0; // the face is lost in light
uniform float chin = 1.45;
uniform vec3 blood : source_color = vec3(0.85, 0.16, 0.06);
varying float part; varying vec3 rest; varying float open; varying float worn; varying vec3 rn;
void vertex() { part = COLOR.g; open = COLOR.r; worn = COLOR.a; rest = VERTEX; rn = NORMAL; }
vec3 bump(vec3 n, vec3 p, float h) { vec3 a = dFdx(p), b = dFdy(p), r1 = cross(b, n), r2 = cross(n, a); float d = dot(a, r1); vec3 g = sign(d) * (dFdx(h) * r1 + dFdy(h) * r2); return normalize(abs(d) * n - g); }
float stitch(vec2 u) { float s = fract(u.x) - 0.5; float v = fract(u.y + abs(s) * 0.9); float w = 1.0 - pow(abs(abs(s) * 2.0 - 0.5) * 2.0, 2.0); return w * (0.55 + 0.45 * sin(v * 6.2832)); }
void fragment() {
	bool wears = part < 0.38, flesh = part > 0.38 && part < 0.68; vec3 view_n = NORMAL;
	vec4 n = texture(noise, rest.xy * 2.3 + rest.z), k = texture(noise, vec2(rest.x + rest.z, rest.y) * 9.0);
	vec3 col = cloth; float r = 0.88, sp = 0.24;
	if (part > 0.12) { col = legs; }
	if (flesh) { col = skin * mix(vec3(1.0), vec3(1.12, 0.86, 0.80), worn); r = 0.56 + 0.10 * k.r; sp = 0.42; }
	if (part > 0.68) { col = vec3(0.016, 0.010, 0.007); r = 0.6; }
	if (part > 0.83) { col = vec3(0.020, 0.017, 0.015); r = 0.42; }
	if (wears) {
		vec3 q = abs(rn); vec2 uv = q.x > max(q.y, q.z) ? rest.zy : q.y > q.z ? rest.xz : rest.xy; float is_knit = part < 0.12 ? knit : 0.0;
		vec2 a = uv * vec2(190.0, 240.0), b = uv * vec2(900.0, 900.0); float fa = clamp(1.4 - 1.6 * max(fwidth(a.x), fwidth(a.y)), 0.0, 1.0), fb = clamp(1.2 - 1.6 * max(fwidth(b.x), fwidth(b.y)), 0.0, 1.0);
		float st = stitch(a), tw = 0.5 + 0.5 * sin((b.x + b.y) * 6.2832); float h = mix(tw * 0.00010 * fb, st * 0.00085 * fa, is_knit) + (k.r - 0.5) * 0.0011;
		NORMAL = bump(NORMAL, VERTEX, h); col *= mix(1.0, 0.62 + 0.55 * st, is_knit * fa) * (0.86 + 0.28 * worn);
	} else if (flesh) { NORMAL = bump(NORMAL, VERTEX, (texture(noise, rest.xy * 24.0 + rest.z * 17.0).a - 0.5) * 0.00016); }
	r = mix(r, r * 0.55, wet * (0.6 + 0.4 * n.b)); col *= 1.0 - 0.25 * wet;
	float nv = clamp(dot(view_n, VIEW), 0.0, 1.0), fz = pow(1.0 - nv, 2.6), shade = mix(0.35, 1.0, open);
	ALBEDO = col * (0.82 + 0.36 * n.r) * (0.90 + 0.2 * k.a) * mix(0.62, 1.0, open); ROUGHNESS = r; SPECULAR = sp * shade; RIM = wears ? fuzz : 0.0; RIM_TINT = 0.5;
	AO = open; AO_LIGHT_AFFECT = 0.45;
	if (flesh) { SSS_STRENGTH = 0.30; BACKLIGHT = blood * (0.015 + 0.10 * worn); }
	EMISSION = inside_color * lit_from_inside * mix(0.25 + 1.6 * fz, 1.15, blank) * (flesh ? 1.5 : 1.0) * shade;
	if (flesh && face_glow > 0.0) EMISSION += inside_color * face_glow * smoothstep(chin - 0.05, chin + 0.05, rest.y) * (0.55 + 0.45 * smoothstep(0.1, 0.8, nv));
	if (spirit > 0.0) { float w = texture(noise, vec2(rest.x + rest.z, rest.y * 0.35 - clock * 0.12) * 0.9).g; EMISSION = mix(EMISSION, inside_color * (0.40 + 2.5 * smoothstep(0.05, 0.95, nv)) * (0.75 + 0.5 * w), spirit); ALBEDO *= 1.0 - 0.7 * spirit; RIM *= 1.0 - spirit; }
}
