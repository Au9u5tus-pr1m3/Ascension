public partial class Helios {
    // Use the actual input, graph, collision, travel clock and camera. No
    // Reset(), seat shortcut, position override or campaign writes in this run.
    async void CheckLesson(){
        bool capture=OS.HasFeature("movie");
        async System.Threading.Tasks.Task Hold(int frames=26){if(capture)await Frames(frames);}
        async System.Threading.Tasks.Task Frames(int frames,string name=null){
            for(int i=0;i<frames;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(name==null)return;
            using var img=GetViewport().GetTexture().GetImage();
            var folder=ProjectSettings.GlobalizePath("res://Views");System.IO.Directory.CreateDirectory(folder);
            if(img.SavePng(folder+"/"+name+".png")!=Error.Ok)throw new Exception("Screenshot failed");
            GD.Print(name);
        }
        void Verify(bool ok,string reason){
            if(!ok)throw new Exception($"{reason}: {feet} / {leg} / {Near()?.key} / warp {warp} elapsed {tripTime} remaining {Remaining} pause {paused} chart {chartOpen} atlas {atlas} clock {clockStop} sleep {SleepScreen}");
        }
        async System.Threading.Tasks.Task Until(Func<bool> condition,string note,int max=1600){
            for(int i=0;i<max&&!condition();i++)await Frames(1);
            Verify(condition(),note);
        }
        void Send(Key key,bool down)=>_Input(new InputEventKey{Pressed=down,Keycode=key,PhysicalKeycode=key});
        void Tap(Key key){Send(key,true);Send(key,false);}
        try{
            Verify(tutorial&&inPod&&wakeTime>=0,"pod");
            Verify(!beats.Any(b=>b.line.Contains("Mira"))&&beats.Any(b=>b.line.Contains("Lumen")),"identity");
            Verify(SolarAngle*412529.612 is >62 and <66 && IceGiant.Length()>OrbRadius,"Sun angle");
            GD.Print($"Sol {HomeRange:F3} AU / diameter {SolarAngle*412529.612:F2} arcsec");
            await Frames(4);
            for(int j=0;j<30&&wakeTime>=0;j++){
                if(capture&&wakeTime>=74)await Frames(60);
                Tap(Key.Space);await Frames(1);
            }
            Verify(inPod&&wakeTime<0,"dialogue");
            await Hold();Tap(Key.E);await Until(()=>!inPod,"release");
            await Frames(4,"146-route");
            await Hold(41);
            if(!capture){Tap(Key.Tab);await Frames(28);Tap(Key.E);Verify(route==null,"break guidance");}
            Tap(Key.Tab);await Until(()=>bridgeArrival,"physical bridge");
            await Frames(13,"147-bridge");
            await Until(()=>route==null&&AtGoal,"chair");await Hold();Tap(Key.E);
            Verify(seated&&!chartOpen,"helm");
            await Frames(16,"148-neptune");
            await Hold(46);Tap(Key.E);await Frames(15,"149-dyson");await Hold(44);
            Verify(scope,"optics");Tap(Key.E);await Hold();Tap(Key.Right);
            await Frames(10,"150-fleet");
            Verify(callsign==1&&!scope&&sawSol,"fleet");
            await Hold();Tap(Key.E);if(!capture)Tap(Key.Right);Verify(chartOpen&&SelectedGate==4&&registered,"Gate 4");
            await Hold(32);Tap(Key.L);for(int i=0;i<3;i++){await Hold(13);Tap(Key.Right);}
            await Until(()=>acquired==1,"spectrum");await Frames(2,"151-listen");await Hold();Tap(Key.Space);
            Verify(heard.Contains(4),"reading");await Hold(40);Tap(Key.Space);Tap(Key.F);
            await Until(()=>gateDelay==0,"window");Send(Key.Space,true);
            await Until(()=>leg==Transit.Outbound,"flight");Send(Key.Space,false);
            Verify(outside&&!chartOpen&&InFlight,"launch view");
            Tap(Key.F);Tap(Key.F);
            Verify(warp==2,"flight rate");
            await Frames(22,"170-launch");
            await Until(()=>CruiseFraction==1,"cruise",131);
            await Frames(11,"171-transit");
            Tap(Key.K);Verify(chartOpen,"flight chart");await Frames(3);Tap(Key.K);
            Verify(!chartOpen&&outside&&warp==2,"resume flight");
            await Until(()=>warp==0,"closure warning");
            Verify(InFlight&&Remaining>Ramp&&(news.Contains("warning",StringComparison.OrdinalIgnoreCase)||news.Contains("imminent")),"clock interruption");
            Tap(Key.F);Tap(Key.F);
            await Until(()=>leg==Transit.Approach,"approach");
            Verify(!chartOpen&&seated&&!outside&&warp==0,"bridge at approach");
            if(!capture)Tap(Key.Escape);Verify(leg==Transit.Approach,"safe approach");await Hold(90);
            Tap(Key.Space);await Until(()=>leg==Transit.Remote,"arrival");
            var wait=ep.Year;Tap(Key.Escape);await Frames(3);
            Verify(wait==ep.Year&&leg==Transit.Remote,"decision hold");
            for(int i=0;i<9;i++){
                if(i==4){Tap(Key.Right);await Frames(7,"153-landing");}
                await Hold();Tap(Key.Space);
                if(i<8&&!capture){var before=ep.Year;Tap(Key.P);await Frames(2);Verify(clockStop&&before==ep.Year,"pause");Tap(Key.P);}
                if(i==1){await Until(()=>Coverage>.58f,"thermal");await Frames(1,"152-thermal");}
                if(i==5)await Frames(5,"154-sample");
                await Until(()=>!TutorialBusy,"job "+i);
                if(i==3)Verify(Focus.Mask==15&&!Focus.Intelligent,"quiet world");
                if(i==6)Verify(cradles[0].Incoming.Count==1,"Cradle receipt");
                if(i==7)await Frames(2,"180-lab");
            }
            await Until(()=>delivered,"automatic return");
            Verify(ep.First==5&&siteChoice==1&&leg==Transit.Home&&visited.Contains(4)&&!Status("launch"),"safe home");
            await Frames(10,"155-recall");
            await Hold();Tap(Key.E);await Hold();Tap(Key.Tab);await Until(()=>route==null&&AtGoal,"research");await Hold();
            Tap(Key.E);await Until(()=>growTime>1.6f,"Grove link");
            await Frames(3,"156-grove");await Hold(52);Tap(Key.E);
            Verify(!tutorial&&sampleLinked&&lumenOpening&&groveRecords.Count==1&&stores==1&&knowledge==4,"handover");
            GD.Print("PASS pod to bridge, Dyson, registration, Listen, protected Gate 04, four scans, landing, collection, recall, research and free play");
            Close();
        }catch(Exception e){GD.PrintErr(e);Close(1);}
    }
}
