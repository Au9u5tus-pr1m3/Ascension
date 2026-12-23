public partial class Helios {
    // Cabin parts share one indexed mesh per rigid assembly. Coordinates in metres.
    const int SewnLeather=38, Cocoa=39, Ecru=40, Weave=41, Flax=42, Walnut=43, Saddle=44, Rug=45, Deck=46, Nubuck=47, Brass=48, Stitch=49;
    static readonly Color[] finishes=new[]{"472f22","33231a","d1c3af","775341","827060","4a301f","75452b","90725e","3b3836","634335","97714b","c79564"}.Select(s=>new Color(s)).ToArray();
    readonly List<V> cv=new(),cn=new();
    readonly List<P> cu=new();
    readonly List<Color> cc=new();
    readonly List<int> ci=new();
    ShaderMaterial cabinFinish;
    void CommitCabin(){
        if(cv.Count==0)return;
        Godot.Collections.Array arrays=new();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=cv.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=cn.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=cc.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=cu.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=ci.ToArray();
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        host.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=cabinFinish});
        polys+=ci.Count/3;cv.Clear();cn.Clear();cu.Clear();cc.Clear();ci.Clear();
    }
    void CV(V v,V n,int m,float tint=1){
        cv.Add(frame*v);cn.Add((frame.Basis*n).Normalized());
        Color c=m>=38?finishes[m-38]:palette[m];
        cc.Add(new Color(c.R*tint,c.G*tint,c.B*tint));cu.Add(new P(m,tint));
    }
    void Index(int a,int b,int c,bool reverse=false){
        ci.Add(a);ci.Add(reverse?b:c);ci.Add(reverse?c:b);
    }
    void Patch(int nx,int ny,Func<int,int,V> f,int m,bool flip=false,float tint=1){
        int start=cv.Count;
        for(int j=0;j<=ny;j++)for(int i=0;i<=nx;i++){
            V p=f(i,j);
            V u=f(Math.Min(nx,i+1),j)-f(Math.Max(0,i-1),j);
            V v=f(i,Math.Min(ny,j+1))-f(i,Math.Max(j-1,0));
            V n=u.Cross(v).Normalized();
            CV(p,flip?-n:n,m,tint);
            if(i*j==0)continue;
            int d=start+j*(nx+1)+i,a=d-nx-2;
            Index(a,a+1,d,flip);Index(a,d,d-1,flip);
        }
    }
    // Radius is in physical units so a thin, long trim retains a constant fillet.
    void Round(V p,V size,float radius,int m,Basis? rot=null,int steps=3,float tint=1){
        V h=size*.5f;
        float r=Min(radius,Min(h.X,Min(h.Y,h.Z))*.995f);
        var b=rot??Basis.Identity;
        V[] ax={X,Y,Z};
        float Edge(int i,float a)=>i<=steps?-a+r*i/steps:a-r*(steps*2+1-i)/steps;
        for(int k=0;k<3;k++)foreach(int sign in sides){
            int u=(k+1)%3,v=(k+2)%3,n=2*steps+1;
            for(int j=0;j<=n;j++)for(int i=0;i<=n;i++){
                V q=ax[k]*(sign*h[k])+ax[u]*Edge(i,h[u])+ax[v]*Edge(j,h[v]);
                V centre=q.Clamp(-h+S(r),h-S(r)),normal=(q-centre).Normalized();
                int d=cv.Count,a=d-n-2;CV(p+b*(centre+normal*r),b*normal,m,tint);
                if(i*j==0)continue;
                Index(a,a+1,d,sign<0);Index(a,d,d-1,sign<0);
            }
        }
    }
    static float Power(float v,float exponent)=>Sign(v)*Pow(Abs(v),exponent);
    // Continuous soft surface with curved shoulders, pinched seams and pressure folds.
    void Cushion(V p,V size,float exponent,int m,Basis b,float wrinkle=.003f,bool piping=true){
        V F(float a,float phi){
            float u=Power(Cos(a),exponent),v=Power(Sin(a),exponent);
            float fy=Power(Sin(phi),exponent),q=Power(Max(0,Cos(phi)),exponent);
            float f=Sin(u*17+v*8+fy*4)+.47f*Sin(v*24-u*13)+.19f*Sin(v*52+fy*7);
            float dip=1-.019f*Exp(-fy*fy*27);
            return p+b*new V(.5f*size.X*u*q*dip,.5f*size.Y*fy+wrinkle*f*q*(.3f+.7f*Abs(fy)),.5f*size.Z*v*q*dip);
        }
        const int nx=88,ny=42;
        float Theta(int i)=>i*Tau/nx+.00001f;
        Patch(nx,ny,(i,j)=>F(Theta(i),pi*(.999999f*j/ny-.4999995f)),m,true);
        if(!piping)return;
        for(int i=0;i<nx;i++)Rod(F(Theta(i),.00001f),F(Theta(i+1),.00001f),.003f,m==SewnLeather?Timber:m==Cocoa?Mocha:Canvas);
    }
    // Extruded contour with circular or clipped corners, in its local XY plane.
    void Rim(V centre,float width,float height,float corner,float band,float depth,int m,int n=5){
        Place(centre,()=>{
            var points=new List<P>();
            for(int k=0;k<4;k++){
                float cx=(k==0||k==3?1:-1)*(width/2-corner);
                float cy=(k<2?1:-1)*(height/2-corner);
                for(int i=0;i<=n;i++){
                    float a=(k+(float)i/n)*pi/2;
                    points.Add(new P(cx+corner*Cos(a),cy+corner*Sin(a)));
                }
            }
            V At(int i,float distance,float z){
                int k=i/(n+1);
                var p=points[i];
                float a=(k+(float)(i%(n+1))/n)*pi/2;
                return new(p.X-distance*Cos(a),p.Y-distance*Sin(a),z);
            }
            float f=Min(.014f,Min(depth*.29f,band*.33f));
            (float d,float z)[] profile={(0,-depth),(0,-f),(f,0),(band-f,0),(band,-f),(band,-depth)};
            for(int j=0;j<profile.Length-1;j++)for(int i=0;i<points.Count;i++){
                Patch(1,1,(a,b)=>At((i+a)%points.Count,profile[j+b].d,profile[j+b].z),m);
            }
        });
    }
    void PlateCut(P[] shape,float d,int m){
        var faces=Geometry2D.TriangulatePolygon(shape);
        V FlatPoint(int k,float z)=>new(shape[k].X,shape[k].Y,z);
        int start=cv.Count;
        for(int j=0;j<shape.Length;j++)CV(FlatPoint(j,0),Z,m);
        for(int j=0;j<faces.Length;j+=3)Index(start+faces[j],start+faces[j+1],start+faces[j+2]);
        for(int j=0;j<shape.Length;j++)Patch(1,1,(a,b)=>FlatPoint((j+a)%shape.Length,(b-1)*d),m);
    }
}
