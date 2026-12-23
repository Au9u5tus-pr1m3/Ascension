shader_type canvas_item;
render_mode unshaded, blend_mix;
// Slow shutter: each new frame is laid over the last ones with weight k.
uniform sampler2D pic : filter_linear, repeat_disable;
uniform float k = 1.0;
void fragment() { COLOR = vec4(max(texture(pic, UV).rgb, vec3(0.0)), k); }
