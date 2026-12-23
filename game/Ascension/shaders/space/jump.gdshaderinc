// The jump: what space looks like once the ship lets go and falls through the gate.
// Stars are drawn out into lines that run away from one point ahead; then the light of both skies closes round into a tunnel.
// Everything is worked out along the axis: a thing at distance r from the axis and z ahead is seen at an angle whose cotangent is z / r,
// so lines, walls and rings all move past exactly as they would.
uniform float jump = 0.0;         // 0 the sky as it is, 1 nothing but the jump
uniform float rush = 0.0;         // how far the ship has come along the axis, in radii of the tunnel
uniform float draw_out = 0.0;     // how long each star is drawn out: 0 a point, 1 a line with no end
uniform float throat = 0.0;       // 0 open space, 1 inside the tunnel
uniform float warm = 0.0;         // 0 the cold light of home, 1 the light of the far star
uniform float mouth = 0.0;        // the way out, growing ahead: 0 a point, 1 all round
uniform float flare = 0.0;        // the burst as it takes hold and as it lets go
uniform vec3 jump_axis = vec3(0.0, 0.0, -1.0);
uniform vec3 cold_light = vec3(0.42, 0.66, 1.0);
uniform vec3 warm_light = vec3(1.0, 0.56, 0.24);

vec3 star_lines(vec2 az, float turn, float ct, float sn, float px, float count, int seed, float period, float speed, float thick, float gain) {
	float a = (turn + 0.5) * count, id = floor(a), f = a - id; vec3 r = rnd3(ivec3(int(id), seed, 5));
	float rad = mix(0.22, 2.4, r.x * sqrt(r.x)), q = (ct * rad + rush * speed) / period + r.y * 31.0, cell = floor(q); q -= cell;
	vec3 s = rnd3(ivec3(int(id), seed + 1, int(cell))); if (s.x > 0.72) return vec3(0.0);
	float foot = rad * px / max(sn * sn, 1e-5) / period, keep = 1.0 - smoothstep(0.10, 0.55, foot); if (keep <= 0.0) return vec3(0.0);       // far ahead the lines are finer than the picture
	float len = mix(0.012, mix(0.45, 0.92, s.y), draw_out), edge = max(foot, len * 0.10);
	float body = smoothstep(0.0, edge, q) * (1.0 - smoothstep(len, len + edge * 1.5 + 0.02 * draw_out, q)) * mix(1.0, 0.35 + 0.65 * q / max(len, 0.001), draw_out * 0.7);
	float wide = thick / rad, pw = px / max(sn, 1e-4), w = max(wide, pw * 0.62), off = (f - 0.5 - (r.z - 0.5) * 0.6) / count * TAU_;
	float across = exp(-0.5 * sq(off / w)) * (wide / w);
	float near = 1.0 / (0.25 + rad * rad * (1.0 + 0.10 * ct * ct));                                         // close ones are brighter
	vec3 tint = mix(cold_light, warm_light, clamp(warm * 1.35 - 0.35 * s.z, 0.0, 1.0)); tint = mix(tint, vec3(1.0), 0.30 + 0.45 * s.z * s.z);
	return tint * (body * across * near * keep * gain * (0.25 + 2.2 * s.z * s.z * s.z + 0.8 * s.y));
}

// Cloud drawn into threads by speed: noise that is short round the tunnel and long along it.
float threads(vec2 az, float z, float fine, float along, float seed) { return vnoise(vec3(az * fine + seed, z * along)); }

vec3 the_jump(vec3 rd, float px) {
	vec3 ax = jump_axis; float c = clamp(dot(rd, ax), -0.99999, 0.99999), sn = sqrt(1.0 - c * c), ct = c / max(sn, 1e-4);
	vec3 up = normalize(cross(ax, vec3(0.31, 0.9, 0.2))), sd = cross(ax, up), e = (rd - ax * c) / max(sn, 1e-4);
	// the tunnel turns slowly, more the further ahead you look
	float deep = log(1.0 + max(ct, 0.0)), sway = throat * (0.32 * deep + clock * 0.045), cs = cos(sway), ss = sin(sway); vec2 az = vec2(dot(e, up), dot(e, sd)); az = vec2(az.x * cs - az.y * ss, az.x * ss + az.y * cs); float turn = atan(az.y, az.x) / TAU_;
	vec3 col = vec3(0.0);
	float strong = mix(1.0, 0.26, throat), thin = mix(1.0, 0.50, throat);
	col += star_lines(az, turn, ct, sn, px, 113.0, 301, 26.0, 1.0, 0.0026 * thin, 0.85) * strong;
	col += star_lines(az, turn, ct, sn, px, 331.0, 317, 41.0, 1.0, 0.0019 * thin, 0.60) * strong;
	col += star_lines(az, turn, ct, sn, px, 811.0, 331, 63.0, 1.0, 0.0013 * thin, 0.48) * strong;
	if (throat > 0.0) {
		float z = ct + rush * 0.55, behind = smoothstep(-2.5, 0.4, ct), ahead = max(ct, 0.0);
		float big = threads(az, z, 1.1, 0.045, 3.0), mid = threads(az, z, 3.2, 0.085, 11.0), fine = threads(az, z, 9.0, 0.13, 23.0), hair = threads(az, z, 31.0, 0.20, 37.0), dust = threads(az, z, 74.0, 0.30, 53.0);
		// broad bands of light and dark, and threads inside the bands
		float band = smoothstep(0.44, 0.80, big * 0.55 + mid * 0.45), veil = band * (0.25 + 0.75 * fine) * (0.35 + 0.65 * hair), bright = pow(sat(band * 0.5 + fine * 0.45 + hair * 0.35 - 0.52), 2.2) * (0.4 + 1.2 * dust);
		float far = exp(-ahead * 0.11), hue = clamp(warm + (mid - 0.5) * 1.1 * (1.0 - abs(warm * 2.0 - 1.0)) + 0.35 * smoothstep(3.0, 14.0, ct) * (1.0 - warm) * step(0.05, warm), 0.0, 1.0);
		vec3 wall = mix(vec3(0.13, 0.36, 0.95), vec3(1.0, 0.34, 0.07), hue), hot = mix(wall, vec3(1.0), 0.38);
		col += (wall * (0.016 + 0.34 * veil) + hot * bright * 1.9) * mix(0.75, 1.0, far) * behind * throat;
		// rings of light the ship flies through, thinning as they come
		float ring = z / 14.0; ring = abs(ring - floor(ring) - 0.5) * 14.0; col += hot * exp(-sq(ring / (0.16 + 0.06 * abs(ct)))) * (0.02 + 0.34 * mid * mid) * far * behind * throat;
		// the glow at the end, where all of it runs together
		float t = sn / max(c, 0.02); if (c > 0.0) col += (mix(wall, vec3(1.0), 0.35) * 0.34 * exp(-t * 4.2) + mix(wall, vec3(1.0), 0.6) * (0.75 * exp(-t / 0.045) + 2.6 * exp(-sq(t / 0.016)))) * throat;
	}
	return col;
}
// The burst of light ahead as the jump takes hold, and again as it lets go.
vec3 burst(vec3 rd) {
	float c = dot(rd, jump_axis), t = c > 0.0 ? sqrt(max(1.0 - c * c, 0.0)) / max(c, 0.02) : 40.0; vec3 hot = mix(mix(cold_light, warm_light, warm), vec3(1.0), 0.62);
	return hot * flare * (2.6 * exp(-t * 5.0) + 0.42 * exp(-t * 1.1) + 0.015);
}
