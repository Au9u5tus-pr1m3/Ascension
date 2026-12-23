public partial class Helios {
    void Module(Cut kind,int j,float len,bool left,bool right){
        foreach(int s in sides){
            if(s<0&&left||s>0&&right)continue;
            Place(V.Zero,s<0?Basis.Identity:ry(pi),()=>{
                float w=len*.962f;
                Reserve(kind,j,w);
                // Everything is mounted to Atlas. Noah's floor was installed last.
                B(-1.509f,1.41f,0,.185f,2.134f,w,Iron);
                B(-1.217f,.298f,0,.48f,.237f,w,Plate);
                B(-1.336f,2.219f,0,.37f,.302f,w,Plate);
                if(kind!=Cut.Honeycomb){
                    B(-1.237f,1.3f,w*.46f,.241f,2.13f,.112f,Plate);
                    for(int k=0;k<5;k++)Stud(new(-1.116f,.527f+k*.393f,w*.46f),X,.031f);
                    foreach(int sign in sides){
                        V corner=new(-.959f,.371f,w*.369f*sign);
                        Beam(corner,corner+new V(-.219f,.251f,0),.088f,.124f,Iron,Z);
                        Disc(corner,X,.034f,.073f,Tin,6);
                    }
                    B(-1.084f,.392f,w*.315f,.107f,.061f,.147f,Yellow);
                }
                void Cabinet(){
                    EquipmentBay(kind,w,j,s);
                }
                void Stand(){
                    B(-1.209f,.69f,0,.31f,.589f,w*.832f,Iron);
                    B(-1.211f,.982f,0,.507f,.112f,w*.836f,Tin);
                    B(-1.391f,1.929f,0,.273f,.082f,w*.832f,Black);
                    Disc(new(-1.293f,1.891f,0),Y,.068f,.028f,Lamp);
                    Light(new(-1.161f,1.83f,0),Lamp,.95f,1.9f);
                }
                if(kind==Cut.Archive&&j%2==1){
                    Animate(new(-1.156f,.385f,0),t=>Shift(X*(.061f*Value("archive"))),()=>Astra("06_Archive_Rack",V.Zero,pi/2,.807f));
                    B(-1.161f,2.278f,0,.706f,.084f,.961f,Iron);
                }else if(kind==Cut.Archive||kind==Cut.Data&&s>0){
                    B(-1.244f,1.337f,0,.467f,1.934f,w*.869f,Void);
                    for(int k=0;k<24;k++){
                        var y=.481f+k*.0747f;
                        B(-.998f,y,0,.121f,.058f,w*.749f,k%4==0?Plate:Iron);
                        foreach(int m in sides)B(-.931f,y,w*.335f*m,.048f,.044f,.104f,Steel);
                        if((k+j)%3==1)B(-.931f,y,w*.233f,.014f,.016f,.037f,s<0?Trace:Black);
                    }
                    foreach(int m in sides)B(-.971f,1.338f,w*.413f*m,.135f,1.997f,.082f,Steel);
                    foreach(int sign in sides){
                        var rail=new V(-.923f,1.337f,w*.4f*sign);
                        Disc(rail,Y,.026f,1.944f,Bronze);
                        for(int slot=-2;slot<=2;slot++){
                            var p=rail+Y*(.416f*slot);
                            Box(p,new(.078f,.316f,.116f),Plate);
                            foreach(int k in sides)Socket(p+X*.041f+Y*.119f*k,X,.013f);
                        }
                    }
                    if(j%4==0&&kind==Cut.Archive){
                        B(-.938f,1.36f,-.31f,.117f,1.913f,.118f,Bronze);
                        Animate(new(-.864f,1.22f,-.31f),t=>Shift(new V(Status("archive")?.076f:0,.488f*Sin(t*.73f),0)),()=>{
                            B(0,0,0,.227f,.327f,.23f,Ivory);
                            B(.073f,0,.243f,.096f,.094f,.513f,Plate);
                            B(.121f,0,.414f,.028f,.03f,.156f,Bronze);
                            foreach(int sign in sides){
                                Disc(new(.081f,sign*.059f,.277f),Z,.022f,.394f,Tin);
                                Disc(new(.094f,sign*.132f,0),X,.027f,.064f,Iron);
                            }
                            Animate(Z*.355f,t=>Shift(Z*.154f*Value("archive")),()=>{
                                B(.074f,0,0,.139f,.119f,.126f,Steel);
                                Socket(X*.149f,X,.037f);
                                foreach(int k in sides)B(.093f,.041f*k,.079f,.049f,.022f,.148f,Black);
                            });
                        });
                    }
                }else if(kind==Cut.Fibres){
                    if(s<0)FibreArch(w,j);
                }else if(kind==Cut.Coil&&s>0){
                    Magnet(w,j);
                }else if(kind==Cut.Bus||kind==Cut.Data&&s<0){
                    if(s<0&&j%2==1)SpineRelay(w,j);else Busbar(w,j,s);
                }else if(kind==Cut.Honeycomb){
                    if(s==-1){
                        Light(new(-.138f,j%2==0?1.865f:.913f,.211f),Lamp,2.711f,3.29f);
                        bulbs[^1].l.LightSpecular=.327f;
                        bulbs[^1].l.LightSize=.156f;
                    }
                    if(j%2==0&&s==1){
                        // The dial is attached to the pressure regulator at the equator of the tank.
                        Disc(new(-.764f,1.21f,0),X,.163f,.128f,Iron);
                        Ring(new(-.697f,1.21f,0),X,.142f,.014f,Bronze,32);
                        Disc(new(-.694f,1.21f,0),X,.118f,.017f,Black);
                        for(int i=-6;i<=6;i++){
                            var n=new Basis(X,i*.316f)*Y;
                            Rod(new V(-.679f,1.21f,0)+n*.09f,new V(-.679f,1.21f,0)+n*.112f,.004f,i%2==0?Tin:Bronze);
                        }
                        Animate(new(-.674f,1.21f,0),t=>Spin(new Basis(X,(fuel-50)*.0379f)),()=>{
                            Disc(V.Zero,X,.019f,.027f,Steel);
                            Rod(V.Zero,Y*.087f,.006f,Honey);
                        });
                    }
                    if(j%2==1&&s<0){
                        float scale=Min(.721f,w*.335f);
                        Animate(new(-.746f-scale*1.406f,.287f,0),t=>Shift(Y*(.037f*Value("tank"))),()=>Astra("08_Storage_Tank",V.Zero,pi/2,scale));
                        Disc(new(-1.411f,.207f,0),Y,w*.385f,.162f,Iron);
                        return;
                    }
                    foreach(int k in new[]{0,1}){
                        float radius=Min(1.272f,len*.557f);
                        V p=new(-radius-.749f,1.21f+k*radius*1.852f,0);
                        Ball(p,radius,Coal);Disc(p,Y,radius*1.023f,.146f,Plate);
                        B(-.746f,p.Y,0,.098f,.197f,.283f,Tin);
                        foreach(int v in sides){
                            V a=new(-.888f,p.Y+.045f,v*.221f);
                            Curve(a,a+Y*.387f,a+Y*.381f-X*.211f,a+Y*.72f-X*.338f,.029f,Bronze);
                            Disc(a,Y,.05f,.108f,Tin,6);
                        }
                    }
                }else if(kind==Cut.Cooler){
                    if(s==1)Radiator(w,j);else Lagging(len,j);
                }else if(kind==Cut.Bearing){
                    Jack(w,"gyro",j);
                }else if(kind==Cut.Charge){
                    StationBed(j);
                }else if(kind==Cut.Sleeve&&s>0){
                    Stand();InductionSocket();
                }else if(kind==Cut.Cutter){
                    if(w<1.22f)ShellStore(w,j);
                    else if(j==2&&s>0){Stand();Grinder();}
                    else if(s<0&&j%2==1){Stand();ForgeArm(j);}
                    else if((s<0&&j==2)||(s>0&&j==3))PressedScrap(w,j);
                    else ShellStore(w,j);
                }else if(kind==Cut.Escape){
                    for(int i=-1;i<=1;i++){
                        Disc(new(-1.286f,1.31f,i*w*.281f),Y,.192f,1.709f,Iron);
                        foreach(float h in new[]{.58f,.75f,1.9f,2.077f})Disc(new(-1.285f,h,i*w*.281f),Y,.207f,.069f,h<1?Steel:Bronze);
                        float z=i*w*.281f;
                        Animate(new(-1.286f,1.41f,z),t=>Shift(Y*(.94f*fix-.48f)),()=>{
                            Disc(V.Zero,Y,.216f,.074f,Tin);
                            B(.201f,0,0,.036f,.131f,.076f,Yellow);
                        });
                    }
                }else Cabinet();
            });
        }
    }
    void Tether(){
        B(-1.29f,1.273f,0,.34f,1.691f,1.165f,Iron);
        B(-1.116f,1.38f,0,.051f,1.409f,1.049f,Black);
        Animate(new(-1,1.665f,0),t=>Spin(rx(3.86f*check+.057f*Value("port")*Sin(5*t))),()=>Place(new(1,-1.665f,0),()=>{
        Disc(new(-1.072f,1.665f,0),X,.335f,.183f,Plate);
        Drawn(t=>new(-1.203f+t*.32f,1.665f+.306f*Sin(t*Tau*5),.306f*Cos(t*Tau*5)),X,.032f,.038f,Steel,260,18,1,.0021f);
        for(int i=0;i<5;i++){
            var n=rx(i*Tau/5)*Y;
            Beam(new V(-.877f,1.665f,0)+n*.101f,new V(-.877f,1.665f,0)+n*.291f,.024f,.038f,i==1?Yellow:Plate,X);
        }
        }));
        B(-.835f,1.665f,0,.058f,.111f,.712f,Plate);
        Disc(new(-.799f,1.665f,0),X,.06f,.04f,Bronze,6);
        Rod(new(-.901f,1.665f,.276f),new(-.901f,1.403f,.41f),.026f,Steel);
        Disc(new(-.901f,1.404f,.411f),Y,.041f,.087f,Bronze);
        Ring(new(-.901f,1.292f,.41f),X,.073f,.018f,Tin,18);
        for(int j=0;j<12;j++){
            V r=rx(j*Tau/12)*Y;
            Stud(new V(-.971f,1.665f,0)+r*.229f,X,.023f);
            Rod(new V(-.966f,1.665f,0)+r*.088f,new V(-.971f,1.665f,0)+r*.19f,.013f,Black);
        }
        Disc(new(-.917f,1.665f,0),X,.13f,.147f,Black);
        Disc(new(-.825f,1.665f,0),X,.11f,.042f,Tin);
        Ring(new(-.796f,1.665f,0),X,.083f,.013f,Bronze,24);
        foreach(int m in sides){
            float z=.191f*m;
            B(-1.003f,.883f,z,.244f,.573f,.21f,Iron);
            B(-.957f,.69f,z,.34f,.178f,.216f,Plate);
            B(-.897f,.811f,z,.128f,.233f,.191f,Black,rz(-.39f));
            B(-.848f,.907f,z,.111f,.076f,.334f,Bronze);
            for(int i=0;i<8;i++)B(-.793f,.627f+i*.065f,z,.05f,.044f,.171f,i==4?Yellow:Iron);
        }
        B(-1.104f,2.053f,0,.182f,.049f,.742f,Lamp);
        Light(new(-.692f,1.926f,0),Lamp,1.09f,2.22f);
    }
    void Grinder(){
        B(-1.202f,1.407f,0,.445f,.809f,1.153f,Void);
        foreach(int m in sides){
            B(-1.127f,1.341f,m*.564f,.528f,.753f,.076f,Plate);
            B(-.885f,1.09f,m*.489f,.407f,.129f,.083f,Tin);
            Animate(new(-1.033f,1.391f+.144f*m,0),
                t=>Spin(rz(m*(feedAngle))),()=>{
                Disc(V.Zero,Z,.105f,1.061f,Iron);
                for(int i=-5;i<=5;i++){
                    float z=i*.09f+m*.0225f;
                    Disc(Z*z,Z,.138f,.039f,Tin);
                    for(int n=0;n<5;n++){
                        var b=rz(n*Tau/5+i*.35f);
                        Box(b*(Y*.128f)+Z*z,new(.069f,.071f,.038f),Steel,b);
                    }
                }
            });
        }
        foreach(int s in sides){
            V p=new(-.904f,1.782f,.41f*s);
            Beam(p,p-Y*.202f+Z*.171f*s,.134f,.346f,Plate,X);
            Line(p-X*.362f,p-X*.362f+Y*.493f,.044f,Bronze);
            B(-.928f,1.329f,.573f*s,.272f,.462f,.144f,Iron);
            for(int k=-1;k<=1;k++)Socket(new(-.789f,1.372f+k*.144f,.565f*s),X,.034f);
        }
        B(-1.037f,1.796f,0,.562f,.138f,1.211f,Plate);
        for(int i=0;i<8;i++)B(-.747f,1.792f,(i-3.5f)*.117f,.019f,.094f,.045f,Yellow,rx(-.44f));
        B(-.953f,1.021f,0,.611f,.045f,.91f,Black);
        for(int i=0;i<8;i++)Disc(new(-.665f-i*.076f,1.047f,0),Z,.034f,.909f,Steel);
        for(int i=0;i<7;i++){
            var q=new V(-.665f-i*.076f,1.047f,0);
            Animate(q,time=>Spin(rz(feedAngle*3)),()=>B(.034f,0,0,.004f,.007f,.826f,Tin));
        }
        Animate(new(-.778f,1.115f,0),t=>new T(rz(-.81f*recovered)*Basis.FromScale(S(1-.94f*Smooth((recovered-.6f)*2.5f))),
            new(-.261f*recovered,.114f*recovered+.007f*Value("scrap")*Sin(t*38),0)),()=>Place(new(.778f,-1.115f,0),()=>{
        for(int k=-1;k<=1;k++){
            int slot=k;
            var a=new V(-.777f,1.112f,k*.273f);
            Patch(13,18,(i,h)=>{
                float x=i/13f-.5f,y=h/18f-.5f;
                return a+new V(.193f*x,.033f+.066f*Cos(3.043f*y)+.013f*Sin(i*2.17f+slot+y*6)+.015f*Sin(h*.745f-x*4.2f),.23f*y+.018f*Sin(x*13.4f));
            },k==0?Tin:Steel,true);
            Race(a+Y*.106f,new(.874f,.361f,.278f),.065f,.058f,.007f,Tin,36);
        }
        for(int i=0;i<18;i++){
            var b=ry(2.3f*i)*rx(Sin(i*1.7f))*rz(.864f*i);
            var p=new V(-.79f+.069f*Sin(i),1.135f+.05f*Sin(i*1.38f),.353f*Cos(3.12f*i+.56f*i));
            Box(p,new(.141f,.022f,.098f),i%3==0?Tin:Plate,b);
            Box(p+b*X*.057f,new(.057f,.024f,.102f),Steel,b*rz(.86f));
        }
        Ring(new(-.738f,1.178f,.203f),new(.83f,.61f,.26f),.098f,.018f,Tin);
        }));
    }
    void ForgeArm(int j){
        V a=new(-1.42f,1.871f,.293f),b=new(-1.141f,1.72f,-.211f),c=new(-1.054f,1.463f,0);
        Disc(a-X*.061f,X,.165f,.097f,Steel);
        Animate(a,t=>Spin(rx(.202f*Sin(formed*Tau)*Value("forge"))),()=>Place(-a,()=>{
        Beam(a,b,.166f,.193f,Plate);Beam(b,c,.135f,.131f,Ivory);
        Line(a+X*.092f+Y*.069f,b+X*.121f+Y*.069f,.024f,Bronze);
        Curve(a+Y*.06f,a+Y*.376f,b+Y*.295f,b+Y*.083f,.023f,Black);
        Curve(b-Z*.086f,b-Z*.327f,c-Z*.256f,c,.016f,Copper);
        foreach(V q in new[]{a,b,c}){
            Disc(q,X,.122f,.184f,Black);
            Disc(q+X*.099f,X,.094f,.044f,Plate);
            Disc(q+X*.13f,X,.067f,.036f,Bronze);
            Stud(q+X*.146f,X,.041f);
            for(int k=0;k<6;k++)Disc(q+X*.127f+rx(k*Tau/6)*Y*.08f,X,.008f,.012f,Tin,6);
        }
        Disc(c-Y*.149f,Y,.044f,.186f,Plate);
        Animate(c,t=>Shift(-Y*(.047f+.044f*Sin(t*4+j))*Value("forge")),()=>{
            Disc(-Y*.139f,Y,.062f,.163f,Bronze);Disc(-Y*.237f,Y,.025f,.131f,Steel);
            for(int k=0;k<5;k++)Disc(-Y*(.105f+.018f*k),Y,.071f,.011f,Iron);
            Disc(-Y*.239f,Y,.034f,.019f,Honey);
        });
        }));
        // A spare sleeve hand on a track under the spindle.
        Animate(new(-1.149f,1.051f,0),t=>Shift(Z*(.081f*Sin(Tau*formed*2)*Value("forge"))),()=>Place(new(1.149f,-1.051f,0),()=>{
        B(-1.149f,1.051f,.016f,.41f,.073f,.712f,Iron);
        Disc(new(-1.134f,1.13f,.222f),Z,.104f,.163f,Black);
        foreach(float z in new[]{.174f,.282f})Disc(new(-1.134f,1.13f,z),Z,.112f,.038f,Steel);
        Round(new(-1.129f,1.119f,.055f),new(.229f,.108f,.202f),.033f,Black,rx(-.053f));
        Patch(16,16,(i,k)=>{
            float u=i*.125f-1,v=k*.125f-1;
            return new V(-1.129f+.115f*u,1.177f-.042f*u*u-.012f*v*v,.067f+.104f*v);
        },Ivory,true);
        foreach(int side in sides){
            var a=new V(-1.133f+side*.149f,1.108f,0);
            Box(a,new(.044f,.104f,.538f),Steel);
            for(int h=-1;h<=1;h++){
                V p=a+Z*.221f*h;
                Box(p+Y*.039f,new(.062f,.058f,.049f),Plate);
                Socket(p+Y*.072f,Y,.014f);
            }
            foreach(int k in sides)Socket(new(-1.13f+.074f*side,1.151f,.066f+k*.067f),Y,.011f);
        }
        B(-1.24f,1.131f,-.033f,.064f,.075f,.156f,Tin,ry(.428f));
        for(int k=0;k<4;k++){
            V p=new(-1.046f-k*.055f,1.117f,-.037f);
            for(int i=0;i<3;i++){
                V q=p+new V((1.3f-k)*.005f,.011f-.012f*i,-.072f+(k==0?.011f:0));
                Disc(p,X,.026f,.046f,Black);Disc(p+Y*.022f,Y,.011f,.014f,Bronze);
                Beam(p,q,.026f,.028f,Black);
                Beam(p.Lerp(q,.169f),q.Lerp(p,.113f),.043f,.037f,i<2?Ivory:Steel,X);
                Disc(p+X*.024f,X,.013f,.007f,Tin);
                Disc(p+X*.029f,X,.006f,.004f,Void,6);
                if(i==2)Ball(q,.019f,Black);
                p=q;
            }
        }
        }));
    }
}
