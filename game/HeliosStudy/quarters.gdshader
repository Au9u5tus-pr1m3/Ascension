shader_type spatial;
render_mode cull_disabled;
uniform sampler2D grain : repeat_enable,filter_linear_mipmap_anisotropic;
uniform vec2 optics;
varying vec3 pos;
varying vec3 normal_ws;
void vertex(){
    pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    normal_ws=normalize(MODEL_NORMAL_MATRIX*NORMAL);
}
void fragment(){
    vec3 a=abs(normal_ws);
    vec2 u=a.y>max(a.z,a.x)?pos.zx:(a.x>a.z?pos.zy:pos.xy);
    if(!FRONT_FACING)NORMAL=-NORMAL;
    int m=int(UV.x+.5);
    vec3 paint=pow(COLOR.rgb,vec3(2.2));
    vec4 broad=texture(grain,u*.013);
    vec4 fine=texture(grain,u*1.1);
    vec4 patina=texture(grain,u*.15);
    float k=dot(broad.rgb-.5,vec3(.17,.13,.2))+.29*(patina.x-.5);
    float r=.52;
    float t=.45;
    float relief=.046;
    if(m==43||m==31||m==37){
        float l=texture(grain,u*vec2(.008,.075)).g;
        float grain1=texture(grain,vec2(u.x*.009,u.y*.51+l*.016+broad.r*.011)).r;
        float rings=sin((u.y+.031*l+.022*broad.r)*212.+.84*sin(u.x*2.2));
        k+=.63*(grain1-.5)+rings*.095+.18*(l-.5);
        r=.49;t=.04;relief=.018;
    }else if(m==38||m==39||m==44||m==47){
        k+=.37*(fine.g-.5)+.21*(patina.z-.5);
        float worn=pow(1.-max(.0,dot(NORMAL,VIEW)),3.);
        paint+=vec3(.041,.019,.011)*worn;
        r=(m==47?.65:.435)+.19*(patina.y-.5);t=.028;relief=.105;
    }else if(m==40||m==41||m==42||m==45){
        float scale=m==45?1214.:1760.;
        vec2 wave=sin(u*scale+sin(17.*u.yx))*clamp(vec2(1.)-fwidth(u)*scale*.246,0.,1.);
        k+=.21*wave.x*wave.y+(m==45?1.85:.46)*(fine.b-.5)+.29*(patina.b-.5);
        t=.012;r=.954;relief=m==45?.248:.084;
        BACKLIGHT=vec3(.015);
    }else{
        float scratch=texture(grain,u*vec2(.04,1.75)).g;
        r=m==46?.436:.548;
        t=m==48?.79:.58;
        paint+=.044*smoothstep(.76,.96,patina.g*.51+.49*scratch);
        r+=.126*(patina.x-.5);
        relief=.009;
        if(m<24){
            float rubbed=texture(grain,u*vec2(.057,1.246)).b;
            float score=smoothstep(.735,.84,.43*rubbed+.32*patina.b+.25*scratch);
            r=(m==7||m==6||m==22?.344:.453)+.155*(patina.x-.5)+.122*(broad.y-.5);
            t=m==5?.413:(m==1?.346:.684);
            paint+=.041*score;
            k+=.31*(rubbed-.5)+.28*(patina.a-.5);
            relief=m==4?.085:.022;
        }
    }
    if(m==46) {
        // Darken contact seams around the fixed pedestal, rug and sill.
        vec2 deck=vec2(45.5-pos.z,22.+pos.x);
        float foot=distance(deck,vec2(-.961,-1.567));
        paint*=.31+.69*smoothstep(.48,.848,foot);
        paint*=.38+.62*smoothstep(-2.91,-2.36,deck.y);
        paint*=.49+.51*smoothstep(-2.35,-1.84,deck.x);
        paint*=.7+.3*smoothstep(.08,.44,abs(deck.y+.549));
    }
    ROUGHNESS=clamp(r+.106*(fine.r-.5),.13,.99);
    METALLIC=t;
    ALBEDO=paint*max(.22,1.+k);
    NORMAL=normalize(NORMAL+(fine.xyz-.5)*relief+(patina.yzx-.5)*relief*.64);
    vec3 refl=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
    float light=pow(max(.0,-refl.x),6.)*smoothstep(.0,.35,refl.y);
    float fresnel=pow(1.-max(0.,dot(VIEW,NORMAL)),3.);
    vec3 warm=vec3(.057,.026,.009)*(.21+.79*max(0.,refl.y));
    EMISSION=vec3(.123,.221,.39)*light*(1.-r)*(.13+t);
    EMISSION+=warm*(.21+t)*(.24+fresnel);
    if(m<24){
        float pool=exp(-pow(abs(6.4*(refl.y-.49+.23*refl.x)),2.));
        EMISSION*=.47;
        EMISSION+=vec3(.029,.017,.009)*pool*(.6+fresnel)*(.61+t);
    }
    if(m==48) EMISSION+=.51*warm;
    if(m==51){
        float packet=fract((UV.y-optics.x)*.5+.5)-.5;
        float trace=exp(-abs(packet)*(packet>0.?139.:32.));
        float peak=exp(-abs(packet)*188.);
        ALBEDO*=.3;
        ROUGHNESS=.19;
        EMISSION+=mix(vec3(1.,.38,.079),vec3(.23,.61,1.),optics.y)
            *(.008+(trace+.57*peak)*(.79+1.37*optics.y));
    }
}
