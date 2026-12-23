shader_type spatial;
render_mode world_vertex_coords, cull_back, specular_occlusion_disabled;
// A window in the ice: twenty metres of it clear as glass, the dark sea under it, small green lights that drift, and now and then something very large that passes.
#include "air.gdshaderinc"
#include "ice.gdshaderinc"
uniform float tile[6]; uniform vec3 middle = vec3(0.0); uniform float wide = 21.0; uniform vec4 swimmer = vec4(0.0, 0.0, -1.0, 0.0);   // xz where it is now, z how deep below 0 for none, w the way it heads
uniform sampler2D shape : filter_linear_mipmap, repeat_disable; uniform float swim_long = 26.0; uniform float woken = 0.0;
varying vec3 pos; varying float lit;
void vertex() { pos = VERTEX; }
float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
void fragment() {
	vec3 P = pos; float dist = length(P - CAMERA_POSITION_WORLD); vec2 p = P.xz, q = p - middle.xz; vec3 V = (P - CAMERA_POSITION_WORLD) / dist; vec2 gX = dFdx(p), gY = dFdy(p); float r = length(q) / wide; vec4 nz = texture(noise4, p / 19.0), nb = texture(noise4, p / 5.3); float edge = r + 0.16 * (nz.r - 0.5) + 0.06 * (nb.g - 0.5);
	vec3 n3 = textureGrad(tex_n, vec3(p / tile[0], 0.0), gX / tile[0], gY / tile[0]).rgb; vec2 lean = (n3.rg * 2.0 - 1.0) * 0.20; vec3 N = normalize(vec3(lean.x + 0.012 * (nb.r - 0.5), 1.0, lean.y + 0.012 * (nb.b - 0.5)));
	vec3 R = refract(V, vec3(0.0, 1.0, 0.0), 0.763); R.y = min(R.y, -0.22); vec2 s = R.xz / -R.y; float slant = 1.0 / -R.y;
	// light that has come down through the ice all round, and dies away with depth
	vec3 col = mix(vec3(0.0010, 0.0066, 0.0112), vec3(0.0028, 0.0165, 0.0265), ease(0.30, 1.0, edge)) * land_star_col.g; vec3 glow = vec3(0.0); const vec3 LIFE_ = vec3(0.36, 0.60, 0.075);
	// the great swimmer: only a darkness with lights along it
	float hide = 0.0; if (swimmer.z > 0.0) { vec2 o = p + s * swimmer.z - swimmer.xy; float ca = cos(swimmer.w), sa = sin(swimmer.w); vec2 m = vec2(o.x * ca - o.y * sa, o.x * sa + o.y * ca) / swim_long; vec2 uv = vec2(m.x * 2.0 + 0.5, 0.5 - m.y); uv.x += 0.10 * sin(uv.y * 5.0 - land_clock * 1.1) * uv.y; if (uv.x > 0.0 && uv.x < 1.0 && uv.y > 0.0 && uv.y < 1.0) { vec4 t = textureLod(shape, uv, 1.0 + 1.5 * ease(6.0, 22.0, swimmer.z)); hide = t.r * exp(-swimmer.z * 0.035); glow += LIFE_ * t.g * t.g * exp(-swimmer.z * 0.05) * (0.40 + 0.60 * pow(0.5 + 0.5 * sin(uv.y * 21.0 - land_clock * 2.2), 2.0)) * (0.45 + 1.1 * textureLod(noise4, uv * 3.0 + land_clock * 0.02, 0.0).r) * 1.25; } }
	col *= 1.0 - 0.88 * hide; 
	// small lights at many depths
	for (int i = 0; i < 5; i++) { float dp = 2.5 + float(i) * float(i) * 2.6 + float(i) * 2.0, cell = 1.5 + 0.8 * float(i); vec2 a = (p + s * dp + vec2(sin(land_clock * 0.05 + float(i) * 2.0), cos(land_clock * 0.04 + float(i))) * 1.6 + float(i) * 17.0) / cell, c = floor(a), f = a - c; float h = hash(c + float(i) * 7.0), h2 = hash(c + 3.7); if (h < 0.62) continue; vec2 at = 0.25 + 0.5 * vec2(h2, hash(c + 9.1)) + 0.16 * vec2(sin(land_clock * 0.5 + h * 40.0), cos(land_clock * 0.42 + h2 * 40.0)); float dd = length(f - at) * cell, sz = 0.030 + 0.05 * h2 + dist * 0.0014; float b = (1.7 * exp(-dd * dd / (sz * sz)) + 0.16 * exp(-dd * 3.4)) * ease(0.34 * cell, 0.12 * cell, dd); glow += LIFE_ * b * (0.35 + 0.65 * sin(land_clock * (0.5 + h2) + h * 60.0)) * (0.55 + 1.6 * woken) * exp(-dp * slant * 0.055) * (dp > swimmer.z && swimmer.z > 0.0 ? 1.0 - hide : 1.0) * 1.1; }
	glow = max(glow, vec3(0.0));
	// cracks and pressure sheets hang in it, white where they catch the star
	float cracks = 0.0; for (int i = 0; i < 4; i++) { float dp = 0.06 + 0.55 * float(i) * float(i) * 0.5 + 0.35 * float(i); mat2 m = mat2(vec2(cos(float(i) * 1.9), sin(float(i) * 1.9)), vec2(-sin(float(i) * 1.9), cos(float(i) * 1.9))); vec2 u = m * (p + s * dp) / (tile[0] * (0.92 + 0.33 * float(i))) + float(i) * 0.23; float bl = 1.0 + float(i) * 1.3; float g = textureGrad(tex_a, vec3(u, 0.0), m * gX / tile[0] * 0.9 * bl, m * gY / tile[0] * 0.9 * bl).g; cracks += ease(0.46, 0.86, g) * exp(-dp * 0.75) * (i == 0 ? 0.62 : 0.40); }
	cracks *= mix(0.45, 1.0, ease(0.3, 1.0, edge)); vec3 white = vec3(0.30, 0.56, 0.64);
	// towards its edge it clouds over and becomes ground
	float rim = ease(0.86, 1.02, edge); float cave = open_sky(P); lit = star_on(P, dist);
	float F = 0.02 + 0.98 * pow(max(1.0 - max(dot(N, -V), 0.0), 0.0), 5.0); vec3 Rf = reflect(V, N); Rf.y = abs(Rf.y); RADIANCE = vec4(globe_in(Rf, 0.06) + vec3(0.0010, 0.0014, 0.0022) * land_star_col.g, 1.0);
	ALBEDO = white * clamp(cracks, 0.0, 1.0) * 0.55 + DEEP * 0.3; EMISSION = (col * (1.0 - 0.6 * clamp(cracks, 0.0, 1.0)) + glow * (1.0 - 0.5 * clamp(cracks, 0.0, 1.0))) * (1.0 - F) + called(P); ROUGHNESS = mix(0.045, 0.20, nz.a * 0.5 + rim * 0.4); SPECULAR = 0.5; AO = cave; NORMAL = normalize((VIEW_MATRIX * vec4(N, 0.0)).xyz); FOG = air_to(P, CAMERA_POSITION_WORLD); ALPHA = 1.0 - rim;
}
void light() {
	float nl = max(dot(NORMAL, LIGHT), 0.0), att = ATTENUATION * (LIGHT_IS_DIRECTIONAL ? lit : 1.0); vec3 h = normalize(VIEW + LIGHT); float nv = max(dot(NORMAL, VIEW), 0.02), nh = max(dot(NORMAL, h), 0.0), lh = max(dot(LIGHT, h), 0.0), a = max(ROUGHNESS * ROUGHNESS, 0.020);
	DIFFUSE_LIGHT += LIGHT_COLOR / PI * att * (0.25 + 0.75 * nl); SPECULAR_LIGHT += LIGHT_COLOR / PI * att * nl * min(ggx(nh, a) * smith(nl, nv, a) * PI, 24.0) * (0.02 + 0.98 * pow(max(1.0 - lh, 0.0), 5.0)) * SPECULAR_AMOUNT;
}
