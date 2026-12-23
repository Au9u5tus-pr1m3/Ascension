shader_type canvas_item;
render_mode unshaded;

// One final screen pass so the orbit, atmosphere and year display break together.
uniform sampler2D source_frame : hint_screen_texture, repeat_disable, filter_nearest;
uniform float intensity;
uniform float loss;
uniform float clock;
uniform bool ending;

float hash(vec2 p) {
    vec3 v=fract(p.xyx*vec3(.1031,.11369,.13787));
    v+=dot(v,v.yzx+19.19);
    return fract((v.x+v.y)*v.z);
}
void fragment() {
    vec2 uv=SCREEN_UV;
    float f=floor(clock*24.);
    float region=floor(uv.y*(ending ? 32. : 23.));
    float stripe=hash(vec2(region,floor(f*.62)));
    float fine=hash(vec2(floor(uv.y*224.),f+18.));
    float cut=step(.71-intensity*.21,stripe);
    float width=ending ? .16 : .081;
    vec2 grid=vec2(22.,61.);
    vec2 block=floor(uv*grid);
    float dropout=hash(block+floor(f*.51));
    float data=step(.94-intensity*.14,dropout);
    float snag=step(.89,fine);
    vec2 read=uv;
    read.x+=((hash(vec2(region,f))-.5)*2.*width*cut
          +(fine-.72)*snag*.125+(dropout-.92)*data*.42)*intensity;
    read.y+=(hash(block+f)-.5)*.034*data*intensity;
    // As information falls away, horizontal strips slip out of registration.
    read.x+=loss*(stripe-.5)*.53;
    read.y=mix(read.y,floor(read.y*240.)/240.,data*intensity);
    vec2 fringe=vec2((.0017+.012*cut+.006*snag)*intensity,0.);
    vec3 color=texture(source_frame,read).rgb;
    color.r=texture(source_frame,read+fringe).r;
    color.b=texture(source_frame,read-fringe).b;
    float residual=hash(floor(uv*vec2(430.,325.))+f);
    float dropout_mask=step(.65,dropout)*step(.87,stripe);
    color=mix(color,texture(source_frame,read+vec2(.046,-.007)).rgb,
              .42*cut*intensity);
    color+=vec3(.22,.32,.37)*residual*intensity*(snag*.43+dropout_mask*.58);
    color*=1.-intensity*(.46*data+.66*step(.956,fine));
    if (ending) {
        float erase=.70*stripe+.22*dropout+.08*fine;
        color*=smoothstep(loss-.045,loss+.03,erase);
        color*=1.-smoothstep(.72,1.,loss);
    }
    COLOR=vec4(color,1.);
}
