public partial class Helios {
    // Dimensions in metres. +Z points towards the weld head. The ankles take
    // alternating strokes against distance travelled, even during a slope change.
    sealed class Tender {
        public float size,distance,stride,arc,lean,cant;
        public T pose=T.Identity;
        public V world;
        public float joint,feed;
        public bool manual,inside;
        public int cycles;
        public V[] path;
        public T mount;
        public OmniLight3D torch;
        public SpotLight3D finder;
        public float speed,offset,length;
        public int pairs;
        public (V a,V b,V c) Leg(int side,int k){
            float u=k/(pairs-1f)*2-1;
            float step=distance/.177f+.5f*(k+(side<0?1:0));
            step-=Floor(step);
            float lift=step<.5f?0:Sin(Tau*(step-.5f));
            float advance=(Abs(step-.5f)-.25f)*.354f;
            var hip=new V(.067f*side,.093f+lean,u*.094f);
            var pad=new V((.2f-.028f*u*u)*side,.012f+.051f*lift*stride,u*.164f+advance*stride);
            var delta=pad-hip;
            float n=delta.Length(),along=(.128f*.128f-.161f*.161f+n*n)/(2*n);
            var bent=(Y+.25f*u*Z).Slide(delta/n).Normalized();
            var knee=hip+delta*(along/n)+bent*Sqrt(Max(0,.128f*.128f-along*along));
            return (hip,knee,pad);
        }
        public T Bone(int side,int k,int index){
            var (a,b,c)=Leg(side,k);
            V p=index==0?a:b,q=index==0?b:c;
            V y=(q-p).Normalized(),x=y.Cross(Z).Normalized();
            return new T(new Basis(x,y*((q-p).Length()/(index==0?.128f:.161f)),x.Cross(y)),(p+q)*.5f);
        }
        public V Sample(float d){
            for(int i=1;i<path.Length;i++){
                float segment=path[i].DistanceTo(path[i-1]);
                if(d<=segment)return path[i-1].Lerp(path[i],Sat(d/segment));
                d-=segment;
            }
            return path[^1];
        }
        public void Move(float time,float send,bool active){
            float go=length/speed,reset=go*2+6.4f;
            float clock=time+offset;
            cycles=(int)(clock/reset);
            float phase=clock-cycles*reset;
            float facing=Smooth((phase-go-2.7f)/.63f)-Smooth((phase-go*2-5.7f)/.63f);
            float d=Min(go,phase)-Math.Clamp(phase-go-3.34f,0,go);
            float travel=manual?send*length:d*speed;
            float work=manual?(active?Smooth((send-.965f)*29):0):
                 Smooth((phase-go)*4)*Smooth((go+2.67f-phase)*5);
            float ramp=Min(travel,length-travel);
            stride=Smooth(ramp/.052f)+.56f*Sin(pi*facing);
            if(manual)facing=0;
            distance=(manual?travel:phase>go+3.34f?2*length-travel:travel)/size+.244f*facing;
            V forward=(Sample(Min(length,travel+.19f))-Sample(Max(0,travel-.19f))).Normalized();
            V x=Y.Cross(forward).Normalized();
            Basis rot=new Basis(x,forward.Cross(x),forward)*ry((manual?0:pi*facing));
            V pos=Sample(travel);
            pose=new T(rot*Basis.FromScale(S(size)),pos);
            world=mount*pos;
            lean=.004f*Sin(time*3.7f+offset)+.008f*stride*Sin(distance*71)-.013f*work;
            cant=.35f*Sin(2.27f*time+offset)*(1-work);
            // A crimp holds closed throughout the return journey.
            feed=manual?work:Smooth((phase-go)*.68f)*(1-Smooth((phase-go-3.34f-go)*.45f));
            joint=work;
            arc=work*(.49f+.51f*Sin(56*time+offset)*Sin(37*time));
        }
    }
    readonly List<Tender> tenders=new();
    float dispatch;
    int MaintenanceCount=>tenders.Where(t=>!t.manual).Sum(t=>t.cycles);
    void TickTenders(){
        foreach(var t in tenders){
            t.Move(timer,dispatch,Status("crawler"));
            if(t.manual)t.world-=benches["crawler"].Forward*(.201f*Smooth(carriages["crawler"].rail));
            t.torch.Visible=!outside&&t.arc>.016f&&t.world.DistanceSquaredTo(camera.Position)<25f;
            if(t.torch.Visible)t.torch.LightEnergy=.054f+.286f*t.arc;
            t.finder.Visible=!outside&&t.world.DistanceSquaredTo(camera.Position)<42f&&(!t.manual||dispatch>.01f);
            if(t.finder.Visible){
                t.finder.LightEnergy=energy*(.117f+.134f*t.stride)*(1-t.joint*.94f);
                t.finder.ShadowEnabled=!economy;
            }
        }
    }
    Tender Team(V[] route,float scale,float velocity,float seed,bool manual=false){
        var t=new Tender{path=route,size=scale,speed=velocity,offset=seed,manual=manual,mount=frame,pairs=scale>.94f?4:3};
        for(int j=1;j<route.Length;j++)t.length+=route[j].DistanceTo(route[j-1]);
        tenders.Add(t);
        Animate(V.Zero,q=>t.pose,()=>{
            t.torch=new OmniLight3D{
                Position=new V(0,.092f,.328f),LightColor=new Color("88c5ff"),LightEnergy=0,LightSize=.027f,
                LightSpecular=.55f,OmniAttenuation=1.36f,OmniRange=.616f,Visible=false
            };
            host.AddChild(t.torch);
            Animate(Y*.096f,q=>Shift(Y*t.lean),()=>{
                Place(V.Zero,ry(-pi*.5f),()=>{
                    Shell(Black,(-.146f,0,.044f,.033f),(-.089f,0,.082f,.052f),(.093f,0,.076f,.047f),(.141f,0,.052f,.032f));
                    Shell(t.pairs==3?Ivory:Plate,(-.158f,.038f,.021f,.006f),(-.121f,.054f,.063f,.026f),(-.049f,.062f,.082f,.033f),(.041f,.052f,.079f,.029f),(.103f,.038f,.064f,.012f));
                    Shell(Yellow,(-.024f,.06f,.083f,.034f),(-.004f,.058f,.084f,.035f));
                    for(int n=0;n<4;n++) B(-.12f+n*.014f,.081f+.003f*n,0,.008f,.008f,.058f,Iron,rz(.224f));
                });
                foreach(int s in sides){
                    for(int j=0;j<4;j++){
                        var root=new V(.067f*s,.061f,-.088f+.042f*j);
                        Box(root,new(.039f,.021f,.038f),j==1?Yellow:Ivory,rz(-.389f*s)*rx(.18f));
                        Disc(root+X*.021f*s,X,.006f,.006f,Black,6);
                    }
                    Curve(new(.041f*s,.074f,-.111f),new(.047f*s,.142f,-.225f),new(.072f*s,.052f,-.21f),new(.061f*s,.006f,-.098f),.0043f,Bronze,9);
                    Rod(new(.064f*s,.044f,-.067f),new(.129f*s,.132f,-.132f),.0037f,Steel);
                    Ball(new(.129f*s,.132f,-.132f),.006f,Honey);
                    for(int i=-1;i<=1;i++)Disc(new(.081f*s,.023f,.062f*i),X,.012f,.009f,Bronze);
                }
                Animate(Z*.123f,q=>Spin(ry(t.cant)*rx(t.joint*.251f)),()=>{
                    B(0,0,0,.117f,.072f,.072f,Steel);
                    t.finder=new SpotLight3D{LightColor=new Color("9ccfff"),Position=Z*.068f,Rotation=new(-.252f,pi,0),
                        LightSize=.016f,LightSpecular=.172f,SpotRange=1.47f,SpotAngle=23,SpotAttenuation=.81f,
                        ShadowBias=.019f,ShadowNormalBias=.34f,Visible=false};
                    host.AddChild(t.finder);
                    for(int j=0;j<4;j++)Disc(Z*(.043f+j*.006f),Z,.029f,.003f,j==2?Bronze:Iron);
                    for(int i=-1;i<=1;i++){
                        float r=i==0?.027f:.013f;
                        Disc(new(i*.043f,.002f,.04f),Z,r,.033f,Black);
                        Disc(new(i*.043f,.002f,.057f),Z,r*.71f,.006f,i==0?Blue:Honey);
                        Ring(new(i*.043f,.002f,.061f),Z,r*.86f,.0027f,Tin,14);
                    }
                });
            });
            foreach(int side in sides)for(int j=0;j<t.pairs;j++){
                int k=j;
                for(int h=0;h<2;h++){
                    int link=h;
                    float len=link==0?.128f:.161f;
                    Animate(V.Zero,q=>t.Bone(side,k,link),()=>{
                        Disc(V.Zero,Y,.014f,len,Black,8);
                        Disc(Y*(-len*.5f),Z,.021f,.037f,Steel,10);
                        Disc(Y*(-len*.5f)+Z*(k==0?-.02f:.02f),Z,.011f,.009f,Copper,8);
                        var shell=link==0?Ivory:Plate;
                        B(.006f*side,0,0,.033f,len-.033f,.036f,shell);
                        B(.023f*side,-.007f,0,.009f,len*.58f,.022f,link==1?Ivory:Steel,rz(.074f*side));
                        Disc(Y*(-len*.5f)+Z*(k==0?-.026f:.026f),Z,.0065f,.005f,Black,6);
                        foreach(int end in sides)Disc(Y*(end*.042f),Y,.019f,.009f,Steel,10);
                        Disc(new(.029f*side,-.033f,0),X,.004f,.004f,Black,6);
                        Rod(new(-side*.016f,-.041f,0),new(-side*.016f,.041f,0),.005f,Bronze,6);
                        if(link==1){
                            Disc(Y*.057f,Y,.019f,.018f,Yellow,8);
                            Ball(Y*.08f,.014f,Black);
                        }
                    });
                }
                Animate(V.Zero,q=>Shift(t.Leg(side,k).c),()=>{
                    B(0,-.004f,.004f,.033f,.013f,.042f,Tin);
                    B(0,-.01f,.005f,.031f,.006f,.038f,Black);
                    foreach(int toe in sides)B(.009f*toe,-.005f,.026f,.009f,.009f,.013f,Steel,rx(.347f));
                });
            }
            // Split gripper and telescoping electrode are separate from the optical head.
            Animate(new(0,.052f,.116f),q=>Shift(Z*.057f*t.joint),()=>{
                Disc(Z*.042f,Z,.016f,.103f,Steel);
                Disc(Z*.083f,Z,.018f,.029f,Bronze);
                Rod(Z*.091f,Z*.128f-Y*.028f,.007f,Tin);
                foreach(int s in sides){
                    Animate(new(.026f*s,.002f,.068f),q=>Spin(ry(s*(.43f-.65f*t.joint))),()=>{
                        B(0,0,.017f,.009f,.013f,.044f,Plate);
                        B(-s*.004f,0,.042f,.009f,.011f,.019f,Bronze,ry(-s*.448f));
                    });
                }
                Animate(Z*.128f-Y*.028f,q=>Spin(ry(q*9)*Basis.FromScale(S(.0001f+1.62f*t.arc))),()=>{
                    Ball(V.Zero,.023f,White);
                    for(int j=0;j<7;j++)Rod(V.Zero,ry(Tau*j/7)*X*(.039f+.009f*j)+Y*(.019f+j*.008f),.0014f,j%2==0?Blue:Honey,5);
                });
            });
        });
        return t;
    }
    void WeldPlate(V center,Tender bot){
        Place(center,()=>{
            B(0,.005f,0,.285f,.011f,.153f,Black);
            foreach(int s in sides){
                Animate(new(s*.068f,.013f,0),q=>Shift(s*X*(.021f*(1-bot.feed))),()=>{
                    B(0,0,0,.127f,.012f,.118f,Steel);
                    B(.046f*s,.007f,0,.019f,.003f,.089f,Yellow);
                    foreach(int z in sides)Disc(new(-.036f*s,.009f,z*.035f),Y,.007f,.01f,Bronze,6);
                });
            }
        });
    }
    void RepairNursery(){
        Round(new(0,1.04f,2.914f),new(1.65f,.068f,.863f),.032f,Deck);
        CommitCabin();
        foreach(int s in sides){
            Line(new(s*.765f,1.074f,3.13f),new(s*.765f,2.223f,3.13f),.056f,Bronze);
            B(s*.753f,1.718f,3.054f,.128f,1.252f,.166f,Iron);
            Disc(new(.045f,1.104f,2.931f+s*.289f),X,.017f,1.452f,Tin);
            for(int j=0;j<5;j++){
                B(.638f*s,1.331f+.169f*j,3.103f,.086f,.072f,.068f,Steel);
                Disc(new(.636f*s,1.331f+.169f*j,3.063f),Z,.013f,.018f,j==1?Honey:Black);
            }
        }
        B(0,2.267f,2.937f,1.624f,.163f,.618f,Plate);
        B(0,2.177f,2.86f,.291f,.019f,.11f,Lamp);
        Light(new(0,1.934f,2.693f),Lamp,1.79f,1.56f);
        var bot=Team(new V[]{new(-.434f,1.077f,2.938f),new(.351f,1.077f,2.938f)},1.18f,.6f,0,true);
        WeldPlate(new(.706f,1.074f,2.938f),bot);
        for(int i=-2;i<=2;i++){
            var p=new V(i*.192f,2.154f,3.028f);
            Disc(p-Y*.227f,Y,.055f,.454f,Steel);
            for(int j=0;j<6;j++)Disc(p-Y*(.084f+j*.038f),Y,.071f,.015f,Iron);
            Animate(p-Y*.455f,t=>Shift(-Y*(.037f+.137f*bot.joint)),()=>{
                Disc(V.Zero,Y,.043f,.124f,Bronze);
                Disc(-Y*.124f,Y,.024f,.157f,Tin);
                Disc(-Y*.209f,Y,.047f,.033f,Black);
                Disc(-Y*.231f,Y,.023f,.017f,Blue);
            });
            Curve(p,p-Z*.33f,p-Z*.327f-Y*.288f,p-Y*.353f,.014f,Black);
        }
    }
    void MicroPort(V center){
        // The access throat remains beyond the edge of Noah's navigation disk.
        B(0,1.866f,1.99f,4.02f,2.514f,.32f,Iron);
        foreach(int s in sides){
            B(1.228f*s,.255f,1.988f,1.552f,.764f,.35f,Iron);
            B(1.034f*s,1.371f,1.703f,.946f,2.556f,.33f,Plate);
            for(int j=0;j<11;j++)B(1.034f*s,.534f+.127f*j,1.527f,.751f,.072f,.089f,Black);
            B(s*.462f,.331f,1.834f,.109f,.654f,.364f,Steel);
            B(.432f*s,.324f,2.971f,.074f,.627f,2.31f,Iron);
            for(int j=0;j<7;j++)B(.377f*s,.29f,1.858f+j*.337f,.043f,.619f,.067f,Tin);
            Line(new(.348f*s,.467f,1.812f),new(.348f*s,.467f,4.071f),.019f,Copper,.351f);
        }
        B(0,.009f,3.01f,.848f,.041f,2.235f,Plate);
        B(0,.647f,2.95f,.979f,.118f,2.428f,Tin);
        B(0,.294f,4.137f,.963f,.781f,.144f,Black);
        for(int k=-3;k<=3;k++)Disc(new(k*.112f,.29f,4.046f),Z,.047f,.067f,k==0?Blue:Steel);
        B(0,.63f,1.716f,.807f,.093f,.227f,Black);
        B(0,.593f,1.629f,.229f,.032f,.018f,Honey);
        Light(new(0,.431f,1.485f),Honey,.94f,1.517f);
        Light(new(0,.422f,3.128f),Blue,.51f,1.477f);
        Mark("S E R V I C E",new(0,.871f,1.807f),.054f,pi);
        for(int j=-2;j<=2;j++)Line(new(j*.139f,1.101f,1.715f),new(j*.139f,2.714f,1.715f),.046f,j%2==0?Bronze:Black,.37f);
        B(0,1.136f,1.697f,.784f,.205f,.151f,Plate);
        float scale=center.X<0?.81f:1.095f;
        var bot=Team(new V[]{new(0,.033f,3.712f),new(0,.024f,1.677f),new(.193f,.017f,1.244f),new(.515f,.017f,.535f)},scale,.584f,center.Z%11);
        bot.inside=true;
        var end=bot.path[^1];
        Place(end,Heading(bot.path[^2],end),()=>WeldPlate(Z*(.301f*scale),bot));
    }
    void Patrol(Cut kind,V[] line){
        if(!(kind==Cut.Home||kind==Cut.Crawler||kind==Cut.Coil&&line[0].X==0||kind==Cut.Archive&&line[0].X==0
             ||kind==Cut.Survey||kind==Cut.Honeycomb||kind==Cut.Engine||kind==Cut.Cutter&&line[0].Z==64))return;
        float scale=kind switch{Cut.Crawler=>1.18f,Cut.Survey=>1.08f,Cut.Home=>.699f,Cut.Honeycomb=>.62f,_=>.83f};
        var track=line.Select((p,i)=>p+Y*.003f+Y.Cross(Dir(line[Math.Max(0,i-1)],line[Math.Min(i+1,line.Length-1)]))*(kind==Cut.Honeycomb?.162f:.321f)).ToArray();
        track[0]=track[0].MoveToward(track[1],.585f);
        track[^1]=track[^1].MoveToward(track[^2],.761f);
        var bot=Team(track,scale,.62f/scale,line[0].Z%7);
        Place(track[^1],Heading(track[^2],track[^1]),()=>WeldPlate(Z*(scale*.301f)-Y*.003f,bot));
    }
    void InductionSocket(){
        var pivot=new V(-1.296f,1.513f,0);
        Disc(pivot,X,.286f,.193f,Black);
        Ring(pivot+.109f*X,X,.245f,.026f,Steel);
        Animate(pivot+X*.118f,t=>Spin(rx(t*.43f+2.63f*Value("charge"))),()=>{
            for(int j=0;j<5;j++){
                var m=rx(j*Tau/5);
                Box(m*Y*.162f,new(.137f,.164f,.118f),Plate,m);
                Box(m*Y*.194f+X*.071f,new(.018f,.044f,.041f),j==0?Blue:Yellow,m);
            }
            Disc(X*.081f,X,.066f,.022f,Copper);
        });
    }
}
