shader_type spatial;
render_mode cull_disabled;
uniform bool iris;
void fragment(){
    // The model carries radial colour and pupil detail in the vertex colours.
    vec3 dye=max(COLOR.rgb,vec3(.0001));
    ALBEDO=dye*(iris?vec3(.89,1.139,.915):vec3(1.05,1.04,1.));
    EMISSION=ALBEDO*(iris?.19:.236);
    ROUGHNESS=.64;
    SPECULAR=.035;
}
void light(){
    vec3 p=LIGHT_COLOR*ATTENUATION/PI;
    p=p/(1.+p);
    float d=dot(NORMAL,LIGHT);
    float h=max(0.,dot(NORMAL,normalize(LIGHT+VIEW)));
    DIFFUSE_LIGHT+=p*max(0.,d);
    SPECULAR_LIGHT+=p*pow(h,87.)*(iris?.076:.024);
}
