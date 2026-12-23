shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, blend_premul_alpha, depth_draw_never, cull_back;
// What is left, in a tall glass: fuel as a liquid with a collar at what the way home needs, days as grains that fall and do not come back.
uniform int kind = 0;                 // 0 fuel, 1 days
uniform float tall = 0.5;
uniform float level = 0.6;            // how full, 0 to 1
uniform float ghost = 0.0;            // what the thing under his hand would cost
uniform float keep = 0.0;             // what may not be spent
uniform float alarm = 0.0;
uniform float clock = 0.0;
varying vec3 lp;
void vertex() { lp = VERTEX; }
float rnd(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void fragment() {
	float nv = clamp(dot(NORMAL, VIEW), 0.0, 1.0), h = lp.y / tall, a = atan(lp.z, lp.x), px = max(fwidth(h), 1e-4); vec3 c = vec3(0.0); float al = 0.0;
	bool cap = abs(NORMAL.y) > 2.0;
	float blink = 0.5 + 0.5 * sin(clock * 6.0), cost = smoothstep(level - ghost - px, level - ghost + px, h) * step(0.0005, ghost);
	if (kind == 0) {
		float top = level + (0.0045 * sin(a * 2.0 + clock * 1.1) + 0.003 * sin(a * 3.0 - clock * 1.7)) * nv, in_ = 1.0 - smoothstep(top - px, top + px, h); float th = 0.30 + 0.70 * nv;
		vec3 oil = mix(vec3(1.0, 0.30, 0.035), vec3(1.0, 0.56, 0.17), h * 0.8 + 0.2) * th; float low = 1.0 - smoothstep(keep - px, keep + px, h);
		float b = 0.0; for (int i = 0; i < 3; i++) { float col = floor((a + 3.1416) * 5.0 + float(i) * 7.3), sp = 0.05 + 0.05 * rnd(vec2(col, float(i))), y = fract(h * 2.2 - clock * sp + rnd(vec2(col, 9.0 + float(i)))); vec2 q = vec2(fract((a + 3.1416) * 5.0 + float(i) * 7.3) - 0.5, (y - 0.5) * 9.0); b += exp(-dot(q, q) * 26.0) * step(0.6, rnd(vec2(col, 3.0 + float(i)))); }
		oil *= mix(1.0, 0.34 + 0.22 * step(0.5, fract((h * 34.0 + a * 1.1))), low); oil = mix(oil, vec3(1.0, 0.10, 0.02) * (0.5 + 0.5 * blink) * th, alarm * 0.7);
		c = (oil * 1.15 + vec3(1.0, 0.75, 0.42) * b * 0.55) * in_; al = in_ * 0.92; c = mix(c, vec3(1.0, 0.92, 0.80) * th * (0.55 + 0.9 * blink), cost * in_ * 0.85);
		c += vec3(1.0, 0.70, 0.36) * exp(-abs(h - top) / (px * 1.6 + 0.004)) * (0.5 + nv) * 0.9;
		float ring = exp(-pow((h - keep) / (0.0035 + px), 2.0)); c += vec3(1.0, 0.90, 0.72) * ring * 1.2 * step(0.001, keep);
	} else {
		float u = (a + 3.1416) * 9.0, in_ = 1.0 - smoothstep(level - px, level + px, h + (rnd(vec2(floor(u * 3.0), 1.0)) - 0.5) * 0.010); vec2 g = vec2(floor(u * 1.6), floor(h * 170.0)); float r = rnd(g), spark = pow(r, 14.0) * (0.6 + 0.4 * sin(clock * 2.0 + r * 50.0));
		vec3 sand = mix(vec3(0.62, 0.56, 0.47), vec3(0.95, 0.88, 0.76), r) * (0.20 + 0.62 * nv) + vec3(1.0, 0.92, 0.8) * spark * 1.6; sand *= 1.0 - 0.55 * exp(-pow((fract(h * 10.6) - 0.02) / 0.05, 2.0)); sand = mix(sand, vec3(1.0, 0.22, 0.05) * (0.35 + 0.65 * nv) * (0.6 + 0.4 * blink), alarm * 0.75);
		c = sand * in_ * 0.85; al = in_ * 0.94; c = mix(c, vec3(1.0, 0.92, 0.80) * (0.35 + 0.65 * nv) * (0.45 + 0.9 * blink), cost * in_ * 0.85);
		// one thin thread of them falling
		float fall = 0.0; for (int i = 0; i < 2; i++) { float y = fract(h * 3.0 + clock * (0.55 + 0.2 * float(i)) + float(i) * 0.37), n = rnd(vec2(floor(h * 3.0 + clock * (0.55 + 0.2 * float(i)) + float(i) * 0.37), float(i))); vec2 q = vec2((nv > 0.0 ? sin(a - 0.0) : 0.0) + 0.0, (y - 0.5) * 6.0); fall += exp(-pow((y - 0.5) * 16.0, 2.0)) * exp(-pow((1.0 - nv) * 5.0 + (n - 0.5) * 0.6, 2.0)); }
		c += vec3(1.0, 0.90, 0.74) * fall * 0.8 * step(level, h); c += vec3(1.0, 0.88, 0.68) * exp(-abs(h - level) / (px * 1.6 + 0.003)) * (0.4 + nv) * 0.55;
	}
	ALBEDO = c; ALPHA = clamp(al, 0.0, 1.0);
}
