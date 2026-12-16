// World-space brushed enamel, inlaid circuitry and switchable practical lighting.
shader_type spatial;
render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
uniform vec4 bounds;
uniform vec3 tint;
uniform int mode;
uniform vec3 wells[20];
uniform int count;
varying vec3 pos;
varying vec3 norm;

float hash(vec2 v) {
    vec3 a = fract(v.xyx * vec3(.1031,.11369,.13787));
    a += dot(a, a.yzx + 19.19);
    return fract((a.x+a.y)*a.z);
}

void vertex() {
    pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    norm=MODEL_NORMAL_MATRIX*NORMAL;
}

void fragment() {
    vec2 local=pos.xz-bounds.xy;
    vec2 edge=bounds.zw-abs(local);
    vec2 uv=pos.xz+pos.y*vec2(.79,1.31);
    float grain=hash(floor(uv*125.))-.5;
    float brush=hash(floor(uv*vec2(1.,130.)))-.5;
    vec3 paint=COLOR.rgb;
    float channel=round(UV.x);
    float day=mode==1?.18:1.;
    float slit=pow(max(0.,cos(.41*pos.x-.24*pos.z)),6.);
    float entering=exp(-.05*max(0.,local.y+bounds.w));
    paint*=.74+.29*slit+.13*entering;
    vec3 accent=mode==2?vec3(1.,.085,.038):tint;
    vec3 glow=vec3(0.);
    float occlusion=1.;
    if(channel==1.) {
        // Long seams, milled panel edges and small recessed fasteners.
        vec2 d=abs(fract(pos.xz/2.4)-.5)*2.4;
        float line=min(d.x,d.y);
        float bolt=length(d-.12);
        float panel=hash(floor(pos.xz/2.4));
        paint*=.91+panel*.15;
        paint*=.46+.54*smoothstep(.009,.025,line);
        paint+=vec3(.09)*(1.-smoothstep(.006,.02,abs(line-.045)));
        paint*=.42+.58*smoothstep(.018,.038,bolt);
        float nearest=min(edge.x,edge.y);
        occlusion*=.34+.66*smoothstep(.0,3.,nearest);
        for(int i=0;i<count;i++){
            float r=length(local-wells[i].xy)-wells[i].z;
            occlusion*=.22+.78*smoothstep(-.8,1.9,r);
            glow+=accent*(.19*exp(-abs(r)*.66)+.064*exp(-abs(r)*.18));
            float path=abs(r-1.36);
            paint+=vec3(.16,.11,.063)*(1.-smoothstep(.016,.085,path));
        }
        float strip=min(abs(edge.x-1.65),abs(edge.y-1.65));
        glow+=accent*.33*exp(-strip*.88);
        paint*=.64+.4*slit;
        glow+=vec3(.25,.15,.07)*entering*slit;
        glow+=accent*.11*max(0.,cos(.98*pos.z))*exp(-edge.x*.21);
        if(mode==3) {
            float soot=length(local-(bounds.y==0.?vec2(8.,-18.):vec2(-4.,4.)))+.5*grain+.7*hash(floor(pos.xz*4.));
            paint*=.14+.86*smoothstep(1.,5.,soot);
        }
    }
    if(channel==2.) glow=accent*1.65;
    if(channel==3.) glow=paint*1.62;
    if(channel==4.) {
        float band=fract(pos.y*5.-TIME*.24);
        glow=paint*(.68+step(.81,band)*.34+.24*sin(pos.y*.68-TIME));
        paint*=.14;
    }
    if(channel==5.) {
        float scan=hash(floor(uv*vec2(3.,24.)));
        glow=accent*(.15+step(.79,scan)*.7);
    }
    if(channel==6.) glow=vec3(1.,.19,.035)*(1.+.25*sin(7.*TIME+pos.x));
    if(channel==7.) glow=paint*.32;
    float rim=pow(1.-abs(dot(normalize(norm),vec3(.57735))),3.);
    float side=clamp(.3+.7*norm.y,.1,1.);
    float wash=.5+.5*cos((pos.x-pos.z)*.56);
    vec3 bounce=paint*(vec3(.13,.21,.32)*side+accent*.085*wash+vec3(.08,.062,.045)*rim);
    ALBEDO=paint*(1.+.125*grain+.06*brush)*occlusion;
    ROUGHNESS=clamp(.44+.15*brush+.12*grain,.2,.8);
    METALLIC=channel==0.?.36:.12;
    EMISSION=(bounce*occlusion+glow)*day;
    if(mode==1 && channel>=2.) EMISSION+=glow*.42;
    if(mode==2) EMISSION+=vec3(.36,.012,.006)*(.72+.28*sin(TIME*3.))*exp(-abs(edge.x-1.)*.44);
}
