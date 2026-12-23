// Noah's skin: mother of pearl over warm porcelain. Fine strands run along his muscles; they scatter the light into streaks
// and shift from rose to blue to gold as he or the light moves. TANGENT is the way the strands run, not the way the texture lies.
shader_type spatial;
render_mode cull_back, sss_mode_skin;
uniform sampler2D masks : repeat_disable, filter_linear_mipmap_anisotropic;      // strands, broad bands, shade, near a seam
uniform sampler2D slopes : hint_normal, repeat_disable, filter_linear_mipmap_anisotropic;
uniform sampler2D face : source_color, hint_default_white, repeat_disable, filter_linear_mipmap_anisotropic;
uniform vec3 base : source_color = vec3(0.585, 0.540, 0.505);
uniform vec3 deep : source_color = vec3(0.62, 0.40, 0.30);      // what light looks like after a little way inside him
uniform float strand = 0.36;      // how much the strands bend the light
uniform float pearl = 3.0;      // how much of the light the pearl throws back
uniform float along = 0.24;     // width of its shine along the strands, and across them
uniform float across = 0.42;
uniform float hue = 0.72;       // how strong the rose, blue and gold are
uniform float shift = 1.0;      // how fast they change as things turn
uniform float coat = 0.24;
uniform float level = 1.0;
uniform float heat = 0.0;       // harm: the seams glow and the skin beside them warms
uniform float glow = 1.0;       // the light behind his jaw
varying vec3 flow; varying vec3 keep; varying vec3 run;
void vertex() { flow = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz; }
vec3 film(float x) { return 0.5 + 0.5 * cos(6.28318 * (x + vec3(0.00, 0.31, 0.60))); }
void fragment() {
	vec4 m = texture(masks, UV); vec2 s = texture(slopes, UV).rg * 2.0 - 1.0; vec3 n = normalize(NORMAL), t = normalize(flow - n * dot(flow, n)), b = cross(n, t);
	float near = clamp(1.0 - length(VERTEX) * 0.22, 0.25, 1.0);
	NORMAL = normalize(n + (t * s.x + b * s.y) * strand * near); TANGENT = t; BINORMAL = b; run = t;
	float ao = m.b * COLOR.r, band = m.g; keep = vec3(m.r, band, ao);
	vec3 c = base * mix(vec3(0.93, 0.955, 0.99), vec3(1.03, 0.985, 0.94), smoothstep(0.2, 0.8, band)); c *= mix(0.90, 1.05, m.r); c *= texture(face, UV).rgb;
	c = mix(c, c * vec3(0.90, 0.72, 0.60), (1.0 - ao) * 0.65);        // folds are warm, not grey
	float seam = COLOR.g; c *= 1.0 - 0.38 * seam;
	ALBEDO = c * level; ROUGHNESS = mix(0.36, 0.27, m.r); SPECULAR = 0.55; AO = mix(ao, 1.0, 0.1); AO_LIGHT_AFFECT = 0.35; SSS_STRENGTH = 0.16;
	vec3 amber = vec3(1.0, 0.36, 0.055); EMISSION = amber * (1.0 - COLOR.a) * 0.32 * glow * level + mix(amber, vec3(1.0, 0.18, 0.02), heat) * heat * (seam * 0.9 + pow(m.r, 4.0) * 0.05);
}
void light() {
	vec3 h = normalize(LIGHT + VIEW), N = NORMAL, T = normalize(run - N * dot(run, N)), B = cross(N, T); float nl = dot(N, LIGHT), nv = max(dot(N, VIEW), 0.001), nh = max(dot(N, h), 0.0), vh = max(dot(VIEW, h), 0.0);
	vec3 L = LIGHT_COLOR * ATTENUATION; float ao = keep.z;
	// light goes a little way in and comes out warm past the edge of the shade
	float w = 0.26, d = clamp((nl + w) / (1.0 + w), 0.0, 1.0); d *= d; float d0 = clamp(nl, 0.0, 1.0); DIFFUSE_LIGHT += L * (mix(vec3(d0), vec3(d), vec3(1.0, 0.62, 0.45)) ) / PI * mix(0.75, 1.0, ao);
	if (nl > 0.0) {
		// the pearl: a wide lobe, longer across the strands, coloured by how far the light had to go
		float ht = dot(h, T), hb = dot(h, B), rt = along, rb = across, q = ht * ht / (rt * rt) + hb * hb / (rb * rb) + nh * nh, D = 1.0 / (PI * rt * rb * q * q); float vis = 0.25 / mix(nl * nv, 1.0, 0.35);
		vec3 col = film((0.95 * vh + 0.75 * nh) * shift + keep.y * 0.85 + keep.x * 0.30); col = mix(vec3(dot(col, vec3(0.33))), col, hue) * 1.35; float f = pearl * (0.10 + 0.55 * pow(1.0 - vh, 5.0)) * mix(0.35, 1.5, keep.x);
		vec3 s = col * D * vis * f;
		// the coat over it: small, clear and white
		float a = coat * coat, k = nh * nh * (a * a - 1.0) + 1.0; s += vec3(a * a / (PI * k * k)) * vis * (0.045 + 0.95 * pow(1.0 - vh, 5.0)) * 0.9;
		SPECULAR_LIGHT += s * L * nl * mix(0.35, 1.0, ao) * SPECULAR_AMOUNT;
	}
}
