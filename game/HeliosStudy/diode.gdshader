shader_type spatial;
render_mode unshaded, cull_disabled;
uniform float gain=1.;
uniform vec3 lead;
uniform float clock;
uniform vec3 noah=vec3(0.);
uniform float reply=0.;
uniform vec4 load=vec4(0.);
uniform float armed=0.;
varying flat vec4 signal_data;
varying vec3 world_point;
varying vec2 pos;
void vertex(){
    signal_data=INSTANCE_CUSTOM;
    world_point=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    pos=abs(NORMAL.y)>.5?VERTEX.xz:(abs(NORMAL.x)>.5?VERTEX.zy:VERTEX.xy);
}
float l(float f,float v){return 1.-smoothstep(v,v+.006,abs(f));}
void fragment(){
    vec3 tint=pow(signal_data.rgb,vec3(2.2));
    int m=int(signal_data.a)-1;
    float light=m==12?1.84:(m==13?1.68:(m==14?1.17:2.42));
    if(m==17){
        float h=length(world_point-noah);
        light=.33+.84*(1.-smoothstep(1.,8.,h))+1.68*pow(fract(world_point.z*.104-clock*.24),11.);
        light+=reply*3.*exp(-pow(abs(h-3.*fract(clock*.53)),2.));
    }
    if(m==18){
        vec2 p=pos*vec2(1.79,1.);
        vec2 d=p+vec2(.19,0.);
        float r=length(d),a=atan(d.y,d.x);
        light=.011;
        if(p.x<.32&&p.x>-.68){
            light+=.41*l(fract(r*9.)-.5,.018)*step(r,.41)+.76*l(r-.36,.005);
            light+=.92*l(r-.29,.009)*step(.52,fract(a*9.55));
            light+=step(r,.38)*(.24*l(sin(a*4.),.025)+.94*pow(fract(a/6.283+clock*.18),9.));
            light+=1.17*l(length(d-vec2(.132,-.072)),.011)+1.2*l(r,.013);
        }else{
            vec2 q=p*vec2(27.,15.);
            light+=.25*l(fract(q.x)-.5,.014);
            light+=step(.25,fract(q.x))*step(.23,fract(q.y))*step(.42,fract(sin(dot(floor(q)+floor(clock*.9)*.01,vec2(51.,8.)))*456.))*.78;
            light+=1.1*l(pos.y-.21*sin(q.x+clock)-.073*cos(q.x*3.),.016);
        }
        light+=.3*l(abs(pos.y)-.435,.009);
        light*=.82+.18*sin(p.y*387.);
    }
    if(m>=24 && m<30){
        vec2 p=pos*vec2(1.71,1.);
        vec2 grid=abs(fract(p*10.)-.5);
        light=.014+.14*l(min(grid.x,grid.y),.023);
        light+=.52*l(abs(p.y)-.42,.003);
        if(m==24||m==28){
            float envelope=m==24?exp(-p.x*p.x*11.):.58+.31*cos(p.x*11.+clock);
            float wave=.31*envelope*sin(p.x*61.+clock*3.)*cos(p.x*13.-clock);
            light+=l(p.y-wave,.009)+.37*step(abs(p.y),abs(wave));
            light+=.87*l(fract(p.x*24.)-.5,.026)*l(p.y+.35,.012);
        }else if(m==25){
            for(int i=0;i<11;i++){
                float t=float(i);
                float v=p.y+.35-t*.064-.131*cos(4.*p.x+t*.218)-.048*sin(16.*p.x-.381*t+clock*.42);
                light+=.72*l(v,.004);
            }
            light+=.57*l(p.x-.69*sin(clock*.58),.003);
        }else if(m==26){
            float r=length(p);
            light+=.87*l(r-.292,.006)+.37*l(r-.124,.004);
            light+=l(min(abs(p.x),abs(p.y)),.005)*step(.07,r)*step(r,.39);
            light+=.61*l(abs(abs(p.x)-.42)-.02,.007)*step(abs(p.y),.19);
            light+=l(fract(p.x*11.)-.5,.047)*l(abs(p.y)-.35,.023);
        }else if(m==27){
            vec2 q=vec2(fract((p.x+.75)/.3)*.3-.15,p.y);
            float r=length(q);
            light+=step(abs(p.x),.75)*(l(r-.122,.007)+.87*l(r,.046)+.32*l(q.x,.02)*step(abs(q.y),.33));
        }else{
            float y=floor(p.y*7.);
            float bar=step(p.x,.06+.57*cos(y*15.+.21*clock));
            light+=step(abs(p.y),.355)*step(.42,fract(p.y*7.))*(.171+.76*bar)*step(.089,fract(p.x*21.));
        }
        float v=m==25?load.x:(m==26?armed:(m==27?load.w:(m==29?load.y:load.z)));
        light+=.9*l(p.y+.457,.009)*step(p.x+.8,1.6*v)*step(-.8,p.x);
        light*=.89+.11*sin(p.y*273.);
    }
    // Most service indicators are passive until the sleeve approaches.
    float radius=length(world_point-noah);
    float corridor=smoothstep(15.,18.,world_point.z);
    float cabin=(1.-smoothstep(3.5,5.,abs(world_point.z-46.)))*step(world_point.x,-18.1);
    float wake=1.-smoothstep(1.6,6.7,radius);
    if(m<17){
        light*=mix(.87,.055+.63*wake,corridor*(1.-cabin));
    }else if(m==17){light*=.095+.79*wake;}
    else{light*=.16+.79*wake;}
    if(m==50){
        vec3 offset=world_point-noah+vec3(0.,1.26,0.);
        float dist=min(length(offset),length(offset-lead));
        float welcome=1.-smoothstep(1.07,5.61,dist);
        light=.074+2.56*welcome;
        tint=mix(vec3(1.,.265,.044),vec3(1.,.629,.323),welcome);
    }
    ALBEDO=tint*light*gain;
}
