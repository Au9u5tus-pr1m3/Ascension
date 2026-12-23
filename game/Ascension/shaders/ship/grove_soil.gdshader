shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// The soil of the one living vessel. Dry and dead until water comes; then black and shining, with a green skin creeping over it.
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D tex_cast_n : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float wet = 0.0;
uniform float film = 0.0;
uniform vec3 start = vec3(0.0);        // where the skin begins, in this model's space
varying vec3 lp; varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; }
void fragment() {
	vec4 a = texture(tex_masks, lp.xz * 1.7); vec4 b = texture(tex_masks, lp.xz * 5.3 + 0.3); vec4 c = texture(tex_masks, lp.xz * 14.0); vec3 n = texture(tex_cast_n, lp.xz * 5.0).xyz * 2.0 - 1.0; vec3 n2 = texture(tex_cast_n, lp.xz * 13.0 + 0.2).xyz * 2.0 - 1.0;
	float d = length(lp.xz - start.xz); float front = film * 1.15; float skin = smoothstep(0.0, 0.16, front - d - (a.r - 0.5) * 0.30 - (b.r - 0.5) * 0.10) * step(0.001, film);
	vec3 dry = vec3(0.030, 0.021, 0.014) * (0.35 + 0.8 * b.r + 0.6 * c.r); vec3 damp = dry * 0.32; vec3 col = mix(dry, damp, wet); vec3 green = mix(vec3(0.008, 0.022, 0.004), vec3(0.030, 0.062, 0.010), b.r * 0.7 + c.r * 0.3); col = mix(col, green, skin * 0.92);
	float shine = clamp(wet * (0.45 + 0.75 * smoothstep(0.35, 0.65, 1.0 - a.r)) + skin * 0.3, 0.0, 1.0); vec3 g = vec3(n.x, 0.0, n.y) * 0.9 + vec3(n2.x, 0.0, n2.y) * 0.6; g = g * 0.55 + vec3(b.r - 0.5, 0.0, b.b - 0.5) * 0.5 + vec3(c.r - 0.5, 0.0, c.b - 0.5) * 0.8; g *= mix(1.0, 0.55, shine);
	NORMAL = normalize((VIEW_MATRIX * vec4(mat3(MODEL_MATRIX) * normalize(ln + g), 0.0)).xyz); ALBEDO = col; ROUGHNESS = mix(0.96, 0.24 + 0.30 * c.r, shine); SPECULAR = 0.4; AO = mix(1.0, COLOR.r, 0.9) * (0.6 + 0.4 * b.r); AO_LIGHT_AFFECT = 0.5; EMISSION = vec3(0.0);
}
