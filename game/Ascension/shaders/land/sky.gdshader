shader_type sky;
render_mode use_half_res_pass;
// The sky over a landing site: air, star, moon, other worlds, and clouds with thickness.
#include "air.gdshaderinc"
uniform sampler3D cloud3 : filter_linear_mipmap, repeat_enable;
uniform vec3 star_disc = vec3(60.0, 44.0, 26.0);
uniform float star_limb = 0.0;                       // 1: near enough to look like a ball, dimmer and redder towards its rim
uniform sampler2D moon_map : source_color, filter_linear_mipmap, repeat_enable;
uniform vec4 moon_at = vec4(0.0, 1.0, 0.0, 0.02);   // way to it, and half its width in radians
uniform mat3 moon_turn = mat3(1.0);
uniform vec3 moon_col = vec3(1.0);
uniform vec4 stars = vec4(0.0);                     // x how bright
uniform vec3 front_tint = vec3(1.0); uniform vec3 front_fire = vec3(0.0); uniform vec3 cloud_tint = vec3(1.0); uniform float front_fall = 1.0;   // how much of the horizon's own light shows through what falls from the front
uniform float cloud_low = 900.0; uniform float cloud_high = 2100.0; uniform int cloud_steps = 36; uniform float cloud_more = 1.0; uniform float cloud_soft = 0.0;   // 1: where the steps are long, read the clouds as coarsely as the steps are

float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float mass(vec3 p, float cheap, vec2 lod) {
	float h = (p.y - cloud_low) / (cloud_high - cloud_low); if (h < 0.0 || h > 1.0) return 0.0;
	vec2 d = land_cloud.xy * 5200.0; vec4 w = textureLod(noise4, (p.xz + d) / 21000.0, 0.0), w2 = textureLod(noise4, (p.xz + d) / 5200.0, 0.0);
	float cover = clamp(w.r * 0.55 + w2.r * 0.45 + (land_cloud.z - 0.5) * 0.75, 0.0, 1.0), tall = mix(0.35, 1.0, w.b); float shape = ease(0.0, 0.10, h) * ease(tall, tall * 0.35, h);
	vec4 n = textureLod(cloud3, vec3(p.xz + d * 1.4, p.y * 1.3).xzy / 2600.0, lod.x); float base = clamp(n.r * 0.65 + n.g * 0.35, 0.0, 1.0); float c = clamp((base * shape - (1.0 - cover)) / max(cover, 0.05), 0.0, 1.0); if (c <= 0.0 || cheap > 0.5) return c;
	vec4 f = textureLod(cloud3, vec3(p.xz + d * 1.9, p.y).xzy / 620.0, lod.y); float fine = mix(1.0 - f.g, f.g, ease(0.1, 0.5, h)) * 0.6 + f.b * 0.4; return clamp((c - fine * 0.42 * (1.0 - c * 0.6)) / 0.62, 0.0, 1.0);
}
vec4 clouds(vec3 d, vec3 eye, float jitter, int steps) {
	if (d.y < 0.012) return vec4(0.0, 0.0, 0.0, 1.0); float a = (cloud_low - eye.y) / d.y, b = (cloud_high - eye.y) / d.y; if (b < 0.0) return vec4(0.0, 0.0, 0.0, 1.0); a = max(a, 0.0); if (a > 42000.0) return vec4(0.0, 0.0, 0.0, 1.0); b = min(b, a + 9000.0);
	vec3 L = land_star.xyz; float c0 = dot(d, L), g1 = 0.80, g2 = -0.25, ph = 0.62 * (1.0 - g1 * g1) / pow(1.0 + g1 * g1 - 2.0 * g1 * c0, 1.5) + 0.38 * (1.0 - g2 * g2) / pow(1.0 + g2 * g2 - 2.0 * g2 * c0, 1.5); ph = min(ph, 7.0) * 0.30;
	vec3 sun = land_star_col.rgb * PI, amb = sky_at(vec3(0.0, 1.0, 0.0)) * 1.25 + sky_at(normalize(vec3(-L.x, 0.25, -L.z))) * 0.55; float T = 1.0; vec3 S = vec3(0.0); float dt = (b - a) / float(steps), t = a + dt * jitter, ext = 0.0105 * cloud_more, far = 0.0, fw = 0.0; vec2 lod = cloud_soft * max(log2(vec2(dt / 20.3, dt / 4.84)) - 2.0, 0.0);
	for (int i = 0; i < steps && T > 0.02; i++) {
		vec3 p = eye + d * t; float m = mass(p, 0.0, lod);
		if (m > 0.001) {
			float od = 0.0, s = 55.0; vec3 q = p; for (int j = 0; j < 4; j++) { q += L * s; od += mass(q, j > 1 ? 1.0 : 0.0, lod) * s; s *= 1.9; } od *= ext; float h = (p.y - cloud_low) / (cloud_high - cloud_low);
			float beer = max(exp(-od), 0.55 * exp(-od * 0.22)), pow_ = 1.0 - exp(-m * 7.0); vec3 l = sun * ph * beer * mix(pow_, 1.0, 0.35 + 0.35 * c0) * 0.16 * (1.0 - 0.94 * land_cloud.w) + amb * (0.35 + 0.65 * h) * 0.55 * (1.0 - 0.35 * land_cloud.w);
			float k = exp(-m * ext * dt); l += vec3(1.0, 0.92, 0.86) * land_mood.z * 0.4 * ease(0.35, 0.7, textureLod(noise4, p.xz / 9000.0 + land_clock * 0.01, 0.0).g); S += T * (1.0 - k) * l; far += T * (1.0 - k) * t; fw += T * (1.0 - k); T *= k;
		}
		t += dt;
	}
	if (fw > 0.001) { far /= fw; vec4 veil = air_to(eye + d * far, eye); float hide = 1.0 - exp(-far * land_haze.x * 0.75); S = mix(S, sky_at(d) * (1.0 - T), hide); }
	return vec4(S, T);
}
// the wall of the storm, standing over the sea: billows above, one long roll along its foot, rain hanging under that, light inside it
vec4 front(vec3 d) {
	if (land_front.y < 0.01) return vec4(0.0); float el = asin(clamp(d.y, -1.0, 1.0)), az = atan(d.x, d.z) - land_front.x; az = abs(az) > PI ? az - TAU * sign(az) : az; float w = land_front.z, side = ease(1.30, 0.45, abs(az) / w); if (side <= 0.0 || el < -0.012) return vec4(0.0);
	float t = land_clock * 0.0026, y = land_front.y; vec4 a = textureLod(noise4, vec2(az * 0.30 + t, 0.17 + el * 0.22), 0.0), b = textureLod(noise4, vec2(az * 0.95 - t * 2.0, el * 0.9 + t), 0.0), c = textureLod(noise4, vec2(az * 2.7 + t * 3.0, el * 2.4 - t), 0.0), e = textureLod(noise4, vec2(az * 0.8 + t * 5.0, el * 7.0), 0.0);
	float bil = a.r * 0.45 + b.g * 0.35 + c.r * 0.20, top = y * mix(0.35, 1.0, side) * (0.74 + 0.52 * (a.g * 0.6 + b.r * 0.4)), in_ = ease(0.0, 0.03 + 0.12 * y, top - el); if (in_ <= 0.0) return vec4(0.0); float v = el / max(y, 0.05);
	vec3 amb = sky_at(normalize(vec3(-land_star.x, 0.30, -land_star.z))), hz = sky_over(normalize(vec3(d.x, 0.02, d.z))); amb = mix(amb, vec3(dot(amb, vec3(0.33))), 0.45) * mix(1.15, 1.9, land_front.w);
	float soft = ease(0.30, 0.72, bil), shade = mix(0.16, 0.62, soft * soft); float foot = 0.20 + 0.07 * (a.b - 0.5) + 0.03 * (e.g - 0.5), roll = exp(-pow((v - foot - 0.055) / 0.055, 2.0)), under = exp(-pow((v - foot + 0.015) / 0.045, 2.0)); shade = mix(shade, 0.70 + 0.3 * e.r, roll * 0.55); shade = mix(shade, 0.07, under * 0.75); shade *= mix(1.0, 0.70, ease(0.9, 0.35, v));
	vec3 body = amb * shade; float cs = max(dot(d, land_star.xyz), 0.0), rim = exp(-max(top - el, 0.0) / (0.010 + 0.05 * y)); body += land_star_col.rgb * rim * (0.05 + 0.95 * pow(cs, 5.0)) * 0.34 * (0.3 + 0.7 * b.g) * (1.0 - 0.8 * land_front.w);
	float rain = ease(foot, foot * 0.55, v), st = textureLod(noise4, vec2(az * 3.1 + el * 0.5 + t * 3.0, 0.31), 0.0).g * 0.55 + textureLod(noise4, vec2(az * 11.0 + el * 1.4 + t * 9.0, 0.73), 0.0).r * 0.45; body = mix(body, mix(amb * 0.50, hz * 0.85 * front_fall, 0.35 + 0.35 * exp(-el * 14.0)) * (0.62 + 0.55 * st), rain * 0.9);
	body *= front_tint; body += front_fire * ease(0.55, 0.0, v) * (0.25 + 0.9 * soft * b.g) * (0.35 + 0.65 * pow(cs, 2.0)) * (1.0 - 0.5 * land_front.w); float hot = land_mood.z * ease(0.42, 0.75, b.r * 0.6 + a.b * 0.5); body += vec3(1.0, 0.90, 0.84) * hot * 0.8; float a_ = in_ * side * mix(1.0, 0.62 + 0.30 * st, rain * (1.0 - 0.7 * land_front.w)) * ease(-0.012, 0.010, el); return vec4(body, a_ * 0.985);
}
void sky() {
	vec3 d = EYEDIR, eye = vec3(0.0, land_cam.y, 0.0) + vec3(land_cam.x, 0.0, land_cam.z);
	if (AT_HALF_RES_PASS) { vec4 c = clouds(d, eye, fract(52.9829189 * fract(dot(FRAGCOORD.xy + 5.588238 * floor(fract(land_clock) * 61.0), vec2(0.06711056, 0.00583715)))), cloud_steps); COLOR = c.rgb * cloud_tint; ALPHA = 1.0 - c.a; }
	else {
		vec3 c = sky_over(d);
		if (!AT_CUBEMAP_PASS) {
			// other suns, when it is dark enough
			if (stars.x > 0.001 && d.y > 0.0) { vec3 q = d * 170.0; vec3 id = floor(q); float r = hash(id.xy + id.z * 7.13); if (r > 0.985) { vec3 o = fract(q) - 0.5; c += stars.x * ease(0.28, 0.0, length(o)) * vec3(0.9, 0.95, 1.0) * fract(r * 517.0) * ease(0.0, 0.35, d.y); } }
			// the moon, lit by the same star, paled by the air in front of it
			float cm = dot(d, moon_at.xyz), rm = moon_at.w; if (cm > cos(rm * 1.02)) {
				vec3 o = (d - moon_at.xyz * cm) / sin(rm); float r2 = dot(o, o); if (r2 < 1.0) { vec3 n = normalize(o - moon_at.xyz * sqrt(1.0 - r2)); vec3 q = moon_turn * n; vec2 uv = vec2(atan(q.x, q.z) / TAU + 0.5, 0.5 - asin(clamp(q.y, -1.0, 1.0)) / PI); float l = max(dot(n, land_star.xyz), 0.0); vec3 m = textureLod(moon_map, uv, 1.0).rgb * moon_col * pow(l, 0.75); c += m * ease(1.0, 0.985, r2); } }
			// the star itself
			float cs = dot(d, land_star.xyz), wide = land_star_col.a; float disc = ease(cos(wide * 1.06), cos(wide * 0.94), cs); vec4 f = front(d); vec3 ball = vec3(1.0); if (star_limb > 0.0 && disc > 0.0) { float q = acos(min(cs, 1.0)) / wide, mu = sqrt(max(1.0 - q * q, 0.0)), sp = textureLod(noise4, d.xy * 9.0 + 0.4, 0.0).g; ball = (0.30 + 0.70 * mu) * (0.88 + 0.24 * sp) * mix(vec3(1.0, 0.62, 0.40), vec3(1.0), mu); } c = mix(c, vec3(0.0), disc * star_limb * 0.7 * land_star.w); c += star_disc * ball * disc * land_star.w * ease(-0.004, 0.004, d.y) * ease(0.75, 0.15, f.a); c = mix(c, f.rgb, f.a); vec4 h = HALF_RES_COLOR * (1.0 - f.a * 0.93) * (1.0 - 0.82 * disc * star_limb * land_star.w); c = c * (1.0 - h.a) + h.rgb;
		} else { vec4 f = front(d); c = mix(c, f.rgb, f.a); vec4 k = clouds(d, eye, 0.5, 10); c = c * k.a + k.rgb * cloud_tint; }
		COLOR = c;
	}
}
