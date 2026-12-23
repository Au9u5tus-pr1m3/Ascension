shader_type spatial;
render_mode cull_disabled, specular_disabled;
// Hair as fibres: light runs along the strand, and comes through it when it stands behind. TANGENT lies along the hair, UV.y runs to the tip.
uniform vec3 tint : source_color = vec3(0.055, 0.032, 0.019);
uniform vec3 through : source_color = vec3(1.0, 0.86, 0.70);
uniform float shine = 1.0;
uniform float glow = 0.0;
uniform vec3 glow_color : source_color = vec3(1.0);
uniform float clock = 0.0;
uniform float wind = 0.0;
varying float one; varying vec3 strand; varying vec3 along;
void vertex() {
	float k = UV.y * UV.y; one = COLOR.a; vec3 o = vec3(sin(clock * 1.3 + VERTEX.y * 9.0 + one * 5.0), 0.2 * sin(clock * 2.3 + VERTEX.x * 40.0), sin(clock * 1.1 + VERTEX.y * 11.0 + one * 4.0)); VERTEX += o * 0.0045 * wind * k;
	strand = (MODELVIEW_MATRIX * vec4(TANGENT, 0.0)).xyz;
}
void fragment() {
	along = strand / max(length(strand), 1e-5); float edge = 1.0 - abs(UV.x * 2.0 - 1.0); NORMAL = normalize(NORMAL + along * (one - 0.5) * 0.25);
	ALBEDO = tint * (0.65 + 0.7 * one) * (0.72 + 0.28 * edge) * mix(0.7, 1.15, UV.y); ROUGHNESS = 0.5; EMISSION = glow_color * glow * (0.3 + UV.y);
}
void light() {
	vec3 T = normalize(along + NORMAL * (one - 0.5) * 0.16); float tl = dot(T, LIGHT), tv = dot(T, VIEW), sl = sqrt(max(0.0, 1.0 - tl * tl)), sv = sqrt(max(0.0, 1.0 - tv * tv));
	float nl = dot(NORMAL, LIGHT), wrap = clamp(nl * 0.6 + 0.4, 0.0, 1.0); vec3 c = clamp(LIGHT_COLOR * ATTENUATION / PI, vec3(0.0), vec3(40.0)); if (!(c.r + c.g + c.b >= 0.0)) { c = vec3(0.0); }
	DIFFUSE_LIGHT += c * sl * wrap * wrap;
	float a = sl * sv - tl * tv, b = sl * sv - (tl - 0.14) * tv, facing = smoothstep(-0.1, 0.6, nl); // two gleams: one white and narrow, one the colour of the hair
	vec3 s = (vec3(0.030) * pow(max(a, 0.0), 120.0) + ALBEDO * 0.9 * pow(max(b, 0.0), 30.0)) * facing * shine;
	float back = clamp(-dot(VIEW, LIGHT), 0.0, 1.0); s += through * (ALBEDO * 1.7 + 0.004) * pow(back, 6.0) * sl;
	SPECULAR_LIGHT += c * s;
}
