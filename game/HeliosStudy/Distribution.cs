public partial class Helios {
    void FibreArch(float w,int j){
        // Sealed optical bus. Three combs keep each uninterrupted bundle above the walking envelope.
        int mirror=j%2==0?1:-1;
        Place(V.Zero,mirror>0?Basis.Identity:ry(pi),()=>{
            V root=new(-1.146f,.787f,0);
            Disc(root,Y,.459f,.758f,Iron);
            for(int i=0;i<5;i++)Disc(root+Y*(.069f*i+.148f),Y,.492f-.024f*i,.058f,i==2?Tin:Plate);
            foreach(int side in sides){
                Line(new(-1.119f,.471f,.39f*w*side),new(-1.119f,2.376f,.39f*w*side),.042f,Tin);
                B(1.006f,1.304f,.379f*w*side,.193f,1.81f,.078f,Plate);
            }
            B(1.231f,1.338f,0,.396f,1.859f,.768f*w,Black);
            for(int h=0;h<6;h++){
                float y=.604f+h*.276f;
                B(1.017f,y,0,.11f,.235f,.707f*w,Iron);
                for(int s=0;s<5;s++)B(.952f,y+(s-2)*.041f,0,.048f,.023f,.602f*w,Steel);
                foreach(int s in sides)Socket(new(.952f,y,s*.324f*w),-X,.024f);
            }
            for(int row=0;row<4;row++){
                float height=1.047f+.283f*row;
                for(int i=-10;i<=10;i++){
                    float z=i*.028f;
                    V a=new(-.939f-row*.068f,1.204f,z);
                    V d=new(.937f,height+.014f*(i%2),z*w*.962f);
                    Disc(a,Y,.0138f,.108f,Bronze);
                    Disc(d,X,.016f,.119f,Tin);
                    float peak=2.281f+.114f*row+.022f*Sin(i*.821f+row);
                    V b=new(-.172f+.054f*row,peak,z+.14f*Sin(row*1.511f));
                    int mat=(i+row)%6==0?Tin:(i%3==0?Plate:Iron);
                    float tint=.924f+.131f*Sin(row+i*17);
                    if(row<2&&i is -10 or -7 or 2 or 8 or 10){
                        // Parameterise the continuous strand from the ferrule to the patch bay.
                        float phase=2.04f*j+.136f*row+.028f*i;
                        int first=cv.Count;
                        Drawn(t=>t<=.5f?a.BezierInterpolate(a+Y*.812f,b-X*.674f,b,t*2):
                            b.BezierInterpolate(b+X*.885f,d-X*.321f,d,t*2-1),Z,.0146f,.0146f,Tin,40,8);
                        for(int k=first;k<cv.Count;k++)cu[k]=new P(51,phase+(k-first)/9*(1f/40));
                        Disc(a+.062f*Y,Y,.019f,.026f,Steel);
                        Disc(d-.071f*X,X,.018f,.031f,Bronze);
                    }else{
                        Loom(a,a+Y*.812f,b-X*.674f,b,Z,.0143f,mat,16,8,tint);
                        Loom(b,b+X*.885f,d-X*.321f,d,Z,.0143f,mat,20,8,tint);
                    }
                }
                V p=new(-.172f+.054f*row,2.281f+.114f*row,.14f*Sin(row*1.511f));
                foreach(int s in sides){
                    Box(p+Y*.041f*s,new(.064f,.016f,.652f),Tin);
                    Box(p+Z*.319f*s,new(.066f,.094f,.031f),Steel);
                    Socket(p+Z*.337f*s,s*Z,.018f);
                }
            }
            Animate(new(.872f,1.042f,.312f*w),t=>Shift(Y*(.864f*packet)),()=>{
                B(0,0,0,.087f,.184f,.124f,Steel);
                Disc(-.044f*X,X,.039f,.036f,Bronze);
                Disc(-.069f*X,X,.023f,.021f,Trace);
            });
            Light(new(-.264f,1.573f,-.293f),Lamp,1.757f,2.614f);
            bulbs[^1].l.LightSpecular=.467f;
        });
    }
    void Magnet(float w,int j){
        float half=w*.245f;
        V Winding(float t)=>new(-1.171f+.31f*Sin(pi*t),.55f+2.071f*t,.133f*(t-.5f));
        Drawn(Winding,Z,half,.152f,Bronze,32,16,.28f);
        int turns=(int)(half*94);
        for(int k=-turns;k<=turns;k++){
            float offset=(float)k/turns;
            Drawn(t=>Winding(t)+Z*offset*half+X*(.154f-.024f*Pow(offset,8)),Z, .00442f,.015f,k%7==0?Plate:Bronze,20,6,.75f,0,.817f+.17f*Cos(k*3.673f));
        }
        for(int i=0;i<4;i++){
            float t=.092f+.254f*i;
            V p=Winding(t);
            Basis rot=rz(-Atan(.47f*Cos(pi*t)));
            Round(p+X*.021f,new(.41f,.174f,half*2+.147f),.037f,Iron,rot,2);
            foreach(int s in sides){
                V q=p+Z*(half+.083f)*s;
                Box(q,new(.448f,.244f,.134f),Plate,rot);
                Socket(q+rot*X*.222f,rot*X,.041f);
                Line(q-X*.18f,q-X*(.18f+.309f*Sin(t*pi)),.048f,Steel);
            }
        }
        foreach(int s in sides){
            V a=new(-1.027f,.51f,s*(half+.117f));
            Beam(a,a+Y*1.76f-X*.267f,.147f,.16f,Plate,Z);
            Disc(a,Y,.107f,.287f,Tin);
            Socket(a+X*.107f,X,.041f);
        }
        ServiceCover(new(-.86f,.6f,0),.319f,w*.546f,Plate,true);
        Animate(new(-.785f,.551f,-w*.176f),t=>Shift(Z*w*.287f*Value("coil")),()=>{
            B(0,0,0,.044f,.169f,.093f,Steel);
            B(.024f,0,0,.01f,.058f,.042f,Bronze);
        });
        if(j%2==1)Light(new(-.251f,1.782f,.114f),Lamp,2.747f,2.828f);
    }
    void Busbar(float w,int j,int side){
        B(-1.311f,1.407f,0,.165f,1.772f,w*.882f,Void);
        B(-1.166f,.611f,0,.453f,.464f,w*.863f,Plate);
        ServiceCover(new(-.922f,.607f,0),.387f,w*.749f,Tin,true);
        B(-1.153f,.842f,0,.507f,.069f,w*.889f,Steel);
        for(int i=0;i<3;i++){
            float z=w*(.321f-i*.145f);
            float h=1.94f-i*.202f;
            V a=new(-1.121f,1.181f,z),b=new(-1.121f,h,z);
            V c=new(-1.121f,h,-.363f*w),d=new(-1.121f,2.366f,-.363f*w);
            Insulator(a-Y*.153f,.083f);
            Disc(c,Y,.077f,.176f,Tin);
            float r=.126f;
            B(a.X,(h-r+a.Y)/2,z,.134f,h-r-a.Y,.093f,Copper);
            Drawn(t=>b-Y*r-Z*r+(Y*Sin(t*pi/2)+Z*Cos(t*pi/2))*r,X,.067f,.0465f,Copper,12,16,.246f);
            B(b.X,h,(c.Z+z-r)/2,.134f,.093f,z-r-c.Z,Copper);
            Disc(b-Z*.144f+X*.072f,X,.022f,.024f,Bronze,6);
            if(i==0)Rod(c,d,.074f,Bronze);
        }
        for(int k=0;k<2;k++){
            float z=w*(-.311f+k*.158f);
            V p=new(-.949f,.97f,z);
            B(-1.121f,1.173f,z,.206f,.485f,.118f,Iron);
            B(-.956f,.917f,z,.16f,.136f,.18f,Black);
            Disc(p,Z,.081f,.21f,Bronze);
            Disc(p+Y*.359f,Z,.066f,.199f,Tin);
            int phase=k;
            Animate(p,t=>Spin(rz(.208f-.799f*Smooth(1.311f*Value("power")-.291f*phase))),()=>{
                foreach(int s in sides){
                    V root=s*Z*.094f;
                    Beam(root,root+Y*.269f,.078f,.041f,Copper,Z);
                    Beam(root+Y*.137f,root+Y*.362f-X*.051f,.096f,.05f,Plate,Z);
                    Socket(root+Z*.027f*s,Z*s,.041f);
                }
                Disc(Y*.331f-X*.038f,Z,.053f,.237f,Steel);
            });
        }
        if((j%2==0)==(side<0)||j==1){
            Light(new(-.392f,1.727f,-.172f),Lamp,1.963f,2.57f);
            bulbs[^1].l.LightSpecular=.39f;
        }
    }
    void Lagging(float len,int j){
        for(int i=0;i<4;i++){
            float height=.592f+i*.492f;
            V p=new(-1.147f,height,0);
            V Route(float t)=>p+Z*len*(t-.5f);
            Drawn(Route,X,.231f,.231f,i==1||i==3?Tin:Plate,40,36,1,.0038f,.837f);
            foreach(int s in sides){
                V q=p+Z*(len*.374f*s);
                Disc(q,Z,.244f,.086f,Plate);
                Disc(q,Z,.246f,.055f,Steel);
                B(-.907f,height,q.Z,.057f,.133f,.109f,Iron);
                Socket(q+X*.267f,X,.026f);
            }
        }
        if(j%2==1){
            V a=new(-1.154f,1.088f,len*.211f),b=new(-.903f,2.176f,-len*.215f);
            Drawn(t=>a.BezierInterpolate(a+X*.443f,b-Y*.569f,b,t),Z,.131f,.14f,Steel,42,32,1,.0029f,.894f);
            Disc(a+X*.211f,X,.17f,.093f,Iron);
            Disc(b,Y,.153f,.121f,Plate);
            Loom(b,b+Y*.326f,new(-.528f,2.427f,b.Z),new(-.528f,2.889f,b.Z),Z,.128f,Tin);
            Light(new(-.243f,1.641f,.224f),Lamp,1.316f,2.574f);
        }
    }
    void Radiator(float w,int j){
        B(-1.287f,1.471f,0,.31f,1.394f,w*.851f,Void);
        int n=(int)(w*26);
        for(int i=0;i<n;i++){
            V p=new(-1.052f,1.481f,w*.78f*((i+.5f)/n-.5f));
            Patch(1,25,(x,y)=>p+new V(.198f*(x-.5f)+.01f*Sin(y*1.687f),1.293f*(y/25f-.5f),.008f*Cos(y*2.41f)),i%5==0?Tin:Plate);
        }
        for(int i=0;i<4;i++){
            V a=new(-.932f,1.048f+.098f*i,-w*.426f),d=a+Y*.168f+Z*w*.852f;
            V b=a+Z*w*.321f,c=d-Z*w*.334f;
            Drawn(t=>b.BezierInterpolate(b+Z*.171f,c-Z*.171f,c,t),X,.046f,.032f,Steel,16,12,.372f);
            Beam(a,b,.064f,.092f,Steel,X);Beam(c,d,.064f,.092f,Steel,X);
            Disc(d-Z*.103f,Z,.053f,.087f,Bronze,6);
        }
        for(int i=0;i<3;i++)Animate(new(-.973f,1.723f+i*.153f,0),t=>Spin(rz(-.143f-Value("heat")*.94f-.229f*coolant/75)),()=>{
            B(0,0,0,.151f,.026f,w*.796f,Plate);
            B(.075f,0,0,.014f,.029f,w*.792f,Tin);
        });
        foreach(int s in sides)B(-.95f,1.567f,w*.418f*s,.198f,1.171f,.089f,Iron);
        B(-1.113f,.689f,0,.482f,.57f,.864f*w,Plate);
        ServiceCover(new(-.868f,.683f,0),.464f,.813f*w,Plate,j%2==0);
    }
}
