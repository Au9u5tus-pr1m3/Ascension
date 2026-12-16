using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static Godot.Mathf;
using static Ascension.Visuals.IsoFabric;

namespace Ascension.Visuals;

public partial class IsoDeckPreview : Node3D
{
    public const float Metres = 1.25f;
    private readonly List<IsoRoom> rooms = new();
    private readonly Camera3D camera = new() { Projection=Camera3D.ProjectionType.Orthogonal, Far=1200 };
    private readonly Node3D figure = new();
    private readonly DirectionalLight3D sun = new();
    private readonly Label title = new(), keys = new();
    private readonly string[] modes={"DAYLIGHT","NIGHT","RED ALERT","DAMAGE","GROVE LIFE"};
    private readonly List<(string Name,float X)> stations=new();
    private Vector2 foot;
    private IsoRoom current=null!, spine=null!;
    private int mode;
    private bool framed=true;
    private float zoom=1;
    private CanvasLayer hud=null!;
    private ShaderMaterial suit=null!;
    private Node3D tram=null!;
    private float trainX;
    private float stride;
    private readonly List<Node3D> legs=new();

    public override void _Ready()
    {
        var sky=new CanvasLayer {Layer=-10};
        AddChild(sky);
        var skyRect=new ColorRect {Material=new ShaderMaterial{Shader=GD.Load<Shader>("res://visuals/shaders/iso_sky.gdshader")}};
        sky.AddChild(skyRect);
        skyRect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var env=new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Canvas, BackgroundCanvasMaxLayer=-10,
            AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new("8198c4"),
            AmbientLightEnergy=.28f, GlowEnabled=true, GlowIntensity=.78f, GlowBloom=.16f,
            GlowBlendMode=Godot.Environment.GlowBlendModeEnum.Additive
        };
        AddChild(new WorldEnvironment {Environment=env});
        sun.RotationDegrees=new(-38,-57,0);
        sun.LightColor=new("ffdeba");
        sun.ShadowEnabled=true;
        sun.DirectionalShadowMaxDistance=680;
        sun.DirectionalShadowMode=DirectionalLight3D.ShadowMode.Orthogonal;
        sun.ShadowBias=.025f;
        AddChild(sun);
        GetViewport().Msaa3D=Viewport.Msaa.Msaa4X;
        AddChild(camera);
        var lens=new CanvasLayer {Layer=2};
        AddChild(lens);
        var veil=new ColorRect {Material=new ShaderMaterial{Shader=GD.Load<Shader>("res://visuals/shaders/iso_lens.gdshader")},MouseFilter=Control.MouseFilterEnum.Ignore};
        lens.AddChild(veil);
        veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        camera.RotationDegrees=new(-35.26439f,45,0);
        camera.Current=true;
        var shader=GD.Load<Shader>("res://visuals/shaders/iso_surface.gdshader");
        using var plan=JsonDocument.Parse(FileAccess.GetFileAsString("res://data/ark_layout.json"));
        var deck=plan.RootElement.GetProperty("decks").EnumerateArray().Single(d=>d.GetProperty("id").GetString()=="d3");
        foreach(var r in deck.GetProperty("rooms").EnumerateArray())
        {
            float Units(string key)=>r.GetProperty(key).GetSingle()*Metres;
            var rect=new Rect2(Units("x"),Units("y"),Units("w"),Units("h"));
            string id=r.GetProperty("id").GetString()!;
            var gate=id=="grove"?new Vector2(rect.Position.X,-4):
                new Vector2(rect.GetCenter().X,rect.Position.Y>0?rect.Position.Y:rect.End.Y);
            rooms.Add(new IsoRoom(this,id,r.GetProperty("name").GetString()!,rect,gate,shader,rooms.Count+31));
        }
        spine=new IsoRoom(this,"spine","Transit spine",new Rect2(17.5f,-12.5f,367.5f,17.5f),Vector2.Zero,shader,91);
        rooms.Add(spine);
        foreach(var s in deck.GetProperty("tram").GetProperty("stations").EnumerateArray())
            stations.Add((s.GetProperty("name").GetString()!,s.GetProperty("x").GetSingle()*Metres));
        var body=new IsoFabric();
        body.Box(U*1.5f,11,2.8f,3.8f,new("c5cbd6"));
        body.Box(U*1.8f,11.1f,1.3f,3.9f,new("111a34"));
        body.Box(U*1.12f,11.2f,.08f,4,Colors.White,2);
        for(int i=-3;i<=3;i++) body.Box(P(i*1.32f,0,1.78f),.09f,1.36f,3.96f,new("bf895e"));
        tram=body.Bake(this,spine.Surface,"Tram");
        trainX=stations[3].X;
        Figure(shader);
        hud=new CanvasLayer {Layer=4};
        AddChild(hud);
        var plate=new ColorRect { Color=new Color("060c1dea"), Position=new(26,24), Size=new(515,76) };
        hud.AddChild(plate);
        hud.AddChild(title); hud.AddChild(keys);
        title.Position=new(44,32); keys.Position=new(44,68);
        title.AddThemeFontSizeOverride("font_size",21);
        keys.AddThemeFontSizeOverride("font_size",13);
        keys.Modulate=new("a4c7e2");
        keys.Text="WASD   Walk     Q / E   Room     F   Frame     1–5   Light     T   Tram     H   Hide";
        Visit(0);
        SetState(0);
    }

    private void Figure(Shader shader)
    {
        AddChild(figure);
        suit=new ShaderMaterial { Shader=shader };
        suit.SetShaderParameter("tint",new Vector3(1,.52f,.13f));
        var person=new IsoFabric();
        var shell=new Color("ff912e");
        var white=new Color("ffecd2");
        var joint=new Color("161932");
        person.Orb(U*1.06f,new(.29f,.42f,.21f),shell);
        person.Box(U*1.14f-Z*.16f,.35f,.5f,.24f,joint);
        person.Orb(U*1.58f,new(.22f,.22f,.22f),white);
        person.Orb(U*1.6f+Z*.11f,new(.207f,.13f,.15f),joint);
        person.Box(U*1.62f+Z*.26f,.22f,.035f,.045f,Colors.White,2);
        for(int s=-1;s<=1;s+=2)
        {
            var limb=new IsoFabric();
            limb.Rod(P(.14f*s,0,.84f),P(.14f*s,0,.1f),.118f,joint);
            limb.Box(P(.14f*s,.07f,.1f),.22f,.2f,.34f,white);
            legs.Add(limb.Bake(figure,suit,"Leg"+s));
            person.Rod(P(.28f*s,0,1.33f),P(.34f*s,.1f,.78f),.098f,white);
        }
        person.Bake(figure,suit,"Suit");
        var beacon=new IsoFabric();
        beacon.Ring(U*.09f,1.05f,.084f,shell,3);
        beacon.Bake(figure,suit,"Locator");
    }

    public void Visit(int index)
    {
        current=rooms[(index+rooms.Count)%rooms.Count];
        foot=current==spine?new(250,0):current.Spawn;
        if(!current.Clear(foot)) foot=current.Door.MoveToward(current.Floor.GetCenter(),3);
        stride=0;
        foreach(var leg in legs) leg.Position=Vector3.Zero;
        framed=current!=spine;
        zoom=1;
        Refresh();
    }

    public void SetState(int value)
    {
        mode=Clamp(value,0,4);
        foreach(var room in rooms) room.State(mode);
        sun.LightEnergy=mode==1?.08f:mode==2?.42f:.82f;
        sun.LightColor=mode==2?new("ff897e"):mode==1?new("819ada"):new("ffdfb8");
        Refresh();
    }

    private void Refresh()
    {
        int stop=NearbyStation();
        string place=stop<0?current.Title:"Tram · "+stations[stop].Name;
        title.Text=$"03    /    {place.ToUpperInvariant()}     ·     {modes[mode]}";
        foreach(var r in rooms)
            r.Root.Visible=r==current || (!framed && (r==spine ||
                (current==spine && r.Door.DistanceTo(foot)<22) ||
                (current.Id=="specimen" && r.Id=="cold") || (current.Id=="cold" && r.Id=="specimen")));
        tram.Visible=(trainX>385?rooms[0]:spine).Root.Visible;
        figure.Position=P(foot.X,foot.Y,.09f);
        tram.Position=P(trainX,-8.75f);
        var target=framed?current.Floor.GetCenter():foot;
        camera.Size=(framed?current.Frame:32)*zoom;
        camera.Position=P(target.X,target.Y,framed?(current.Id=="grove"?7:3):2)+Vector3.One*240;
    }

    // These same floor and portal polygons are exported for the gameplay handoff.
    private Rect2 WalkBounds(IsoRoom r)
    {
        var b=r.Floor.Grow(-.55f);
        return r==spine ? b : b.GrowIndividual(-1.6f,-1.6f,0,0);
    }

    private static Rect2 Portal(IsoRoom r)
    {
        Vector2 half=r.Id=="grove"?new(2.3f,2.46f):new(2.46f,2.3f);
        return new(r.Door-half,half*2);
    }

    public string GeometryJson()
    {
        static float[][] Polygon(Rect2 b) => new float[][] {
            new[]{b.Position.X,b.Position.Y}, new[]{b.End.X,b.Position.Y},
            new[]{b.End.X,b.End.Y}, new[]{b.Position.X,b.End.Y} };
        return JsonSerializer.Serialize(rooms.Select(r=>new {
            id=r.Id, frame=r.Frame, walk=Polygon(WalkBounds(r)),
            portal=r==spine?null:Polygon(Portal(r)),
            to=r==spine?null:r.Id=="specimen"?"cold":"spine",
            exclude=r.Obstacles.Select(o=>new[]{o.X+r.Root.Position.X,o.Y+r.Root.Position.Z,o.Z+.38f})
        }));
    }

    public bool CanStand(Vector2 p) => RoomAt(p)!=null;

    private IsoRoom? RoomAt(Vector2 p)
    {
        foreach(var room in rooms)
            if(WalkBounds(room).HasPoint(p)) return room.Clear(p)?room:null;
        foreach(var room in rooms)
        {
            if(room==spine) continue;
            if(Portal(room).HasPoint(p)) return room;
        }
        if(spine.Clear(p) && ((Abs(p.X-237.5f)<2 && p.Y>=4 && p.Y<=18) ||
            p.DistanceTo(new Vector2(237.5f,17.5f))<10.7f)) return spine;
        return null;
    }

    private void Step(Vector2 delta)
    {
        var room=RoomAt(foot+delta);
        if(room==null) return;
        current=room;
        foot+=delta;
    }

    public override void _Process(double delta)
    {
        Vector2 v=new((Input.IsKeyPressed(Key.D)||Input.IsKeyPressed(Key.Right)?1:0)-(Input.IsKeyPressed(Key.A)||Input.IsKeyPressed(Key.Left)?1:0),
            (Input.IsKeyPressed(Key.S)||Input.IsKeyPressed(Key.Down)?1:0)-(Input.IsKeyPressed(Key.W)||Input.IsKeyPressed(Key.Up)?1:0));
        if(v==Vector2.Zero) return;
        if(framed) { framed=false; zoom=1; }
        var dir=new Vector2(v.X+v.Y,-v.X+v.Y).Normalized();
        float length=(float)Min(delta,.07)*(Input.IsKeyPressed(Key.Shift)?19:6);
        int n=CeilToInt(length/.22f);
        for(int i=0;i<n;i++)
        {
            Step(new(dir.X*length/n,0));
            Step(new(0,dir.Y*length/n));
        }
        stride+=length*3;
        figure.Rotation=U*Atan2(dir.X,dir.Y);
        legs[0].Position=Z*Sin(stride)*.2f;
        legs[1].Position=-legs[0].Position;
        Refresh();
    }

    private int NearbyStation() => stations.FindIndex(s=>Abs(foot.X-s.X)<7 && Abs(foot.Y+5)<5.5f);

    public override void _UnhandledInput(InputEvent e)
    {
        if(e is InputEventMouseButton {Pressed:true} wheel)
        {
            if(wheel.ButtonIndex==MouseButton.WheelUp) zoom=Max(.38f,zoom*.9f);
            if(wheel.ButtonIndex==MouseButton.WheelDown) zoom=Min(2,zoom*1.11f);
            Refresh();
        }
        if(e is not InputEventKey {Pressed:true,Echo:false} key) return;
        if(key.Keycode>=Key.Key1 && key.Keycode<=Key.Key5) SetState((int)key.Keycode-(int)Key.Key1);
        switch(key.Keycode)
        {
            case Key.Q: Visit(rooms.IndexOf(current)-1); break;
            case Key.E: Visit(rooms.IndexOf(current)+1); break;
            case Key.F: framed=!framed && current!=spine; zoom=1; Refresh(); break;
            case Key.H: hud.Visible=!hud.Visible; break;
            case Key.Home:
                Visit(rooms.Count-1);
                foot=new(stations[0].X,-4);
                Refresh();
                break;
            case Key.T:
                int i=NearbyStation();
                if(i>=0)
                {
                    trainX=stations[(i+1)%stations.Count].X;
                    foot=new(trainX,-4);
                    current=trainX>385?rooms[0]:spine;
                    framed=false;
                    Refresh();
                }
                break;
        }
    }
}
