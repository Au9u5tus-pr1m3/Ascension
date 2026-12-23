// The gate: a ring where space is folded. Inside the ring lies another sky, outside it the old one.
// A ray that meets the axis at angle a leaves in a new direction; near the ring it is wound round and round,
// so both skies crowd, stretch and repeat towards the rim. The far edge follows the point-lens law (bend = strength / distance),
// which is what makes stars slide aside and gives the Einstein ring.
uniform vec3 gate_axis = vec3(0.0, 0.0, -1.0);
uniform float gate_angle = 0.0;        // angle from the axis to the rim: 0 far away, half pi at the lip, pi when it is behind
uniform float bend_in = 0.30;          // strength inside the ring
uniform float bend_out = 0.20;         // and outside it
uniform float wind_in = 0.0;           // length of the throat still ahead, in ring radii
uniform float wind_out = 0.0;          // length of the throat behind
uniform float rim_power = 1.0;
uniform float hush = 1.0;              // light left in the throat: 1 all, 0 none
uniform float pulse = 0.0;             // light running along the throat
uniform vec3 rim_near = vec3(0.70, 0.84, 1.0);
uniform vec3 rim_far = vec3(1.0, 0.60, 0.27);

struct Bent { bool inside; Ray ray; float dim; float a; float v; vec3 e; float wind; };

Bent bend(vec3 rd, float px) {
	Bent o; float c = clamp(dot(rd, gate_axis), -1.0, 1.0); float a = acos(c);
	vec3 e = rd - gate_axis * c; float el = length(e); e = el > 1e-6 ? e / el : normalize(cross(gate_axis, vec3(0.31, 0.9, 0.2)));
	float sa = max(sin(a), 1e-5);
	float ratio = tan(min(a, 3.1405) * 0.5) / tan(clamp(gate_angle, 1e-5, 3.1405) * 0.5);
	o.inside = ratio < 1.0; o.a = a; o.e = e;
	float v = o.inside ? ratio : 1.0 / ratio; o.v = v; v = min(v, 0.99999);
	float base, turn, slope, s = v / sqrt(1.0 - v * v);
	if (o.inside) {
		base = a; float k = v * v;
		turn = -bend_in * log(1.0 - k) + wind_in * s;
		slope = 1.0 + (bend_in * 2.0 * k / (1.0 - k) + wind_in * s / (1.0 - v * v)) / sa;
	} else {
		base = PI_ - a;
		turn = -bend_out * log(1.0 - v) + wind_out * s;
		slope = 1.0 + (bend_out * v / (1.0 - v) + wind_out * s / (1.0 - v * v)) / sa;
	}
	float phi = base + turn; o.wind = phi;
	float cp = cos(phi), sp = sin(phi); vec3 ax = o.inside ? gate_axis : -gate_axis;
	o.ray.d = ax * cp + e * sp; o.ray.er = e * cp - ax * sp; o.ray.et = cross(gate_axis, e);
	o.ray.px = px; o.ray.ar = px * max(slope, 0.05); o.ray.at = px * max(abs(sp) / sa, 0.02);
	o.dim = 1.0 / (1.0 + 0.10 * max(0.0, phi - PI_));                           // light that has gone round many times is weaker
	return o;
}

// Light trapped at the rim: a few hair-thin threads, bright in some places and almost gone in others.
vec3 rim_light(vec3 rd, float px, Bent b) {
	float d = b.a - gate_angle, g = max(min(gate_angle, PI_ - gate_angle), 1e-5);      // g: how big the ring looks, also once it is behind
	if (abs(d) > 0.5 * g + 0.06) return vec3(0.0);
	vec3 up = normalize(cross(gate_axis, vec3(0.31, 0.9, 0.2))), sd = cross(gate_axis, up);
	vec2 az = vec2(dot(b.e, up), dot(b.e, sd));
	float slow = vnoise(vec3(az * 1.7 + 3.0, clock * 0.05)), mid = vnoise(vec3(az * 5.0, clock * 0.09 + 7.0)), fast = vnoise(vec3(az * 19.0, clock * 0.21 + 11.0));
	float n = sat(slow * 0.62 + mid * 0.30 + fast * 0.18 - 0.05), far = smoothstep(0.002, 0.03, g);
	float arcs = pow(abs(dot(az, vec2(0.829, 0.559))), 7.0) + 0.30 * pow(sat(dot(az, vec2(-0.45, 0.893))), 9.0);       // brightest where the galaxy crosses behind
	vec3 c = vec3(0.0);
	for (int i = 0; i < 4; i++) {
		float side = float(i) - 1.4, off = g * 0.011 * side * abs(side) * (1.0 + 0.5 * (mid - 0.5)), w = max(px * (0.55 + 0.25 * float(i == 1)), g * 0.0011);
		float lit = i == 1 ? 0.016 + 0.10 * n * n + arcs * (0.10 + 3.0 * n * n) : pow(sat(n + 0.35 * sin(float(i) * 2.1 + slow * 9.0)), 3.0) * (0.06 + 0.94 * arcs);
		c += mix(rim_far, rim_near, smoothstep(-0.9, 0.9, side)) * exp(-0.5 * sq((d - off) / w)) * lit * min(1.0, g * 0.0011 / (px * 0.55) + 0.55);
	}
	float s = abs(d) / (g * 0.045 + 0.0012);
	c = c * mix(1.0, 2.9, far) + mix(rim_far, rim_near, smoothstep(-0.25, 0.25, d / (g * 0.05 + 0.001))) * (0.044 / (1.0 + s * s) + 0.006 * exp(-s * 0.26)) * (0.25 + 1.1 * n * (0.4 + 0.6 * arcs)) * mix(6.0, 1.0, far);
	if (far < 1.0) {                                                                // seen from very far: a warm point, and the faint ring of starlight a lens throws round itself
		float e = sqrt(bend_out * g), q = (b.a - e) / (px * 0.9 + e * 0.11), h = vnoise(vec3(az * 2.6, clock * 0.42));
		c += (mix(rim_far, rim_near, h) * exp(-q * q) * 0.034 * (0.25 + 1.5 * h * h) + rim_far * (0.10 * exp(-b.a / (e * 0.16)) + 0.016 * exp(-b.a / (e * 0.62))) * (0.75 + 0.5 * mid)) * (1.0 - far);
	}
	return c * rim_power;
}

// Pulses of light run down the throat. They wake the bent sky as they pass, so what lights up is always real starlight.
float throat_gain(Bent b) {
	if (pulse <= 0.0) return 1.0;
	float z = log(1.0 / max(tan(min(b.a, 1.50)), 0.02)), wave = 0.0;                  // how deep, in ring radii, on a log scale
	for (int i = 0; i < 4; i++) { float f = fract(clock * 0.085 + float(i) * 0.25), c = mix(3.6, -2.2, f); wave += exp(-sq((z - c) / 0.42)) * smoothstep(0.0, 0.15, f) * (1.0 - smoothstep(0.82, 1.0, f)); }
	return 1.0 + pulse * (2.5 + 15.0 * wave) * smoothstep(0.5, 2.6, b.wind - (b.inside ? b.a : PI_ - b.a));
}
