shader_type spatial;
render_mode unshaded,cull_back,blend_add,depth_draw_never,shadows_disabled;
uniform vec2 level;
uniform float phase;
varying float t;
varying float power;
varying flat float near_bow;
varying vec2 radial;
varying flat vec3 origin;
varying flat float span;
varying flat float radius;
void vertex(){
    power=MODEL_MATRIX[1].z>0.?level.x:level.y;
    near_bow=MODEL_MATRIX[1].z<0.?1.-smoothstep(16.,32.,length(CAMERA_POSITION_WORLD)):0.;
    origin=MODEL_MATRIX[3].xyz-.5*MODEL_MATRIX[1].xyz;
    span=length(MODEL_MATRIX[1].xyz);
    radius=.5*length(MODEL_MATRIX[0].xyz);
    t=VERTEX.y+.5;
    radial=VERTEX.xz;
}
void fragment(){
    float axis=abs(dot(NORMAL,VIEW));
    float streak=sin(dot(radial,vec2(39.,21.))+phase*3.-t*11.);
    float bands=pow(max(0.,cos(45.*t-3.*phase+.11*streak)),4.)*exp(-4.*t);
    float fall=pow(max(0.,1.-t),2.22-1.07*near_bow);
    float feather=smoothstep(.005,.78,axis);
    vec3 gas=mix(vec3(.028,.225,.74),vec3(.145,.519,1.),fall);
    ALBEDO=mix(gas,vec3(.49,.84,1.34),pow(1.-t,12.))+bands*vec3(.156,.348,.434);
    ALPHA=fall*power*(.196+.034*streak+.112*bands)*(.21+.79*feather);
    // From inside the canopy we see the wake almost lengthwise. Integrate each
    // tapered shell at the ray's closest approach to the nozzle axis.
    if(near_bow>.001){
        vec3 ray=mat3(INV_VIEW_MATRIX)*(-VIEW);
        vec3 eye=CAMERA_POSITION_WORLD-origin;
        float u=max(0.,-dot(eye.xy,ray.xy)/max(.00001,dot(ray.xy,ray.xy)));
        vec3 q=eye+ray*u;
        float z=clamp(-q.z/max(span,.001),0.,1.);
        float rho=length(q.xy)/max(.001,radius*(1.-.81*z));
        float roll=1.-smoothstep(.05,1.,rho);
        float attenuation=(1.-smoothstep(.04,.94,z))*(.91+.09*sin(39.*z-phase*5.+streak));
        vec3 ion=mix(vec3(.009,.074,.26),vec3(.039,.201,.58),roll);
        ALBEDO=mix(ALBEDO,ion,near_bow);
        ALPHA=mix(ALPHA,.366*power*roll*attenuation,near_bow);
    }
}
