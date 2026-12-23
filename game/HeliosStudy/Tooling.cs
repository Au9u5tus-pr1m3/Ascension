public partial class Helios {
    // One leg cassette folded against each side of the shell. The same cap is stocked
    // as a spare across the fabrication passage. Horizontal local axes are X and Z.
    void Carapace(V hub,float size,int paint,bool stripe){
        V Skin(float u,float a,float lift){
            float r=1-.225f*u*u-.089f*u;
            return hub+size*new V(u*.281f,.179f*Cos(a)*r-.045f*u*u+lift,.298f*Sin(a)*r);
        }
        Patch(20,32,(i,k)=>Skin(i*.1f-1,(k-16)*.077f,0),paint,true);
        foreach(int s in sides){
            Patch(20,1,(i,k)=>Skin(i*.1f-1,1.232f*s,-k*.028f),Steel,s<0);
            Patch(32,1,(i,k)=>Skin(s,(i-16)*.077f,-k*.028f),Iron,s<0);
            for(int i=-1;i<=1;i++)Socket(Skin(i*.722f,1.047f*s,0),new V(0,.5f,.866f*s),size*.013f);
        }
        if(stripe)Patch(2,22,(i,k)=>Skin(-.345f+i*.092f,(k-11)*.1f,.003f),Yellow,true);
    }
    void ShellStore(float w,int j){
        B(-1.253f,1.261f,0,.332f,1.76f,.831f*w,Black);
        foreach(int k in sides){
            float z=w*.376f*k;
            Line(new(-.98f,.472f,z),new(-.98f,2.162f,z),.042f,Steel,.338f);
            Line(new(-1.032f,.492f,z*.891f),new(-1.032f,2.128f,z*.891f),.024f,Copper,.491f);
        }
        int count=w>1.72f?2:1;
        for(int i=0;i<5;i++){
            V p=new(-1.143f,.521f+.338f*i,0);
            Box(p,new(.483f,.041f,w*.747f),Plate);
            for(int k=0;k<count;k++){
                int slot=i;
                V q=p+Z*((k-.5f*(count-1))*w*.338f);
                void Cap(){
                    B(0,.066f,0,.328f,.087f,.387f,Iron);
                    Carapace(new(.056f,.086f,0),Min(1,w*.992f),slot==3?Tin:Ivory,slot==1&&j%2==1);
                }
                if(i==2)Animate(q,t=>Shift(X*.128f*Value("forge")),Cap);else Place(q,Cap);
            }
        }
    }
    void CrawlerCradle(float w,int j){
        float r=Min(1.136f,w*.625f);
        V pivot=new(-1.138f,1.289f,0);
        B(-1.375f,1.363f,0,.146f,1.36f,1.57f*r,Void);
        B(-1.201f,.953f,0,.702f,.115f,1.471f*r,Plate);
        ServiceCover(new(-.928f,.634f,0),.486f,1.42f*r,Tin,true);
        B(-1.204f,1.958f,0,.615f,.193f,1.429f*r,Plate);
        foreach(int s in sides){
            float z=.688f*r*s;
            B(-1.162f,1.441f,z,.407f,.938f,.094f,Plate);
            Beam(new(-.96f,1.686f,z),new(-.96f,1.939f,z*.708f),.074f,.137f,Steel,X);
            Line(new(-1.051f,.986f,z*.849f),new(-1.051f,1.75f,z*.849f),.019f,Bronze);
            Disc(new(-1.111f,1.813f,.189f*s),Y,.089f,.254f,Iron);
            Disc(new(-1.111f,1.749f,.189f*s),Y,.096f,.049f,Bronze);
            Disc(new(-1.111f,1.68f,.189f*s),Y,.046f,.147f,Tin);
        }
        Light(new(-.642f,1.788f,0),Lamp,2.034f,2.06f);
        Animate(pivot,t=>new T(Basis.FromScale(S(r)),Y*.062f*dispatch+X*.062f*dispatch),()=>{
            Round(V.Zero,new(.483f,.289f,.464f),.111f,Iron);
            Disc(-Y*.19f,Y,.172f,.122f,Plate);
            Carapace(Y*.113f,1.03f,Ivory,true);
            foreach(int s in sides){
                Place(new(-.021f,.057f,.243f*s),rx(-.682f*s),()=>{
                    Round(V.Zero,new(.487f,.047f,.148f),.022f,Ivory);
                    foreach(int k in sides)Socket(new(.188f*k,.024f,0),Y,.017f);
                    B(-.091f,.023f,0,.057f,.007f,.148f,Yellow);
                });
            }
            Animate(X*.228f,t=>Spin(ry(.23f*Sin(t*.549f+j))*rz(-.11f+.198f*dispatch)),()=>{
                foreach(int k in new[]{0,-1,1}){
                    V a=Z*.134f*k+Y*(k==0?.018f:-.022f);
                    float d=k==0?.092f:.048f;
                    Disc(a+X*.048f,X,d,.111f,Black,48);
                    Race(a+X*.102f,X,d*.923f,.031f,.016f,Tin,32);
                    Disc(a+X*.11f,X,d*.713f,.017f,Ink);
                    Disc(a+X*.123f,X,d*.447f,.009f,Visor);
                    Disc(a+X*.131f,X,d*.132f,.004f,k==0?Trace:Black);
                }
            });
            foreach(int s in sides)for(int i=0;i<3;i++){
                V hip=new(-.168f+.059f*i,.077f-.077f*i,s*(.239f+.045f*i));
                int n=i;
                Animate(hip,t=>Spin(rz(.239f*dispatch-.019f*Sin(1.44f*t+n))),()=>{
                    V knee=new(.264f,-.027f,.043f*s),foot=new(.365f,-.214f+.069f*n,.006f*s);
                    Beam(V.Zero,knee,.098f,.075f,Iron,Z);
                    Beam(knee,foot,.076f,.068f,Plate,Z);
                    Beam(Z*.042f*s,knee+Z*.042f*s,.071f,.026f,Ivory,Z);
                    Beam(knee+Z*.037f*s,foot+Z*.037f*s,.061f,.021f,Tin,Z);
                    foreach(V a in new[]{V.Zero,knee,foot}){
                        Disc(a,Z,.051f,.098f,Black);
                        Disc(a+Z*.05f*s,Z,.039f,.023f,Tin);
                        Socket(a+Z*.06f*s,Z*s,.022f);
                    }
                    Beam(foot,foot-X*.057f-Y*.037f,.04f,.056f,Black,Z);
                });
            }
        });
    }
    void PressedScrap(float w,int j){
        B(-1.371f,1.373f,0,.131f,1.856f,.85f*w,Black);
        int count=w>1.42f?3:2;
        for(int h=0;h<3;h++){
            float y=.703f+h*.52f;
            B(-1.121f,y-.252f,0,.584f,.062f,w*.85f,Iron);
            for(int i=0;i<count;i++){
                float d=w*.77f/count;
                V p=new(-1.133f,y,d*(i-(count-1)*.5f));
                int slot=h*count+i;
                void Bale(){
                    B(0,0,0,.463f,.396f,d*.877f,Plate);
                    // Faceted buckled foil, a sheared billet in each cell.
                    V F(int x,int z){
                        float s=Sin(33.1f*x+z*72.763f+slot*19.7f);
                        return new(.249f+.031f*s+.015f*Cos(x*z*6.71f),.431f*(x/11f-.5f)+.011f*s,d*(.915f*(z/10f-.5f)+.02f*s));
                    }
                    for(int x=0;x<11;x++)for(int z=0;z<10;z++)Face(F(x,z),F(x+1,z),F(x+1,z+1),F(x,z+1),(x+z+slot)%4==0?Plate:Tin);
                    foreach(int k in sides)B(.283f,0,d*.328f*k,.014f,.42f,.026f,Iron);
                }
                if(slot==1)Animate(p,t=>Shift(X*(.087f*recovered)),Bale);else Place(p,Bale);
            }
        }
        foreach(int k in sides)Line(new(-.894f,.414f,w*.412f*k),new(-.894f,2.137f,w*.412f*k),.034f,Bronze);
        if(j%2==1)Light(new(-.367f,1.74f,.377f),Lamp,1.869f,2.827f);
    }
}
