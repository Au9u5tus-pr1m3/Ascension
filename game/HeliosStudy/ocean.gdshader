shader_type spatial;
render_mode unshaded;
uniform sampler2D cloud : repeat_enable,filter_linear_mipmap;
varying vec3 sphere;
void vertex(){sphere=normalize(VERTEX);}
float n(vec2 uv){
    vec2 v=uv*512.,u=fract(v);
    return texture(cloud,(floor(v)+u*u*(3.-2.*u)+.5)/512.).r;
}
float fractal(vec2 uv,float lambda){
    float k=.49,s=0.;
    for(int i=0;i<9;i++){
        s+=k*n(uv);
        uv=mat2(vec2(1.73,1.094),vec2(-1.094,1.73))*uv+.005;
        k*=lambda;
    }
    return s;
}
void fragment(){
    vec3 p=normalize(sphere);
    vec2 uv=(p.yz+vec2(-.64,.16)*p.x)*.237;
    float drift=fractal(uv*.264,.51);
    float front=fractal(uv*.546+.015*drift,.52);
    vec2 winds=mat2(vec2(1.626,.35),vec2(-.25,.71))*uv+.021*vec2(front,drift);
    float cirrus=fractal(winds+vec2(drift,front)*.009,.57);
    float ice=fractal(uv*1.16+front*.013,.562);
    float ridge=abs(.535-fractal(uv*4.8+.012*ice,.539));
    float rim=clamp(1.-dot(VIEW,NORMAL),0.,1.);
    vec3 rock=mix(vec3(.009,.036,.095),vec3(.038,.135,.292),drift);
    rock=mix(rock,vec3(.17,.304,.481)+.44*ridge,smoothstep(.51,.72,ice));
    rock+=.5*smoothstep(.63,.845,ice+.36*ridge);
    vec3 color=mix(rock,vec3(.635,.777,.98),smoothstep(.608,.914,cirrus+.123*(front-.45)));
    float day=smoothstep(-.49,.85,dot(p,normalize(vec3(.26,.68,.37))));
    vec3 glow=vec3(.032,.147,.42)*pow(rim,3.)+vec3(.077,.46,1.18)*pow(rim,10.)+vec3(1.26,2.51,4.74)*pow(rim,26.);
    ALBEDO=color*vec3(.51,.69,.923)*(.114+.786*day)+glow;
}
