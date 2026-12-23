// The light of Noah's room, worked out beforehand and laid on the model by art/parts_cabin.py:
// UV2.x lamps in the ceiling and walls, UV2.y the shelves, CUSTOM0.x the bed, CUSTOM0.y the windows. Cabin.cs turns each up and down.
uniform vec4 lamps = vec4(1.0);
uniform vec3 sky = vec3(0.30, 0.55, 1.0);
uniform vec3 win_at = vec3(-13.5, 1.6, 9.0);
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_scratch_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
const vec3 CEIL = vec3(21.0, 13.4, 7.4); const vec3 SHELF = vec3(6.6, 3.75, 1.75); const vec3 BED = vec3(6.0, 3.6, 1.8);
varying vec4 baked; varying float shade; varying vec3 lp; varying vec3 ln; varying vec3 wp; varying vec3 wn;
#define CARRY lp = VERTEX; ln = NORMAL; wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; wn = normalize(mat3(MODEL_MATRIX) * NORMAL); baked = vec4(UV2, CUSTOM0.xy); shade = COLOR.r;
// light on a surface; nw is its normal with all its relief, in world space
vec3 room_light(vec3 nw, float relief) {
	vec3 g = normalize(wn), tw = normalize(win_at - wp); float up = (nw.y - g.y) * relief; float a = clamp(1.0 + up, 0.2, 2.2), b = clamp(1.0 + (dot(nw, tw) - dot(g, tw)) * relief, 0.15, 2.2);
	return vec3(0.034, 0.028, 0.023) * clamp(shade, 0.0, 1.0) * (0.3 + 0.7 * max(lamps.x, max(lamps.y, lamps.z))) + (CEIL * baked.x * lamps.x + SHELF * baked.y * lamps.y + BED * baked.z * lamps.z) * a + sky * baked.w * b;
}
vec4 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy) * w.x + texture(t, p.xz + 0.37) * w.y + texture(t, p.xy + 0.71) * w.z; }
vec3 tri_n(sampler2D t, vec3 p, vec3 w) {
	vec2 a = texture(t, p.zy).xy * 2.0 - 1.0; vec2 b = texture(t, p.xz + 0.37).xy * 2.0 - 1.0; vec2 c = texture(t, p.xy + 0.71).xy * 2.0 - 1.0;
	return vec3(0.0, a.y, a.x) * w.x + vec3(b.x, 0.0, b.y) * w.y + vec3(c.x, c.y, 0.0) * w.z;
}
vec3 facing3(vec3 n) { vec3 w = pow(abs(n), vec3(5.0)); return w / (w.x + w.y + w.z); }
// relief from a picture laid on by UV, without stored tangents. All in view space.
vec3 relief_uv(vec3 n, vec3 v, vec2 uv, vec2 nm, float k) {
	vec3 p1 = dFdx(v), p2 = dFdy(v); vec2 d1 = dFdx(uv), d2 = dFdy(uv); vec3 q2 = cross(p2, n), q1 = cross(n, p1); vec3 t = q2 * d1.x + q1 * d2.x, b = q2 * d1.y + q1 * d2.y; float m = max(dot(t, t), dot(b, b)); if (m < 1e-20) return n;
	float s = inversesqrt(m); return normalize(n + (t * nm.x - b * nm.y) * s * k);
}
