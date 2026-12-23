shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// The soft parts of the crystal bloom: petals and lit threads. INSTANCE_CUSTOM: x when it opens, y random, z how far it leans out when open, w 1 for threads.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform float clock = 0.0;             // set by the game. A shader that reads the engine's own clock makes every shadow map redraw every frame.
uniform vec3 deep : source_color = vec3(0.52, 0.13, 0.12);
uniform vec3 light : source_color = vec3(0.86, 0.50, 0.32);
uniform vec3 green : source_color = vec3(0.42, 0.62, 0.12);
uniform float grow = 0.0;
varying float t_v; varying float s_v; varying float vein; varying float rnd; varying float thread; varying float open_v;
void vertex() {
	float a = INSTANCE_CUSTOM.x; float k = smoothstep(0.30 + a * 0.24, 0.60 + a * 0.22, grow); float breath = 0.06 * sin(clock * 0.62 - a * 2.0) + 0.02 * sin(clock * 1.7 + INSTANCE_CUSTOM.y * 20.0); float lean = mix(0.10, -INSTANCE_CUSTOM.z, k) - breath * k;
	vec3 p = VERTEX; if (INSTANCE_CUSTOM.w < 0.5) p.x *= mix(0.45, 1.0, k); p = hinge(p, lean); VERTEX = p * mix(0.0, 1.0, smoothstep(0.22, 0.46, grow)) * mix(0.6, 1.0, k); NORMAL = hinge(NORMAL, lean); t_v = UV.x; s_v = UV.y; vein = COLOR.g; rnd = INSTANCE_CUSTOM.y; thread = INSTANCE_CUSTOM.w; open_v = k;
}
void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); float head = thread * step(0.97, vein); float pulse = 0.55 + 0.45 * sin(clock * 1.25 + rnd * 3.0);
	vec3 col = mix(green, mix(deep, light, smoothstep(0.35, 1.0, t_v)), smoothstep(0.05, 0.42, t_v)); col = mix(col, light, vein * 0.4); ALBEDO = mix(col, vec3(1.0, 0.85, 0.5), head);
	BACKLIGHT = mix(green, light, smoothstep(0.1, 0.5, t_v)) * 0.60; ROUGHNESS = 0.42; SPECULAR = 0.5;
	EMISSION = light * vein * 0.05 * open_v + vec3(1.0, 0.70, 0.30) * exp(-t_v * 5.0) * 0.26 * open_v * (1.0 - thread) + vec3(1.0, 0.80, 0.38) * head * (0.35 + 0.9 * pulse) * open_v + light * pow(1.0 - ndv, 3.0) * 0.06;
}
