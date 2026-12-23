shader_type spatial;
render_mode unshaded, shadows_disabled;
uniform float clock = 0.0; uniform float energy = 5.0; uniform float power = 1.0; uniform float die_z = 1e6; uniform float die_soft = 6.0; uniform vec3 c1 : source_color = vec3(1.0, 0.55, 0.16); uniform vec3 c2 : source_color = vec3(0.45, 0.72, 1.0);
varying flat float a; varying float on;
void vertex() { float s = fract(COLOR.b * 7.7 + dot(MODEL_MATRIX[3].xyz, vec3(3.17, 1.91, 5.33)) + float(INSTANCE_ID) * 0.618); a = s; float z = (MODEL_MATRIX * vec4(VERTEX, 1.0)).z; on = power * smoothstep(die_z + die_soft, die_z, z); }
void fragment() { float t = clock * (1.5 + 9.0 * fract(a * 13.0)); float b = step(0.45, fract(sin(floor(t) * 12.9 + a * 78.0) * 437.5)); b = mix(b, 1.0, step(0.62, fract(a * 5.1))); vec3 c = mix(c1, c2, step(0.55, fract(a * 3.7))); c = mix(c, vec3(1.0, 0.12, 0.05), step(0.94, fract(a * 9.1))); ALBEDO = c * energy * (0.10 + b) * on * (0.4 + fract(a * 21.0)); }
