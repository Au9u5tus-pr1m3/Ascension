public partial class Helios {
    Node3D hand;
    Skeleton3D fingers;
    readonly int[,] digitBones=new int[5,3];
    int wristBone,armBone;
    ShaderMaterial pearlHand,goldHand;

    void Sleeve(){
        Flush();
        using var doc=new GltfDocument();
        using var state=new GltfState();
        var error=doc.AppendFromFile("res://Models/NoahHand.glb",state);
        if(error!=Error.Ok)throw new Exception($"First-person hand import failed {error}");
        hand=(Node3D)doc.GenerateScene(state);
        hand.Name="NoahHand";
        camera.AddChild(hand);
        fingers=(Skeleton3D)hand.FindChildren("*","Skeleton3D",true,false).Single();
        int JointId(string name){
            int id=fingers.FindBone(name+".R");
            if(id<0)throw new Exception("Missing hand pivot "+name);
            return id;
        }
        wristBone=JointId("Hand");armBone=JointId("Forearm");
        string[] digits={"Index","Middle","Ring","Pinky","Thumb"};
        for(int i=0;i<5;i++)for(int j=0;j<3;j++)digitBones[i,j]=JointId(digits[i]+(j+1));
        var shell=(MeshInstance3D)hand.FindChildren("*","MeshInstance3D",true,false).Single();
        shell.Layers=2; shell.ExtraCullMargin=.35f;
        shell.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        pearlHand=ShaderAt("porcelain");
        goldHand=ShaderAt("porcelain");
        goldHand.SetShaderParameter("gilt",true);
        for(int i=0;i<shell.Mesh.GetSurfaceCount();i++){
            var mat=shell.GetActiveMaterial(i);
            if(mat.ResourceName=="Pearl")shell.SetSurfaceOverrideMaterial(i,pearlHand);
            if(mat.ResourceName=="Gold")shell.SetSurfaceOverrideMaterial(i,goldHand);
        }
        SleeveProjection();
        host=this;
    }

    // The bones have identity rest axes in wrist space. Set only absolute
    // local rotations. Never feed a solved or scaled pose into the next one.
    void PoseHand(float reach,float sweep,float tap,float depth){
        float aim=projecting?.564f:.617f;
        float rise=projecting?.072f-.065f*tap:.171f+.039f*tap;
        Basis wrist=ry(.52f+reach*(aim-.52f)+.064f*sweep)*rx(-.184f+reach*(rise+.184f))*rz(.33f+.438f*reach);
        Basis arm=ry(.666f+.049f*sweep)*rx(.611f-.072f*reach)*rz(.626f);
        V target=projecting?new(.162f-.048f*sweep,-.117f-.008f*tap,-.384f-.014f*tap)
                           :new(.161f-.023f*sweep,-.108f+.009f*tap,-.366f-.03f*tap);
        hand.Transform=new T(Basis.FromScale(S(depth)),new V(.373f,-.612f,-.326f).Lerp(target,reach)*depth);
        fingers.SetBonePoseRotation(armBone,arm.GetRotationQuaternion().Normalized());
        fingers.SetBonePoseRotation(wristBone,(arm.Transposed()*wrist).GetRotationQuaternion().Normalized());
        void Curl(int digit,float baseAngle,float middle,float tip,float spread,float roll=0){
            // A small lag at the distal joints keeps the fingertip from moving
            // as one rigid segment while the other fingers settle into the palm.
            float blend=reach*reach;
            void Set(int j,Basis b)=>fingers.SetBonePoseRotation(digitBones[digit,j],b.GetRotationQuaternion().Normalized());
            Set(0,ry(spread)*rx(Mathf.Lerp(-.134f,baseAngle,reach))*rz(roll));
            Set(1,rx(Mathf.Lerp(-.29f,middle,blend)));
            Set(2,rx(Mathf.Lerp(-.11f,tip,blend)));
        }
        Curl(0,.073f-.079f*tap,.138f-.064f*tap,.012f-.022f*tap,.016f);
        float flex=projecting?.062f*tap:0;
        Curl(1,(projecting?.061f:-.082f)+flex,(projecting?.024f:-.212f)+flex,-.069f,-.035f);
        Curl(2,(projecting?.048f:-.104f)+flex*.54f,projecting?-.041f:-.249f,-.114f,-.126f);
        Curl(3,(projecting?.032f:-.122f)+flex*.36f,projecting?-.072f:-.311f,-.144f,-.254f);
        Curl(4,-.016f,-.105f,-.206f,.086f-.111f*reach,.108f-.093f*tap);
        float glow=projecting?reach*(.54f+.32f*tap):0;
        pearlHand.SetShaderParameter("projection",glow);
        goldHand.SetShaderParameter("projection",glow);
    }

    V IndexContact(){
        // Position of the distal pad in Aster's index-tip bind axes.
        var last=fingers.GetBoneGlobalPose(digitBones[0,2]);
        return fingers.ToGlobal(last*new V(-.00023f,-.0075f,-.0232f));
    }
    class Site(string id,string title,V at,float facing,string action,string line){
        public string key=id,name=title,use=action,message=line;
        public V p=at;
        public float angle=facing,travel;
        public bool on;
    }
    Site[] points;
    readonly Dictionary<string,Site> lookup=new();
    bool Status(string id)=>lookup.TryGetValue(id,out var v)&&v.on;
    float Value(string id)=>lookup.TryGetValue(id,out var v)?Smooth(v.travel):0;
    float replyTime=5;
    string answer="I remember when I had no inside.";
    void Stations(){
        points=new Site[]{
            new("helm","Cockpit  /  Listen",new(0,.39f,7.115f),0,"Sit at helm",""),
            new("fleet","Fleet operations",new(-2.31f,0,10.42f),1.42f,"Check formation","Both launch cradles report in."),
            new("comms","Communications",new(2.33f,0,10.52f),-1.37f,"Decode signal","A distress call. The same phrase repeats every eighteen seconds."),
            new("archive","Thinker archive",new(-.015f,-.018f,22.35f),2.15f,"Call the reader","1,000,000 active Thinkers. 2,000,000 on standby."),
            new("optic","Optical junction",new(.49f,Low,34),pi,"Trace my signal","You are standing in one of my thoughts."),
            new("sleeve","Noah's wake pod",new(-20.48f,Low,40),pi/2,"Run sleeve check","One sleeve online. The only one aboard."),
            new("shrine","Shrine of the First",new(-12.91f,Low,40),pi,"Light the shrine","The First kept this light. I kept it for you."),
            new("lumen","Lumen terminal",new(-9.742f,Low,40),0,"Open private link","The private channel is open. Just you and me."),
            new("mind","Mind reconstruction",new(-15,.44f,27.68f),0,"Rotate the model","Forty-seven problems. One question at the centre."),
            new("cabin","Noah's quarters",InLibrary(-1.233f,0,1.957f),pi/2-.304f,"Sit by the window",""),
            new("west","Port windows",new(-Gallery,-.31f,59),1.74f,"Check orbit","Neptune parking orbit. All ships on station."),
            new("charge","Machine charging",new(-15.52f,-.36f,58.25f),-1.05f,"Read charge","Maintenance frames on trickle charge."),
            new("port","Hull inspection",new(-23.28f,High,72),pi/2,"Inspect seal","Pressure holding at the outer seal."),
            new("escape","Escape system",new(-21.66f,-.91f,84),pi/2,"Verify capsule","Emergency memory carrier armed. No transfer started."),
            new("engine","Drive access",new(-14.42f,-1.065f,88.26f),pi/2,"Read drive bank","Two port drives, one centre, two starboard. All five respond."),
            new("research","Research bank",new(11.3f,Low,40),pi,"Review research","Science, propulsion, defence, contact and mind are available."),
            new("survey","Survey analysis",new(11.5f,Over,39),pi/2,"Compare returns","Two passes agree. The shadow is an impact basin."),
            new("defence","Concealed weapons",new(17.11f,.568f,34.25f),-pi/2,"Check safeties","Safeties engaged. Weapon ports remain sealed."),
            new("contact","Contact analysis",new(20.96f,.712f,30),0,"Study transmission","A repeating call. Infiltration remains locked."),
            new("east","Starboard windows",new(Gallery,-.15f,35),-pi/2,"Track escort","The escort is keeping pace along this side."),
            new("crawler","Crawler dock",new(17,Low,45),-pi/2,"Wake crawler","Hull maintenance awake."),
            new("launch","Dock 01 / Descender",new(21.81f,High,57.48f),-.27f,"Launch Descender","Forward Descender is clear of my hull."),
            new("scout","Dock 02 / Scout",new(21.81f,High,58.52f),-2.87f,"Launch scout","Scout is clear of the aft cradle."),
            new("forge","Fabrication",new(11.42f,High,72.22f),pi,"Run tool check","Testing the joints of a spare hand."),
            new("scrap","Scrap recovery",new(11.42f,High,71.78f),0,"Test rollers","Recovery rollers turning. Feed channel clear."),
            new("coil","Magnetic spine",new(0,-.37f,47),-pi/2,"Read field","All five drives are aligned."),
            new("power","Switchgear",new(0,.5f,55),pi/2,"Test transfer","Auxiliary circuit carrying the load."),
            new("tank","Propellant honeycomb",new(.69f,.61f,64.46f),pi,"Read tanks","Crossfeed isolated. Tank pressures holding."),
            new("gyro","Gyroscope",new(2.63f,0,79),pi/2,"Precess rings","Inertial reference adjusting."),
            new("heat","Thermal exchange",new(-.68f,-.56f,87),pi,"Read coolant","Heat from the archive is flowing to the outer skins."),
            new("reactor","Reactor ring",new(0,Lower,99.32f),pi,"Cycle shielding","Shielding cycle complete. The containment vessel is stable."),
            new("return","Reactor bypass",new(-2.291f,Lower,102),pi/2,"Check drive link","This passage runs to the port drive bank."),
            new("dock","Spacecraft dock",new(17.18f,High,58),-pi/2,"Open hangar doors","Flight doors open. Use the controls on either side of the catwalk."),
        };
        foreach(var s in points){
            if(benches.TryGetValue(s.key,out var bay)){
                s.p=bay.Centre+bay.Forward*1.67f;
                s.angle=Atan2(-bay.Forward.X,-bay.Forward.Z);
            }
            lookup.Add(s.key,s);
        }
    }
    Control overlay;
    bool closing;

}
