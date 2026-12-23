// What the eye sees at a water surface: the ground through it, the sky and the land in it, and foam on it.
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_of : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 swallow = vec3(0.42, 0.075, 0.055);        // what a metre of it takes from red, green and blue
uniform vec3 body : source_color = vec3(0.10, 0.36, 0.36);
uniform float mirror_steps = 14.0;

vec3 seen_at(vec2 uv, mat4 inv) { float z = textureLod(depth_of, uv, 0.0).r; vec4 v = inv * vec4(uv * 2.0 - 1.0, z, 1.0); return v.xyz / v.w; }
/// The land mirrored in the water. Returns colour and how sure it is. All in view space.
vec4 mirrored(vec3 p, vec3 r, mat4 proj, mat4 inv, float jitter, float blur) {
	float t = 0.25 + jitter * 0.5, step_ = 0.5; vec3 hit = vec3(0.0); float ok = 0.0; vec2 uv = vec2(0.0);
	for (float i = 0.0; i < mirror_steps; i++) {
		vec3 q = p + r * t; if (q.z > -0.05) break; vec4 c = proj * vec4(q, 1.0); uv = c.xy / c.w * 0.5 + 0.5; if (any(lessThan(uv, vec2(0.0))) || any(greaterThan(uv, vec2(1.0)))) break;
		vec3 s = seen_at(uv, inv); float d = s.z - q.z; if (d > 0.0 && d < step_ * 1.6 + 0.35 && s.z < -0.1) {
			float a = t - step_, b = t; for (int k = 0; k < 4; k++) { float m = (a + b) * 0.5; vec3 e = p + r * m; vec4 f = proj * vec4(e, 1.0); vec2 u2 = f.xy / f.w * 0.5 + 0.5; if (seen_at(u2, inv).z > e.z) b = m; else a = m; uv = u2; } ok = 1.0; break; }
		t += step_; step_ *= 1.45;
	}
	if (ok < 0.5) return vec4(0.0); vec2 e = smoothstep(vec2(0.0), vec2(0.10, 0.06), uv) * smoothstep(vec2(0.0), vec2(0.10, 0.06), 1.0 - uv); return vec4(textureLod(screen, uv, blur).rgb, e.x * e.y);
}
