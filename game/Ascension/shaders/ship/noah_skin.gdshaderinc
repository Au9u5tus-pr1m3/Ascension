// Noah's skin. Light goes a little way in and comes out again beside where it fell: so the edge of a shade is soft and warm, fine lines are drawn by the shine and not by the shade, and thin places glow against a lamp.
// Two sheets are his alone (blood, oil, thin places; veins, creases, the soft edge at the silver), one small tile of pores repeats all over him.
// The same text makes two shaders: noah_skin, where light also spreads across the picture (SSS), and noah_skin_fade, which can be faded out. Both in one hang some drivers.
uniform sampler2D masks : repeat_disable, filter_linear_mipmap_anisotropic;      // blood (0.5: none to see), oil, thin places (over 0.25) or a faint cloth under the skin (under it)
uniform sampler2D slopes : hint_normal, repeat_disable, filter_linear_mipmap_anisotropic;
uniform sampler2D joints : hint_default_white, repeat_disable, filter_linear_mipmap_anisotropic;      // how far the next groove is where two parts of him meet: 0.5 in it, 0 and 1 four millimetres away
uniform sampler2D face : source_color, hint_default_white, repeat_disable, filter_linear_mipmap_anisotropic;
uniform sampler2D pores : repeat_enable, filter_linear_mipmap_anisotropic;      // slope, slope, pits, cloth
uniform vec3 base = vec3(0.590, 0.445, 0.385);      // the skin, measured in light, not in screen values
uniform vec3 ruddy = vec3(1.02, 0.60, 0.54);        // what blood makes of it, and its absence: factors
uniform vec3 wan = vec3(0.80, 0.90, 0.98);
uniform vec3 palm = vec3(1.04, 0.94, 0.90);         // palms and soles
uniform vec3 deep = vec3(1.0, 0.30, 0.15);          // the light that comes through him
uniform float tile = 30.0;      // how often the pores fit across the sheet
uniform float pore = 1.15;      // how deep they are
uniform float dull = 0.60;      // roughness where there is no oil, and where there is most
uniform float oily = 0.40;
uniform float shine = 1.0;
uniform float fuzz = 0.055;     // the bloom of fine down against the light
uniform float scatter = 0.30;
uniform float clad = 0.0;       // 1 on the sheet of the body: what would be thin places there is the weave from his hips to his knees, and blood and oil are its strands and bundles
uniform vec3 graphite = vec3(0.082, 0.081, 0.086);
uniform float level = 1.0;
uniform float heat = 0.0;       // harm: the seams glow and the skin beside them warms
uniform float glow = 1.0;       // the light behind his jaw
uniform float cap = 0.90;       // no single lamp, however near, gives him more light than this (a lamp of energy 1 at one metre gives 1)
uniform float sky = 1.0;        // how much of the sky's even light he takes: it has no direction, so too much of it makes plaster of him
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
varying vec3 flow; varying vec4 keep; varying vec3 soft; varying vec3 more; varying float suit; varying vec3 run;
void vertex() { flow = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz; }
void fragment() {
#ifdef FADE
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
#endif
	vec4 m = texture(masks, UV), d = texture(pores, UV * tile); vec3 n = normalize(NORMAL), t = flow - n * dot(flow, n); t *= inversesqrt(max(dot(t, t), 1e-12)); vec3 b = cross(n, t);
	vec2 s = (texture(slopes, UV).rg * 2.0 - 1.0) * 0.4;
	// the pores lie in the sheet's own directions, found from how it runs across the picture
	vec3 px = dFdx(VERTEX), py = dFdy(VERTEX), qx = cross(py, n), qy = cross(n, px); vec2 ux = dFdx(UV), uy = dFdy(UV); vec3 u = qx * ux.x + qy * uy.x, v = qx * ux.y + qy * uy.y; float k = inversesqrt(max(max(dot(u, u), dot(v, v)), 1e-20));
	float over = max(m.b - 0.25, 0.0) / 0.75; suit = clad * smoothstep(0.35, 0.65, over); run = t; float oil = mix(m.g, 0.5, suit), thin = over * (1.0 - clad), weave = max(0.25 - m.b, 0.0) * 4.0, seam = COLOR.g; vec2 g = (d.rg * 2.0 - 1.0) * pore * (0.65 + 0.7 * oil) * (1.0 - suit);
	// a groove no wider than a hair and never thinner than a pixel, in the tone of his own shade; the lower lip catches a little light. From three metres it is gone
	float e = (texture(joints, UV).r - 0.5) * 0.008, ex = dFdx(e), ey = dFdy(e), close = 1.0 - smoothstep(1.3, 3.0, -VERTEX.z), wide = max(0.00026, 0.8 * length(vec2(ex, ey))), line = exp(-e * e / (wide * wide)) * close * 0.00026 / wide;
	vec3 ge = (qx * ex + qy * ey) / max(abs(dot(px, qx)), 1e-12) * sign(dot(px, qx)); float lip = exp(-pow((abs(e) - 0.00060) / 0.00032, 2.0)) * close * clamp(-sign(e) * dot(ge, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz), 0.0, 1.0) * min(1.0, 0.0006 / wide); vec3 dent = ge * e * exp(-e * e / 0.00000042) * 620.0 * close * min(1.0, 0.0006 / wide);
	vec3 big = normalize(n + t * s.x + b * s.y - dent); soft = big; NORMAL = normalize(big + (u * g.x + v * g.y) * k);
	float ao = COLOR.r * COLOR.r, pit = mix(1.0, d.b, 0.70), q = (m.r * 2.0 - 1.0) * (1.0 - suit); vec3 made = texture(face, UV2).rgb;
	vec3 c = base * mix(vec3(1.0), palm, COLOR.b) * (q > 0.0 ? mix(vec3(1.0), ruddy, q) : mix(vec3(1.0), wan, -q)) * made;
	c *= mix(vec3(1.0), vec3(0.86, 0.76, 0.72), (1.0 - d.b) * 1.0);
	c = mix(c, c * vec3(0.76, 0.58, 0.51), 1.0 - ao);        // folds are warm, not grey
	c *= mix(vec3(1.0), vec3(0.58, 0.44, 0.40), seam * 0.8);        // the skin turns down to the silver
	c *= mix(vec3(1.0), vec3(0.42, 0.25, 0.20), line) * (1.0 + 0.20 * lip);
	c = mix(c, graphite * (0.62 + 0.76 * m.r) * (0.80 + 0.40 * m.g) * mix(0.55, 1.0, ao), suit);
	float rough = clamp(mix(dull, oily, oil) + 0.10 * (1.0 - d.b) + 0.25 * line, 0.2, 0.9); rough = mix(rough, 0.72 - 0.12 * m.r, suit); pit = mix(pit, 1.0, suit);
	ALBEDO = c * level; ROUGHNESS = rough; SPECULAR = 0.35; AO = mix(ao, 1.0, 0.1) * sky * (1.0 - 0.6 * line); AO_LIGHT_AFFECT = 0.3; keep = vec4(rough, thin, weave * d.a * close * 0.6, ao * (1.0 - 0.75 * line)); more = vec3(pit, mix(smoothstep(0.03, 0.62, made.g), 0.5, suit), 1.0 - 0.7 * seam);
#ifndef FADE
	SSS_STRENGTH = scatter * (1.0 - line) * (1.0 - seam) * (1.0 - suit);
#endif
	vec3 amber = vec3(1.0, 0.34, 0.045); EMISSION = amber * (1.0 - COLOR.a) * 0.045 * glow * level + mix(amber, vec3(1.0, 0.18, 0.02), heat) * heat * COLOR.g * 0.9;
}
float lobe(float r, float nh, float nv, float nl) { float a = r * r, a2 = a * a, k = nh * nh * (a2 - 1.0) + 1.0; return a2 / (k * k) * 0.5 / max(mix(2.0 * nl * nv, nl + nv, a), 0.05); }
void light() {
	vec3 h = normalize(LIGHT + VIEW), N = NORMAL; float nl = dot(N, LIGHT), sl = dot(soft, LIGHT), nh = clamp(dot(N, h), 0.0, 1.0), nv = clamp(dot(N, VIEW), 0.02, 1.0), vh = clamp(dot(VIEW, h), 0.0, 1.0), ao = keep.w;
	vec3 L = LIGHT_COLOR / PI * ATTENUATION;
	// a lamp at his hip or the sun on his hand must not burn him white: the last third of what a lamp may give comes ever more slowly, and lamps that fall on the same spot share it
	float p = max(L.r, max(L.g, L.b)), knee = cap * 0.66; if (p > knee) { L *= (knee + (cap - knee) * (1.0 - exp((knee - p) / (cap - knee)))) / p; }
	float had = max(DIFFUSE_LIGHT.r, max(DIFFUSE_LIGHT.g, DIFFUSE_LIGHT.b)) / cap; L /= 1.0 + had * had;
	// red light runs furthest under the skin: it knows least of pores and reaches past the edge of the shade. Blue stays where it falls
	vec3 w = mix(vec3(0.31, 0.20, 0.155), vec3(0.06), suit), a = mix(vec3(nl), vec3(sl), mix(vec3(0.92, 0.70, 0.52), vec3(0.2), suit)), f = clamp((a + w) / (1.0 + w), 0.0, 1.0); f = pow(f, vec3(1.46, 1.32, 1.26));
	DIFFUSE_LIGHT += L * f * mix(0.50, 1.0, ao);
	// ears, nostrils and fingers against a lamp
	float through = pow(clamp(dot(VIEW, -normalize(LIGHT + soft * 0.30)), 0.0, 1.0), 3.0) * 1.3 + 0.22 * clamp(0.35 - sl, 0.0, 1.0); DIFFUSE_LIGHT += L * deep * through * keep.y;
	if (nl > 0.0) {
		// two shines: the skin itself, and a thin film of oil on it
		float fr = 0.028 + 0.972 * pow(1.0 - vh, 5.0), r = keep.x, x = mix(lobe(min(r * 1.28, 1.0), nh, nv, nl), lobe(r * 0.78, nh, nv, nl), 0.62) * fr * shine * more.x * more.y * more.z;
		float graze = pow(1.0 - nv, 3.0), cloth = keep.z * graze * 1.1 * (1.0 - suit), al = dot(run, h), fibre = suit * pow(max(1.0 - al * al, 0.0), 14.0) * 0.010;
		SPECULAR_LIGHT += L * (vec3(x) + vec3(0.82, 0.90, 1.0) * cloth + vec3(fibre)) * nl * mix(0.3, 1.0, ao) * SPECULAR_AMOUNT * 0.5;
	}
	DIFFUSE_LIGHT += L * fuzz * pow(1.0 - nv, 2.5) * clamp(sl * 0.6 + 0.4, 0.0, 1.0) * ao * more.y * 3.0;
}
