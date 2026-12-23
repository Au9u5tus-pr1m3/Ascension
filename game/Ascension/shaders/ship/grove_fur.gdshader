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
varying float layer; varying vec2 at; varying float here; varying float hump; varying float edge;
void vertex() {
	layer = INSTANCE_CUSTOM.x; at = VERTEX.xz; float a = UV.y; here = smoothstep(a * 0.84, a * 0.84 + 0.15, grow); edge = 1.0 - smoothstep(a * 0.84 + 0.06, a * 0.84 + 0.30, grow); hump = UV.x; float shore = length(at - pool.xy) - pool.z; here *= smoothstep(0.004, 0.030, shore + 0.012 * sin(at.x * 61.0) * sin(at.y * 53.0)); hump *= smoothstep(0.0, 0.10, shore);
	VERTEX.y += hump * 0.030 * here; float h = mix(0.0075, 0.0150, hump) * here; VERTEX += NORMAL * h * layer; vec2 w = vec2(sin(TIME * 0.8 + at.x * 14.0 + at.y * 6.0), cos(TIME * 0.7 + at.y * 13.0)); VERTEX.xz += w * 0.0011 * layer * layer;
}
float shoots(vec2 p, float cells, float k, out vec2 lean, out float id) {
	vec2 g = p * cells; vec2 c = floor(g); vec2 f = fract(g) - 0.5; id = hash1(c.x * 12.7 + c.y * 78.2); vec2 o = (vec2(hash1(id * 71.0), hash1(id * 33.0)) - 0.5) * 0.55; f -= o; f -= (vec2(hash1(id * 17.0), hash1(id * 29.0)) - 0.5) * k * 0.55; float top = 0.42 + 0.58 * hash1(id * 53.0); lean = f; float r = 0.46 * sqrt(max(0.0, 1.0 - k / top)); float far = smoothstep(0.7, 1.8, max(fwidth(g.x), fwidth(g.y))); r = mix(r, step(k, top) * 0.8, far); return step(length(f), r) * step(k, top);
}
void fragment() {
	if (here < 0.03) discard; { vec2 r = at - pool.xy; float n = texture(tex_masks, at * 6.0).r * 0.030; if (length(r) < pool.z + n - 0.004) discard; } vec2 l1, l2; float i1, i2; float a = shoots(at, 430.0, layer, l1, i1); float b = shoots(at.yx + 0.013, 350.0, layer, l2, i2); if (layer > 0.03 && a + b < 0.5) discard;
	vec2 lean = a > 0.5 ? l1 : l2; float id = a > 0.5 ? i1 : i2; vec4 big = texture(tex_masks, at * 1.1); vec4 mid = texture(tex_masks, at * 4.0 + 0.3);
	float t = pow(layer, 1.15); vec3 col = mix(deep, light, t * (0.70 + 0.45 * mid.r)); col = mix(col, gold, smoothstep(0.55, 0.85, big.r) * t * 0.55 + edge * t * 0.45 + step(0.93, id) * t * 0.6); col *= 0.78 + 0.44 * hash1(id * 5.0);
	ALBEDO = col; NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(lean.x, 0.0, lean.y, 0.0)).xyz * 0.95 * t);
	AO = mix(0.12, 1.0, t); AO_LIGHT_AFFECT = 0.75; BACKLIGHT = light * vec3(1.3, 1.1, 0.4) * t * 0.55; ROUGHNESS = mix(0.80, 0.42, wet * t); SPECULAR = 0.32;
	float bead = step(0.965, hash1(id * 97.0)) * step(0.80, layer); ROUGHNESS = mix(ROUGHNESS, 0.05, bead); SPECULAR = mix(SPECULAR, 0.9, bead);
	EMISSION = light * t * (0.012 + 0.05 * edge);
}
