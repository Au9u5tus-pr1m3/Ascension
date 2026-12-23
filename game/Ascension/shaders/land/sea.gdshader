shader_type spatial;
render_mode world_vertex_coords, cull_disabled, blend_mix, depth_draw_always, specular_disabled;
// The sea: swell from a looped sheet of real wave shapes at three sizes, breakers that follow the shore, foam, and light through the crests.
#include "air.gdshaderinc"
#include "land_height.gdshaderinc"
#include "water.gdshaderinc"
uniform sampler2DArray wave_d : filter_linear_mipmap_anisotropic, repeat_enable;    // sideways, up, sideways
uniform sampler2DArray wave_s : filter_linear_mipmap_anisotropic, repeat_enable;  // slope, slope, foam
uniform sampler2D map_shore : filter_linear, repeat_disable;            // metres to the water's edge, seawards positive, over 64
uniform vec4 wave_k = vec4(2.0, 1.0, 1.0, 1.0);                         // full range of: sideways, up, slope; frames
uniform float loop_time = 12.0;
uniform float lod_k = 1.5; uniform int dbg = 0;
varying vec3 pos; varying float lit; varying vec2 flat_p; varying float crest; varying float shoal;

vec3 sheet(sampler2DArray t, vec2 uv, float speed, float lv, bool use_lv) {
	float f = fract(land_clock * speed / loop_time) * wave_k.w, a = floor(f), b = mod(a + 1.0, wave_k.w); f -= a;
	return use_lv ? mix(textureLod(t, vec3(uv, a), lv).rgb, textureLod(t, vec3(uv, b), lv).rgb, f) : mix(texture(t, vec3(uv, a)).rgb, texture(t, vec3(uv, b)).rgb, f);
}
float to_shore(vec2 p) { vec2 a = abs(p); float s = textureLod(map_shore, p / 1024.0 + 0.5, 0.0).r * 64.0; return mix(s, 64.0, ease(480.0, 508.0, max(a.x, a.y))); }
// breakers: lines of water that run in along the shape of the shore, rise as it shoals, and fall over
vec3 breaker(vec2 p, float s, float dep) {
	float wob = texture(noise4, p / 150.0).r * 2.2 + texture(noise4, p / 47.0 + 0.4).g * 0.7, ph = s / 17.0 + land_clock * 0.105 + wob, f = fract(ph), id = floor(ph), big = 0.45 + 0.55 * fract(sin(id * 12.9) * 43758.5), along = ease(0.34, 0.62, texture(noise4, p / 210.0 + id * 0.37).b);
	float k = ease(52.0, 20.0, s) * ease(-1.5, 3.5, s) * big * along, up = ease(0.62, 0.90, f) * (1.0 - ease(0.90, 1.0, f)); return vec3(up * k, k * (ease(0.86, 0.93, f) * (1.0 - ease(0.96, 1.0, f)) + (1.0 - ease(0.0, 0.62, f)) * 0.75 * ease(26.0, 8.0, s)), f);
}
void vertex() {
	float s = length(MODEL_MATRIX[0].xyz), d = length(vec3(VERTEX.xz - land_cam.xz, land_cam.w)), edge = lod_k * 64.0 * s, m = s > 200.0 ? 0.0 : ease(0.76, 0.95, d / edge); vec2 odd = fract(UV * 0.5) * 2.0; VERTEX.xz -= odd * s * m;
	vec2 p = VERTEX.xz; flat_p = p; float dep = land_sea.x - ground_y(p), calm = ease(0.1, 7.0, dep), lv = log2(max(s / 0.28, 1.0)); vec3 v = (sheet(wave_d, p / 72.0, 1.0, lv, true) - 0.5) * vec3(wave_k.x, wave_k.y, wave_k.x); float fine = ease(260.0, 60.0, d); if (fine > 0.0) v += (sheet(wave_d, p / 17.3 + 0.37, 2.0, max(lv + 2.0, 0.0), true) - 0.5) * vec3(wave_k.x, wave_k.y, wave_k.x) * 0.22 * fine;
	float s0 = to_shore(p); vec3 br = breaker(p, s0, dep); v *= calm * land_sea.y * ease(9000.0, 2500.0, d); crest = v.y; shoal = s0; VERTEX = vec3(p.x + v.x, land_sea.x + v.y + br.x * 0.85 * ease(0.15, 1.6, dep) + 0.07 * sin(land_clock * 0.66 + p.x * 0.02) * ease(14.0, 2.0, s0), p.y + v.z); NORMAL = vec3(0.0, 1.0, 0.0); pos = VERTEX;
}
void fragment() {
	vec2 p = flat_p; float dist = length(pos - CAMERA_POSITION_WORLD), dep = land_sea.x - ground_y(p), calm = ease(0.0, 6.0, dep);
	vec3 a = sheet(wave_s, p / 72.0, 1.0, 0.0, false), b = sheet(wave_s, p / 17.3 + 0.37, 2.0, 0.0, false), c = sheet(wave_s, mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6)) * p / 5.1, 3.6, 0.0, false); vec2 sl = (a.rg - 0.5) * mix(0.35, 1.0, calm) + (b.rg - 0.5) * 0.75 * ease(700.0, 90.0, dist) * mix(0.55, 1.0, calm) + (c.rg - 0.5) * 0.42 * ease(120.0, 20.0, dist); sl *= wave_k.z * (0.45 + 0.55 * land_sea.y);
	float s0 = to_shore(p); vec3 br = breaker(p, s0, dep); vec2 gs = vec2(to_shore(p + vec2(1.5, 0.0)) - to_shore(p - vec2(1.5, 0.0)), to_shore(p + vec2(0.0, 1.5)) - to_shore(p - vec2(0.0, 1.5))) / 3.0; sl += gs * br.x * -0.35 * ease(0.2, 1.5, dep);
	vec3 V = normalize(CAMERA_POSITION_WORLD - pos); vec3 N = normalize(vec3(-sl.x, 1.0, -sl.y)); if (dot(N, V) < 0.02) N = normalize(N + V * (0.03 - dot(N, V)));
	float nv = max(dot(N, V), 0.0), rough = mix(0.07, 0.24, ease(60.0, 2400.0, dist)), F = 0.02 + 0.98 * pow(max(1.0 - nv, 0.0), 5.0) * mix(1.0, 0.72, ease(100.0, 3000.0, dist));
	// through it
	vec3 under = seen_at(SCREEN_UV, INV_PROJECTION_MATRIX); float thick = max(length(under) - length(VERTEX), 0.0); vec2 bend = (VIEW_MATRIX * vec4(N - vec3(0.0, 1.0, 0.0), 0.0)).xy * 0.09 * clamp(thick, 0.0, 2.0) / (1.0 + dist * 0.12); vec2 uv = clamp(SCREEN_UV + bend, vec2(0.001), vec2(0.999)); vec3 u2 = seen_at(uv, INV_PROJECTION_MATRIX); float t2 = length(u2) - length(VERTEX); if (t2 < 0.0) { uv = SCREEN_UV; t2 = thick; }
	vec3 T = exp(-swallow * min(t2, 60.0)), through = textureLod(screen, uv, 0.0).rgb * T; float mud = 1.0 - exp(-t2 * 0.55);
	// in it
	vec3 R = reflect(-V, N); R.y = abs(R.y) + 0.004; vec3 sky = sky_at(normalize(R)); vec3 Rv = (VIEW_MATRIX * vec4(R, 0.0)).xyz; vec4 land = dist < 420.0 ? mirrored(VERTEX, normalize(Rv), PROJECTION_MATRIX, INV_PROJECTION_MATRIX, fract(sin(dot(FRAGCOORD.xy, vec2(12.9898, 78.233))) * 43758.5), 1.0) : vec4(0.0); vec3 mir = mix(sky, land.rgb, land.a);
	// on it
	vec4 q = texture(noise4, p / 6.3 + vec2(land_clock * 0.012, 0.0)), q2 = texture(noise4, p / 2.1 - vec2(0.0, land_clock * 0.02)); float lace = q.b * 0.6 + q2.b * 0.4; float tip = ease(0.60, 0.86, a.b) * calm * land_sea.y, edge = ease(0.42, 0.02, thick) * ease(260.0, 60.0, dist) * 0.9, f = max(max(tip, br.y), edge); float foam = ease(0.80 - f * 0.72, 1.02 - f * 0.55, lace + 0.12) * ease(0.03, 0.12, f);
	lit = star_on(pos, dist); float sss = pow(max(dot(-V, land_star.xyz), 0.0), 2.0) * ease(-0.1, 0.9, crest + br.x) * 0.9; vec3 bodyc = body * mud * (1.0 + sss * 2.2);
	ALBEDO = mix(bodyc * (1.0 - F), vec3(0.86, 0.88, 0.86), foam); EMISSION = (through * (1.0 - F) + mir * F) * (1.0 - foam); ROUGHNESS = mix(rough, 0.9, foam); SPECULAR = 0.0; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); AO = open_sky(pos); FOG = air_to(pos, CAMERA_POSITION_WORLD);
	ALPHA = ease(0.0, 0.05, thick);
	if (dbg > 0) { ALBEDO = vec3(0.0); FOG = vec4(0.0); ALPHA = 1.0; EMISSION = dbg == 1 ? texture(wave_s, vec3(p / 72.0, 3.0)).rgb : dbg == 2 ? vec3(foam, tip, edge) : dbg == 3 ? air_to(pos, CAMERA_POSITION_WORLD).rgb * air_to(pos, CAMERA_POSITION_WORLD).a : dbg == 4 ? mir * F : dbg == 5 ? through : dbg == 6 ? N * 0.5 + 0.5 : vec3(lit); }
}
void light() {
	float att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0), nl = max(dot(NORMAL, LIGHT), 0.0); vec3 h = normalize(VIEW + LIGHT); float nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.004), nv = max(dot(NORMAL, VIEW), 0.03);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (0.30 + 0.70 * nl); SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 220.0) * (0.02 + 0.98 * pow(max(1.0 - lh, 0.0), 5.0));
}
