shader_type canvas_item;
render_mode unshaded;
// The last pass: lens, shutter smear, halation, colour, grain and, when asked, a failing signal.
uniform sampler2D pic : filter_linear, repeat_disable;
uniform sampler2D halo : filter_linear, repeat_disable;
uniform sampler2D titles : filter_linear, repeat_disable;
uniform float clock = 0.0;
uniform float aspect = 2.39;
uniform float lines_v = 1071.0;
uniform vec2 smear = vec2(0.0);
uniform float smear_zoom = 0.0;
uniform float smear_rot = 0.0;
uniform float ghost = 0.0;
uniform float breathe = 1.0;
uniform float barrel = 0.018;
uniform float fringe = 0.0012;
uniform float halation = 0.35;
uniform float grain = 0.05;
uniform float vignette = 0.42;
uniform vec3 shadows = vec3(1.0);
uniform vec3 mids = vec3(1.0);
uniform vec3 highs = vec3(1.0);
uniform vec3 lift = vec3(0.0);
uniform float sat = 1.0;
uniform float contrast = 1.0;
uniform float exposure = 1.0;
uniform float fade = 0.0; // black until the film says otherwise
uniform float flash = 0.0;
uniform float news = 0.0;
uniform float damage = 0.0;
uniform float loss = 0.0;
uniform float collapse = 0.0;

float h1(vec2 p) { vec3 v = fract(p.xyx * vec3(0.1031, 0.11369, 0.13787)); v += dot(v, v.yzx + 19.19); return fract((v.x + v.y) * v.z); }
float gauss(vec2 p) { return h1(p) + h1(p + 17.3) + h1(p + 41.7) - 1.5; }
vec3 to_srgb(vec3 c) { c = clamp(c, 0.0, 1.0); return mix(1.055 * pow(c, vec3(1.0 / 2.4)) - 0.055, c * 12.92, lessThan(c, vec3(0.0031308))); }

vec3 shoot(vec2 uv, float jit) {
	vec2 c = (uv - 0.5) * vec2(aspect, 1.0);
	float len = length(smear) + abs(smear_zoom) + abs(smear_rot);
	if (len < 0.0006) return texture(pic, uv).rgb;
	vec3 s = vec3(0.0); float w = 0.0;
	for (int i = 0; i < 14; i++) {
		float t = (float(i) + jit) / 14.0 - 0.5;
		float a = smear_rot * t; vec2 q = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * c * (1.0 + smear_zoom * t);
		vec2 u = q / vec2(aspect, 1.0) + 0.5 + smear * t * vec2(1.0 / aspect, 1.0);
		float g = 1.0 - 1.2 * t * t; s += texture(pic, u).rgb * g; w += g;
	}
	return s / w;
}

void fragment() {
	vec2 uv = UV;
	float f = floor(clock * 24.0);
	// a tube switching off
	float line = 0.0;
	if (collapse > 0.0) {
		float sy = mix(1.0, 0.0035, smoothstep(0.0, 0.55, collapse)); float sx = mix(1.0, 0.0, smoothstep(0.55, 1.0, collapse));
		vec2 q = (uv - 0.5) / vec2(max(sx, 0.001), sy) + 0.5;
		line = step(abs(uv.y - 0.5), 0.5 * sy) * step(abs(uv.x - 0.5), 0.5 * sx);
		uv = clamp(q, vec2(0.0), vec2(1.0));
	}
	// signal damage
	float dmg = clamp(max(damage, loss), 0.0, 1.0); float dead = 0.0, stripe = 0.0, fine = 0.0;
	if (dmg > 0.001) {
		stripe = h1(vec2(floor(uv.y * 27.0), floor(f * 0.6))); fine = h1(vec2(floor(uv.y * 230.0), f + 18.0));
		vec2 cell = floor(uv * vec2(24.0, 44.0)); float drop = h1(cell + floor(f * 0.51));
		float cut = step(0.72 - dmg * 0.22, stripe), snag = step(0.89, fine), data = step(0.94 - dmg * 0.14, drop);
		uv.x += ((h1(vec2(floor(uv.y * 27.0), f)) - 0.5) * 0.24 * cut + (fine - 0.72) * snag * 0.13 + (drop - 0.92) * data * 0.5) * dmg;
		uv.y += (h1(cell + f) - 0.5) * 0.05 * data * dmg;
		uv.x += loss * (stripe - 0.5) * 0.5;
		dead = data * dmg;
	}
	if (news > 0.0) uv.x += (h1(vec2(floor(uv.y * lines_v * 0.25), f)) - 0.5) * 0.0011 * news + 0.0006 * news * sin(uv.y * 40.0 + clock * 9.0);
	vec2 c = (uv - 0.5) * vec2(aspect, 1.0); float r2 = dot(c, c);
	vec2 lens = (c * (1.0 + barrel * (r2 - 0.6)) / (breathe * (1.004 + barrel * 1.12))) / vec2(aspect, 1.0) + 0.5;
	float jit = h1(FRAGCOORD.xy + fract(clock) * 61.0);
	vec3 col = shoot(lens, jit);
	float fr = fringe * (0.25 + r2) + (0.004 + 0.01 * stripe) * dmg + 0.0009 * news;
	col.r = mix(col.r, texture(pic, lens + (lens - 0.5) * fr + vec2(fr * 0.35, 0.0)).r, 0.85 * step(length(smear) + abs(smear_zoom), 0.02));
	col.b = mix(col.b, texture(pic, lens - (lens - 0.5) * fr - vec2(fr * 0.35, 0.0)).b, 0.85 * step(length(smear) + abs(smear_zoom), 0.02));
	if (ghost > 0.0) { vec2 g = vec2(0.026 * sin(clock * 0.7) + 0.02, 0.006); col = mix(col, max(texture(pic, lens + g).rgb, texture(pic, lens - g * 1.4).rgb) * 0.9, 0.42 * ghost); }
	vec3 hl = vec3(0.0); vec2 hp = vec2(0.011 / aspect, 0.011);
	hl += texture(halo, lens).rgb * 0.34; hl += (texture(halo, lens + hp * vec2(1, 1)).rgb + texture(halo, lens + hp * vec2(-1, 1)).rgb + texture(halo, lens + hp * vec2(1, -1)).rgb + texture(halo, lens + hp * vec2(-1, -1)).rgb) * 0.165;
	col += hl * vec3(1.0, 0.42, 0.20) * halation * (1.0 - clamp(col * 0.7, vec3(0.0), vec3(1.0)));
	col *= exposure;
	float l = dot(col, vec3(0.2126, 0.7152, 0.0722));
	col = mix(vec3(l), col, sat);
	float lo = 1.0 - smoothstep(0.0, 0.22, l), hi = smoothstep(0.25, 0.9, l);
	col *= mix(mix(mids, shadows, lo), highs, hi);
	col = to_srgb(col + lift);
	vec3 s = col * col * (3.0 - 2.0 * col); col = mix(col, s, contrast - 1.0);
	col *= fade; vec4 t = texture(titles, uv); col = col * (1.0 - t.a) + t.rgb;
	col = mix(col, vec3(1.0, 0.985, 0.96), clamp(flash, 0.0, 1.0));
	if (news > 0.0) {
		float sl = 0.5 + 0.5 * sin(UV.y * lines_v * 0.5 * 3.14159); col *= 1.0 - 0.10 * news * sl;
		col += (h1(vec2(floor(UV.x * 460.0), floor(UV.y * lines_v * 0.5)) + f) - 0.5) * 0.050 * news * fade;
		col += vec3(0.02, 0.03, 0.045) * news * fade * smoothstep(0.0, 0.02, fract(UV.y * 0.5 - clock * 0.09)) * (1.0 - smoothstep(0.02, 0.11, fract(UV.y * 0.5 - clock * 0.09)));
	}
	if (dmg > 0.001) {
		col += vec3(0.20, 0.28, 0.34) * h1(floor(UV * vec2(430.0, 220.0)) + f) * dmg * (step(0.89, fine) * 0.4 + step(0.87, stripe) * step(0.6, h1(floor(UV * vec2(24.0, 44.0)) + f)) * 0.6);
		col *= 1.0 - dmg * (0.45 * dead + 0.6 * step(0.956, fine));
	}
	if (loss > 0.0) { float er = 0.70 * stripe + 0.22 * h1(floor(UV * vec2(24.0, 44.0)) + floor(f * 0.5)) + 0.08 * fine; col *= smoothstep(loss - 0.045, loss + 0.03, er); col *= 1.0 - smoothstep(0.72, 1.0, loss); }
	float v = 1.0 - vignette * smoothstep(0.18, 1.55, r2 * vec2(0.62, 1.0).x + 0.35 * c.y * c.y); col *= v;
	// grain sits mostly in the mid tones and changes 24 times a second
	float gl = dot(col, vec3(0.333)); vec2 gp = floor(FRAGCOORD.xy * (1071.0 / lines_v) / 1.35);
	vec3 g = vec3(gauss(gp + f * 7.13), gauss(gp + f * 7.13 + 91.0), gauss(gp + f * 7.13 + 173.0)); g = mix(vec3(g.r), g, 0.35);
	col += g * grain * (0.30 * fade + 0.9 * sqrt(clamp(gl, 0.0, 1.0)) * (1.0 - 0.75 * gl));
	if (collapse > 0.0) col = mix(col * line, vec3(0.85, 0.93, 1.0) * line, smoothstep(0.25, 0.6, collapse));
	col += (h1(FRAGCOORD.xy + clock) - 0.5) / 255.0;
	COLOR = vec4(col, 1.0);
}
