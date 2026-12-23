shader_type spatial;
render_mode unshaded;
uniform sampler2D ice_noise : repeat_enable,filter_linear_mipmap_anisotropic;
uniform int layer = 0;
uniform int climate = 0;
uniform int society = 0;
uniform float longitude = 0.;
uniform float sweep = 0.;
varying vec3 p;
void vertex(){p=normalize(VERTEX);}
float value(vec2 xy){
    vec2 v=xy*512.;
    vec2 u=fract(v);
    return texture(ice_noise,(floor(v)+u*u*(3.-2.*u)+.5)/512.).g;
}
float fb(vec2 xy){
    float t=0.,k=.5;
    for(int j=0;j<8;j++){
        t+=k*value(xy);
        xy=mat2(vec2(1.599,-1.25),vec2(1.25,1.599))*xy+.017;k*=.54;
    }
    return t;
}
void fragment(){
    vec3 n=normalize(p);
    vec2 u=(n.xy+vec2(n.z,-n.z)*.45)*.066;
    u.x+=TIME*.000009+longitude;
    float v=fb(u*.32);
    float ground=fb(u+v*.015);
    float storm=fb((u+vec2(v,.5*ground)*.022)*vec2(1.15,2.35));
    float fine=fb(u*6.+storm*.012);
    float rim=1.-max(.0,dot(NORMAL,VIEW));
    float star=clamp(.45+.64*dot(n,normalize(vec3(-.46,.83,-.45))),0.,1.);
    vec3 rock=mix(vec3(.009,.033,.074),vec3(.09,.17,.26),smoothstep(.39,.756,ground));
    vec3 snow=mix(vec3(.23,.41,.62),vec3(.97,.984,1.06),fine);
    vec3 albedo=mix(rock,snow,smoothstep(.61,.785,storm+.11*(fine-.45)));
    if(climate==1||climate==2){
        float coast=smoothstep(.53,.555,mix(ground,v,.69)+(fine-.5)*.08);
        vec3 sea=mix(vec3(.003,.018,.05),vec3(.024,.23,.36),smoothstep(.38,.68,v));
        vec3 land=mix(vec3(.025,.085,.045),vec3(.38,.28,.115),fine);
        albedo=mix(sea,land,coast*(climate==1?.32:1.));
        albedo=mix(albedo,snow,smoothstep(.59,.79,.8*storm+.12*v+fine*.10));
    }else if(climate==3){
        albedo=mix(vec3(.12,.04,.025),vec3(.65,.285,.09),storm);
    }else if(climate==4){
        albedo=mix(vec3(.17,.087,.066),vec3(.91,.704,.493),.5+.33*sin((n.y+v*.12)*54.)+.28*(fine-.5));
    }
    albedo+=pow(rim,4.)*vec3(.096,.264,.54);
    vec3 lit=albedo*(.07+star*1.13)+pow(rim,14.)*vec3(.43,.93,1.63);
    if(layer>0){
        float edge=SCREEN_UV.x-sweep;
        vec3 pass_color=layer==1 ? vec3(.14,.6,.76)*smoothstep(.33,.68,storm) :
            layer==2 ? mix(vec3(.056,.07,.27),vec3(1.38,.24,.028),smoothstep(.25,.76,ground)) :
            layer==3 ? vec3(.055,.53,.39)*step(.91,fract(n.y*55.)) :
            vec3(.001,.004,.015);
        if(layer==4&&society>0){
            float clusters=smoothstep(.55,.68,ground)*smoothstep(.50,.64,fine);
            float dots=smoothstep(.77,.91,value(u*16.));
            pass_color+=vec3(3.2,1.12,.235)*clusters*(dots+.08)*(society==2?1.:.23);
            for(int k=0;k<7;k++){
                vec2 point=vec2(.47*cos(float(k)*1.8),.44*sin(float(k)*3.96+1.));
                float rad=length(n.xy-point);
                float spot=exp(-rad*48.)*(.125+smoothstep(.36,.58,value(u*13.)));
                pass_color+=spot*vec3(2.37,.9,.15)*(society==2?2.1:.6);
            }
        }
        if(layer==3&&society==2){
            float waves=fract(5.*length(n.xy-vec2(.12,-.28))-TIME*.27);
            pass_color+=vec3(.22,.82,.95)*smoothstep(.93,1.,waves);
        }
        lit=mix(lit,pass_color+.24*lit,step(edge,0.)*.93);
        lit+=vec3(.28,.84,1.43)*exp(-abs(edge)*290.);
    }
    ALBEDO=lit;
}
