shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled, specular_schlick_ggx, diffuse_burley;
// Scratched polycarbonate with rain running down it.
uniform sampler2D noise : filter_linear_mipmap, repeat_enable; uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable; uniform float clock = 0.0; uniform vec3 tint : source_color = vec3(0.72, 0.80, 0.86);
varying float sd;
void vertex() { sd = fract(float(INSTANCE_ID) * 0.6180 + 0.13); }
void fragment() {
	vec2 u = UV * vec2(0.56, 1.05) + sd * 7.0; float sc = smoothstep(0.80, 0.98, texture(noise, u * vec2(2.2, 0.7) * mat2(vec2(0.86, 0.5), vec2(-0.5, 0.86))).g) * 0.6 + smoothstep(0.7, 0.95, texture(noise, u * 5.0).a) * 0.25; vec2 dc = vec2(floor(u.x * 34.0), 0.0); float h = fract(sin(dc.x * 91.7) * 437.5); float run = smoothstep(0.35, 0.0, abs(fract(u.x * 34.0) - 0.5)) * step(0.62, h) * smoothstep(0.75, 1.0, fract(u.y * 0.8 + clock * (0.12 + 0.25 * h) + h * 5.0)); vec2 bq = u * 46.0; vec2 bf = fract(bq) - 0.5; float bh = fract(sin(dot(floor(bq), vec2(12.9, 78.2))) * 43758.5); float bead = (1.0 - smoothstep(0.10, 0.30, length(bf - (vec2(bh, fract(bh * 9.0)) - 0.5) * 0.4))) * step(0.55, bh);
	float nv = abs(dot(NORMAL, VIEW)); float f = pow(1.0 - nv, 3.0); vec2 off = NORMAL.xy * 0.012 + (bf * bead + vec2(fract(u.x * 34.0) - 0.5, 0.0) * run) * 0.030; vec3 back = textureLod(screen, SCREEN_UV + off, 0.6 + 2.2 * sc).rgb; float edge = smoothstep(0.03, 0.0, min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y)));
	NORMAL = normalize(NORMAL + vec3(bf * bead * 1.2, 0.0) + vec3((sc - 0.2) * 0.35, 0.0, 0.0)); ALBEDO = vec3(0.10, 0.11, 0.12) * (0.12 + sc * 1.6 + edge); EMISSION = back * tint * (0.80 - 0.25 * sc) * (1.0 - f * 0.5); ROUGHNESS = clamp(0.07 + sc * 0.5, 0.04, 1.0); SPECULAR = 0.65; ALPHA = 1.0;
}
