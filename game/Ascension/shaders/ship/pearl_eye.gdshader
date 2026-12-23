// Noah's eye: one ball. The iris lies a little way down under the clear front, so it moves against the edge as he looks round.
shader_type spatial;
render_mode cull_back;
uniform float radius = 0.0126;
uniform float iris = 0.0066;
uniform float pupil = 0.34;
uniform float alive = 0.05;
uniform float shut = 0.0;       // how far the lids are down: less light gets in
varying vec3 at;
float h1(float x) { return fract(sin(x * 127.1) * 43758.5453); }
float n1(float x) { float i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(h1(i), h1(i + 1.0), f); }
void vertex() { at = VERTEX; }
void fragment() {
	vec3 n = normalize(at), v = normalize((inverse(MODEL_MATRIX) * INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz), r = refract(-v, n, 1.0 / 1.34); float plane = -radius * 0.835, k = (plane - at.z) / min(r.z * -1.0, -0.05) * -1.0;
	vec2 q = at.xy + r.xy * abs((at.z - plane) / max(abs(r.z), 0.08)); bool front = at.z < -radius * 0.80; float rad = length(front ? q : at.xy) / iris, ang = atan(q.y, q.x) / TAU + 0.5;
	// fibres: fine and coarse, wavering as they run out
	float w = 0.35 * sin(rad * 9.0 + ang * 25.0) * 0.02, f = n1((ang + w) * 150.0) * 0.55 + n1((ang - w) * 61.0 + 7.0) * 0.45, knots = n1(ang * 34.0 + rad * 6.0) ; float ring = smoothstep(pupil, pupil + 0.20, rad) * (1.0 - smoothstep(pupil + 0.22, pupil + 0.42, rad));
	vec3 c = mix(vec3(0.30, 0.085, 0.012), vec3(0.86, 0.36, 0.045), pow(f, 1.4)); c = mix(c, vec3(1.0, 0.60, 0.13), ring * (0.35 + 0.65 * f)); c *= 0.72 + 0.5 * knots; c *= 1.0 - 0.90 * smoothstep(0.72, 1.0, rad); c *= smoothstep(pupil - 0.03, pupil + 0.05, rad);
	float white = smoothstep(0.97, 1.06, rad); vec3 sc = vec3(0.56, 0.52, 0.49) * mix(vec3(1.0), vec3(0.86, 0.60, 0.52), smoothstep(0.55, 0.98, length(at.xy) / radius));
	float lid = mix(0.34, 1.0, smoothstep(0.0062, 0.0008, at.y)) * smoothstep(0.0125, 0.0085, abs(at.x)); c = mix(c * 0.95, sc, white) * lid * (1.0 - shut);
	ALBEDO = c; ROUGHNESS = front ? 0.045 : 0.16; SPECULAR = 0.62; EMISSION = mix(c, vec3(0.0), white) * alive * lid; AO = lid; AO_LIGHT_AFFECT = 0.5;
}
