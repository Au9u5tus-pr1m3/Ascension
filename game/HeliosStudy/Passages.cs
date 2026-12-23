public partial class Helios {
    const float Low=-.76f,High=.14f;
    enum Cut { Collar, Archive, Fibres, Coil, Bus, Honeycomb, Bearing, Cooler, Data, Shrine, Sleeve, PortGlass, Sky, Charge, Defence, Survey, Escape, Engine, Cutter, Crawler, Dock, Crossing, Home, Iris, Shield }
    readonly record struct Lane(V A,V B,float Half);
    readonly List<Lane> paths=new();
    readonly Dictionary<V,List<V>> network=new();
    // A camera orbit samples hundreds of positions. Bucket the same strips
    // that Atlas walks, preserving insertion order at overlapping junctions.
    readonly Dictionary<(int,int),List<Lane>> nearbyDeck=new();
    static int Bucket(float metre)=>(int)Floor(metre/3);
    void Connect(V a,V b,float half){
        if(!network.TryGetValue(a,out var l))network[a]=l=new();
        if(!network.TryGetValue(b,out var m))network[b]=m=new();
        l.Add(b);m.Add(a);paths.Add(new(a,b,half));
        for(int x=Bucket(Min(a.X,b.X)-half);x<=Bucket(Max(a.X,b.X)+half);x++)
        for(int z=Bucket(Min(a.Z,b.Z)-half);z<=Bucket(Max(a.Z,b.Z)+half);z++){
            if(!nearbyDeck.TryGetValue((x,z),out var bucket))nearbyDeck[(x,z)]=bucket=new();
            bucket.Add(paths[^1]);
        }
    }
    static V Flat(V v)=>new(v.X,0,v.Z);
    static V Dir(V a,V b)=>Flat(b-a).Normalized();
    static Basis Heading(V a,V b){var u=Dir(a,b);return new(Y.Cross(u),Y,u);}
    static V H(float x,float z)=>new(x,z==40?Low:High,z);
    // Each junction declares its exits. The deck, the labels and Atlas's
    // route graph all use the same openings. Coordinates are in metres.
    void Node(V c,string fore="",string east="",string aft="",string west=""){
        string[] gates={aft,east,fore,west};
        Section("Collar "+c.X+" "+c.Z,c,38);
        Place(c,()=>Joint(c,gates));
    }
    const float Gallery=23.65f, Over=2.94f, Lower=-1.36f;
    static readonly V Pod=new(-22.48f,Low,40);
    static readonly V Mind=new(-15,.44f,25);
    static readonly V Reactor=new(0,Lower,102);
    void Carve(){
        Node(H(0,40),"BRIDGE   /   ARCHIVE","RESEARCH   •   DOCK","POWER   /   REACTOR","POD   •   NOAH");
        Node(H(-17,40),"MIND","BRIDGE   /   ARCHIVE","QUARTERS   /   PORT","WAKE POD");
        Node(H(17,40),"DEFENCE","GLASS   /   STBD","CRAWLERS   /   DOCK","BRIDGE   /   RESEARCH");
        Node(H(0,72),"SPINE   /   BRIDGE","FORGE   /   DOCK","GYRO   /   REACTOR","INSPECTION   /   PORT");
        Node(H(-17,72),"CHARGING   /   NOAH","GYROSCOPE","DRIVES   /   REACTOR","HULL PORT");
        Node(H(17,72),"DOCK","","","FABRICATION");
        Dig(Cut.Collar,new(0,0,16),new(0,0,21));
        Dig(Cut.Archive,new(0,0,21),new(0,0,24),new(-.52f,-.23f,27),new(-.16f,-.49f,30));
        Dig(Cut.Fibres,new(-.16f,-.49f,30),new(.49f,Low,34),new(0,Low,38));
        Dig(Cut.Coil,new(0,Low,42),new(0,-.37f,47),new(.13f,.29f,52));
        Dig(Cut.Bus,new(.13f,.29f,52),new(-.1f,.64f,56),new(0,.88f,59));
        Dig(Cut.Honeycomb,new(0,.88f,59),new(-.73f,.75f,61.6f),new(.69f,.61f,64.46f),new(-.51f,.36f,67.57f),new(0,High,70));
        Dig(Cut.Bearing,new(0,High,74),new(1.81f,High,76),new(2.63f,.05f,78),new(2.63f,-.07f,80),new(1.81f,-.24f,82),new(0,-.42f,84));
        Dig(Cut.Cooler,new(0,-.42f,84),new(-.68f,-.56f,87),new(-.63f,Low,91),new(0,Low,94));
        Dig(Cut.Shield,new(0,Low,94),new(0,Lower,97.6f));
        foreach(int j in new[]{40,72})foreach(int s in sides){
            V P(float x)=>H(x*s,j);
            Dig(Cut.Crossing,P(2),P(4.12f),P(6.48f),P(8.92f));
            Dig(j==40?s<0?Cut.Shrine:Cut.Data:s<0?Cut.Cooler:Cut.Cutter,P(8.92f),P(12.21f),P(15));
        }
        Dig(Cut.Iris,H(-19,72),H(-22.3f,72),H(-25.03f,72));
        Dig(Cut.Home,new(-17,Low,42),new(-17,Low,45),new(-17,Low,48),new(-17,Low,51));
        Dig(Cut.Sleeve,H(-19,40),H(-21.15f,40));
        Connect(H(-21.15f,40),Pod,.395f);
        Dig(Cut.Fibres,Mind+Z*4.4f,new(-15,.27f,31.9f),new(-16.9f,-.29f,35.5f),new(-17,Low,38));

        // The inboard path passes charging racks. The longer path skirts the hull.
        Node(new(-17,Low,53),"NOAH   /   BRIDGE","","CHARGING","PORT GLASS");
        Node(new(-17,High,65),"CHARGING","","DRIVES   /   HULL","PORT GLASS");
        Node(new(-Gallery,Low,53),"","QUARTERS","PORT GLASS");
        Node(new(-Gallery,High,65),"PORT GLASS","HULL ACCESS");
        Dig(Cut.Bus,new(-19,Low,53),new(-21.65f,Low,53));
        Dig(Cut.Archive,new(-19,High,65),new(-21.65f,High,65));
        Dig(Cut.PortGlass,new(-Gallery,Low,55),new(-Gallery,-.31f,59),new(-Gallery,High,63));
        Dig(Cut.Charge,new(-17,Low,55),new(-16.22f,-.57f,57.36f),new(-14.93f,-.18f,59),new(-16.34f,.024f,61),new(-17,High,63));
        Dig(Cut.Bus,new(-17,High,67),new(-17,High,70));

        // A climbing loop. The north-south walk crosses above research.
        Node(new(17,1.25f,30),"","STARBOARD GLASS","BRIDGE","SURVEY   /   DOCK");
        Node(new(Gallery,1.25f,30),"","","STARBOARD GLASS","DEFENCE");
        Node(new(Gallery,Low,40),"STARBOARD GLASS","","","BRIDGE   /   DOCK");
        Node(new(11.5f,1.86f,30),"","DEFENCE","UPPER WALK");
        Node(new(11.5f,.25f,51),"SURVEY   /   DEFENCE","DOCK");
        Node(new(17,-.29f,51),"CRAWLERS","","DOCK","UPPER WALK");
        Dig(Cut.Sky,new(Gallery,1.25f,32),new(Gallery,-.15f,35),new(Gallery,Low,38));
        Dig(Cut.Data,new(19,1.25f,30),new(21.65f,1.25f,30));
        Dig(Cut.Bus,new(19,Low,40),new(21.65f,Low,40));
        Dig(Cut.Defence,new(17,1.25f,32),new(17,.98f,35),new(17,Low,38));
        Dig(Cut.Data,new(13.5f,1.86f,30),new(15,1.25f,30));
        Dig(Cut.Survey,new(11.5f,1.86f,32),new(11.5f,Over,38),new(11.5f,Over,42),new(11.5f,1.64f,45.5f),new(11.5f,.25f,49));
        Dig(Cut.Data,new(13.5f,.25f,51),new(15,-.29f,51));
        Dig(Cut.Crawler,new(17,Low,42),new(17,Low,46),new(17,-.29f,49));
        Dig(Cut.Cutter,new(17,-.29f,53),new(17,High,54));
        Dig(Cut.Dock,new(17,High,54),new(17,High,57),new(17,High,60),new(17,High,64));
        Dig(Cut.Cutter,new(17,High,64),new(17,High,67),new(17,High,70));

        // Aft bypass descends through the port drive banks.
        Dig(Cut.Cooler,new(-17,High,74),new(-17,.09f,76),new(-15,-.51f,79),new(-14.4f,-.91f,82));
        Node(new(-14.4f,-.91f,84),"PORT   /   NOAH","","DRIVE BANK","ESCAPE");
        Dig(Cut.Escape,new(-16.4f,-.91f,84),new(-20,-.91f,84),new(-22.65f,-.91f,84));
        EscapeCap();
        Dig(Cut.Engine,new(-14.4f,-.91f,86),new(-14.4f,-1.11f,89),new(-16.17f,-1.59f,92),new(-16,-1.81f,94));
        Dig(Cut.Coil,new(-16,-1.81f,94),new(-14.22f,-1.71f,97.33f),new(-14,Lower,100));
        Node(new(-14,Lower,102),"ENGINE ACCESS","REACTOR");
        Dig(Cut.Crossing,new(-12,Lower,102),new(-8.92f,Lower,102),new(-6.48f,Lower,102),new(-4.12f,Lower,102),new(-3.4f,Lower,102));
        Gyro();Quarters();Berth();WakePod();Cells();Shrine();BuildBenches();DockSigns();
    }
    void Joint(V c,string[] gates){
        B(0,-.111f,0,4.02f,.22f,4.02f,Iron);
        Disc(-.027f*Y,Y,1.712f,.082f,Plate);
        Ring(.021f*Y,Y,1.549f,.021f,Bronze);
        for(int k=0;k<4;k++)Place(V.Zero,ry(k*pi*.5f),()=>{
            B(1.733f,1.492f,1.741f,.546f,3.22f,.546f,Plate,ry(.79f));
            B(0,2.957f,1.59f,3.17f,.43f,.41f,Iron);
            B(0,2.73f,1.59f,.201f,.04f,.086f,Bronze);
            B(1.584f,.62f,1.465f,.22f,.069f,.147f,Honey,ry(.79f));
            for(int u=-1;u<=1;u++)B(.21f*u,.028f,1.266f,.091f,.017f,.154f,u==0?Trace:Black);
        });
        B(0,3.167f,0,4.12f,.16f,4.12f,Black);
        Disc(Y*2.892f,Y,1.12f,.51f,Iron);Disc(Y*2.61f,Y,.919f,.064f,Void);
        Ring(Y*2.551f,Y,.78f,.026f,Steel);
        Light(Y*2.239f,Lamp,1.58f,4.13f);
        JunctionEye(c);
        void End(float turn){
            Place(V.Zero,ry(turn),()=>{
                if((c.X==-17&&(c.Z==53||c.Z==65))||(c.X==17&&(c.Z==51||c.Z==72)&&turn>1)){
                    MicroPort(c);return;
                }
                B(0,1.44f,1.986f,4,3.34f,.26f,Black);
                for(int k=-2;k<=2;k++){
                    B(k*.653f,1.4f,1.711f,.633f,2.78f,.37f,Plate);
                    for(int h=0;h<9;h++)B(k*.653f,.41f+.16f*h,1.491f,.48f,.087f,.12f,Iron);
                    B(k*.653f,2.11f,1.497f,.39f,.032f,.112f,Trace);
                }
            });
        }
        for(int k=0;k<4;k++){
            var rot=ry(k*pi/2);
            if(gates[k].Length==0){End(k*pi/2);continue;}
            var direction=new[]{Z,X,-Z,-X}[k];
            Connect(c,c+direction*2,1.11f);
            Mark(gates[k],direction*1.369f+Y*2.94f,.111f,k*pi/2+pi);
        }
    }
    void Dig(Cut kind,params V[] joints){
        Section(kind.ToString(),joints[0].Lerp(joints[^1],.5f),kind is Cut.PortGlass or Cut.Sky?0:36);
        Patrol(kind,joints);
        var pts=new List<V>{joints[0]};
        var cuts=new Dictionary<int,(bool left,bool right)>();
        var joinNormals=new Dictionary<int,V>();
        for(int i=1;i<joints.Length;i++){
            int num=(int)Ceiling(joints[i].DistanceTo(joints[i-1])/2.44f);
            V start=joints[i-1],end=joints[i];
            var open=Recesses(kind,i,start,end);
            if(open.left||open.right){
                num=2;
                for(int l=1;l<=num;l++)cuts[pts.Count-1+l]=open;
                for(int l=0;l<=num;l++)joinNormals[pts.Count-1+l]=Y.Cross(Dir(start,end));
            }
            for(int l=1;l<=num;l++)pts.Add(l==num?joints[i]:joints[i-1].Lerp(joints[i],l/(float)num));
        }
        var side=new V[pts.Count];
        for(int i=0;i<pts.Count;i++){
            V t=Dir(pts[Math.Max(0,i-1)],pts[Math.Min(i+1,pts.Count-1)]);
            if(i==0||i==pts.Count-1)t=Abs(t.X)>.91f?t:Z;
            side[i]=joinNormals.GetValueOrDefault(i,Y.Cross(t).Normalized());
        }
        for(int j=1;j<pts.Count;j++){
            var a=pts[j-1];var b=pts[j];var u=side[j-1];var v=side[j];
            var centre=(a+b)*.5f;float length=Flat(b-a).Length();
            bool glass=kind==Cut.Crossing&&Abs(centre.X)>4;
            bool port=kind==Cut.PortGlass,stbd=kind==Cut.Sky;
            bool left=port||kind==Cut.Bearing||kind==Cut.Home&&centre.Z>=45&&centre.Z<48;
            bool right=stbd||kind==Cut.Dock||kind==Cut.Shrine&&j==3;
            var notch=cuts.GetValueOrDefault(j);
            left|=notch.left;right|=notch.right;
            if(port||stbd)SidePane(a,b,port?-1:1,j);
            Connect(a,b,kind==Cut.Honeycomb?.455f:kind==Cut.Bearing?.507f:.636f);
            V A(float x,float y)=>a+u*x+Y*y;
            V D(float x,float y)=>b+v*x+Y*y;
            void Strip(float x,float y,float w,float h,int mat)=>Face(A(x,y),A(w,h),D(w,h),D(x,y),mat);
            Strip(-1.62f,-.021f,1.62f,-.021f,Black);
            Strip(-.867f,0,.867f,0,j%2==0?Plate:Iron);
            Beam(A(-.877f,-.004f),A(.877f,-.004f),.026f,.011f,Steel);
            if(kind is Cut.Archive or Cut.Coil or Cut.Fibres or Cut.Crawler or Cut.Shield){
                for(int k=-27;k<=27;k++){
                    float x=k*.023f;
                    Strip(x-.003f,.002f,x+.003f,.002f,Black);
                }
            }
            foreach(int k in sides){
                V anchor=A(.611f*k,.001f)+Dir(a,b)*.09f;
                Disc(anchor,Y,.041f,.005f,Black);
                Disc(anchor+Y*.004f,Y,.026f,.006f,Tin);
                Disc(anchor+Y*.007f,Y,.013f,.003f,Void,6);
                Beam(A(k*.738f,.005f),A(k*.591f,.005f)+Dir(a,b)*.114f,.008f,.006f,Black);
                if((j+3*k)%4==0)Beam(A(.631f*k,.007f)+Dir(a,b)*.235f,A(.631f*k,.007f)+Dir(a,b)*.433f,.031f,.004f,Yellow);
            }
            Strip(-1.98f,3.192f,1.98f,3.192f,glass?Glass:Black);
            foreach(int s in sides){
                bool skip=s<0?left:right;
                if(s<0?notch.left:notch.right)continue;
                Strip(.855f*s,0,1.54f*s,0,Iron);
                Strip(.694f*s,.005f,.715f*s,.005f,Bronze);
                if(skip)continue;
                Strip(s*1.59f,0,s*1.59f,3.22f,glass?Glass:Black);
                if(glass){
                    Rod(A(s*1.31f,.86f),D(s*1.31f,.86f),.037f,Steel);
                    Rod(A(s*1.31f,.43f),D(s*1.31f,.43f),.018f,Bronze);
                    Rod(A(s*1.31f,0),A(s*1.31f,.88f),.043f,Iron);
                    Beam(A(s*1.54f,0),A(s*1.54f,3.21f),.089f,.12f,Steel);
                    continue;
                }
                Strip(s*.84f,0,s*1.08f,.33f,Plate);
                Strip(s*1.08f,.33f,s*1.58f,.37f,Black);
                Strip(s*1.6f,2.14f,s*.78f,2.76f,Iron);
                Beam(A(s*.762f,2.69f),D(s*.762f,2.69f),.142f,.154f,Plate);
                Line(A(s*.528f,2.87f),D(s*.528f,2.87f),.132f,j%3==0?Bronze:Iron);
                Line(A(s*.229f,2.93f),D(s*.229f,2.93f),.088f,Steel);
                Beam(A(s*.897f,.098f),D(s*.897f,.098f),.079f,.195f,Black);
                V p=A(s*.866f,.121f),q=D(s*.866f,.121f);
                if(s!=(j%2==0?1:-1)&&j%4!=0)continue;
                V centreLamp=p.Lerp(q,.499f),axis=(q-p).Normalized(),normal=axis.Cross(Y)*s;
                Beam(centreLamp-axis*.197f,centreLamp+axis*.197f,.138f,.183f,Plate);
                centreLamp+=normal*.072f;
                Beam(centreLamp-axis*.162f,centreLamp+axis*.162f,.022f,.128f,Black);
                centreLamp+=normal*.013f;
                Beam(centreLamp-axis*.118f,centreLamp+axis*.118f,.016f,.081f,FootLens);
                foreach(int k in sides){
                    Beam(centreLamp+axis*.066f*k-Y*.053f,centreLamp+axis*.066f*k+Y*.053f,.01f,.023f,Bronze,normal);
                    Socket(centreLamp+axis*.154f*k,normal,.014f);
                }
                StepLight(centreLamp,axis,normal);
            }
            Place(centre,Heading(a,b),()=>{
                if(!glass){
                    if(!cuts.ContainsKey(j)&&j%5==2&&kind!=Cut.Fibres&&kind!=Cut.Shrine){
                        B(0,2.642f,0,1.13f,.224f,.41f,Black);B(0,2.52f,0,.17f,.032f,.075f,Steel);
                        Light(Y*2.34f,Lamp,.55f,2.86f);
                    }
                    Module(kind,j,length,left,right);
                }
            });
        }
        if(kind is Cut.Collar or Cut.Crossing or Cut.Shield){
            Place(joints[0],Heading(joints[0],joints[1]),Collar);
            if(kind!=Cut.Shield)Place(joints[^1],Heading(joints[0],joints[1]),Collar);
        }
    }
    void Collar(){
        // Tall, bolted mating ring. The flat floor runs right through it.
        V Point(float a,float radius)=>new(Sin(a)*radius,1.32f+Cos(a)*radius,0);
        for(int k=0;k<20;k++){
            float a=(k-.5f)*Tau/20,b=a+Tau/20;
            var p=Point(a,1.423f);var q=Point(b,1.423f);
            if(p.Y<.02f||q.Y<.02f)continue;
            Beam(p,q,.528f,.38f,Plate,Z);Beam(p,q,.583f,.154f,Tin,Z);
            var t=Point((a+b)/2,1.355f);
            Disc(t,Z,.035f,.614f,Black,6);
            if(k%4==0)Rod(Point(a,1.218f),Point(b,1.218f),.023f,Lamp);
        }
    }
}
