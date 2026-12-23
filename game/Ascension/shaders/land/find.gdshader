shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Things worth kneeling for. What is alive glows from within on a slow beat; what is dead does not; what is dangerous is a little too bright and never keeps time.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
uniform int nature = 0; uniform int form = 0; uniform float beat = 0.0; uniform float read = 0.0; uniform float gone = 0.0; uniform float puls_ = 0.5; uniform float answer = 0.0; varying vec4 c; varying float puls;
void vertex() {
	vec3 base = NODE_POSITION_WORLD; c = COLOR; vec3 v = VERTEX; float t = land_clock; puls = clamp(puls_ + 0.12 * sin(t * 1.7 + COLOR.g * 9.0), 0.0, 1.0);
	float near = ease(4.5, 1.4, length(land_feet.xyz - base)) * land_feet.w; if (form == 5) { v.y -= COLOR.r * near * 0.9; v.xz += normalize(land_feet.xz - base.xz + 0.001) * COLOR.r * near * 0.35; } if (form == 1) v.y += sin(length(v.xz - base.xz) * 9.0 - t * 1.4) * 0.012 * COLOR.b * (1.0 + near * 2.0); if (form == 4) { v += NORMAL * sin(UV.y * 9.0 - t * 5.0) * 0.006; v.y += sin(t * 0.9 + UV.y * 3.0) * 0.004; } if (form == 7) v += vec3(sin(t * 0.7 + COLOR.g * 40.0), sin(t * 0.9 + COLOR.g * 23.0), cos(t * 0.6 + COLOR.g * 31.0)) * 0.018 * COLOR.r * 5.0;
	v = blown(v, base, COLOR.r * 0.6, 1.0, COLOR.g + beat); VERTEX = mix(v, base + (v - base) * vec3(0.05, 0.02, 0.05), ease(0.1, 1.0, gone)); pos = VERTEX;
}
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD); vec4 n = texture(noise4, UV * vec2(2.0, 1.4) + beat), m = texture(noise4, pos.xz / 0.6); float live = nature == 1 ? 0.0 : 1.0, hot = nature == 2 ? 1.0 : 0.0, heart = step(1.9, UV.y); vec3 col = hue(0.35 + 0.45 * n.r, 0.10 + 0.35 * c.b * n.g), glow = vec3(0.36, 0.60, 0.075), warm = vec3(0.80, 0.70, 0.12);
	if (form == 7) { vec3 V = normalize(CAMERA_POSITION_WORLD - pos); float f = 1.0 - abs(dot(normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz), V)); col = mix(vec3(0.33, 0.30, 0.25), hue(0.9, 0.35), 0.35 * live); }
	if (form == 6) { vec3 V = VIEW; float f = pow(1.0 - abs(dot(NORMAL, V)), 2.0); col = mix(vec3(0.30, 0.34, 0.36), vec3(0.62, 0.66, 0.66), f); }
	if (form == 0) col = mix(col, vec3(0.42, 0.38, 0.24), 0.45 * ease(0.3, 0.8, n.g)); if (form == 3 && UV.y < 3.9 && heart > 0.5) col = vec3(0.24, 0.16, 0.05);
	col = mix(mix(vec3(0.34, 0.30, 0.23), vec3(0.20, 0.175, 0.14), n.r), col, live); col = mix(col, col * vec3(1.35, 1.15, 0.6), hot * 0.6); float in_ = heart > 0.5 ? 1.0 : c.b * ease(0.25, 0.9, n.b * 0.6 + c.a * 0.5); EMISSION = mix(glow, warm, hot * 0.7 + 0.25 * n.g) * live * in_ * puls * mix(0.34, 1.5, heart) * mix(1.0, 1.7, hot);
	float edge = pow(1.0 - abs(dot(NORMAL, VIEW)), 3.0); EMISSION += vec3(1.0, 0.56, 0.16) * (answer * (0.25 + 2.2 * edge)) + vec3(1.0, 0.56, 0.16) * read * edge * (0.9 + 0.5 * sin(pos.y * 90.0 - land_clock * 5.0)); soft_ = 0.35; glow_through = mix(vec3(0.24, 0.40, 0.04), vec3(0.62, 0.52, 0.09), n.g) * c.b * 0.8 * live; float wet = form == 1 ? 1.0 : 0.0; lit = star_on(pos, dist);
	ALBEDO = col * (0.45 + 0.55 * c.a); ROUGHNESS = mix(0.42, 0.12, wet) + (form == 6 ? -0.25 : 0.0); SPECULAR = 0.5; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = open_sky(pos) * (0.45 + 0.55 * c.a); FOG = air_to(pos, CAMERA_POSITION_WORLD);
	float seen = form == 4 ? 0.42 + 0.5 * edge : 1.0; ALPHA = seen * (1.0 - ease(0.5, 1.0, gone)); ALPHA_HASH_SCALE = 1.0;
}
