using Godot;
using System.Collections.Generic;
using static Godot.Mathf;

namespace Ascension.Visuals;

// One batched hard-surface mesh per room and state. UV.x carries the material channel.
internal sealed class IsoFabric
{
    private readonly List<Vector3> vertices = new(), normals = new();
    private readonly List<Color> colors = new();
    private readonly List<Vector2> channels = new();
    private readonly List<int> indices = new();
    public static Vector3 P(float x, float z, float h = 0) => new(x,h,z);
    public static Vector3 V(float a, float r, float y=0) => new(Cos(a)*r,y,Sin(a)*r);
    public static readonly Vector3 U = Vector3.Up, X = Vector3.Right, Z = Vector3.Back;

    private void Add(Vector3 p, Vector3 n, Color c, float channel)
    {
        vertices.Add(p);
        normals.Add(n);
        colors.Add(c);
        channels.Add(new(channel,0));
    }

    public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,float m=0)
    {
        var n = (b-a).Cross(c-a).Normalized();
        int i = vertices.Count;
        Add(a,n,color,m); Add(b,n,color,m); Add(c,n,color,m); Add(d,n,color,m);
        indices.Add(i); indices.Add(i+2); indices.Add(i+1);
        indices.Add(i); indices.Add(i+3); indices.Add(i+2);
    }

    public void Box(Vector3 p,float w,float h,float depth,Color c,float m=0,float angle=0)
    {
        var x=V(angle,w/2); var z=V(angle+Pi/2,depth/2); var y=U*h/2;
        Face(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z,c,m);
        Face(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,c,m);
        Face(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,c,m);
        Face(p+x-y-z,p-x-y-z,p-x+y-z,p+x+y-z,c,m);
        Face(p+x-y+z,p+x-y-z,p+x+y-z,p+x+y+z,c,m);
        Face(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,c,m);
    }

    public void Rod(Vector3 a,Vector3 b,float r,Color color,float m=0,int sides=10,float taper=1)
    {
        var v=(b-a).Normalized();
        var x=v.Cross(Abs(v.Y)>.96f ? X : U).Normalized()*r;
        var z=x.Cross(v);
        Vector3 last=x;
        for(int i=1;i<=sides;i++)
        {
            float t=i*Tau/sides;
            var next=x*Cos(t)+z*Sin(t);
            Face(a+last,b+last*taper,b+next*taper,a+next,color,m);
            Face(b,b+next*taper,b+last*taper,b,color,m);
            Face(a,a+last,a+next,a,color,m);
            last=next;
        }
    }

    public void Drum(Vector3 p,float r,float h,Color c,float m=0,int n=48,float taper=1) =>
        Rod(p,p+U*h,r,c,m,n,taper);

    public void Ring(Vector3 p,float r,float width,Color c,float m=0,float tilt=0,float yaw=0,
                     float start=0,float sweep=Tau,int n=64)
    {
        Vector3 Point(float t,float radius) => p + V(yaw,radius*Cos(t))
            + (V(yaw+Pi/2,Cos(tilt))+U*Sin(tilt))*(radius*Sin(t));
        for(int i=0;i<n;i++)
        {
            var a=start+sweep*i/n; var b=start+sweep*(i+1)/n;
            Face(Point(a,r-width/2),Point(b,r-width/2),Point(b,r+width/2),Point(a,r+width/2),c,m);
        }
    }

    public void Orb(Vector3 p,Vector3 size,Color color,float m=0,int n=16)
    {
        for(int j=0;j<n/2;j++)
        {
            float a=j*Tau/n-Pi/2,b=(j+1)*Tau/n-Pi/2;
            Vector3 At(float t,float phi) => p+V(t,Cos(phi),Sin(phi))*size;
            for(int i=0;i<n;i++)
            {
                float t=i*Tau/n,s=(i+1)*Tau/n;
                Face(At(t,a),At(t,b),At(s,b),At(s,a),color,m);
            }
        }
    }

    public MeshInstance3D Bake(Node3D parent,Material material,string name)
    {
        var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=channels.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        var node=new MeshInstance3D { Mesh=mesh,MaterialOverride=material,Name=name };
        parent.AddChild(node);
        return node;
    }
}
