public partial class Helios {
    void SidePane(V a,V b,int s,int k){
        V P(V v,float y,float dx=1.594f)=>v+X*s*dx+Y*y;
        // The deck ramps. Construct both sides of the window from its exact endpoints.
        V Edge(V v,float h)=>new(25.77f*s,h,v.Z);
        V L(V v)=>Edge(v,v.Y+.13f);
        V H(V v)=>Edge(v,Min(3.18f,v.Y+2.31f));
        Face(Edge(a,-2.92f),Edge(b,-2.92f),L(b),L(a),Iron);
        Face(L(a),L(b),H(b),H(a),Visor);
        Face(H(a),H(b),Edge(b,3.375f),Edge(a,3.375f),Plate);
        Face(P(a,-.25f),P(b,-.25f),P(b,.13f),P(a,.13f),Iron);
        Face(P(a,2.31f),P(b,2.31f),P(b,3.06f),P(a,3.06f),Plate);
        Face(P(a,.13f),P(b,.13f),L(b),L(a),Plate);
        Face(P(a,2.31f),P(b,2.31f),H(b),H(a),Iron);
        foreach(var (p,q) in new[]{(L(a),L(b)),(H(a),H(b))}){
            Beam(p,q,.162f,.26f,Black,X);
            Beam(p+X*s*.132f,q+X*s*.132f,.067f,.051f,Steel,X);
        }
        var drop=Y*.267f;
        Beam(L(a)-drop,L(b)-drop,.187f,.104f,Black,X);
        Beam(L(a).Lerp(L(b),.38f)-drop+X*s*.054f,L(a).Lerp(L(b),.62f)-drop+X*s*.054f,.039f,.022f,Honey,X);
        foreach(var v in k==1?new[]{a,b}:new[]{b}){
            Beam(L(v)-X*s*.263f,H(v)-X*s*.263f,.129f,.87f,Iron,X);
            Beam(L(v)+X*s*.163f,H(v)+X*s*.163f,.069f,.06f,Black,X);
            foreach(var p in new[]{L(v)+Y*.163f,H(v)-Y*.163f})Stud(p+X*s*.188f,X*s,.024f);
        }
        foreach(float level in new[]{.156f,2.341f}){
            Beam(P(a,level),P(b,level),.369f,.14f,Steel);
            Rod(P(a,level,1.376f),P(b,level,1.376f),.014f,Steel);
        }
        foreach(V v in new[]{a,b}){
            Beam(P(v,0),P(v,2.416f),.102f,.205f,Iron);
            Beam(P(v,.12f,1.471f),P(v,2.31f,1.471f),.051f,.061f,Tin);
            Rod(P(v,.124f,1.088f),P(v,.902f,1.088f),.032f,Steel);
            Beam(P(v,.132f,1.088f),P(v,.132f),.062f,.078f,Iron);
        }
        Rod(P(a,.902f,1.088f),P(b,.902f,1.088f),.044f,Bronze);
        Rod(P(a,.458f,1.088f),P(b,.458f,1.088f),.019f,Steel);
        if(k%2==0)ScanTrack(a,b,s);
        if(k%2==0)WindowWash((a+b)*.5f,s);
    }
    void StationBed(int j){
        if(j%2==1)Light(new(-.312f,1.966f,0),Lamp,.99f,2.542f);
        B(-1.256f,1.273f,0,.325f,1.639f,1.022f,Black);
        for(int i=-1;i<=1;i++)Line(new(-1.081f,.51f,i*.209f),new(-1.081f,2.091f,i*.209f),.054f,Steel);
        B(-1.026f,1.526f,0,.22f,.661f,.474f,Ivory);
        B(-.926f,1.464f,0,.159f,.511f,.294f,Iron);
        Disc(new(-.829f,1.532f,0),X,.102f,.1f,Black);
        Ring(new(-.769f,1.531f,0),X,.069f,.012f,j%2==0?Trace:Bronze,18);
        for(int k=0;k<3;k++)foreach(int s in sides){
            V a=new(-.967f,1.28f+.19f*k,s*.163f),b=a+new V(.044f,.108f,s*.213f);
            Beam(a,b,.095f,.104f,Plate);Disc(b,X,.071f,.138f,Bronze);
            Beam(b,b+new V(.021f,-.443f,.08f*s),.077f,.081f,Tin);
        }
        for(int i=0;i<8;i++)B(-1.038f,.526f+i*.044f,0,.12f,.028f,.59f,Plate);
        Animate(new(-.967f,.528f,0),t=>Shift(Y*(charge*.00308f)),()=>{
            B(0,0,0,.018f,.021f,.46f,Blue);
            B(0,0,.265f,.029f,.054f,.056f,Lamp);
        });
        Animate(new(-.817f,1.536f,0),t=>Spin(new Basis(X,.852f*Value("charge"))),()=>{
            foreach(int side in sides)Disc(Y*.136f*side,X,.025f,.102f,Bronze);
        });
    }
    void EscapeCap(){
        Section("Data lifeboat",new(-22,0,84),24);
        Place(new(-23.11f,-.91f,84),()=>{
            B(-.14f,1.4f,0,.25f,3.8f,3.71f,Black);
            B(.246f,-.094f,0,.78f,.19f,3.71f,Plate);
            for(int j=0;j<8;j++)Disc(new(.025f*j,1.412f,0),X,1.475f-.143f*j,.08f,j%2==0?Plate:Iron);
            Ring(new(.17f,1.412f,0),X,.963f,.016f,Honey);
            B(.239f,1.402f,0,.237f,.936f,.731f,Plate);
            B(.377f,1.417f,0,.091f,.756f,.517f,Ivory);
            B(.449f,1.445f,0,.052f,.61f,.069f,Yellow);
            foreach(int s in sides)Disc(new(.449f,1.435f+s*.238f,0),X,.076f,.089f,Iron,6);
            Mark("DATA    /    EGRESS",new(.286f,2.219f,0),.082f,pi/2);
            Light(new(1.08f,2.331f,0),Lamp,1.74f,3);
        });
    }
    void Shrine(){
        // Recess in one frame of the port transfer tube.
        Section("The First",new(-12.91f,Low,40),22);
        Place(new(-12.9075f,Low,40),ry(pi),()=>{
            B(0,1.479f,-1.613f,1.52f,3.412f,.17f,Iron);
            B(0,1.437f,-1.509f,1.264f,1.34f,.139f,Void);
            B(0,.468f,-1.23f,1.455f,.976f,.723f,Iron);
            B(0,.992f,-1.18f,1.469f,.094f,.717f,Tin);
            B(0,2.443f,-1.233f,1.452f,.754f,.751f,Iron);
            foreach(int s in sides){
                B(.678f*s,1.445f,-1.23f,.097f,1.41f,.74f,Plate);
                B(.604f*s,1.508f,-1.405f,.019f,.955f,.021f,Bronze);
                for(int j=0;j<3;j++){
                    V p=new(s*(.344f+j*.077f),1.048f,-1.152f+.122f*Cos(j));
                    Disc(p+Y*.061f,Y,.03f,.133f,Bronze);
                    Disc(p+Y*.153f,Y,.017f,.069f,Lamp);
                }
            }
            Ring(new(0,1.601f,-1.363f),Z,.296f,.018f,Bronze);
            Ring(new(0,1.601f,-1.362f),Z,.275f,.005f,Honey);
            Ball(new(0,1.602f,-1.288f),.104f,Bronze);
            foreach(int sign in sides)Animate(new(sign*.43f,1.05f,-.983f),t=>Spin(ry(sign*1.023f*Value("shrine"))),()=>{
                Disc(V.Zero,Y,.054f,.027f,Bronze);
                Disc(Y*.112f,Y,.026f,.193f,Black);
                Ring(Y*.192f,Y,.047f,.011f,Bronze,16);
                Ball(Y*.201f,.019f,Honey);
                B(.074f*sign,.11f,0,.138f,.137f,.023f,Bronze);
            });
            Animate(new(0,1.602f,-1.288f),t=>Shift(Z*.124f*Value("shrine")),()=>Ball(V.Zero,.063f,Lamp));
            for(int i=0;i<24;i++){
                var n=new V(Sin(i*Tau/24),Cos(i*Tau/24),0);
                Rod(new V(0,1.601f,-1.36f)+n*.319f,new V(0,1.601f,-1.36f)+n*(i%3==0?.412f:.345f),.009f,Tin);
            }
            Mark("T H E    F I R S T",new(0,1.121f,-1.051f),.048f);
            Light(new(0,1.231f,-.891f),Honey,2.17f,1.47f);
            indicators.Add((bulbs[^1].l,"shrine"));
        });
    }
    // A single upright sleeve cradle, recessed at the end of the transfer tube.
    float release;
    bool inPod,opening;
    void WakePod(){
        Section("Interface 01",Pod,29);
        Place(Pod,ry(pi/2),()=>{
            B(0,1.33f,-.916f,3.63f,4.05f,.517f,Iron);
            B(0,-.097f,.373f,3.64f,.194f,2.062f,Plate);
            B(0,2.903f,.266f,3.64f,.467f,2.237f,Black);
            Disc(Y*.032f,Y,.681f,.068f,Black);
            Ring(Y*.069f,Y,.578f,.012f,Honey);
            B(0,1.194f,-.413f,.613f,1.844f,.342f,Black);
            for(int i=0;i<9;i++)B(0,.496f+i*.151f,-.224f,.533f,.116f,.117f,i==5?Plate:Iron);
            foreach(int s in sides){
                B(1.201f*s,1.414f,.234f,1.131f,3.656f,2.228f,Plate);
                B(.741f*s,1.311f,.384f,.365f,2.374f,1.246f,Iron);
                B(.559f*s,1.292f,.211f,.054f,1.873f,.046f,Iron);
                Animate(new(.519f*s,1.002f,.211f),t=>Shift(Y*(.897f*Value("sleeve")+.091f*Sin(t*2)*Value("sleeve"))),()=>{
                    B(0,0,0,.094f,.192f,.141f,Tin);
                    Disc(new(-.057f*s,0,0),X,.036f,.022f,Blue);
                });
                for(int j=0;j<12;j++)B(.716f*s,.24f+j*.17f,1.032f,.281f,.124f,.15f,j%4==0?Ivory:Plate);
                Line(new(.938f*s,.05f,1.252f),new(.938f*s,2.617f,1.252f),.115f,Steel,.773f);
                B(.991f*s,1.053f,1.356f,.259f,.397f,.171f,Iron);
                Line(new(.592f*s,.346f,.982f),new(.592f*s,2.274f,.982f),.031f,Bronze,.279f);
                for(int j=0;j<6;j++){
                    var latch=new V(.698f*s,.229f+.347f*j,1.132f);
                    Stud(latch,Z,.04f);
                    Animate(latch,t=>Spin(rz(-s*1.087f*Smooth(release*3.2f))),()=>{
                        B(-s*.046f,0,0,.126f,.036f,.024f,Steel);
                        Disc(-X*s*.101f,Z,.029f,.038f,Bronze,6);
                    });
                }
                Curve(new(.99f*s,1.25f,1.334f),new(.944f*s,1.951f,1.423f),new(.727f*s,1.662f,1.166f),new(.734f*s,2.283f,1.083f),.021f,Black);
                B(.99f*s,1.044f,1.454f,.166f,.13f,.022f,Honey);
                Animate(new(.322f*s,1.268f,.813f),t=>Shift(X*(s*.732f*Smooth(release))),()=>{
                    B(0,-.768f,0,.641f,1.023f,.194f,Ivory);
                    B(0,1.032f,0,.64f,.468f,.214f,Plate);
                    B(0,.273f,0,.634f,1.081f,.026f,Glass);
                    B(-.279f*s,.237f,0,.073f,1.402f,.144f,Plate);
                    B(.292f*s,.298f,0,.06f,1.32f,.138f,Iron);
                    B(0,-.341f,-.107f,.641f,.066f,.021f,Yellow);
                    for(int k=0;k<6;k++)B(.068f*s,-.489f-k*.078f,-.104f,.328f,.047f,.034f,Iron);
                    B(0,.868f,-.121f,.521f,.027f,.031f,Honey);
                });
            }
            B(0,2.473f,1.25f,2.213f,.464f,.22f,Iron);
            Mark("N O A H     /     0 1",new(0,2.455f,1.381f),.076f);
            Light(new(0,2.237f,.23f),Honey,2.62f,2.97f);
            Light(new(0,1.922f,1.688f),Lamp,2.12f,2.93f);
        });
    }
    void BeginInPod(){
        feet=Pod;yaw=-pi/2;pitch=-.231f;inPod=true;opening=false;release=0;
        replyTime=0;route=null;selected=0;outside=atlas=seated=bare=false;walk=0;
        View();Refresh();
    }
    void Unseal(float dt){
        if(!opening)return;
        release=Min(1,release+dt*.82f);
        if(release<1)return;
        feet.X=Min(-20.31f,feet.X+dt*1.416f);
        if(feet.X>=-20.31f){
            inPod=opening=false;
            if(tutorial)NewTrail();
            else Say("Noah. I remember when I had no inside.");
        }
    }
}
