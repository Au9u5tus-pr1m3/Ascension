public partial class Helios {
    // Station sections along flight axis. Each pair of sections closes one tapered skin.
    void Shell(int material,params (float x,float y,float w,float h)[] stations){
        V[] last=null;
        foreach(var (x,y,w,h) in stations){
            V[] next={new(x,y+h,-w*.57f),new(x,y+h,w*.57f),new(x,y+h*.29f,w),new(x,y-h*.49f,w),
              new(x,y-h,w*.61f),new(x,y-h,-w*.61f),new(x,y-h*.49f,-w),new(x,y+h*.29f,-w)};
            for(int j=0;j<8;j++){
                int k=(j+1)%8;
                if(last!=null)Face(last[j],next[j],next[k],last[k],material);
                else Face(next[j],next[k],new V(x,y,0),new V(x,y,0),material);
                if(x==stations[^1].x)Face(next[k],next[j],new V(x,y,0),new V(x,y,0),material);
            }
            last=next;
        }
    }
    void Craft(bool heavy){
        int body=heavy?Ivory:Tin,band=heavy?Yellow:Ivory;
        float mid=heavy?1.09f:.876f,w=heavy?1.03f:.73f,h=heavy?.788f:.496f;
        Shell(Iron,(-2.17f,mid,w*.81f,h*.85f),(-1.97f,mid,w,h),(.56f,mid-.161f,w*.823f,h*.626f),(1.52f,mid-.113f,w*.677f,h*.413f),(2.76f,.719f,w*.337f,.166f));
        Shell(body,(-2.03f,mid,w*1.01f,h*1.01f),(-1.68f,mid+.083f,w*1.03f,h*1.09f),(.35f,mid+.103f,w*1.03f,h*1.117f),(.693f,mid+.014f,w*.926f,h));
        Shell(Ink,(.477f,mid+.19f,w*.882f,h*.812f),(.929f,mid+.164f,w*.791f,h*.747f),(1.476f,mid+.131f,w*.732f,h*.607f),(2.389f,.899f,w*.442f,.157f));
        Shell(Glass,(.415f,mid+.21f,w*.963f,h*.91f),(.864f,mid+.199f,w*.914f,h*.87f),(1.472f,mid+.16f,w*.845f,h*.762f),(2.394f,.984f,w*.524f,.199f));
        Shell(body,(.64f,mid-.222f,w*1.063f,h*.589f),(1.55f,mid-.215f,w*.894f,h*.51f),(2.392f,.763f,w*.692f,.213f),(2.87f,.762f,w*.451f,.172f));
        Shell(Black,(2.873f,.763f,w*.457f,.171f),(2.96f,.758f,w*.41f,.123f));
        Shell(band,(-.391f,mid+.097f,w*1.048f,h*1.143f),(-.144f,mid+.097f,w*1.048f,h*1.143f));
        foreach(int s in sides){
            float a=s*w;
            V top=new(1.467f,mid+.16f+h*.766f,a*.49f);
            Beam(new(.66f,mid+.22f+h*.89f,a*.536f),top,.044f,.046f,Iron);
            Beam(top,new(2.41f,1.169f,a*.336f),.05f,.041f,Iron);
            Beam(new(.591f,mid+.192f+h*.878f,a*.549f),new(.631f,mid+h*.44f,a*.975f),.059f,.054f,Plate);
            Beam(new(.631f,mid+h*.44f,a*.975f),new(.617f,mid-.077f,a*.975f),.054f,.051f,Plate);
            Beam(new(1.466f,mid+.151f+h*.213f,a*.846f),new(2.384f,1.031f,a*.526f),.034f,.034f,Tin);
            Beam(new(2.372f,1.166f,a*.292f),new(2.378f,.955f,a*.529f),.039f,.036f,Plate);
            if(s>0)Beam(new(1.473f,mid+.16f+h*.776f,0),new(2.38f,1.193f,0),.046f,.044f,Iron);
            for(int k=0;k<7;k++){
                float xt=.797f+.079f*k;
                B(xt,mid+.218f,a*(.885f-.009f*k),.057f,.017f,.013f,k%4==0?Honey:Steel);
            }
            Beam(top,new(1.483f,mid+.159f+h*.2f,a*.854f),.038f,.046f,Tin);
            Beam(new(1.483f,mid+.16f+h*.2f,a*.854f),new(1.483f,mid-.106f,a*.854f),.052f,.042f,Iron);
            B(2.968f,.774f,a*.246f,.032f,.056f,w*.214f,Lamp);
            B(1.207f,mid-.113f,a*.994f,.616f,.075f,.034f,Yellow,ry(s*.198f));
            // Suspended nacelles with finned heat sinks, a ceramic shroud and recessed drive.
            float offset=(heavy?1.303f:1.517f)*s,r=heavy?.43f:.31f;
            Place(new(-.985f,mid-.087f,offset),()=>{
                Disc(new(-.281f,0,0),X,r,2.124f,Black);
                Disc(new(.046f,0,0),X,r*1.06f,.836f,body);
                for(int i=0;i<6;i++)Disc(new(-1.308f+i*.18f,0,0),X,r*1.055f,.069f,i==5?Copper:Plate);
                for(int i=0;i<18;i++){
                    var angle=rx(i*Tau/18);V p=angle*(Y*r);
                    Box(new V(-.847f,0,0)+p,new(.774f,.04f,.04f),Tin,angle);
                }
                for(int i=0;i<4;i++){
                    float rad=r*(1.102f-.181f*i);
                    Ring(new(-1.354f-.033f*i,0,0),X,rad,.042f,i%2==0?Steel:Bronze,24);
                }
                Disc(new(-1.424f,0,0),X,r*.546f,.079f,Ink);
                for(int j=0;j<4;j++)Disc(new(-1.47f-.014f*j,0,0),X,r*(.45f-j*.102f),.019f,j==0?Bronze:j==1?Iron:j==2?Blue:Wake);
                for(int j=0;j<12;j++){
                    var ang=rx(j*Tau/12);
                    Disc(new V(-1.402f,0,0)+ang*(Y*r*1.098f),X,.018f,.043f,Tin,6);
                }
                Disc(new(.542f,0,0),X,r*1.071f,.119f,Yellow);
                Shell(body,(.618f,0,r*1.065f,r*1.076f),(.991f,-.035f,r*.822f,r*.794f),(1.212f,-.063f,r*.563f,r*.596f));
                Disc(new(1.214f,-.059f,0),X,r*.484f,.034f,Black);
                Ring(new(1.232f,-.059f,0),X,r*.394f,.017f,Bronze,24);
                B(.035f,0,s*r*1.048f,.57f,.133f,.076f,Iron);
                B(.031f,0,s*r*1.132f,.343f,.036f,.018f,Honey);
            });
            Place(new(-.446f,mid-.13f,s*(heavy?1.21f:1.078f)),ry(-s*(heavy?.14f:.357f)),()=>{
                float span=heavy?.647f:.978f;
                Shell(body,(-1.24f,0,span*.856f,.058f),(-.74f,.03f,span,.105f),(.637f,0,span*.793f,.132f),(1.306f,-.074f,span*.42f,.046f));
            });
            // Break up the fairing with a flush access panel, hinges and a sill light.
            Place(new(1.527f,mid-.268f,a*.899f),ry(s*.221f),()=>{
                B(0,0,0,.671f,.17f,.042f,Iron);
                B(0,0,s*.027f,.604f,.138f,.037f,body);
                B(.11f,.014f,s*.052f,.196f,.046f,.025f,Black);
                B(.11f,.014f,s*.067f,.124f,.018f,.012f,Honey);
                for(int j=0;j<3;j++)Stud(new(-.238f+.064f*j,0,s*.052f),Z*s,.017f);
            });
            Beam(new(.38f,mid+.127f,a*.982f),new(1.474f,mid+.106f,a*.822f),.035f,.053f,Steel);
            Beam(new(1.474f,mid+.106f,a*.822f),new(2.384f,.958f,a*.536f),.035f,.039f,Tin);
            for(int j=0;j<6;j++)B(.933f+.093f*j,mid+.091f,a*(.924f-.0154f*j),.04f,.012f,.017f,j==3?Honey:Tin);
            // Canted stabilizers, service hatch, rear fins and docking gear.
            Place(new(-1.35f,mid+h*.756f,a*.713f),rx(s*.394f),()=>{
                Shell(body,(-.711f,.343f,.049f,.348f),(-.501f,.399f,.067f,.463f),(-.189f,.357f,.064f,.431f),(.517f,.046f,.059f,.226f));
                B(-.409f,.602f,.064f*s,.302f,.076f,.014f,band);
            });
            Beam(new(-.91f,mid+h*.751f,a*.731f),new(-1.59f,mid+h*.751f+.359f,a*.907f),.041f,.042f,Iron);
            for(int i=0;i<6;i++)B(-1.602f+i*.152f,mid+h*.527f,a*.942f,.094f,.267f,.077f,Black,rx(-.578f*s));
            B(.131f,mid+h*.37f,a*1.037f,.351f,h*.522f,.073f,Black);
            B(.133f,mid+h*.37f,a*1.079f,.303f,h*.419f,.043f,body);
            for(int i=0;i<2;i++){
                float x=i==0?-1.525f:1.41f;
                V j=new(x,.218f,a*.823f),k=new(x+.228f,mid-.175f,a*.64f);
                Line(j,k,.079f,Tin);
                Rod(j,new(x-.271f,.532f,a*.568f),.048f,Bronze);
                Disc(j,Z,.097f,.174f,Iron);
                Disc(j+Z*.093f*s,Z,.043f,.035f,Yellow,6);
                B(x,.107f,a*.817f,.653f,.135f,.229f,Plate);
                B(x,.044f,a*.817f,.718f,.066f,.268f,Black);
            }
        }
        B(-.954f,mid+h*1.227f,0,1.408f,.173f,w*1.033f,Plate);
        for(int j=-4;j<=4;j++)B(-.934f+j*.132f,mid+h*1.227f+.091f,0,.084f,.031f,w*.914f,Iron);
        Disc(new(-2.141f,mid,0),X,h*.702f,.117f,Plate);
        Ring(new(-2.202f,mid,0),X,h*.573f,.043f,Tin,24);
        for(int i=0;i<16;i++){
            V spoke=rx(i*Tau/16)*Y;
            Disc(new V(-2.219f,mid,0)+spoke*(h*.549f),X,.021f,.039f,Bronze,6);
            Rod(new V(-2.178f,mid,0)+spoke*(h*.763f),new V(-2.178f,mid,0)+spoke*(h*.862f),.017f,Plate);
        }
        Mark(heavy?"D   /   01":"S   /   02",new(-2.219f,mid,0),.14f,-pi/2);
    }
    void DockSigns(){
        Section("Bay identifiers",new(17,High,58),27);
        foreach(int s in sides){
            float z=s<0?54.32f:63.72f;
            B(17,2.463f,z,2.133f,.445f,.166f,Black);
            B(17,2.25f,z,1.842f,.026f,.172f,Honey);
            Mark("SPACECRAFT  /  01 + 02",new(17,2.45f,z+s*.101f),.124f,s<0?pi:0);
            for(int i=0;i<6;i++){
                float a=z-s*i*.545f;
                foreach(int n in sides)Beam(new(17.24f,High+.017f,a),new(16.956f,High+.017f,a+n*.173f),.064f,.012f,Yellow);
            }
        }
    }
    void Berth(){
        HangarLocks();
        Section("Spacecraft dock",new(22,0,58));
        B(22,-1.448f,58,7.69f,3.064f,16.08f,Iron);
        B(22,4.639f,58,7.817f,.396f,16.16f,Iron);
        B(25.582f,3.921f,58,.532f,1.251f,16.16f,Plate);
        B(18.528f,3.846f,58,.412f,1.681f,16.16f,Black);
        B(18.238f,.061f,58,1.485f,.158f,10.04f,Plate);
        for(int i=0;i<13;i++){
            float x=18.978f+.536f*i;
            B(x,.09f,58,.527f,.1f,2.365f,Plate);
            foreach(int n in sides){
                B(x,.143f,58+n*.92f,.518f,.012f,.046f,Yellow);
                B(x,.144f,58+n*.812f,.494f,.012f,.071f,Black);
                for(int j=0;j<6;j++)B(x-.2f+.08f*j,.151f,58+n*.813f,.032f,.009f,.068f,Tin);
            }
        }
        for(int i=-1;i<=1;i++)Line(new(25.396f,.145f,58+i*1.111f),new(25.396f,1.082f,58+i*1.111f),.048f,Iron);
        foreach(float height in new[]{.428f,1.046f})Line(new(25.396f,height,56.816f),new(25.396f,height,59.184f),.033f,Bronze);
        B(24.5f,3.47f,58,.245f,.748f,3.086f,Black);
        Mark("FLIGHT    /    01   +   02",new(24.362f,3.43f,58),.182f,-pi/2);
        foreach(int s in sides){
            bool heavy=s<0;
            float z=58+s*3.6f,end=58+s*7.83f;
            B(22,2.25f,end,7.712f,4.497f,.289f,Plate);
            B(18.556f,2.24f,59+s*6.996f,.18f,4.462f,4.009f,Black);
            B(22,High-.034f,z,7.614f,.064f,4.767f,Iron);
            for(int k=0;k<7;k++){
                float x=19.462f+k*.871f;
                B(x,2.013f,end-.233f*s,.848f,3.84f,.225f,Iron);
                B(x,2.462f,end-.392f*s,.794f,1.857f,.192f,Plate);
                for(int i=0;i<9;i++)B(x,1.929f+.141f*i,end-.499f*s,.641f,.073f,.031f,Black);
                B(x,3.422f,end-.496f*s,.464f,.071f,.045f,Honey);
                B(x,4.227f,z,.342f,.462f,6.82f,Plate);
                for(int i=0;i<6;i++)B(x,4.004f,z+(i-2.5f)*.847f,.129f,.056f,.714f,i%4==0?Lamp:Iron);
            }
            foreach(int n in sides){
                float edge=z+n*2.148f;
                Line(new(19.08f,3.778f,edge),new(25.57f,3.778f,edge),.096f,Copper,.81f);
                B(22.277f,3.54f,edge,6.546f,.233f,.374f,Iron);
                B(22.271f,3.419f,edge,5.655f,.044f,.085f,Lamp);
                B(22.348f,High+.027f,edge,6.662f,.047f,.079f,Yellow);
                B(22.35f,.161f,z+n*.86f,6.444f,.047f,.491f,Plate);
                for(int i=0;i<15;i++){
                    float x=19.282f+i*.421f;
                    B(x,.175f,z+n*1.715f,.23f,.034f,.321f,i%2==0?Black:Yellow,ry(.381f));
                    B(x,.184f,edge-n*.138f,.198f,.052f,.045f,Honey);
                }
            }
            for(int i=0;i<3;i++)Line(new(18.81f,1.174f-i*.232f,end-s*.474f),new(25.54f,1.174f-i*.232f,end-s*.474f),.088f,i==0?Bronze:Iron,.824f);
            B(22,2.465f,end-s*.597f,3.836f,1.205f,.163f,Black);
            Place(new(21.857f,3.419f,z),()=>{
                B(0,0,0,.152f,.496f,2.817f,Iron);
                B(-.085f,0,0,.047f,.406f,2.656f,Black);
                Mark(heavy?"01     DESCENDER":"02     SCOUT",new(-.119f,0,0),.186f,-pi/2);
                foreach(int n in sides){
                    B(-.084f,0,n*1.318f,.088f,.284f,.035f,Honey);
                    Line(new(0,.231f,n*1.056f),new(0,1.053f,n*1.056f),.046f,Steel);
                }
            });
            for(int k=-4;k<=4;k++){
                B(22+.392f*k,2.467f,end-s*.705f,.226f,1.088f,.154f,Iron,rz(.402f));
                if(k%3==1)B(22+.392f*k,2.518f,end-s*.788f,.066f,.491f,.035f,Honey,rz(.402f));
            }
            for(int j=0;j<2;j++){
                float x=19.578f+4.925f*j;
                B(x,.273f,58+s*1.206f,.446f,.341f,.246f,Black);
                B(x,.444f,58+s*1.206f,.237f,.071f,.131f,Lamp);
            }
            Place(new(21.81f,.143f,58+s*1.34f),ry(heavy?0:pi),()=>{
                B(0,.079f,0,.69f,.158f,.462f,Iron);
                B(0,.394f,0,.418f,.622f,.29f,Plate);
                B(0,.411f,.155f,.244f,.377f,.044f,Black);
                foreach(int n in sides)Stud(new(n*.13f,.119f,.219f),Z);
                Mark(heavy?"01":"02",new(0,.41f,.193f),.123f);
                Place(new(0,.764f,0),rx(-1.141f),()=>{
                    B(0,0,0,.812f,.428f,.115f,Iron);
                    B(-.106f,0,.061f,.481f,.331f,.016f,Gauge);
                    for(int i=0;i<3;i++)B(.256f,.104f*i-.106f,.073f,.157f,.079f,.043f,i==2?Honey:Steel);
                });
            });
            Light(new(22.63f,3.25f,z),Lamp,8,6.43f,true);
            bulbs[^1].l.LightSize=.181f;
            Light(new(24.96f,2.841f,z),Blue,4.04f,5);
            Light(new(20.42f,2.262f,58+s*1.657f),Lamp,7.951f,5.143f);
            Light(new(23.69f,2.377f,58+s*1.542f),Lamp,9.31f,5.153f);
            Light(new(24.792f,1.934f,58+s*2.159f),White,3.43f,4.328f);
            Light(new(18.647f,1.929f,58+s*2.95f),Lamp,5.7f,3.79f);
            Light(new(22.15f,1.384f,end-s*1.629f),Honey,5.92f,4.22f);
            Animate(new(22.265f,High+.06f,z),t=>{
                float k=FlightTravel(Value(heavy?"launch":"scout"));
                return Shift(new(28*k,.39f*Smooth(k*7)+2*k*k,0));},()=>Craft(heavy));
        }
        for(int j=0;j<4;j++){
            float h=j;
            Animate(new(63+48*h,18*h-38,-92-35*h),t=>new T(ry(1.03f),new(-89*Sin(.17f*t+h),12*Cos(.17f*t+h),-21*Cos(.17f*t))),()=>Craft(h<2));
        }
    }
}

