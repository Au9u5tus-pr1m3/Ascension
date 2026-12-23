uniform sampler2D noise : filter_linear_mipmap_anisotropic, repeat_enable;
varying vec3 wp; varying vec3 wn;
vec4 tri(sampler2D t, vec3 p, vec3 w) { return texture(t, p.zy) * w.x + texture(t, p.xz) * w.y + texture(t, p.xy) * w.z; }
vec3 weights(vec3 n) { vec3 w = pow(abs(n), vec3(6.0)); return w / (w.x + w.y + w.z); }
