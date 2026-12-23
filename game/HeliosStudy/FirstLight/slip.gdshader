shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;
uniform sampler2D noise_map : repeat_enable, filter_linear_mipmap;
uniform float phase;
uniform bool recall;

// A distant layer behind the helm. Geometry in the bridge still occludes it.
void vertex(){
    POSITION=vec4(VERTEX.xy,0.00004,1.);
}
vec4 random_cell(vec2 i){
    return textureLod(noise_map,(mod(i,512.)+.5)/512.,0.);
}
float cloud(vec2 q){
    float a=.58, v=0.;
    for(int i=0;i<5;i++){
        v+=a*(textureLod(noise_map,q/512.,0.).r-.5);
        q=mat2(vec2(1.47,1.53),vec2(-1.53,1.47))*q;
        a*=.52;
    }
    return v;
}
// Project the light tracks in log radius. The leading edge accelerates
// towards the viewer, leaving a narrow tail pointing to the vanishing point.
vec3 tracks(float angle,float radius,float flight,float stretch,float lanes,float seed){
    float ray=angle*lanes;
    float index=mod(floor(ray),lanes);
    float depth=log(radius)*.94-flight+random_cell(vec2(index,seed)).y;
    vec4 h=random_cell(vec2(index+seed,floor(depth)+seed));
    float offset=abs(fract(ray)-(.12+.76*h.x))*6.283185*radius/lanes;
    float width=.00052+h.y*h.y*.00127;
    float z=.94-fract(depth);
    float line=exp(-pow(offset/width,2.));
    float head=exp(-abs(z)*radius*450.);
    float wake=smoothstep(-.003/max(radius,.01),.002,z)*exp(-max(z,0.)/(.002+stretch*(.09+.22*h.w)));
    float trail=(line+.08*exp(-offset/(width*5.)))*(head+wake*1.4);
    vec3 shade=mix(vec3(.16,.51,1.),vec3(.92,.97,1.),h.w);
    return shade*trail*smoothstep(.018,.17,radius)*(.33+3.8*h.z*h.z);
}
void fragment(){
    float t=phase;
    vec2 p=SCREEN_UV-.5;
    p.x*=VIEWPORT_SIZE.x/VIEWPORT_SIZE.y;
    p-=vec2(-.038,-.081)*(1.-smoothstep(.12,.48,t));
    float r=max(.001,length(p));
    float angle=atan(p.y,p.x)/6.283185+.5;
    float stretch=smoothstep(.1,.36,t)*(1.-smoothstep(.65,.865,t));
    float rush=smoothstep(.36,.51,t)*(1.-smoothstep(.78,.917,t));
    float travel=.29*t+5.7*pow(max(t-.16,0.),2.);
    vec3 light=tracks(angle,r,travel,stretch,211.,53.);
    light+=tracks(angle,r,travel*.77,stretch,358.,122.)*.71;
    light+=tracks(angle,r,travel*1.26,stretch,131.,87.)*.82;
    vec2 v=p/r;
    float d=1./(r+.092);
    float curl=.31*d+1.17*t;
    vec2 spin=mat2(vec2(cos(curl),sin(curl)),vec2(-sin(curl),cos(curl)))*v;
    float w=cloud(spin*7.+vec2(3.*d+34.*t,-18.*t));
    float gas=cloud(spin*17.+vec2(9.*d+102.*t,3.*d)+w*4.);
    float jet=clamp(.42+gas+1.02*w,0.,1.);
    float halo=exp(-abs(r-.107-.042*w)*12.);
    vec3 cold=recall?vec3(.126,.46,.85):vec3(.058,.32,.91);
    vec3 fog=cold*(jet*jet*1.65+.12+halo*1.9)+vec3(.61,.85,1.)*(pow(jet,5.)+halo*.39);
    float eye=smoothstep(.027,.091,r+w*.016);
    vec3 tunnel=vec3(.002,.008,.028)+fog*eye+light*.32;
    float flash=exp(-pow(abs(t-.802)*34.,2.))+.48*exp(-pow(abs(t-.435)*39.,2.));
    float veil=smoothstep(.09,.35,t)*(1.-smoothstep(.80,.936,t));
    float cover=max(rush,clamp(veil*(.07+max(light.b,light.g)*1.27)+flash,0.,1.));
    ALBEDO=mix(light,tunnel,rush)+vec3(.74,.89,1.)*flash*(1.12+exp(-r*3.)*4.);
    ALPHA=cover;
}
