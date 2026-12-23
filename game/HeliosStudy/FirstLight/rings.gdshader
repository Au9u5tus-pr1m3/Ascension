shader_type spatial;
render_mode unshaded, fog_disabled, depth_draw_never;
uniform sampler2D ring_map : source_color, filter_linear_mipmap_anisotropic;
varying vec3 point;
void vertex(){
    point=normalize(mat3(MODELVIEW_MATRIX)*VERTEX)*length(VERTEX)/500.;
}
void fragment(){
    vec4 sample_color=texture(ring_map,UV);
    // Shadow of the globe in the same light as the planet.
    vec3 sun=normalize(vec3(-.79,.47,.29));
    vec3 radial=point;
    float separation=length(radial-min(dot(radial,sun),0.)*sun);
    ALBEDO=sample_color.rgb*mix(.09,1.35,smoothstep(.964,1.016,separation));
    ALPHA=sample_color.a;
}
