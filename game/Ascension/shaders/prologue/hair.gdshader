shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;
uniform vec3 tint : source_color = vec3(0.05, 0.028, 0.016);
uniform vec3 through : source_color = vec3(0.9, 0.42, 0.16);
uniform float glow = 0.0;
uniform vec3 glow_color : source_color = vec3(1.0);
uniform float clock = 0.0;
uniform float wind = 0.0;
void vertex() { float k = UV.y * UV.y; VERTEX += vec3(sin(clock * 2.1 + VERTEX.y * 19.0 + VERTEX.x * 31.0), 0.25 * sin(clock * 3.7 + VERTEX.x * 40.0), sin(clock * 1.7 + VERTEX.y * 23.0)) * 0.006 * wind * k; }
void fragment() { ALBEDO = tint; ROUGHNESS = 0.62; SPECULAR = 0.22; BACKLIGHT = through * 0.55; EMISSION = glow_color * glow * (0.3 + UV.y); }
