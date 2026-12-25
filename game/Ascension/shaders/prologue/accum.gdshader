shader_type canvas_item;
render_mode unshaded, blend_mix;
// Slow shutter: each new frame is laid over the last ones with weight k.
uniform sampler2D pic : filter_linear, repeat_disable;
uniform float k = 1.0;
uniform bool coded = false; // a finished picture, not light: straighten it first
vec3 straight(vec3 c) { return mix(pow((c + 0.055) / 1.055, vec3(2.4)), c / 12.92, lessThan(c, vec3(0.04045))); }
void fragment() { vec3 c = max(texture(pic, UV).rgb, vec3(0.0)); COLOR = vec4(coded ? straight(c) : c, k); }
