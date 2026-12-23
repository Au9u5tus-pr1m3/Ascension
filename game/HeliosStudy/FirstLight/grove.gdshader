shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never;
uniform float strain;
varying vec3 p;
void vertex(){p=VERTEX;}
void fragment(){
    vec3 q=normalize(p);
    float glow=pow(1.-max(0.,dot(VIEW,NORMAL)),3.);
    float cells=0.;
    for (int i=0;i<19;i++){
        float k=float(i)*2.4+TIME*.36;
        float y=.1*float(i)-.9;
        vec3 c=vec3(cos(k)*sqrt(1.-y*y),y,sin(k)*sqrt(1.-y*y));
        float r=length(q-c);
        float s=.18+.026*sin(1.8*TIME+k*3.)+.017*strain;
        cells+=.82*exp(-abs(r-s)*50.)+1.54*exp(-r*r*152.);
    }
    ALBEDO=vec3(.39,.93,.24)*(.17+cells+glow)+vec3(.46,.28,.02)*cells;
    ALPHA=.73;
}
