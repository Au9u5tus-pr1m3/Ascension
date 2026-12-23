shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
uniform float clock = 0.0; uniform vec3 tint : source_color = vec3(0.7, 0.8, 1.0); uniform float energy = 0.5; uniform float rate = 3.2; uniform float size = 0.05;
varying float l; varying float s0;
void vertex() { l = fract(INSTANCE_CUSTOM.x + clock * rate * (0.8 + 0.4 * INSTANCE_CUSTOM.y)); s0 = INSTANCE_CUSTOM.y; vec3 w = MODEL_MATRIX[3].xyz; w.xz += (vec2(fract(sin(floor(INSTANCE_CUSTOM.x + clock * rate * (0.8 + 0.4 * s0)) * 12.9 + s0 * 70.0) * 437.5), fract(sin(floor(INSTANCE_CUSTOM.x + clock * rate * (0.8 + 0.4 * s0)) * 78.2 + s0 * 31.0) * 437.5)) - 0.5) * 0.8; vec3 R = INV_VIEW_MATRIX[0].xyz; float s = size * (0.35 + l) * (0.6 + 0.8 * s0); VERTEX = (inverse(MODEL_MATRIX) * vec4(w + R * VERTEX.x * s * 1.5 + vec3(0.0, 1.0, 0.0) * (VERTEX.y + 0.5) * s * (1.5 - l), 1.0)).xyz; }
void fragment() { vec2 u = vec2(UV.x * 2.0 - 1.0, 1.0 - UV.y); float arc = abs(u.y - (0.25 + 0.75 * l) * (1.0 - u.x * u.x)); float dots = 0.55 + 0.45 * sin(u.x * 38.0 + s0 * 40.0); ALBEDO = tint * energy; ALPHA = clamp((1.0 - smoothstep(0.0, 0.16, arc)) * dots * (1.0 - l), 0.0, 1.0); }
