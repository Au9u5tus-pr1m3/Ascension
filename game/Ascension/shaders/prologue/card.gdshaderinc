// Helpers for soft cards that face the camera.
uniform sampler2D noise : filter_linear_mipmap, repeat_enable;
uniform float clock = 0.0;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
float soften(vec2 suv, float z, float dist, mat4 inv) { float d = texture(depth_tex, suv).r; vec4 v = inv * vec4(suv * 2.0 - 1.0, d, 1.0); return clamp((z - v.z / v.w) / dist, 0.0, 1.0); }
float hh(float n) { return fract(sin(n * 91.3458) * 47453.5453); }
