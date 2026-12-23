shader_type spatial;
render_mode unshaded, shadows_disabled;
// Small instrument displays. No words: arcs, ticks, traces. Each face takes its own seed from the vertex colour.
uniform int kind = 0;
uniform vec3 tint : source_color = vec3(1.0, 0.56, 0.20);
uniform float energy = 1.5;
instance uniform float on : hint_range(0.0, 2.0), instance_index(3) = 1.0;
varying float sd;
void vertex() { sd = COLOR.b; }
float h1(float n) { return fract(sin(n * 91.345) * 47453.5453); }
float n1(float x) { float i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(h1(i), h1(i + 1.0), f); }
float ln(float d, float w) { float a = fwidth(d) * 1.2; return 1.0 - smoothstep(w, w + a, abs(d)); }
void fragment() {
	vec2 uv = UV; vec2 p = (uv - 0.5) * vec2(1.25, 1.0); float t = TIME; float s = sd * 97.0; float v = 0.0; float hot = 0.0;
	float r = length(p) * 2.0; float a = atan(p.y, p.x);
	if (kind == 0) {
		v += ln(r - 0.86, 0.006) + 0.55 * ln(r - 0.60, 0.004) + 0.4 * ln(r - 0.34, 0.004) + 0.35 * step(r, 0.86) * (ln(p.x, 0.0018) + ln(p.y, 0.0018));
		float tk = abs(fract(a / 6.2831853 * 72.0) - 0.5); v += step(0.80, r) * step(r, 0.86) * smoothstep(0.36, 0.44, tk) * 0.7;
		float sw = mod(a - t * (0.5 + 0.4 * h1(s)), 6.2831853) / 6.2831853; v += step(r, 0.86) * pow(sw, 9.0) * 0.55;
		for (int i = 0; i < 5; i++) { float k = float(i) + s; float ra = 0.15 + 0.6 * h1(k * 1.7), an = 6.283 * h1(k * 2.3) + t * 0.02; vec2 q = vec2(cos(an), sin(an)) * ra * 0.5; float g = pow(mod(an - t * (0.5 + 0.4 * h1(s)), 6.2831853) / 6.2831853, 3.0); hot += smoothstep(0.022, 0.008, length(p - q)) * (0.3 + g); }
	} else if (kind == 1) {
		float n = 18.0; float i = floor(uv.x * n); float f = fract(uv.x * n); float hgt = 0.18 + 0.62 * n1(i * 3.1 + s + t * (0.25 + 0.3 * h1(i + s))); float y = 1.0 - uv.y; float seg = step(0.25, fract(y * 22.0));
		v += step(0.18, f) * step(f, 0.82) * step(y, hgt) * step(0.08, y) * seg * (0.35 + 0.65 * y); hot += step(0.18, f) * step(f, 0.82) * smoothstep(0.012, 0.004, abs(y - hgt - 0.03)); v += ln(uv.y - 0.93, 0.004) * 0.6;
	} else if (kind == 2) {
		float y = uv.y - 0.5; float w1 = (n1(uv.x * 9.0 + t * 0.8 + s) - 0.5) * 0.34 + (n1(uv.x * 38.0 - t * 1.6 + s) - 0.5) * 0.16 * n1(uv.x * 3.0 + s); hot += ln(y - w1, 0.006) * 0.9; v += ln(y - w1 * 0.5 + 0.02, 0.003) * 0.4;
		vec2 g = abs(fract(uv * vec2(8.0, 6.0)) - 0.5); v += (smoothstep(0.47, 0.5, g.x) + smoothstep(0.47, 0.5, g.y)) * 0.16;
	} else if (kind == 3) {
		for (int i = 1; i < 5; i++) { float R = float(i) * 0.21; float e = 1.0 + 0.25 * h1(s + float(i)); float d = length(p * vec2(1.0, e)) * 2.0 - R; v += ln(d, 0.004) * 0.6; float an = t * (0.55 / float(i)) + h1(s * 3.0 + float(i)) * 6.283; vec2 q = vec2(cos(an), sin(an) / e) * R * 0.5; hot += smoothstep(0.024, 0.012, length(p - q)); }
		hot += smoothstep(0.05, 0.02, length(p)); v += smoothstep(0.16, 0.0, length(p)) * 0.3;
	} else {
		float rows = 11.0; float j = floor(uv.y * rows + floor(t * (0.6 + h1(s))) ); float f = fract(uv.y * rows); float len = 0.25 + 0.6 * h1(j * 1.3 + s); float c = floor(uv.x * 26.0); float bit = step(0.35, h1(c * 7.1 + j * 13.7 + s)); v += step(0.3, f) * step(f, 0.62) * step(0.06, uv.x) * step(uv.x, len) * bit * (0.35 + 0.65 * h1(j + s));
		hot += step(0.3, f) * step(f, 0.62) * step(0.88, uv.x) * step(uv.x, 0.94) * step(0.6, h1(j * 5.0 + s + floor(t * 2.0)));
	}
	vec2 e = smoothstep(vec2(0.0), vec2(0.03), uv) * smoothstep(vec2(0.0), vec2(0.03), 1.0 - uv); float scan = 0.9 + 0.1 * sin(uv.y * 420.0);
	float bg = 0.010 + 0.022 * (1.0 - r * 0.5);
	ALBEDO = (tint * (v * 0.75 + bg) + mix(tint, vec3(1.0, 0.85, 0.6), 0.5) * hot * 1.4) * energy * e.x * e.y * scan * on;
}
