shader_type canvas_item;
// The dark round the picture in an eyepiece. The round of sky swims a little, as it does when an eye is not quite still.
uniform float open = 0.0;            // how wide the round is, against half the height of the screen
uniform float ratio = 1.7778;
uniform float glass = 1.0;           // 1 with his eye to it, 0 while the dark closes round him
uniform vec2 slip = vec2(0.0);
void fragment() {
	vec2 p = (UV - 0.5) * vec2(ratio, 1.0) * 2.0; float r = length(p - slip), e = length(p);
	float soft = mix(0.5, 0.055, glass), dark = smoothstep(open - soft * min(1.0, open), open, r);
	dark = max(dark, glass * 0.55 * smoothstep(open * 0.62, open, r));
	// the last ring of the barrel, just catching the light, and a thread of colour where the lens bends it
	float ring = glass * exp(-pow((e - open * 1.035) / 0.0022, 2.0)) * 0.34 + glass * exp(-pow((e - open * 1.085) / 0.012, 2.0)) * 0.045;
	ring *= 0.55 + 0.45 * dot(normalize(p + 1e-5), normalize(vec2(-0.5, -0.85))); float thread = glass * exp(-pow((r - open * 0.985) / 0.010, 2.0)) * 0.10;
	COLOR = vec4(vec3(0.0035, 0.003, 0.0026) + vec3(0.86, 0.62, 0.36) * max(ring, 0.0) + vec3(0.10, 0.20, 0.42) * thread, max(dark, max(ring, 0.0)));
}
