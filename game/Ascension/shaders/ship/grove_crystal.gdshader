shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// The body of the bloom: cut crystal with something living in the seams. Opaque, so the lens and the water can see it.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform float clock = 0.0;             // set by the game. A shader that reads the engine's own clock makes every shadow map redraw every frame.
uniform vec3 pale : source_color = vec3(0.60, 0.72, 0.52);
uniform vec3 core : source_color = vec3(0.70, 0.86, 0.22);
uniform float grow = 0.0;
uniform bool hinged = false;
varying vec3 lp; varying vec3 ln; varying float t_v; varying float rnd; varying float up_v;
void vertex() {
	float a = INSTANCE_CUSTOM.x; float k = smoothstep(a * 0.45, a * 0.45 + 0.42, grow); vec3 p = VERTEX; vec3 n = NORMAL; lp = p + INSTANCE_CUSTOM.y * 3.0; t_v = UV.x; rnd = INSTANCE_CUSTOM.y; up_v = p.y;
	if (hinged) { float o = smoothstep(0.28, 0.68, grow); float lean = mix(0.16, -INSTANCE_CUSTOM.z, o) - 0.03 * sin(clock * 0.62) * o; p = hinge(p, lean); n = hinge(n, lean); }
	VERTEX = p * vec3(mix(0.5, 1.0, k), k, mix(0.5, 1.0, k)); NORMAL = n; ln = NORMAL;
}
void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0); vec3 v = normalize((INV_VIEW_MATRIX * vec4(VIEW, 0.0)).xyz);
	// look a little way in: two layers of fracture slide behind the face
	vec2 q = lp.xy * 1.6 + lp.zy * 0.9; vec4 a = texture(tex_masks, q + v.xy * 0.10); vec4 b = texture(tex_masks, q * 1.9 - v.zy * 0.22 + 0.37); float crack = smoothstep(0.55, 0.92, a.g) + smoothstep(0.60, 0.95, b.g) * 0.7; float cloud = a.r * 0.6 + b.r * 0.4;
	float beat = 0.62 + 0.38 * sin(clock * 1.25 - up_v * 4.0); float seam = smoothstep(0.52, 0.66, cloud) * smoothstep(0.82, 0.66, cloud);
	ALBEDO = pale * mix(0.05, 0.24, cloud) + crack * 0.08; ROUGHNESS = 0.16 + 0.12 * a.b; SPECULAR = 0.55; METALLIC = 0.0; BACKLIGHT = pale * 0.25;
	EMISSION = core * (0.06 * (1.0 - t_v) + seam * 0.50 * beat) * grow + pale * crack * 0.06 + mix(core, pale, 0.5) * pow(1.0 - ndv, 3.0) * 0.16 * grow + core * exp(-t_v * 4.0) * 0.20 * beat * grow;
}
