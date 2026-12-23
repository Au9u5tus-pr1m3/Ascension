shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Old oiled oak. Rings are cut from one imagined trunk, so every face of a board agrees with the next.
uniform vec3 along = vec3(0.0, 0.0, 1.0);      // the way the grain runs
uniform vec3 pith = vec3(0.0);                  // a point on the middle line of the trunk
uniform vec3 early : source_color = vec3(0.45, 0.27, 0.14);
uniform vec3 late : source_color = vec3(0.20, 0.10, 0.045);
uniform vec3 bare : source_color = vec3(0.55, 0.38, 0.23);
uniform float rings = 46.0;
uniform float polish = 0.5;
uniform float worn = 0.6;
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_scratch_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp;
varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; }
vec4 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy) * w.x + texture(t, p.xz + 0.37) * w.y + texture(t, p.xy + 0.71) * w.z; }
void fragment() {
	vec3 n = normalize(ln); vec3 w = pow(abs(n), vec3(5.0)); w /= (w.x + w.y + w.z);
	vec3 off = vec3(COLOR.b * 0.21, COLOR.b * 0.13, COLOR.b * 1.7);
	vec3 a = normalize(along); vec3 u = normalize(cross(a, abs(a.y) > 0.9 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 1.0, 0.0))); vec3 v = cross(a, u);
	vec3 p = lp + off - pith; vec3 q = vec3(dot(p, u), dot(p, v), dot(p, a));
	vec4 slow = texture(tex_masks, vec2(q.z * 0.10, q.x * 0.5 + q.y * 0.3)); vec4 mid = texture(tex_masks, vec2(q.z * 0.35, (q.x + q.y) * 1.4));
	vec2 c = q.xy + (vec2(slow.r, slow.b) - 0.5) * 0.10 + (vec2(mid.r, mid.b) - 0.5) * 0.012;
	float r = length(c) * rings; float ring = fract(r); float band = smoothstep(0.15, 0.85, ring) * (1.0 - smoothstep(0.93, 1.0, ring)); band *= clamp(1.5 - fwidth(r) * 1.4, 0.0, 1.0);
	vec4 fib = texture(tex_masks, vec2(q.z * 0.9, dot(q.xy, vec2(9.0, 7.0)))); vec4 pore = texture(tex_masks, vec2(q.z * 2.2, dot(q.xy, vec2(31.0, 23.0))));
	vec4 big = tri(tex_masks, lp * 0.8 + off, w); vec4 fine = tri(tex_masks, lp * 2.4 + off, w);
	float pores = smoothstep(0.62, 0.80, pore.a) * (0.35 + 0.65 * (1.0 - band));
	vec3 col = mix(early, late, band * 0.58 + (fib.a - 0.5) * 0.22); col = mix(col, late * 0.45, pores * 0.38); col *= 0.80 + 0.42 * slow.r + (COLOR.b - 0.5) * 0.24;
	float rub = clamp(COLOR.g * smoothstep(0.25, 0.6, big.r * 0.6 + fine.r * 0.5) + smoothstep(0.60, 0.82, big.r) * 0.45, 0.0, 1.0) * worn; col = mix(col, bare * (0.75 + 0.4 * fib.a), rub * 0.62);
	float scr = smoothstep(0.45, 0.9, fine.g); col = mix(col, bare * 0.9, scr * 0.28 * worn); float dent = smoothstep(0.66, 0.78, fine.b * 0.7 + big.b * 0.3) * worn; col *= 1.0 - dent * 0.45;
	float dirt = clamp((1.0 - COLOR.r) * 1.2 + smoothstep(0.55, 0.25, big.r) * 0.35, 0.0, 1.0); col *= mix(vec3(1.0), vec3(0.34, 0.26, 0.20), dirt * 0.8);
	vec3 g = (u * (fib.a - 0.5) + v * (pore.a - 0.5)) * 0.16; vec2 s2 = (texture(tex_scratch_n, w.y > 0.5 ? lp.xz * 1.7 : (w.x > w.z ? lp.zy : lp.xy) * 1.7).xy * 2.0 - 1.0) * 0.12; g += w.y > 0.5 ? vec3(s2.x, 0.0, s2.y) : (w.x > w.z ? vec3(0.0, s2.y, s2.x) : vec3(s2.x, s2.y, 0.0));
	NORMAL = normalize((VIEW_MATRIX * vec4(mat3(MODEL_MATRIX) * normalize(n + g), 0.0)).xyz);
	ALBEDO = col; METALLIC = 0.0; SPECULAR = 0.42;
	ROUGHNESS = clamp(mix(0.62, 0.34, polish) + pores * 0.2 + scr * 0.15 + dirt * 0.25 - rub * 0.06 + (big.b - 0.5) * 0.2, 0.2, 0.95);
	AO = mix(1.0, COLOR.r, 0.9); AO_LIGHT_AFFECT = 0.45;
	CLEARCOAT = 0.25 * polish; CLEARCOAT_ROUGHNESS = 0.35;
}
