// Light and air for everything on the ground. Included by every shader in this folder.
// Numbers that change from frame to frame are global, set by src/Land/LandLook.cs. Pictures belong to each material.
global uniform vec4 land_star;      // xyz way to the star, w how much of it the weather lets through
global uniform vec4 land_star_col;  // rgb its colour at the ground, a its angle across
global uniform vec4 land_haze;      // x thickness per metre, y 1 / height it reaches, z extra share of plain grey, w how far below it starts
global uniform vec4 land_mist;      // the low layer: x thickness per metre, y 1 / height, z level it lies on, w how patchy
global uniform vec4 land_wind;      // xy way it blows, z strength, w metres it has blown
global uniform vec4 land_cam;       // xyz the eye, w its height above the ground
global uniform vec4 land_feet;      // xyz where he stands, w 1 when he is about
global uniform vec4 land_sea;       // x level now, y swell 0..1, z wet line above it, w 1 when there is a sea
global uniform vec4 land_cloud;     // xy drift, z cover 0..1, w how dark the storm is
global uniform float land_clock;
global uniform vec4 land_pulse;     // the scanner's ring: xy where it began, z how far it has run, w how bright
global uniform vec4 land_mood;      // x darkness, y rain, z a flash of lightning, w frost
global uniform vec4 land_front;     // the wall of storm: x way to it (radians), y how high it stands (radians), z how wide, w how dark

uniform sampler2D sky_lut : filter_linear, repeat_disable;
uniform sampler2D shade_near : filter_linear, repeat_disable;   // r how high the land stands towards the star (radians), g open sky 0..1
uniform sampler2D shade_far : filter_linear, repeat_disable;
uniform sampler2D noise4 : filter_linear_mipmap, repeat_enable;

const float NEAR_WIDE = 1024.0;
const float FAR_WIDE = 16384.0;

float ease(float a, float b, float x) { x = clamp((x - a) / (b - a), 0.0, 1.0); return x * x * (3.0 - 2.0 * x); }

vec3 sky_at(vec3 d) {
	vec2 f = normalize(d.xz + vec2(1e-5, 0.0)), s = normalize(land_star.xz + vec2(1e-5, 0.0)); float az = acos(clamp(dot(f, s), -1.0, 1.0)) / PI, el = asin(clamp(d.y, -1.0, 1.0)) / (PI * 0.5);
	vec3 c = textureLod(sky_lut, vec2(sqrt(az), 0.5 + 0.5 * sign(el) * sqrt(abs(el))) * (159.0 / 160.0) + 0.5 / 160.0, 0.0).rgb; float k = land_cloud.w, g = dot(c, vec3(0.3, 0.55, 0.15));
	// under a storm the colour goes out of it, and most of the light, last of all along the horizon under the star
	float low = exp(-abs(d.y) * 9.0) * (1.0 - az); return mix(c, g * vec3(0.90, 1.0, 1.06), k * (0.82 - 0.5 * low)) * (1.0 - k * (0.80 - 0.34 * low)) + land_mood.z * vec3(0.10, 0.092, 0.088);
}
/// The same, but never darker than the horizon: for whatever lies below it, far off.
vec3 sky_over(vec3 d) { return sky_at(normalize(vec3(d.x, max(d.y, 0.004), d.z))); }
/// The veil of air between the eye and a place: its colour, and how much of the place it hides.
float layer(float h0, float h1, float t, float k, float inv) { float a = exp(-h0 * inv), b = exp(-h1 * inv), dh = (h1 - h0) * inv; return k * t * (abs(dh) < 0.002 ? a : (a - b) / dh); }
vec4 air_to(vec3 p, vec3 eye) {
	vec3 v = p - eye; float t = max(length(v), 0.001); vec3 d = v / t;
	float a = layer(max(eye.y - land_haze.w, 0.0), max(p.y - land_haze.w, 0.0), t, land_haze.x, land_haze.y), b = min(layer(max(eye.y - land_mist.z, -6.0), max(p.y - land_mist.z, -6.0), t, land_mist.x, land_mist.y), 3.0);
	vec3 c = sky_at(normalize(vec3(d.x, max(d.y, 0.012), d.z))); c = mix(c, vec3(dot(c, vec3(0.3, 0.5, 0.2))), land_haze.z);
	return vec4(c, 1.0 - exp(-a - b));
}
float clouds_over(vec3 p) {
	vec2 q = p.xz + land_star.xz / max(land_star.y, 0.12) * (900.0 - p.y); float n = texture(noise4, q / 5200.0 + land_cloud.xy).r * 0.65 + texture(noise4, q / 1700.0 + land_cloud.xy * 2.1).r * 0.35;
	return mix(1.0, 0.20 + 0.80 * ease(0.36, 0.56, n + 0.30 - 0.62 * land_cloud.z), 0.9);
}
/// Share of the star's light that reaches a place past the hills and the clouds. Near the eye the hills are left to the real shadows.
float star_on(vec3 p, float dist) {
	float up = asin(clamp(land_star.y, -1.0, 1.0)), hz; vec2 a = abs(p.xz);
	if (max(a.x, a.y) < NEAR_WIDE * 0.5 - 2.0) hz = textureLod(shade_near, p.xz / NEAR_WIDE + 0.5, 0.0).r; else hz = textureLod(shade_far, p.xz / FAR_WIDE + 0.5, 0.0).r;
	return mix(1.0, ease(hz - 0.012, hz + 0.022, up), ease(45.0, 95.0, dist)) * clouds_over(p) * land_star.w;
}
float open_sky(vec3 p) { vec2 a = abs(p.xz); return max(a.x, a.y) < NEAR_WIDE * 0.5 - 2.0 ? textureLod(shade_near, p.xz / NEAR_WIDE + 0.5, 0.0).g : 0.95; }

float ggx(float nh, float a) { float a2 = a * a, d = nh * nh * (a2 - 1.0) + 1.0; return a2 / (PI * d * d); }
float smith(float nl, float nv, float a) { float k = a * 0.5; return 0.25 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k)); }
/// Light of the scanner's call as it runs out over the ground.
vec3 called(vec3 p) {
	if (land_pulse.w <= 0.001) return vec3(0.0); float d = length(p.xz - land_pulse.xy), w = land_pulse.z - d; if (w < -0.6) return vec3(0.0);
	float line = exp(-w * w * 5.0), trail = step(0.0, w) * exp(-w * 0.16), g = ease(0.90, 1.0, max(abs(fract(p.x * 0.5) * 2.0 - 1.0), abs(fract(p.z * 0.5) * 2.0 - 1.0))); return vec3(1.0, 0.44, 0.10) * (line * 1.1 + trail * (0.04 + 0.20 * g)) * land_pulse.w * ease(0.8, 5.5, d);
}
