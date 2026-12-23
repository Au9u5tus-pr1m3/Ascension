shader_type canvas_item;
render_mode unshaded;
// The source PNG is black ink on white paper. Only the ink covers the sky.
void fragment() {
    float ink = 1.0 - texture(TEXTURE, UV).r;
    COLOR = vec4(vec3(0.95,0.97,1.0), COLOR.a * smoothstep(0.02,0.98,ink));
}
