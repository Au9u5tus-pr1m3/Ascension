public partial class Helios {
    readonly record struct Pocket(string Id,V Centre,V Forward,float Width,float Grade){
        public V Right=>Y.Cross(Forward);
        public float Depth(V p)=>(p-Centre).Dot(Forward);
        public float Side(V p)=>(p-Centre).Dot(Right);
        public float Level(float x,float z)=>Centre.Y+Grade*x*(1-Sat((z-.855f)/.675f));
        public V World(float x,float z)=>Centre+Right*x+Forward*z+Y*(Level(x,z)-Centre.Y);
    }
    readonly Dictionary<string,Pocket> benches=new();
    (bool left,bool right) Recesses(Cut kind,int i,V a,V b){
        bool left=false,right=false;
        void CutSide(int side,string id){
            V inward=Y.Cross(Dir(a,b))*side;
            carriages.Add(id,new());
            benches.Add(id,new(id,a.Lerp(b,.5f),inward,Dist(a,b),-side*(b.Y-a.Y)/Dist(a,b)));
            if(side<0)left=true;else right=true;
        }
        if(i==1){
            if(kind==Cut.Archive&&a.Z==21)CutSide(-1,"archive");
            if(kind==Cut.Shrine)CutSide(-1,"lumen");
            if(kind==Cut.Data&&a.Z==40)CutSide(-1,"research");
            if(kind==Cut.Data&&a.X==19)CutSide(1,"contact");
            if(kind==Cut.Defence)CutSide(1,"defence");
            if(kind==Cut.Engine)CutSide(-1,"engine");
            if(kind==Cut.Crawler)CutSide(1,"crawler");
            if(kind==Cut.Cutter&&a.Z==72){CutSide(-1,"forge");CutSide(1,"scrap");}
            if(kind==Cut.Bus&&a.Z==52)CutSide(-1,"power");
            if(kind==Cut.Iris)CutSide(1,"port");
            if(kind==Cut.Escape)CutSide(-1,"escape");
        }
        if(i==2&&kind==Cut.Survey)CutSide(1,"survey");
        if(i==2&&kind==Cut.Cooler&&a.Z==87)CutSide(1,"heat");
        return (left,right);
    }
    bool InsideBay(V p,out Pocket result){
        foreach(var b in benches.Values){
            if(Abs(b.Centre.X-p.X)>4||Abs(b.Centre.Z-p.Z)>4)continue;
            float z=b.Depth(p),x=b.Side(p);
            if(z<.17f||z>2.122f||Abs(x)>b.Width*.5f-.34f-.28f*Sat((z-1.28f)*2.4f))continue;
            if(Abs(b.Level(x,z)-p.Y)>.59f)continue;
            result=b;return true;
        }
        result=default;return false;
    }
    bool WorkFloor(ref V p){
        if(!InsideBay(p,out var b))return false;
        p.Y=b.Level(b.Side(p),b.Depth(p));
        return true;
    }
    void BuildBenches(){
        foreach(var b in benches.Values){
            if(!network.ContainsKey(b.Centre))throw new Exception("No access to "+b.Id);
            Section("Workspace "+b.Id,b.Centre,24);
            Place(b.Centre,new Basis(b.Right,Y,b.Forward),()=>PocketShell(b));
        }
    }
    void PocketShell(Pocket b){
        float w=b.Width*.5f;
        V F(float x,float z)=>new(x,b.Level(x,z)-b.Centre.Y,z);
        // Match the camber of the passing ramp, then level out at the bench.
        for(int j=0;j<6;j++){
            float a=.855f+.1125f*j,d=a+.1125f;
            Face(F(-w,a),F(w,a),F(w,d),F(-w,d),Plate);
        }
        Box(new(0,-.099f,2.451f),new(b.Width,.171f,1.921f),Black,square:true);
        for(int i=0;i<5;i++){
            float x=(i-2)*b.Width/5f;
            B(x,-.026f,2.434f,b.Width/5-.009f,.052f,1.818f,i==2?Plate:Iron);
            foreach(float z in new[]{1.581f,2.962f})Disc(new(x,.004f,z),Y,.021f,.009f,Black,6);
        }
        Beam(F(-w,.879f),F(w,.879f),.052f,.024f,Bronze);
        for(int i=-4;i<=4;i++)Beam(F(i*.151f,1.015f),F(i*.151f+.052f,1.174f),.074f,.023f,i%2==0?Yellow:Black);
        B(0,1.385f,3.49f,b.Width,3.56f,.209f,Black);
        B(0,3.074f,2.052f,b.Width,.327f,2.938f,Plate);
        B(0,2.94f,2.12f,b.Width-.27f,.142f,2.138f,Iron);
        B(0,2.654f,1.063f,b.Width-.22f,.419f,.346f,Iron);
        B(0,2.64f,.864f,b.Width-.3f,.324f,.079f,Black);
        B(0,2.437f,1.015f,.633f,.022f,.131f,Black);
        var title=b.Id switch{
            "forge"=>"FABRICATION","scrap"=>"RECLAMATION","crawler"=>"CRAWLER SERVICE",
            "lumen"=>"LUMEN   /   PRIVATE","archive"=>"THINKER ARCHIVE","power"=>"SWITCHGEAR",
            "engine"=>"DRIVE MONITOR","port"=>"HULL REPAIR","heat"=>"COOLANT","escape"=>"DATA EGRESS",
            _=>b.Id.ToUpperInvariant()
        };
        Mark(title,new(0,2.626f,.815f),.094f,pi);
        foreach(int s in sides){
            float e=s*(w-.071f);
            B(e,1.33f,2.081f,.187f,3.599f,2.579f,Iron);
            B(e,1.286f,1.034f,.254f,2.836f,.349f,Plate);
            B(e,1.537f,.837f,.156f,1.947f,.062f,Black);
            B(e,2.154f,.798f,.071f,.431f,.033f,Yellow);
            for(int j=0;j<6;j++)Disc(new(e,.348f+.35f*j,.816f),Z,.034f,.092f,Tin,6);
            Beam(new(e,2.053f,.984f),new(e-s*.384f,2.547f,.984f),.206f,.238f,Plate,Z);
            Beam(new(e,.34f,1.153f),new(e-s*.299f,.034f,1.153f),.19f,.33f,Iron,Z);
            for(int j=0;j<3;j++){
                Line(new(e-s*.139f,2.213f+.139f*j,1.28f),new(e-s*.139f,2.213f+.139f*j,3.32f),.053f,j==1?Copper:Plate,.79f);
                B(e-s*.131f,.433f+j*.339f,2.003f,.151f,.307f,1.38f,Plate);
                B(e-s*.22f,.453f+j*.339f,1.819f,.032f,.074f,.31f,Black);
            }
            B(e-s*.181f,1.566f,2.174f,.261f,.891f,1.19f,Black);
            bool hydraulic=b.Id is "crawler" or "heat" or "power" or "scrap" or "forge" or "engine";
            if(hydraulic&&s==1){
                for(int i=0;i<6;i++){
                    var start=new V(e-.244f,1.204f,1.736f+i*.149f);
                    var end=start+Y*.704f+Z*.082f;
                    Curve(start,start-X*.233f+Y*.291f,end-X*.189f-Y*.17f,end,.034f,i%3==0?Copper:Iron,8);
                    Disc(start,Y,.061f,.097f,Bronze,6);
                    Disc(end,Y,.057f,.087f,Steel);
                }
                B(e-.418f,1.591f,2.138f,.079f,.099f,1.041f,Plate);
                foreach(int v in sides)Stud(new(e-.461f,1.59f,2.138f+v*.432f),-X,.024f);
            }else if(!hydraulic&&s<0){
                for(int i=0;i<5;i++){
                    float y=1.248f+i*.153f;
                    B(e+.301f,y,2.142f,.146f,.136f,.963f,Iron);
                    B(e+.38f,y,2.041f,.042f,.081f,.549f,Black);
                    for(int d=0;d<5;d++)B(e+.402f,y,1.867f+d*.079f,.018f,.041f,.04f,(d+i)%4==0?Trace:Plate);
                    Disc(new(e+.394f,y,2.491f),X,.043f,.067f,Steel,6);
                }
            }else for(int i=0;i<10;i++)Animate(new(e-s*.301f,1.237f+.072f*i,2.138f),t=>Spin(rz(s*(.278f+.652f*Value(b.Id)))),()=>B(0,0,0,.094f,.029f,.994f,Plate));
            B(e-s*.182f,.159f,1.753f,.093f,.091f,.33f,Lamp);
            B(e-s*.182f,1.49f,3.183f,.69f,2.811f,.329f,Plate,ry(s*.677f));
            Line(new(.694f*s,2.746f,1.47f),new(.694f*s,2.746f,3.162f),.064f,Bronze);
        }
        B(0,2.755f,2.39f,1.349f,.178f,.48f,Black);
        ToolLamp(b);
        Disc(new(-.241f,2.642f,2.39f),Y,.122f,.087f,Iron);
        Disc(new(-.241f,2.599f,2.39f),Y,.085f,.009f,Lamp);
        Light(new(-.272f,2.421f,2.109f),Lamp,3.16f,3.16f,true);
        bulbs[^1].l.LightSize=.135f;
        bulbs[^1].l.ShadowNormalBias=.54f;
        bulbs[^1].l.DistanceFadeShadow=6;
        // A task lamp just above the vice follows the local mechanism.
        Light(new(.07f,1.86f,2.116f),White,.76f,1.719f);
        var task=bulbs[^1].l;
        task.LightColor=new Color("a3d5ff");
        indicators.Add((task,b.Id));
        Light(new(.464f,1.57f,1.966f),Lamp,1.635f,2.48f);
        B(0,.811f,2.509f,.189f,.044f,.103f,Bronze);
        Light(new(0,.761f,2.377f),Lamp,1.23f,2.46f);
        Light(new(.773f,.28f,1.413f),Honey,1.318f,2.447f);
        // A mechanical travel marker sits below every counter. It follows the cycle,
        // the charge level or the actual valve position even after Noah walks away.
        B(0,.897f,2.439f,.786f,.068f,.029f,Void);
        for(int i=-6;i<=6;i++)B(i*.056f,.896f,2.419f,.011f,i%3==0?.042f:.025f,.017f,Tin);
        Animate(new(.337f,.896f,2.395f),t=>{
            float value=b.Id switch{
                "forge"=>formed,"scrap"=>recovered,"crawler"=>patch,
                "engine"=>output/100,"research"=>solve,"heat"=>coolant/75,"port"=>check,
                "survey"=>scan,"contact"=>carrier,"escape"=>fix,_=>Value(b.Id)};
            return Shift(-X*(.674f*Sat(value)));
        },()=>B(0,0,0,.032f,.059f,.018f,Honey));

        foreach(int side in sides){
            var rail=new V(side*w*.511f,.814f,2.775f);
            Disc(rail,Z,.055f,.582f,Steel);
            Disc(rail-Z*.209f,Z,.063f,.057f,Bronze);
        }
        Animate(V.Zero,t=>Shift(-Z*(.201f*Smooth(carriages[b.Id].rail))),()=>{
            foreach(int side in sides){
                Disc(new(side*w*.511f,.811f,2.569f),Z,.033f,.366f,Tin);
                B(side*w*.511f,.852f,2.408f,.125f,.116f,.094f,Plate);
                Stud(new(side*w*.511f,.855f,2.353f),-Z,.017f);
            }

            BenchEquipment(b.Id,w);
        });
    }
}
