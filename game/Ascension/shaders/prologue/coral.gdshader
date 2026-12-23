shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
#include "res://shaders/prologue/tri.gdshaderinc"
uniform float clock = 0.0; uniform vec3 bone : source_color = vec3(0.80, 0.83, 0.80); uniform vec3 rot_c : source_color = vec3(0.16, 0.15, 0.10); uniform float dead = 0.4; uniform float caustics = 1.0; uniform float is_sand = 0.0;
varying vec3 lp; varying flat float sd;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize(mat3(MODEL_MATRIX) * NORMAL); lp = VERTEX; sd = fract(sin(dot(MODEL_MATRIX[3].xz, vec2(12.98, 78.2))) * 437.58); }
void fragment() {
	vec3 n = normalize(wn), w = weights(n); vec4 a = tri(noise, wp * 0.35 + sd, w), b = tri(noise, wp * 5.0, w), c = tri(noise, wp * 21.0, w); float al = smoothstep(0.50, 0.78, a.r * 0.8 + 0.35 * b.r - 0.35 * lp.y + dead * 0.42 - 0.12); vec3 col = mix(bone * (0.72 + 0.4 * b.r) * (0.8 + 0.35 * sd), rot_c * (0.6 + 0.8 * b.g), al * (1.0 - is_sand)); if (is_sand > 0.5) { col = mix(vec3(0.36, 0.36, 0.31), bone * 0.8, smoothstep(0.55, 0.85, b.a + 0.2 * a.b)) * (0.7 + 0.5 * a.r); }
	vec2 q = wp.xz * 0.42; float k1 = texture(noise, q * 0.6 + vec2(clock * 0.020, clock * 0.013)).g, k2 = texture(noise, q * 0.71 - vec2(clock * 0.017, -clock * 0.021)).g; float ca = pow(min(k1, k2) * 1.25, 7.0) * 9.0 * caustics * clamp(n.y, 0.0, 1.0); vec3 g = (tri(noise, wp * 21.0 + 0.02, w).rgb - c.rgb) * 1.4; NORMAL = normalize((VIEW_MATRIX * vec4(normalize(n + g), 0.0)).xyz);
	ALBEDO = col; ROUGHNESS = 0.9; SPECULAR = 0.15; BACKLIGHT = bone * 0.22 * (1.0 - al); EMISSION = col * vec3(0.55, 0.95, 0.95) * ca * 0.30; AO = clamp(0.35 + lp.y * 1.6 + is_sand, 0.0, 1.0); AO_LIGHT_AFFECT = 0.5;
}
