public partial class Helios {
    void EquipmentBay(Cut kind,float w,int j,int side){
        // On each side of the path +X points at Noah. Keep all slides inside the sill.
        int index=2*j+(side>0?1:0);
        if(w<.95f){Jack(w,"power",j);return;}
        switch(kind){
            case Cut.Collar:
            case Cut.Crossing:
                if(index%3!=0)MemoryDewar(w,j,side);
                else SpineRelay(w,j);
                break;
            case Cut.Home:
                if(index%3==2)Jack(w,"cabin",j);
                else SoundBaffle(w,j,side);
                break;
            case Cut.Survey:
            case Cut.Defence:
                if(index%3==1)SpineRelay(w,j);
                else Optics(w,j,kind==Cut.Defence);
                break;
            case Cut.Crawler:
                if((j&1)==1)CrawlerCradle(w,j);
                else ShellStore(w,j);
                break;
            case Cut.Sleeve:ShellStore(w,j);break;
            case Cut.Dock:
                if(j%2==1)Jack(w,"dock",j);
                else ShellStore(w,j);
                break;
            case Cut.Engine:
                if(index%3==0)Jack(w,"engine",j);
                else Injector(w,j,side);
                break;
            case Cut.Coil: SpineRelay(w,j);break;
            case Cut.Iris:
                if(j==3&&side<0)Tether();else Jack(w,"port",j);
                break;
            case Cut.Shrine:
                if(j%2==1)MemoryDewar(w,j,side);else SpineRelay(w,j);
                break;
            case Cut.Shield:Jack(w,"reactor",j);break;
            default:SoundBaffle(w,j,side);break;
        }
    }
    void Jack(float w,string id,int j){
        B(-1.303f,1.314f,0,.201f,1.974f,w*.861f,Black);
        int count=w>1.65f?3:w>1?2:1;
        for(int i=0;i<count;i++){
            float z=w*.774f*((i+.5f)/count-.5f);
            int phase=i;
            Place(Z*z,ry((i-(count-1)*.5f)*.161f),()=>{
                V a=new(-1.149f,.533f,0),b=new(-.954f,1.966f,0),n=(b-a).Normalized();
                B(a.X,a.Y,0,.378f,.22f,.317f,Plate);B(b.X,b.Y,0,.493f,.214f,.282f,Iron);
                Disc(b,Z,.118f,.33f,Steel);
                Rod(a,b,.071f,Tin);
                Rod(a,a+n*.592f,.126f,Iron);
                for(int k=0;k<5;k++)Disc(a+n*(.199f+k*.069f),n,.142f,.036f,Plate);
                Disc(a+n*.567f,n,.139f,.074f,Bronze);
                foreach(int s in sides)Socket(b+Z*.163f*s,Z*s,.083f);
                Animate(b,t=>Shift(n*(-.303f*Smooth(Value(id)*1.35f-.16f*phase))),()=>{
                    Disc(-n*.203f,n,.125f,.39f,Plate);
                    Disc(-n*.398f,n,.117f,.049f,Bronze);
                    B(.117f,-.179f,0,.05f,.262f,.124f,Steel,rz(-.123f));
                    B(.146f,-.153f,0,.009f,.059f,.111f,Yellow);
                });
                Loom(a+Z*.144f,a-X*.119f+Y*.233f,b-X*.191f-Y*.51f,b+Z*.115f,Z,.028f,Black);
            });
        }
        ServiceCover(new(-.947f,.637f,0),.418f,.842f*w,Plate,true);
    }
    void Injector(float w,int j,int side){
        int count=w>1.3f?3:2;
        for(int i=0;i<count;i++){
            float z=w*.831f*((i+.5f)/count-.5f);
            float h=.974f+.111f*Sin(i+j);
            V p=new(-1.147f,h,z);
            Disc(p,Y,.17f,1.156f,Black);
            for(int n=0;n<9;n++)Disc(p+Y*(.067f*n-.271f),Y,.183f,.036f,n%4==0?Copper:Plate);
            foreach(int s in sides){
                Disc(p+Y*.391f*s,Y,.19f,.178f,Steel);
                Disc(p+Y*.504f*s,Y,.173f,.046f,Bronze);
                Disc(p+Y*.589f*s,Y,.126f,.134f,Iron,6);
            }
            Disc(p+Y*.924f,Y,.089f,.654f,Tin);
            Loom(new(-1.127f,2.038f,z),new(-1.127f,2.538f,z),new(-.527f,2.47f,z),new(-.527f,2.881f,z),Z,.075f,Bronze);
            int k=i;
            Animate(p+Y*.831f,t=>Shift(Y*(.17f*output*.01f+.041f*Sin(5*driveAngle+k*2+j))),()=>{
                Disc(V.Zero,Y,.133f,.233f,Plate);
                Disc(-Y*.086f,Y,.141f,.025f,Yellow);
                Disc(Y*.089f,Y,.138f,.038f,Iron);
                Socket(.133f*X,X,.041f);
            });
        }
        for(int n=0;n<2;n++)Line(new(-.911f,.491f+n*.092f,-.48f*w),new(-.911f,.491f+n*.092f,.48f*w),.034f,n==0?Bronze:Steel,.447f);
        if((j%2==0)==(side>0))Light(new(-.367f,1.39f,.053f),Lamp,1.79f,2.461f);
    }
    void SpineRelay(float w,int j){
        B(-1.279f,1.261f,0,.308f,1.689f,.871f*w,Black);
        float c=.242f*w;
        for(int k=-1;k<=1;k++){
            V a=new(-1.041f,.761f,k*c);
            Line(a,a+Y*1.707f,.042f,k==0?Copper:Bronze,.457f);
            for(int i=0;i<3;i++){
                V p=a+Y*(i*.357f+.264f);
                Loom(p,p+X*.262f,p-Y*.22f+X*.256f,p-Y*.22f,Z,.021f,i==1?Black:Steel,10);
                foreach(int d in new[]{0,1})Disc(p-Y*(.22f*d),X,.043f,.154f,Bronze,6);
            }
        }
        ServiceCover(new(-.965f,.605f,0),.382f,w*.835f,j%2==0?Tin:Plate,true);
        foreach(int s in sides){
            float z=w*.386f*s;
            B(-1.047f,1.41f,z,.139f,1.467f,.133f,Iron);
            ServiceCover(new(-.961f,1.354f,z),.874f,.131f,Steel);
            Disc(new(-.955f,1.925f,z),X,.031f,.079f,Bronze,6);
        }
        Animate(new(-.955f,1.994f,0),t=>Shift(X*.086f*Value("coil")),()=>{
            B(0,0,0,.167f,.273f,.706f*w,Plate);
            for(int i=-3;i<=3;i++)B(.087f,0,i*.079f*w,.048f,.183f,.032f,Iron);
        });
    }
    void SoundBaffle(float w,int j,int side){
        B(-1.256f,1.265f,0,.346f,1.803f,.858f*w,Black);
        for(int i=0;i<6;i++){
            float z=(i-2.5f)*w*.134f;
            float bow=.091f+.077f*Cos(i*.75f+j);
            Drawn(t=>new(-1.083f-bow*.29f+(bow+.098f)*Sin(t*pi),.42f+t*1.736f,z),Z,.06f*w,.089f,i%3==0?Iron:Plate,16,12,.48f);
            Disc(new(-.976f,.548f,z),X,.021f,.056f,Steel,6);
        }
        foreach(int s in sides)B(-.963f,1.31f+.773f*s,0,.166f,.097f,.874f*w,Iron);
        Animate(new(-.847f,1.102f,.302f*w*side),t=>Shift(Y*(.317f*Value("cabin"))),()=>{
            ServiceCover(V.Zero,.429f,.139f,Tin);
            B(.044f,0,0,.016f,.055f,.1f,Bronze);
        });
    }
    void Optics(float w,int j,bool weapon){
        string id=weapon?"defence":"survey";
        V p=new(-1.118f,1.409f,0);
        B(-1.31f,1.36f,0,.2f,1.92f,w*.811f,Black);
        ServiceCover(new(-1.016f,.691f,0),.47f,w*.79f,Plate,true);
        foreach(int s in sides){
            var q=p+Z*.334f*s;
            Disc(q,Z,.122f,.18f,Tin);Socket(q+Z*.095f*s,Z*s,.077f);
            Beam(q,q-Y*.54f-X*.142f,.137f,.16f,Plate,Z);
            Loom(q,q-X*.221f+Y*.14f,q+Y*.113f+Z*.134f*s,q+Y*.839f,X,.028f,Bronze);
        }
        Animate(p,t=>Spin(rz(.424f*Value(id)*Sin(.773f*t+j))),()=>{
            Disc(V.Zero,Z,.124f,.658f,Iron);
            Disc(V.Zero,X,.267f,.423f,Plate);
            Race(.186f*X,X,.251f,.128f,.069f,Steel,40);
            Disc(.231f*X,X,.225f,.063f,Black);
            if(weapon){
                for(int k=-1;k<=1;k++){
                    V a=X*.286f+Z*(.117f*k);
                    Disc(a,X,.057f,.107f,Bronze);
                    Disc(a+X*.048f,X,.04f,.024f,Void);
                }
                foreach(int k in sides)B(.266f,.128f*k,0,.059f,.033f,.246f,Yellow);
            }else{
                Disc(.253f*X,X,.194f,.059f,Ink);
                Race(.279f*X,X,.189f,.044f,.027f,Bronze,36);
                Disc(X*.284f,X,.137f,.009f,Visor);
                Ring(X*.285f,X,.069f,.004f,Steel,24);
            }
        });
        for(int n=0;n<4;n++)B(-1.038f,1.928f+n*.063f,0,.28f,.032f,.745f*w,Iron);
    }
    void MemoryDewar(float w,int j,int side){
        // Non-biological cold spares. Lift the hood, then the tray can slide clear.
        float r=Min(.502f,.365f*w);
        V p=new(-1.273f,1.434f,0);
        foreach(int s in sides){
            var a=p+Z*s*(r+.059f)-Y*.821f;
            Line(a,a+Y*1.571f,.034f,Bronze,.464f);
            Loom(a+Y*1.571f,a+Y*1.811f,p+Y*.91f,p+Y*1.232f,X,.032f,Bronze);
        }
        Disc(p,Y,r*.944f,1.739f,Black);
        foreach(int s in sides){
            V q=p+s*Y*.572f;
            Disc(q,Y,r,.582f,Ivory);
            Race(q,Y,r,.019f,.011f,Iron,48);
            foreach(int k in sides)Race(q+Y*.277f*k,Y,r,.034f,.03f,Tin,48);
            Box(q+X*r,new(.014f,.042f,.152f),Yellow);
            Socket(q+X*r-Y*.096f,X,.024f);
        }
        B(-1.165f,1.425f,0,.619f,.554f,r*1.408f,Void);
        bool master=j==2&&side<0;
        V origin=frame*p;
        float Stroke(float t){
            float distance=feet.DistanceTo(origin-Y*1.434f);
            float space=Smooth((distance-.84f)/.48f);
            float cycle=Smooth((Cos(.491f*t+j*1.94f+side)-.57f)*3.24f)*Smooth((4.33f-distance)*.56f);
            return space*Max(master?Value("archive"):0,cycle);
        }
        Animate(p+X*(r-.106f)-Y*.135f,t=>Shift(X*.253f*Stroke(t)),()=>{
            B(0,0,0,.268f,.049f,r*1.291f,Steel);
            B(.136f,.043f,0,.028f,.112f,r*1.336f,Plate);
            foreach(int s in sides){
                B(0,.052f,s*r*.654f,.284f,.131f,.021f,Iron);
                Socket(new(.153f,.049f,s*r*.552f),X,.018f);
            }
            for(int i=-2;i<=2;i++){
                var a=Y*.069f+Z*(i*r*.245f);
                Disc(a,X,.039f,.211f,Visor);
                for(int k=-2;k<=2;k++)Disc(a+X*(.033f*k),X,.026f,.017f,k==0?Copper:Steel);
                foreach(int s in sides)Disc(a+X*(s*.106f),X,.036f,.024f,Bronze,6);
            }
        });
        Animate(p+X*r+Y*.087f,t=>Shift(Y*.219f*Stroke(t)),()=>ServiceCover(V.Zero,.241f,r*1.122f,Ivory,true));
        if(j%2==1&&side<0)Light(new(-.461f,1.875f,0),Lamp,1.382f,2.52f);
    }
}
