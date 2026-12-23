shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Many surfaces in one draw call. Same look as metal.gdshader; the surface number sits in vertex alpha.
// Vertex colour: r = baked shade in corners, g = wear on bevels, b = random per piece, a = surface number / 255.
uniform vec4 m_base[16];   // colour, metal
uniform vec4 m_surf[16];   // rough, scratch, grime, wear
uniform vec4 m_worn[16];   // worn colour, worn metal
uniform vec4 m_more[16];   // worn rough, scale, bump, vary
uniform vec4 m_pat[16];    // pattern, pattern scale, pattern strength, clear coat
uniform float dust = 0.0;
uniform float nicks = 0.0;         // more chips and dings in the paint
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_scratch_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_pattern_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp;
varying vec3 ln;
varying flat int id;

void vertex() { lp = VERTEX; ln = NORMAL; id = clamp(int(COLOR.a * 255.0 + 0.5), 0, 15); }

vec4 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy) * w.x + texture(t, p.xz + 0.37) * w.y + texture(t, p.xy + 0.71) * w.z; }
vec3 tri_n(sampler2D t, vec3 p, vec3 w) {
	vec2 a = texture(t, p.zy).xy * 2.0 - 1.0, b = texture(t, p.xz + 0.37).xy * 2.0 - 1.0, c = texture(t, p.xy + 0.71).xy * 2.0 - 1.0;
	return vec3(0.0, a.y, a.x) * w.x + vec3(b.x, 0.0, b.y) * w.y + vec3(c.x, c.y, 0.0) * w.z;
}

void fragment() {
	vec4 mb = m_base[id], ms = m_surf[id], mw = m_worn[id], mm = m_more[id], mp = m_pat[id];
	vec3 n = normalize(ln);
	vec3 w = pow(abs(n), vec3(5.0)); w /= (w.x + w.y + w.z);
	vec3 off = vec3(COLOR.b * 7.3, COLOR.b * 3.1, COLOR.b * 5.7);
	vec3 p = lp * mm.y + off;
	vec4 big = tri(tex_masks, p * 0.33, w);
	vec4 fine = tri(tex_masks, p * 1.35, w);
	vec3 g = tri_n(tex_scratch_n, p * 1.35, w) * mm.z * (0.10 + 0.20 * ms.y);
	float streak = 0.5; int pat = int(mp.x + 0.5);
	if (pat == 1) {
		vec4 s = texture(tex_masks, vec2(dot(p, w.yzx) * 0.12, dot(p, w.zxy) * 5.0) * mp.y);
		streak = s.a; g += (s.a - 0.5) * mp.z * 0.22 * w.zxy;
	} else if (pat == 6) {
		g += tri_n(tex_pattern_n, lp * mp.y + off, w) * mp.z * 0.6;
	}
	float edge = COLOR.g * smoothstep(0.26, 0.56, big.r * 0.55 + fine.r * 0.55);
	float chip = smoothstep(0.71 - nicks, 0.75 - nicks, fine.b * 0.72 + big.b * 0.28) * smoothstep(0.35 - nicks * 2.0, 0.75 - nicks * 2.0, big.r);
	float sc = smoothstep(0.35, 0.85, fine.g) * ms.y;
	float wr = clamp((edge + chip * (0.55 + nicks * 4.0)) * ms.w + sc * 0.34 * max(ms.w, 0.4), 0.0, 1.0);
	vec3 col = mb.rgb * (1.0 + (COLOR.b - 0.5) * 2.0 * mm.w + (big.r - 0.5) * 0.16 + (fine.r - 0.5) * 0.10);
	if (pat == 1) col *= 0.82 + 0.36 * streak;
	col = mix(col, mw.rgb, wr);
	float m = mix(mb.a, mw.a, wr);
	float r = mix(ms.x + (big.r - 0.5) * 0.18 + (fine.b - 0.5) * 0.12 + (streak - 0.5) * 0.10, mm.x, wr);
	float dirt = clamp((1.0 - COLOR.r) * 1.15 + (0.52 - big.r) * 0.26 + (0.45 - fine.r) * 0.10 + dust * (0.5 + 0.5 * fine.r), 0.0, 1.0) * ms.z * (1.0 - wr * 0.6);
	col = mix(col, col * vec3(0.30, 0.245, 0.19), dirt);
	r = mix(r, 0.88, dirt * 0.65); m *= 1.0 - dirt * 0.45;
	vec3 nl = normalize(n + g);
	NORMAL = normalize((VIEW_MATRIX * vec4(mat3(MODEL_MATRIX) * nl, 0.0)).xyz);
	ALBEDO = col; METALLIC = clamp(m, 0.0, 1.0); ROUGHNESS = clamp(r, 0.06, 1.0); SPECULAR = 0.5;
	AO = mix(1.0, COLOR.r, 0.95); AO_LIGHT_AFFECT = 0.45;
}
