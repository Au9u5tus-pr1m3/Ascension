// A picture laid on a thing from three sides, one look along each axis (n is the thing's own normal, p the place on it).
// Most faces on this ship look straight along one axis, and there two of the three looks count for nothing. They are not taken: that saves about a tenth
// of the whole picture's time on the graphics card. What a side may count for is brought down by a hundredth first, so that it ends softly and no line shows.
vec3 facing(vec3 n) { vec3 q = n * n, w = q * q * abs(n); return w / (w.x + w.y + w.z); }
vec3 counts(vec3 w) { w = max(w - 0.01, 0.0); return w / (w.x + w.y + w.z); }
// w comes from counts(). The places are worked out before the questions are asked, so that neighbouring points agree on how far apart they are.
vec4 three(sampler2D t, vec2 u, vec2 v, vec2 q, vec3 w) {
	vec4 s = vec4(0.0);
	if (w.x > 0.0) s += texture(t, u) * w.x;
	if (w.y > 0.0) s += texture(t, v) * w.y;
	if (w.z > 0.0) s += texture(t, q) * w.z;
	return s;
}
vec4 tri(sampler2D t, vec3 p, vec3 w) { return three(t, p.zy, p.xz + 0.37, p.xy + 0.71, w); }
vec3 tri_n(sampler2D t, vec3 p, vec3 w) {
	vec2 u = p.zy, v = p.xz + 0.37, q = p.xy + 0.71; vec3 s = vec3(0.0);
	if (w.x > 0.0) { vec2 a = texture(t, u).xy * 2.0 - 1.0; s += vec3(0.0, a.y, a.x) * w.x; }
	if (w.y > 0.0) { vec2 b = texture(t, v).xy * 2.0 - 1.0; s += vec3(b.x, 0.0, b.y) * w.y; }
	if (w.z > 0.0) { vec2 c = texture(t, q).xy * 2.0 - 1.0; s += vec3(c.x, c.y, 0.0) * w.z; }
	return s;
}
