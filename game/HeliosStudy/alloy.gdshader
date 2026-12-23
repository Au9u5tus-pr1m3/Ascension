shader_type spatial;
render_mode cull_disabled;
uniform sampler2D noise_tex : repeat_enable, filter_linear_mipmap_anisotropic;
varying vec3 wp;
varying float bevel;

varying vec3 wn;
varying flat vec4 metal;
void vertex(){
    metal=INSTANCE_CUSTOM.a>.5?INSTANCE_CUSTOM:vec4(COLOR.rgb,round(COLOR.a*32.));
    bevel=0.;
    wn=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    // Use a physical edge radius on stretched ribs, panels and instrument cases.
    if(UV.x>1.5 && INSTANCE_CUSTOM.a>.5){
        vec3 sc=vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),length(MODEL_MATRIX[2].xyz));
        float radius=min(.072,min(sc.x,min(sc.y,sc.z))*.224);
        bevel=1.-smoothstep(.72,.999,max(abs(NORMAL.x),max(abs(NORMAL.y),abs(NORMAL.z))));
        VERTEX=sign(VERTEX)*(.5-(.5-abs(VERTEX))*radius/(.061*sc));
        wn=normalize(mat3(MODEL_MATRIX)*(NORMAL/sc));
    }
    wp=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    int m=int(metal.w+.1)-1;
    NORMAL=normalize(mat3(VIEW_MATRIX)*wn);
    vec3 a=abs(wn);
    if(!FRONT_FACING)NORMAL=-NORMAL;
    vec2 uv=(a.y>max(a.z,a.x)?wp.xz:(a.z>a.x?wp.xy:wp.zy));
    vec4 f=texture(noise_tex,uv*.387);
    vec4 coarse=texture(noise_tex,uv*.0087);
    vec3 detail=texture(noise_tex,uv*.066).rgb;
    vec3 fine=texture(noise_tex,uv*vec2(.136,1.94)).rgb;
    float chip=smoothstep(.69,.78,detail.r*.31+coarse.r*.28+f.b*.41);
    float scale=clamp(1.+(coarse.g-.5)*.18+(detail.g-.5)*.17+(f.r-.5)*.155,.66,1.39);
    bool paint=m==5||m==8||m==19||m==9;
    vec3 body=pow(metal.rgb,vec3(2.2));
    vec3 base=mix(body,paint?vec3(.045,.039,.032):body*1.6,chip*.43);
    float brushed=texture(noise_tex,uv*vec2(.055,2.6)).a;
    float scratches=smoothstep(.77,.87,brushed*.58+f.g*.42);
    float gloss=.423+(coarse.r-.5)*.136+(f.g-.5)*.113+(detail.b-.5)*.179;
    // Long, shallow mill marks and occasional soft scuffs interrupt the clear coat.
    vec2 grain=mat2(vec2(.92,.392),vec2(-.392,.92))*uv;
    vec2 rubbed=texture(noise_tex,grain*vec2(.023,1.24)).rg;
    float nick=smoothstep(.78,.9,rubbed.r*.58+.42*detail.b);
    float wear=bevel*smoothstep(.31,.76,f.r*.57+detail.g*.43);
    if(m==16){
        vec2 weave=sin(uv*vec2(526.,514.)+sin(uv.yx*37.));
        scale*=1.+(weave.x*weave.y)*.138;
    }
    vec2 axis=mat2(vec2(.831,.556),vec2(-.556,.831))*uv;
    vec3 mill=texture(noise_tex,axis*vec2(.012,1.26)).rgb;
    float scuff=smoothstep(.743,.887,.49*mill.x+.33*detail.b+.18*coarse.r);
    float pits=smoothstep(.785,.919,.41*f.r+.29*detail.g+.30*coarse.g);
    ALBEDO=base*scale*(1.-.47*pits)+(scratches*.033+nick*.056+.053*scuff)+wear*(paint?.029:.061);
    METALLIC=paint?.39:(m==10?.02:(m==0||m==1?.48:.7));
    ROUGHNESS=clamp(gloss+(m==10?.49:(m==6||m==7||m==22?-.073:.052))+.14*chip,.14,.96);
    if(m==16){ROUGHNESS=.65;METALLIC=.31;}
    if(m>=31){
        float threads=texture(noise_tex,uv*vec2(.011,.42)).g;
        float ripple=sin(uv.y*185.+4.*sin(uv.x*2.15)+threads*2.3);
        METALLIC=.035;
        if(m==31||m==37){
            ALBEDO*=.76+.59*threads+.098*ripple;
            ROUGHNESS=.472;
        }else{
            ROUGHNESS=(m==33||m==36)?.93:.53;
            ALBEDO*=.83+.39*f.g;
        }
    }
    ROUGHNESS=clamp(ROUGHNESS+(rubbed.y-.5)*.092-wear*.164,.129,.973);
    NORMAL=normalize(NORMAL+(f.rgb-.5)*.012+(fine.rgb-.5)*.028+(mill.yzx-.5)*.012);
    vec3 r=mat3(INV_VIEW_MATRIX)*reflect(-VIEW,NORMAL);
    float facing=clamp(dot(NORMAL,VIEW),0.,1.);
    float edge=pow(1.-facing,3.);
    // Broad reflections from strip lights and cool light spilling in from space.
    float line=abs(r.y-.61+.092*r.z);
    float falloff=exp(-line*line*mix(211.,8.,ROUGHNESS));
    vec3 bounce=vec3(.95,.632,.385)*falloff+vec3(.218,.372,.572)*smoothstep(.17,.84,-r.y);
    EMISSION=ALBEDO*.022+(.018+edge*.069)*bounce*(1.-ROUGHNESS)*(.26+METALLIC);
    if(m==23){
        ROUGHNESS=.116;
        METALLIC=.43;
        EMISSION+=vec3(.002,.006,.012)*(.19+.76*abs(r.y)+edge)+.038*bounce;
    }
}
