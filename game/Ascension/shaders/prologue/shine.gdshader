shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;
// A soft glow card: bare lamps, flashbulbs, the sun between two people.
uniform vec3 tint : source_color = vec3(1.0); uniform float energy = 4.0; uniform float core = 26.0; uniform float wide = 3.2; uniform float streak = 0.0; uniform float face = 1.0;
instance uniform float level = 1.0;
void vertex() { if (face > 0.5) { vec3 p = MODEL_MATRIX[3].xyz; float s = length(MODEL_MATRIX[0].xyz); vec3 w = p + (INV_VIEW_MATRIX[0].xyz * VERTEX.x + INV_VIEW_MATRIX[1].xyz * VERTEX.y) * s; VERTEX = (inverse(MODEL_MATRIX) * vec4(w, 1.0)).xyz; } }
void fragment() { vec2 u = UV * 2.0 - 1.0; float r = dot(u, u); float a = exp(-r * core) + 0.16 * exp(-r * wide) + streak * exp(-abs(u.y) * 46.0) * exp(-u.x * u.x * 5.0) * 0.6; float e = max(0.0, 1.0 - r); a *= e * e * sqrt(e); ALBEDO = tint * energy * level; ALPHA = clamp(a, 0.0, 1.0); }
