// A soft highlight veil and edge falloff for Compatibility, before the HUD.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D frame : hint_screen_texture, filter_linear_mipmap, repeat_disable;
void fragment(){
    vec2 p=SCREEN_UV;
    vec3 raw=textureLod(frame,p,0.).rgb;
    float level=log2(1./(900.*SCREEN_PIXEL_SIZE.y));
    vec3 near_glow=textureLod(frame,p,level+3.).rgb;
    vec3 far_glow=textureLod(frame,p,level+5.).rgb;
    vec3 light=max(vec3(0.),near_glow-.31)*.32+max(vec3(0.),far_glow-.18)*.46;
    vec3 c=raw+(1.-raw)*light;
    c*=1.-.56*dot(p-.5,p-.5);
    COLOR=vec4(c,1.);
}
