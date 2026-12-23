shader_type spatial;
render_mode unshaded,cull_disabled,depth_draw_never;
uniform float brake=0.;
varying flat float outboard;
varying vec3 wp;
void vertex(){
    outboard=INSTANCE_CUSTOM.a>.5?step(30.5,INSTANCE_CUSTOM.a):step(.94,COLOR.a);
    wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    float f=pow(1.-abs(dot(NORMAL,VIEW)),3.);
    ALBEDO=vec3(.18,.31,.47)+f*.32;
    ALPHA=.012+.086*f;
    // Glancing blue light within the laminated edge of the canopy.
    if(brake>0. && wp.z<13. && abs(wp.x)<8.2){
        float edge=exp(-.26*length(vec3(abs(wp.x)-7.,wp.y+.4,wp.z+2.)));
        float scatter=brake*edge*(.22+f)*.41;
        ALBEDO=mix(ALBEDO,vec3(.024,.323,.964),smoothstep(0.,.14,scatter));
        ALPHA+=scatter;
    }
    if(outboard>.5 && abs(CAMERA_POSITION_WORLD.x)>25.69){
        vec3 r=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
        float h=wp.y*.33+wp.z*.043+r.y*.59-1.953;
        float horizon=exp(-abs(h)*38.);
        ALBEDO=vec3(.006,.021,.041)+vec3(.043,.076,.136)*max(0.,.52-h)+vec3(.29,.58,.87)*horizon;
        ALPHA=.48+.34*f;
    }
}
