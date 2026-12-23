shader_type sky;
// The sky where there is no air: the stars of the far side, the star itself, and the ocean world hanging over the ice. Below the horizon the plain goes on.
#define LIVING
#include "res://shaders/space/worlds.gdshaderinc"
#include "air.gdshaderinc"
uniform vec4 globe_at = vec4(0.0, 0.0, 1.0, 0.0);      // the ocean world's middle from the eye, in its own radii; w 1 when it is there
uniform mat3 globe_turn = mat3(1.0);
uniform vec4 plumes[5];                                 // vents far out: x way to it, y how high it stands (radians), z how wide, w how strong
uniform float px = 0.0011; uniform float level = 0.0; uniform float bulk = 1050000.0;    // the moon's own radius, for the bend of its horizon

Ray plain(vec3 rd, float w) { Ray k; k.d = rd; k.er = normalize(cross(rd, abs(rd.y) < 0.9 ? vec3(0.0, 1.0, 0.0) : vec3(1.0, 0.0, 0.0))); k.et = cross(rd, k.er); k.ar = w; k.at = w; k.px = w; return k; }
vec3 plain_far(vec2 p, float foot) {
	float l = log2(max(foot, 1.0) / 6.0); vec4 a = textureLod(noise4, p / 2900.0 + 0.6, max(l - 1.6, 0.0)), b = textureLod(noise4, p / 9700.0, max(l - 3.3, 0.0)), c = textureLod(noise4, p / 31000.0 + 0.2, max(l - 5.0, 0.0));
	float line = ease(0.060, 0.0, abs(b.r - 0.5)) + 0.8 * ease(0.045, 0.0, abs(c.g - 0.5)) + 0.5 * ease(0.05, 0.0, abs(a.b - 0.5)) * exp(-foot / 60.0); vec3 k = mix(vec3(0.52, 0.64, 0.70), vec3(0.24, 0.44, 0.55), ease(0.40, 0.62, a.r * 0.5 + b.g * 0.5)); return mix(k, vec3(0.34, 0.25, 0.19), clamp(line, 0.0, 1.0) * 0.55);
}
void sky() {
	vec3 d = EYEDIR; vec3 c = vec3(0.0); Ray k = plain(d, AT_CUBEMAP_PASS ? 0.012 : px); float h = max(land_cam.y - level, 0.5), hz = -sqrt(2.0 * h / bulk);
	if (d.y > hz) {
		if (AT_CUBEMAP_PASS) c = vec3(0.0016, 0.0020, 0.0030); else { c = sky_far(k) * 0.62 + glare(d, land_star.xyz, k.px, land_star_col.a * 0.92, 46.0, 7.0, vec3(1.0, 0.62, 0.32)) * 0.70; }
		if (globe_at.w > 0.0) { vec4 g = living_world(globe_at.xyz, globe_turn, d, land_star.xyz, k.px, AT_CUBEMAP_PASS ? 4 : 10, !AT_CUBEMAP_PASS); c = c * (1.0 - g.a) + g.rgb; }
		// other vents, far out: thin fans of ice dust, brightest near the star
		float az = atan(d.x, d.z); for (int i = 0; i < 5; i++) { vec4 v = plumes[i]; if (v.w <= 0.0) continue; float x = az - v.x; x = abs(x) > PI ? x - TAU * sign(x) : x; float y = (d.y - hz) / v.y; if (y < 0.0 || y > 1.3 || abs(x) > v.z * 3.0) continue; float wd = v.z * (0.05 + 0.75 * y + 0.35 * y * y), n = textureLod(noise4, vec2(x / wd * 0.13 + float(i) * 0.31, y * 0.34 - land_clock * 0.006), 0.0).r * 0.65 + textureLod(noise4, vec2(x / wd * 0.34 + float(i) * 0.17, y * 0.9 - land_clock * 0.013), 0.0).g * 0.5; float f = exp(-1.8 * x * x / (wd * wd)) * pow(max(1.0 - y / 1.3, 0.0), 1.5) * (0.25 + 1.2 * n) * (0.10 / (0.10 + y)); float mu = max(dot(d, land_star.xyz), 0.0); c += land_star_col.rgb * vec3(0.72, 0.86, 1.0) * f * v.w * (0.13 + 0.8 * pow(mu, 5.0)); }
	} else {
		float disc = d.y * d.y - 2.0 * h / bulk, t = disc > 0.0 ? 2.0 * h / (-d.y + sqrt(disc)) : h / max(-d.y, 0.001); vec2 p = land_cam.xz + d.xz * t; c = plain_far(p, t * k.px / max(-d.y, 0.02)) * (land_star_col.rgb * max(land_star.y, 0.0) * land_star.w * 1.05 + vec3(0.040, 0.066, 0.092) * land_star_col.g * 0.8);
	}
	COLOR = min(c, vec3(110.0));
}
