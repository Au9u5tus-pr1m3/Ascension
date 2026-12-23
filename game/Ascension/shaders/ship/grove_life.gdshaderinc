// Shared by everything that is alive. Warm green belongs to life and to nothing else on the ship.
uniform sampler2D tex_masks : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float wet = 0.7;
float hash1(float x) { return fract(sin(x * 127.1) * 43758.5453); }
vec3 hinge(vec3 p, float a) { float c = cos(a), s = sin(a); return vec3(p.x, p.y * c - p.z * s, p.y * s + p.z * c); }
// Fine beads of water: x,y tilt, z how much of a bead is here.
vec3 beads(vec2 uv, float amount) { vec2 g = uv; vec2 c = floor(g); vec2 f = fract(g) - 0.5; float h = hash1(c.x * 7.3 + c.y * 31.7); vec2 o = (vec2(hash1(h * 91.0), hash1(h * 57.0)) - 0.5) * 0.5; float r = mix(0.10, 0.34, hash1(h * 13.0)); vec2 d = f - o; float l = length(d); float on = step(h, amount) * smoothstep(r, r * 0.72, l); return vec3(d / r * on, on); }
