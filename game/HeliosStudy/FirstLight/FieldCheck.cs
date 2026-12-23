public partial class Helios {
    // Integration check through real input and mission timing. Only the
    // interstellar leg is elided here, it has its own --cosmos-test.
    async void CheckFieldwork(){
        async System.Threading.Tasks.Task Photo(string name){
            for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var snap=GetViewport().GetTexture().GetImage();
            if(snap.SavePng(ProjectSettings.GlobalizePath($"res://Views/{name}.png"))!=Error.Ok)throw new Exception(name);
        }
        void Check(bool ok,string reason){
            if(!ok)throw new Exception($"{reason} / {leg} {station} {row} {Focus.Name} {news} {DaysLeft}");
        }
        void Tap(params Key[] keys){
            foreach(Key k in keys)foreach(bool down in new[]{true,false})_Input(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down});
        }
        void Run(double seconds){
            for(int i=0;i<(int)Math.Ceiling(seconds*20);i++){MissionStep(.05f);UpdateIntegration();}
        }
        void Enter(int gate){
            Reset();ChangeSeat(true);flightGate=gate;StartCrossing(false);Run(5.3);
            Check(leg==Transit.Remote&&Focus.Mask==0&&!Focus.Intelligent,"unknown on arrival");
        }
        try{
            Enter(5);
            Tap(Key.Down,Key.Down,Key.Space);Run(2.1);
            Check(Focus.Mask==4&&Focus.Intelligent&&Focus.Carrier&&Focus.Exposure==0,"isolated carrier");
            await Photo("182-carrier");
            Tap(Key.Key5,Key.Space);Run(3.4);
            Check(Focus.Record==0&&Focus.Exposure==0,"passive signal");
            Tap(Key.Space,Key.Down,Key.Down,Key.Space);await Photo("183-decode");
            Tap(Key.Down,Key.Down,Key.Down,Key.Space);
            Check(Focus.Glossary.Count==3,"report mapping");
            Tap(Key.Space);Run(3.4);
            Tap(Key.Space,Key.Down,Key.Space);
            Check(Focus.Glossary.Count==5,"second message");
            Tap(Key.Space);Run(3.4);
            Tap(Key.Down,Key.Space);
            Check(Focus.Understanding>=surveyRules.Handover,"handover");
            double before=Focus.Understanding;
            Run(1);
            Check(Focus.Understanding>before,"automatic translation");
            Tap(Key.Key2,Key.Space);Run(.5);
            await Photo("184-descent");
            Tap(Key.Key2,Key.Down,Key.Space);
            Check(AvailableCraft==22&&parties.Count==2,"two teams");
            Tap(Key.K,Key.Down,Key.Space,Key.Space);Run(4);
            Check(Focus.Mask==1&&worlds[0].Mask==4&&parties.All(t=>t.State==LegState.Reporting),"parallel survey");
            Tap(Key.Key3,Key.Space);Run(3.1);
            Check(SelectedParty.Count==1,"push");
            Tap(Key.Space);Run(3.9);
            Check(AvailableCraft==23&&cradles[0].Incoming.Count==1,"sample returned");
            Tap(Key.Key4,Key.Space);Run(1.9);
            Check(cradles[0].Incoming.Peek().Tested,"test results");
            bool toxic=cradles[0].Incoming.Peek().Unstable;
            if(toxic)Tap(Key.Up);
            Tap(Key.Space);
            Check(cradles[0].Sealed==toxic,"lab decision");
            Tap(Key.R,Key.Space);Run(5.4);
            Check(leg==Transit.Home&&stores==1&&knowledge==2,"bank exactly once");
            Enter(6);
            Tap(Key.Down,Key.Down,Key.Space);Run(2.1);
            Check(!Focus.Intelligent&&!Focus.Carrier,"silence inconclusive");
            Tap(Key.Down,Key.Space);Run(3);
            Check(Focus.Intelligent&&!Focus.Carrier,"pre-radio fires");
            await Photo("185-hearths");
            Tap(Key.Key5,Key.Space);Run(3.4);
            Check(Focus.Exposure==12&&Focus.Record==0,"probe exposure");
            Tap(Key.Key2,Key.Down,Key.Down,Key.Space);Run(4);
            Tap(Key.Space);Run(3.2);
            Check(SelectedParty.Count==1,"first field collection");
            Tap(Key.Up,Key.Up);
            await Photo("186-stress");
            Tap(Key.Space);
            Check(losses==1&&AvailableCraft==23,"warned loss");
            Tap(Key.Key6,Key.Down,Key.Space);Run(6.1);
            Tap(Key.Down,Key.Space);Run(8.6);
            Check(AvailableCraft==24&&haul==2,"forge recovery");
            fuel=surveyRules.Reserve+1;Tap(Key.Key1,Key.Space);
            Check(lowWarning&&leg==Transit.Remote,"warning before withdrawal");
            Tap(Key.Space);Run(6);
            Check(leg==Transit.Home,"protected withdrawal");
            fuel=72;Enter(5);
            int hazard=2-Focus.Seed%3;
            Tap(Key.Key2);
            for(int i=0;i<hazard;i++)Tap(Key.Down);
            Tap(Key.Space);Run(4);Tap(Key.Space);Run(3.1);Tap(Key.Space);Run(4);
            Check(cradles[0].Incoming.Peek().Unstable,"unsafe trace");
            Tap(Key.Key4,Key.Space);Run(1.9);
            Check(row==2&&cradles[0].Incoming.Peek().Tested,"isolation recommended");
            await Photo("190-danger");
            Tap(Key.Up,Key.Space);
            Check(cradles[0].Sealed&&cradles[0].Load==0&&!cradles[1].Sealed,"contamination contained");
            int archived=groveRecords.Count;
            Tap(Key.R,Key.Space);Run(5.5);
            Check(groveRecords.Count==archived,"no contaminated cargo banked");
            Enter(5);
            Tap(Key.Key2,Key.Space);Run(4);
            Check(Focus.Seen&&Focus.Exposure==45,"unshielded landing");
            Tap(Key.Down,Key.Space);Run(3.1);
            Check(SelectedParty.Count==0&&SelectedParty.State==LegState.Reporting,"hold");
            Tap(Key.Space);Run(3.1);Tap(Key.R,Key.Space);Run(5.5);
            Check(sealedCargo.Count==1&&leg==Transit.Home,"recall untested cargo");
            flightGate=5;Depart();Run(8.2);
            Tap(Key.Tab,Key.Up,Key.Up,Key.Space,Key.Space);
            Check(labReview&&Locker.Tested,"quarantine aboard");
            await Photo("187-quarantine");
            if(Locker.Unstable)Tap(Key.Right);
            Tap(Key.Space,Key.Up,Key.Space);
            Check(!labReview&&Locker==null&&double.IsFinite(calibratedAt),"quarantine and funded research");
            Tap(Key.Tab,Key.G);
            int goal=Array.FindIndex(points,p=>p.key=="optic");
            for(int i=0;i<points.Length&&selected!=goal;i++)Tap(Key.Down);
            Tap(Key.E);
            for(int i=0;i<1200&&route!=null;i++){
                UpdateMove(.05f);MissionStep(.05f);
            }
            Check(!atlas&&!seated&&!outside&&Near()?.key=="optic","walk-up optics");
            Tap(Key.E);
            Check(Status("optic"),"use station under way");
            await Photo("188-optics");
            double live=ep.Year;
            for(int i=0;i<220;i++){TickSystems(.05f);MissionStep(.05f);}
            Check(packet==1&&ep.Year>live,"work completes under way");
            Tap(Key.Tab);
            for(int j=0;j<100&&!atThreshold;j++){warp=2;Run(5);}
            Check(integrated&&duties&&atThreshold&&!seated,"arrival keeps work open");
            await Photo("189-hold");
            Tap(Key.K);
            Check(leg==Transit.Approach&&!duties&&seated,"accept helm");
            GD.Print("PASS quarantine, physical controls in transit, research, station completion and arrival hold");
            GD.Print("PASS concurrent survey, radio, pre-radio, reports, Cradles, return, loss, rebuilding and fuel reserve");
            Close();
        }catch(Exception err){GD.PrintErr(err);Close(1);}
    }
}
