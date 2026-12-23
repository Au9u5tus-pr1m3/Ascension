public partial class Helios:Node3D {
    Camera3D camera;
    V feet=new(0,0,12.86f);
    float yaw,pitch=-.084f,timer,walk,energy=1;
    bool outside,paused,atlas,dark,bare,economy,muted,showHand=true;
    float az=2.591f,elev=.284f,range=176;
    bool proof,checks,testing;
    string[] args;
    public override void _Ready(){
        try{
            args=OS.GetCmdlineUserArgs();checks=args.Contains("--check");proof=args.Contains("--proof");testing=args.Contains("--test");
            Foundry();Vacuum();Body();Glasshouse();Carve();Flush();
            camera=new(){Current=true,Near=.038f,Far=8500,Fov=68};AddChild(camera);
            Stations();Sleeve();Interface();Fixtures();
            GD.Print($"HELIOS   /   {count} fittings   {polys} skin triangles   {paths.Count} path segments   {points.Length} controls");
            GD.Print($"Display {DisplayServer.WindowGetMode()} {DisplayServer.WindowGetSize()}");
            if(checks){PrepareNavigation();Validate();GetTree().Quit();return;}
            if(proof){Collect();return;}
            bridgeReel=args.Contains("--bridge-reel");
            handReel=args.Contains("--hand-reel");
            transitReel=args.Contains("--transit-reel");
            reel=transitReel||handReel||bridgeReel||args.Contains("--reel");
            if(!testing&&!reel)Input.MouseMode=Input.MouseModeEnum.Captured;
            Sound();SetupPlayer();BeginInPod();GetTree().AutoAcceptQuit=false;
            bool lessonCheck=args.Contains("--lesson-test");
            bool cosmosCheck=args.Contains("--cosmos-test");
            bool fieldCheck=args.Contains("--survey-test");
            bool pointerCheck=args.Contains("--pointer-test");
            navTest=pointerCheck||fieldCheck||lessonCheck||cosmosCheck||args.Contains("--nav-test");PrepareNavigation();
            if(pointerCheck)CheckPointer();else if(fieldCheck)CheckFieldwork();else if(cosmosCheck)CheckCosmos();else if(lessonCheck)CheckLesson();else if(navTest)RunNavigation();else if(testing)Simulate();
        }catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
    void View(){
        if(chartOpen){ChartView();return;}
        if(leg==Transit.Remote){
            camera.Position=new V(0,12,-45);camera.Rotation=V.Zero;
            camera.Fov=55;camera.Near=.2f;camera.ResetPhysicsInterpolation();return;
        }
        camera.Near=outside?.31f:.036f;
        float room=Smooth((feet.Z-42.85f)*.75f)*Smooth((51-feet.Z)*1.38f)*Smooth((-18.259f-feet.X)*1.5f);
        camera.Fov=scope?1.38f:outside?41:listening?66:68-14*room;
        if(outside){
            if(thrustView){TrackThrusters();return;}
            V centre=new(0,0,74);
            camera.Position=centre+new V(Sin(az)*Cos(elev),Sin(elev),Cos(az)*Cos(elev))*range;
            camera.LookAt(centre);
        }else{
            camera.Position=feet+Y*(1.607f+walk*.009f*Sin(stride));
            if(resting)camera.Position=InLibrary(1.13f,1.32f,.885f);
            if(listening)camera.Position=LibraryOrigin+ry(pi/2)*(Recliner+Y*1.284f+ry(ReclineYaw)*Z*.043f);
            if(seated)camera.Position=Chair+new V(0,1.212f,-.103f);
            if(driveDesk&&seated)camera.Fov=70;
            if(inPod)camera.Position-=Y*.264f*(1-Smooth(release));
            camera.Rotation=new(pitch,yaw,0);
            if(CrossingGate){
                float align=Smooth(Crossing/.32f);
                camera.Rotation=new(Mathf.Lerp(pitch,0,align),Mathf.LerpAngle(yaw,0,align),0);
                camera.Fov+=16*JumpLens;
                if(Crossing>.78f){
                    float exit=Smooth((Crossing-.78f)/.22f);
                    if(leg==Transit.Crossing){
                        // Change from the seat to the survey camera at peak light,
                        // without ever passing through the dashboard and canopy.
                        if(Crossing>=.802f)camera.Position=new V(0,12,-45);
                        camera.Fov=Mathf.Lerp(camera.Fov,55,exit);
                    }else camera.Rotation=new(-.229f*exit,0,0);
                }
            }
        }
        camera.ResetPhysicsInterpolation();
    }
    float stride;
    void Refresh(){
        if(chartOpen&&chartLevel>HullLevel)return;
        var eye=camera.Position;
        foreach(var (chunk,o,r) in chunks)chunk.Visible=r==0||!outside&&eye.DistanceSquaredTo(o)<r*r;
        TickTenders();
        if(proof)SteerRelays(0);
        foreach(var (node,pose,motion) in moving)node.Transform=pose*motion(timer);
        RenderDisplays();

        exteriorLight.Visible=outside||chartOpen;
        float quiet=outside?0:Smooth((-eye.X-16.08f)*.648f)*Smooth(eye.Z-40.97f)*Smooth(51.72f-eye.Z);
        Exposure(eye,quiet);
        key.DirectionalShadowMaxDistance=outside||chartOpen?350:57;

        environment.SsrEnabled=!outside&&!economy;
        environment.SsaoEnabled=!economy;
        environment.SsilEnabled=!outside&&!economy;
        LightDrives();PositionPortal();
        cabinFinish.SetShaderParameter("optics",new P(timer*.516f+packet*3,Value("optic")));
        lit.SetShaderParameter("noah",feet+Y*1.45f);
        lit.SetShaderParameter("reply",Max(Sat(replyTime/3),Value("optic")));
        lit.SetShaderParameter("load",new Vector4(solve,coolant/75,charge/100,fuel/100));
        lit.SetShaderParameter("armed",Status("defence")?1f:0f);
        lit.SetShaderParameter("gain",energy);
    }
    public override void _Process(double elapsed){
        if(proof||checks||closing)return;
        if(reel){if(transitReel)TravelFilm();else if(handReel)HandReview();else if(bridgeReel)BridgeReview();else MotionReview();return;}
        float dt=Min((float)elapsed,.075f);
        if(!paused&&(!atlas||InFlight)){
            timer+=dt;replyTime-=dt;
            foreach(var t in points)t.travel=Mathf.MoveToward(t.travel,t.on?1:0,dt*(t.key is "launch" or "scout"?.245f:.79f));
            comfort=Mathf.MoveToward(comfort,listening?1:0,dt*1.8f);
            bedDim=Mathf.MoveToward(bedDim,resting?1:0,dt*1.25f);
            if(!clockStop)TickSystems(dt);
            MissionStep(dt);UpdateIntegration();
            if(!atlas&&!duties&&!chartOpen&&!SleepScreen&&!PortalView&&wakeTime<0&&!scope&&!(tutorial&&sampleLinked))UpdateMove(dt);
            if(tutorial&&wakeTime<0)GuideStep(dt);
            if(driveDesk&&!OnBridge)StowDesk(false);
            View();Refresh();
        }
        Mixer();overlay.QueueRedraw();
    }
    readonly record struct Shot(string name,V eye,V target,bool orbit=false,float lens=68);
    Shot[] Views()=>new Shot[]{
        new("130-gilt",V.Zero,Z),new("131-touch",V.Zero,Z),
        new("132-reach",V.Zero,Z),new("133-helm",V.Zero,Z),
        new("103-sentry",new(-.594f,.92f,38.342f),new(.06f,1.628f,40.015f),false,51),
        new("104-eclipse",Chair+new V(0,1.212f,-.103f),new(0,.977f,1),false,70),
        new("105-signal",new(.048f,.978f,30.34f),new(.271f,1.451f,32.81f),false,64),
        new("100-canopy",Chair+new V(0,1.212f,-.103f),new(0,.977f,1),false,70),
        new("101-aft",Chair+new V(0,1.212f,-.103f),new(0,.977f,1),false,70),
        new("102-edge",new(-4.181f,1.607f,-1.132f),new(-12.3f,-.031f,-9.17f),false,63),
        new("95-bank",new(.041f,1.386f,26.66f),new(-1.518f,.953f,25.341f),false,55),
        new("96-press",benches["forge"].World(.449f,1.921f)+Y*1.482f,benches["forge"].World(.026f,2.91f)+Y*1.216f,false,41),
        new("97-windings",new(-.214f,1.056f,45.05f),new(.937f,.983f,45.935f),false,65),
        new("98-exchange",new(.319f,1.034f,84.101f),new(-1.076f,.864f,85.656f),false,60),
        new("99-umbilical",new(-.416f,1.037f,31.752f),new(.837f,1.463f,33.453f),false,66),
        new("88-retro",new(-28,13,-53),new(0,0,9),true,30),
        new("89-burn",new(-42,15,217),new(0,0,152),true,29),
        new("90-cradle",new(17.34f,.784f,43.892f),new(15.996f,.575f,43.041f),false,47),
        new("91-memory",new(.246f,1.902f,19.137f),new(-.925f,1.288f,18.495f),false,48),
        new("92-switch",new(-.465f,1.973f,54),new(1.046f,1.732f,55.101f),false,49),
        new("93-compression",new(16.677f,1.689f,66.434f),new(17.962f,1.383f,67.719f),false,55),
        new("94-injection",new(-14.4f,.381f,89.132f),new(-16.752f,-.042f,91.913f),false,58),
        ToolView("85-lumen","lumen"),ToolView("86-contact","contact"),ToolView("87-stage","research"),
        new("80-duct",new(-17.09f,Low+.477f,53.487f),new(-15.5f,Low+.185f,53),false,45),
        new("83-weld",benches["crawler"].World(.775f,2.141f)+Y*1.427f,benches["crawler"].World(.461f,2.942f)+Y*1.19f,false,34),
        ToolView("84-carriage","forge"),
        ToolView("81-nursery","crawler"),
        new("82-worker",new(-17.248f,Low+.34f,45.813f),new(-16.679f,Low+.114f,44.942f),false,28),
        new("77-flight",Chair+new V(0,1.212f,-.103f),new(0,.567f,1)),
        ToolView("78-aperture","survey"),ToolView("79-rail","research"),
        new("74-room",InLibrary(-1.95f,1.284f,2.594f),InLibrary(.129f,1.203f,-1.637f),false,68),
        new("75-bed",InLibrary(-.885f,1.274f,2.438f),InLibrary(1.605f,.684f,.791f),false,49),
        new("76-pressure",new(-33,.863f,45.5f),new(-25,.706f,45.5f),true,29),
        new("65-hatch",Reactor+new V(-.377f,1.641f,2.034f),Reactor+new V(.069f,1.346f,4.121f),false,77),
        BenchShot("66-isolator","power"),BenchShot("67-contact","contact"),BenchShot("68-safety","defence"),
        new("69-fleet",new(-2.32f,1.682f,10.121f),new(-4.845f,.925f,10.02f),false,69),
        new("01-bow",new(70,36,-77),new(0,0,50),true,28),
        new("02-drives",new(64,39,238),new(0,-1,94),true,29),
        new("03-canopy",new(10,6,-21),new(-1,1.74f,3),true,34),
        new("04-bridge",new(0,1.616f,12.89f),new(0,.73f,1)),
        new("05-archive",new(0,1.61f,21.84f),new(-.72f,1.27f,26.69f)),
        new("06-fibre",new(-.08f,1.08f,30.51f),new(.38f,.94f,35.17f)),
        new("07-fields",new(0,.884f,42.77f),new(.51f,1.089f,45.51f)),
        new("08-power",new(.1f,1.94f,52.59f),new(-1.04f,1.86f,54.87f)),
        new("09-tanks",new(0,2.48f,59.26f),new(-.487f,1.88f,63.28f)),
        new("10-gyro",new(2.552f,1.693f,77.639f),new(-.272f,1.276f,79.478f)),
        new("11-exchanger",new(0,1.19f,84.33f),new(-.32f,.966f,88.29f)),
        new("12-threshold",new(-.17f,.87f,93.96f),new(0,.549f,97)),
        new("13-noah",InLibrary(-1,1.608f,4.78f),InLibrary(-.481f,1.252f,-2.466f)),
        new("14-pod",new(-18.76f,.86f,40),new(-22.397f,.38f,40)),
        new("29-mind",new(-15,2.06f,28.67f),Mind+Y*1.92f),
        new("30-starboard",new(Gallery,1.94f,33),new(25.45f,1.05f,35.36f)),
        new("31-port",new(-Gallery,1.45f,60),new(-25.54f,1.09f,58.44f)),
        new("32-shrine",new(-12.52f,.85f,39.81f),new(-12.91f,.69f,41.18f)),
        new("33-reactor",new(0,.265f,98.01f),Reactor+Y*2.217f),
        new("34-upper",new(11.5f,4.19f,36.53f),new(11.5f,4.35f,40.1f)),
        new("35-seat",new(1.69f,2.11f,8.38f),new(0,1.337f,5.37f)),
        new("36-helm",Chair+new V(0,1.212f,-.103f),new(0,.567f,1)),
        new("37-charge",new(-16.22f,1.031f,57.33f),new(-14.45f,1.132f,59.64f)),
        new("15-crawler",new(16.84f,.87f,43.21f),new(18,.63f,45.23f)),
        new("53-library",InLibrary(-1.263f,.963f,2.673f),InLibrary(.219f,1.203f,-2.348f),false,48),
        new("59-reading",InLibrary(-1.29f,1.607f,2.565f),InLibrary(.157f,1.14f,-2.396f),false,54),
        new("60-chairview",InLibrary(-.961f,1.284f,-1.567f),InLibrary(.073f,1.076f,-2.794f),false,68),
        new("61-landing",InLibrary(-.167f,1.607f,.623f),InLibrary(-1,1.36f,3.334f),false,68),
        new("62-threshold",InLibrary(-1,1.46f,4.95f),InLibrary(-1,1.367f,-1.567f),false,68),
        new("54-chair",InLibrary(.503f,1.105f,.113f),InLibrary(-1.043f,.824f,-1.291f),false,54),
        new("55-cabin",InLibrary(-1.187f,1.44f,.959f),InLibrary(2.424f,1.208f,-.714f),false,61),
        new("56-tray",InLibrary(-1.331f,1.443f,1.541f),InLibrary(-3,1.31f,.635f)),
        new("64-outboard",new(-43,1.85f,40.921f),new(-25,.64f,45.5f),true,31),
        new("47-starboard",new(50,3.92f,39),new(25,0,40),true,36),
        new("48-doors",new(43,1.32f,56.2f),new(25,.78f,58),true,37),
        new("52-hangar",new(40,2.42f,58),new(25,1,58),true,40),
        new("49-windows",new(-47,3.5f,56.6f),new(-25,0,57),true,39),
        new("16-dock",new(16.671f,1.97f,58),new(22.95f,1.298f,58),false,75),
        new("17-port",new(-22.62f,1.718f,72),new(-25.03f,1.47f,72)),
        new("18-fabrication",new(9.78f,1.75f,71.76f),new(11.45f,1.46f,73.16f)),
        new("19-link",new(3.53f,.85f,40),new(8.48f,.62f,40.46f)),
        new("20-stern",new(0,14,226),new(0,1,152),true,26),
        new("26-salvage",new(10.33f,1.75f,72.23f),new(11.51f,1.36f,70.91f)),
        new("27-tether",new(-21.83f,1.75f,71.7f),new(-21.5f,1.46f,73.11f)),
        new("28-dockside",new(24.66f,1.655f,57.27f),new(21.61f,1.038f,54.48f)),
        new("40-descender",new(24.85f,1.744f,58.31f),new(22,1.234f,54.4f)),
        new("41-scout",new(24.79f,1.662f,57.69f),new(22,1.074f,61.6f)),
        BenchShot("42-research","research"),BenchShot("43-crawler","crawler"),BenchShot("44-forge","forge"),BenchShot("45-archive","archive")
    };
    Shot ToolView(string name,string id){
        var bay=benches[id];
        return new(name,bay.World(.147f,1.384f)+Y*1.597f,bay.World(0,2.579f)+Y*1.377f,false,62);
    }
    Shot BenchShot(string name,string key){
        Pocket b=benches[key];
        return new(name,b.World(.43f,-.462f)+Y*1.62f,b.World(0,2.446f)+Y*1.24f,false,73);
    }
    float Dip(Site site)=>site.key switch {
        "cabin"=>-.094f,"dock"=>-.065f,"launch" or "scout"=>-.244f,
        "mind" or "reactor"=>.12f,"archive"=>-.069f,"forge" or "crawler" or "shrine"=>-.263f,
        "helm" or "scrap" or "fleet" or "comms"=>-.329f,"power"=>-.124f,_=>-.103f
    };
    async void Collect(){
        try{
            overlay.Visible=false;
            var folder=ProjectSettings.GlobalizePath("res://Views");System.IO.Directory.CreateDirectory(folder);
            timer=2.3f;replyTime=0;release=1;lookup["shrine"].travel=1;
            bool inspector=args.Contains("stops");
            if(inspector){
                folder=ProjectSettings.GlobalizePath("res://Views/Inspection");System.IO.Directory.CreateDirectory(folder);
            }
            var sceneList=inspector?points.Select((s,i)=>{
                V p=s.p+Y*1.607f;
                return new Shot((i+1).ToString("00")+"-"+s.key,p,p+ry(s.angle)*rx(Dip(s))*(-Z));
            }).ToArray():Views();
            foreach(var view in sceneList){
                if(!inspector&&args.Length>1&&!args.Contains(view.name.Split('-')[0]))continue;
                if(inspector&&args.Length>2&&!args.Contains(view.name.Split('-')[0]))continue;
                lookup["dock"].travel=view.name is "16-dock" or "40-descender" or "41-scout" or "28-dockside"?1:0;
                lookup["scout"].travel=view.name.StartsWith("52-")?.228f:0;
                foreach(var (id,c) in carriages)c.rail=(view.name,id) is ("79-rail","research") or ("84-carriage","forge")?1:0;
                timer=view.name.StartsWith("91-")?6.928f:view.name.StartsWith("80-")?10.45f:view.name.StartsWith("82-")?2.44f:2.3f;
                driveDesk=view.name is "100-canopy" or "101-aft" or "102-edge";
                if(view.name=="104-eclipse")timer=46.36f;
                lookup["optic"].travel=view.name=="105-signal"?1:0;
                occupancy=view.name.StartsWith("77-")||driveDesk||view.name=="104-eclipse"?1:0;
                lookup["crawler"].on=view.name.StartsWith("83-");
                dispatch=view.name.StartsWith("81-")?.5f:Status("crawler")?1:0;
                outside=view.orbit;feet=view.eye-Y*1.61f;
                thrustView=view.name is "88-retro" or "89-burn" or "02-drives" or "20-stern";
                burnTime=view.name is "88-retro" or "100-canopy" or "102-edge"?8:2;
                camera.Position=view.eye;camera.Fov=view.lens;camera.LookAt(view.target);
                HandPortrait(view.name);
                Refresh();
                for(int j=0;j<(inspector?3:5);j++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                var result=image.SavePng(folder+"/"+view.name+".png");GD.Print(view.name+" "+result);
                if(result!=Error.Ok)throw new Exception("Capture failed");
            }
            GetTree().Quit();
        }catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
