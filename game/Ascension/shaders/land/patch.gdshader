shader_type spatial;
render_mode world_vertex_coords, blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// A round piece of ground on which something is about to happen, or has: crawling sparks, a crack that glows, a crack in ice, a burn. Lies on whatever shape the ground has.
#include "air.gdshaderinc"
#include "land_height.gdshaderinc"
uniform sampler2D arcs : filter_linear_mipmap, repeat_disable; uniform sampler2D crack : filter_linear_mipmap, repeat_disable; uniform sampler2D crack_e : filter_linear_mipmap, repeat_disable; uniform sampler2D scorch : filter_linear_mipmap, repeat_disable;
uniform int kind = 0; uniform float t = 0.0; uniform float power = 1.0; uniform vec3 hot = vec3(1.0, 0.45, 0.12);
varying vec3 pos; varying vec2 q;
void vertex() { q = UV * 2.0 - 1.0; vec2 p = VERTEX.xz; VERTEX.y = ground_y(p) + 0.05; vec3 e = CAMERA_POSITION_WORLD - VERTEX; float l = length(e); VERTEX += e / l * min(0.35, l * 0.10); pos = VERTEX; NORMAL = vec3(0.0, 1.0, 0.0); }
void fragment() {
	float r = length(q); vec2 uv = q * 0.5 + 0.5; vec3 c = vec3(0.0), e = vec3(0.0); float a = 0.0; float edge = ease(1.0, 0.86, r);
	if (kind == 0) { float f = floor(land_clock * 17.0), k = fract(sin(f * 12.9) * 4375.5), an = k * 6.28; vec2 u = mat2(vec2(cos(an), sin(an)), vec2(-sin(an), cos(an))) * q * 0.5 + 0.5; float s = texture(arcs, vec2((clamp(u.x, 0.01, 0.99) + floor(k * 3.99)) / 4.0, u.y)).r; float rim = exp(-pow((r - 0.94) / 0.03, 2.0)) * (0.35 + 0.65 * step(0.5, fract(k * 7.0 + r))); s = s * (0.25 + 0.75 * k) * ease(0.0, 0.5, t) * 1.4 + rim * 0.5 * ease(0.0, 0.3, t); e = vec3(1.0, 0.82, 0.62) * s * 3.5 * power; a = clamp(s, 0.0, 1.0); }
	else if (kind == 1) { float grow = ease(r - 0.15, r + 0.05, t * 1.25); vec4 k = texture(crack, uv); float g = texture(crack_e, uv).r; c = vec3(0.012, 0.009, 0.007); e = hot * (g * 2.2 + pow(g, 3.0) * 9.0) * grow * power * (0.8 + 0.2 * sin(land_clock * 9.0 + r * 9.0)); a = clamp(k.a * grow + g * grow * 0.6 * power, 0.0, 1.0) * edge; }
	else if (kind == 2) { float grow = ease(r - 0.12, r + 0.03, t * 1.2); vec4 k = texture(crack, uv); float g = texture(crack_e, uv).r; c = mix(vec3(0.60, 0.72, 0.80), vec3(0.01, 0.03, 0.05), ease(0.55, 1.0, k.a)) * sky_at(vec3(0.0, 1.0, 0.0)) * 3.0; a = clamp(k.a + g * 0.5, 0.0, 1.0) * grow * edge; }
	else if (kind == 3) { vec4 k = texture(scorch, uv); c = k.rgb; a = k.a * power; e = hot * pow(k.a, 5.0) * 1.6 * (1.0 - t); }
	else if (kind == 4) { float n = texture(noise4, pos.xz / 3.0 + land_clock * 0.05).r; a = ease(0.98, 0.25, r) * power * (0.55 + 0.7 * n); c = vec3(0.004); }
	vec4 air = air_to(pos, CAMERA_POSITION_WORLD); ALBEDO = mix(c, air.rgb, air.a) + e; ALPHA = a;
}
