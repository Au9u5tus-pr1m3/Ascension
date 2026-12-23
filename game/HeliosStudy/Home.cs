public partial class Helios {
    const int Timber=31, Leather=32, Linen=33, Brick=34, Suede=35, Cloth=36, Mocha=37;
    // Local +X is forward along the ship, -Z out through the port windows.
    static readonly V LibraryOrigin=new(-22,Low,45.5f);
    static V InLibrary(float x,float y,float z)=>LibraryOrigin+new V(z,y,-x);
    static readonly V Recliner=new(-.961f,0,-1.567f);
    const float ReclineYaw=-.792f;
    void Home(){
        Section("Noah   /   Listening alcove",new(-22,Low,46.5f));
        Place(LibraryOrigin,ry(pi/2),()=>{
            HullLiner();
            Lightwell();
            MemoryAlcove();
            Bunk();
            Place(Recliner,ry(ReclineYaw),ListeningChair);
            CommitCabin();
            Entry();
            CommitCabin();
        });
    }
    void HullLiner(){
        B(-.91f,-.16f,-.082f,9.72f,.273f,7.61f,Black);
        for(int i=-5;i<=3;i++)for(int j=-3;j<=3;j++)
            Round(new(i-.26f,-.036f,1.015f*j-.098f),new(.99f,.071f,1.006f),.009f,Deck,steps:1,tint:1+.037f*((i+j)%3));
        // Lower liner returns to the room in a series of folded structural knees.
        B(-.94f,3.427f,-.18f,9.57f,.266f,7.39f,Black);
        B(-5.606f,1.588f,-.056f,.28f,3.55f,7.416f,Black);
        // A continuous, straight opening through all layers, centred on the corridor.
        // Separate inner and outer skins leave a 266 mm slot for each door leaf.
        foreach(int s in sides){
            float x=-1+s*2.761f;
            B(x,1.63f,3.529f,3.41f,3.576f,.092f,Iron);
            B(x,1.63f,3.162f,3.41f,3.576f,.077f,Black);
        }
        B(-1,2.98f,3.404f,4.86f,1.083f,.267f,Iron);
        B(-3.97f,1.634f,-3.598f,3.129f,3.718f,.25f,Iron);
        B(3.82f,1.541f,-.136f,.242f,3.481f,7.209f,Black);
        B(3.09f,1.532f,-3.566f,1.633f,3.692f,.245f,Iron);
        // Five separate structural bays in the vault, with fabric acoustic panels.
        for(int j=-1;j<=4;j++){
            float x=-4.956f+1.652f*j;
            if(j<0)continue;
            B(x,3.278f,.11f,1.651f,.146f,6.773f,Iron);
            for(int i=0;i<11;i++){
                float z=-1.489f+i*.382f;
                Round(new(x,3.185f,z),new(1.615f,.082f,.368f),.013f,Walnut,steps:2,tint:.81f+.07f*(i%3));
            }
            foreach(int s in sides){
                float z=s<0?-2.443f:2.831f;
                Place(new(x,2.914f,z),rx(-s*.663f),()=>{
                    Round(V.Zero,new(1.661f,.308f,1.393f),.061f,Iron);
                    Round(-.149f*Y,new(1.408f,.067f,1.131f),.032f,Black);
                    Round(-.182f*Y,new(1.348f,.042f,1.034f),.017f,Flax,tint:.713f);
                    Round(new(0,-.206f,-s*.506f),new(1.198f,.041f,.073f),.019f,Black);
                    B(0,-.231f,-s*.501f,1.102f,.017f,.018f,Honey);
                });
            }
        }
        for(int i=-3;i<=1;i++){
            float x=1.652f*(i+.5f);
            V[] p={new(x,2.466f,-2.933f),new(x,2.725f,-2.604f),new(x,3.018f,-1.98f),new(x,3.098f,-1.525f),
                new(x,3.098f,1.946f),new(x,2.994f,2.402f),new(x,2.481f,3.061f),new(x,2.105f,3.247f),new(x,.015f,3.247f)};
            for(int j=1;j<p.Length;j++){
                if(j>=7&&Abs(x+1)<2.65f)continue;
                V start=p[j-1],end=p[j],d=end-start;
                float angle=Atan2(-d.Y,d.Z);
                Round((start+end)*.5f,new(.196f,.243f,d.Length()+.067f),.018f,Iron,rx(angle));
                Round((start+end)*.5f+rx(angle)*Y*.061f,new(.247f,.158f,d.Length()+.067f),.014f,Black,rx(angle));
                if(j==2||j==6) {
                    Round((start+end)*.5f-rx(angle)*Y*.122f,new(.124f,.023f,d.Length()*.64f),.01f,Deck,rx(angle));
                    Stud((start+end)*.5f-rx(angle)*Y*.136f,-rx(angle).Y,.019f);
                }
                if(j==4||j==6||j==2){
                    foreach(int s in sides){
                        V pin=start.Lerp(end,s<0?.21f:.79f)-rx(angle)*Y*.123f;
                        Stud(pin,-rx(angle).Y,.023f);
                    }
                }
            }
        }
        // Quarters wall facing the bunk, plus a recessed service shelf.
        foreach(float x in new[]{-3.021f,1.117f}){
            Round(new(x,1.432f,3.215f),new(1.563f,2.8f,.128f),.045f,Iron);
            Place(new(x,1.528f,3.123f),ry(pi),()=>{
                Rim(V.Zero,1.44f,2.034f,.175f,.051f,.091f,Black,2);
                Round(-.064f*Z,new(1.352f,1.934f,.063f),.031f,Flax,tint:.695f);
                B(0,.951f,.016f,.883f,.017f,.013f,Honey);
            });
        }
        // Recessed runner with bound edges.
        Round(new(-.576f,.008f,1.034f),new(3.078f,.027f,3.169f),.012f,Cocoa);
        Round(new(-.576f,.021f,1.034f),new(3.047f,.023f,3.136f),.011f,Rug);
        foreach(int s in sides){
            Rod(new(-2.099f,.027f,1.034f+s*1.562f),new(.946f,.027f,1.034f+s*1.562f),.009f,Cloth);
            Rod(new(-.576f+s*1.52f,.027f,-.529f),new(-.576f+s*1.52f,.027f,2.596f),.009f,Cloth);
        }
        Light(new(-1.733f,1.942f,.472f),Lamp,3.947f,3.832f);
        Light(new(.947f,2.601f,-.922f),Lamp,2.53f,4.61f);
        for(int i=-1;i<=1;i++){
            Light(new(i*1.65f,2.777f,-1.824f),Lamp,2.478f,2.316f);
            bulbs[^1].l.LightSpecular=.027f;
        }
        Light(new(.141f,1.76f,.014f),Lamp,3.292f,3.458f,true);
        bulbs[^1].l.LightSize=.18f;
        Light(new(-.25f,2.634f,1.53f),Lamp,3.741f,5.93f);
        Light(new(-1.533f,2.34f,-1.986f),Lamp,1.32f,3.13f);
    }
    void Lightwell(){
        B(0,.14f,-3.374f,5.145f,.427f,.671f,Black);
        B(0,2.994f,-3.273f,5.142f,.846f,.714f,Black);
        // One slanted pressure surface. The return runs from the actual coaming to
        // the sliding blind and to the edge of the port cutout in the outer spar.
        var lean=new Basis(X,new V(.287f,1,0),Z)*rx(.308f);
        const float spacing=1.538f;
        V Inner(int u,int v)=>new V(0,1.487f,-3.217f)+lean*new V(u*1.5f*spacing,v*1.171f,-.054f);
        V Outer(int u,int v)=>new(2.463f*u,1.482f+1.149f*v,-3.775f);
        B(0,-.914f,-3.748f,5.12f,2.51f,.117f,Iron);
        B(0,3.393f,-3.748f,5.12f,1.555f,.117f,Plate);
        foreach(int n in sides){
            Face(Outer(-1,n),Outer(1,n),Inner(1,n),Inner(-1,n),Iron);
            Face(Outer(n,-1),Outer(n,1),Inner(n,1),Inner(n,-1),Plate);
            Beam(Outer(-1,n),Outer(1,n),.165f,.136f,Black,Z);
            Beam(Outer(n,-1),Outer(n,1),.174f,.136f,Iron,Z);
            Beam(Outer(-1,n)-Z*.072f,Outer(1,n)-Z*.072f,.044f,.031f,Steel,Z);
        }
        for(int i=-1;i<=1;i++){
            B(i*spacing,.091f,-3.802f,1.49f,.213f,.097f,Black);
            B(i*spacing,.094f,-3.856f,.35f,.047f,.019f,Honey);
        }
        // Each coaming has a machined lip, a recessed gasket and a sloping inner liner.
        for(int i=-1;i<=1;i++){
            float x=1.652f*i;
            // Offset the upper frame along the hull and inboard. The port and
            // starboard end cuts taper back into the rectangular outer skin.
            Place(new(i*spacing,1.487f,-3.217f),lean,()=>{
                Face(new(-spacing/2,-1.182f,-.054f),new(spacing/2,-1.182f,-.054f),
                    new(spacing/2,1.182f,-.054f),new(-spacing/2,1.182f,-.054f),Visor);
                Rim(new(0,0,-.084f),1.542f,2.411f,.241f,.087f,.115f,Steel,6);
                Rim(new(0,0,-.138f),1.419f,2.31f,.196f,.037f,.042f,Black,6);
                Rim(new(0,0,.092f),1.547f,2.451f,.265f,.107f,.261f,Plate,5);
                Rim(new(0,0,.113f),1.526f,2.418f,.231f,.056f,.096f,Iron,6);
                Rim(new(0,0,.041f),1.376f,2.245f,.187f,.047f,.239f,Black,6);
                Rim(new(0,0,.063f),1.353f,2.211f,.169f,.018f,.038f,Tin,6);
                foreach(int s in sides)foreach(int w in sides)
                    Stud(new(s*.651f,w*1.104f,.118f),Z,.015f);
            });
            Round(new(x,.236f,-3.088f),new(1.628f,.459f,.536f),.041f,Iron);
            Round(new(x,.211f,-2.817f),new(1.587f,.341f,.026f),.012f,Deck);
            Round(new(x,.454f,-3.163f),new(1.644f,.074f,.821f),.033f,Plate);
            Round(new(x,.484f,-3.084f),new(1.601f,.019f,.508f),.009f,Deck);
            Rim(new(x+.358f,.2f,-2.784f),.452f,.151f,.047f,.024f,.032f,Black,3);
            for(int l=-2;l<=2;l++)B(x+.358f,.199f+.02f*l,-2.783f,.385f,.011f,.023f,Black);
            Round(new(x,2.579f,-3.099f),new(1.67f,.237f,.828f),.059f,Iron);
            Round(new(x,2.602f,-2.687f),new(1.486f,.133f,.04f),.016f,Black);
            foreach(int s in sides)Stud(new(x+s*.65f,2.578f,-2.653f),Z,.018f);
        }
        foreach(int s in sides){
            B(s*2.658f,1.467f,-3.304f,.446f,2.908f,.576f,Iron);
            Place(new(s*2.291f,1.483f,-3.209f),rx(.308f),()=>{
                P[] liner={new(-.339f,-1.21f),new(.34f,1.21f),new(1.148f*s,1.21f),new(1.148f*s,-1.21f)};
                PlateCut(liner,.291f,Iron);
            });
            Round(new(s*2.294f,1.461f,-3.081f),new(.121f,2.49f,.267f),.042f,Plate,rx(.308f)*rz(-.277f));
            Round(new(s*2.305f,.81f,-3.052f),new(.245f,.868f,.456f),.034f,Iron,rx(.216f));
        }
        for(int j=-2;j<=2;j++){
            V p=new(j*.826f,1.401f,-2.65f);
            Light(p,White,.956f,3.012f);
            var blue=bulbs[^1].l;blue.LightColor=new Color("a6c9ff");blue.LightSpecular=.03f;blue.LightSize=.275f;
        }
        foreach(int s in sides){
            Light(new(s*1.544f,2.134f,-2.293f),White,2.475f,2.933f);
            bulbs[^1].l.LightColor=new Color("b7d8ff");
            bulbs[^1].l.LightSpecular=.019f;
        }
        CommitCabin();
        // The blind folds into a shallow cassette, fully within the hull.
        for(int j=0;j<30;j++){
            int k=j;
            Animate(new(0,2.687f,-3.697f),t=>{
                float q=Value("cabin");
                float a=(1-q)*1.442f;
                return new T(rx(k%2==0?a:-a),-Y*((k+.5f)*.079f*Cos(a)));
            },()=>{
                B(0,0,0,4.946f,.081f,.009f,Iron);
                B(0,.029f,.005f,4.921f,.008f,.005f,k==29?Bronze:Plate);
            });
        }
    }
    void MemoryAlcove(){
        // The removable storage sits in a continuous lined recess, with no free-standing furniture.
        B(-3.672f,1.493f,0,.306f,3.733f,6.94f,Iron);
        for(int j=0;j<=4;j++){
            float z=-2.497f+j*1.275f,x=j is 0 or 4?-3.192f:-3.424f;
            Place(new(x,1.466f,z),ry(pi/2+(2-j)*.208f),()=>{
                Round(V.Zero,new(1.477f,3.25f,.253f),.108f,Iron);
                Rim(new(0,.095f,.151f),1.292f,2.704f,.244f,.069f,.133f,Deck,3);
                Round(new(0,.079f,.121f),new(1.197f,2.563f,.053f),.026f,Flax,tint:.64f);
                for(int n=-2;n<=2;n++){
                    Round(new(.211f*n,.117f,.154f),new(.206f,2.447f,.039f),.019f,Nubuck,tint:.72f);
                }
                Round(new(0,1.336f,.261f),new(1.274f,.22f,.447f),.078f,Deck,steps:4);
                B(0,1.224f,.392f,.924f,.018f,.047f,Honey);
                Round(new(0,-1.341f,.189f),new(1.303f,.319f,.427f),.093f,Iron);
                B(0,-1.193f,.37f,.845f,.017f,.035f,Honey);
                Light(new(0,1.089f,.536f),Lamp,1.043f,2.056f);
            });
        }
        Place(new(-2.945f,0,.637f),ry(pi/2),()=>{
            Round(new(0,.424f,-.187f),new(1.703f,.801f,.462f),.159f,Iron,steps:5);
            Round(new(0,.741f,.04f),new(1.984f,.182f,.909f),.087f,Walnut,steps:6);
            Round(new(0,.837f,.04f),new(1.946f,.054f,.901f),.021f,Deck);
            Round(new(0,.709f,.482f),new(1.711f,.034f,.042f),.016f,Brass);
            B(0,.628f,.232f,1.482f,.015f,.058f,Honey);
            CommitCabin();
            Animate(new(0,.873f,.04f),t=>Shift(Z*(.103f*comfort)),()=>{
                Astra("05_Memory_Tray",V.Zero,0,.817f);
                for(int i=0;i<4;i++){
                    int k=i;
                    Animate(new(-.205f+i*.136f,.11f,.084f),t=>Shift(Y*(track==k?.052f*comfort:0)),()=>{
                        B(0,0,0,.088f,.035f,.125f,Black);
                        B(0,.019f,0,.048f,.005f,.04f,Honey);
                    });
                }
            });
            Animate(new(-.779f,.868f,0),t=>Spin(ry(.38f*comfort)),()=>Astra("10_Deck_Light",V.Zero,0,.777f));
            Light(new(-.628f,1.434f,.169f),Lamp,1.64f,2.003f);
            Light(new(0,.507f,.246f),Honey,.688f,1.385f);
            Place(new(0,1.625f,-.167f),()=>{
                Rim(V.Zero,1.268f,.557f,.089f,.042f,.131f,Brass);
                Round(-Z*.027f,new(1.207f,.515f,.028f),.013f,Black);
                B(0,-.036f,.019f,1.011f,.218f,.016f,24);
                Mark("M I R A      /      0 4",new(0,.157f,.02f),.05f);
            });
        });
    }
    void ListeningChair(){
        Disc(.046f*Y,Y,.555f,.092f,Iron,48);
        Disc(.104f*Y,Y,.468f,.059f,Black,48);
        Disc(.143f*Y,Y,.412f,.032f,Plate,48);
        Disc(.206f*Y,Y,.311f,.134f,Black,48);
        Ring(.179f*Y,Y,.309f,.018f,Bronze,64);
        for(int i=0;i<16;i++)Stud(ry(i*Tau/16)*Z*.512f+Y*.092f,Y,.016f);
        // Reclining saddle in a curved metal sling with a raised central spine.
        Round(new(0,.326f,.016f),new(.917f,.168f,.852f),.083f,Iron,rx(.119f),6);
        Cushion(new(0,.458f,-.073f),new(.866f,.247f,.862f),.46f,SewnLeather,rx(.096f));
        Place(new(0,.467f,.234f),rx(.389f),()=>{
            Round(new(0,.421f,.094f),new(.772f,.898f,.151f),.074f,Cocoa,steps:6);
            Cushion(new(0,.239f,-.02f),new(.811f,.286f,.476f),.45f,SewnLeather,rx(pi/2),.005f);
            Cushion(new(0,.659f,-.022f),new(.827f,.274f,.399f),.465f,SewnLeather,rx(pi/2),.003f);
            Cushion(new(0,.47f,.159f),new(.752f,.119f,.841f),.396f,SewnLeather,rx(pi/2),.002f);
            Round(new(0,.564f,.223f),new(.104f,1.025f,.076f),.027f,Brass,steps:4);
            Round(new(0,.457f,.261f),new(.069f,.779f,.019f),.008f,Cocoa);
            for(int j=0;j<4;j++)Stud(new(0,.115f+j*.235f,.275f),Z,.018f);
            foreach(int s in sides){
                Cushion(new(.341f*s,.459f,-.043f),new(.182f,.279f,.847f),.638f,SewnLeather,rz(-s*.032f)*rx(pi/2),.002f);
                foreach(int t in sides){
                    V p=new(.338f*s,.482f+t*.351f,.154f);
                    Round(p,new(.119f,.151f,.077f),.023f,Brass);
                    Stud(p+.039f*Z,Z,.017f);
                }
            }
            Disc(new(0,.998f,.091f),X,.072f,.218f,Bronze,48);
            Cushion(new(0,1.009f,-.023f),new(.721f,.302f,.31f),.589f,SewnLeather,Basis.Identity,.001f,false);
            foreach(int s in sides){
                Disc(new(s*.312f,1.009f,-.023f),X,.134f,.043f,Iron,48);
                Disc(new(s*.339f,1.009f,-.023f),X,.119f,.029f,Suede,48);
                Ring(new(s*.354f,1.009f,-.023f),X,.111f,.006f,Bronze,44);
            }
        });
        foreach(int s in sides){
            float x=.447f*s;
            V p=new(x,.491f,.213f),q=new(x,.732f,-.326f);
            Cushion(new(x,.505f,-.029f),new(.132f,.659f,.423f),.56f,Cocoa,rx(1.36f),.0015f);
            V C(float t)=>p.BezierInterpolate(new(x,.518f,-.214f),new(x,.421f,-.375f),q,t);
            V D(float t)=>p.BezierInterpolate(new(x,.171f,.28f),new(x,.139f,-.282f),q,t);
            foreach(Func<float,V> f in new Func<float,V>[] {C,D}){
                for(int i=0;i<20;i++) {
                    V a=f(i/20f),b=f((i+1)/20f);
                    Beam(a,b,.063f,.067f,Bronze,X);
                }
            }
            V outer=new(x+s*.079f,.501f,.195f);
            for(int i=0;i<21;i++){
                V H(float t)=>outer.BezierInterpolate(outer+new V(0,.227f,-.049f),outer+new V(0,.217f,-.252f),q+X*s*.074f,t);
                V a=H(i/21f),b=H((i+1)/21f);
                Beam(a,b,.061f,.039f,Bronze,X);
                Rod(a+s*X*.021f,b+s*X*.021f,.006f,Timber);
            }
            Round(new(x,.726f,-.031f),new(.162f,.079f,.784f),.038f,Brass,rx(.058f),5);
            Cushion(new(x,.797f,-.029f),new(.204f,.121f,.755f),.476f,SewnLeather,rx(.05f),.0014f);
            foreach(var o in new[]{p,q}){
                Disc(o,X,.106f,.142f,Black,48);
                Disc(o+X*.071f*s,X,.085f,.029f,Bronze,48);
                Disc(o+X*.089f*s,X,.063f,.023f,Iron);
                Stud(o+X*.104f*s,X*s,.034f);
            }
        }
        V a1=new(.461f,.721f,-.369f),b1=new(.469f,.825f,-.734f),c=new(.297f,1.045f,-.899f);
        CommitCabin();
        Animate(a1,t=>Spin(rx(.192f*(comfort-1))),()=>{
        Place(-a1,()=>{
        Line(a1,b1,.029f,Bronze);Line(b1,c,.029f,Steel);
        foreach(var p in new[]{a1,b1,c}){Disc(p,X,.049f,.086f,Black);Stud(p+.044f*X,X,.029f);}
        Place(c+Y*.069f,ry(-.437f)*rx(-.166f),()=>{
            Round(V.Zero,new(.438f,.202f,.119f),.032f,Brass,steps:6);
            Round(Z*.047f,new(.425f,.186f,.066f),.027f,Iron,steps:5);
            Round(new(-.049f,-.003f,.081f),new(.273f,.13f,.018f),.008f,Black);
            B(-.047f,-.014f,.092f,.221f,.081f,.009f,24);
            Disc(new(.138f,-.012f,.097f),Z,.044f,.033f,Tin,48);
            Disc(new(.138f,-.012f,.123f),Z,.039f,.029f,Black,48);
            Ring(new(.137f,-.012f,.14f),Z,.032f,.002f,Bronze,30);
            Mark("M I R A",new(-.049f,.049f,.098f),.018f);
            foreach(int i in sides)foreach(int j in sides)Disc(new(.186f*i,.067f*j,.081f),Z,.006f,.008f,Steel,6);
        });
        CommitCabin();
        });});
    }
    void Entry(){
        B(2.606f,1.546f,0,.296f,3.508f,7.086f,Iron);
        Place(new(2.422f,1.409f,-1.816f),ry(-pi/2),()=>{
            Rim(V.Zero,1.85f,2.763f,.246f,.118f,.213f,Deck,2);
            Round(-.033f*Z,new(1.651f,2.529f,.088f),.04f,Flax,tint:.69f);
            foreach(int s in sides){
                Round(new(s*.41f,-.017f,.063f),new(.805f,2.411f,.114f),.054f,Iron);
                Round(new(s*.405f,.087f,.116f),new(.693f,2.014f,.056f),.026f,Deck);
                B(s*.09f,-.104f,.162f,.028f,.357f,.017f,Bronze);
            }
            B(0,1.213f,.093f,1.171f,.014f,.026f,Honey);
            Light(new(0,1.024f,.563f),Lamp,1.394f,2.044f);
        });
        B(-1,-.065f,3.81f,2.723f,.117f,1.081f,Plate);
        foreach(int s in sides){
            foreach(int f in sides)Round(new(-1+s*1.221f,1.302f,3.344f+f*.213f),new(.308f,2.812f,.126f),.037f,Iron);
            B(-1+s*1.219f,1.223f,3.632f,.084f,1.886f,.029f,Honey);
        }
        Mark("N O A H     /     Q U A R T E R S",new(-1,2.593f,3.558f),.085f);
        Light(new(-1,2.178f,4.02f),Lamp,2.32f,3.327f);
        Place(new(-1,0,3.344f),Basis.FromScale(new V(1.494f,1,1)),()=>{
            foreach(int face in sides){
                Place(V.Zero,face==1?Basis.Identity:ry(pi),()=>{
                    Rim(new(0,1.223f,.211f),1.84f,2.663f,.197f,.18f,.074f,Iron,1);
                    Rim(new(0,1.223f,.223f),1.529f,2.421f,.102f,.067f,.094f,Black,2);
                    foreach(int s in sides){
                        for(int i=0;i<5;i++)Stud(new(.819f*s,.275f+i*.475f,.217f),Z,.021f);
                        Round(new(.779f*s,1.289f,.23f),new(.114f,.362f,.087f),.028f,Black);
                        B(.779f*s,1.289f,.276f,.049f,.179f,.007f,Blue);
                    }
                    Round(new(0,2.49f,.211f),new(.787f,.081f,.084f),.031f,Black);
                    B(0,2.478f,.258f,.649f,.022f,.023f,Honey);
                    B(0,.014f,.249f,.781f,.022f,.041f,Honey);
                    
                });
            }
            Light(new(0,2.161f,.637f),Lamp,1.969f,3.142f);
            Light(new(0,.169f,.427f),Honey,1.633f,1.613f);
            CommitCabin();
            foreach(int s in sides)Animate(V.Zero,t=>Shift(X*s*.832f*DoorClearance(feet)),()=>{
                P[] seam={new(.033f,-.019f),new(.033f,.924f),new(-.177f,1.113f),new(-.177f,1.474f),
                    new(.033f,1.665f),new(.033f,2.404f)};
                foreach(int face in sides){
                    Place(V.Zero,face==1?Basis.Identity:ry(pi),()=>{
                        float d=s*face;
                        P[] Poly(float offset)=>seam.Select(p=>new P(p.X*face+offset*d,p.Y))
                            .Append(new P(.76f*d,2.404f)).Append(new P(.76f*d,-.019f)).ToArray();
                        Place(.043f*Z,()=>PlateCut(Poly(.002f),.047f,Black));
                        Place(.067f*Z,()=>PlateCut(Poly(.021f),.026f,Deck));
                        for(int j=1;j<seam.Length;j++){
                            V A(P p)=>new(p.X*face+d*.034f,p.Y,.07f);
                            Rod(A(seam[j-1]),A(seam[j]),.007f,Bronze);
                        }
                        if(d>0){
                            Rim(new(.483f,1.183f,.103f),.139f,.426f,.043f,.021f,.037f,Black);
                            Round(new(.483f,1.183f,.069f),new(.096f,.383f,.023f),.011f,Iron);
                        }else for(int j=0;j<2;j++){
                            B(-.421f-.108f*j,2.096f,.073f,.342f,.053f,.008f,Yellow,rz(.815f));
                            B(-.209f-.139f*j,.337f,.073f,.334f,.074f,.008f,Yellow,rz(.803f));
                        }
                        B(.318f*d,.066f,.082f,.484f,.021f,.024f,Honey);
                    });
                }
                CommitCabin();
            });
        });
    }
    static float DoorClearance(V p){
        float u=Abs(p.X+18.656f),v=Abs(p.Z-46.5f);
        float approach=p.X>=-18.656f?1-Smooth((u-1.85f)/.83f):1-Smooth((u-.664f)/.631f);
        return approach*(1-Smooth((v-1.14f)/.988f));
    }
}
