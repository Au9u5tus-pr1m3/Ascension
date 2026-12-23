shader_type canvas_item;
render_mode unshaded;
uniform sampler2D plate : source_color, filter_linear_mipmap, repeat_disable;
uniform float seconds;
uniform float progress;
uniform int mode;
uniform float flash;
uniform float damage;
uniform float exposure;
uniform vec2 span;
uniform int grid_size;
uniform float shot_seconds;
uniform bool rain;
uniform bool siren;
uniform int practical;
uniform bool doorway;
uniform vec2 drift;
uniform float lens;
uniform float ghosts;

float hash(vec2 p) {
    vec3 u = fract(p.xyx * vec3(.1031,.11369,.13787));
    u += dot(u,u.yzx+19.19);
    return fract((u.x+u.y)*u.z);
}
float noise(vec2 p) {
    vec2 i=floor(p), f=smoothstep(vec2(0.0),vec2(1.0),fract(p));
    return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),
               mix(hash(i+vec2(0,1)),hash(i+1.0),f.x),f.y);
}


// Integrate the lens position over the shutter interval, also when seeking.
// The shutter cannot mix distinct shots or affect the orbital shader or titles.
vec2 lens_position(vec2 q, float t, float u) {
    float travel = mix(u, smoothstep(-.10,1.1,u),.30);
    float zoom = abs(lens) * (lens < 0.0 ? 1.0-travel : travel);
    // The camera operator keeps a little momentum through each edit.
    vec2 rig=vec2(sin(t*1.78+.3)+.41*sin(t*3.12), .67*cos(t*1.43)+.52*cos(t*2.35));
    float acc=mode==4 ? .0041 : (mode==2 ? .0074 : .0063);
    float roll=.0039*sin(t*1.19)+.0018*sin(t*2.62);
    vec2 aim=q+vec2(-.5625*q.y,1.778*q.x)*roll;
    vec2 pos = aim/(1.105+zoom*1.32)+.5+drift*(travel-.5)*1.57+acc*rig;
    if (practical==7) {
        // Reveal the bow and keep the sun in frame as the salt sweeps across.
        pos=aim/(1.032+zoom)+vec2(.510,.496)+drift*(travel-.5)+acc*rig;
    }
    if (mode==2) pos+=.018*(vec2(noise(vec2(t*3.,.2)),noise(vec2(8.,t*4.)))-.5);
    if (doorway) pos=(pos-.5)*.54+vec2(.732,.57);
    return pos;
}

vec3 film_sample(vec2 p,float n) {
    if (grid_size==1) return textureLod(plate,clamp(p,vec2(.001),vec2(.999)),0.).rgb;
    float grid=float(grid_size);
    float number=clamp(n,0.,grid*grid-1.);
    vec2 index=vec2(mod(number,grid),floor(number/grid));
    vec2 inside=clamp(p,vec2(.003),vec2(.997));
    inside=grid_size==3 ? inside*.924+.038 : inside*.957+.0215;
    if (practical==7) inside=clamp(p,vec2(.008),vec2(.992));
    return textureLod(plate,(index+inside)/grid,0.).rgb;
}

vec3 exposed_pose(vec2 p,float at) {
    if(grid_size==1) return film_sample(p,0.);
    float position=mix(span.x,span.y,clamp(at,0.,1.));
    float a=floor(position);
    float b=fract(position);
    // Do not leave two complete bodies superimposed for half a stride.
    float edge=(practical==10 || practical==17) ? .435 : (grid_size==2 ? .306 : .18);
    if (practical==18 || practical==20) edge=.18;
    // Smoke and spray flow continuously through the four exposures.
    if(practical==4 || practical==7 || practical==21 || practical==22 || practical==24) edge=.02;
    // Follow the longest diagonals of the crest across exposures.
    if(practical==5 || practical==23) {
        float face = practical==5 ? p.x*.73+p.y*.27 : p.y;
        b=clamp(b+.18*(.5-face)*sin(3.14159*b),0.,1.);
        edge=.024;
    }
    float cross=smoothstep(edge,1.-edge,b);
    return mix(film_sample(p,a), film_sample(p,a+1.),cross);
}

vec3 shutter(vec2 q, vec2 p,float t,float stop) {
    // An interval of about one fifth of a second, photographed at 24 fps.
    // Faster cuts use a shorter window so that faces and gestures still read.
    float duration=mode==2 ? .184 : (mode==4 ? .32 : .246);
    if (mode==1 || mode==6) duration+=.092*ghosts;
    duration=min(duration,shot_seconds*.29);
    vec2 start=lens_position(q,t-duration*.8,progress-duration*.8/shot_seconds);
    vec2 finish=lens_position(q,t+duration*.2,progress+duration*.2/shot_seconds);
    vec2 bias=p-lens_position(q,t,progress);
    vec2 path=finish-start;
    vec3 total=vec3(0.);
    vec2 iris=vec2(1.,0.);
    float sum=0.;
    // Keep a legible leading exposure and a longer, softer persistence in highlights.
    for(int i=0;i<13;i++) {
        float phase=(float(i)+.5)/13.;
        float delta=phase-.8;
        float position=progress+delta*duration/shot_seconds;
        iris=mat2(vec2(-.73737,.67549),vec2(-.67549,-.73737))*iris;
        vec2 offset=iris*stop*vec2(.00045,.00098)*sqrt(phase);
        vec2 ray=start+path*phase+bias+offset;
        // A shutter drag follows the engineer, the passing nurse and the hand.
        if(practical==10 || practical==17 || practical==12) {
            float beat=1.-smoothstep(.0,.29,abs(fract(progress*3.)-.5));
            vec2 axis=practical==17 ? vec2(.083,.0) : (practical==12 ? vec2(0.,.043) : vec2(-.018,-.043));
            float center=practical==10 ? .42-.064*progress : (practical==17 ? .16+.72*progress : .63);
            float mask=1.-smoothstep(.105,.32,abs(p.x-center));
            ray-=axis*delta*beat*mask;
        }
        // The shoal catches more light in the middle of the water column.
        // A longer exposure across the fish leaves the coral legible below.
        if(practical==4) {
            float shoal=(1.-smoothstep(.095,.233,abs(p.y-.358)))*smoothstep(.0,.26,p.y);
            ray-=vec2(.041,.006)*delta*shoal;
        }
        if (practical==5 || practical==23 || practical==22) {
            float rise=smoothstep(.05,.67,progress);
            vec2 path_water=practical==5 ? vec2(.009,.008) :
                            (practical==23 ? vec2(.001,.016) : vec2(-.013,-.009));
            if (practical==22) rise*=1.-smoothstep(.22,.59,p.x);
            ray+=path_water*rise*delta;
        }
        vec3 light=exposed_pose(ray,position);
        float w=.27+.73*phase;
        total+=light*light*w;
        sum+=w;
    }
    vec3 sharp=exposed_pose(p,progress);
    float core=mix(.15,.055,smoothstep(.25,2.,stop));
    if (practical==23 || practical==5) core=.26;
    return sqrt(max(vec3(0.),mix(total/sum,sharp*sharp,core)));
}

float rainfall(vec2 uv, float t, float factor) {
    vec2 s=vec2(uv.x+.12*uv.y,uv.y)*vec2(204.,9.)*factor;
    s.y-=t*(6.7+2.*hash(vec2(floor(s.x))));
    vec2 d=fract(s)-.5;
    float k=hash(floor(s));
    return smoothstep(.87,1.,k)*(1.-smoothstep(.015,.13,abs(d.x)))*(1.-smoothstep(.04,.35,abs(d.y)));
}

void fragment() {
    vec2 q = UV-.5;
    float time = seconds;
    float frame = floor(time*24.);
    float grain = hash(floor(FRAGCOORD.xy*.75)+vec2(frame*2.3,frame))-.5;
    vec2 p=lens_position(q,time,progress);
    float row = hash(vec2(floor(UV.y*34.),frame));
    float band = step(.65,row)*damage;
    if (mode==2) p.x+=(row-.81)*band*.42;
    float stop = 0.;
    if (practical==1 || practical==2) {
        float distance_to_bay=abs(p.x-(practical==1 ? .636 : .234));
        stop=3.4*(1.-smoothstep(.0,.38,progress))+2.85*smoothstep(.25,.55,distance_to_bay);
    } else if (practical==11 || practical==12) {
        float focus = 1.-smoothstep(0.,practical==11 ? .49 : .22,progress);
        stop=4.0*focus+2.1*smoothstep(.18,.54,abs(p.x-.722));
    } else if (practical==13) {
        stop=1.55*smoothstep(.24,.50,abs(p.x-.49))+3.8*smoothstep(.78,1.,progress);
    } else if (practical==14) {
        stop=2.4*smoothstep(.19,.67,progress)*(1.-smoothstep(.28,.52,p.x));
    } else if (practical==15) {
        stop=2.05*smoothstep(.71,1.,progress);
    }
    if (practical==22) stop=2.45*(1.-smoothstep(.09,.61,progress))*(1.-p.x);
    if (practical==23) stop=3.4*(1.-smoothstep(.17,.68,progress))*smoothstep(.48,.93,p.y);
    vec3 col=shutter(q,p,time,stop);
    if (mode == 1) {
        float sky = smoothstep(.25,.95,col.r);
        float gauze = noise(vec2(p.x*127.+time*.63,p.y*2.-time*.25));
        col = mix(vec3(dot(col,vec3(.3,.6,.1))),col,.78)*vec3(1.,.973,.94);
        col += vec3(1.,.72,.43)*.024*gauze*sky;
        col += vec3(.98,.62,.25)*.043*ghosts*exp(-abs(q.y+.09+.16*sin(time*.6))*19.);
        col *= exposure;
    } else if (mode == 2) {
        if (band>.01) {
            col.r=exposed_pose(p+vec2(.018*band,0),progress).r;
            col.b=exposed_pose(p-vec2(.018*band,0),progress).b;
        }
        col=mix(col,vec3(dot(col,vec3(.28,.59,.13))),.14);
        col *= .98 + .032*cos(FRAGCOORD.y*1.5);
        // Flash bloom lives in the moving footage under the title layer.
        float lamp=smoothstep(.54,.99,col.b);
        float streak=exp(-abs(p.y-.28-.11*sin(2.68*time))*39.);
        col += .035*grain + flash * (vec3(.86,.93,1.)-col*.66);
        col += vec3(.36,.51,.62)*flash*streak*(.45+.55*lamp);
        col += damage * step(.79,row)*(.48*grain+.25);
        float tracking = abs(UV.y-fract(seconds*.25));
        col += .031*exp(-tracking*38.);
        if (practical>=18 && practical<=20) {
            col *= vec3(.98,1.025,1.08);
            if (practical==18) col+=.044*sqrt(max(col,vec3(0.)))*(1.-col);
            if (practical==20) {
                float reflected=smoothstep(.15,.63,col.r-col.b);
                col+=vec3(.081,.034,.009)*reflected*(.43+.4*sin(time*17.3));
            }
        }
        if (siren) {
            float blue=pow(max(0.,cos(time*12.7)),4.);
            float red=pow(max(0.,-cos(time*12.7)),4.);
            col += vec3(.05,.14,.37)*blue*(1.-UV.x)+vec3(.19,.023,.008)*red*UV.x;
        }
    } else if (mode == 3) {
        // Modulate existing points of practical light. Never draw a new LED.
        float green = smoothstep(.026,.22,col.g-col.r)*smoothstep(.02,.17,col.g-col.b);
        float amber = smoothstep(.08,.35,col.r-col.b)*smoothstep(.045,.28,col.r-col.g);
        float channel = step(.466,p.y);
        float blink = smoothstep(.43,.77,noise(vec2(time*9.,3.+channel*7.)));
        col *= 1.+(.19-.76*blink)*(green+amber);
        if (practical==10) {
            float y=.89-progress*.22;
            vec2 spot=(p-vec2(.62-.14*progress,y))*vec2(6.,19.);
            col+=vec3(.105,.112,.127)*exp(-dot(spot,spot));
        }
        if (practical==1) {
            // A shallow, elliptical fan seen obliquely, behind the fixed metal guard.
            vec2 d=(p-vec2(.665,.567))*vec2(6.4,2.);
            float radius=length(d);
            float disk=smoothstep(.21,.34,radius)*(1.-smoothstep(.82,1.01,radius));
            float blade=sin(7.*atan(d.y,d.x+.00001)+radius*2.4-time*14.);
            col *= 1. + .23*disk*blade*(1.-smoothstep(.08,.28,col.b));
        }
        if (practical==3 || practical==16) {
            col *= vec3(1.06,1.09,1.11);
            float falloff=noise(vec2(3.*p.x-time*.78,p.y));
            col *= .93 + .18*falloff;
            col += vec3(.019,.026,.029)*falloff*(1.-smoothstep(.08,.6,col.b));
        }
    } else if (mode == 4) {
        if (practical==21) {
            // Haze catches the edge of sunlight until the plume hides it.
            float vapor=noise(vec2(5.*p.x+.57*time,11.*p.y+.12*time));
            float lower=smoothstep(.2,.8,p.y);
            col*=vec3(1.01,.973,.95)*(.98+.09*vapor);
            col+=vec3(.073,.049,.035)*vapor*lower;
        } else if (practical==22) {
            float mist=noise(p*vec2(6.,13.)+vec2(.84,.53)*time);
            col*=mix(vec3(.99,1.005,1.025),vec3(.86,1.015,1.11),smoothstep(.51,1.,progress));
            col+=vec3(.09,.11,.12)*mist*smoothstep(.23,.69,p.y)*(1.-p.x);
        } else if (practical==4) {
            // Fragmented sunlight filtered by two different surface waves.
            vec2 bed=vec2(p.x*8.,p.y*14.);
            float water=noise(bed+vec2(.47,-.51)*time);
            float caustic=noise(bed*1.64+vec2(water*2.6,time*.78));
            float rays=noise(vec2((p.x-.26*p.y)*11.+.81*time,.44*time));
            rays*=.83+.41*sin(3.*time-13.*p.x+water*2.);
            col *= .87+.17*rays+.17*water+.16*smoothstep(.65,.94,caustic);
            col += vec3(.019,.102,.129)*rays*pow(1.-p.y,2.);
            float shaft=exp(-abs(.32-p.x+p.y*.24+.061*sin(time*1.85))*7.);
            col+=vec3(.037,.082,.087)*shaft*(1.-p.y);
            col*=vec3(.91,1.,1.078)*(1.04-.21*smoothstep(.41,1.,progress));
        } else if (practical==5 || practical==23) {
            float slide=practical==5 ? p.x+.77*p.y : p.y+.11*p.x;
            float wash=noise(vec2(21.*slide-time*1.32,4.*p.x+3.*p.y));
            float lace=noise(vec2(109.*slide-time*3.7+wash*4.,p.x*21.-time*.33));
            float foam=smoothstep(.19,.63,col.g);
            // The warm shallows stay dark beneath the bright leading edge.
            col += vec3(.87,.94,.96)*foam*((wash-.38)*.22+(lace-.41)*.2);
            col *= vec3(1.015,1.04,1.066)+.16*(wash-.5);
            if (practical==23) col*=mix(vec3(1.),vec3(.86,1.,1.11),smoothstep(.58,1.,progress));
        } else if (practical==24) {
            float wind=noise(vec2(p.x*5.7+time*.67,7.3*p.y+.22*time));
            float heat=noise(p*vec2(55.,18.)+vec2(1.4,3.0)*time);
            float fire=smoothstep(.22,.53,col.r-col.b)*smoothstep(.41,.72,p.y);
            col+=vec3(.24,.111,.042)*fire*heat;
            col*=.93+.15*wind;
        } else if (practical==7) {
            // Low, windblown dust hugging the salt pan beneath the hull.
            float gust=noise(vec2(4.*p.x-time*.65,41.*p.y+time*.08));
            float dust=noise(vec2(11.*p.x-time*1.3,94.*p.y+1.6*gust));
            float bank=exp(-abs(p.y-.525+.024*gust)*14.);
            float veil=noise(p*vec2(6.,14.)-vec2(.92,.086)*time);
            col=mix(col,vec3(.81,.51,.32),.145*veil*(1.-smoothstep(.09,.55,p.y)));
            col=mix(col,vec3(.89,.63,.42),(.21*gust+.17*dust)*bank);
        } else if (practical==9 || practical==6) {
            float mist = noise(p*vec2(6.,9.)-vec2(.19,-.085)*time);
            float billow=noise(p*vec2(14.,26.)+mist*1.17+vec2(-.56,.41)*time);
            float sky=1.-smoothstep(.11,.58,p.y);
            col=mix(col,vec3(.87,.60,.41),sky*(.22*mist+.10*billow));
            col *= 1.+.18*(mist-.5);
        } else if (practical==8) {
            float shadow=smoothstep(.26,.74,noise(p*vec2(2.3,3.1)-vec2(.52,.19)*time));
            col*=.84+.215*shadow;
            col*=vec3(1.025,.968,.90);
        } else {
            col = mix(col,vec3(dot(col,vec3(.3,.6,.1))),.16);
            float fog=noise(vec2(10.*p.x-.46*time,12.*p.y+.33*time));
            col=mix(col,vec3(.83,.57,.35),.19*fog*(1.-p.y));
        }
    } else if (mode == 5) {
        float bloom = smoothstep(.59,.92,col.b);
        col += vec3(.04,.056,.065)*bloom*(.55+.45*sin(time*2.1));
    } else if (mode == 6) {
        // Hold focus on physical objects. Moving light comes from the window.
        float soft = noise(vec2(p.x*3.8-time*.31, p.y+time*.15));
        // A passing shadow softens the side of the window facing the room.
        float shadow = smoothstep(.18,.84,p.x-.26*p.y + .31*sin(1.04*time)+.17*soft);
        col *= .91 + soft*.09 + shadow*.09;
        if (practical==11) {
            // Steam rises from the elliptical rim in texture coordinates.
            float h=.372-p.y;
            float eddy=noise(vec2(p.x*12.+time*.21,h*8.-time*.88));
            float axis=.793+.023*sin(h*24.-time*1.65)+.055*(eddy-.5);
            float plume=exp(-pow(abs(p.x-axis)/(.031+.11*max(h,0.)),2.));
            float flow = noise(vec2(67.*p.x+eddy*2.,17.*h-time*1.68));
            col += vec3(.99,.81,.59)*plume*smoothstep(.0,.047,h)*
                   (1.-smoothstep(.05,.34,h))*smoothstep(.19,.85,flow)*.066;
        }
        col *= exposure;
    } else if (mode == 7) {
        float monitor=smoothstep(.38,.92,col.b);
        float rolloff=exp(-abs(p.y-fract(time*1.71)) * 14.);
        col += vec3(.065,.082,.12)*monitor*(.44+.37*sin(time*11.)+.95*flash+rolloff);
    }
    if (rain) {
        float drops = rainfall(UV,time,1.)+.5*rainfall(UV,time,1.81);
        col += vec3(.24,.30,.38)*drops*(.32+col.b);
    }
    col *= 1.-.46*dot(q,q);
    col += grain*(mode==2 ? .015 : .018);
    COLOR = vec4(col,1.);
}
