public partial class Helios {
    // Movement, never camera yaw, queues lights along the route. The sampled
    // velocity decays when Noah stops. A route jump invalidates the short trail.
    V lampLead,lastFoot;
    float litTime=-1;
    const int FootLens=50;
    readonly HashSet<OmniLight3D> stepLights=new();
    float TrackLight(){
        float dt=timer-litTime;
        V delta=feet-lastFoot;
        bool jump=proof||litTime<0||dt<0||dt>.32f||delta.LengthSquared()>1.6f;
        if(jump||outside)lampLead=V.Zero;
        else if(dt>0)lampLead=lampLead.Lerp((Flat(delta)*(.52f/dt)).LimitLength(1.77f),1-Exp(-dt*5.8f));
        litTime=timer;lastFoot=feet;
        lit.SetShaderParameter("lead",lampLead);
        lit.SetShaderParameter("clock",timer);
        return jump?1:dt;
    }
    // Parked above Neptune, the key and the terminator share the visible Sun.
    bool FlightLighting=>InFlight||leg==Transit.Approach||leg==Transit.Crossing&&Crossing<.46f;
    float Sunlit=>FlightLighting?Math.Clamp((float)HomeRange/TravelSun.Length(),.115f,1):PortalView?.48f:1f;
    void OrbitLight(float interior){
        float direct=Sunlit;
        key.LookAt(FlightLighting?-TravelSun.Normalized():PortalView?new V(.46f,-.83f,.45f):-SolDirection);
        key.LightColor=new Color("ffa765").Lerp(new Color("ffe2c3"),direct);
        key.LightEnergy=(.058f+direct*(outside?3.35f:2.264f))*(1-interior)+.021f*interior;
        exteriorLight.LightEnergy=.173f+.29f*direct;
        bounce.LightColor=new Color("7fafff").Lerp(new Color("adcbff"),direct);
    }
    // The tips of the illuminated floor inserts sit behind a replaceable
    // slotted visor. The lamp itself casts across the floor, clear of its shroud.
    void StepLight(V source,V axis,V normal){
        V up=axis.Cross(-normal);
        if(up.Y<0)up=-up;
        for(int i=-1;i<=1;i++){
            V p=source+normal*.016f+up*(.028f*i);
            Beam(p-axis*.125f,p+axis*.125f,.032f,.005f,Bronze,up);
        }
        V flange=source+up*.068f+normal*.011f;
        Beam(flange-axis*.164f,flange+axis*.164f,.052f,.019f,Iron,up);
        var sensor=source+axis*.175f;
        Disc(sensor,normal,.021f,.019f,Black);
        Disc(sensor+normal*.012f,normal,.012f,.009f,Steel);
        Disc(sensor+normal*.018f,normal,.008f,.006f,Ink);
        Light(source+normal*.207f+Y*.132f,Lamp,2.342f,2.89f);
        var light=bulbs[^1].l;
        light.LightSize=.082f;light.LightSpecular=.228f;light.OmniAttenuation=1.16f;
        light.LightColor=new Color("ffd49c");
        stepLights.Add(light);
    }
    readonly List<(Pocket bay,SpotLight3D spot)> taskSpots=new();
    // A yoke under the workstation hood turns with its actual carriage.
    void ToolLamp(Pocket bay){
        string id=bay.Id;
        V pivot=new(.318f,2.429f,2.186f);
        Round(new(.318f,2.666f,2.227f),new(.429f,.061f,.241f),.022f,Plate);
        foreach(var s in sides){
            V p=pivot+X*s*.122f;
            Beam(p,p+new V(0,.229f,.054f),.033f,.057f,Steel,X);
            Disc(p,X,.048f,.052f,Iron);
            Socket(p+X*s*.027f,X*s,.022f);
        }
        Loom(new(.443f,2.654f,2.288f),new(.487f,2.478f,2.554f),new(.168f,2.472f,2.521f),pivot,Z,.012f,Black);
        Animate(pivot,t=>{
            float slide=Smooth(carriages[id].rail);
            float sweep=id=="forge"?formed:id=="scrap"?recovered:id=="crawler"?patch:Value(id);
            var p=new V(-.346f,-1.173f,.61f-.226f*slide-.31f*sweep);
            return Spin(rx(Atan2(-p.Z,-p.Y))*rz(Atan2(p.X,p.Length())));
        },()=>{
            Disc(V.Zero,X,.028f,.251f,Bronze);
            Disc(V.Zero,Y,.096f,.149f,Black);
            for(int k=0;k<5;k++)Disc(Y*(.073f-.019f*k),Y,.103f,.01f,Plate);
            Disc(-Y*.07f,Y,.112f,.086f,Iron);
            Disc(-Y*.105f,Y,.114f,.022f,Bronze);
            Disc(-Y*.119f,Y,.108f,.011f,Black);
            Disc(-Y*.126f,Y,.084f,.008f,Lamp);
            Race(-Y*.132f,Y,.097f,.015f,.014f,Tin,36);
            for(int k=-2;k<=2;k++)B(0,-.133f,.029f*k,.135f-.013f*Abs(k),.011f,.004f,Steel);
            var light=new SpotLight3D{
                Position=-Y*.144f,Rotation=new(-pi*.5f,0,0),LightEnergy=0,LightColor=new Color("ffd4a1"),
                SpotAngle=31,SpotRange=2.35f,SpotAttenuation=1.12f,SpotAngleAttenuation=.97f,
                LightSize=.071f,LightSpecular=.48f,ShadowBias=.022f,ShadowNormalBias=.46f,ShadowBlur=1.14f,
                LightCullMask=1,Visible=false
            };
            host.AddChild(light);taskSpots.Add((bay,light));
        });
    }
    void BenchExposure(V eye){
        foreach(var (bay,spot) in taskSpots){
            float near=outside?0:Smooth(1-eye.DistanceSquaredTo(bay.World(0,2.12f)+Y*1.38f)/19f);
            float work=Max(Value(bay.Id),Smooth(carriages[bay.Id].rail));
            spot.Visible=near>.005f;
            if(!spot.Visible)continue;
            spot.ShadowEnabled=!economy;
            spot.LightEnergy=energy*(1.89f+1.39f*work)*near;
            spot.LightColor=new Color("ffcd94").Lerp(new Color("dce9ff"),work);
        }
    }
    // Narrow, occluded shafts come through the two exposed observation cuts.
    readonly List<(SpotLight3D light,V mount,int side)> windows=new();
    void WindowWash(V centre,int side){
        V mount=new V(27.38f*side,centre.Y+2.65f,centre.Z-1.043f);
        var spot=new SpotLight3D{LightColor=new Color("93bcff"),LightSpecular=.39f,LightSize=.073f,
            SpotAngle=28,SpotRange=7.36f,SpotAttenuation=.89f,SpotAngleAttenuation=.657f,ShadowNormalBias=.59f,
            ShadowBias=.023f,Visible=false};
        AddChild(spot);windows.Add((spot,mount,side));
    }
    void CastWindows(V eye){
        foreach(var (lamp,mount,sign) in windows){
            float near=outside?0:Smooth(1-eye.DistanceSquaredTo(mount)/165);
            lamp.Visible=near>.01f;
            if(!lamp.Visible)continue;
            lamp.ShadowEnabled=!economy;
            lamp.LightEnergy=near*(1.75f+7.24f*Sunlit);
            lamp.Position=mount+Z*(1.38f*Sin(.174f*timer));
            lamp.LookAt(mount+new V(-3.957f*sign,-2.252f,1.268f));
        }
    }
}
