shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_disabled;
// Sheer cloth: hangs in folds, moves in the draught, lets most of the light through.
uniform float clock = 0.0; uniform float folds = 9.0; uniform float depth = 0.055; uniform float wind = 0.5; uniform float seed = 0.0; uniform float cover = 0.72;
uniform vec3 tint : source_color = vec3(0.86, 0.78, 0.66); uniform vec3 through : source_color = vec3(1.0, 0.78, 0.52);
uniform float glow = 0.0; uniform float glow_low = 0.55;
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
varying vec2 q; varying float fold;
vec3 hang(vec2 u) {
	float d = u.y; float n = textureLod(noise, vec2(u.x * 0.35 + seed, d * 0.10 + clock * 0.030), 0.0).r - 0.5; float n2 = textureLod(noise, vec2(u.x * 0.9 + seed * 2.0, clock * 0.055 - d * 0.25), 0.0).r - 0.5;
	float ph = u.x * folds * 6.2832 + n * 3.2 * d + seed * 9.0; fold = sin(ph) + 0.35 * sin(ph * 2.3 + 1.0);
	float z = fold * depth * (0.55 + 0.75 * d); z += wind * d * d * (0.55 * n + 0.38 * sin(clock * 0.9 + u.x * 2.6 + seed) * 0.5 + 0.5 * max(0.0, sin(clock * 0.55 + seed * 3.0)) * 0.6 + 0.35 * n2);
	return vec3(cos(ph) * depth * 0.45 * (0.5 + d) + wind * d * d * 0.10 * n2, wind * d * d * -0.05 * abs(n), z);
}
void vertex() {
	q = UV; vec3 o = hang(UV); vec3 ox = hang(UV + vec2(0.004, 0.0)), oy = hang(UV + vec2(0.0, 0.01)); fold = 0.0; vec3 o0 = hang(UV);
	vec3 tx = vec3(0.004 * MODEL_MATRIX[0][0] + ox.x - o.x, ox.y - o.y, ox.z - o.z), ty = vec3(oy.x - o.x, -0.01 * 3.4 + oy.y - o.y, oy.z - o.z);
	VERTEX += o0 / vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); NORMAL = normalize(cross(ty, tx));
}
void fragment() {
	float weave = texture(noise, q * vec2(7.0, 11.0)).a; float side = 1.0 - abs(dot(normalize(NORMAL), VIEW));
	float a = clamp(cover * (0.72 + 0.25 * weave) + side * 0.55, 0.0, 1.0); float n = fract(52.9829189 * fract(dot(FRAGCOORD.xy + fract(clock * 24.0) * 5.588238 * 17.0, vec2(0.06711056, 0.00583715))));
	if (a < n) discard;
	ALBEDO = tint * (0.8 + 0.2 * weave); ROUGHNESS = 0.95; BACKLIGHT = through * (1.0 - 0.45 * side);
	EMISSION = through * glow * (1.0 - 0.72 * side) * (0.50 + 0.65 * weave) * mix(1.0, glow_low, smoothstep(0.25, 1.0, q.y)) * (0.72 + 0.5 * texture(noise, q * vec2(0.8, 0.35) + clock * 0.006).r);
}
