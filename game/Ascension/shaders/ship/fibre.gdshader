shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx, shadows_disabled;
// Glass fibres with light running through them.
// uv.x runs 0 to 1 along the strand, uv.y is metres along it.
// Vertex colour: r = baked shade, g = how far out it lies in its bundle, b = random per strand.
// mode 1 reuses the same travelling light for the pin lights of the mind archive (uv.y is metres down the canyon).
uniform int mode = 0;
uniform vec3 body : source_color = vec3(0.335, 0.32, 0.305);
uniform vec3 tint : source_color = vec3(1.0, 0.62, 0.27);
uniform float energy = 6.0;
uniform float speed = 1.5;
uniform float spacing = 4.2;
uniform float tail = 6.0;
uniform float busy : hint_range(0.0, 1.0) = 0.42;
uniform float radius = 0.0024;
uniform float sway = 0.007;
uniform float wave = 1.0;
instance uniform float live : hint_range(0.0, 1.0) = 1.0;
instance uniform float level : hint_range(0.0, 6.0) = 1.0;
instance uniform float mark : hint_range(0.0, 1.0) = 0.0;
instance uniform vec3 tug = vec3(0.0);
varying float cover;
#define SWAY
#ifdef CLEAR
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap, repeat_disable;
#endif

// the strand's random is snapped to its stored step, or tiny differences across a triangle would turn the hash into noise
float own(float b) { return floor(b * 255.0 + 0.5) / 255.0; }
float hash(float n) { return fract(sin(n * 12.9898) * 43758.5453); }

void vertex() {
	cover = 1.0;
	if (mode == 0) {
		float h = own(COLOR.b), t = UV.x;
		// the plug end can be pulled about, and the loose middle drifts in the air
		VERTEX += tug * t * t * (3.0 - 2.0 * t);
#ifdef SWAY
		float a = sin(t * 3.14159) * sway;
		VERTEX += vec3(sin(TIME * 0.61 + h * 40.0), 0.6 * sin(TIME * 0.83 + h * 71.0), sin(TIME * 0.47 + h * 23.0)) * a;
#endif
		// never thinner than a pixel, so far strands shimmer instead of breaking up
		float d = -(MODELVIEW_MATRIX * vec4(VERTEX, 1.0)).z;
		float px = 2.0 * max(d, 0.02) / (abs(PROJECTION_MATRIX[1][1]) * VIEWPORT_SIZE.y);
		float want = max(radius, px * 0.62);
		VERTEX += NORMAL * (want - radius);
		cover = clamp(radius / want, 0.0, 1.0);
	}
}

void fragment() {
	float h = own(COLOR.b);
	if (mode == 1) {
		float x = mod(TIME * 1.7, 46.0) - 8.0 - UV.y;
		float w = exp(-x * x * 0.35) * wave * step(0.35, hash(h * 311.0));
		float blink = smoothstep(0.55, 1.0, sin(TIME * (0.25 + h * 0.8) + h * 90.0));
		ALBEDO = vec3(0.0); ROUGHNESS = 1.0; SPECULAR = 0.0;
		EMISSION = tint * energy * level * (0.06 + 0.5 * blink * blink + 1.6 * w);
	} else {
		float deep = mix(0.22, 1.0, COLOR.g);
		float shade = deep * mix(0.5, 1.0, COLOR.r);
		float dir = h < 0.62 ? 1.0 : -1.0;
		float v = speed * (0.65 + 0.8 * fract(h * 7.13));
		float q = (TIME * v - UV.y * dir) / spacing + h * 13.7;
		float u = fract(q), n = floor(q);
		float on = step(1.0 - busy, hash(n * 0.731 + h * 57.0));
		float pulse = exp(-u * tail) * smoothstep(0.0, 0.015, u) * on;
		float ends = exp(-UV.x * 30.0) + exp(-(1.0 - UV.x) * 30.0);
		float nv = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
		float fres = pow(1.0 - nv, 2.0);
		// a glass thread: dark through the middle, bright at its rims, a hard glint along it
		vec3 tone = mix(body, body.brg, 0.10 * (fract(h * 31.7) - 0.5));
		ALBEDO = tone * shade * mix(0.45, 1.0, fres) * mix(0.5, 1.0, live) * mix(0.6, 1.0, cover);
		BACKLIGHT = tone * 0.35 * deep;
		METALLIC = 0.0;
		ROUGHNESS = mix(0.17, 0.42, 1.0 - cover);
		SPECULAR = 0.9;
		AO = COLOR.r * mix(0.5, 1.0, COLOR.g);
		AO_LIGHT_AFFECT = 0.5;
		vec3 hot = mix(tint, vec3(1.0, 0.80, 0.55), pulse * 0.35);
		vec3 glow = hot * energy * live * level * (pulse * (0.55 + 0.6 * h) + ends * 0.008 + 0.0025);
		EMISSION = (glow + tint * mark * (0.12 + 0.6 * fres)) * mix(0.55, 1.0, cover);
#ifdef CLEAR
		// close to, it is a clear rod: the room behind shows through it upside down, and light rides in its core
		vec2 aspect = vec2(VIEWPORT_SIZE.y / VIEWPORT_SIZE.x, 1.0);
		vec3 room = VIEWPORT_SIZE.x == VIEWPORT_SIZE.y ? vec3(0.02) : textureLod(screen, SCREEN_UV - vec2(NORMAL.x, -NORMAL.y) * aspect * 0.045, 1.0).rgb;
		float core = pow(nv, 1.5);
		ALBEDO = tone * mix(0.10, 0.22, live) * (0.3 + 0.7 * fres);
		BACKLIGHT = vec3(0.0);
		ROUGHNESS = 0.34;
		SPECULAR = 0.35;
		EMISSION = room * mix(vec3(0.80, 0.74, 0.66), vec3(0.22, 0.20, 0.18), fres) * mix(0.75, 1.0, live)
			+ tint * energy * live * level * (pulse * (0.35 + 1.1 * core) + ends * 0.01 + 0.012 * core)
			+ tint * mark * (0.10 + 0.8 * fres);
#endif
	}
}
