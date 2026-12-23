public partial class Helios {
    const uint Diorama=1u<<16;
    const float Pc=1700,Mpc=Pc*1e6f,Horizon=14250*Mpc;
    readonly record struct StarVolume(MeshInstance3D Node,ShaderMaterial Light,float Unit,float Start,float End,float Bright);
    readonly List<StarVolume> volumes=new();
    Node3D cosmos;
    MeshInstance3D Model(Mesh mesh,Material mat,Node3D parent=null){
        var node=new MeshInstance3D{Mesh=mesh,Layers=Diorama,MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        (parent??cosmos).AddChild(node);
        return node;
    }
    StandardMaterial3D Ink3D(Color ink,float energy=1){
        var m=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,AlbedoColor=ink};
        if(ink.A<1)m.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
        if(energy>1){m.EmissionEnabled=true;m.Emission=ink;m.EmissionEnergyMultiplier=energy-1;}
        return m;
    }
    static ArrayMesh SpaceMesh(V[] pos,Mesh.PrimitiveType type,Color[] colours=null){
        using var data=new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);data[(int)Mesh.ArrayType.Vertex]=pos;
        if(colours!=null)data[(int)Mesh.ArrayType.Color]=colours;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(type,data);return mesh;
    }
    MeshInstance3D Curve3D(int steps,Func<float,V> point,Color ink,Node3D parent=null){
        var p=new V[steps+1];
        for(int i=0;i<=steps;i++)p[i]=point(i/(float)steps);
        return Model(SpaceMesh(p,Mesh.PrimitiveType.LineStrip),Ink3D(ink),parent);
    }
    static V SkyXYZ(SkyIndex.Entry e)=>new((float)e.X,(float)e.Z,-(float)e.Y);
    void BuildVolumes(){
        // Local catalogue positions are in parsecs. The second table uses
        // megaparsecs. Generated dust, spiral arms and filaments have no IDs.
        var rng=new Random(202060);
        float R()=>rng.NextSingle();
        float G()=>R()+R()+R()-1.5f;
        V J()=>new(G(),G(),G());
        var pos=new List<V>();var ink=new List<Color>();
        void Emit(V v,Color c,float light){pos.Add(v);ink.Add(new Color(c,Sat(light)));}
        void Bake(float unit,float start,float end,float size,float gain){
            var m=ShaderAt("FirstLight/atlas");m.SetShaderParameter("size",size);
            var node=Model(SpaceMesh(pos.ToArray(),Mesh.PrimitiveType.Points,ink.ToArray()),m);
            volumes.Add(new(node,m,unit,start,end,gain));pos.Clear();ink.Clear();
        }
        Color blue=new(.21f,.46f,1),pale=new(.64f,.82f,1),warm=new(1,.62f,.27f),pink=new(.95f,.27f,.4f);
        foreach(var e in catalogue.Local)if(e.Located)
            Emit(SkyXYZ(e),e.Type is {Length:>0} t&&"KM".Contains(t[0])?warm:pale,.46f+.43f*R());
        Bake(Pc,2.28f,7.63f,5.4f,1.2f);
        foreach(var e in catalogue.Deep)if(e.Located)
            Emit(SkyXYZ(e),e.Family=="LARGE SCALE STRUCTURE"?warm:pale,.48f+.52f*R());
        Bake(Mpc,7.47f,13.92f,9,1.66f);
        // A loose barred spiral and its thick disc, in Sun-centred coordinates.
        // Stagger star formation along each arm. Leave dark lanes and
        // asymmetry between stellar nurseries and older, warmer stars.
        float Arm(float u,int j){
            float bar=(j%2)*.18f+Sin(j*4.58f)*.06f;
            return j*pi*.5f+Log(1+u*10.4f)*3.72f+bar+.058f*Sin(22*u+j*5.6f)+.016f*Sin(72*u+j*3.7f);
        }
        for(int i=0;i<92000;i++){
            float u=R(),r=14800*Pow(u,.91f);
            int j=i%4;
            float theta=Arm(u,j)+G()*(i%3==0?2.6f:.18f+.37f*R());
            float spread=525+198*Sin(13*u)+180*j;
            float lane=.35f+.65f*Smooth((Sin(u*37+j)+Cos(u*87-j*.6f)+1)*.45f);
            V v=new V(8200+Cos(theta)*r,G()*spread,Sin(theta)*r)+J()*(193+u*440);
            Color c=warm.Lerp(blue,Smooth((u-.04f)*2.5f)).Lerp(pale,R()*.49f);
            if(i%39==0)c=pink;
            Emit(v,c,lane*(.063f+.48f*Pow(R(),5))*(1-Smooth((u-.73f)*3.65f)));
        }
        for(int i=0;i<390;i++){
            float u=.1f+R()*.79f,r=u*14800;
            float theta=Arm(u,i%4)+G()*.23f;
            V knot=new V(8200+Cos(theta)*r,G()*660,Sin(theta)*r);
            var colour=i%7==0?pink:blue.Lerp(pale,R());
            int n=rng.Next(9,58);
            for(int k=0;k<n;k++)Emit(knot+J()*(96+R()*305),colour,.04f+.25f*R());
        }
        for(int i=0;i<9000;i++){
            V k=J()*new V(2580,1080,1130);
            Emit(X*8200+ry(-.4f)*k,warm.Lerp(pale,R()*.54f),.1f+R()*.26f);
        }
        Bake(Pc,4.36f,8.64f,6.4f,.48f);
        for(int i=0;i<13000;i++){
            float u=R(),r=u*13400;
            float a=Arm(r/14800,i%4)+G()*.38f;
            Emit(new V(8200+Cos(a)*r,G()*445,Sin(a)*r),warm.Lerp(blue,Smooth((u-.08f)*2.8f)),.12f+.42f*R());
        }
        Bake(Pc,5.76f,8.57f,32,.038f);
        // Multiscale filaments join seeded knots in 3D, fading together
        // across the Local Group, the superclusters and the outer survey.
        foreach(float radius in new[]{8f,160f,2350f,14250f}){
            bool shell=radius>10000;
            var knots=new List<V>{V.Zero};
            int n=shell?1440:390;
            while(knots.Count<n){
                V p=new V(R()*2-1,R()*2-1,R()*2-1);
                if(p.LengthSquared()<1)knots.Add(p);
            }
            for(int i=0;i<n;i++){
                V a=knots[i];
                int nearest=-1,second=-1;float da=100,db=100;
                for(int j=0;j<n;j++)if(j!=i){
                    float d=knots[j].DistanceSquaredTo(a);
                    if(d<da){second=nearest;db=da;nearest=j;da=d;}
                    else if(d<db){second=j;db=d;}
                }
                for(int h=0;h<2;h++){
                    V b=knots[h==0?nearest:second],arc=J()*.027f;
                    Color c=R()<.23f?warm:blue.Lerp(pale,R()*.66f);
                    for(int j=0;j<(shell?25:18);j++){
                        float t=Pow(R(),1.85f);
                        V q=a.Lerp(b,t)+arc*Sin(pi*t)+J()*(.005f+.013f*R());
                        if(q.LengthSquared()<=1)Emit(q,c,.044f+.54f*Pow(R(),2.3f));
                    }
                }
            }
            float level=Log10(radius*Mpc);
            Bake(radius*Mpc,level-2.5f,shell?15.5f:level+1.16f,shell?5.8f:7.5f,shell?.41f:.63f);
        }
        horizon=new Node3D();cosmos.AddChild(horizon);
        for(int i=0;i<9;i++){
            float angle=i*pi/9;
            Curve3D(256,t=>ry(angle)*(X*Cos(t*Tau)+Y*Sin(t*Tau)),new("508bb32d"),horizon);
        }
        for(int i=-4;i<=4;i++){
            float h=i*.205f;
            Curve3D(256,t=>Y*h+ry(t*Tau)*X*Sqrt(1-h*h),new("508bb32d"),horizon);
        }
    }
    Node3D horizon;
    void PlaceVolumes(){
        foreach(var cloud in volumes){
            float f=Smooth((chartLevel-cloud.Start)*1.6f)*Smooth((cloud.End-chartLevel)*1.8f);
            cloud.Node.Visible=f>.002f;
            if(!cloud.Node.Visible)continue;
            cloud.Node.Position=solOrigin;cloud.Node.Scale=V.One*(cloud.Unit*mapScale);
            cloud.Light.SetShaderParameter("gain",cloud.Bright*f);
        }
        horizon.Visible=chartLevel>12.36f;
        if(horizon.Visible){horizon.Position=solOrigin;horizon.Scale=V.One*(Horizon*mapScale);}
    }
}
