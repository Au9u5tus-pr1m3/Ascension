shader_type spatial;
render_mode unshaded, fog_disabled;
uniform sampler2D surface_image : source_color, filter_linear_mipmap_anisotropic;
uniform int body;
void fragment(){
    vec3 n=normalize(NORMAL);
    float facing=clamp(dot(n,VIEW),0.,1.);
    vec3 sun=normalize(vec3(-.79,.47,.29));
    float mu=dot(n,sun);
    float diffuse=smoothstep(-.16,.29,mu)*(.14+max(0.,mu)*1.36);
    float limb=pow(1.-facing,3.);
    vec3 base=texture(surface_image,UV).rgb;
    if(body==9){
        // Only a radius was measured. The lines are a coordinate grid.
        vec2 q=UV*vec2(36.,18.);
        vec2 fw=max(fwidth(q),vec2(.0001));
        vec2 a=abs(fract(q+.5)-.5)/fw;
        float grid=(1.-smoothstep(.28,1.2,min(a.x,a.y)))*(1.-smoothstep(.12,.49,max(fw.x,fw.y)));
        vec3 ink=vec3(.19,.59,1.);
        ALBEDO=vec3(.003,.012,.036)+ink*(.079*diffuse+grid*(.16+.41*diffuse)+.6*limb)
            +vec3(1.6,.74,.23)*pow(1.-facing,12.);
    }else if(body==8){
        ALBEDO=(.54+.46*facing)*base*3.4;
    }else{
        if(body==2){
            float relief=dot(base,vec3(.41,.44,.15));
            base=vec3(.58,.34,.21)*(.23+1.33*relief);
        }
        vec3 air=body==7||body==6?vec3(.11,.42,.9):vec3(.63,.46,.26);
        float scatter=body==0?.025:.43;
        ALBEDO=base*(diffuse+.065)+air*limb*scatter*(.14+smoothstep(-.29,.38,mu));
    }
}
