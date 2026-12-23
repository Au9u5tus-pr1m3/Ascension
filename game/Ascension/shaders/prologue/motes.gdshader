shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
uniform float clock = 0.0;
// Embers, dust and marine snow in a box that wraps round. INSTANCE_CUSTOM: random xyz, size.
uniform vec3 box = vec3(6.0, 4.0, 6.0); uniform vec3 flow = vec3(0.1, 0.2, 0.0); uniform float wander = 0.3; uniform float size = 0.006; uniform vec3 tint : source_color = vec3(1.0, 0.5, 0.15); uniform float energy = 6.0; uniform float flicker = 0.4; uniform float streak = 0.0; uniform float fade_low = 0.0;
varying float a; varying float s0;
void vertex() {
	vec3 r = INSTANCE_CUSTOM.xyz; s0 = fract(r.x * 13.7 + r.y * 7.9); float sp = 0.5 + s0; vec3 p = fract(r + flow * clock * sp / box) ; vec3 q = (p - 0.5) * box; float t = clock * (0.6 + s0); q += wander * vec3(sin(t * 1.3 + r.y * 40.0), 0.5 * sin(t * 1.7 + r.z * 50.0), cos(t * 1.1 + r.x * 60.0));
	a = smoothstep(0.0, 0.08, p.y) * smoothstep(1.0, 0.8, p.y) * (1.0 - flicker * (0.5 + 0.5 * sin(clock * (9.0 + 14.0 * s0) + r.z * 90.0))); a *= mix(1.0, 1.0 - p.y, fade_low); vec3 w = (MODEL_MATRIX * vec4(q, 1.0)).xyz; vec3 R = INV_VIEW_MATRIX[0].xyz, U = INV_VIEW_MATRIX[1].xyz; vec3 mv = normalize(flow + 1e-4); vec2 m2 = vec2(dot(mv, R), dot(mv, U)); float s = size * INSTANCE_CUSTOM.w;
	vec2 v = VERTEX.xy; v += normalize(m2 + 1e-5) * dot(v, normalize(m2 + 1e-5)) * streak; VERTEX = (inverse(MODEL_MATRIX) * vec4(w + (R * v.x + U * v.y) * s, 1.0)).xyz;
}
void fragment() { vec2 u = UV * 2.0 - 1.0; float r = dot(u, u); ALBEDO = tint * energy; ALPHA = clamp(exp(-r * 3.2) * (1.0 - smoothstep(0.7, 1.0, r)) * a, 0.0, 1.0); }
