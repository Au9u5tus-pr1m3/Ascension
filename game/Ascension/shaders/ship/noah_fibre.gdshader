// Noah's skin: grown muscle. Fine strands run along every bundle and catch the light across their run, never along it; the bundles sink into brown-black furrows, and the gold down in the furrows warms what lies beside it.
// His face, his throat and the front of his hips are the same stuff drawn smooth. No light spreads under it: it is fibre, not flesh.
shader_type spatial;
render_mode cull_back;
uniform sampler2D masks : repeat_disable, filter_linear_mipmap_anisotropic;      // strands (0.5 is the middle), height of the bundle (0 down in the furrow), nearness of gold, how fibrous
uniform sampler2D slopes : hint_normal, repeat_disable, filter_linear_mipmap_anisotropic;      // along the strands and across them
uniform sampler2D joints : hint_default_white, repeat_disable, filter_linear_mipmap_anisotropic;      // how far the next ring round a finger is, and the next seam of a plate or a nail (0.5 in it, 0 and 1 four millimetres away), and how deep that seam is
uniform sampler2D face : source_color, hint_default_white, repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec3 base = vec3(0.198, 0.192, 0.190);      // the stuff itself, measured in light, not in screen values
uniform vec3 deep = vec3(0.057, 0.033, 0.022);      // down in a furrow
uniform vec3 worn = vec3(1.10, 1.08, 1.07);         // on the crest of a bundle: factor
uniform float strand = 0.40;    // how far light and dark strands differ
uniform float slope = 1.0;      // how deep they lie
uniform float rough = 0.54;
uniform float satin = 1.0;      // the shine across the strands
uniform float gold = 1.0;       // how much light the gold gives: the one value for all of it (NoahLook.Gold)
uniform float level = 1.0;
uniform float heat = 0.0;       // harm: the furrows glow
uniform float cap = 0.90;       // no single lamp, however near, gives him more light than this (a lamp of energy 1 at one metre gives 1)
uniform float sky = 1.0;        // how much of the sky's even light he takes: it has no direction, so too much of it makes plaster of him
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
varying vec3 flow; varying vec3 run; varying vec3 soft; varying vec3 plain; varying vec4 keep;
void vertex() { flow = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz; }
void fragment() {
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
	vec4 m = texture(masks, UV); vec3 n = normalize(NORMAL), t = flow - n * dot(flow, n); t *= inversesqrt(max(dot(t, t), 1e-12)); vec3 b = cross(n, t); vec2 s = (texture(slopes, UV).rg * 2.0 - 1.0) * 0.9 * slope;
	// the joints: a dark groove, on both sides of it a low round rim. Never thinner than a pixel, gone from four metres
	vec3 px = dFdx(VERTEX), py = dFdy(VERTEX), qx = cross(py, n), qy = cross(n, px), jo = texture(joints, UV).rgb, ge = vec3(0.0); float close = 1.0 - smoothstep(1.8, 4.0, -VERTEX.z), det = dot(px, qx), line = 0.0, edge = 0.0; det = sign(det) / max(abs(det), 1e-12);
	for (int i = 0; i < 2; i++) {
		float e = (jo[i] - 0.5) * 0.008, ex = dFdx(e), ey = dFdy(e), wide = max(0.00042, 0.7 * length(vec2(ex, ey))), k = close * (i == 0 ? 1.0 : jo.b) * step(abs(e), 0.0038), fine = min(1.0, 0.0010 / wide), a = abs(e), rim = (a - 0.00135) / 0.00060;
		vec3 g = (qx * ex + qy * ey) * det * sign(e); g *= min(1.0, 1.3 / max(length(g), 1e-6)); line = max(line, exp(-e * e / (wide * wide)) * k * min(1.0, 0.00060 / wide)); edge = max(edge, exp(-rim * rim) * k * fine);
		ge += g * k * fine * (a / 0.00000024 * 0.00042 * exp(-e * e / 0.00000024) - rim / 0.00060 * 0.00030 * exp(-rim * rim) + 0.06 * exp(-a / 0.0016));
	}
	vec3 big = normalize(n - ge * 0.8); soft = normalize(big + (t * s.x + b * s.y) * 0.5); NORMAL = normalize(big + t * s.x + b * s.y); run = normalize(t - NORMAL * dot(t, NORMAL)); plain = n;
	float ao = COLOR.r * COLOR.r, top = m.g, r = (m.r - 0.5) * 2.0; vec3 made = texture(face, UV2).rgb;
	vec3 c = base * mix(vec3(1.0), worn, smoothstep(0.55, 1.0, top)); c *= exp(r * strand * vec3(1.0, 1.05, 1.10));
	c = mix(deep, c, smoothstep(0.0, 0.92, top)); c = mix(c, c * vec3(0.80, 0.74, 0.70), 1.0 - ao); c *= made;
	c *= mix(vec3(1.0), vec3(1.30, 0.92, 0.58), m.b * 0.55); c = mix(c, deep, line * 0.88); c *= 1.0 + 0.20 * edge;
	float ro = clamp(rough - 0.10 * r * m.a + 0.20 * (1.0 - smoothstep(0.0, 0.8, top)) + 0.25 * line, 0.30, 0.92), open = mix(ao, 1.0, 0.45) * mix(0.70, 1.0, smoothstep(0.0, 0.7, top)) * (1.0 - 0.7 * line);
	ALBEDO = c * level; ROUGHNESS = ro; SPECULAR = 0.40; AO = mix(open, 1.0, 0.06) * sky; AO_LIGHT_AFFECT = 0.25; keep = vec4(ro, open, m.a * (0.45 + 0.75 * m.r), smoothstep(0.03, 0.55, made.g) * (1.0 - line) * smoothstep(0.0, 0.8, top));
	vec3 amber = vec3(1.0, 0.40, 0.075); EMISSION = (amber * (1.0 - COLOR.a) * 0.085 + vec3(1.0, 0.44, 0.12) * m.b * m.b * 0.0080 * gold) * level + mix(amber, vec3(1.0, 0.18, 0.02), heat) * heat * m.b * 0.9;
}
float lobe(float r, float nh, float nv, float nl) { float a = r * r, a2 = a * a, k = nh * nh * (a2 - 1.0) + 1.0; return a2 / (k * k) * 0.5 / max(mix(2.0 * nl * nv, nl + nv, a), 0.05); }
void light() {
	vec3 h = normalize(LIGHT + VIEW), N = NORMAL; float face_ = smoothstep(-0.10, 0.22, dot(plain, LIGHT)), nl = dot(N, LIGHT) * face_, sl = dot(soft, LIGHT) * face_, nh = clamp(dot(N, h), 0.0, 1.0), nv = clamp(dot(N, VIEW), 0.02, 1.0), vh = clamp(dot(VIEW, h), 0.0, 1.0), open = keep.y;
	vec3 L = LIGHT_COLOR / PI * ATTENUATION;
	// a lamp at his hip or the sun on his hand must not burn him white: the last third of what a lamp may give comes ever more slowly, and lamps that fall on the same spot share it
	float p = max(L.r, max(L.g, L.b)), knee = cap * 0.66; if (p > knee) { L *= (knee + (cap - knee) * (1.0 - exp((knee - p) / (cap - knee)))) / p; }
	float had = max(DIFFUSE_LIGHT.r, max(DIFFUSE_LIGHT.g, DIFFUSE_LIGHT.b)) / cap; L /= 1.0 + had * had;
	// the edge of a shade is a little soft and a little warm
	vec3 w = vec3(0.16, 0.11, 0.085), f = pow(clamp((vec3(mix(nl, sl, 0.35)) + w) / (1.0 + w), 0.0, 1.0), vec3(1.20)); DIFFUSE_LIGHT += L * f * mix(0.45, 1.0, open);
	if (nl > 0.0) {
		float fr = 0.034 + 0.966 * pow(1.0 - vh, 5.0), x = lobe(keep.x, nh, nv, nl) * fr, al = dot(run, h), across = sqrt(max(1.0 - al * al, 0.0));
		float sheen = (pow(across, 26.0) * 0.050 + pow(across, 120.0) * 0.055) * keep.z * satin * smoothstep(0.0, 0.35, nl);
		SPECULAR_LIGHT += L * (vec3(x) + vec3(1.0, 0.95, 0.90) * sheen) * nl * mix(0.15, 1.0, open) * keep.w * face_ * SPECULAR_AMOUNT * 0.5;
	}
	// a thin light edge against a lamp behind him
	DIFFUSE_LIGHT += L * 0.10 * pow(1.0 - nv, 3.0) * clamp(sl * 0.6 + 0.4, 0.0, 1.0) * open * keep.w * 2.0;
}
