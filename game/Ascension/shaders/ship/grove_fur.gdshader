shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx, shadows_disabled;
// Moss as it looks with your nose in it. The same bed is drawn many times, each layer a little higher (INSTANCE_CUSTOM.x), and every layer keeps only the cut ends of its shoots.
// UV: x how high the cushion stands here, y when the moss gets here.
#include "res://shaders/ship/grove_life.gdshaderinc"
uniform vec3 deep : source_color = vec3(0.014, 0.048, 0.006);
uniform vec3 light : source_color = vec3(0.255, 0.42, 0.055);
uniform vec3 gold : source_color = vec3(0.50, 0.50, 0.12);
uniform float grow = 0.0;
uniform vec3 pool = vec3(0.0, 0.0, 0.17);     // x, z and radius of the water it stops at
varying float layer; varying vec2 at; varying float here; varying float hump; varying float wait; varying float bank;
void vertex() {
	layer = INSTANCE_CUSTOM.x; at = VERTEX.xz; float a = UV.y; here = smoothstep(a * 0.84 - 0.05, a * 0.84 + 0.15, grow); wait = a * 0.84; hump = UV.x; float shore = length(at - pool.xy) - pool.z; bank = smoothstep(0.004, 0.030, shore + 0.012 * sin(at.x * 61.0) * sin(at.y * 53.0)); here *= bank; hump *= smoothstep(0.0, 0.10, shore);
	VERTEX.y += hump * 0.030 * here; float h = mix(0.0075, 0.0150, hump) * here; VERTEX += NORMAL * h * layer; vec2 w = vec2(sin(TIME * 0.8 + at.x * 14.0 + at.y * 6.0), cos(TIME * 0.7 + at.y * 13.0)); VERTEX.xz += w * 0.0011 * layer * layer;
}
float shoots(vec2 p, float cells, float k, out vec2 lean, out float id) {
	vec2 g = p * cells; vec2 c = floor(g); vec2 f = fract(g) - 0.5; id = hash1(c.x * 12.7 + c.y * 78.2); vec2 o = (vec2(hash1(id * 71.0), hash1(id * 33.0)) - 0.5) * 0.55; f -= o; f -= (vec2(hash1(id * 17.0), hash1(id * 29.0)) - 0.5) * k * 0.55; float top = 0.42 + 0.58 * hash1(id * 53.0); lean = f; float r = 0.46 * sqrt(max(0.0, 1.0 - k / top)); float far = smoothstep(0.7, 1.8, max(fwidth(g.x), fwidth(g.y))); r = mix(r, step(k, top) * 0.8, far); return step(length(f), r) * step(k, top);
}
void fragment() {
	// the border of the carpet: ragged, its youngest shoots short and golden
	float ragged = texture(tex_masks, at * 2.7).r - 0.5 + (texture(tex_masks, at * 9.0 + 0.4).r - 0.5) * 0.5; float age = grow + ragged * 0.16 - wait; float tall = smoothstep(0.0, 0.15, age) * bank; float edge = 1.0 - smoothstep(0.02, 0.17, age);
	if (tall < 0.05) discard; { vec2 r = at - pool.xy; float n = texture(tex_masks, at * 6.0).r * 0.030; if (length(r) < pool.z + n - 0.004) discard; }
	vec3 dew = layer > 0.84 ? beads(at * 74.0 + 3.0, 0.17 * wet * smoothstep(0.10, 0.35, age)) : vec3(0.0);
	vec2 l1, l2; float i1, i2; float cut = layer / max(tall, 0.05); float a = shoots(at, 430.0, min(cut, 1.0), l1, i1); float b = shoots(at.yx + 0.013, 350.0, min(cut, 1.0), l2, i2); if (dew.z < 0.5 && layer > 0.03 && (a + b < 0.5 || cut > 1.0)) discard;
	vec2 lean = a > 0.5 ? l1 : l2; float id = a > 0.5 ? i1 : i2; vec4 big = texture(tex_masks, at * 1.1); vec4 mid = texture(tex_masks, at * 4.0 + 0.3); float kind = texture(tex_masks, at * 0.8 + 0.57).r;
	float t = pow(layer, 1.15); vec3 tip = mix(light, light * vec3(0.52, 0.80, 0.95), smoothstep(0.42, 0.60, kind)); vec3 col = mix(deep, tip, t * (0.62 + 0.55 * mid.r)); col = mix(col, gold, smoothstep(0.58, 0.86, big.r) * t * 0.40 + edge * t * 0.42 + step(0.95, id) * t * 0.6); col *= 0.74 + 0.48 * hash1(id * 5.0);
	NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(lean.x, 0.0, lean.y, 0.0)).xyz * 0.95 * t);
	AO = mix(0.12, 1.0, t); AO_LIGHT_AFFECT = 0.75; BACKLIGHT = light * vec3(1.2, 1.1, 0.4) * t * 0.50; ROUGHNESS = mix(0.80, 0.42, wet * t); SPECULAR = 0.32;
	EMISSION = light * t * (0.012 + 0.05 * edge);
	// every so often a drop sits on the tips: dark where it lets you see through, one hard point of lamp in it
	if (dew.z > 0.5) { vec3 nw = normalize(vec3(dew.x, 0.75, dew.y)); vec3 nv = normalize((VIEW_MATRIX * vec4(nw, 0.0)).xyz); vec3 lamp = normalize((VIEW_MATRIX * vec4(0.18, 0.95, -0.12, 0.0)).xyz); float h = max(dot(nv, normalize(lamp + VIEW)), 0.0); float rim = pow(1.0 - max(dot(nv, VIEW), 0.0), 3.0);
		col = mix(deep, tip, 0.35 + 0.65 * smoothstep(0.4, -0.7, dot(dew.xy, vec2(-0.5, 0.2)))); NORMAL = nv; ROUGHNESS = 0.08; SPECULAR = 0.55; BACKLIGHT = vec3(0.0); EMISSION = vec3(1.0, 0.96, 0.84) * (pow(h, 140.0) * 2.4 + rim * 0.10) * wet; }
	ALBEDO = col;
}
