shader_type spatial;
render_mode unshaded, depth_draw_never, cull_back, shadows_disabled, fog_disabled;
// Black water a hand deep. It mirrors what stands round it by walking the picture along the reflected ray. Rings run out where drops land.
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap, repeat_enable;
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float fill = 0.0;
uniform vec3 bed : source_color = vec3(0.030, 0.034, 0.016);
uniform vec3 air : source_color = vec3(0.16, 0.15, 0.10);
uniform vec3 lamp : source_color = vec3(1.0, 0.92, 0.76);
uniform vec3 sun_a = vec3(-0.4, 0.8, 0.4);
uniform vec3 sun_b = vec3(-0.6, 0.7, 0.0);
uniform vec3 sun_c = vec3(-0.3, 0.8, -0.5);
varying vec3 lp; varying vec3 wp;
void vertex() { lp = VERTEX; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; if (VIEWPORT_SIZE.x == VIEWPORT_SIZE.y && VIEWPORT_SIZE.x > 32.0) VERTEX = vec3(0.0); }
void fragment() {
	if (fill < 0.02) discard; vec2 g = vec2(0.0); float t = TIME;
	for (int i = 0; i < 4; i++) { float k = float(i); float per = 2.3 + k * 0.9; float n = floor(t / per + k * 0.37); float age = fract(t / per + k * 0.37) * per; vec2 c = (vec2(fract(sin(n * 12.98 + k * 7.0) * 437.5), fract(sin(n * 78.2 + k * 3.0) * 137.7)) - 0.5) * 0.22; vec2 d = lp.xz - c; float r = length(d); float x = r - age * 0.075; g += normalize(d + 1e-5) * cos(x * 420.0) * exp(-x * x * 9000.0) * exp(-age * 1.5) * 0.22; }
	vec2 m = vec2(texture(tex_masks, lp.xz * 1.3 + t * 0.006).r, texture(tex_masks, lp.zx * 1.1 - t * 0.005).r) - 0.5; g += m * 0.022;
	vec3 n = normalize(vec3(g.x, 1.0, g.y)); vec3 v = normalize(wp - CAMERA_POSITION_WORLD); vec3 r = reflect(v, n); r.y = max(r.y, 0.04); float cosv = clamp(dot(-v, n), 0.0, 1.0); float f = clamp(0.26 + 0.74 * pow(1.0 - cosv, 2.6), 0.0, 1.0);
	float streak = texture(tex_masks, vec2(atan(r.x, r.z) * 1.6 + g.x * 0.6, r.y * 0.35)).a; vec3 seen = air * (0.8 + 1.2 * r.y) + vec3(0.055, 0.235, 0.150) * smoothstep(0.52, 0.85, streak) * smoothstep(0.95, 0.25, r.y) * smoothstep(0.2, -0.5, r.x); float hit = 0.0; float step_len = 0.012; float s = 0.010 + 0.010 * fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5);
	for (int i = 0; i < 34; i++) {
		vec4 q = PROJECTION_MATRIX * VIEW_MATRIX * vec4(wp + r * s, 1.0); vec2 uv = q.xy / q.w * 0.5 + 0.5; if (uv.x < 0.002 || uv.x > 0.998 || uv.y < 0.002 || uv.y > 0.998) break;
		float z = textureLod(depth_tex, uv, 0.0).r; vec4 p = INV_PROJECTION_MATRIX * vec4(uv * 2.0 - 1.0, z, 1.0); float gap = -q.w + 0.0 - p.z / p.w; gap = (p.z / p.w) - (-q.w);
		if (gap > 0.0 && gap < 0.05 + step_len * 2.2) { seen = min(textureLod(screen, uv, 0.0).rgb, vec3(1.6)); hit = 1.0; break; }
		s += step_len; step_len *= 1.085;
	}
	float suns = smoothstep(0.9975, 0.9994, dot(r, normalize(sun_a))) + smoothstep(0.9975, 0.9994, dot(r, normalize(sun_b))) + smoothstep(0.9975, 0.9994, dot(r, normalize(sun_c)));
	seen += lamp * suns * (1.0 - hit) * 3.0; float z0 = textureLod(depth_tex, SCREEN_UV, 0.0).r; vec4 u = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z0, 1.0); float deep = clamp((VERTEX.z - u.z / u.w) * 26.0, 0.0, 1.0);
	vec3 under = mix(textureLod(screen, SCREEN_UV + g * 0.03, 1.0).rgb * vec3(0.55, 0.60, 0.42), bed * 0.35, deep); ALBEDO = mix(under, seen, f * mix(0.45, 1.0, deep));
}
