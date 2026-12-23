public partial class Helios {
    static readonly V X=V.Right,Y=V.Up,Z=V.Back;
    static readonly int[] sides={-1,1};
    const float pi=PI;
    static Basis rx(float a)=>new(X,a);
    static Basis ry(float a)=>new(Y,a);
    static Basis rz(float a)=>new(Z,a);
    static float Sat(float x)=>Math.Clamp(x,0,1);
    static float Smooth(float x){x=Sat(x);return x*x*(3-2*x);}
    readonly Random pattern=new(5942);
    float Dice(float a=0,float b=1)=>a+(b-a)*pattern.NextSingle();
    const int Void=0,Black=1,Iron=2,Plate=3,Tin=4,Ivory=5,Bronze=6,Copper=7,Yellow=8,Umber=9,Canvas=10,Glass=11,
        Lamp=12,Honey=13,Blue=14,White=15,Coal=16,Trace=17,Gauge=18,Book=19,Wake=20,Plume=21,Steel=22,Ink=23,Visor=30;
    static readonly Color[] palette=new[]{"0c0e10","222326","383a3e","55565b","898b8f","ccbea7","a37749","bc7242","d38a25","643e32","af927b","82afd8","ffc38a","ff9b32","2e87fe","e5f5ff","1e1b1a","ffbd72","ffb354","8697b0","b4deff","3b8fff","999899","142038","ffc27d","ffae60","ff9f5a","f8c899","f3b869","ffcd8a","9fc0ef","68422d","904931","ddc9a7","813a2b","53312b","866e62","463634"}.Select(x=>new Color(x)).ToArray();
    readonly Dictionary<(int,int),List<(T,int)>> bins=new();
    readonly Mesh[] units=new Mesh[7];
    ShaderMaterial metal,lit,glaze,jet,worldMap;
    ImageTexture dust;
    Node3D host;
    T frame=T.Identity;
    int count,polys;
    readonly List<(Node3D node,V origin,float range)> chunks=new();
    readonly List<(OmniLight3D light,string id)> indicators=new();
    readonly List<(OmniLight3D l,float value)> bulbs=new();
    readonly List<(Node3D n,T pose,Func<float,T> motion)> moving=new();
    static V S(float s)=>V.One*s;
    // Six flats, quarter-round edges and blended spherical octants. All moving and
    // static parts share the same indexed template. Alloy scales the radius in metres.
    static Mesh Fillet(){
        var mesh=new SurfaceTool();mesh.Begin(Mesh.PrimitiveType.Triangles);
        mesh.SetUV(new(2,0));
        void Point(V corner,V direction){
            V n=direction.Normalized();
            mesh.SetNormal(n);mesh.AddVertex(corner*.439f+n*.061f);
        }
        void Triangle(V a,V b,V c,V u,V v,V w){
            V x=(b-a)*.439f+(v.Normalized()-u.Normalized())*.061f;
            V y=(c-a)*.439f+(w.Normalized()-u.Normalized())*.061f;
            if(x.Cross(y).Dot(u+v+w)>0){(b,c)=(c,b);(v,w)=(w,v);}
            Point(a,u);Point(b,v);Point(c,w);
        }
        void Quad(V a,V b,V c,V d,V n,V m){
            Triangle(a,b,c,n,n,m);Triangle(c,d,a,m,m,n);
        }
        V[] dirs={X,Y,Z};
        for(int i=0;i<3;i++)foreach(int sign in sides){
            var a=dirs[i]*sign;var b=dirs[(i+1)%3];var c=dirs[(i+2)%3];
            Quad(a+b+c,a+b-c,a-b-c,a-b+c,a,a);
            foreach(int j in sides){
                var p=a+b*j+c;var q=a+b*j-c;
                Quad(p,q,q,p,a,a+b*j);Quad(p,q,q,p,a+b*j,b*j);
                if(i!=0)continue;
                foreach(int k in sides){
                    V u=a,v=b*j,w=c*k,h=u+v+w;
                    Triangle(h,h,h,u,u+v,u+w);
                    Triangle(h,h,h,v,v+w,u+v);
                    Triangle(h,h,h,w,u+w,v+w);
                    Triangle(h,h,h,u+v,v+w,u+w);
                }
            }
        }
        mesh.Index();return mesh.Commit();
    }
    static ShaderMaterial ShaderAt(string file)=>new(){Shader=GD.Load<Shader>("res://"+file+".gdshader")};
    void Foundry(){
        host=this;
        cabinFinish=ShaderAt("quarters");
        units[0]=Fillet();units[1]=new BoxMesh();
        units[2]=new CylinderMesh{TopRadius=.5f,BottomRadius=.5f,Height=1,RadialSegments=20,Rings=1};
        units[3]=new CylinderMesh{TopRadius=.5f,BottomRadius=.5f,Height=1,RadialSegments=48,Rings=1};
        units[4]=new SphereMesh{Radius=.5f,Height=1,RadialSegments=40,Rings=22};
        units[5]=new CylinderMesh{TopRadius=.5f,BottomRadius=.5f,Height=1,RadialSegments=6,Rings=1};
        units[6]=new CylinderMesh{TopRadius=.095f,BottomRadius=.5f,Height=1,RadialSegments=40,Rings=1};
        var bytes=new byte[512*512*4];pattern.NextBytes(bytes);
        using var map=Image.CreateFromData(512,512,false,Image.Format.Rgba8,bytes);
        map.GenerateMipmaps();dust=ImageTexture.CreateFromImage(map);
        metal=ShaderAt("alloy");lit=ShaderAt("diode");glaze=ShaderAt("silica");jet=ShaderAt("jet");
        metal.SetShaderParameter("noise_tex",dust);
        cabinFinish.SetShaderParameter("grain",dust);
    }
    Material Surface(int group)=>group switch{1=>lit,2=>glaze,3=>jet,_=>metal};
    static int Group(int m)=>m is Glass or Visor?2:m==Plume?3:m==FootLens||m>=24&&m<=29||m>=Lamp&&m<Steel&&m!=Coal?1:0;
    void Emit(int shape,V p,V size,int mat,Basis? axes=null){
        if(size.X<=0||size.Y<=0||size.Z<=0)throw new Exception("Nonpositive size "+size+" at "+p);
        var key=(shape,Group(mat));
        if(!bins.TryGetValue(key,out var list))bins.Add(key,list=new());
        list.Add((frame*new T((axes??Basis.Identity)*Basis.FromScale(size),p),mat));count++;
    }
    void Flush(){
        CommitCabin();
        foreach(var ((shape,g),set) in bins){
            var mm=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseCustomData=true,Mesh=units[shape],InstanceCount=set.Count};
            var data=new float[set.Count*16];int i=0;
            foreach(var (t,m) in set){
                var b=t.Basis;var o=t.Origin;var c=palette[m==FootLens?Lamp:m];
                for(int j=0;j<3;j++){data[i++]=b.X[j];data[i++]=b.Y[j];data[i++]=b.Z[j];data[i++]=o[j];}
                data[i++]=c.R;data[i++]=c.G;data[i++]=c.B;data[i++]=m+1;
            }
            mm.Buffer=data;
            host.AddChild(new MultiMeshInstance3D{Multimesh=mm,MaterialOverride=Surface(g),CastShadow=g==0?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off});
        }
        bins.Clear();
        foreach(var (mat,f) in tiles){
            f.Index();host.AddChild(new MeshInstance3D{Mesh=f.Commit(),MaterialOverride=Surface(Group(mat)),CastShadow=mat is Glass or Visor?GeometryInstance3D.ShadowCastingSetting.Off:GeometryInstance3D.ShadowCastingSetting.On});
        }
        tiles.Clear();
    }
    readonly Dictionary<int,SurfaceTool> tiles=new();
    void Face(V a,V b,V c,V d,int m){
        if(!tiles.TryGetValue(m,out var f)){f=new();f.Begin(Mesh.PrimitiveType.Triangles);tiles[m]=f;}
        void Tri(V u,V v,V w){
            var n=frame.Basis*((w-u).Cross(v-u)).Normalized();
            if(n.LengthSquared()<.5f)return;
            var color=palette[m];color.A=(m+1)/32f;
            f.SetColor(color);f.SetNormal(n);f.AddVertex(frame*u);f.AddVertex(frame*v);f.AddVertex(frame*w);polys++;
        }
        Tri(a,b,c);Tri(c,d,a);
    }
    void Section(string name,V centre,float range=0){
        Flush();host=new(){Name=name};AddChild(host);frame=T.Identity;chunks.Add((host,centre,range));
    }
    void Place(V p,Basis rot,Action draw){var last=frame;frame*=new T(rot,p);draw();frame=last;}
    void Place(V p,Action draw)=>Place(p,Basis.Identity,draw);
    void Animate(V p,Func<float,T> update,Action draw){
        Flush();var last=host;var t=frame;frame=T.Identity;
        host=new Node3D();last.AddChild(host);
        host.Transform=t*new T(Basis.Identity,p);moving.Add((host,host.Transform,update));
        draw();Flush();host=last;frame=t;
    }
    static T Shift(V v)=>new(Basis.Identity,v);
    static T Spin(Basis b)=>new(b,V.Zero);
    void Box(V p,V size,int m=Iron,Basis? b=null,bool square=false)=>Emit(square||Min(size.X,Min(size.Y,size.Z))<.018f?1:0,p,size,m,b);
    void B(float x,float y,float z,float w,float h,float d,int m=Iron,Basis? rot=null)=>Box(new(x,y,z),new(w,h,d),m,rot);
    void Ball(V p,float r,int m)=>Emit(4,p,S(2*r),m);
    static Basis Along(V v){
        var n=v.Normalized();V a=n.Cross(Abs(n.Z)<.94f?Z:X).Normalized();return new(a,n,a.Cross(n));
    }
    void Rod(V a,V b,float r,int m,int seg=0){
        var h=b-a;if(h.LengthSquared()<.0000001f)return;
        Emit(seg==6?5:seg==48||r>.177f?3:2,(a+b)*.5f,new(r*2,h.Length(),r*2),m,Along(h));
    }
    void Disc(V p,V n,float r,float len,int m,int seg=0)=>Rod(p-n*len*.5f,p+n*len*.5f,r,m,seg);
    void Beam(V a,V b,float w,float d,int m,V? ax=null){
        V v=(b-a).Normalized();if(v.LengthSquared()<.5f)return;
        V y=ax??(Abs(v.Y)<.95f?Y:Z);V u=y.Cross(v).Normalized();
        if(u.LengthSquared()<.01f)u=Along(v).X;
        Box((a+b)*.5f,new(w,d,(a-b).Length()+.004f),m,new Basis(u,v.Cross(u),v));
    }
    void Ring(V p,V n,float r,float tube,int m,int cuts=40,float start=0,float span=Tau){
        var b=Along(n);V a=p;
        for(int j=0;j<=cuts;j++){
            float angle=start+span*j/cuts;
            V q=p+r*(Cos(angle)*b.X+Sin(angle)*b.Z);
            if(j>0)Rod(a,q,tube,m);
            a=q;
        }
    }
    void Line(V a,V b,float r,int m,float pitch=1.45f){
        Rod(a,b,r,m);int n=Math.Max(1,(int)(a.DistanceTo(b)/pitch));V v=(b-a).Normalized();
        for(int j=0;j<=n;j++){
            V p=a.Lerp(b,(j+.23f)/(n+.46f));Disc(p,v,1.122f*r,.57f*r,Black);Disc(p,v,1.15f*r,.31f*r,Tin);
        }
    }
    void Curve(V a,V b,V c,V d,float r,int m,int steps=14){
        V u=a;for(int i=1;i<=steps;i++){var p=a.BezierInterpolate(b,c,d,(float)i/steps);V dl=(p-u).Normalized()*r*.084f;Rod(u-dl,p+dl,r,m);u=p;}
    }
    void Light(V p,int m,float power,float reach,bool shadow=false){
        var light=new OmniLight3D{Position=frame*p,LightColor=palette[m],LightEnergy=power*.223f,OmniRange=reach,OmniAttenuation=1.35f,
            LightSize=.038f,LightSpecular=.098f,DistanceFadeEnabled=true,DistanceFadeBegin=18,DistanceFadeLength=9,ShadowEnabled=shadow,ShadowBias=.046f};
        host.AddChild(light);bulbs.Add((light,light.LightEnergy));
    }
    void Mark(string word,V p,float size,float yaw=0,int m=Lamp){
        var label=new Label3D{Text=word,FontSize=46,PixelSize=size/46f,Modulate=palette[m],OutlineSize=0,DoubleSided=false,Shaded=false,
            Transform=frame*new T(ry(yaw),p),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        host.AddChild(label);
    }
}
