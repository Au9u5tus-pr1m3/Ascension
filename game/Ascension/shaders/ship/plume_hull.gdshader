shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back, fog_disabled;
// The outside of ships. Many surfaces in one draw call (surface number in vertex alpha), no fog because there is no air,
// and a second, finer set of panel seams drawn on every armour plate so it holds up from three metres and from three hundred.
uniform vec4 m_base[16];
uniform vec4 m_surf[16];
uniform vec4 m_worn[16];
uniform vec4 m_more[16];
uniform vec4 m_pat[16];
uniform float soot_aft = 1.0;      // scorching near the engines of the Ark
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_scratch_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_pattern_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp;
varying vec3 ln;
varying vec3 wp;
varying flat int id;
void vertex() { lp = VERTEX; ln = NORMAL; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; id = clamp(int(COLOR.a * 255.0 + 0.5), 0, 15); }
vec4 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy) * w.x + texture(t, p.xz + 0.37) * w.y + texture(t, p.xy + 0.71) * w.z; }
vec3 tri_n(sampler2D t, vec3 p, vec3 w) {
	vec2 a = texture(t, p.zy).xy * 2.0 - 1.0, b = texture(t, p.xz + 0.37).xy * 2.0 - 1.0, c = texture(t, p.xy + 0.71).xy * 2.0 - 1.0;
	return vec3(0.0, a.y, a.x) * w.x + vec3(b.x, 0.0, b.y) * w.y + vec3(c.x, c.y, 0.0) * w.z;
}
float h2(vec2 p) { return fract(sin(dot(p, vec2(41.31, 289.17))) * 43758.5453); }
void fragment() {
	vec4 mb = m_base[id], ms = m_surf[id], mw = m_worn[id], mm = m_more[id], mp = m_pat[id];
	vec3 n = normalize(ln); vec3 w = pow(abs(n), vec3(5.0)); w /= (w.x + w.y + w.z);
	vec3 off = vec3(COLOR.b * 7.3, COLOR.b * 3.1, COLOR.b * 5.7);
	vec3 p = lp * mm.y + off;
	vec4 big = tri(tex_masks, p * 0.33, w), fine = tri(tex_masks, p * 1.35, w);
	vec3 g = tri_n(tex_scratch_n, p * 1.35, w) * mm.z * (0.08 + 0.16 * ms.y);
	float edge = COLOR.g * smoothstep(0.24, 0.52, big.r * 0.55 + fine.r * 0.55);
	float chip = smoothstep(0.72, 0.78, fine.b * 0.72 + big.b * 0.28) * smoothstep(0.4, 0.8, big.r);
	float sc = smoothstep(0.35, 0.85, fine.g) * ms.y;
	bool plate = id >= 12 && id <= 13;
	float wr = clamp((edge * 1.1 + chip * (plate ? 0.10 : 0.40)) * ms.w + sc * (plate ? 0.12 : 0.25) * max(ms.w, 0.4), 0.0, 1.0);
	vec3 col = mb.rgb * (1.0 + (COLOR.b - 0.5) * 2.0 * mm.w + (big.r - 0.5) * 0.12 + (fine.r - 0.5) * 0.08);
	if (id == 13) col *= vec3(1.22, 1.17, 1.08);
	float lines = 0.0;
	if (plate) {
		// seams inside each plate: rows run fore and aft
		vec2 q = (w.y > 0.5) ? lp.zx : lp.zy; q.y += COLOR.b * 3.0; vec2 cell = vec2(2.7, 1.15) * (0.8 + 0.5 * fract(COLOR.b * 17.0));
		float row = floor(q.y / cell.y); q.x += h2(vec2(row, COLOR.b)) * cell.x; vec2 c = q / cell, f = fract(c), i = floor(c);
		vec2 fw = fwidth(c) + 0.0005, d = min(f, 1.0 - f), th = vec2(0.012, 0.012) / cell;
		vec2 ln2 = (1.0 - smoothstep(th, th + fw * 1.2, d)) * clamp(th / fw * 1.6, 0.0, 1.0); float r1 = h2(i + COLOR.b * 7.0);
		lines = max(ln2.x, ln2.y) * step(0.22, r1); float near = clamp(0.35 / max(fw.x, fw.y), 0.0, 1.0);
		col *= 1.0 + (r1 - 0.5) * 0.13 * near;
		// long stains that run aft
		float st = texture(tex_masks, vec2(lp.z * 0.013 + COLOR.b, (w.y > 0.5 ? lp.x : lp.y) * 0.42)).r; col *= mix(0.80, 1.06, smoothstep(0.25, 0.7, st));
	}
	col = mix(col, mw.rgb, wr); col *= 1.0 - lines * 0.55;
	float m = mix(mb.a, mw.a, wr), r = mix(ms.x + (big.r - 0.5) * 0.18 + (fine.b - 0.5) * 0.10, mm.x, wr) + lines * 0.15;
	float burn = soot_aft * (smoothstep(212.0, 250.0, wp.z + (big.r - 0.5) * 30.0) * 0.55 + smoothstep(-44.0, -53.0, wp.z + (big.r - 0.5) * 8.0) * 0.5);
	float dirt = clamp((1.0 - COLOR.r) * 1.0 + (0.5 - big.r) * 0.14 + burn, 0.0, 1.0) * ms.z * (1.0 - wr * 0.5);
	col = mix(col, col * vec3(0.30, 0.25, 0.21), dirt); r = mix(r, 0.85, dirt * 0.6); m *= 1.0 - dirt * 0.4;
	vec3 nl = normalize(n + g);
	NORMAL = normalize((VIEW_MATRIX * vec4(mat3(MODEL_MATRIX) * nl, 0.0)).xyz);
	ALBEDO = col; METALLIC = clamp(m, 0.0, 1.0); ROUGHNESS = clamp(r, plate ? 0.44 : 0.2, 1.0); SPECULAR = 0.42;
	AO = mix(1.0, COLOR.r, 0.95); AO_LIGHT_AFFECT = 0.35;
}
