public partial class Helios {
    // The diagnostic uses the same nine articulated nozzles as orbit mode.
    // T toggles the two camera moves. The thrust trace is isolated from the flight controller.
    const float LegDuration=6;
    bool thrustView,wasOrbit;
    float burnTime;
    int sternCount,bowCount;
    bool Braking=>Sequence&&burnTime>=LegDuration;
    float Firing=>Smooth((burnTime%LegDuration-.36f)*.906f)*Smooth((LegDuration-burnTime%LegDuration-.198f)*1.19f);
    // The bank facing the viewer is latched at ignition. Changing the orbit during
    // a firing cannot reverse it. Both manifolds are isolated during switchover.
    bool pulseBow;
    float pulseRemaining,ignition;
    bool PulseActive=>(outside&&!thrustView||driveDesk&&manualDrive)&&pulseRemaining>0;
    float Pulse=>PulseActive?Smooth(ignition*1.69f)*Smooth(pulseRemaining*1.677f)*Limit*.01f:0;
    float Stern=>InFlight?MainDrive:PortalView?ExitBurn:Sequence?(Braking?0:Firing):PulseActive?(pulseBow?0:Pulse):Sat((output-24f)/76f);
    float Bow=>InFlight?BrakeDrive:PortalView?0:Sequence?(Braking?Firing:0):pulseBow?Pulse:0;
    string OrbitReadout(){
        if(PulseActive)return (pulseBow?"BOW   /   BRAKING":"STERN   /   DRIVE")+$"      {Pulse*100:0}%       Fuel   {fuel:0.0}%       {coolant:0} °C";
        string inhibit=fuel<1?"Refill at propellant crossfeed":coolant>69?"Cool at thermal exchange":"";
        return inhibit!=""?inhibit:"HELIOS    /    "+(Cos(az)<0?"BOW    04":"STERN    05");
    }
    void TickPulse(float dt){
        if(!PulseActive||fuel<=0||coolant>=75){pulseRemaining=0;return;}
        if(pulseRemaining>.59f)ignition=Min(1,ignition+dt);
        fuel=Max(0,fuel-.2f*Pulse*dt);
        pulseRemaining=Max(0,pulseRemaining-dt);
    }
    void TriggerBurn(bool bow){
        if(PulseActive)pulseRemaining=Min(pulseRemaining,.59f);
        else if(fuel>=1&&coolant<=69){pulseBow=bow;pulseRemaining=5;ignition=0;}
    }
    bool ThrusterKey(Key k){
        if(inPod||atlas||paused)return false;
        if(DriveControl(k))return true;
        if(outside&&!thrustView&&k is Key.Space or Key.E){
            TriggerBurn(Cos(az)<0);
            return true;
        }
        if(k==Key.T){
            pulseRemaining=0;
            if(!thrustView){
                if(listening)Librarian(false);
                if(resting)BunkKey(Key.V);
                wasOrbit=outside;route=null;walk=0;CancelGesture();
                thrustView=outside=true;burnTime=0;
            }else{thrustView=false;outside=wasOrbit;}
            return true;
        }
        if(!thrustView)return false;
        if(k is Key.Right or Key.Left or Key.Space or Key.E){
            burnTime=Braking?0:LegDuration;return true;
        }
        if(k is Key.V or Key.Escape){thrustView=false;outside=k==Key.V;return true;}
        if(k is Key.G or Key.C or Key.B or Key.R){thrustView=outside=false;if(seated)ChangeSeat(false);return false;}
        return k is Key.W or Key.A or Key.S or Key.D;
    }
    void TrackThrusters(){
        float u=Smooth((burnTime%LegDuration)/LegDuration);
        camera.Fov=31-5*u;
        V eye=Braking?new(-38+32*u,15-9*u,-57-4*u):new(-48+36*u,19-10*u,219+4*u);
        V at=Braking?new(0,0,9-10*u):new(0,0,148+13*u);
        camera.Position=eye;camera.LookAt(at);camera.Near=.2f;camera.ResetPhysicsInterpolation();
    }
    void Nozzle(V origin,V n,float r,bool aft){
        if(aft)sternCount++;else bowCount++;
        float length=aft?4.98f:.742f;
        V rim=origin+n*length;
        float Flow()=>aft?Stern:Bow;
        Rod(origin-n*.17f,rim,r,Black,48);
        if(aft)foreach(float a in new[]{.1f,.21f,.66f,.895f})Disc(origin+n*(length*a),n,r*1.043f,.182f,Plate,48);
        for(int j=0;j<36;j++){
            Basis b=rz(Tau*j/36);V dir=b*Y;
            Beam(origin+dir*r,rim+dir*r-n*.169f,.084f,.188f,j%3==0?Plate:Iron,dir);
            Box(rim+dir*r*.915f,new(r*.142f,r*.161f,.366f),j%6==0?Tin:Plate,b);
            Socket(rim+dir*r*.915f+n*.183f,n,r*.025f);
        }
        foreach(float k in new[]{.355f,.398f,.509f,.623f,.748f,.777f,.828f,.984f})
            Race(rim+n*(.16f-.124f*k),n,r*k,.099f,.047f,k is .355f or .748f or .828f?Bronze:Steel,64);
        Animate(rim+n*.194f,t=>new T(rz((aft?1:-1)*.093f*Flow()),n*.176f*Flow()),()=>{
            for(int k=0;k<32;k++){
                var b=rz(k*Tau/32);
                Box(b*Y*r*.573f,new(.103f*r,.38f*r,.09f),k%4==0?Plate:Iron,b*ry(.342f));
                Box(b*Y*r*.666f+n*.077f,new(.022f*r,.132f*r,.023f),k%4==0?Copper:Black,b);
            }
            Race(n*.088f,n,r*.422f,.066f,.065f,Bronze);
            Race(n*.049f,n,r*.755f,.081f,.041f,Plate);
        });
        Disc(rim+n*.278f,n,r*.367f,.066f,Ink,48);
        Animate(rim+n*.33f,t=>{
            float k=Flow(),radius=.0001f+Smooth(k*8)*(.66f+.34f*k);
            return new T(Basis.FromScale(new(radius,radius,1)),n*.148f*k);
        },()=>{
            Disc(V.Zero,n,r*.377f,.057f,Blue,48);
            Disc(.042f*n,n,r*.226f,.033f,Wake,48);
            Disc(.066f*n,n,r*.108f,.02f,White,48);
            for(int k=0;k<18;k++)Box(rz(k*Tau/18)*Y*r*.313f+n*.039f,new(.043f*r,.061f*r,.015f),Wake,rz(k*Tau/18));
        });
        Animate(rim+n*.396f,t=>{
            float f=Flow(),d=.001f+Smooth(f*16)*(.711f+.289f*f);
            return Spin(Basis.FromScale(new(d,d,.001f+(aft?f:Sqrt(f))*(1+.018f*Sin(t*11+origin.X)))));
        },()=>{
            for(int k=0;k<5;k++){
                float h=aft?18+3.37f*k:37+5.2f*k;
                float diameter=r*(1.182f-k*.208f);
                Emit(6,n*(h*.5f),new(diameter,h,diameter),Plume,Along(n));
            }
        });
        var light=new OmniLight3D{Position=frame*(rim+n*1.357f),LightColor=new Color("5baaff"),LightSize=.775f,
            OmniRange=6.78f,OmniAttenuation=1.04f,LightSpecular=.55f,LightEnergy=0};
        host.AddChild(light);
        engineLights.Add((light,aft));
    }
    readonly List<(OmniLight3D light,bool aft)> engineLights=new();
    void LightDrives(){
        foreach(var (lamp,aft) in engineLights)lamp.LightEnergy=(aft?Stern:Bow)*(3.88f+.14f*Sin(timer*13));
        jet.SetShaderParameter("level",new P(Stern,Bow));
        jet.SetShaderParameter("phase",timer);
        LightCanopy();
    }
}
