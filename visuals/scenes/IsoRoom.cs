using Godot;
using System;
using System.Collections.Generic;
using static Godot.Mathf;
using static Ascension.Visuals.IsoFabric;

namespace Ascension.Visuals;

internal sealed class IsoRoom
{
    public readonly string Id, Title;
    public readonly Rect2 Floor;
    public readonly List<Vector3> Obstacles = new();
    public readonly Node3D Root = new();
    public readonly ShaderMaterial Surface;
    public readonly Vector2 Door;
    public readonly float Frame;
    public readonly Vector2 Spawn;
    public readonly List<Node3D> Life = new();
    private readonly IsoFabric f = new(), wreck = new();
    private readonly float w,d;
    private readonly Color accent;
    private readonly Random rng;
    private readonly MeshInstance3D? damage;
    private static readonly Color ink=new("101627"), steel=new("485974"), porcelain=new("dcd7c9"),
        brass=new("ce8a45"), dark=new("242c41"), amber=new("ffb458"), frost=new("bceaff"),
        archive=new("4efbd6"), red=new("fa4823");
    private float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);

    public IsoRoom(Node3D parent,string id,string title,Rect2 rect,Vector2 door,Shader shader,int seed)
    {
        Id=id; Title=title; Floor=rect; Door=door;
        w=rect.Size.X/2; d=rect.Size.Y/2;
        rng=new Random(seed);
        var c=rect.GetCenter();
        Root.Name=id;
        Root.Position=P(c.X,c.Y);
        parent.AddChild(Root);
        accent=new Color(id switch {
            "grove"=>"67cedf","brain"=>"ef91ae","lab-prop"=>"ffa350","lab-def"=>"ff7946",
            "lab-mind"=>"b69aff","xeno"=>"e077ba","lab-con"=>"90a5ff","prep"=>"ffaa54",
            "dna"=>"5ce0cc","instr"=>"ffca72","specimen"=>"fc996a","wing"=>"ffda8e",
            "cradle"=>"76daff","biovault"=>"85bcff","cold"=>"c6edff",_=>"69d8ff" });
        Frame=id=="spine"?32:(w+d)*.82f+(id=="grove"?27:13);
        Spawn=c+new Vector2(0,d*.64f);
        Surface=new ShaderMaterial{ Shader=shader };
        Surface.SetShaderParameter("bounds",new Vector4(c.X,c.Y,w,d));
        Surface.SetShaderParameter("tint",new Vector3(accent.R,accent.G,accent.B));
        if(id=="spine") Spine();
        else
        {
            Shell();
            ServiceDeck();
            Interior();
            Scars();
            damage=wreck.Bake(Root,Surface,"Repair");
        }
        var wells=new Vector3[20];
        for(int i=0;i<Obstacles.Count;i++) wells[i]=Obstacles[i];
        Surface.SetShaderParameter("wells",wells);
        Surface.SetShaderParameter("count",Obstacles.Count);
        f.Bake(Root,Surface,"Interior");
        State(0);
    }

    public void State(int mode)
    {
        Surface.SetShaderParameter("mode",mode);
        if(damage!=null) damage.Visible=mode==3;
        foreach(var tree in Life) tree.Visible=mode==4;
    }

    public bool Clear(Vector2 point)
    {
        var p=point-Floor.GetCenter();
        foreach(var o in Obstacles)
            if(p.DistanceTo(new Vector2(o.X,o.Y))<o.Z+.38f) return false;
        return true;
    }

    private void Shell()
    {
        bool grove=Id=="grove";
        float H=grove?16:7;
        f.Box(-U*1.5f,w*2+1,2.5f,d*2+1,ink);
        f.Box(-U*.19f,w*2,.38f,d*2,Id switch {
            "grove"=>new Color("364860"),"cold"=>new Color("9bb3c5"),
            "prep" or "instr"=>new Color("756262"),_=>new Color("687489")},1);
        // The two camera-facing walls are cut down to the sill.
        for(int side=0;side<4;side++)
        {
            bool alongX=side%2==0, rear=side<2;
            var axis=alongX?X:Z;
            var inward=(alongX?Z:X)*(rear?1:-1);
            float span=alongX?w:d;
            var origin=-inward*(alongX?d:w);
            void Slab(float t,float h,float offset,float len,float height,float depth,Color col,float m=0) =>
                f.Box(origin+axis*t+U*h+inward*offset,alongX?len:depth,height,alongX?depth:len,col,m);
            int n=Max(3,RoundToInt(span*2/4.6f));
            float step=2*span/n;
            bool entry=(side==0 && Floor.Position.Y>0)||(side==2 && Floor.Position.Y<0 && !grove)
                || (side==1 && grove)||(side==2 && Id=="cold");
            float gate=grove?-4:0;
            for(int i=0;i<n;i++)
            {
                float t=-span+step*(i+.5f);
                Slab(t,-1.6f,-.36f,step-.09f,2.55f,1.3f,steel);
                Slab(t,-1.5f,-1.04f,step-.5f,1.6f,.11f,ink);
                Slab(t,-1.46f,-1.13f,step*.64f,.1f,.1f,brass);
                for(int j=-1;j<=1;j++)
                    Slab(t+j*.34f,-1.6f,-1.21f,.12f,.96f,.13f,steel);
                if(entry && Abs(t-gate)<2.8f+step*.5f) continue;
                Slab(t,.055f,1.65f,step-.08f,.06f,.22f,ink);
                Slab(t,.094f,1.65f,step*.72f,.03f,.058f,accent,2);
                if(!rear)
                {
                    Slab(t,.14f,0,step-.08f,.32f,.62f,steel);
                    Slab(t,.34f,0,step-.18f,.08f,.4f,porcelain);
                    continue;
                }
                bool window=grove || (i%4==1 && Id!="cold");
                Slab(t,.64f,0,step,1.3f,.82f,ink);
                if(!window)
                {
                    Slab(t,H*.48f,-.15f,step,H,.58f,dark);
                    Slab(t,H*.54f,.22f,step-.57f,H*.75f,.26f,steel);
                    Slab(t,H*.54f,.39f,step-.83f,H*.68f,.1f,ink);
                    for(int j=0;j<7;j++)
                        Slab(t,H*.27f+j*.31f,.52f,step-1.24f,.14f,.22f,j==5?brass:dark);
                    Slab(t,H*.76f,.5f,step-.98f,.66f,.14f,porcelain);
                }
                else
                {
                    for(int j=1;j<5;j++) Slab(t,H*j/5,0,step,.045f,.05f,steel);
                    Slab(t,1.35f,0,step,.09f,.29f,accent,2);
                }
                Slab(t,H,0,step-.08f,.67f,1.35f,porcelain);
                Slab(t,H-.45f,.36f,step-.14f,.33f,1.1f,ink);
                Slab(t,H-.68f,.8f,step*.78f,.135f,.13f,frost,3);
                float a=t-step/2;
                Slab(a,H/2,.35f,.52f,H,1.82f,dark);
                Slab(a,H*.55f,1.3f,.33f,H*.83f,.2f,brass);
                Slab(a,H*.58f,1.43f,.085f,H*.58f,.08f,amber,3);
                var foot=origin+axis*a+inward*1.15f;
                f.Rod(foot+U*(H-2),foot+U*H+inward*2,.24f,steel,0,6);
                Slab(a,1,.8f,.95f,2,1.5f,porcelain);
            }
            if(entry)
            {
                foreach(int s in new[]{-1,1})
                {
                    Slab(gate+s*3,2.4f,.3f,.55f,4.8f,1.28f,porcelain);
                    Slab(gate+s*2.66f,2.5f,.7f,.14f,4.5f,.42f,accent,2);
                }
                Slab(gate,4.9f,.4f,6.6f,.44f,1.1f,brass);
                Slab(gate,.04f,.6f,5.5f,.06f,1.1f,dark);
                for(int j=-5;j<=5;j++) Slab(gate+j*.47f,.08f,.6f,.22f,.04f,.88f,amber);
            }
        }
    }

    private void ServiceDeck()
    {
        // Inlaid runners follow the circulation lane, with flush service hatches.
        for(int i=0;i<4;i++)
        {
            var axis=i%2==0?X:Z;
            var inward=(i%2==0?Z:X)*(i<2?1:-1);
            float extent=i%2==0?w:d;
            float offset=i%2==0?d:w;
            float yaw=i%2*Pi/2;
            var p=-inward*(offset-2.8f);
            f.Box(p+U*.01f,2*extent-5.6f,.018f,1.08f,ink,0,yaw);
            for(int j=-1;j<=1;j+=2)
                f.Box(p+inward*.58f*j+U*.024f,2*extent-5.6f,.025f,.066f,brass,0,yaw);
            for(float t=3.4f-extent;t<extent-3.4f;t+=.46f)
            {
                var a=p+axis*t;
                f.Box(a+U*.023f,.26f,.03f,.84f,steel,0,yaw);
            }
            for(float t=5-extent;t<extent-5;t+=6.4f)
            {
                var a=p+axis*t;
                f.Box(a+U*.06f,1.33f,.08f,1.24f,dark,0,yaw);
                f.Box(a+U*.11f,1.05f,.04f,.14f,accent,2,yaw);
                if(i>=2) continue;
                if((Id=="grove" && i==1 && Abs(t+4)<4.3f) || (Floor.Position.Y>0 && i==0 && Abs(t)<4.3f)) continue;
                var b=a-inward*2;
                f.Box(b+U*.86f,2.45f,1.7f,1.65f,steel,0,yaw);
                f.Box(b+U*1.76f,2.56f,.13f,1.85f,porcelain,0,yaw);
                f.Box(b+U*1.1f+inward*.84f,2.11f,.98f,.08f,ink,0,yaw);
                for(int l=0;l<8;l++)
                    f.Box(b+axis*(l*.23f-.81f)+U*1.11f+inward*.91f,.1f,.67f,.1f,l==0?amber:steel,l==0?3:0,yaw);
            }
        }
        if(Id=="grove")
        {
            for(int k=0;k<2;k++)
            {
                float depth=k==0?-20:24;
                for(int j=-1;j<=1;j+=2)
                {
                    var a=P(j*18,depth,.04f);
                    f.Ring(a,21,.78f,dark,0,0,0,0,Tau,128);
                    f.Ring(a+U*.02f,21,.085f,amber,3,0,0,0,Tau,128);
                }
            }
        }
        else
        {
            var a=P(0,0,.028f);
            for(int j=0;j<8;j++)
            {
                float angle=j*Pi/4;
                float radius=Min(w,d)*.61f;
                f.Ring(a,radius,.13f,brass,0,0,0,angle+.07f,.64f,24);
                f.Ring(a,radius+.27f,.055f,porcelain,0,0,0,angle+.07f,.64f,24);
                for(int k=0;k<9;k++)
                    f.Box(a+V(angle+.14f+k*.06f,radius+.51f),.24f,.035f,.068f,k==4?amber:ink,k==4?3:0,angle+.14f+k*.06f);
            }
        }
    }

    private void Base(Vector3 p,float r)
    {
        Obstacles.Add(new(p.X,p.Z,r));
        f.Drum(p,r,.32f,ink);
        f.Drum(p+U*.32f,r*.96f,.18f,steel);
        f.Drum(p+U*.5f,r*.91f,.16f,brass);
        f.Drum(p+U*.66f,r*.85f,.24f,dark);
        f.Ring(p+.91f*U,r*.75f,.085f,accent,2);
        f.Ring(p+.012f*U,r+.65f,.055f,porcelain);
        for(int i=0;i<24;i++)
        {
            float a=Tau*i/24;
            f.Box(p+V(a,r+.65f,.035f),i%3==0?.59f:.22f,.036f,.09f,i%3==0?amber:porcelain,0,a);
            f.Box(p+V(a,r*.98f,.32f),.18f,.46f,.22f,i%6==0?accent:steel,i%6==0?2:0,a);
        }
    }

    private void Console(Vector3 p,float yaw)
    {
        Base(p,1.86f);
        var a=V(yaw,1); var b=V(yaw+Pi/2,1);
        f.Box(p+U*1.21f,2.2f,.72f,1.2f,porcelain,0,yaw);
        f.Box(p+U*1.64f,3.35f,.18f,1.48f,ink,0,yaw);
        f.Box(p+U*2.33f-b*.56f,3.19f,1.45f,.21f,brass,0,yaw);
        f.Box(p+U*2.33f-b*.43f,3.02f,1.31f,.1f,ink,0,yaw);
        for(int j=0;j<9;j++)
            f.Box(p+U*(1.86f+j*.12f)-b*.36f-a*.32f,R(.42f,2.16f),.045f,.03f,accent,2,yaw);
        for(int j=0;j<10;j++)
            f.Box(p+U*1.75f+b*.28f+a*(j*.24f-1.1f),.14f,.07f,.23f,j%3==0?amber:steel,3,yaw);
    }

    private void Scars()
    {
        for(int i=0;i<64;i++)
        {
            var blast=Id=="grove"?P(8,-18):P(-4,4);
            Vector3 p=blast+V(R(0,Tau),R(.4f,4),.11f);
            wreck.Box(p,R(.1f,.76f),R(.1f,.4f),.22f,ink,0,R(0,Pi));
            if(i%4==0) wreck.Rod(p,p+U*R(.3f,1.3f)+X*.28f,.065f,red,6,5);
            if(i%8==0)
            {
                var last=p;
                for(int k=0;k<8;k++)
                {
                    var next=last+V(i+R(-.35f,.35f),R(.4f,1.58f));
                    wreck.Rod(last,next,.066f,red,6,4);
                    last=next;
                }
            }
        }
    }

    private void Spine()
    {
        f.Box(-U*.52f,2*w,1,2*d,steel,1);
        for(int j=0;j<2;j++)
        {
            float z=j==0?-d+.8f:d-.8f;
            f.Box(P(0,z),2*w,.06f,.3f,ink);
            f.Box(P(0,z,.035f),2*w,.04f,.09f,amber,3);
        }
        for(float t=-w+2;t<w;t+=3.75f)
        {
            f.Box(P(t,-5),.26f,.055f,6,dark);
            f.Box(P(t,4,.03f),.2f,.055f,2,porcelain);
        }
        foreach(float x in new[]{60f,200,300})
        {
            var p=P(x*1.25f-Root.Position.X,3.75f);
            f.Drum(p,4,.055f,dark);
            f.Ring(p+.065f*U,3.73f,.15f,amber,3);
            for(int j=0;j<8;j++) f.Box(p+V(j*Pi/4,3.34f,.08f),.42f,.045f,.21f,porcelain,0,j*Pi/4);
        }
        var core=P(190*1.25f-Root.Position.X,21.25f);
        f.Box(core-Z*9,5,.2f,10,steel);
        f.Drum(core-U*.5f,11.25f,.55f,dark);
        f.Ring(core+U*.08f,10.7f,.24f,frost,3);
        Column(core,6,18);
        foreach(float x in new[]{70,215,300}) Platform(x*1.25f-Root.Position.X,-5);
        foreach(float x in new[]{120,272})
        {
            var p=P(x*1.25f-Root.Position.X,5.7f);
            f.Box(p,2.6f,.18f,2.6f,brass);
            for(int j=-4;j<=4;j++) f.Box(p+P(j*.26f,0,.11f),.14f,.09f,2.34f,ink);
        }
        Rails(-w+7.5f,w,-5);
    }

    private void Platform(float x,float z)
    {
        var p=P(x,z+3.85f,.06f);
        f.Box(p,12,.12f,2.4f,dark);
        for(int j=-11;j<=11;j++) f.Box(p+P(j*.48f,-.79f,.08f),.28f,.09f,.59f,amber,3,-.28f);
        foreach(int j in new[]{-1,1})
        {
            var q=p+X*5.6f*j;
            f.Box(q+U*1.55f,.44f,3.1f,.51f,porcelain);
            f.Box(q+U*3.31f,.58f,.48f,.64f,amber,3);
        }
    }

    private void Rails(float start,float end,float z)
    {
        foreach(int s in new[]{-1,1})
        {
            f.Box(P((start+end)/2,z+s*1.58f,.06f),end-start,.12f,.28f,brass);
            f.Box(P((start+end)/2,z+s*1.58f,.14f),end-start,.045f,.08f,frost,3);
        }
        for(float t=start+2;t<end;t+=7.5f)
        {
            var p=P(t,z);
            for(int j=-1;j<=1;j+=2)
            {
                f.Box(p+Z*j*3+U*2.3f,.19f,4.6f,.25f,steel);
                f.Rod(p+Z*j*3+U*4.6f,p+Z*j*1.9f+U*5.66f,.15f,brass);
            }
            f.Box(p+U*5.66f,.22f,.18f,3.9f,steel);
            f.Box(p+U*5.78f,.1f,.1f,3.5f,frost,3);
        }
    }

    private void Column(Vector3 p,float r,float h)
    {
        Base(p,r);
        f.Drum(p+U,r*.56f,h,ink);
        for(int i=0;i<24;i++)
        {
            float a=i*Tau/24;
            f.Box(p+V(a,r*.6f,h/2+1),.24f,h,.2f,i%3==0?brass:accent,i%3==0?0:2,a);
        }
        for(int j=0;j<6;j++) f.Drum(p+U*(1+h*j/5),r*.75f,.32f,steel);
        f.Drum(p+U*(h+1.3f),r*.62f,.12f,brass);
        f.Ring(p+U*(h+1.44f),r*.48f,.14f,accent,2);
    }

    private void Interior()
    {
        if(Id=="grove") { Grove(); return; }

        Vector3 p=P(-w*.1f,-d*.12f);
        switch(Id)
        {
            case "brain":
                Base(p,9);
                var nodes=new List<Vector3>();
                for(int i=0;i<160;i++)
                {
                    var q=p+U*9+V(i*2.39996f,6*Sin(Acos(1-i/80f)),4*(1-i/80f));
                    foreach(var a in nodes) if(q.DistanceTo(a)<2.12f) f.Rod(q,a,.032f,accent,2,4);
                    f.Orb(q,Vector3.One*R(.11f,.35f),i%5==0?amber:accent,3,8);
                    nodes.Add(q);
                }
                for(int j=0;j<5;j++) f.Ring(p+U*9,7.4f+j*.36f,.14f,j%2==0?brass:porcelain,0,1.08f,j*Pi/5);
                for(int j=0;j<8;j++) f.Rod(p+V(j*Pi/4,6,1),nodes[149+j],.08f,brass);
                break;
            case "cradle":
                foreach(int j in new[]{-1,0,1})
                {
                    var q=P(j*23,-4);
                    Base(q,8.5f);
                    f.Orb(q+U*6,new(5.4f,5.4f,5.4f),porcelain,0,32);
                    for(int i=0;i<6;i++)
                    {
                        var a=i*Pi/3;
                        f.Ring(q+U*6,5.47f,.42f,dark,0,Pi/2,a);
                        f.Rod(q+V(a,6,1),q+V(a,5.5f,6),.32f,brass);
                    }
                    f.Drum(q+U*5.4f,5.5f,1.1f,ink);
                    f.Drum(q+U*5.88f,5.55f,.15f,accent,2);
                    f.Drum(q+U*11,2.16f,.65f,steel);
                }
                break;
            case "lab-sci":
                Base(p,6);
                for(int i=0;i<7;i++)
                {
                    float a=i*Tau/7;
                    var q=p+V(a,3.7f,1);
                    f.Drum(q,1.06f,6,steel);
                    f.Drum(q+U*.36f,1.1f,5.3f,accent,4);
                    f.Drum(q+U*6,1.32f,.6f,porcelain);
                    f.Rod(q+U*6.3f,p+U*9,.19f,brass);
                }
                f.Orb(p+U*10,Vector3.One*1.6f,frost,3,24);
                break;
            case "lab-prop":
                Base(p,7);
                for(int s=-1;s<=1;s+=2)
                for(int t=-1;t<=1;t+=2)
                {
                    var foot=p+P(s*3.2f,t*4.3f,.95f);
                    f.Rod(foot,p+P(s*4,t*2.6f,5.4f),.49f,steel,0,8);
                    f.Rod(foot-X*.51f,p+P(s*4-.51f,t*2.6f,5.4f),.16f,amber,3,8);
                    f.Box(foot,1.3f,.65f,1.48f,porcelain);
                }
                for(int i=0;i<15;i++)
                {
                    float rad=2.35f+Pow(Abs(i-7)/7f,2)*1.8f;
                    var a=p+P((i-7)*.82f,0,5.4f);
                    f.Rod(a,a+X*.78f,rad,steel,0,40);
                    f.Rod(a+X*.16f,a+X*.6f,rad+.13f,i%3==0?porcelain:brass,0,40);
                    f.Rod(a+X*.72f,a+X*.86f,rad-.24f,amber,3,40);
                }
                f.Rod(p+P(6.55f,0,5.4f),p+P(6.7f,0,5.4f),3.52f,ink,0,40);
                f.Ring(p+P(6.76f,0,5.4f),2.8f,.35f,amber,3,Pi/2,Pi/2);
                break;
            case "lab-def":
                Base(p,7);
                for(int j=0;j<4;j++)
                for(int i=0;i<12;i++)
                {
                    float a=(i+.5f*(j%2))*Pi/6;
                    var q=p+V(a,5.6f-j*.63f,2.2f+j*2.2f);
                    f.Box(q,.5f,2.04f,2.7f-j*.31f,i%3==0?brass:porcelain,0,a);
                    f.Box(q+V(a,.27f),.05f,.2f,1.74f,accent,2,a);
                }
                f.Orb(p+U*8,Vector3.One*2.31f,accent,4);
                break;
            case "lab-con":
                Base(p,6);
                f.Drum(p+U,1.3f,5,steel);
                for(int i=0;i<20;i++)
                {
                    float a=i*Tau/20;
                    var q=p+U*5;
                    f.Rod(q,q+V(a,6,2.3f),.11f,brass);
                    f.Face(q,q+V(a,6,2.3f),q+V(a+.283f,6,2.3f),q,porcelain);
                }
                f.Rod(p+U*5,p+U*11,.19f,steel);
                f.Orb(p+U*11,Vector3.One*.56f,frost,3);
                for(int j=0;j<4;j++) f.Ring(p+U*(12+j*.74f),1+j*.86f,.065f,accent,2);
                break;
            case "lab-mind":
                Base(p,6);
                for(int j=0;j<19;j++)
                {
                    float a=j*.31f;
                    f.Ring(p+U*7,5.6f,.19f,j%4==0?accent:porcelain,j%4==0?2:0,1.3f,a,a,Pi*1.4f);
                }
                f.Orb(p+U*7,Vector3.One*2.5f,accent,4,32);
                break;
            case "wing":
                for(int j=-2;j<=2;j++)
                {
                    var q=P(j*4.6f,-11+Abs(j)*2);
                    Column(q,1.7f,12-Abs(j)*2);
                }
                Base(P(0,3),4);
                for(int i=0;i<5;i++) f.Ring(P(0,3,1.1f+i*.2f),1+i*.62f,.09f,amber,3);
                break;
            case "dna":
                for(int j=-1;j<=1;j++) Helix(P(j*12,-2));
                break;
            case "biovault":
                for(int j=-1;j<=1;j++)
                for(int i=-1;i<=1;i++)
                {
                    var q=P(i*14,j*10-3);
                    Base(q,3.8f);
                    for(int k=0;k<5;k++)
                    {
                        f.Drum(q+U*(1+k*1.11f),3.08f,1.08f,porcelain,0,8);
                        f.Drum(q+U*(1.8f+k*1.11f),3.12f,.2f,accent,2,8);
                    }
                    f.Drum(q+U*6.57f,2.54f,.1f,ink,0,8);
                }
                break;
            case "xeno":
                Base(p,7);
                for(int i=0;i<23;i++)
                {
                    float a=i*Tau/23;
                    var last=p+U*1.1f;
                    for(int j=1;j<=9;j++)
                    {
                        var next=p+V(a+j*.25f,1+j*.45f+Sin(j*.71f),1+j*1.09f+Sin(a*4)*j*.28f);
                        f.Rod(last,next,.42f-j*.028f,porcelain,0,8);
                        last=next;
                    }
                    f.Orb(last,Vector3.One*.39f,accent,2,10);
                }
                break;
            case "prep":
                Base(p,10);
                f.Drum(p+U,4.4f,3,steel,0,12,.87f);
                f.Drum(p+4*U,3.85f,6,porcelain,0,12,.42f);
                f.Drum(p+10*U,1.65f,.56f,ink);
                f.Drum(p+10.56f*U,1.55f,.36f,amber,3);
                for(int i=0;i<4;i++)
                {
                    var a=i*Pi/2;
                    f.Rod(p+V(a,8,1),p+V(a,8,9),.76f,brass,0,6);
                    f.Rod(p+V(a,8,9),p+V(a,3,6),.43f,steel);
                    f.Rod(p+V(a,8,1),p+V(a,3,3),.24f,porcelain);
                }
                break;
            case "cold":
                foreach(int j in new[]{-1,1}) Column(P(j*9,0),4.4f,7);
                return;
            case "instr":
                for(int j=-1;j<=1;j++)
                {
                    var q=P(j*15,-3);
                    Base(q,6);
                    for(int i=0;i<5;i++) f.Ring(q+U*6,5-i*.46f,.36f,i%2==0?brass:accent,i%2==0?0:2,i*.63f,j+i);
                    f.Orb(q+U*6,Vector3.One*1.33f,porcelain);
                }
                break;
            case "specimen":
                for(int j=-1;j<=1;j++)
                {
                    var q=P(j*10,0);
                    Base(q,3);
                    for(int i=0;i<7;i++)
                    {
                        var a=q+V(i*Tau/7,1.76f,1);
                        f.Drum(a,.55f,3,porcelain);
                        f.Drum(a+U*1.5f,.58f,1.25f,accent,4);
                    }
                }
                return;
        }
        foreach(int s in new[]{-1,1})
        {
            Console(P(s*w*.64f,d*.67f),s*.42f);
            Console(P(s*w*.64f,-d*.73f),-s*.42f);
        }
    }

    private void Helix(Vector3 p)
    {
        Base(p,4.8f);
        for(int i=0;i<68;i++)
        {
            float t=i*.179f;
            var v=V(t,2.7f); var next=V(t+.179f,2.7f);
            var q=p+U*(1+i*.2f);
            foreach(int s in new[]{1,-1}) f.Rod(q+v*s,q+U*.2f+next*s,.16f,archive,3,6);
            if(i%2==0) f.Rod(q+v,q-v,.068f,frost,3,6);
        }
        for(int i=0;i<4;i++) f.Rod(p+V(i*Pi/2,3.8f,1),p+V(i*Pi/2,3.8f,15),.17f,brass);
        f.Drum(p+U*15,4.1f,.42f,steel);
        f.Ring(p+U*15.44f,3.54f,.22f,archive,3);
    }

    private void Grove()
    {
        Rails(-w,w-2.5f,-8.75f);
        Platform(43.75f,-8.75f);
        for(int i=0;i<3;i++)
        {
            float x=-24+i*.38f;
            f.Rod(P(x,-45,38),P(x,35,38),.16f,i==1?amber:steel,i==1?3:0);
        }
        var centre=P(-5,18);
        Base(centre,13);
        for(int i=0;i<3;i++)
            f.Ring(centre+U*.026f,14.6f+i*.55f,.13f,brass);
        Tree(centre,1);
        for(int j=0;j<8;j++)
        {
            var q=j<4?P(-36+j*24,-32):P(j%2==0?-36:34,j<6?7:37);
            Base(q,7);
            Tree(q,.52f);
        }
        for(int i=0;i<5;i++)
        {
            var foot=P(-48,-45+20*i);
            for(int j=0;j<15;j++)
            {
                Vector3 Rib(float a)=>foot+P(24*(1-Cos(a)),0,38*Sin(a));
                float a=j*Pi/30;
                f.Rod(Rib(a),Rib(a+Pi/30),.67f,porcelain,0,8);
                f.Rod(Rib(a)+X*.71f,Rib(a+Pi/30)+X*.71f,.095f,amber,3,6);
            }
        }
        for(int j=0;j<1100;j++)
        {
            var a=P(R(-46,46),R(-50,50),R(.2f,20));
            f.Box(a,.068f,R(.07f,.46f),.068f,j%5==0?archive:amber,3);
        }
        Console(P(-42,1),Pi/2);
    }

    private void Tree(Vector3 root,float scale)
    {
        var leaves=new IsoFabric();
        void Branch(Vector3 a,float yaw,float rise,float length,float radius,int tier)
        {
            Vector3 b=a+V(yaw,length*Cos(rise),length*Sin(rise));
            f.Rod(a,b,radius,archive,4,6,.67f);
            if(tier==0)
            {
                f.Orb(b,new Vector3(1.14f,.36f,.93f)*scale,archive,4,6);
                leaves.Orb(b+U*.32f,new Vector3(2.18f,1.21f,1.87f)*scale,
                    new Color(R(.38f,.68f),R(.62f,.89f),.19f),7,8);
                return;
            }
            for(int j=0;j<3;j++)
                Branch(b,yaw+Tau*j/3+R(-.7f,.7f),R(.19f,1.25f),length*R(.56f,.8f),radius*.56f,tier-1);
        }
        for(int j=0;j<11;j++)
        {
            float a=j*Tau/11;
            var q=root+V(a,1.05f*scale,(7+j*.7f)*scale);
            f.Rod(root+V(a,4*scale,.9f),q,1.23f*scale,archive,4,7,.45f);
            Branch(q,a,R(.28f,1.21f),scale*R(5,8),.65f*scale,3);
        }
        for(int i=0;i<7;i++)
            f.Ring(root+U*(1+i*.46f),scale*(6+i*.7f),.07f,archive,3,0,0,i,4.6f);
        Life.Add(leaves.Bake(Root,Surface,"Life"+Life.Count));
    }
}
