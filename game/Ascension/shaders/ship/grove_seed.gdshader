shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// Scales set in a spiral. They open together, on a slow count of their own. INSTANCE_CUSTOM: x place in the spiral, y random, z the head's own beat, w how far this head has grown.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform float clock = 0.0;             // set by the game. A shader that reads the engine's own clock makes every shadow map redraw every frame.
uniform vec3 deep : source_color = vec3(0.045, 0.090, 0.018);
uniform vec3 light : source_color = vec3(0.42, 0.50, 0.12);
uniform vec3 blush : source_color = vec3(0.90, 0.46, 0.30);
uniform float grow = 0.0;
varying float t_v; varying float face_v; varying float vein; varying float rnd; varying float open_v; varying float idx;
void vertex() {
	float i = INSTANCE_CUSTOM.x; float g = smoothstep(INSTANCE_CUSTOM.w, INSTANCE_CUSTOM.w + 0.55, grow); float k = smoothstep(i * 0.55, i * 0.55 + 0.45, g); float count = clock * 0.42 + INSTANCE_CUSTOM.z; float wave = 0.5 + 0.5 * sin(count * 2.0 - i * 5.5); wave = smoothstep(0.12, 0.88, wave);
	float open = k * mix(0.18, 1.0, wave) * mix(0.45, 1.0, i); open_v = open; vec3 p = hinge(VERTEX * vec3(k), mix(0.34, -1.05, open)); VERTEX = p; NORMAL = hinge(NORMAL, mix(0.34, -1.05, open));
	t_v = UV.x; face_v = UV.y; vein = COLOR.g; rnd = INSTANCE_CUSTOM.y; idx = i;
}
void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); float inner = 1.0 - step(0.5, face_v); float fin = step(1.5, face_v);
	vec3 col = mix(deep, light, clamp(0.25 + t_v * 0.45 + vein * 0.35 + (rnd - 0.5) * 0.25, 0.0, 1.0)); col = mix(col, blush, smoothstep(0.66, 1.0, t_v) * (0.28 + 0.42 * inner) + fin * 0.25);
	ALBEDO = col; BACKLIGHT = mix(light * vec3(1.3, 1.1, 0.4), blush, 0.35 * t_v + fin * 0.4) * 0.9; ROUGHNESS = mix(0.48, 0.30, wet); SPECULAR = 0.42; AO = mix(0.35, 1.0, smoothstep(0.0, 0.5, t_v)); AO_LIGHT_AFFECT = 0.6;
	EMISSION = light * 0.03 + mix(light, vec3(1.0, 0.72, 0.32), 0.6) * inner * open_v * exp(-t_v * 4.5) * 0.50 + blush * smoothstep(0.80, 1.0, t_v) * 0.10 * open_v + light * pow(1.0 - ndv, 3.0) * 0.05;
}
