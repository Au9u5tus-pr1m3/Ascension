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
uniform float in_gain = 1.0;
uniform float out_gain = 1.0;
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

// The bright thread of light trapped at the rim, and the hoops of light that run down the throat.
vec3 rim_light(vec3 rd, float px, Bent b) {
	float a = b.a, d = a - gate_angle, w = max(px * 0.85, gate_angle * 0.0045 + 0.00035);
	vec3 up = normalize(cross(gate_axis, vec3(0.31, 0.9, 0.2))), sd = cross(gate_axis, up);
	float az = atan(dot(b.e, sd), dot(b.e, up));
	float n = vnoise(vec3(cos(az) * 3.2, sin(az) * 3.2, clock * 0.11)) * 0.65 + vnoise(vec3(cos(az) * 11.0, sin(az) * 11.0, clock * 0.23 + 4.0)) * 0.35;
	float thread = exp(-0.5 * sq(d / w)) * (0.35 + 1.5 * n * n);
	float soft = 1.0 / (1.0 + sq(d / (w * 5.0 + gate_angle * 0.02)));
	vec3 c = mix(rim_far, rim_near, smoothstep(-w * 1.5, w * 1.5, d)) * thread * 5.5 + mix(rim_far, rim_near, smoothstep(-0.02, 0.02, d)) * soft * 0.10 * (0.5 + n);
	return c * rim_power;
}

vec3 throat_light(Bent b, float px) {
	if (pulse <= 0.0) return vec3(0.0);
	vec3 c = vec3(0.0);
	vec3 up = normalize(cross(gate_axis, vec3(0.31, 0.9, 0.2))), sd = cross(gate_axis, up);
	float az = atan(dot(b.e, sd), dot(b.e, up)), t = tan(min(b.a, 1.55));
	for (int i = 0; i < 7; i++) {                                               // hoops at different depths, coming towards us and passing
		vec3 r = rnd3(ivec3(i, 5, 91)); float z = fract(r.x + clock * (0.030 + 0.030 * r.y));
		float depth = mix(16.0, 0.35, z * z * (3.0 - 2.0 * z)), at = 1.0 / depth;    // seen at this slope from the axis
		float w = max(px * 1.4, 0.010 * at + 0.0025), x = (t - at) / w;
		float n = vnoise(vec3(cos(az + r.z * 6.0) * 2.3, sin(az + r.z * 6.0) * 2.3, float(i) * 7.0 + clock * 0.35));
		float tail = x > 0.0 ? exp(-x * 0.16) : exp(-x * x * 0.7);
		c += mix(rim_near, rim_far, smoothstep(0.35, 0.8, r.z + 0.25 * n)) * tail * smoothstep(0.38, 0.85, n) * smoothstep(0.0, 0.12, z) * (1.0 - smoothstep(0.86, 1.0, z)) * (0.35 + 0.65 * r.y);
	}
	return c * pulse;
}
