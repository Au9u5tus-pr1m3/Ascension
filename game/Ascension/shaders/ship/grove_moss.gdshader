shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
// Moss and its lights. Each tuft waits for its turn (INSTANCE_CUSTOM.x), then swells out of the soil.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform vec3 deep : source_color = vec3(0.030, 0.100, 0.014);
uniform vec3 light : source_color = vec3(0.24, 0.44, 0.05);
uniform vec3 lamp : source_color = vec3(0.92, 0.95, 0.42);
uniform float grow = 0.0;
uniform float lamps = 0.0;            // 1 for the stalks with a light in their head
uniform vec3 touched = vec3(99.0);     // where something came close
varying float t_v; varying float rnd; varying float vein; varying float pulse; varying float young;
void vertex() {
	float a = INSTANCE_CUSTOM.x; float k = smoothstep(a * 0.86, a * 0.86 + 0.14, grow); young = 1.0 - smoothstep(a * 0.86 + 0.05, a * 0.86 + 0.35, grow); vec3 root = MODEL_MATRIX[3].xyz;
	float w = sin(TIME * 0.9 + root.x * 9.0 + root.z * 7.0 + INSTANCE_CUSTOM.y * 6.0); float near = exp(-dot(root - touched, root - touched) * 40.0);
	vec3 p = VERTEX * vec3(k, k * mix(1.0, 0.72, near), k); p.x += w * 0.035 * UV.y * UV.y * (lamps > 0.5 ? 1.0 : 0.25); p.z += cos(TIME * 0.7 + root.z * 11.0) * 0.03 * UV.y * UV.y * lamps; VERTEX = p;
	NORMAL = normalize(mix(NORMAL, vec3(0.0, 1.0, 0.0), 0.55 * (1.0 - lamps)));
	t_v = lamps > 0.5 ? UV.y : UV.x * 0.6 + UV.y * 0.4; rnd = INSTANCE_CUSTOM.y; vein = COLOR.g;
	float ring = length(root.xz - NODE_POSITION_WORLD.xz); pulse = pow(0.5 + 0.5 * sin(TIME * 1.15 - ring * 11.0 + rnd * 1.7), 5.0) * k;
}
void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); float head = step(0.97, vein) * lamps;
	vec3 col = mix(deep, light, clamp(t_v * 0.95 + (rnd - 0.5) * 0.45 + young * 0.12, 0.0, 1.0)); col = mix(col, vec3(0.34, 0.20, 0.07), lamps * (1.0 - head) * 0.55);
	ALBEDO = mix(col, lamp * 0.5, head); BACKLIGHT = light * vec3(1.3, 1.1, 0.4) * (0.35 + 0.65 * t_v);
	ROUGHNESS = mix(0.80, 0.52, wet * t_v); SPECULAR = 0.25; AO = mix(0.45, 1.0, clamp(t_v * 1.9, 0.0, 1.0)); AO_LIGHT_AFFECT = 0.6;
	EMISSION = light * 0.035 * t_v * (0.6 + young) + light * vec3(1.2, 1.0, 0.4) * 0.05 * pow(1.0 - ndv, 3.0) * t_v + lamp * head * (0.15 + 1.7 * pulse);
}
