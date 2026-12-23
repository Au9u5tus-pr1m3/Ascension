// Noah's eye: one ball. The iris lies a little way down under the clear front, so it moves against the edge as he looks round.
// Grey-brown at the rim, amber only near the pupil and in the lower half, where the front gathers the light. The rest of the ball is never white: it lies in the shade of lid and lashes.
shader_type spatial;
render_mode cull_back;
uniform float radius = 0.0144;
uniform float iris = 0.0062;
uniform float pupil = 0.33;
uniform float alive = 0.012;
uniform float shut = 0.0;       // how far the lids are down: less light gets in
uniform float veil = 0.0;       // faded out in fine grain, when the camera has to come close to his head
varying vec3 at;
float h1(float x) { return fract(sin(x * 127.1) * 43758.5453); }
float n1(float x) { float i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(h1(i), h1(i + 1.0), f); }
void vertex() { at = VERTEX; }
void fragment() {
	if (veil > 0.0 && !IN_SHADOW_PASS && veil > fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * mod(floor(TIME * 60.0), 64.0), vec2(0.06711056, 0.00583715))))) { discard; }
	vec3 n = normalize(at), v = normalize((inverse(MODEL_MATRIX) * INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz), r = refract(-v, n, 1.0 / 1.34); float plane = -radius * 0.885;
	vec2 q = at.xy + r.xy * abs((at.z - plane) / max(abs(r.z), 0.08)); bool front = at.z < -radius * 0.86; float rad = length(front ? q : at.xy) / iris, ang = atan(q.y, q.x) / TAU + 0.5, up = q.y / iris;
	// fibres: fine and coarse, wavering as they run out
	float w = 0.35 * sin(rad * 9.0 + ang * 25.0) * 0.02, f = n1((ang + w) * 130.0) * 0.55 + n1((ang - w) * 53.0 + 7.0) * 0.45;
	vec3 c = mix(vec3(0.075, 0.056, 0.042), vec3(0.155, 0.118, 0.088), f); float amber = smoothstep(0.92, 0.46, rad) * mix(0.12, 1.0, smoothstep(0.55, -0.45, up)) * (0.40 + 0.75 * f);
	c = mix(c, vec3(0.45, 0.190, 0.036), clamp(amber, 0.0, 1.0)) + vec3(0.21, 0.10, 0.025) * pow(clamp(amber, 0.0, 1.0), 3.0) * smoothstep(0.1, -0.7, up);
	c *= mix(1.0, 0.42, smoothstep(0.80, 1.02, rad)); c *= smoothstep(pupil - 0.03, pupil + 0.06, rad);
	float white = smoothstep(0.96, 1.08, rad); vec3 sc = vec3(0.300, 0.258, 0.234) * mix(vec3(1.0), vec3(0.80, 0.62, 0.56), smoothstep(0.55, 1.0, length(at.xy) / radius));
	float lid = mix(0.34, 1.0, smoothstep(0.0040, -0.0012, at.y)) * mix(0.80, 1.0, smoothstep(0.0140, 0.0100, abs(at.x))) * mix(0.60, 1.0, smoothstep(-0.0058, -0.0036, at.y));      // the shade of the upper lid and its lashes, and a little of the lower
	c = mix(c, sc, white) * lid * (1.0 - shut);
	ALBEDO = c; ROUGHNESS = front ? 0.10 : 0.24; SPECULAR = 0.5; EMISSION = mix(c, vec3(0.0), white) * alive * lid; AO = lid; AO_LIGHT_AFFECT = 0.35;
}
// one small clean spark from each lamp, however large the lamp is
void light() {
	float nl = clamp(dot(NORMAL, LIGHT), 0.0, 1.0), nh = max(dot(NORMAL, normalize(LIGHT + VIEW)), 0.0); vec3 L = LIGHT_COLOR * ATTENUATION; float p = max(L.r, max(L.g, L.b)) / PI; L *= p > 0.6 ? (0.6 + 0.3 * (1.0 - exp((0.6 - p) / 0.3))) / p : 1.0;
	DIFFUSE_LIGHT += L * nl / PI; SPECULAR_LIGHT += L * nl * min(pow(nh, 2600.0) * 14.0 + pow(nh, 90.0) * 0.05, 5.0);
}
