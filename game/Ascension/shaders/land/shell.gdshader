shader_type spatial;
render_mode cull_disabled, world_vertex_coords;
// Counting shells: a crowd of lids that open one after another on a slow count, and shut when somebody comes close.
#include "air.gdshaderinc"
#include "life.gdshaderinc"
varying vec4 c; varying float open_; varying vec2 rnd;
void vertex() {
	vec3 base = NODE_POSITION_WORLD; float tall = length(MODEL_MATRIX[1].xyz); c = COLOR; float near = ease(3.2, 1.6, length(land_feet.xyz - base)) * land_feet.w, t = fract(land_clock / 11.0 + fract(base.x * 0.21 + base.z * 0.17)); open_ = ease(COLOR.g * 0.62, COLOR.g * 0.62 + 0.10, t) * (1.0 - ease(0.78, 0.92, t)) * (1.0 - near); float lid = step(1.0, UV.y); VERTEX += NORMAL * 0.0 + vec3(0.0, 1.0, 0.0) * lid * open_ * (UV.y - 1.0) * 0.14 * tall; pos = VERTEX;
}
void fragment() {
	float dist = length(pos - CAMERA_POSITION_WORLD), v = fract(UV.y), ring = 0.5 + 0.5 * sin(v * 46.0 + sin(UV.x * 19.0)), rib = 0.5 + 0.5 * cos((UV.x * 2.0 - 1.0) * 17.0); vec3 out_ = mix(vec3(0.075, 0.062, 0.050), vec3(0.235, 0.200, 0.150), ring * 0.45 + rib * 0.35 + 0.2 * v), in_ = mix(vec3(0.26, 0.25, 0.18), hue(0.9, 0.25), ease(0.75, 0.3, v)); bool inner = UV.y >= 1.0 ? !FRONT_FACING : FRONT_FACING; inner = (UV.y >= 1.0) ? (NORMAL.y < 0.0) : (dot(NORMAL, VIEW) > 0.0 && open_ > 0.05);
	ALBEDO = mix(out_, in_, (UV.y < 1.0 ? open_ : (FRONT_FACING ? 0.0 : 1.0))) * (0.5 + 0.5 * c.a); EMISSION = vec3(0.45, 0.62, 0.09) * open_ * ease(0.7, 0.1, v) * (UV.y < 1.0 ? 0.8 : FRONT_FACING ? 0.0 : 0.5); soft_ = 0.1; glow_through = vec3(0.35, 0.30, 0.10) * 0.3; lit = star_on(pos, dist); ROUGHNESS = 0.28; SPECULAR = 0.5; NORMAL = FRONT_FACING ? NORMAL : -NORMAL; AO = open_sky(pos) * c.a; FOG = air_to(pos, CAMERA_POSITION_WORLD);
}
