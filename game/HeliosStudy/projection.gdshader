shader_type spatial;
render_mode cull_disabled, unshaded, depth_draw_never, shadows_disabled;
uniform float level=0.0;
uniform float pulse=0.0;
uniform float page=0.0;
uniform float confirm=0.0;
float line(float n,float width){
    return 1.-smoothstep(width,width+max(.001,fwidth(n)),abs(n));
}
void fragment(){
    vec2 u=UV;
    vec2 p=(u-.5)*vec2(2.74,1.);
    vec2 q=abs(p)-vec2(1.29,.42);
    float edge=length(max(q,0.0))+min(max(q.x,q.y),0.)-.064;
    float frame=line(edge,.003);
    vec3 gold=vec3(2.84,1.15,.257);
    vec3 ice=vec3(.25,1.15,1.49);
    vec3 rgb=vec3(.006,.061,.102);
    float a=.45;
    if(u.y>.238 && u.y<.87 && abs(p.x)<1.28){
        vec2 tiles=vec2(u.x*12.-.5,(u.y-.24)*4.76);
        vec2 f=fract(tiles)-.5;
        vec2 g=abs(f);
        float hex=max(g.x*.9+g.y*.38,g.y);
        float border=line(hex-.413,.009);
        float id=floor(tiles.x)+11.*floor(tiles.y);
        float selected=1.-step(.5,abs(id-mod(page,33.0)));
        float bars=line(g.x-.115,.023)*step(g.y,.065+.12*fract(id*.389));
        float sigil=max(bars,line(f.y,.019)*step(g.x,.14));
        if(floor(tiles.y)==2.)sigil=line(length(f)-.163,.021);
        float lit=.29*border+sigil*.79+.07*step(hex,.41);
        a+=lit+selected*.33;
        rgb+=mix(ice,gold,selected)*lit+gold*selected*step(hex,.413)*(.2+.46*confirm);
    }
    if(u.y<.222){
        float x=clamp((u.x-.05)/.9,0.,1.);
        float meter=line(u.y-.136,.022)*step(abs(p.x),1.23)*smoothstep(.025,.125,fract(x*45.));
        rgb+=mix(ice*.12,gold,step(x,level))*meter;
        a+=meter;
    }
    float sweep=line(u.y-.92-.019*sin(u.x*52.+pulse*4.)*sin(39.*u.x-pulse*1.52),.003)*step(abs(p.x),1.2);
    rgb+=ice*(frame*.89+.66*sweep);
    ALBEDO=rgb*(.93+.07*sin(333.*u.y+3.*pulse));
    ALPHA=min(1.,a+frame+sweep)*step(edge,.006);
}
