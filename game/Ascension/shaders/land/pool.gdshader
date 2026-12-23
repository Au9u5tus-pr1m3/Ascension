shader_type spatial;
render_mode world_vertex_coords, cull_back, blend_mix, depth_draw_always, specular_disabled;
// Still, clear water: the pools on the way down, and the brook that feeds them. UV2.x is how fast it runs, UV along and across.
#include "air.gdshaderinc"
#include "water.gdshaderinc"
varying vec3 pos; varying float lit; varying float run;
uniform float ripple = 1.0;
void vertex() { pos = VERTEX; run = UV2.x; }
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD); vec2 p = pos.xz; vec2 w = land_wind.xy; float gust = ease(0.35, 0.75, texture(noise4, p / 34.0 - w * land_wind.w / 60.0).r) * (0.35 + land_wind.z);
	vec4 a = texture(noise4, p / 2.3 + w * land_clock * 0.035), b = texture(noise4, p.yx / 1.1 - w.yx * land_clock * 0.05 + 0.3); vec2 sl = (vec2(a.a, b.a) - 0.5) * 0.10 * gust * ripple * ease(90.0, 12.0, dist);
	vec2 e = vec2(0.02, 0.0); if (run > 0.01) { vec2 f = UV - vec2(land_clock * 0.55, 0.0); vec4 r1 = texture(noise4, f * vec2(0.16, 0.42)), r2 = texture(noise4, f * vec2(0.37, 0.80) + 0.5); sl += (vec2(r1.r, r2.g) - 0.5) * 0.55 * run; }
	vec3 V = normalize(CAMERA_POSITION_WORLD - pos), N = normalize(vec3(-sl.x, 1.0, -sl.y)); float nv = max(dot(N, V), 0.02), F = 0.02 + 0.98 * pow(max(1.0 - nv, 0.0), 5.0);
	vec3 under = seen_at(SCREEN_UV, INV_PROJECTION_MATRIX); float thick = max(length(under) - length(VERTEX), 0.0); vec2 bend = (VIEW_MATRIX * vec4(N - vec3(0.0, 1.0, 0.0), 0.0)).xy * 0.08 * clamp(thick, 0.0, 1.5) / (1.0 + dist * 0.15), uv = clamp(SCREEN_UV + bend, vec2(0.001), vec2(0.999)); vec3 u2 = seen_at(uv, INV_PROJECTION_MATRIX); float t2 = length(u2) - length(VERTEX); if (t2 < 0.0) { uv = SCREEN_UV; t2 = thick; }
	vec3 through = textureLod(screen, uv, 0.0).rgb * exp(-swallow * t2 * 0.9); vec3 R = reflect(-V, N); R.y = abs(R.y) + 0.004; vec3 sky = sky_at(normalize(R)); vec4 land = dist < 300.0 ? mirrored(VERTEX, normalize((VIEW_MATRIX * vec4(R, 0.0)).xyz), PROJECTION_MATRIX, INV_PROJECTION_MATRIX, fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5), 0.0) : vec4(0.0); vec3 mir = mix(sky, land.rgb, land.a);
	float white = 0.0; if (run > 0.5) { float l = texture(noise4, (UV - vec2(land_clock * 0.9, 0.0)) * vec2(0.30, 0.9)).b; white = ease(0.52, 0.75, l) * ease(0.5, 1.5, run); }
	lit = star_on(pos, dist); ALBEDO = mix(body * (1.0 - exp(-t2 * 0.30)) * (1.0 - F), vec3(0.8), white); EMISSION = (through * (1.0 - F) + mir * F) * (1.0 - white); ROUGHNESS = 0.05; SPECULAR = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); FOG = air_to(pos, CAMERA_POSITION_WORLD); ALPHA = ease(0.0, 0.025, thick);
}
void light() {
	float att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0), nl = max(dot(NORMAL, LIGHT), 0.0); vec3 h = normalize(VIEW + LIGHT); float nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = 0.004, nv = max(dot(NORMAL, VIEW), 0.03);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (0.3 + 0.7 * nl); SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 260.0) * (0.02 + 0.98 * pow(max(1.0 - lh, 0.0), 5.0));
}
