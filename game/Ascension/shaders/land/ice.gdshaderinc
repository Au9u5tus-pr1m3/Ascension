// Ice, and the world that is mirrored in it. Needs air.gdshaderinc first.
uniform sampler2DArray tex_a : source_color, filter_linear_mipmap_anisotropic, repeat_enable;   // clear, wall, rubble, frost, crust, bloom
uniform sampler2DArray tex_n : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D globe_map : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D globe_cloud : filter_linear_mipmap, repeat_enable;
uniform vec4 globe_way = vec4(0.0, 1.0, 0.0, 0.0);      // way to the ocean world, and half its width in radians
uniform mat3 globe_turn = mat3(1.0);
const vec3 DEEP = vec3(0.0025, 0.0165, 0.0330);            // what is left of light a few metres down
const vec3 INNER = vec3(0.050, 0.205, 0.350);           // light that has been inside the ice and come out again

/// The ocean world as a mirror shows it: the more blurred, the rougher the mirror.
vec3 globe_in(vec3 d, float blur) {
	float c = dot(d, globe_way.xyz); if (c <= 0.0 || globe_way.w <= 0.0) return vec3(0.0); float s = sin(globe_way.w), w = clamp(blur, 0.004, 1.2); vec3 o = (d - globe_way.xyz * c) / s; float r = length(o), in_ = 1.0 - ease(1.0 - w * 0.6, 1.0 + w, r); if (in_ <= 0.0) return vec3(0.0);
	r = min(r, 0.995); vec3 n = normalize(o / max(length(o), 1e-4) * r - globe_way.xyz * sqrt(1.0 - r * r)), q = globe_turn * n; vec2 uv = vec2(atan(q.x, q.z) / TAU + 0.5, acos(clamp(q.y, -1.0, 1.0)) / PI); float l = 2.5 + 5.0 * min(w, 1.0), mu = max(dot(n, land_star.xyz), 0.0);
	vec3 a = textureLod(globe_map, uv, l).rgb * 0.55 + vec3(0.002, 0.012, 0.018); float k = textureLod(globe_cloud, uv, l).r; a = mix(a, vec3(0.72, 0.76, 0.80), ease(0.10, 0.85, k)); float rim = pow(r, 6.0); return (a * mu + vec3(0.10, 0.22, 0.42) * rim * ease(-0.15, 0.4, mu)) * land_star_col.rgb * in_;
}
/// Light from the ocean world on a surface that faces n.
vec3 globe_shine(vec3 n) { float k = clamp(dot(n, globe_way.xyz) * 0.62 + 0.38, 0.0, 1.0); return vec3(0.040, 0.066, 0.092) * k * k * land_star_col.g; }

/// Grains of frost: each one a tiny mirror with its own lean. h is half way between the star and the eye.
float grains(vec2 p, vec3 h, vec3 n, float dist) {
	float l = max(log2(max(dist, 0.7) * 1.15), 0.0), k = floor(l), f = l - k, o = 0.0;
	for (int i = 0; i < 2; i++) {
		vec2 q = p / (0.0022 * exp2(k + float(i))), c = floor(q), m = mod(c, 1024.0); vec3 r = fract(sin(vec3(dot(m, vec2(12.71, 31.17)), dot(m, vec2(26.95, 18.33)), dot(m, vec2(41.92, 37.19)))) * 4375.85453);
		vec3 a = normalize(n + (r - 0.5) * vec3(1.5, 0.7, 1.5)); float s = max(dot(a, h), 0.0); o += exp(-(1.0 - s) * 2600.0) * ease(0.5, 0.15, length(q - c - 0.5)) * (i == 0 ? 1.0 - f : f);
	}
	return o;
}

/// Looking down into clear ice: sheets of old cracks at three depths, slipping past each other as he walks. s = size of the picture on the ground.
vec3 into_ice(vec2 p, vec3 v, vec3 n, float s, vec2 gx, vec2 gy, float dist, float cloudy) {
	vec3 r = refract(v, n, 0.763); r.y = min(r.y, -0.25); vec3 c = DEEP * 0.6, seen = vec3(1.0); vec2 step_ = r.xz / -r.y; float far = ease(70.0, 20.0, dist);
	for (int i = 0; i < 3; i++) {
		float d = i == 0 ? 0.10 : i == 1 ? 0.42 : 1.35, z = i == 0 ? 1.0 : i == 1 ? 0.63 : 0.34; mat2 m = i == 0 ? mat2(1.0) : i == 1 ? mat2(vec2(0.2, 0.98), vec2(-0.98, 0.2)) : mat2(vec2(-0.76, 0.65), vec2(-0.65, -0.76));
		vec2 q = (m * (p + step_ * d)) * s * z + float(i) * 0.37; float b = 1.0 + float(i) * 1.7; vec3 t = textureGrad(tex_a, vec3(q, 0.0), m * gx * s * z * b, m * gy * s * z * b).rgb; float some = i == 0 ? ease(0.34, 0.62, textureLod(noise4, p / 13.0, 0.0).b) : 1.0, w = ease(mix(0.44, 0.24, some), mix(0.86, 0.68, some), t.g) * mix(0.55, 1.0, some) * exp(-d * 1.15) * mix(1.0, far, float(i) * 0.5);
		c += seen * (vec3(0.42, 0.62, 0.70) * exp(-vec3(3.4, 1.05, 0.60) * d) * w * (i == 0 ? 1.0 : 0.62) + INNER * 0.09 * t.g * exp(-d * 1.6)); seen *= 1.0 - 0.72 * w; if (i == 0) seen *= mix(vec3(1.0), vec3(0.35, 0.55, 0.62), cloudy);
	}
	return c;
}
