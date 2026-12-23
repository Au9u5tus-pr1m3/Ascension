shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;
uniform bool gilt=false;
uniform float projection=0.0;

void fragment(){
    vec3 n=normalize(NORMAL);
    float rim=pow(1.-clamp(dot(n,VIEW),0.,1.),2.);
    // Grain stays on the ceramic as the fingers move.
    vec2 p=UV-vec2(.5);
    float vein=p.x*81.+p.y*6.+2.9*sin(p.y*19.+p.x*15.)+.4*sin(p.y*35.);
    float fibre=sin(vein*4.)*.023+sin(vein*12.+p.y*71.)*.012;
    float shift=.5+.5*cos(vein+rim*6.);
    vec3 pearl=mix(vec3(.94,.884,.814),vec3(.801,.884,.985),shift*.46+.41*rim)+fibre;
    vec3 base=gilt?vec3(.96,.408,.051):pearl;
    float shade=gilt?1.:COLOR.r;
    ALBEDO=gilt?base:base*.56*shade;
    ROUGHNESS=gilt?.245:.308+fibre;
    METALLIC=gilt?.84:.086;
    CLEARCOAT=gilt?.12:.32;
    CLEARCOAT_ROUGHNESS=.185;
    // Soft reflected panels on the glossy shell and bounce from the imprint.
    vec3 r=reflect(-VIEW,n);
    float card=smoothstep(.73,1.,dot(r,normalize(vec3(.42,.64,-.74))));
    float edge=smoothstep(.77,1.,dot(r,normalize(vec3(-.78,.14,.39))));
    vec3 cast=vec3(.044,.161,.20)*projection*smoothstep(-.1,.48,.5-UV.y);
    float glint=smoothstep(.989,1.,dot(r,normalize(vec3(-.35,.62,-.82))));
    EMISSION=shade*(base*((gilt?.248:.076)+rim*.117+(.27+.49*float(gilt))*card)
         +vec3(.77,.881,1.)*edge*.194+cast+vec3(1.,.82,.59)*glint*.42);
}
void light(){
    vec3 p=LIGHT_COLOR*ATTENUATION/PI;
    p=p/(1.+1.72*p);
    float d=max(dot(NORMAL,LIGHT),0.);
    float h=max(dot(NORMAL,normalize(LIGHT+VIEW)),0.);
    DIFFUSE_LIGHT+=p*(.055+1.06*d);
    SPECULAR_LIGHT+=p*(.062*pow(h,11.)+.58*pow(h,136.))*smoothstep(0.,.28,d);
}
