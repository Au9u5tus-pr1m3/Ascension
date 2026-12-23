shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://shaders/prologue/card.gdshaderinc"
// Smoke and steam: every instance is one puff that travels a path and is reborn. INSTANCE_CUSTOM: phase, seed, lane, size.
uniform vec3 rise = vec3(0.0, 20.0, 0.0); uniform vec3 drift = vec3(10.0, 0.0, 0.0); uniform float spread0 = 1.0; uniform float spread1 = 6.0; uniform float size0 = 2.0; uniform float size1 = 9.0; uniform float speed = 0.05; uniform float curl = 1.0;
uniform vec3 lit : source_color = vec3(1.0, 0.7, 0.5); uniform vec3 dark : source_color = vec3(0.1, 0.08, 0.08); uniform vec3 light_dir = vec3(1.0, 0.5, 0.0); uniform float opacity = 0.5; uniform vec3 under : source_color = vec3(0.0); uniform float under_reach = 0.3; uniform float energy = 1.0; uniform float soft = 1.5; uniform float power = 1.0;
varying float life; varying float sd; varying vec3 right_w; varying vec3 up_w; varying float turn;
void vertex() {
	life = fract(INSTANCE_CUSTOM.x + clock * speed); sd = INSTANCE_CUSTOM.y; float s = mix(size0, size1, pow(life, 0.7)) * INSTANCE_CUSTOM.w; float a = sd * 6.2832; float sp = mix(spread0, spread1, life);
	vec3 p = rise * pow(life, power) + drift * life * life + vec3(cos(a), 0.0, sin(a)) * sp * hh(sd * 3.0 + 1.0) + curl * vec3(sin(life * 9.0 + a), 0.4 * sin(life * 7.0 + a * 2.0), cos(life * 8.0 + a)) * life; p += (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	right_w = INV_VIEW_MATRIX[0].xyz; up_w = INV_VIEW_MATRIX[1].xyz; turn = (sd - 0.5) * 3.0 + life * (hh(sd * 9.0) - 0.5) * 1.6; vec2 v = VERTEX.xy; float c = cos(turn), n = sin(turn); v = mat2(vec2(c, n), vec2(-n, c)) * v;
	VERTEX = (inverse(MODEL_MATRIX) * vec4(p + (right_w * v.x + up_w * v.y) * s, 1.0)).xyz;
}
void fragment() {
	vec2 u = UV * 2.0 - 1.0; float r = length(u); vec2 w = (texture(noise, UV * 0.55 + sd * 3.7 + life * 0.05).rg - 0.5); float n = texture(noise, UV * 0.62 + sd * 7.1 + w * 0.22 - vec2(0.0, clock * 0.01)).b * 0.65 + texture(noise, UV * 1.5 + sd * 2.3 + w * 0.3).b * 0.35;
	float d = clamp((1.0 - r * r) * 1.25 - (1.0 - n) * (0.75 + 0.5 * life), 0.0, 1.0); d = smoothstep(0.0, 0.65, d); float a = d * opacity * smoothstep(0.0, 0.07, life) * pow(1.0 - life, 0.8);
	vec3 nn = normalize(vec3(vec2(u.x, -u.y) + w * 1.5, sqrt(max(0.05, 1.0 - r * r)))); float c = cos(turn), sn = sin(turn); vec2 nr = mat2(vec2(c, sn), vec2(-sn, c)) * nn.xy; vec3 nw = right_w * nr.x + up_w * nr.y + INV_VIEW_MATRIX[2].xyz * nn.z; float l = clamp(dot(nw, normalize(light_dir)) * 0.5 + 0.5, 0.0, 1.0); l = l * l * (0.55 + 0.75 * n);
	vec3 col = mix(dark, lit, l) + under * exp(-life / under_reach) * (0.3 + 0.7 * clamp(-nw.y * 0.5 + 0.5, 0.0, 1.0)); a *= soften(SCREEN_UV, VERTEX.z, soft, INV_PROJECTION_MATRIX);
	ALBEDO = col * energy; ALPHA = clamp(a, 0.0, 1.0);
}
