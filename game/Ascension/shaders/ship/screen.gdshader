shader_type spatial;
render_mode unshaded, shadows_disabled;
// Small instrument displays. No words: arcs, ticks, traces. Each face takes its own seed from the vertex colour.
// 0 radar, 1 bars, 2 wave, 3 orbit, 4 rows, 5 dial with a needle, 6 lit key or lamp, 7 two rows of level lights
uniform int kind = 0;
uniform vec3 tint : source_color = vec3(1.0, 0.56, 0.20);
uniform vec3 pale : source_color = vec3(0.62, 0.80, 0.92);
uniform float energy = 1.9;
instance uniform float on : hint_range(0.0, 2.0), instance_index(3) = 1.0;
varying float sd;
void vertex() { sd = COLOR.b; }
float h1(float n) { return fract(sin(n * 91.345) * 47453.5453); }
float n1(float x) { float i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(h1(i), h1(i + 1.0), f); }
float ln(float d, float w) { float a = fwidth(d) * 1.2; return 1.0 - smoothstep(w, w + a, abs(d)); }
// a thin line with the soft light a bright line throws into thick glass
float lnh(float d, float w) { return ln(d, w) + 0.16 * exp(-abs(d) * 26.0); }
void fragment() {
	vec2 uv = UV; vec2 p = (uv - 0.5) * vec2(1.25, 1.0); float t = TIME; float s = sd * 97.0; float v = 0.0; float hot = 0.0; float cold = 0.0;
	float r = length(p) * 2.0; float a = atan(p.y, p.x); float face = 1.0;
	if (kind == 0) {
		v += lnh(r - 0.86, 0.008) + 0.6 * ln(r - 0.64, 0.005) + 0.5 * ln(r - 0.42, 0.005) + 0.5 * ln(r - 0.20, 0.005) + 0.42 * step(r, 0.86) * (ln(p.x, 0.0018) + ln(p.y, 0.0018) + 0.5 * ln(p.x - p.y, 0.0018) + 0.5 * ln(p.x + p.y, 0.0018));
		float tk = abs(fract(a / 6.2831853 * 72.0) - 0.5); v += step(0.79, r) * step(r, 0.86) * smoothstep(0.36, 0.44, tk) * 0.7;
		float sp = 0.5 + 0.4 * h1(s); float sw = mod(a - t * sp, 6.2831853) / 6.2831853; v += step(r, 0.86) * (pow(sw, 9.0) * 0.60 + pow(sw, 90.0) * 0.8);
		for (int i = 0; i < 6; i++) { float k = float(i) + s; float ra = 0.15 + 0.6 * h1(k * 1.7), an = 6.283 * h1(k * 2.3) + t * 0.02; vec2 q = vec2(cos(an), sin(an)) * ra * 0.5; float g = pow(mod(an - t * sp, 6.2831853) / 6.2831853, 3.0); float d = length(p - q); hot += smoothstep(0.022, 0.008, d) * (0.4 + g) + 0.10 * exp(-d * 34.0) * (0.3 + g); }
		hot += 0.9 * exp(-r * 13.0) + 0.16 * exp(-r * 3.6);
	} else if (kind == 1) {
		float n = 18.0; float i = floor(uv.x * n); float f = fract(uv.x * n); float hgt = 0.18 + 0.62 * n1(i * 3.1 + s + t * (0.25 + 0.3 * h1(i + s))); float y = 1.0 - uv.y; float seg = step(0.25, fract(y * 22.0));
		v += step(0.18, f) * step(f, 0.82) * step(y, hgt) * step(0.08, y) * seg * (0.35 + 0.65 * y); hot += step(0.18, f) * step(f, 0.82) * smoothstep(0.012, 0.004, abs(y - hgt - 0.03)); v += ln(uv.y - 0.93, 0.004) * 0.6;
	} else if (kind == 2) {
		float y = uv.y - 0.5; float w1 = (n1(uv.x * 9.0 + t * 0.8 + s) - 0.5) * 0.34 + (n1(uv.x * 38.0 - t * 1.6 + s) - 0.5) * 0.16 * n1(uv.x * 3.0 + s); hot += lnh(y - w1, 0.006) * 0.9; v += ln(y - w1 * 0.5 + 0.02, 0.003) * 0.4;
		vec2 g = abs(fract(uv * vec2(8.0, 6.0)) - 0.5); v += (smoothstep(0.47, 0.5, g.x) + smoothstep(0.47, 0.5, g.y)) * 0.16;
	} else if (kind == 3) {
		for (int i = 1; i < 5; i++) { float R = float(i) * 0.21; float e = 1.0 + 0.25 * h1(s + float(i)); float d = length(p * vec2(1.0, e)) * 2.0 - R; v += lnh(d, 0.005) * 0.6; float an = t * (0.55 / float(i)) + h1(s * 3.0 + float(i)) * 6.283; vec2 q = vec2(cos(an), sin(an) / e) * R * 0.5; float dq = length(p - q); hot += smoothstep(0.024, 0.012, dq) + 0.12 * exp(-dq * 30.0); }
		hot += smoothstep(0.05, 0.02, length(p)); v += smoothstep(0.16, 0.0, length(p)) * 0.3;
	} else if (kind == 5) {
		float an = atan(p.x, -p.y); float inside = step(r, 0.95); float g = abs(an) < 2.15 ? 1.0 : 0.0;
		float tk = abs(fract(an / 4.3 * 40.0 + 0.5) - 0.5), tb = abs(fract(an / 4.3 * 8.0 + 0.5) - 0.5);
		v += g * (step(0.74, r) * step(r, 0.86) * smoothstep(0.16, 0.10, tk) * 0.65 + step(0.62, r) * step(r, 0.86) * smoothstep(0.036, 0.020, tb) * 1.2 + ln(r - 0.89, 0.006) * 0.6);
		float at = -1.9 + 3.6 * h1(s * 1.3) + 0.10 * sin(t * (0.7 + h1(s)) + s) + 0.02 * sin(t * 9.0 + s * 3.0); vec2 dn = vec2(sin(at), -cos(at)); float along = dot(p, dn), off = abs(p.x * dn.y - p.y * dn.x);
		hot += smoothstep(0.022, 0.010, off + max(along - 0.36, 0.0)) * step(-0.09, along) * step(along, 0.40); v *= 1.0; hot += smoothstep(0.055, 0.040, length(p)) * 0.8;
		cold += g * step(1.25, an) * step(0.90, r) * step(r, 0.95) * 0.7; face = inside; v += 0.05 * inside;
	} else if (kind == 6) {
		float q = max(abs(uv.x - 0.5), abs(uv.y - 0.5)) * 2.0; float b = smoothstep(1.0, 0.75, q) * (0.55 + 0.45 * (1.0 - q)); float c = h1(s * 2.7); float bl = c > 0.90 ? step(0.5, fract(t * 0.7 + s)) : 1.0;
		float lit = c < 0.22 ? 0.10 : (0.55 + 0.55 * h1(s * 5.1)) * bl; if (h1(s * 3.9) > 0.80) cold += b * lit * 1.1; else v += b * lit * 1.3;
	} else if (kind == 7) {
		float n = 16.0; float row = floor(uv.y * 2.0); float i = floor(uv.x * n); vec2 f = vec2(fract(uv.x * n), fract(uv.y * 2.0)); float level = 0.25 + 0.65 * n1(t * (0.5 + h1(s + row)) + s + row * 17.0); float dotm = step(0.2, f.x) * step(f.x, 0.8) * step(0.25, f.y) * step(f.y, 0.75);
		float litm = step(i / n, level); if (h1(s * 1.9 + row) > 0.72) cold += dotm * (litm * 0.9 + 0.06); else v += dotm * (litm * 1.1 + 0.07); hot += dotm * step(abs(i / n - floor(level * n) / n), 0.03) * 0.6;
	} else {
		float rows = 11.0; float j = floor(uv.y * rows + floor(t * (0.6 + h1(s))) ); float f = fract(uv.y * rows); float len = 0.25 + 0.6 * h1(j * 1.3 + s); float c = floor(uv.x * 26.0); float bit = step(0.35, h1(c * 7.1 + j * 13.7 + s)); v += step(0.3, f) * step(f, 0.62) * step(0.06, uv.x) * step(uv.x, len) * bit * (0.35 + 0.65 * h1(j + s));
		hot += step(0.3, f) * step(f, 0.62) * step(0.88, uv.x) * step(uv.x, 0.94) * step(0.6, h1(j * 5.0 + s + floor(t * 2.0)));
	}
	vec2 e = smoothstep(vec2(0.0), vec2(0.03), uv) * smoothstep(vec2(0.0), vec2(0.03), 1.0 - uv); if (kind == 6) e = vec2(1.0); float lines = clamp(1.4 - fwidth(uv.y * 420.0) * 0.5, 0.0, 1.0); float scan = 0.94 + 0.10 * sin(uv.y * 420.0) * lines;
	float bg = 0.014 + 0.030 * (1.0 - r * 0.5);
	ALBEDO = (tint * (v * 0.75 + bg * face) + mix(tint, vec3(1.0, 0.85, 0.6), 0.5) * hot * 1.4 + pale * cold * 0.8) * energy * e.x * e.y * scan * on;
}
