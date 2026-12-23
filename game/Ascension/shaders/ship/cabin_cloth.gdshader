shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Woven, brushed and quilted cloth. Vertex colour as in metal.gdshader: r = shade in folds, g = edges, b = random per piece.
uniform vec3 base : source_color = vec3(0.3, 0.26, 0.22);
uniform vec3 thread : source_color = vec3(0.4, 0.34, 0.28);
uniform vec3 fuzz : source_color = vec3(0.9, 0.75, 0.6);
uniform float fuzz_amount = 0.35;
uniform float weave = 1.0;          // repeats of the weave picture per metre
uniform float weave_depth = 0.8;
uniform float nap = 0.4;            // soft mottling, like felt
uniform float worn = 0.4;           // rubbed paler on the high places
uniform int pattern = 0;            // 0 plain, 1 rug bands, 2 herringbone, 3 paper, 4 hide
uniform float through = 0.0;        // light coming through from behind (lamp shades)
uniform vec3 through_tint : source_color = vec3(1.0, 0.62, 0.3);
uniform float stain = 0.2;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_cloth_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_cast_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
instance uniform float level : hint_range(0.0, 6.0) = 1.0;
varying vec3 lp;
varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; }
vec4 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy) * w.x + texture(t, p.xz + 0.37) * w.y + texture(t, p.xy + 0.71) * w.z; }
vec3 tri_n(sampler2D t, vec3 p, vec3 w) {
	vec2 a = texture(t, p.zy).xy * 2.0 - 1.0; vec2 b = texture(t, p.xz + 0.37).xy * 2.0 - 1.0; vec2 c = texture(t, p.xy + 0.71).xy * 2.0 - 1.0;
	return vec3(0.0, a.y, a.x) * w.x + vec3(b.x, 0.0, b.y) * w.y + vec3(c.x, c.y, 0.0) * w.z;
}
void fragment() {
	vec3 n = normalize(ln); if (!FRONT_FACING) n = -n;
	vec3 w = pow(abs(n), vec3(5.0)); w /= (w.x + w.y + w.z);
	vec3 off = vec3(COLOR.b * 3.3, COLOR.b * 5.1, COLOR.b * 2.7);
	vec4 big = tri(tex_masks, lp * 0.45 + off, w);
	vec4 fine = tri(tex_masks, lp * 2.6 + off, w);
	vec3 g = tri_n(tex_cloth_n, lp * weave + off, w) * weave_depth + tri_n(tex_cast_n, lp * 1.7 + off, w) * nap * 0.35;
	vec2 q = w.y > 0.5 ? lp.xz : (w.x > w.z ? lp.zy : lp.xy);
	float yarn = 0.5; float fold = clamp(COLOR.r, 0.0, 1.0);
	if (pattern == 2) { float k = abs(fract(q.x * 9.0) - 0.5) * 2.0; float s = sin((q.y * 170.0 + k * 9.0) * 1.0); float fd = clamp(1.6 - fwidth(q.y * 170.0) * 1.2, 0.0, 1.0); yarn = 0.5 + 0.5 * s * fd; g.y += s * 0.25 * fd; }
	vec3 col = mix(base, thread, clamp((fine.r - 0.5) * 0.9 + 0.35 + (yarn - 0.5) * 0.8, 0.0, 1.0));
	if (pattern == 1) {
		vec2 c = (q - vec2(-5.15, 7.25)) / vec2(1.45, 0.975); float r = pow(pow(abs(c.x), 2.6) + pow(abs(c.y), 2.6), 1.0 / 2.6); r += (big.r - 0.5) * 0.03;
		float b1 = smoothstep(0.76, 0.775, r) - smoothstep(0.80, 0.815, r); float b2 = smoothstep(0.84, 0.85, r) - smoothstep(0.93, 0.94, r); float dash = step(0.5, fract(atan(c.y, c.x) * 11.0)); float inner = smoothstep(0.34, 0.35, r) - smoothstep(0.37, 0.38, r);
		col = mix(col, thread * 1.7, b1 * 0.8); col = mix(col, vec3(0.25, 0.085, 0.04), b2 * (0.55 + 0.4 * dash)); col = mix(col, thread * 1.5, inner * 0.7); g.z += sin(q.y * 420.0) * 0.12 * clamp(1.3 - fwidth(q.y * 420.0), 0.0, 1.0);
	}
	if (pattern == 3) col = mix(base, thread, smoothstep(0.45, 0.8, big.r) * 0.7 + smoothstep(0.5, 0.9, fine.b) * 0.25);
	if (pattern == 4) { col = mix(col, base, 0.55); col *= 0.90 + 0.20 * big.r; g = tri_n(tex_cast_n, lp * 7.0 + off, w) * 0.55 + tri_n(tex_cast_n, lp * 1.3 + off, w) * 0.25; }
	col *= 1.0 + (COLOR.b - 0.5) * 0.22 + (big.r - 0.5) * (pattern == 4 ? 0.10 : 0.22);
	float rub = smoothstep(0.55, 0.85, big.r) * worn * smoothstep(0.55, 0.95, fold); col = mix(col, thread * 1.25, rub * 0.55);
	float mark = smoothstep(0.62, 0.86, big.b * 0.5 + (1.0 - big.r) * 0.5) * stain; col *= mix(vec3(1.0), vec3(0.52, 0.42, 0.33), mark);
	col *= mix(vec3(0.30, 0.23, 0.18), vec3(1.0), smoothstep(0.0, 0.85, fold));
	vec3 nl = normalize(n + g);
	NORMAL = normalize((VIEW_MATRIX * vec4(mat3(MODEL_MATRIX) * nl, 0.0)).xyz);
	float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.6);
	ALBEDO = mix(col, col * 0.6 + fuzz * 0.30, edge * fuzz_amount);
	ROUGHNESS = pattern == 4 ? clamp(0.50 + (big.r - 0.5) * 0.3 - rub * 0.2, 0.3, 0.9) : (pattern == 3 ? 0.86 : 0.96);
	SPECULAR = pattern == 4 ? 0.45 : 0.18; METALLIC = 0.0;
	AO = mix(1.0, fold, 0.9); AO_LIGHT_AFFECT = 0.5;
	if (through > 0.0) { float k = 0.75 + 0.5 * (fine.r - 0.5) + 0.35 * (yarn - 0.5) + (big.r - 0.5) * 0.35; EMISSION = through_tint * through * level * k * (0.55 + 0.45 * clamp(dot(NORMAL, VIEW), 0.0, 1.0)); }
}
