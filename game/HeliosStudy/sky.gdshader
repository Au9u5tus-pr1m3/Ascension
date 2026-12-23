shader_type sky;
uniform sampler2D static_map : repeat_enable, filter_linear_mipmap;
float grain(vec2 p){return texture(static_map,p).r;}
float speck(vec2 p,float i){
    vec2 tile=floor(p);
    vec3 n=textureLod(static_map,(mod(tile,512.)+.5)/512.,0.).rgb;
    float r=length(fract(p)-.16-n.xy*.68);
    return step(i,n.z)*exp(-r*r*78.);
}
uniform vec3 sol_dir;
uniform float disk_radius;
uniform float shell_radius;
uniform bool solar_system = true;
uniform float velocity = 0.;
uniform float glare = 1.;
uniform bool filtered = false;
float band(float x, float w){
    return smoothstep(w*1.6,w*.55,abs(fract(x+.5)-.5));
}
// Project both halves of the collector shell along the optical ray.
vec3 collectors(vec3 n, float r){
    vec3 k=normalize(vec3(.34,.88,.32));
    vec3 x=normalize(cross(k,vec3(0.,0.,1.)));
    float u=atan(dot(n,x),dot(n,cross(k,x)))*.159155;
    float v=asin(clamp(dot(n,k),-.9999,.9999))*.31831;
    float a=u*18.+v*1.46, b=v*13.;
    float rib=band(a,.014)+band(b,.017);
    float brace=band(a-b,.009)+band(a+b,.009);
    float bus=band(v*4.,.022)*(.52+band(u*72.,.16));
    float collector=band(b,.135)*band(a,.405)*(.3+.7*band(a*11.,.36));
    float mesh=(rib*.47+brace*.17+collector*.43+bus*.55)*(.55+.35*n.y);
    return mesh*vec3(.55,.32,.136)+pow(r,22.)*vec3(.075,.15,.22);
}
vec3 solar_light(vec3 d){
    float angle=distance(d,sol_dir);
    // The unfiltered disc is subpixel. Sensor glare is separate from its physical radius.
    float r=angle/shell_radius;
    float disk=angle/disk_radius;
    float spread=filtered?.003:.000003;
    vec3 sun=vec3(1.,.8,.53)*(spread/(angle*angle*(filtered?22000.:1.)+.0000002));
    if(filtered){
        sun=vec3(1.,.65,.28)*(.003/(r*r+.004)+.3*exp(-19.*r));
        sun+=vec3(2.2,1.53,.82)*smoothstep(1.08,.9,disk);
        if(r<1.){
            vec3 east=normalize(cross(sol_dir,vec3(0.,1.,0.)));
            vec2 q=vec2(dot(d,east),dot(d,cross(east,sol_dir)))/shell_radius;
            float z=sqrt(max(0.,1.-dot(q,q)));
            sun+=collectors(vec3(q,z),r)+.33*collectors(vec3(q,-z),r);
        }
    }else{
        sun+=vec3(1.,.89,.72)*(9.*exp(-angle*388.)+.43*exp(-angle*66.)+2.1*exp(-abs(d.y-sol_dir.y)*1400.-angle*39.));
        sun+=vec3(1.,.62,.32)*exp(-abs(r-1.)*10.)*.22;
    }
    return sun;
}
void sky(){
    // Inverse first-order stellar aberration, v/c <= 0.01, along the bow.
    vec3 dir=normalize(EYEDIR+vec3(0.,0.,velocity));
    vec2 p=vec2(atan(dir.z,dir.x),asin(dir.y));
    float arc=dot(dir,normalize(vec3(-.19,.94,.31)));
    float haze=grain(p*.015)*.59+grain(p*.076)*.31+grain(p*.36)*.10;
    float cloud=exp(-abs(arc+(haze-.5)*.21)*17.)*pow(haze,3.);
    vec3 sky=vec3(.001,.002,.005)+haze*vec3(.002,.004,.008)+vec3(.089,.079,.097)*cloud;
    sky+=vec3( .31,.39,.55)*speck(p*323.,.945)*(.51+cloud*6.);
    sky+=vec3(1.,.857,.66)*speck(p*154.,.982)*1.46;
    sky+=vec3(.88,.68,.45)*speck(p*621.,.75)*cloud*3.;
    if(filtered)sky=vec3(.001,.003,.007);
    if(solar_system)sky+=glare*solar_light(normalize(EYEDIR));
    COLOR=sky;
}
