shader_type spatial;
render_mode diffuse_burley, specular_disabled;
// One of the other worlds, no bigger than a fist.
uniform sampler2D map : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 star = vec3(0.0, 0.0, 1.0);
uniform vec3 air : source_color = vec3(0.4, 0.6, 1.0);
uniform float hot = 0.0;                 // glows by itself
uniform float lift = 0.0;                // brighter when the hand is on it
varying vec3 wn;
void vertex() { wn = (MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz; }
void fragment() {
	vec3 c = texture(map, vec2(UV.x, UV.y)).rgb, n = normalize(wn); float d = dot(n, star), day = smoothstep(-0.10, 0.30, d) * clamp(d + 0.25, 0.0, 1.0), rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	ALBEDO = vec3(0.0); EMISSION = c / (0.72 + 0.62 * dot(c, vec3(0.33))) * (day * 1.30 + 0.05) * (1.0 + 0.5 * lift) + c * hot * smoothstep(0.30, 0.75, c.r - c.b) * 1.6 + air * rim * (day * 0.8 + 0.05 + 0.35 * lift);
}
