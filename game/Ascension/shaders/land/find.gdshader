shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Things worth kneeling for. What is alive glows from within on a slow beat; what is dead does not; what is dangerous is a little too bright and never keeps time.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform int nature = 0; uniform int form = 0; uniform float beat = 0.0; uniform float read = 0.0; uniform float gone = 0.0; uniform float puls_ = 0.5; uniform float answer = 0.0; varying vec4 c; varying float puls; varying vec3 own;
// a normal turned by a relief. Seen exactly from its edge a face has none: then it keeps its own, or the pixel burns white
vec3 bent(vec3 n, vec3 to) { float l = length(to); return l > 1e-14 ? to / l : n; }
void vertex() {
	vec3 base = NODE_POSITION_WORLD; c = COLOR; vec3 v = VERTEX; own = (inverse(MODEL_MATRIX) * vec4(VERTEX, 1.0)).xyz * length(MODEL_MATRIX[0].xyz); float t = land_clock; puls = clamp(puls_ + 0.12 * sin(t * 1.7 + COLOR.g * 9.0), 0.0, 1.0);
	float near = ease(4.5, 1.4, length(land_feet.xyz - base)) * land_feet.w; if (form == 5) { v.y -= COLOR.r * near * 0.9; v.xz += normalize(land_feet.xz - base.xz + 0.001) * COLOR.r * near * 0.35; } if (form == 1) v.y += sin(length(v.xz - base.xz) * 9.0 - t * 1.4) * 0.012 * COLOR.b * (1.0 + near * 2.0); if (form == 4) { v += NORMAL * sin(UV.y * 9.0 - t * 5.0) * 0.006; v.y += sin(t * 0.9 + UV.y * 3.0) * 0.004; } if (form == 7) v += vec3(sin(t * 0.7 + COLOR.g * 40.0), sin(t * 0.9 + COLOR.g * 23.0), cos(t * 0.6 + COLOR.g * 31.0)) * 0.018 * COLOR.r * 5.0;
	// shells open together on the beat and are shut while they rest; old ones gape or do not
	if (form == 2) v.y += step(1.0, UV.y) * (UV.y - 1.0) * (nature == 1 ? 0.75 * step(0.55, fract(COLOR.g * 7.31)) : puls) * 0.060 * length(MODEL_MATRIX[1].xyz);
	v = blown(v, base, COLOR.r * 0.6, 1.0, COLOR.g + beat); VERTEX = mix(v, base + (v - base) * vec3(0.05, 0.02, 0.05), ease(0.1, 1.0, gone)); pos = VERTEX;
}
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD); vec4 n = texture(noise4, UV * vec2(2.0, 1.4) + beat), m = texture(noise4, pos.xz / 0.6); float live = nature == 1 ? 0.0 : 1.0, hot = nature == 2 ? 1.0 : 0.0, heart = step(1.9, UV.y); vec3 col = hue(0.35 + 0.45 * n.r, 0.10 + 0.35 * c.b * n.g), glow = vec3(0.36, 0.60, 0.075), warm = vec3(0.80, 0.70, 0.12);
	if (form == 7) { vec3 V = normalize(CAMERA_POSITION_WORLD - pos); float f = 1.0 - abs(dot(normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz), V)); col = mix(vec3(0.33, 0.30, 0.25), hue(0.9, 0.35), 0.35 * live); }
	if (form == 6) { vec3 V = VIEW; float f = pow(max(1.0 - abs(dot(NORMAL, V)), 0.0), 2.0); col = mix(vec3(0.30, 0.34, 0.36), vec3(0.62, 0.66, 0.66), f); }
	if (form == 0) col = mix(col, vec3(0.42, 0.38, 0.24), 0.45 * ease(0.3, 0.8, n.g)); if (form == 3 && UV.y < 3.9 && heart > 0.5) col = vec3(0.24, 0.16, 0.05);
	col = mix(mix(vec3(0.34, 0.30, 0.23), vec3(0.20, 0.175, 0.14), n.r), col, live); col = mix(col, col * vec3(1.35, 1.15, 0.6), hot * 0.6); float in_ = heart > 0.5 ? 1.0 : c.b * ease(0.25, 0.9, n.b * 0.6 + c.a * 0.5); EMISSION = mix(glow, warm, hot * 0.7 + 0.25 * n.g) * live * in_ * puls * mix(0.34, 1.5, heart) * mix(1.0, 1.7, hot);
	if (live < 0.5) { // old and dead: pitted, streaked, with a crust on it that has nothing to do with it any more
		vec4 a1 = texture(noise4, pos.xz * 1.15 + pos.y * 0.83), a2 = texture(noise4, vec2(pos.x + pos.z * 0.7, pos.y) * 4.1), a3 = texture(noise4, vec2(pos.z - pos.x * 0.4, pos.y * 1.3) * 11.0); float h = a1.r * 0.50 + a2.g * 0.32 + a3.b * 0.18, pit = ease(0.60, 0.72, a2.r * 0.7 + a3.g * 0.3), scab = ease(0.50, 0.62, a1.g * 0.7 + a2.b * 0.3);
		col *= 0.45 + 1.15 * h; col *= 1.0 - 0.62 * pit; col = mix(col, vec3(0.42, 0.40, 0.35) * (0.6 + 0.6 * a3.r), scab * 0.55); h = h * 0.6 - pit * 0.35 + scab * 0.25; vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1), kk = 0.030 * ease(9.0, 1.5, dist); NORMAL = bent(NORMAL, abs(det) * NORMAL - sign(det) * kk * (dFdx(h) * r1 + dFdy(h) * r2)); }
	if (live > 0.5 && form != 7) { // alive: small cells under a wet skin, and veins that carry the beat outwards
		vec3 q = own * (form == 0 ? 1.8 : 1.0) + beat; float f = ease(7.0, 1.2, dist); vec2 a = vec2(q.x + q.y * 0.6, q.z - q.y * 0.5); vec4 b1 = texture(noise4, a * 0.62), b2 = texture(noise4, a * 2.7 + b1.rg * 0.10), b3 = texture(noise4, vec2(a.y - a.x * 0.3, a.x) * 9.5); float v1 = ease(0.055, 0.004, abs(b1.g - 0.5)), v2 = ease(0.060, 0.006, abs(b2.g - 0.5)) * 0.6, vein = max(v1, v2), cell = b3.b * 0.6 + b3.r * 0.4, h = b1.r * 0.25 + b2.r * 0.30 + cell * 0.18 + vein * 0.22;
		col *= mix(1.0, (0.42 + 0.95 * b2.b) * (0.70 + 0.60 * cell), 0.55 + 0.45 * f); col = mix(col, col * vec3(0.40, 0.52, 0.34), vein * 0.75); col = mix(col, vec3(0.20, 0.13, 0.030), ease(0.60, 0.78, b1.b * 0.7 + b2.a * 0.3) * 0.40); EMISSION *= 0.55 + 1.6 * vein * (0.55 + 0.45 * sin(land_clock * 2.2 - length(own.xz) * 11.0)) + 0.35 * cell;
		if (form == 1) { float rag = UV.y + (b3.r - 0.5) * 0.10 + (b2.g - 0.5) * 0.10; if (rag > 0.99) discard; float rim = ease(0.80, 0.97, rag); col = mix(col * 0.72, vec3(0.075, 0.050, 0.014), rim * 0.80); h += rim * 0.35; EMISSION *= 1.0 - 0.8 * rim; float hole = ease(0.70, 0.76, b1.a * 0.6 + b2.r * 0.4); col = mix(col, vec3(0.055, 0.075, 0.012), hole * 0.8); h -= hole * 0.35; }
		vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); NORMAL = bent(NORMAL, abs(det) * NORMAL - sign(det) * 0.022 * f * (dFdx(h) * r1 + dFdy(h) * r2)); }
	float shine = 0.0;
	if (form == 2 || form == 3 && UV.y < 1.0) { // made by something: ribs and a ring for every season on a shell, fibres on a husk
		float f = ease(8.0, 1.0, dist), h; if (form == 2) {
			float A = UV.x * 2.0 - 1.0, q = fract(UV.y) / 0.98, rb = 0.5 + 0.5 * cos(A * 26.7), fr = 0.5 + 0.5 * cos(A * 106.8 + n.g * 2.0), gr = q * 12.0 + n.r * 1.4 + 0.25 * rb, ring = ease(0.72, 0.96, fract(gr)), band = fract(floor(gr) * 0.618 + 0.2);
			if (!FRONT_FACING) { EMISSION *= 0.35; col *= (0.42 + 0.86 * rb) * mix(1.0, 0.76 + 0.44 * fr, f) * (1.0 - 0.50 * ring) * (0.74 + 0.52 * band); col = mix(col, mix(vec3(0.46, 0.43, 0.35), vec3(0.42, 0.46, 0.22), live), ease(0.45, 1.0, rb) * ease(0.25, 0.8, q) * (0.20 + 0.35 * m.g) + 0.55 * ease(0.90, 0.985, q)); h = rb * 0.55 + fr * 0.09 - ring * 0.30; shine = 0.16; }
			else { col = mix(vec3(0.42, 0.40, 0.34), vec3(0.36, 0.44, 0.24), live * n.b) * (0.55 + 0.45 * q) * (0.92 + 0.10 * rb); h = rb * 0.18 - ring * 0.05; shine = 0.26; EMISSION = glow * live * puls * mix(1.0, 1.5, hot) * (0.10 + 1.1 * pow(max(1.0 - q, 0.0), 1.5)) * (0.6 + 0.8 * n.b); }
		} else { float rd = 0.5 + 0.5 * cos(UV.x * TAU * 9.0), fb = texture(noise4, vec2(UV.x * 6.0, UV.y * 0.30 + beat)).g * 0.55 + texture(noise4, vec2(UV.x * 21.0, UV.y * 0.75 + beat)).r * 0.45, fi = ease(0.32, 0.68, fb); col *= (0.50 + 0.66 * rd) * mix(1.0, 0.56 + 0.86 * fi, 0.4 + 0.6 * f); col = mix(col, vec3(0.30, 0.22, 0.09), 0.45 * ease(0.62, 0.40, fb) * (1.0 - rd)); h = rd * 0.45 + fi * 0.40; }
		vec3 dx = dFdx(VERTEX), dy = dFdy(VERTEX), r1 = cross(dy, NORMAL), r2 = cross(NORMAL, dx); float det = dot(dx, r1); NORMAL = bent(NORMAL, abs(det) * NORMAL - sign(det) * 0.010 * f * (dFdx(h) * r1 + dFdy(h) * r2)); }
	if (form == 3 && UV.y > 2.9) EMISSION *= 0.20 + 0.35 * ease(0.3, 0.7, n.g);   // the inside of the husk only takes the light of its seeds
	float edge = pow(max(1.0 - abs(dot(NORMAL, VIEW)), 0.0), 3.0); EMISSION += vec3(1.0, 0.56, 0.16) * (answer * (0.25 + 2.2 * edge)) + vec3(1.0, 0.56, 0.16) * read * edge * (0.9 + 0.5 * sin(pos.y * 90.0 - land_clock * 5.0)); soft_ = 0.35; glow_through = mix(vec3(0.24, 0.40, 0.04), vec3(0.62, 0.52, 0.09), n.g) * c.b * 0.8 * live; float wet = form == 1 ? 1.0 : 0.0; lit = star_on(pos, dist);
	ALBEDO = col * (0.45 + 0.55 * c.a); ROUGHNESS = mix(0.42, 0.12, wet) + (form == 6 ? -0.25 : 0.0) - shine; SPECULAR = 0.5; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = open_sky(pos) * (0.45 + 0.55 * c.a); FOG = air_to(pos, CAMERA_POSITION_WORLD);
	float seen = form == 4 ? 0.42 + 0.5 * edge : 1.0; ALPHA = seen * (1.0 - ease(0.5, 1.0, gone)); ALPHA_HASH_SCALE = 1.0;
}
