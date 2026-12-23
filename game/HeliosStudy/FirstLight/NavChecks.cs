public partial class Helios {
    bool navTest;
    bool transitReel;
    void TravelFilm(){
        const int rate=24;
        const float dt=1f/rate;
        int f=filmFrame++;
        if(f==rate*55){GD.Print("Filmed through "+leg);Close(leg==Transit.Remote?0:1);return;}
        void Tap(Key key)=>NavEvent(new InputEventKey{Pressed=true,Keycode=key});
        if(f==0)wakeTime=19;
        if(f==136){
            wakeTime=-1;Reset();ChangeSeat(true);occupancy=1;
        }
        if(f==174)Tap(Key.K);
        if(f==207)Tap(Key.L);
        if(f==221||f==232||f==244)Tap(Key.Right);
        if(f==254)Tap(Key.Space);
        if(f==266)Tap(Key.Key2);
        if(f>=266&&f<332)SpinSky(.0056f,.0004f);
        if(f==332)Tap(Key.L);
        if(f==372)Tap(Key.Key3);
        if(f>372&&f<410)SpinSky(-.0087f,-.002f);
        if(f==410)Tap(Key.Key1);
        if(f==422){Tap(Key.Space);Tap(Key.F);}
        if(f==450)Tap(Key.Space);
        if(f==473)Tap(Key.F);
        if(f>=516&&InFlight&&!SleepScreen&&Remaining>Ramp+1e-8&&tripTime>Ramp){Tap(Key.Z);Tap(Key.Space);}
        if(f>=600&&leg==Transit.Approach)Tap(Key.Space);
        timer+=dt;MissionStep(dt);TickSystems(dt);
        View();Refresh();Mixer();overlay.QueueRedraw();
    }

    async void RunNavigation(){
        try{
            async System.Threading.Tasks.Task Snap(string name){
                View();Refresh();overlay.QueueRedraw();
                for(int k=0;k<6;k++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(ProjectSettings.GlobalizePath($"res://Views/{name}.png"))!=Error.Ok)throw new Exception("Capture");
                GD.Print(name);
            }
            void Command(Key key,bool down=true)=>NavEvent(new InputEventKey{Pressed=down,Keycode=key});
            void WaitFor(Transit target){
                for(int i=0;i<14000&&leg!=target;i++)MissionStep(.043f);
                if(leg!=target)throw new Exception("Expected "+target+" from "+leg);
            }
            wakeTime=21;await Snap("134-waking");
            wakeTime=24.42f;await Snap("135-palm");
            Command(Key.Escape);MissionStep(.02f);
            Reset();ChangeSeat(true);occupancy=1;Command(Key.K);
            await Snap("136-solar");Command(Key.L);
            for(int i=0;i<90;i++)MissionStep(.033f);
            for(int i=0;i<3;i++)Command(Key.Right);
            await Snap("145-signal");Command(Key.Space);
            if(!heard.Contains(4))throw new Exception("Signal");
            Command(Key.Key2);for(int j=0;j<65;j++)MissionStep(.033f);await Snap("137-milky");
            Command(Key.L);for(int j=0;j<65;j++)MissionStep(.033f);await Snap("138-host");
            Command(Key.Key3);for(int j=0;j<83;j++)MissionStep(.033f);await Snap("139-deep");
            Command(Key.Key1);for(int j=0;j<90;j++)MissionStep(.033f);Command(Key.Space);await Snap("140-plot");Command(Key.Space);
            WaitFor(Transit.Outbound);MissionStep(.8f);Command(Key.P);
            var clock=ep.Year;MissionStep(.2f);if(clock!=ep.Year)throw new Exception("Pause drift");
            Command(Key.P);Command(Key.F);WaitFor(Transit.Approach);
            passage=3.7f;await Snap("141-approach");
            Command(Key.Space);passage=2.37f;await Snap("142-transit");
            WaitFor(Transit.Remote);await Snap("143-planet");
            Command(Key.K);Command(Key.F);Command(Key.F);WaitFor(Transit.Returning);WaitFor(Transit.Home);
            if(ep.First!=5||!visited.Contains(4)||chartOpen)throw new Exception("Return");
            Command(Key.K);await Snap("144-return");
            GD.Print("PASS Waking, hand, catalogue, Listen, plot, commit, pause, approach, crossing, arrival, recall and replacement gate");Close();
        }catch(Exception e){GD.PrintErr(e);Close(1);}
    }

    void CheckNavigation(){
        LoadSky();
        void Check(bool value,string message){if(!value)throw new Exception("Navigation: "+message);}
        Check(catalogue.Worlds.Count==6477&&catalogue.Hosts.Count==4868&&catalogue.Deep.Count==990,"sky counts");
        Check(catalogue.Local.Count(e=>!e.Located)==28,"unknown distances");
        foreach(var i in catalogue.Hosts.Values)Check(catalogue.Local[i].Planets.All(catalogue.Worlds.ContainsKey),"planet links");
        int[] schedule={1984,2006,2020,2050,2063,2103,2223,2240,2293,2332,2355,2395,2486,2606,2675,2795,2818,2835,2858,2949,2979};
        int[] angles={0,108,36,144,36,180,324,72,216,180,108,180,288,324,252,324,108,72,108,288,144};
        for(int i=0;i<schedule.Length;i++){
            var year=ep.End(i)+ep.E.Epoch-200000;
            Check(Math.Abs(year-schedule[i])<.51&&ep.Angle(i)==angles[i],$"schedule {i}: {year}");
        }
        Check(Math.Abs(ep.Sol-2.141555778)<1e-9,"Waking calendar");
        for(int i=4;i<=6;i++){
            Intercept p=ep.Read(i);
            double r=p.Ahead-p.Duration*ep.E.Sun;
            Check(Math.Abs(ep.Distance(p.Duration,p.Duration)-Math.Sqrt(r*r+ep.E.Offset*ep.E.Offset))<1e-7,"intercept");
            Check(Math.Abs(p.Range-new int[]{245,2017,7639}[i-4])<14,"departure range");
            Check(Math.Abs(p.Duration-new[]{136/365.25,3,11.2}[i-4])<.09,"travel time");
            Check(Math.Abs(p.Budget-new[]{2.6,39.8,151.6}[i-4])<.13,"budget");
            GD.Print($"EG {i}  {p.Left:F3} years  {p.Range:F1} AU  {p.Duration*ep.E.Days:F1} days  {p.Budget:F2} years free");
        }
        var sim=new Expedition(System.IO.Path.Combine(MissionRoot,"flight.json"));
        for(int n=4;n<130;n++){
            Check(sim.First==n&&sim.End(n+3)>sim.End(n+2),"replacement gate");
            double left=sim.End(n)-sim.Year;sim.Advance(left);
            Check(sim.First==n+1&&sim.Opening(n+3)==sim.Year,"retirement");
        }
        int losses=0,cases=0;
        foreach(var pair in catalogue.Worlds){
            var world=new SurveyWorld(pair.Key,pair.Value,null,cases++){Mask=15};
            if(world.Gas)continue;
            for(int i=0;i<3;i++)if(world.Risk(i,0)>=surveyRules.DangerLimit)losses++;
        }
        Check(losses<=surveyRules.LostCarefulMax,"losses on first push at scanned sites");
        Check(surveyRules.Worlds.All(w=>catalogue.Local[catalogue.Echo(w.Gate,ep.E.Seed)].Planets.Contains(w.Name)),"scenario host links");
        var safe=surveyRules.Worlds.Single(w=>w.Gate==4);
        Check(safe.Society==0,"Gate 04 protected");
        var bayA=new Cradle();var bayB=new Cradle();
        var item=new Specimen("test","trace",false);
        bayA.Cleared.Add(item);bayB.Cleared.Add(item);bayA.Seal();
        Check(bayA.Load==0&&bayA.Sealed&&bayB.Load==1&&!bayB.Sealed,"Cradle isolation");
        GD.Print($"PASS {cases} worlds checked, {losses} losses with scanned first collection, Cradle isolation");
        GD.Print("PASS catalogue, planet links, gate dates 0-20, calendar, intercepts, 126 closures");
    }
}
