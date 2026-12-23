// Noah's skin: mother of pearl over warm porcelain. Fine strands run along his muscles; they break the light into short brushed
// glints that turn from lilac and blue to peach as he or the light moves. TANGENT is the way the strands run, not the texture.
shader_type spatial;
render_mode cull_back, sss_mode_skin;
uniform sampler2D masks : repeat_disable, filter_linear_mipmap_anisotropic;      // strands, broad bands, shade, near a seam
uniform sampler2D slopes : hint_normal, repeat_disable, filter_linear_mipmap_anisotropic;
uniform sampler2D face : source_color, hint_default_white, repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec3 base = vec3(0.520, 0.472, 0.448);      // porcelain, measured in light, not in screen values
uniform float strand = 0.10;    // how much the strands bend the light
uniform float pearl = 1.5;      // the wide satin shine of the pearl
uniform float glint = 0.9;      // the short bright streaks in it
uniform float along = 0.22;     // width of the shine along the strands, and across them
uniform float across = 0.40;
uniform float hue = 0.95;       // how strong the lilac, blue and peach are in the shine, and in the body colour
uniform float tone = 0.30;
uniform float shift = 1.0;      // how fast they change as things turn
uniform float coat = 0.20;
uniform float level = 1.0;
uniform float heat = 0.0;       // harm: the seams glow and the skin beside them warms
uniform float glow = 1.0;       // the light behind his jaw
uniform float cap = 0.90;       // no single lamp, however near, gives him more light than this (a lamp of energy 1 at one metre gives 1)
uniform float sky = 1.0;        // how much of the sky's even light he takes: it has no direction, so too much of it makes plaster of him
varying vec3 flow; varying vec3 keep; varying vec3 run;
void vertex() { flow = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz; }
// the colours of a pearl: blue and lilac against peach, a breath of rose, hardly any green
vec3 film(float x, float k) { float a = 6.28318 * x; return vec3(1.0) + k * (cos(a) * vec3(-0.24, -0.06, 0.28) + cos(2.0 * a + 1.1) * vec3(0.13, -0.10, 0.07)); }
void fragment() {
	vec4 m = texture(masks, UV); vec2 s = texture(slopes, UV).rg * 2.0 - 1.0; vec3 n = normalize(NORMAL), t = normalize(flow - n * dot(flow, n)), b = cross(n, t);
	float near = clamp(1.0 - length(VERTEX) * 0.22, 0.25, 1.0); NORMAL = normalize(n + (t * s.x + b * s.y) * strand * near); TANGENT = t; BINORMAL = b; run = t;
	float ao = m.b * COLOR.r, band = m.g; keep = vec3(m.r, band, ao);
	vec3 c = base * film(band * 1.1 + 0.1 + 0.25 * dot(n, VIEW), tone) * mix(0.975, 1.015, m.r) * texture(face, UV).rgb;
	c = mix(c, c * vec3(0.88, 0.70, 0.58), (1.0 - ao) * 0.75);        // folds are warm, not grey
	c *= 1.0 - 0.45 * COLOR.g;
	ALBEDO = c * level; ROUGHNESS = mix(0.40, 0.34, m.r); SPECULAR = 0.5; AO = mix(ao, 1.0, 0.1) * sky; AO_LIGHT_AFFECT = 0.4; SSS_STRENGTH = 0.14;
	vec3 amber = vec3(1.0, 0.34, 0.045); EMISSION = amber * (1.0 - COLOR.a) * 0.55 * glow * level + mix(amber, vec3(1.0, 0.18, 0.02), heat) * heat * (COLOR.g * 0.9 + pow(m.r, 4.0) * 0.05);
}
float lobe(float ht, float hb, float nh, float a, float c) { float q = ht * ht / (a * a) + hb * hb / (c * c) + nh * nh; return 1.0 / (PI * a * c * q * q); }
void light() {
	vec3 h = normalize(LIGHT + VIEW), N = NORMAL, T = normalize(run - N * dot(run, N)), B = cross(N, T); float nl = dot(N, LIGHT), nv = max(dot(N, VIEW), 0.001), nh = max(dot(N, h), 0.0), vh = max(dot(VIEW, h), 0.0);
	vec3 L = LIGHT_COLOR * ATTENUATION; float ao = keep.z;
	// a lamp at his hip or the sun on his hand must not burn the strands away: the last third of what a lamp may give comes ever more slowly, and lamps that fall on the same spot share it
	float p = max(L.r, max(L.g, L.b)) / PI, knee = cap * 0.66; if (p > knee) { L *= (knee + (cap - knee) * (1.0 - exp((knee - p) / (cap - knee)))) / p; }
	float had = max(DIFFUSE_LIGHT.r, max(DIFFUSE_LIGHT.g, DIFFUSE_LIGHT.b)) / cap; L /= 1.0 + had * had;
	// light goes a little way in and comes out warm past the edge of the shade
	float w = 0.26, d = clamp((nl + w) / (1.0 + w), 0.0, 1.0); d *= d; float d0 = clamp(nl, 0.0, 1.0); DIFFUSE_LIGHT += L * mix(vec3(d0), vec3(d), vec3(1.0, 0.62, 0.45)) / PI * mix(0.75, 1.0, ao);
	if (nl > 0.0) {
		float ht = dot(h, T), hb = dot(h, B), vis = 0.25 / mix(nl * nv, 1.0, 0.35), fr = pow(1.0 - vh, 5.0);
		// the satin, in patches, and the glints in it: thin, longer along the strand than across
		float satin = lobe(ht, hb, nh, along, across) * pearl * (0.055 + 0.55 * fr) * mix(0.84, 1.14, keep.x) * mix(0.50, 1.40, keep.y);
		float g = smoothstep(0.50, 0.86, keep.x) * smoothstep(0.34, 0.74, keep.y), fine = lobe(ht, hb, nh, along * 0.55, across * 0.62) * glint * 0.085 * g;
		vec3 col = film((0.95 * vh + 0.75 * nh) * shift + keep.y * 0.85 + keep.x * 0.22, hue); vec3 s = (mix(col, vec3(1.0), 0.25 * nh * nh) * satin + mix(vec3(1.0), col, 0.8) * fine) * vis;
		// the coat over it: small, clear and white
		float a = coat * coat, k = nh * nh * (a * a - 1.0) + 1.0; s += vec3(a * a / (PI * k * k)) * vis * (0.035 + 0.95 * fr) * 0.8;
		SPECULAR_LIGHT += s * L * nl * mix(0.35, 1.0, ao) * SPECULAR_AMOUNT * 2.0;
	}
}
