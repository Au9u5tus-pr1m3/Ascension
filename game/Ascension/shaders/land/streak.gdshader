shader_type spatial;
render_mode blend_mix, unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
// Rain, spray and grit flying past: thin lines along their own way, brightest against the light.
#include "air.gdshaderinc"
uniform vec3 tint = vec3(0.6); uniform float strength = 1.0; uniform float thin = 0.006;
varying vec3 pos; varying float a;
void vertex() {
	vec3 o = MODEL_MATRIX[3].xyz, up = MODEL_MATRIX[1].xyz; float l = length(up); up /= max(l, 0.0001); vec3 e = normalize(CAMERA_POSITION_WORLD - o), side = normalize(cross(up, e)); float d = length(CAMERA_POSITION_WORLD - o), w = max(thin, d * 0.0011); a = thin / w * ease(0.5, 1.6, d) * sin(clamp(INSTANCE_CUSTOM.y, 0.0, 1.0) * PI);
	pos = o + up * VERTEX.y * l + side * VERTEX.x * w; MODELVIEW_MATRIX = VIEW_MATRIX; VERTEX = pos;
}
void fragment() { vec3 V = normalize(pos - CAMERA_POSITION_WORLD); float s = pow(max(dot(V, land_star.xyz), 0.0), 6.0) * land_star.w; vec3 c = sky_at(normalize(vec3(V.x, abs(V.y) + 0.15, V.z))) * 1.5 + land_star_col.rgb * s * 1.4 + land_mood.z * 2.0; ALBEDO = tint * c; ALPHA = a * strength * COLOR.a * (1.0 - pow(abs(UV.x * 2.0 - 1.0), 2.0)) * ease(0.0, 0.25, UV.y) * ease(1.0, 0.75, UV.y); }
