shader_type spatial;
render_mode unshaded, shadows_disabled, cull_disabled;
uniform vec3 tint : source_color = vec3(1.0); uniform float energy = 4.0; uniform float power = 1.0; uniform float die_z = 1e6; uniform float die_soft = 3.0; uniform float vary = 0.0; varying float on;
void vertex() { float z = (MODEL_MATRIX * vec4(VERTEX, 1.0)).z; on = power * smoothstep(die_z + die_soft, die_z, z) * (1.0 - vary * fract(sin(float(INSTANCE_ID) * 12.98) * 437.5)); }
void fragment() { ALBEDO = tint * energy * on; }
