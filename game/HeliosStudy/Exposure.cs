public partial class Helios {
    OmniLight3D carry;
    DirectionalLight3D bounce;
    record Fixture(OmniLight3D Lamp,V At,float Watts,bool Room,bool Reading);
    Fixture[] fixtures;
    void Fixtures(){
        carry=new OmniLight3D{
            LightColor=new Color("ffd6a5"),LightEnergy=0,LightSpecular=.37f,
            OmniRange=4.88f,OmniAttenuation=1.26f,LightSize=.197f,
            ShadowEnabled=true,ShadowBias=.037f,ShadowNormalBias=.59f,ShadowBlur=1.19f
        };
        carry.LightCullMask=1;
        AddChild(carry);
        camera.AddChild(new OmniLight3D{Position=new(-.136f,.093f,-.29f),LightColor=new Color("ffe1c4"),
            LightEnergy=.142f,OmniRange=1.13f,LightSpecular=.109f,LightCullMask=2,LightSize=.14f});
        fixtures=bulbs.Select(x=>{
            x.l.LightCullMask=1;
            var p=x.l.GlobalPosition;
            return new Fixture(x.l,p,x.value,p.X< -18.1f&&p.Z>41.77f&&p.Z<50.6f,berthLights.Contains(x.l));
        }).ToArray();
    }
    void Exposure(V eye,float home){
        float interior=outside?0:Smooth((eye.Z-14.5f)*.42f);
        float dt=TrackLight();
        OrbitLight(interior);
        if(!outside)key.LightEnergy*=energy;
        bounce.LightEnergy=(.146f+.051f*Sunlit)*(1-interior)+.012f*interior+.084f*home;
        carry.Position=feet+Y*1.32f+lampLead*.174f;
        carry.LightEnergy=.413f*interior*(1-home)*energy*(InsideBay(feet,out _)?.29f:1);
        carry.Visible=carry.LightEnergy>.004f;
        carry.ShadowEnabled=!economy;
        environment.AmbientLightEnergy=outside?.42f+.19f*Sunlit:Mathf.Lerp(.132f+.047f*Sunlit,(.052f+.141f*home)*(1-.47f*bedDim),interior)*energy;
        var core=feet+Y*1.16f;
        var focus=core+lampLead;
        foreach(var lamp in fixtures){
            float weight=1;
            bool ankle=stepLights.Contains(lamp.Lamp);
            if(lamp.Room){
                weight=lamp.Reading?1-.903f*bedDim:.81f-.349f*bedDim;
                if(lamp.At.X< -24f)weight*=1-.886f*Value("cabin");
            }else if(lamp.At.Z>15.8f){
                float d2=Min(core.DistanceSquaredTo(lamp.At),focus.DistanceSquaredTo(lamp.At));
                float near=Smooth(1-d2/(ankle?31f:35f));
                weight=outside?.12f:ankle?.039f+1.07f*near:lamp.Lamp.ShadowEnabled?.016f+.86f*near:.036f+.579f*near;
                if(ankle){
                    bool shade=!economy&&!outside&&d2<6.36f;
                    if(lamp.Lamp.ShadowEnabled!=shade)lamp.Lamp.ShadowEnabled=shade;
                }
            }
            float next=energy*lamp.Watts*weight;
            float current=lamp.Lamp.LightEnergy;
            if(Abs(current-next)>.0009f){
                float fade=dt>=1||lamp.Room||lamp.At.Z<15.8f?1:1-Exp(-dt*(next>current?9.1f:2.68f));
                lamp.Lamp.LightEnergy=Mathf.Lerp(current,next,fade);
            }
        }
        BenchExposure(eye);CastWindows(eye);RelayExposure(eye);
        foreach(var (lamp,id) in indicators)
            lamp.LightEnergy=energy*(.014f+.764f*Value(id))*Smooth(1-eye.DistanceSquaredTo(lamp.GlobalPosition)/84);
    }
}
