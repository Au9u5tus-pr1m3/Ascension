shader_type spatial;
render_mode unshaded;
uniform sampler2D grain : repeat_enable,filter_linear_mipmap;
uniform vec3 sunward;
varying vec3 local;
void vertex(){local=normalize(VERTEX);}
float field(vec2 p){
    float f=.0,k=.51;
    for(int i=0;i<7;i++){f+=k*(textureLod(grain,p/512.,0.).r-.5);p*=2.05;k*=.53;}
    return f;
}
void fragment(){
    vec3 n=normalize(local);
    float lat=n.y+.003*field(n.xy*116.);
    vec2 q=vec2(n.x+.12*n.z+.0009*TIME,lat);
    float a=field(q*vec2(5.,146.)),b=field(q*vec2(4.,29.));
    float rim=1.-max(dot(VIEW,NORMAL),0.);
    float mu=dot(sunward,n);
    float sun=pow(max(mu,0.),.57);
    vec3 colour=mix(vec3(.043,.137,.265),vec3(.235,.51,.728),.52+a*.45+b*.68+.10*sin(lat*32.));
    colour+=vec3(.43,.55,.66)*smoothstep(.204,.424,a*.56+b)*smoothstep(.16,.45,abs(lat));
    float haze=smoothstep(-.135,.34,mu);
    ALBEDO=colour*(.009+sun*.844)+haze*(pow(rim,4.)*vec3(.10,.26,.42)+pow(rim,19.)*vec3(.42,.89,1.39));
}
