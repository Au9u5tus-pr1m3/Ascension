shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
uniform sampler2D mask:source_color,filter_linear_mipmap_anisotropic;
uniform sampler2D grooves:hint_normal,filter_linear_mipmap_anisotropic;
uniform sampler2D finish:filter_linear_mipmap_anisotropic;
uniform bool face;
void fragment() {
    vec3 glaze=texture(mask,UV).rgb;
    vec3 orm=texture(finish,UV).rgb;
    vec3 undercoat=face?pow(max(COLOR.rgb,vec3(.001)),vec3(1.14)):vec3(1.);
    float f=1.-clamp(dot(NORMAL,VIEW),0.,1.);
    float flow=dot(glaze,vec3(-1.6,.5,1.6))+dot(texture(grooves,UV).rg,vec2(.7,1.2));
    float blue=.5+.5*sin(6.2*f+flow*5.);
    vec3 chroma=mix(vec3(1.045,.96,.9),vec3(.88,.966,1.14),blue);
    float rim=smoothstep(.13,1.,f);
    ALBEDO=.84*mix(glaze,vec3(.779,.694,.631),face?.772:.61)*undercoat*mix(vec3(1.08,1.005,.961),chroma,(face?.25:.38)+.32*rim);
    METALLIC=.07+.23*orm.b;
    ROUGHNESS=clamp(orm.g*.52+(face?.235:.186),.225,.51);
    NORMAL_MAP=texture(grooves,UV).rgb;
    NORMAL_MAP_DEPTH=face?.105:.28;
    CLEARCOAT=face?.18:.24;
    CLEARCOAT_ROUGHNESS=.223;
    EMISSION=ALBEDO*(.019+rim*.069)*chroma;
}

void light(){
    // Compress point-source peaks before the cabin exposure curve.
    vec3 power=LIGHT_COLOR*ATTENUATION/PI;
    power=power/(1.+.67*power);
    float d=max(0.,dot(NORMAL,LIGHT));
    vec3 h=normalize(LIGHT+VIEW);
    float nh=max(0.,dot(NORMAL,h));
    float fres=pow(1.-max(dot(VIEW,NORMAL),0.),4.);
    float lobe=pow(nh,mix(196.,36.,ROUGHNESS));
    float soft=pow(nh,14.)*.054;
    DIFFUSE_LIGHT+=.77*power*d;
    SPECULAR_LIGHT+=power*(soft+lobe*(.26+.36*fres))*smoothstep(.0,.38,d);
}
