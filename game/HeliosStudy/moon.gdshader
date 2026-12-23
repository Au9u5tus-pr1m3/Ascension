shader_type spatial;
render_mode unshaded;
uniform sampler2D ice_noise : repeat_enable,filter_linear_mipmap_anisotropic;
varying vec3 p;
void vertex(){p=normalize(VERTEX);}
void fragment(){
    vec3 n=normalize(p);
    vec2 uv=vec2(n.z,n.y)+n.x*.43;
    float grain=0.;
    float amplitude=.47;
    for(int i=0;i<7;i++){
        grain+=amplitude*texture(ice_noise,uv*.032).b;
        amplitude*=.671;
        uv=mat2(vec2(1.81,1.08),vec2(-1.08,1.81))*uv+.074;
    }
    vec3 stone=mix(vec3(.12,.106,.095),vec3(.87,.84,.76),smoothstep(.48,.963,grain));
    float shade=pow(max(0.,dot(n,normalize(vec3(-.34,.69,-.78)))+.13*(grain-.66)),.65);
    ALBEDO=stone*(vec3(.017,.026,.053)+vec3(1.48,1.19,.86)*shade);
}
