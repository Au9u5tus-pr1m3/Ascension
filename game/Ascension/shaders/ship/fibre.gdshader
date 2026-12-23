shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx, shadows_disabled;
// Glass fibres with light running through them.
// uv.x runs 0 to 1 along the strand, uv.y is metres along it.
// Vertex colour: r = baked shade, g = how far out it lies in its bundle, b = random per strand.
// mode 1 reuses the same travelling light for the pin lights of the mind archive (uv.y is metres down the canyon).
uniform int mode = 0;
uniform vec3 body : source_color = vec3(0.30, 0.245, 0.195);
uniform vec3 tint : source_color = vec3(1.0, 0.66, 0.34);
uniform float energy = 7.0;
uniform float speed = 1.5;
uniform float spacing = 4.2;
uniform float tail = 9.0;
uniform float busy : hint_range(0.0, 1.0) = 0.55;
uniform float radius = 0.0024;
uniform float sway = 0.007;
instance uniform float live : hint_range(0.0, 1.0) = 1.0;
instance uniform float level : hint_range(0.0, 6.0) = 1.0;
instance uniform float mark : hint_range(0.0, 1.0) = 0.0;
instance uniform vec3 tug = vec3(0.0);
varying float cover;

float hash(float n) { return fract(sin(n * 12.9898) * 43758.5453); }

void vertex() {
	cover = 1.0;
	if (mode == 0) {
		float h = COLOR.b, t = UV.x;
		// the plug end can be pulled about, and the loose middle drifts in the air
		VERTEX += tug * t * t * (3.0 - 2.0 * t);
		float a = sin(t * 3.14159) * sway;
		VERTEX += vec3(sin(TIME * 0.61 + h * 40.0), 0.6 * sin(TIME * 0.83 + h * 71.0), sin(TIME * 0.47 + h * 23.0)) * a;
		// never thinner than a pixel, so far strands shimmer instead of breaking up
		float d = -(MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).z;
		float px = 2.0 * max(d, 0.02) / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
		float want = max(radius, px * 0.62);
		VERTEX += NORMAL * (want - radius);
		cover = clamp(radius / want, 0.0, 1.0);
	}
}

void fragment() {
	float h = COLOR.b;
	if (mode == 1) {
		float x = mod(TIME * 1.7, 46.0) - 8.0 - UV.y;
		float wave = exp(-x * x * 0.35);
		float blink = smoothstep(0.90, 1.0, sin(TIME * (0.25 + h * 0.8) + h * 90.0));
		ALBEDO = vec3(0.0); ROUGHNESS = 1.0; SPECULAR = 0.0;
		EMISSION = tint * energy * level * (0.10 + 0.55 * blink + 1.3 * wave * step(0.35, hash(h * 311.0)));
	} else {
		float shade = mix(0.30, 1.0, COLOR.g) * mix(0.45, 1.0, COLOR.r);
		float dir = h < 0.62 ? 1.0 : -1.0;
		float v = speed * (0.65 + 0.8 * fract(h * 7.13));
		float q = (TIME * v - UV.y * dir) / spacing + h * 13.7;
		float u = fract(q), n = floor(q);
		float on = step(1.0 - busy, hash(n * 0.731 + h * 57.0));
		float pulse = exp(-u * tail) * smoothstep(0.0, 0.012, u) * on;
		float ends = exp(-UV.x * 26.0) + exp(-(1.0 - UV.x) * 26.0);
		float fres = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.0);
		ALBEDO = body * shade * mix(0.55, 1.0, live);
		METALLIC = 0.0;
		ROUGHNESS = 0.26;
		SPECULAR = 0.75;
		AO = COLOR.r * mix(0.5, 1.0, COLOR.g);
		AO_LIGHT_AFFECT = 0.5;
		vec3 glow = tint * energy * live * level * (pulse * (0.7 + 0.6 * h) + ends * 0.035 + 0.004);
		EMISSION = (glow + tint * mark * (0.25 + 0.9 * fres)) * cover;
	}
}
