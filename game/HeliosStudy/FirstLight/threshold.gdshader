shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never;
uniform sampler2D noise_map : repeat_enable,filter_linear_mipmap;
uniform float contact;
float n(vec2 p){return textureLod(noise_map,p/512.,0.).g;}
float fb(vec2 p){
    float a=.53,t=0.;
    for(int i=0;i<7;i++){
        t+=a*(n(p)-.48);
        p=mat2(vec2(1.68,1.25),vec2(-1.25,1.68))*p;
        a*=.54;
    }
    return t;
}
float stars(vec2 p,float lim){
    vec4 f=textureLod(noise_map,(floor(p)+.5)/512.,0.);
    vec2 st=fract(p)-.13-.74*f.xy;
    return step(lim,f.z)*exp(-dot(st,st)*91.);
}
void fragment(){
    vec2 p=(UV*2.-1.)*1.37;
    float r=length(p);
    if(r>1.36)discard;
    vec2 v=p/max(.0001,r);
    float t=TIME*.033;
    float curl=fb(v*3.74+vec2(t,-t));
    float w=fb(v*18.7+vec2(t*.9,1.7*t)+curl*1.41);
    float f=fb(p*32.1+vec2(curl,w)*3.2+v*sin(r*32.+t)*.8-t);
    float delta=r-1.-curl*.063-w*.034-f*.013;
    vec2 q=p*(1.-.44*r*r)+v*.13*exp(-abs(delta)*11.)+vec2(.012*curl,.008*w);
    float s=fb(q*6.8);
    float d=fb(q*32.+s*1.6);
    float band=abs(q.x*.53+q.y+.17+s*.125);
    float veil=exp(-band*8.)*max(.04,.31+s+d*.55);
    vec3 sky=vec3(.001,.004,.013)+vec3(.14,.32,.66)*veil+vec3(.86,.41,.21)*veil*veil*5.;
    sky+=vec3(1.05,1.33,1.65)*(stars(q*109.,.82)+.56*stars(q*181.,.78));
    float sun=length(q-vec2(-.18,-.076));
    sky+=vec3(1.,.62,.26)*(.00026/(sun*sun+.00001)+.36*exp(-sun*24.));
    float fold=abs(delta);
    float lens=exp(-fold*9.)*(.24+s+f)*.43;
    float fog=exp(-fold*24.)*(.38+w+f)*1.52;
    float thread=(exp(-fold*240.)+exp(-abs(delta+.021+f*.035)*192.)*.34)*max(.05,1.+w*2.+curl*1.8);
    vec3 caustic=mix(vec3(.22,.58,1.),vec3(1.,.66,.32),smoothstep(.07,.39,curl+w*.7));
    float edge=exp(-abs(delta)*14.);
    float eddy=fb(p*17.+v*curl*3.+vec2(f*1.6,t));
    ALBEDO=sky+caustic*(max(0.,lens+fog+edge*eddy*.64)+2.5*thread+contact*contact*.72);
    ALPHA=(1.-smoothstep(.0,.21,delta))*(1.-smoothstep(1.25,1.36,r));
}
