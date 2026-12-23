public partial class Helios {
    async void CheckCosmos(){
        bool movie=OS.HasFeature("movie");
        async System.Threading.Tasks.Task Frames(int n,string name=null){
            for(int i=0;i<n;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(name==null||movie)return;
            using var frame=GetViewport().GetTexture().GetImage();
            if(frame.SavePng(ProjectSettings.GlobalizePath("res://Views/"+name+".png"))!=Error.Ok)throw new Exception(name);
            GD.Print(name);
        }
        void Expect(bool ok,string msg){
            if(!ok)throw new Exception($"{msg} / {chartLevel} {goalLevel} {leg} {feet} {route?.Count} {Remaining} {news}");
        }
        async System.Threading.Tasks.Task Until(Func<bool> done,string check,int limit=440){
            for(int i=0;i<limit&&!done();i++)await Frames(1);
            Expect(done(),check);
        }
        void KeyDown(Key k,bool down)=>_Input(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down});
        void Tap(Key k){KeyDown(k,true);KeyDown(k,false);}
        P Pos(P p){
            var size=GetViewport().GetVisibleRect().Size;
            return (p-new P(800,450))*Min(size.X/1600,size.Y/900)+size*.5f;
        }
        void Click(MouseButton b,P p,bool down=true)=>_Input(new InputEventMouseButton{ButtonIndex=b,Position=Pos(p),Pressed=down});
        void Wheel(int ticks,P? point=null){
            for(int i=0;i<Abs(ticks);i++)Click(ticks>0?MouseButton.WheelUp:MouseButton.WheelDown,point??mapCentre);
        }
        async System.Threading.Tasks.Task FrameAt(float u,string name){
            goalLevel=u;await Until(()=>chartLevel==u,name);
            await Frames(movie?13:5,name);
        }
        try{
            Reset();ChangeSeat(true);occupancy=1;Tap(Key.K);
            await Frames(movie?44:8,"159-system");
            Expect(gatePicks.Count==3&&chartOpen&&camera.Projection==Camera3D.ProjectionType.Perspective,"three projected gates");
            foreach(int slot in new[]{1,2,0}){
                var point=gatePicks.First(p=>p.slot==slot).at;
                Click(MouseButton.Left,point);Click(MouseButton.Left,point,false);
                Expect(SelectedGate==slot+4,"mouse pick");
                await Frames(movie?8:1);
            }
            var last=gatePicks[0].at;
            Click(MouseButton.Left,mapCentre);
            for(int i=0;i<15;i++){
                _Input(new InputEventMouseMotion{Position=Pos(mapCentre),Relative=new P(7,-4)});
                await Frames(1);
            }
            Click(MouseButton.Left,mapCentre,false);
            Expect(gatePicks[0].at.DistanceTo(last)>5,"orbital parallax");
            Tap(Key.Home);await Frames(3);
            var ark=landmarks.Single(q=>q.Kind==SkyMark.Ark);
            Expect(Pick(ark.At).Kind==SkyMark.Ark,"Ark overlap with "+Pick(ark.At));
            Wheel(21,ark.At);
            await Until(()=>chartLevel==MinLevel,"wheel to hull");
            await Frames(movie?35:7,"160-hull");
            Expect((camera.CullMask&1u)!=0,"actual model");
            await FrameAt(-2.095f,"161-neptune");
            await FrameAt(.15f,"162-park");
            await FrameAt(1.74f,"163-orbits");
            Tap(Key.Key1);await Frames(movie?29:13);
            await FrameAt(4.96f,"164-stars");
            await FrameAt(DiscLevel,"165-disc");
            for(int j=0;j<(movie?50:10);j++){SpinSky(.021f,-.007f);await Frames(1);}
            await Frames(3,"166-tilt");
            await FrameAt(10.85f,"167-deep");
            Wheel(-12);await Until(()=>chartLevel==MaxLevel,"wheel to horizon");
            await Frames(movie?22:8,"168-web");
            for(int j=0;j<(movie?44:10);j++){SpinSky(-.016f,.006f);await Frames(1);}
            Tap(Key.D);Expect(SelectedGate==5,"wide gate controls");
            Tap(Key.A);Wheel(29,landmarks.Single(q=>q.Kind==SkyMark.Home).At);
            await Until(()=>chartLevel==goalLevel,"continuous return");
            Tap(Key.Home);await Frames(12);
            Tap(Key.Space);Tap(Key.F);await Frames(9,"169-course");
            await Until(()=>gateDelay==0,"window");KeyDown(Key.Space,true);
            await Until(()=>InFlight,"ignition");KeyDown(Key.Space,false);
            Expect(!chartOpen&&outside&&camera.CullMask==normalMask&&camera.Environment==null,"release map camera");
            await Frames(movie?45:38,"172-depart");
            await Frames(movie?95:58,"173-engines");
            await Until(()=>CruiseFraction==1,"0.01 c");
            await Frames(movie?29:3,"174-coast");
            Tap(Key.V);await Frames(movie?32:4,"175-bridge");
            if(!movie){
                var departureTime=ep.Year;
                Tap(Key.Tab);Tap(Key.Space);await Frames(23,"181-operations");
                Expect(duties&&Status("scrap")&&ep.Year>departureTime,"productive flight");
                Tap(Key.Tab);Tap(Key.G);
                double mapTime=ep.Year;await Frames(48);
                Expect(!duties&&atlas&&!seated&&ep.Year>mapTime&&stock==4,"deck map and recovery");
                Tap(Key.G);
                Tap(Key.C);await Until(()=>route==null,"walk to bunk",1150);
                Expect(AtBed&&!seated,"bunk access");
                Tap(Key.E);Expect(resting&&sleepMenu,"bed use");
                Tap(Key.D);Tap(Key.Space);await Frames(19);Tap(Key.P);double freeze=ep.Year;
                await Frames(3);Expect(ep.Year==freeze,"pause sleep");Tap(Key.P);
                double start=sleepStart;await Until(()=>!asleep,"seven-day wake");
                Expect(Math.Abs((tripTime-start)*ep.E.Days-7)<.06,"actual sleep length");
                Tap(Key.E);
            }else Tap(Key.Z);
            Expect(sleepMenu,"sleep prompt");await Frames(movie?28:5,"176-duration");Tap(Key.Space);
            await Frames(21,"177-sleep");
            await Until(()=>!asleep,"first wake");
            Expect(InFlight&&Remaining>Ramp&&warp==0&&news.Contains("Gate 04"),"interrupted on alert");
            await Frames(movie?32:5);
            Tap(Key.Z);Tap(Key.Space);
            await Until(()=>!asleep,"wake before braking");Expect(seated&&!outside&&InFlight,"arrive awake");
            await Frames(movie?57:17,"178-brake");
            await Until(()=>leg==Transit.Approach,"approach");await Frames(movie?96:65,"179-threshold");
            Expect(Math.Abs(ep.Year-leftHome-departure.Duration)<1e-8,"one flight clock");
            GD.Print("PASS 3D orbit, three mouse picks, hull to horizon and back, main drives, coast, optional sleep, alert, brake and approach");Close();
        }catch(Exception ex){GD.PrintErr(ex);Close(1);}
    }
}
