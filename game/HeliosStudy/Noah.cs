public partial class Helios {
    // Keep Noah in world space. The camera can orbit independently, including
    // when a short boom brings the eye right up to the shoulder.
    const float SuitScale=.916f;
    Node3D android;
    Skeleton3D rig;
    MeshInstance3D[] skinParts;
    readonly Dictionary<string,Performance> library=new();
    readonly Dictionary<string,int> bone=new();
    sealed class Performance {
        public Animation Clip;
        public readonly List<(int id,int track)> Rot=new();
        public int hip=-1,chest=-1;
        public float weight,clock,cycle,stance;
    }
    OmniLight3D edgeLight,softBox;
    Quaternion[] rests,mix;
    int hips,chest,head,neck;
    sealed class Limb(int sign,int a,int b,int c,int toe=-1) {
        public readonly int sign=sign,a=a,b=b,c=c,toe=toe;
        public float length1,length2;
        public bool locked,ball;
        public float lastTime,reach,rail;
        public V railTarget;
        public int[][] knuckles;
        public V contact,off,target;
        public Basis aim,tip;
    }
    Limb[] legs,arms;
    void FitSleeve(){
        using var doc=new GltfDocument();using var state=new GltfState();
        var result=doc.AppendFromFile("res://Models/Aster.glb",state);
        if(result!=Error.Ok)throw new Exception($"Aster V5   {result}");
        android=(Node3D)doc.GenerateScene(state,60);
        android.Name="Noah";android.Scale=S(SuitScale);android.Visible=false;AddChild(android);
        rig=(Skeleton3D)android.FindChildren("*","Skeleton3D",true,false).Single();
        var player=(AnimationPlayer)android.FindChildren("*","AnimationPlayer",true,false).Single();
        player.Stop();player.Active=false;rig.ResetBonePoses();
        rests=new Quaternion[rig.GetBoneCount()];mix=new Quaternion[rests.Length];
        for(int i=0;i<rests.Length;i++){
            bone[rig.GetBoneName(i)]=i;rests[i]=rig.GetBoneRest(i).Basis.GetRotationQuaternion();
        }
        hips=bone["Hips"];chest=bone["Chest"];neck=bone["Neck"];head=bone["Head"];
        Limb Chain(int s,bool arm){
            string suffix=s<0?".L":".R";
            int B(string name)=>bone[name+suffix];
            var limb=arm?new Limb(s,B("UpperArm"),B("Forearm"),B("Hand")):new Limb(s,B("Thigh"),B("Shin"),B("Foot"),B("Toe"));
            if(arm)limb.knuckles=new[]{"Index","Middle","Ring","Pinky"}.Select(d=>new[]{B(d+1),B(d+2),B(d+3)}).ToArray();
            limb.length1=rig.GetBoneRest(limb.b).Origin.Length();
            limb.length2=rig.GetBoneRest(limb.c).Origin.Length();return limb;
        }
        legs=sides.Select(s=>Chain(s,false)).ToArray();arms=sides.Select(s=>Chain(s,true)).ToArray();
        foreach(string name in player.GetAnimationList()){
            Animation a=player.GetAnimation(name);
            var perf=new Performance{Clip=a,weight=name=="Idle"?1:0};
            (perf.cycle,perf.stance)=name switch{
                "WalkSlow"=>(.98f,.648f),"Walk"=>(1.376f,.606f),"WalkFast"=>(1.53f,.575f),"Run"=>(2.20f,.353f),
                "GentleUp"=>(1.30f,.61f),"GentleDown"=>(1.28f,.61f),
                "SlopeUp"=>(1.19f,.61f),"SlopeDown"=>(1.18f,.615f),
                "StairsUp"=>(.72f,.60f),"StairsDown"=>(.72f,.615f),_=>(0f,.5f)};
            for(int t=0;t<a.GetTrackCount();t++){
                var path=a.TrackGetPath(t);
                if(path.GetSubNameCount()==0||!bone.TryGetValue(path.GetSubName(0),out int b))continue;
                if(a.TrackGetType(t)==Animation.TrackType.Rotation3D)perf.Rot.Add((b,t));
                if(a.TrackGetType(t)!=Animation.TrackType.Position3D)continue;
                if(b==hips)perf.hip=t;
                if(b==chest)perf.chest=t;
            }
            library.Add(name,perf);
        }
        skinParts=android.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>().ToArray();
        foreach(var item in skinParts){
            item.Layers=4;item.ExtraCullMargin=1.75f;
            for(int i=0;i<item.Mesh.GetSurfaceCount();i++){
                if(item.GetActiveMaterial(i) is not StandardMaterial3D m)continue;
                string name=m.ResourceName;
                if(name is "Nacre" or "pearl"){
                    var nacre=ShaderAt("nacre");
                    nacre.SetShaderParameter("mask",m.AlbedoTexture);
                    nacre.SetShaderParameter("grooves",m.NormalTexture);
                    nacre.SetShaderParameter("finish",m.RoughnessTexture??m.MetallicTexture);
                    nacre.SetShaderParameter("face",name=="Nacre");
                    item.SetSurfaceOverrideMaterial(i,nacre);
                }else{
                    if(name is "Sclera" or "Iris"){
                        var lens=ShaderAt("ocular");
                        lens.SetShaderParameter("iris",name=="Iris");
                        item.SetSurfaceOverrideMaterial(i,lens);
                    }
                    if(name=="Palpebra"||name=="waterline"||name=="limbal"){
                        m.Roughness=.55f;m.Metallic=.014f;m.MetallicSpecular=.06f;
                    }
                    if(name=="Alloy")m.EmissionEnergyMultiplier=.29f;
                    if(name=="Gleam")m.EmissionEnergyMultiplier=.34f;
                    if(name=="Beacon")m.EmissionEnergyMultiplier=.91f;
                    if(name=="Aureate"||name=="PaleGold"){
                        m.Metallic=.69f;m.Roughness=.29f;m.EmissionEnergyMultiplier=.11f;
                        m.AlbedoColor=new Color("dfc797");
                    }
                }
            }
        }
        // The moving utility light lives inside the torso. Isolate it from
        // the sleeve. The deck lamps, sun and cool glancing light still sculpt it.
        foreach(var f in fixtures)f.Lamp.LightCullMask|=4;
        OmniLight3D Card(string colour){
            var lamp=new OmniLight3D{LightColor=new Color(colour),LightCullMask=4,LightEnergy=0,
                OmniRange=4.8f,OmniAttenuation=1.04f,LightSize=.46f,LightSpecular=.75f};
            AddChild(lamp);return lamp;
        }
        softBox=Card("ffe4c8");edgeLight=Card("abcfff");
        GD.Print($"ASTER   {rests.Length} joints   {library.Count} actions   {skinParts.Length} meshes");
    }
    void Polish(){
        foreach(var leg in legs){
            var f=rig.GlobalTransform*Joint(leg.c);
            var toe=rig.GlobalTransform*Joint(leg.toe);
            V hide=new(0,-200,0);
            V heel=android.Visible?f.Origin+f.Basis*rig.GetBoneGlobalRest(leg.c).Basis.Inverse()*new V(0,-.095f,-.046f):hide;
            V tip=android.Visible?toe.Origin+toe.Basis*rig.GetBoneGlobalRest(leg.toe).Basis.Inverse()*new V(0,-.031f,.062f):hide;
            string heelName=leg.sign<0?"heel_l":"heel_r",toeName=leg.sign<0?"toe_l":"toe_r";
            metal.SetShaderParameter(heelName,heel);glaze.SetShaderParameter(heelName,heel);
            metal.SetShaderParameter(toeName,tip);glaze.SetShaderParameter(toeName,tip);
        }
        softBox.Visible=edgeLight.Visible=android.Visible;
        if(!android.Visible)return;
        V right=camera.Basis.X,back=Flat(camera.Basis.Z).Normalized();
        softBox.Position=feet+Y*2.31f-right*.88f+back*1.15f;
        edgeLight.Position=feet+Y*2.18f+right*.84f-back*.67f;
        float weight=energy*(.77f+.23f*Smooth((feet.Z-15)*.43f));
        softBox.LightEnergy=.79f*weight;
        edgeLight.LightEnergy=1.013f*weight;
    }
    T Joint(int b)=>rig.GetBoneGlobalPose(b);
    // IK owns orientation only. Reassigning the whole global transform would
    // decompose tiny residual shear into local scale on every frame.
    void AimJoint(int b,Basis absolute){
        int parent=rig.GetBoneParent(b);
        Basis local=parent<0?absolute:Joint(parent).Basis.Orthonormalized().Transposed()*absolute;
        rig.SetBonePoseRotation(b,local.Orthonormalized().GetRotationQuaternion().Normalized());
    }
    void RotateJoint(int b,Basis delta)=>AimJoint(b,delta*Joint(b).Basis);
    void Sample(Performance p,float t,float k,ref V root,ref V rib){
        var a=p.Clip;
        foreach(var (id,index) in p.Rot)mix[id]=mix[id].Slerp(a.RotationTrackInterpolate(index,t).Normalized(),k).Normalized();
        if(p.hip>=0)root=root.Lerp(a.PositionTrackInterpolate(p.hip,t),k);
        if(p.chest>=0)rib=rib.Lerp(a.PositionTrackInterpolate(p.chest,t),k);
    }
    void Pose(string mode,float speed,float grade,float dt){
        var selected=library[mode];
        if(mode!=currentTake){selected.clock=0;currentTake=mode;}
        float sum=0,travel=0,cycle=0,stance=0;
        foreach(var p in library.Values){
            bool active=p==selected;
            if(!active&&p.weight<=0)continue;
            p.weight=Mathf.Lerp(p.weight,active?1:0,1-Exp(-dt*(speed<.08f?13:11)));
            if(!active&&p.weight<.001f){p.weight=0;continue;}
            p.clock+=dt;
            sum+=p.weight;
            if(p.cycle==0)continue;
            travel+=p.weight;cycle+=p.cycle*p.weight;stance+=p.stance*p.weight;
        }
        movingBlend=travel/sum;
        support=travel>0?stance/travel:.6f;
        if(travel>0)phase=(phase+speed*dt/Max(.60f,cycle*SuitScale/travel))%1;
        Array.Copy(rests,mix,mix.Length);
        V root=rig.GetBoneRest(hips).Origin,rib=rig.GetBoneRest(chest).Origin;
        float total=0;
        foreach(var (name,p) in library){
            if(p.weight==0)continue;
            float len=(float)p.Clip.Length;
            float t=p.cycle>0?phase*len:name=="Idle"?p.clock%len:Min(len,p.clock);
            total+=p.weight;Sample(p,t,p.weight/total,ref root,ref rib);
        }
        if(landing!=null){
            var step=library[landing];
            float t=Sat(landingTime)*(float)step.Clip.Length;
            Sample(step,t,Sin(pi*Sat(landingTime))*.94f,ref root,ref rib);
        }
        // Start with authored offsets and scales, including all fingers.
        rig.ResetBonePoses();
        rig.SetBonePosePosition(hips,root);rig.SetBonePosePosition(chest,rib);
        for(int i=0;i<mix.Length;i++)rig.SetBonePoseRotation(i,mix[i]);
    }
    string currentTake="Idle",landing;
    float phase,movingBlend,support,landingTime;
}
