shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// A vine finding its way. The stem is a finished tube that is only shown as far as it has got; its leaves are instances that unfold as it passes them.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform float clock = 0.0;             // set by the game. A shader that reads the engine's own clock makes every shadow map redraw every frame.
uniform vec3 deep : source_color = vec3(0.030, 0.085, 0.012);
uniform vec3 light : source_color = vec3(0.32, 0.54, 0.07);
uniform vec3 young : source_color = vec3(0.66, 0.42, 0.12);
uniform float grow = 0.0;
uniform bool is_leaf = false;
varying float at_v; varying float fresh; varying float vein; varying float t_v; varying float rnd;
void vertex() {
	vein = COLOR.g;
	if (is_leaf) {
		float a = INSTANCE_CUSTOM.x; float k = smoothstep(a, a + 0.10, grow - 0.015); fresh = 1.0 - smoothstep(a + 0.02, a + 0.22, grow); vec3 p = VERTEX; float fold = (1.0 - k) * 1.3 + 0.08 * sin(clock * 1.1 + INSTANCE_CUSTOM.y * 40.0); p.x *= mix(0.25, 1.0, k); p.z += abs(p.x) * fold; p = hinge(p, -(1.0 - k) * 0.7 + 0.05 * sin(clock * 0.8 + INSTANCE_CUSTOM.y * 23.0)); VERTEX = p * k; NORMAL = normalize(vec3(NORMAL.x, NORMAL.y, NORMAL.z) + vec3(-sign(VERTEX.x) * fold * 0.4, 0.0, 0.0)); at_v = a; t_v = UV.x; rnd = INSTANCE_CUSTOM.y;
	} else {
		float a = UV.y; float r = UV.x * 0.01; float k = smoothstep(grow, grow - 0.10, a) * step(0.001, grow); VERTEX -= NORMAL * r * (1.0 - k); VERTEX += NORMAL * r * 0.18 * sin(a * 700.0) * k; at_v = a; fresh = smoothstep(grow - 0.16, grow - 0.02, a); t_v = 0.0; rnd = 0.5;
	}
}
void fragment() {
	if (!is_leaf && at_v > grow) discard;
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); vec4 m = texture(tex_masks, vec2(at_v * 40.0, t_v * 0.6 + rnd));
	vec3 col = mix(deep, light, clamp(0.22 + t_v * 0.30 + vein * 0.42 + (m.r - 0.5) * 0.3 + (rnd - 0.5) * 0.25, 0.0, 1.0)); col = mix(col, young, fresh * 0.55 + (is_leaf ? 0.0 : 0.25));
	ALBEDO = col; BACKLIGHT = mix(light * vec3(1.35, 1.1, 0.4), young, fresh * 0.4) * (is_leaf ? 1.0 : 0.3); ROUGHNESS = mix(0.44, 0.22, wet) + (m.b - 0.5) * 0.15; SPECULAR = 0.55;
	EMISSION = light * (0.018 + 0.05 * vein) + young * fresh * 0.10 + light * vec3(1.2, 1.0, 0.4) * 0.05 * pow(1.0 - ndv, 3.0);
}
