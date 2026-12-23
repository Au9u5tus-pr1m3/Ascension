shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_back;
// Polished frame metal. A mirror needs something bright to show, and outside there is only the dark: so besides the real room
// it reflects a few soft strips of light and the glow of whatever world lies outside. Every bar keeps a clean bright line along it from anywhere.
uniform vec3 base : source_color = vec3(0.80, 0.82, 0.85);
uniform vec3 cool : source_color = vec3(0.62, 0.76, 0.96);
uniform vec3 warm : source_color = vec3(1.0, 0.68, 0.38);
uniform float rough = 0.07;
uniform float studio = 0.72;
uniform vec3 world_dir = vec3(0.45, -0.45, -0.77);
uniform vec3 world_shine = vec3(0.0);
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 lp; varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; }
float strip(float x, float at, float w) { float d = (x - at) / w; return exp(-d * d); }
void fragment() {
	vec3 k = pow(abs(normalize(ln)), vec3(5.0)); k /= (k.x + k.y + k.z); vec3 p = lp + vec3(COLOR.b * 7.3, COLOR.b * 3.1, COLOR.b * 5.7);
	vec4 a = texture(tex_masks, p.zy * 0.8) * k.x + texture(tex_masks, p.xz * 0.8) * k.y + texture(tex_masks, p.xy * 0.8) * k.z;
	vec4 b = texture(tex_masks, p.zy * 3.1) * k.x + texture(tex_masks, p.xz * 3.1) * k.y + texture(tex_masks, p.xy * 3.1) * k.z;
	float hand = smoothstep(0.52, 0.86, a.r) * 0.6 + smoothstep(0.4, 0.9, b.g) * 0.4;
	vec3 r = normalize((INV_VIEW_MATRIX * vec4(reflect(-VIEW, NORMAL), 0.0)).xyz);
	float spread = 1.0 + hand * 0.6;
	vec3 e = cool * (0.95 * strip(r.y, 0.52, 0.055 * spread) + 0.40 * strip(r.x, -0.44, 0.05 * spread) + 0.55 * strip(r.x, 0.61, 0.045 * spread) + 0.10 * smoothstep(-0.2, 0.9, r.y));
	e += warm * (0.34 * strip(r.y, -0.30, 0.08 * spread) + 0.05 * strip(r.y, -0.62, 0.2));
	float w = max(dot(r, normalize(world_dir)), 0.0); e += world_shine * (0.9 * smoothstep(0.55, 0.93, w) + 0.18 * w);
	float shade = mix(0.25, 1.0, COLOR.r);
	ALBEDO = base * mix(1.0, 0.78, hand); METALLIC = 1.0; SPECULAR = 0.5; ROUGHNESS = clamp(rough + hand * 0.10, 0.03, 0.5);
	EMISSION = e * base * studio * shade * mix(1.0, 0.72, hand);
	AO = shade; AO_LIGHT_AFFECT = 0.3;
}
