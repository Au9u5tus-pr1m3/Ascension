shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
#include "res://shaders/prologue/card.gdshaderinc"
// INSTANCE_CUSTOM: phase, seed, -, size
uniform float height = 3.0; uniform float width = 1.6; uniform float spread = 1.4; uniform float speed = 0.9; uniform float energy = 6.0;
varying float life; varying float sd;
void vertex() {
	life = fract(INSTANCE_CUSTOM.x + clock * speed * (0.7 + 0.6 * INSTANCE_CUSTOM.y)); sd = INSTANCE_CUSTOM.y; float a = sd * 39.0; vec3 b = (MODEL_MATRIX * vec4(cos(a) * spread * hh(sd + 2.0), 0.0, sin(a) * spread * 0.7 * hh(sd + 5.0), 1.0)).xyz;
	vec3 p = b + vec3(0.35 * sin(clock * 3.0 + a) * life, height * life * (0.55 + 0.45 * INSTANCE_CUSTOM.w), 0.2 * cos(clock * 2.3 + a) * life); float s = width * INSTANCE_CUSTOM.w * (1.0 - 0.55 * life) * (0.5 + 1.2 * smoothstep(0.0, 0.25, life)); vec3 r = INV_VIEW_MATRIX[0].xyz;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(p + r * VERTEX.x * s + vec3(0.0, 1.0, 0.0) * VERTEX.y * s * 1.7, 1.0)).xyz;
}
void fragment() {
	vec2 u = UV * 2.0 - 1.0; vec2 w = texture(noise, UV * vec2(0.5, 0.35) + vec2(sd * 5.0, clock * 0.55 + sd)).rg - 0.5; float n = texture(noise, UV * vec2(0.7, 0.4) + w * 0.18 + vec2(sd * 3.0, clock * 0.8)).b; float sh = 1.0 - length(vec2(u.x * (1.15 + 0.6 * (1.0 - UV.y)), u.y * 0.95) + w * 0.65); float d = smoothstep(0.0, 0.62, sh * 1.35 - (1.0 - n) * 1.25);
	d *= smoothstep(0.0, 0.30, UV.y) * smoothstep(1.0, 0.80, UV.y) * smoothstep(0.0, 0.20, UV.x) * smoothstep(1.0, 0.80, UV.x); float heat = clamp(d * (1.15 - life * 0.9), 0.0, 1.0); vec3 c = mix(vec3(0.42, 0.028, 0.003), vec3(1.0, 0.24, 0.022), smoothstep(0.05, 0.50, heat)); c = mix(c, vec3(1.0, 0.56, 0.16), smoothstep(0.55, 1.0, heat));
	ALBEDO = c * energy * (0.35 + 0.9 * heat); ALPHA = clamp(smoothstep(0.06, 0.70, heat) * 0.72 * smoothstep(1.0, 0.70, life) * soften(SCREEN_UV, VERTEX.z, 0.4, INV_PROJECTION_MATRIX), 0.0, 1.0);
}
