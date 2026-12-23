public partial class Helios {
    sealed class Relay {
        public V centre,target;
        public SpotLight3D beam;
        public float focus;
    }
    readonly List<Relay> relays=new();
    void SteerRelays(float dt){
        foreach(var lens in relays){
            V delta=feet-lens.centre;
            float wake=outside?0:Smooth(1-delta.LengthSquared()/36);
            lens.focus=proof?wake:Mathf.Lerp(lens.focus,wake,1-Exp(-dt*4.52f));
            V target=Flat(delta+lampLead).LimitLength(1.464f);
            if(route!=null&&delta.LengthSquared()<10.5f){
                // Light the outgoing threshold while guiding Noah through a fork.
                foreach(var point in route){
                    var offset=Flat(point-lens.centre);
                    if(offset.Length()<1.56f)continue;
                    target=offset.LimitLength(2.09f);break;
                }
            }
            var idle=new V(.321f*Sin(.592f*timer+lens.centre.Z),0,.427f*Cos(.373f*timer+lens.centre.X));
            var aim=idle.Lerp(target,lens.focus);
            lens.target=proof?aim:lens.target.Lerp(aim,1-Exp(-dt*3.56f));
        }
    }
    void RelayExposure(V eye){
        foreach(var lens in relays){
            var beam=lens.beam;
            beam.Visible=!outside&&eye.DistanceSquaredTo(lens.centre)<92;
            if(!beam.Visible)continue;
            beam.ShadowEnabled=!economy;
            beam.LightEnergy=energy*(.42f+3.27f*lens.focus);
            beam.LightColor=new Color("ffba73").Lerp(new Color("b5ddff"),route==null?0:lens.focus);
        }
    }
    void JunctionEye(V p){
        var lens=new Relay{centre=p};relays.Add(lens);
        // Concentric races, damped carrier and recessed glass sit inside the
        // existing pressure collar. The light and its baffles share the aim.
        V at=2.548f*Y;
        Disc(at,Y,.426f,.079f,Plate,48);
        Disc(at-Y*.037f,Y,.359f,.056f,Black,48);
        Race(at-.064f*Y,Y,.339f,.038f,.023f,Bronze,48);
        Race(at-.058f*Y,Y,.416f,.063f,.031f,Iron,48);
        for(int j=0;j<12;j++){
            var q=ry(j*Tau/12);
            Socket(at-.051f*Y+q*Z*.382f,-Y,.018f);
            if(j%3==0)Box(at+q*Z*.565f,new(.104f,.063f,.244f),Steel,q);
            else Box(at+q*Z*.632f,new(.034f,.023f,.147f),Plate,q);
        }
        Animate(at-Y*.104f,t=>Spin(Basis.LookingAt(lens.target-Y*2.441f,Z)),()=>{
            Ball(V.Zero,.179f,Iron);
            for(int i=0;i<5;i++)Disc(-Z*(.079f+i*.019f),Z,.169f-.006f*i,.014f,i==2?Bronze:Steel,48);
            Disc(-Z*.164f,Z,.148f,.037f,Black,48);
            Disc(-Z*.186f,Z,.12f,.009f,Ink,48);
            Race(-Z*.194f,Z,.12f,.027f,.011f,Tin,48);
            Race(-Z*.196f,Z,.077f,.017f,.012f,Bronze,48);
            for(int j=0;j<9;j++){
                var b=rz(j*Tau/9);
                Box(-Z*.196f+b*Y*.097f,new(.053f,.021f,.012f),Plate,b*rz(.302f));
            }
            Disc(-Z*.199f,Z,.057f,.013f,Lamp,48);
            Disc(-Z*.207f,Z,.038f,.016f,Ink,48);
            Ball(-Z*.211f,.024f,Steel);
            foreach(int s in sides){
                Disc(.185f*s*X,X,.071f,.052f,Black);
                Socket(.214f*s*X,s*X,.036f);
            }
            lens.beam=new SpotLight3D{LightEnergy=0,Position=-Z*.244f,SpotAngle=27.8f,
                SpotAngleAttenuation=1.04f,SpotRange=3.68f,SpotAttenuation=1,LightSize=.089f,
                LightSpecular=.374f,ShadowBias=.022f,ShadowNormalBias=.46f,Visible=false};
            host.AddChild(lens.beam);
        });
    }
}
