shader_type spatial;
render_mode unshaded, shadows_disabled, cull_disabled;
// A bank of four lamps: a hot filament in the middle of each reflector, so they still look like lamps when they are dimmed.
uniform vec3 tint : source_color = vec3(1.0); uniform float energy = 6.0; uniform float power = 1.0; uniform float vary = 0.4; varying vec2 lp; varying flat float v;
void vertex() { lp = VERTEX.xy; v = 1.0 - vary * fract(sin(float(INSTANCE_ID) * 12.98) * 437.5); }
void fragment() { float r = length(abs(lp) - vec2(0.15)) / 0.126; float hot = exp(-r * r * 11.0) * 2.2 + exp(-r * r * 2.6) * 0.42 + 0.07; float ring = smoothstep(0.70, 0.86, r) * smoothstep(1.0, 0.90, r) * 0.22; ALBEDO = mix(tint * vec3(1.0, 0.80, 0.58), tint, clamp(power * 1.2, 0.0, 1.0)) * energy * v * power * (hot + ring); }
