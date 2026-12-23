shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
uniform float clock = 0.0; uniform vec3 box = vec3(16.0, 9.0, 16.0); uniform float speed = 9.0; uniform vec2 slant = vec2(0.10, 0.02); uniform float len = 0.42; uniform float width = 0.0026; uniform vec3 tint : source_color = vec3(0.7, 0.8, 1.0); uniform float energy = 0.35; uniform vec3 fire : source_color = vec3(1.0, 0.45, 0.15); uniform float fire_x = 99.0;
varying float a; varying float side;
void vertex() {
	vec3 r = INSTANCE_CUSTOM.xyz; float sp = speed * (0.85 + 0.4 * r.x); vec3 p = r; p.y = fract(r.y - clock * sp / box.y); vec3 q = (p - 0.5) * box; vec3 c = CAMERA_POSITION_WORLD - (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz; q.xz = mod(q.xz - c.xz + box.xz * 0.5, box.xz) - box.xz * 0.5 + c.xz; q.xz += slant * q.y; vec3 w = (MODEL_MATRIX * vec4(q, 1.0)).xyz;
	vec3 dir = normalize(vec3(slant.x, 1.0, slant.y)); vec3 to = normalize(CAMERA_POSITION_WORLD - w); vec3 R = normalize(cross(dir, to)); float dist = distance(CAMERA_POSITION_WORLD, w); a = smoothstep(1.2, 4.0, dist) * (1.0 - 0.45 * smoothstep(9.0, 16.0, dist)) * (0.4 + 0.6 * INSTANCE_CUSTOM.w); side = smoothstep(4.0, 0.0, abs(w.x - fire_x));
	VERTEX = (inverse(MODEL_MATRIX) * vec4(w + R * VERTEX.x * width * max(1.0, dist * 0.28) + dir * VERTEX.y * len * (0.7 + 0.6 * r.z), 1.0)).xyz;
}
void fragment() { float x = UV.x * 2.0 - 1.0; ALBEDO = mix(tint, fire, side * 0.8) * energy; ALPHA = clamp((1.0 - x * x) * smoothstep(0.0, 0.35, UV.y) * smoothstep(1.0, 0.65, UV.y) * a, 0.0, 1.0); }
