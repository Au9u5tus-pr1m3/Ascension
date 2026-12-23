public partial class Helios {
    // The hot vessel is closed. Two open pressure collars lead to the service ring.
    void Cells(){
        foreach(bool power in new[]{false,true}){
            V c=power?Reactor:Mind;
            Section(power?"Reactor service ring":"Mind reconstruction",c,33);
            V[] ring={new(0,0,-2.68f),new(1.71f,0,-1.83f),new(2.291f,0,0),new(1.71f,0,1.83f),new(0,0,2.68f),new(-1.71f,0,1.83f),new(-2.291f,0,0),new(-1.71f,0,-1.83f)};
            for(int i=0;i<8;i++)Connect(c+ring[i],c+ring[(i+1)%8],.708f);
            if(power){
                Connect(c+ring[0],new(0,Lower,97.6f),.71f);
                Connect(c+ring[6],new(-3.4f,Lower,102),.71f);
            }else Connect(c+ring[4],Mind+Z*4.4f,.71f);
            Place(c,()=>{
                float h=power?4.69f:5.21f;
                V[] plan={new(-1.65f,0,-4.4f),new(1.65f,0,-4.4f),new(3.4f,0,-2.58f),new(3.4f,0,2.58f),
                    new(1.65f,0,4.4f),new(-1.65f,0,4.4f),new(-3.4f,0,2.58f),new(-3.4f,0,-2.58f)};
                for(int i=0;i<8;i++){
                    V a=plan[i],b=plan[(i+1)%8],mid=(a+b)*.5f;
                    float w=a.DistanceTo(b);
                    bool hole=power?i==0||i==6:i==4;
                    Face(a,b,V.Zero,V.Zero,Iron);Face(a+Y*h,b+Y*h,Y*h,Y*h,Black);
                    Beam(a,b,.146f,.072f,Plate);
                    Beam(a,a+Y*h,.327f,.32f,Plate);
                    Place(mid,ry(Atan2(a.Z-b.Z,b.X-a.X)),()=>{
                        if(hole){
                            B(0,(h+3.12f)/2,0,w+.164f,h-3.11f,.358f,Iron);
                            foreach(int s in sides)B(s*(w+3.12f)*.25f,1.557f,0,(w-3.12f)*.5f,3.16f,.24f,Iron);
                            Collar();
                            Mark(i==6?"PORT   /   DRIVE BANK":power?"GYRO   /   BRIDGE":"POD   /   BRIDGE",new(0,3.44f,.197f),.121f);
                        }else{
                            if(power&&i==4){
                                B(0,h*.5f,-.144f,w+.337f,h,.346f,Black);
                                // The pressure boundary stays sealed. Compression is axial.
                                Animate(new(0,.124f,.37f),t=>Shift(-Z*.067f*Value("reactor")),()=>{
                                    Astra("09_Pressure_Hatch",V.Zero,0,.934f);
                                });
                                for(int k=0;k<8;k++){
                                    var bearing=rz(k*Tau/8);
                                    var anchor=Y*1.398f+bearing*Y*1.181f;
                                    Place(anchor,bearing,()=>{
                                        if(k==2||k==6)return;
                                        Disc(.491f*Z,Z,.091f,.34f,Plate);
                                        Disc(.642f*Z,Z,.106f,.112f,Bronze);
                                        Animate(Z*.691f,t=>Shift(-Y*.084f*Value("reactor")-Z*.063f*Value("reactor")),()=>{
                                            Round(-Y*.12f,new(.113f,.332f,.096f),.025f,Plate);
                                            Socket(Z*.046f,Z,.054f);
                                            Disc(-Y*.249f-Z*.035f,Z,.058f,.112f,Black);
                                            B(0,-.184f,.05f,.104f,.032f,.009f,Yellow);
                                        });
                                    });
                                }
                                foreach(int sign in sides){
                                    Animate(new(1.229f*sign,1.376f,.788f),t=>Spin(rz(-sign*.833f*Value("reactor"))),()=>{
                                        Disc(V.Zero,Z,.117f,.561f,Steel);
                                        B(-.148f*sign,0,.244f,.457f,.149f,.154f,Iron);
                                        Stud(Z*.336f,Z,.062f);
                                        B(-.282f*sign,0,.327f,.048f,.132f,.009f,Yellow);
                                    });
                                }
                                Mark("CONTAINMENT     /     SEALED",new(0,2.887f,.363f),.108f);
                                foreach(int s in sides){
                                    B(1.348f*s,1.632f,.257f,.201f,3.394f,.418f,Plate);
                                    B(1.348f*s,.224f,.49f,.29f,.181f,.146f,Black);
                                    B(1.348f*s,.224f,.565f,.213f,.103f,.018f,Lamp);
                                    for(int j=0;j<5;j++)B((.094f+.231f*j)*s,.018f,.814f,.108f,.009f,.398f,j%2==1?Yellow:Black,ry(s*.464f));
                                    Light(new(.996f*s,.696f,.963f),Lamp,2.616f,3.342f);
                                }
                            }else FaceLocalWall(w,h,power);
                        }
                    });
                    var next=ring[(i+1)%8];
                    var n=ring[i].Lerp(next,.5f).Normalized();
                    V f=n*1.52f,g=n*3.124f;
                    Beam(f,g,.044f,.017f,Bronze);
                    for(int j=0;j<6;j++)Beam(f.Lerp(g,j*.121f),f.Lerp(g,j*.121f)+n*.093f,.013f,.022f,Black);
                }
                Ring(Y*.019f,Y,1.61f,.018f,power?Honey:Trace,80);
                Ring(Y*.011f,Y,1.69f,.011f,Tin,80);
                Ring(Y*(h-.118f),Y,2.417f,.065f,Plate);
                for(int i=0;i<24;i++){
                    var n=new V(Sin(i*Tau/24),0,Cos(i*Tau/24));
                    Disc(n*1.437f+Y*.103f,Y,.062f,.091f,Bronze,6);
                }
                if(power)Fission(h);else Thought(h);
            });
        }
    }
    void FaceLocalWall(float width,float h,bool reactor){
        B(0,h*.5f,-.082f,width+.433f,h,.268f,Black);
        B(0,.39f,.066f,width,.781f,.21f,Plate);
        B(0,h-.58f,.053f,width,1.171f,.246f,Iron);
        int n=(int)(width/.307f);
        for(int j=0;j<n;j++){
            float x=(j-(n-1)*.5f)*.3f;
            if(reactor)Line(new(x,.74f,.128f),new(x,h-.767f,.128f),.112f,j%3==1?Bronze:Plate);
            else {
                for(int k=0;k<13;k++)B(x,1.04f+.23f*k,.117f,.281f,.218f,.144f,k%4==0?Plate:Iron);
                B(x,1.73f,.191f,.097f,.022f,.018f,j%3==0?Trace:Tin);
            }
        }
        B(0,.34f,.184f,.486f,.112f,.066f,Lamp);
        Light(new(0,.403f,.526f),Lamp,1.56f,2.9f);
    }
    void Fission(float h){
        Disc(Y*(h*.5f),Y,1.006f,h,Black);
        foreach(float y in new[]{.146f,.338f,.691f,1.154f,2.836f,3.361f,3.74f,4.41f}){
            Disc(Y*y,Y,1.322f,.186f,Iron);
            Ring(Y*(y+.042f),Y,1.324f,.024f,Tin,64);
            Ring(Y*(y-.058f),Y,1.328f,.013f,Bronze,64);
        }
        for(int k=0;k<22;k++)Place(V.Zero,ry(k*Tau/22),()=>{
            B(0,1.986f,1.103f,.276f,1.745f,.163f,Plate);
            B(0,1.993f,1.208f,.213f,1.412f,.069f,Black);
            for(int j=-3;j<=3;j++)B(0,1.996f+j*.163f,1.249f,.136f,.022f,.021f,j%2==0?Honey:Bronze);
            if(k%2!=0)Animate(new(0,1.118f,1.298f),t=>Shift(Y*(.992f*Value("reactor"))),()=>{
                B(0,.472f,0,.249f,1.413f,.089f,Iron);
                foreach(int s in sides)B(.093f*s,.49f,.051f,.021f,1.189f,.021f,Tin);
                for(int j=0;j<3;j++) B(0,1.047f-j*.062f,.047f,.118f,.025f,.017f,Yellow);
            });
            if(k%2==0){
                Line(new(0,.392f,1.354f),new(0,3.486f,1.354f),.073f,Tin,.716f);
                Curve(new(0,3.432f,1.354f),new(0,4.115f,1.321f),new(0,3.735f,2.45f),new(0,h,2.45f),.095f,Copper);
                B(0,.731f,1.391f,.243f,.366f,.137f,Iron);
                B(0,.702f,1.467f,.126f,.109f,.02f,Yellow);
            }
        });
        Animate(Y*3.157f,t=>Spin(ry(.058f*t+Value("reactor")*1.08f)),()=>{
            for(int i=0;i<40;i++){
                var r=ry(i*Tau/40);
                Box(r*Z*1.227f,new(.119f,.229f,.117f),i%4==0?Honey:Steel,r);
            }
        });
        foreach(int m in sides){
            Light(new(m*1.7f,2.91f,.43f),Honey,3.12f,4.32f);
            Light(new(.26f,1.91f,m*1.93f),Lamp,3.883f,4.07f);
        }

        B(0,1.321f,-1.391f,.777f,.511f,.167f,Iron);
        B(0,1.342f,-1.49f,.618f,.339f,.022f,Gauge);
        B(0,1.028f,-1.542f,1.347f,.123f,.384f,Plate);
        B(0,1.012f,-1.734f,1.232f,.046f,.012f,Yellow);
        foreach(int s in sides){
            Dial(new(.521f*s,1.101f,-1.581f),.085f,Bronze);
            for(int j=0;j<3;j++){
                V p=new(.508f*s,1.251f+.14f*j,-1.413f);
                Disc(p,Z,.063f,.196f,Iron);Disc(p-Z*.106f,Z,.044f,.041f,Tin);
                Stud(p-Z*.13f,-Z);
            }
            Beam(new(.527f*s,.717f,-1.31f),new(.527f*s,.997f,-1.666f),.087f,.089f,Iron);
        }
        for(int j=-3;j<=3;j++)B(.091f*j,1.108f,-1.622f,.071f,.048f,.115f,j%3==0?Honey:Black);
        Mark("R E A C T O R     /     0 5",new(0,2.627f,-1.493f),.073f,pi);
    }
    void Thought(float h){
        Disc(Y*.186f,Y,1.531f,.361f,Black);
        Disc(Y*.473f,Y,1.278f,.369f,Plate);
        Disc(Y*.718f,Y,1.309f,.179f,Iron);
        Disc(Y*.812f,Y,1.141f,.038f,Ink);
        Disc(Y*(h-.192f),Y,1.616f,.379f,Iron);
        foreach(float r in new[]{.396f,.801f,1.217f}){
            Ring(Y*.842f,Y,r,.013f,Honey);
            Ring(Y*(h-.398f),Y,r,.011f,White);
        }
        // 47 computational nodes grouped into nine lines of inquiry, leading to Self.
        Animate(V.Zero,t=>Spin(ry(.093f*t+Value("mind")*Tau/9)),()=>{
            for(int k=0;k<9;k++){
                V last=new(0,1.953f,0);
                for(int i=0;i<(k<2?6:5);i++){
                    float a=k*Tau/9+i*.219f,r=.486f+.11f*i;
                    V p=new(r*Cos(a),1.077f+i*.373f,r*Sin(a));
                    Rod(last,p,.008f,Book);Ball(p,.045f+i*.004f,k%3==1?White:Trace);
                    if(i==2)Ring(p,Y,.128f,.006f,Blue,20);
                    last=p;
                }
            }
            Ball(Y*1.953f,.153f,Blue);
            Ring(Y*1.953f,new(.4f,.73f,.19f),.292f,.012f,White);
        });
        Mark("M I N D    /    4 7",new(0,.512f,1.302f),.066f);
        Light(Y*1.77f,Blue,6,6.72f);
        Light(Y*3.932f,Lamp,2.93f,6.19f);
    }
}
