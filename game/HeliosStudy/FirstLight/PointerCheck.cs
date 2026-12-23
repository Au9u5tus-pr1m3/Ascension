public partial class Helios {
    async void CheckPointer(){
        async System.Threading.Tasks.Task Frames(int n,string name=null){
            for(int i=0;i<n;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(name==null)return;
            using var frame=GetViewport().GetTexture().GetImage();
            if(frame.SavePng(ProjectSettings.GlobalizePath("res://Views/"+name+".png"))!=Error.Ok)throw new Exception(name);
            GD.Print(name);
        }
        void Check(bool ok,string s){
            if(!ok)throw new Exception($"{s} / {chartLevel} {goalLevel} {studyId} {leg} {Remaining} {unavailable}");
        }
        void Tap(Key key){
            foreach(bool down in new[]{true,false})_Input(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
        }
        P Screen(P p){
            var size=GetViewport().GetVisibleRect().Size;
            return (p-new P(800,450))*Min(size.X/1600,size.Y/900)+size*.5f;
        }
        void Wheel(P p,float delta=1)=>_Input(new InputEventMouseButton{ButtonIndex=delta>0?MouseButton.WheelUp:MouseButton.WheelDown,
            Position=Screen(p),Factor=Abs(delta),Pressed=true});
        try{
            Reset();ChangeSeat(true);occupancy=1;
            if(OS.HasFeature("movie")){
                // Capture from coast through the real stop, confirmation and handoff.
                flightGate=4;Depart();Tap(Key.V);
                for(int i=0;i<12000&&Remaining>Ramp+ep.E.TransitDaysPerSecond/ep.E.Days;i++)MissionStep(.05f);
                Check(seated&&InFlight&&CruiseFraction==1,"coast");
                while(InFlight)await Frames(1);
                Check(leg==Transit.Approach,"arrival");
                await Frames(31);Tap(Key.Space);
                while(CrossingGate)await Frames(1);
                await Frames(32);
                Check(leg==Transit.Remote,"survey");Close();return;
            }
            Tap(Key.K);
            await Frames(6);
            await Frames(2,"203-chart");
            var empty=new P(79,320);var before=camera.Transform;
            Wheel(empty);await Frames(3);
            Check(!Studying&&before==camera.Transform&&unavailable>0,"empty space moved");
            var saturn=landmarks.Single(h=>h.Kind==SkyMark.Planet&&h.Id==5);
            Check(saturn.At.DistanceTo(mapCentre)>40,"off-axis target");
            Wheel(saturn.At);await Frames(20,"191-saturn");
            Check(Studying&&studyId==5&&ProjectMap(study.Position,out var centre)&&centre.DistanceTo(mapCentre)<2,"Saturn projection");
            Wheel(mapCentre+new P(55,28));await Frames(20);
            Check(studyOffset.X<0&&zoomGoal==2,"cursor pivot");
            Wheel(mapCentre,-2);await Frames(26);
            Check(!Studying&&before==camera.Transform,"map recovery");
            chartShift=new(53,-29);SpinSky(.12f,-.03f);await Frames(3);
            foreach(int id in new[]{4,7,8,0,1,2,3,6}){
                var hit=landmarks.Single(h=>id==8?h.Kind==SkyMark.Sun:h.Kind==SkyMark.Planet&&h.Id==id);
                var pos=hit.Label.HasArea()?hit.Label.GetCenter():hit.At;
                Wheel(pos);
                Check(Studying&&studyId==id,"pick body "+id+" got "+Pick(pos));
                await Frames(18,id switch{4=>"192-jupiter",7=>"193-neptune",8=>"202-sol",_=>null});
                Tap(Key.Escape);await Frames(3);
            }
            var gate=gatePicks.First();
            Wheel(gate.at);await Frames(6);
            Check(Studying&&studyId==GateStudy,"gate");
            Tap(Key.Escape);Tap(Key.Home);await Frames(4);
            chartLevel=goalLevel=4.96f;await Frames(3);
            var target=picks.First(p=>p.index<catalogue.Hosts.Count&&p.at.DistanceTo(mapCentre)>70&&
                Pick(p.at).Kind==SkyMark.Host&&Pick(p.at).Id==p.index&&catalogue.Worlds[catalogue.Local[p.index].Planets[0]].radius_e>0);
            Wheel(target.at);await Frames(18,"194-radius");
            Check(StudyHost&&skyChoice==target.index,"exoplanet");
            Wheel(mapCentre);await Frames(19);before=camera.Transform;Wheel(mapCentre);
            await Frames(4);Check(unavailable>0&&camera.Transform==before,"limit moved");
            Tap(Key.Escape);Tap(Key.Escape);
            Inspect(1,catalogue.Local.FindIndex(e=>!e.Located));
            await Frames(2);before=camera.Transform;Tap(Key.Space);await Frames(3);
            Check(unavailable>0&&!Studying&&camera.Transform==before,"missing distance");
            Inspect(1,catalogue.Local.FindIndex(e=>e.Located&&e.Planets.Length>0&&catalogue.Worlds[e.Planets[0]].radius_e==null));
            Tap(Key.Space);await Frames(3,"195-unavailable");
            Check(unavailable>0&&!Studying&&camera.Transform==before,"missing measurement");
            GD.Print("PASS all eight NASA planets, Sol, cursor pivot, return, gate, archive radius, no data and limits");
            HideChart();ChangeSeat(true);flightGate=4;Depart();Tap(Key.V);
            for(int i=0;i<12000&&Remaining>Ramp+1e-10;i++)MissionStep(.05f);
            Check(InFlight&&Remaining<=Ramp+1e-10&&seated&&!outside,"brake start");
            int pulses=0;float speed=1,drive=0;
            for(int i=0;i<300&&InFlight;i++){
                MissionStep(.05f);View();PositionPortal();
                if(drive<=0&&Bow>0)pulses++;
                Check(CruiseFraction<=speed+1e-6f&&speed-CruiseFraction<.022,"speed step");
                speed=CruiseFraction;drive=Bow;
            }
            Check(pulses==1&&leg==Transit.Approach&&speed==0&&Bow==0,"single stop");
            var held=portal.Transform;
            for(int i=0;i<100;i++){
                MissionStep(.05f);View();PositionPortal();
                Check(Bow==0&&portal.Transform==held,"gate drift or second burn");
            }
            await Frames(5,"196-hold");Tap(Key.Space);
            foreach(var shot in new[]{(.32f,"197-streaks"),(.55f,"198-passage"),(.74f,"199-exit"),(.95f,"200-reveal")}){
                while(CrossingGate&&Crossing<shot.Item1)await Frames(1);
                Check(CrossingGate&&slipField.Visible,"crossing layer");await Frames(1,shot.Item2);
            }
            await Frames(10,"201-survey");
            Check(leg==Transit.Remote&&!slipField.Visible,"exit handoff");
            GD.Print("PASS smooth single brake, five-second hold, gate entry, travel and reveal");Close();
        }catch(Exception ex){GD.PrintErr(ex);Close(1);}
    }
}
