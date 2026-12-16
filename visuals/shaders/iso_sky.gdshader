// Stationary star field behind the cutaway.
shader_type canvas_item;
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
void fragment(){
    vec2 p=UV*vec2(420.,236.);
    float n=hash(floor(p));
    float star=smoothstep(.91,1.,n)*exp(-length(fract(p)-.5)*19.);
    float dust=exp(-abs(UV.y+.52*UV.x-.68)*7.);
    COLOR=vec4(vec3(.012,.019,.045)+vec3(.041,.076,.115)*dust+star*vec3(.78,.84,1.),1.);
}
