// Directly shade the deck under the two skinned soles. This works on curved
// tread edges and transparent floor panes without extra coplanar geometry.
uniform vec3 heel_l=vec3(0.,-200.,0.);
uniform vec3 heel_r=vec3(0.,-200.,0.);
uniform vec3 toe_l=vec3(0.,-200.,0.);
uniform vec3 toe_r=vec3(0.,-200.,0.);
float sole_weight(vec3 p,vec3 a,vec3 b){
    vec3 axis=b-a;
    float t=clamp(dot(p.xz-a.xz,axis.xz)/max(.0001,dot(axis.xz,axis.xz)),0.,1.);
    vec3 offset=p-a-axis*t;
    float width=.061+.021*t;
    float d=dot(offset.xz,offset.xz)/(width*width)+offset.y*offset.y*64.;
    return exp(-d)*.41+exp(-d*.144)*.146;
}
float ground_contact(vec3 p){
    vec3 delta=p-(heel_l+heel_r)*.5;
    if(dot(delta,delta)>1.8)return 0.;
    return max(sole_weight(p,heel_l,toe_l),sole_weight(p,heel_r,toe_r));
}
