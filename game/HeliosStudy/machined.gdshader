shader_type spatial;
uniform sampler2D grain : repeat_enable,filter_linear_mipmap_anisotropic;
uniform vec4 finish : source_color;
uniform bool matte;
uniform float glow;
varying vec3 p;
varying vec3 n;
void vertex(){p=VERTEX;n=NORMAL;}
void fragment(){
    vec3 a=abs(n);
    vec2 uv=a.y>max(a.x,a.z)?p.xz:(a.x>a.z?p.zy:p.xy);
    vec3 fine=texture(grain,uv*.831).rgb;
    vec3 skin=texture(grain,uv*.108).rgb;
    vec3 wear=texture(grain,uv*vec2(.013,1.65)).rgb;
    float scratch=smoothstep(.729,.94,.63*wear.g+.37*skin.b);
    ALBEDO=finish.rgb*(.873+.169*skin.x+.123*fine.z)+.084*scratch;
    NORMAL=normalize(NORMAL+.034*(fine-.5)+.02*(wear-.5));
    METALLIC=matte?.176:.687;
    ROUGHNESS=(matte?.568:.384)+.193*(skin.r-.5)+.149*(fine.g-.5);
    EMISSION=finish.rgb*(glow+.018)+vec3(.051,.034,.022)*pow(1.-max(0.,dot(NORMAL,VIEW)),3.);
}
