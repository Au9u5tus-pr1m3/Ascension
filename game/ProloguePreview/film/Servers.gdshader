shader_type canvas_item;
render_mode unshaded;
uniform float seconds;
uniform float travel;
uniform float yaw;
float rand(vec2 p) {
    vec3 a=fract(p.xyx*vec3(.1031,.1197,.113));
    a+=dot(a,a.zxy+33.33);
    return fract((a.x+a.y)*a.z);
}
float stripe(float x,float w) {
    float a=max(.00001,fwidth(x));
    return 1.-smoothstep(w-a*.55,w+a*.55,abs(fract(x+.5)-.5));
}
vec3 racks(vec2 wall, float side) {
    // Cabinet spacing in metres, vent banks, cable trays, handles, status lamps.
    float z=wall.x/.81;
    float y=wall.y;
    vec2 cell = vec2(floor(z)+side*96.,floor(y*9.));
    float type=rand(cell);
    float rnd=rand(vec2(cell.x,4.));
    float face=fract(z);
    float seam=stripe(z,.028);
    float lip=stripe(9.*y,.08);
    float mesh=stripe(68.*y,.16)*stripe(32.*z,.19);
    float rail=stripe(z+.093,.024)+stripe(z-.08,.023);
    float level = .048+.036*rnd+.027*type+.07*rail+.04*lip-.032*mesh;
    level *= .84+.12*sin(z*2.12)+.16*y;
    level *= 1.-seam*.82;
    level += .08*stripe(z-.048,.005);
    level += .08*stripe(z*2.+.35,.004);
    float vent = stripe(30.*z,.3)*step(.2,face)*step(face,.68);
    level *= 1.0-.47*vent;
    vec3 color=vec3(.53,.76,1.)*level;
    vec2 d=vec2((face-.787)*.81, (fract(y*9.)-.55)/9.);
    float lit=step(.51,rand(cell+floor(seconds*(1.+type*4.))))*step(.15,y)*step(y,2.41);
    float r=length(d);
    float a=clamp(fwidth(z)*.13,.001,.016);
    vec3 lamp = type>.8 ? vec3(.52,.72,.88) : vec3(1.,.51,.134);
    color+=lit*lamp*(.89*(1.-smoothstep(.004,.009+a,r))+.39*exp(-r*64.));
    color+=vec3(.17,.24,.30)*stripe(y/2.58,.025);
    color+=vec3(.5,.62,.72)*stripe(y/2.58-.037,.004)*(.8+.2*sin(3.*z));
    return color;
}
void fragment() {
    vec2 uv=(UV-.5)*vec2(1.77778,-1.);
    vec3 ray=normalize(vec3(uv.x+yaw,uv.y+.022,.89));
    vec3 origin=vec3(.057*sin(travel*.64),1.19,travel);
    // Analytic ray intersections with both racks, floor, and light gantry.
    float tx=(sign(ray.x)*1.18-origin.x)/(ray.x+.000001);
    float ty=((ray.y>0.?2.58:0.)-origin.y)/(ray.y+.000001);
    float depth=min(tx,ty);
    vec3 world=origin+ray*depth;
    float x=world.x;
    float z=world.z;
    vec3 col;
    vec3 steel=vec3(.54,.72,.9);
    if (tx<ty) {
        col=racks(world.zy,sign(world.x));
        float sheen=exp(-abs(world.y-2.1)*1.6)*(.5+.5*cos(z*2.2));
        col+=steel*sheen*.095;
    } else if (ray.y>0.) {
        float ax=abs(x);
        float fixture=stripe(z/2.86,.335)*step(ax,.175);
        float slat=stripe(z*1.7,.06)*step(.24,ax);
        float conduit=stripe(x*8.,.25)*step(.48,ax);
        col=steel*(.088+slat*.087+.059*conduit+.16*stripe(ax-.225,.015));
        col+=vec3(.88,.95,1.)*fixture+.34*steel*exp(-4.5*ax);
    } else {
        float gap=max(stripe(x/.59,.006),stripe(z/.77,.006));
        float light=exp(-abs(x)*3.4)*(.78+.22*cos(z*1.02));
        float track=exp(-abs(abs(x)-1.02)*24.);
        col=steel*(.085+light*.38+track*.17)*(1.-gap*.65);
        col+=steel*stripe(abs(x)-.96,.009)*.31;
        col+=steel*(rand(floor(vec2(x,z)*310.))-.5)*.032;
    }
    vec3 fog=vec3(.32,.435,.52);
    col=mix(col,fog,1.-exp(-max(0.,depth-1.)*.038));
    col+=vec3(.52,.68,.86)*exp(-length(uv+vec2(yaw,.022))*15.);
    col*=1.-.47*dot(uv,uv);
    COLOR=vec4(col,1.);
}
