public partial class Helios {
    sealed class Carriage {
        public float rail;
        public bool extended;
    }
    readonly Dictionary<string,Carriage> carriages=new();
    bool ServiceRail(){
        if(route!=null||seated||listening||resting||Near() is not Site s||!carriages.TryGetValue(s.key,out var rig))return false;
        rig.extended=!rig.extended;
        Imprint(s.key,false);
        watch=s.key;elapsedAtConsole=0;
        Say(rig.extended?"Service carriage extended.":"Service carriage stowed.");
        Ping();return true;
    }

    // Only accepted actions play a gesture. Data actions can also project
    // keys. Neither the hand nor the keyboard accepts input.
    string gesture;
    bool projecting;
    float gestureAge;
    V gestureOrigin;
    float GestureLength=>projecting?1.12f:.79f;
    float HandPhase=>gesture==null?0:Sat(gestureAge/GestureLength);
    float GesturePose=>gesture==null?0:Smooth(HandPhase/.32f)*Smooth((1-HandPhase)/.34f);
    float FingerTap=>projecting?Cos((HandPhase-.48f)*Tau*3):1-2*Smooth(Abs(HandPhase-.5f)*6);
    MeshInstance3D keyImage;
    ShaderMaterial keyMaterial;
    void SleeveProjection(){
        keyMaterial=ShaderAt("projection");
        keyImage=new MeshInstance3D{Name="Sleeve imprint",Visible=false,
            Mesh=new QuadMesh{Size=new P(.354f,.129f)},MaterialOverride=keyMaterial,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        camera.AddChild(keyImage);
        hand.Visible=false;
    }
    void CancelGesture(){
        gesture=null;gestureAge=0;projecting=false;
        hand.Visible=keyImage.Visible=false;
    }
    bool HandAvailable=>showHand&&!atlas&&!inPod&&!outside&&!paused&&!listening&&!resting&&!driveDesk&&route==null;
    void Imprint(string id,bool allowKeys=true){
        CancelGesture();
        if(!HandAvailable||seated!=(id=="helm"))return;
        projecting=allowKeys&&id is ("helm" or "archive" or "optic" or "survey" or "research" or "lumen" or "contact" or "comms" or "mind");
        gesture=id;gestureOrigin=feet;
    }
    void UpdateDisplays(float dt){
        var here=Near()?.key;
        if(gesture!=null){
            gestureAge+=dt;
            if(gestureAge>=GestureLength||!HandAvailable||feet.DistanceSquaredTo(gestureOrigin)>.018f||
                (gesture=="helm"?!seated:here!=gesture))CancelGesture();
        }
        foreach(var (id,d) in carriages){
            if(here!=id||route!=null||outside)d.extended=false;
            float stop=d.extended?Sat((2.061f-benches[id].Depth(feet))/.291f):0;
            d.rail=Mathf.MoveToward(d.rail,stop,dt*1.812f);
        }
    }
    void RenderDisplays(){
        // Draw both props in the same camera space, close enough to clear
        // nearby panels. Scale the translations too, preserving apparent size.
        const float depth=.44f;
        if(wakeTime>=0){InspectHand(depth);return;}
        float reach=GesturePose;
        hand.Visible=reach>0;
        keyImage.Visible=false;
        if(!hand.Visible)return;
        float sweep=Sin((HandPhase-.44f)*Tau);
        float tap=FingerTap;
        PoseHand(reach,sweep,tap,depth);
        if(!projecting)return;
        float k=Smooth((HandPhase-.113f)/.174f)*Smooth((.894f-HandPhase)/.193f);
        keyImage.Visible=k>.08f;
        if(!keyImage.Visible)return;
        keyImage.Transform=new T(ry(-.118f)*rx(-.514f)*Basis.FromScale(new V(k,k*k,1)*depth),
            new V(.018f,-.143f-.063f*(1-k),-.579f)*depth);
        keyMaterial.SetShaderParameter("level",Smooth(gestureAge/.767f));
        // Highlight the projected key under the end of the moving index finger.
        V eye=keyImage.ToLocal(camera.GlobalPosition);
        V ray=keyImage.ToLocal(IndexContact())-eye;
        if(Abs(ray.Z)<.0001f)return;
        V tip=eye-ray*(eye.Z/ray.Z);
        float column=Math.Clamp(Floor((.5f+tip.X/.354f)*12-.5f),0,10);
        float row=Math.Clamp(Floor((.26f-tip.Y/.129f)*4.76f),0,2);
        keyMaterial.SetShaderParameter("page",column+11*row);
        keyMaterial.SetShaderParameter("pulse",timer);
        keyMaterial.SetShaderParameter("confirm",k);
    }
    void InstrumentRack(string id,int channel){
        // An open carriage with adjustable mechanical sampling heads.
        foreach(int s in sides){
            var foot=new V(.63f*s,1.014f,3.10f);
            Line(foot,foot+1.23f*Y,.043f,Steel,.375f);
            Curve(foot+Y*.09f,foot-Y*.004f-Z*.36f,foot+Y*.36f-Z*.36f,foot+Y*.39f,.024f,Bronze);
            Disc(foot+Y*.58f,Z,.101f,.272f,Iron);
            Stud(foot+Y*.58f-Z*.15f,-Z);
        }
        for(int j=0;j<3;j++)Disc(new(0,1.141f+j*.453f,3.116f),X,.036f,1.314f,j==1?Copper:Black);
        if(id=="research"){Microscope();return;}
        if(id=="lumen"){LumenArray();return;}
        if(id=="contact"){Receiver();return;}
        V axis=new(0,1.594f,2.996f);
        Animate(axis,t=>Shift(-Z*(.076f*Value(id))),()=>{
            Disc(V.Zero,Z,.386f,.186f,Black,48);
            Ring(-Z*.093f,Z,.341f,.02f,Steel);
            Ring(-Z*.111f,Z,.307f,.01f,Bronze);
            for(int i=0;i<16;i++){
                var r=rz(i*Tau/16);
                Box(r*X*.365f-Z*.103f,new(.062f,.09f,.046f),i%4==0?Ivory:Plate,r);
                if(i%2==0)Stud(r*X*.366f-Z*.131f,-Z,.015f);
            }
            Animate(-Z*.133f,t=>Spin(rz(id=="engine"?0:Value(id)*.711f+.127f*Sin(t*.83f)*Value(id))),()=>{
                if(id=="engine"){
                    for(int pair=-1;pair<=1;pair+=2)for(int k=0;k<2;k++){
                        var pod=new V(pair*(.084f+.094f*k),.146f,0);
                        Animate(pod,t=>Shift(-Z*Bow*.09f),()=>{
                            Disc(V.Zero,Z,.038f,.157f,Tin);
                            Disc(-Z*.086f,Z,.028f,.017f,Ink);
                            Race(-Z*.093f,Z,.029f,.009f,.006f,Bronze,24);
                        });
                    }
                    for(int k=-2;k<=2;k++){
                        var p=X*.109f*k;
                        int nozzle=k;
                        Animate(p,t=>Shift(-Z*.109f*output*.01f),()=>{
                            Disc(V.Zero,Z,nozzle==0?.067f:.048f,.21f,Tin);
                            Disc(-Z*.11f,Z,.034f,.022f,Blue);
                            Ring(-Z*.104f,Z,.046f,.009f,Black,16);
                            for(int n=0;n<3;n++)Ring(-Z*(.019f+n*.033f),Z,.051f,.005f,Bronze,16);
                        });
                    }
                }else if(id=="survey"){
                    Ring(V.Zero,Y,.246f,.014f,Bronze);
                    Animate(V.Zero,t=>Spin(ry(t*.485f)),()=>{
                        Ring(V.Zero,Z,.195f,.011f,Tin);
                        Ring(V.Zero,X,.146f,.009f,Trace);
                        Ball(V.Zero,.081f,Ivory);
                        Rod(-Y*.244f,Y*.244f,.011f,Tin);
                    });
                }else if(id=="defence"){
                    foreach(int s in sides){
                        var p=X*.206f*s;
                        Disc(p,Y,.067f,.411f,Iron);
                        foreach(int k in sides)Disc(p+Y*.146f*k,Y,.074f,.044f,Bronze);
                        Animate(p-Z*.064f,t=>Spin(ry(-s*Value(id)*1.18f)),()=>{
                            Round(-X*.109f*s,new(.198f,.262f,.061f),.024f,Plate);
                            Box(-X*.149f*s-Z*.032f,new(.041f,.254f,.007f),Yellow);
                            foreach(int k in sides)Socket(new(-.049f*s,.096f*k,-.033f),-Z,.013f);
                        });
                    }
                    Disc(V.Zero,Z,.1f,.216f,Steel);
                    Disc(-Z*.116f,Z,.074f,.031f,Visor);
                    Ring(-Z*.13f,Z,.07f,.005f,Honey);
                }
            });
        });
        Animate(new(0,2.115f,3.014f),t=>Spin(rx(-.18f-.433f*Value(id))),()=>{
            B(0,0,-.076f,.641f,.124f,.088f,Iron);
            B(0,.003f,-.123f,.571f,.089f,.013f,24+channel);
        });
    }
}
