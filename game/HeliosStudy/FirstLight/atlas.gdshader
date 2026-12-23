shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled;
uniform float gain = 1.;
uniform float size = 4.;
uniform float focus_depth = 1000.;
varying float intensity;
void vertex(){
    vec4 view=MODELVIEW_MATRIX*vec4(VERTEX,1.);
    float depth=-view.z/focus_depth;
    float lod=clamp(1./max(.12,depth),.3,4.);
    intensity=gain*smoothstep(.07,.29,depth)*(1.-smoothstep(1.85,5.5,depth))*COLOR.a;
    POINT_SIZE=clamp(size*(VIEWPORT_SIZE.y/900.)*(.55+COLOR.a)*sqrt(lod),1.5,90.);
}
void fragment(){
    vec2 p=2.*POINT_COORD-1.;
    float s=dot(p,p);
    float core=exp(-s*32.)*1.83+.28*exp(-s*5.);
    ALBEDO=COLOR.rgb*core*intensity;
    ALPHA=1.;
}
