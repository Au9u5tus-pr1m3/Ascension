public partial class Helios {
    void Microscope(){
        Place(new(0,1.009f,2.815f),()=>{
            Round(new(0,.064f,.03f),new(.989f,.121f,.577f),.06f,Iron);
            CommitCabin();
            foreach(int s in sides){
                Disc(new(.397f*s,.644f,.089f),Y,.056f,1.075f,Tin);
                for(int j=0;j<9;j++)Disc(new(.397f*s,.724f+j*.037f,.089f),Y,.063f,.014f,Black);
                Disc(new(.397f*s,.191f,.089f),Y,.081f,.122f,Plate);
                Disc(new(.397f*s,.257f,.089f),Y,.078f,.014f,Copper);
                B(s*.374f,1.157f,.094f,.214f,.136f,.215f,Steel);
                Stud(new(.4f*s,1.172f,-.021f),-Z);
                Curve(new(0,.84f,0),new(.168f*s,1.399f,-.392f),new(.586f*s,1.44f,.126f),new(.605f*s,1.042f,.227f),.022f,Black);
            }
            B(0,1.132f,.091f,.757f,.081f,.127f,Iron);
            Animate(new(0,.167f,-.032f),t=>Spin(ry(-Tau*solve)),()=>{
                Disc(V.Zero,Y,.315f,.092f,Plate,48);
                Ring(.037f*Y,Y,.311f,.012f,Bronze);
                for(int j=0;j<8;j++)Place(V.Zero,ry(j*Tau/8),()=>{
                    var p=Z*.203f;
                    Disc(p+.057f*Y,Y,.074f,.041f,Black);
                    Disc(p+.087f*Y,Y,.066f,.017f,Tin);
                    Disc(p+.169f*Y,Y,.048f,.149f,Visor);
                    Disc(p+.139f*Y,Y,.026f,.064f,j==0?Honey:j==5?Blue:Copper,6);
                    Disc(p+.243f*Y,Y,.057f,.018f,Steel);
                    Disc(p+.257f*Y,Y,.043f,.016f,Black);
                });
            });
            Animate(Y*.946f,t=>Shift(Y*(-.173f*Value("research")+.021f*Value("research")*Sin(8*t))),()=>{
                Round(V.Zero,new(.922f,.18f,.277f),.047f,Ivory);CommitCabin();
                Disc(V.Zero,Y,.137f,.315f,Black);
                Disc(-Y*.134f,Y,.149f,.047f,Bronze);
                B(0,-.14f,-.106f,.171f,.09f,.227f,Steel);
                Place(-Z*.235f-Y*.185f,()=>{
                    Disc(V.Zero,Y,.089f,.166f,Plate);
                    for(int j=0;j<5;j++)Disc(Y*(.056f-j*.023f),Y,.091f,.009f,Bronze);
                    Disc(-Y*.101f,Y,.063f,.055f,Tin);
                    Disc(-Y*.137f,Y,.042f,.026f,Blue);
                });
            });
        });
    }
    void LumenArray(){
        Place(new(0,1.557f,2.811f),()=>{
            foreach(int s in sides){
                V p=Y*s*.441f;
                Disc(p,Y,.256f,.151f,Iron);
                B(0,p.Y,.19f,.355f,.147f,.321f,Plate);
                Ring(p-Y*s*.068f,Y,.229f,.014f,Copper);
                Disc(p-Y*s*.104f,Y,.118f,.124f,Black);
                Disc(p-Y*s*.166f,Y,.062f,.016f,Trace);
                Animate(p,t=>Spin(ry(s*(t*.213f+Value("lumen")*1.6f))),()=>{
                    for(int k=0;k<12;k++){
                        Basis b=ry(k*Tau/12);
                        Box(b*Z*.261f,new(.065f,.098f,.049f),k%3==0?Ivory:Steel,b);
                    }
                });
            }
            Animate(V.Zero,t=>Spin(ry(t*.189f)),()=>{
                for(int i=0;i<15;i++){
                    float a=i*Tau/15;
                    var m=ry(a);
                    Animate(V.Zero,t=>{
                        float v=Value("lumen");
                        float speak=.069f*Sin(4*t+a*3)*v;
                        return new T(m*rz(v*.22f),m*Z*(.125f+v*.186f)+Y*speak);
                    },()=>{
                        B(0,0,0,.016f,.446f,.024f,Steel);
                        foreach(int s in sides)Disc(s*Y*.221f,Y,.019f,.061f,Copper);
                        B(0,0,.013f,.008f,.251f,.004f,Trace);
                    });
                }
                Ball(V.Zero,.075f,Honey);
                Ring(V.Zero,X,.11f,.005f,Tin);
                Ring(V.Zero,Y,.113f,.006f,Bronze);
            });
        });
        Mark("L U M E N",new(0,2.217f,2.727f),.053f,pi);
    }
    void Receiver(){
        foreach(int s in sides){
            Line(new(.537f*s,1.098f,2.929f),new(.537f*s,2.129f,2.929f),.056f,Plate,.488f);
            Disc(new(0,1.649f+s*.363f,2.894f),X,.027f,1.058f,Bronze);
            Disc(new(0,1.649f+s*.363f,2.859f),X,.021f,1.081f,Tin);
        }
        for(int k=-5;k<=5;k++){
            float x=k*.087f;
            float h=.281f+.109f*Sin(.61f*k);
            Disc(new(x,1.65f,2.858f),Y,.019f,.728f,Copper);
            foreach(int s in sides){
                Disc(new(x,1.65f+s*.359f,2.858f),Y,.039f,.091f,Steel);
                Disc(new(x,1.65f+s*.312f,2.858f),Y,.031f,.028f,Ivory);
            }
            Animate(new(x,1.65f,2.858f),t=>Shift(Y*(h*.31f*Sin(x*12+t*3.62f)*(.5f+Value("contact")))),()=>{
                Disc(V.Zero,Y,.033f,.136f,Iron);
                for(int i=-2;i<=2;i++)Disc(Y*i*.023f,Y,.036f,.01f,i==0?Blue:Bronze);
            });
        }
        B(0,1.095f,2.817f,1.009f,.141f,.323f,Plate);
        B(0,1.095f,2.65f,.925f,.093f,.015f,28);
        Animate(new(0,1.121f,2.634f),t=>Shift(X*(carrier-.5f)*.867f),()=>B(0,0,0,.014f,.104f,.021f,Trace));
        Mark("C A R R I E R",new(0,2.189f,2.835f),.051f,pi);
    }
}
