shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Dust, steam, smoke, spray: soft lumps lit by the star from the side it stands on, thin where they meet the ground.
#include "air.gdshaderinc"
uniform sampler2D puff : filter_linear_mipmap, repeat_disable;     // four lumps: rg which way each part faces, b grain, a thickness
uniform sampler2D depth_ : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 tint : source_color = vec3(0.5); uniform vec3 glow = vec3(0.0); uniform float dense = 1.0; uniform float through = 0.7; uniform float soft = 0.5; uniform float lit_ = 1.0;
varying vec3 pos; varying vec2 cell; varying float turn; varying float age; varying float share;
void vertex() {
	float a = INSTANCE_CUSTOM.x; float s = length(MODEL_MATRIX[0].xyz); pos = MODEL_MATRIX[3].xyz; age = INSTANCE_CUSTOM.y; turn = a; vec2 q = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * VERTEX.xy * s; cell = vec2(mod(float(INSTANCE_ID), 2.0), mod(floor(float(INSTANCE_ID) * 0.5), 2.0)); share = star_on(pos, 80.0);
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(1.0, 0.0, 0.0, 0.0), vec4(0.0, 1.0, 0.0, 0.0), vec4(0.0, 0.0, 1.0, 0.0), vec4(0.0, 0.0, 0.0, 1.0)); vec3 v = pos + INV_VIEW_MATRIX[0].xyz * q.x + INV_VIEW_MATRIX[1].xyz * q.y; VERTEX = v; pos = v;
}
void fragment() {
	vec4 t = texture(puff, (clamp(UV, 0.004, 0.996) + cell) * 0.5); vec2 f = (t.rg - 0.5) * 2.0; f = mat2(vec2(cos(turn), sin(turn)), vec2(-sin(turn), cos(turn))) * f; vec3 n = normalize(vec3(f.x, -f.y, 0.55)), L = normalize((VIEW_MATRIX * vec4(land_star.xyz, 0.0)).xyz); vec3 V = normalize(VERTEX);
	float wrap = clamp(dot(n, L) * 0.55 + 0.45, 0.0, 1.0), back = pow(max(dot(V, L), 0.0), 5.0) * through * (1.0 - t.a * 0.55); vec3 amb = sky_at(vec3(0.0, 1.0, 0.0)) * 0.9 + sky_at(normalize(vec3(-land_star.x, 0.2, -land_star.z))) * 0.35;
	vec3 c = tint * (land_star_col.rgb * share * (wrap * 0.55 + back * 1.5) * lit_ + amb * (0.55 + 0.45 * n.y)); float a = t.a * COLOR.a * dense; a *= ease(0.0, 0.25, t.b * 0.6 + a);
	vec4 u = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, textureLod(depth_, SCREEN_UV, 0.0).r, 1.0); a *= clamp((-u.z / u.w + VERTEX.z) / soft, 0.0, 1.0) * ease(0.25, 1.1, -VERTEX.z); vec4 air = air_to(pos, CAMERA_POSITION_WORLD);
	ALBEDO = mix(c, air.rgb, air.a) * COLOR.rgb + glow * COLOR.rgb * (1.0 - age) * t.a + land_mood.z * tint * 1.5; ALPHA = clamp(a, 0.0, 1.0);
}
