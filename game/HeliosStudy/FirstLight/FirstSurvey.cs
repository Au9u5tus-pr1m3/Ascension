public partial class Helios {
    enum Station { Scans, Sites, Teams, Lab, Signals, Fleet, Worlds, Recall }
    static readonly string[] passes={"Atmosphere","Heat","Radio","Night side"};
    static readonly string[] specimens={"Tidal colony","Vent colony","Ice colony"};
    FieldRules surveyRules;
    readonly List<SurveyWorld> worlds=new();
    readonly List<Party> parties=new();
    readonly List<Node3D> landers=new();
    readonly Cradle[] cradles={new(),new()};
    readonly List<Specimen> sealedCargo=new();
    readonly HashSet<(int gate,string planet,int pass)> studied=new();
    int planetIndex,siteChoice,teamIndex,labIndex,losses,serial,pass=-1,shown=-1;
    int scanGain,haul;
    float growTime;
    bool sampleLinked,lowWarning,finalCall;
    double surveyStart,recallDays,scanLeft,labLeft,signalLeft,jobLeft;
    int job=-1,testingBay;
    SurveyWorld Focus=>worlds[planetIndex];
    SurveyWorld scanning,recording;
    Station station;
    int row;
    int ExposureLevel=>worlds.Max(p=>p.Exposure);
    Party SelectedParty=>parties.Count==0?null:parties[Math.Min(teamIndex,parties.Count-1)];
    int AvailableCraft=>surveyRules.Fleet-losses-parties.Count;
    double DaysLeft=>Math.Max(0,(ep.End(flightGate)-ep.Year)*ep.E.Days);
    bool sweeping=>scanning!=null;
    float Coverage=>sweeping?Sat(1-(float)(scanLeft/surveyRules.PassDays[pass])):0;
    bool TutorialBusy=>recallDays>0||sweeping||labLeft>0||parties.Any(t=>t.State!=LegState.Reporting);
    void PrepareArrival(){
        LoadSky();
        worlds.Clear();parties.Clear();
        var run=surveyRules.Worlds.FirstOrDefault(p=>p.Gate==flightGate);
        var entry=catalogue.Local[catalogue.Echo(flightGate,ep.E.Seed)];
        var rng=new System.Random(unchecked(ep.E.Seed+flightGate*91));
        foreach(string id in entry.Planets.OrderByDescending(id=>id==run?.Name)){
            int seed=rng.Next(100000);
            if(!tutorial||id==run?.Name)
                worlds.Add(new SurveyWorld(id,catalogue.Worlds[id],id==run?.Name?run:null,seed));
        }
        planetIndex=0;
        SetSurveySurface();
        worldMap.SetShaderParameter("layer",0);
        worldMap.SetShaderParameter("sweep",1f);
    }
    void StartSurvey(){
        var entry=catalogue.Local[catalogue.Echo(flightGate,ep.E.Seed)];
        for(int j=0;j<2;j++)cradles[j]=new();
        planetIndex=siteChoice=teamIndex=labIndex=losses=serial=scanGain=haul=0;
        pass=shown=job=-1;scanning=recording=null;
        labLeft=scanLeft=signalLeft=jobLeft=0;surveyStart=ep.Year;
        lookup["launch"].on=lookup["scout"].on=false;
        lowWarning=finalCall=clockStop=false;warp=0;newsAge=0;
        if(!tutorial&&worlds.All(x=>x.Gas)&&studied.Add((flightGate,entry.Name,-1)))scanGain=1;
        if(tutorial)fuel=Max(fuel,surveyRules.Reserve+surveyRules.PassFuel.Sum()+surveyRules.RoundTripFuel+1);
        Input.MouseMode=Input.MouseModeEnum.Visible;
        SwitchTo(Station.Scans);
        if(fuel<=surveyRules.Reserve)WarnFuel();
    }
    void Alert(string text){warp=0;FlashNews(text);}
    void SwitchTo(Station next,int choice=0){
        station=next;row=choice;
        if(station==Station.Teams&&SelectedParty!=null){
            planetIndex=worlds.IndexOf(SelectedParty.Planet);
            if(!tutorial&&SelectedParty.State==LegState.Reporting&&SelectedParty.Count>0)row=2;
        }
        shown=next==Station.Scans&&Focus.Passed(choice)?choice:-1;
        if(next==Station.Sites)siteChoice=choice;
        if(next==Station.Lab&&labLeft<=0&&cradles[labIndex].Incoming.Count==0)labIndex=1-labIndex;
    }
    void WarnFuel(){
        lowWarning=true;Alert("Return reserve    /    Further fuel use forces recall");
    }
    bool Spend(int amount){
        if(fuel-amount<surveyRules.Reserve){
            if(!lowWarning){WarnFuel();return false;}
            Recall("Fuel reserve    /    Automatic withdrawal");return false;
        }
        fuel-=amount;lowWarning=false;
        if(fuel<=surveyRules.Reserve)WarnFuel();
        return true;
    }
    void BeginScan(int index){
        if(Focus.Passed(index)){shown=index;return;}
        if(sweeping){Alert("Orbital array in use");return;}
        if(!Spend(surveyRules.PassFuel[index]))return;
        scanning=Focus;pass=index;scanLeft=surveyRules.PassDays[index];shown=index;
    }
    void FinishScan(){
        SurveyWorld planet=scanning;scanning=null;planet.Mask|=1<<pass;
        if(studied.Add((flightGate,planet.Name,pass)))scanGain++;
        if(planet==Focus)shown=pass;
        Alert(planet.Name+"    /    "+planet.Finding(pass));
        if(tutorial){
            if(planet.Mask==15)SwitchTo(Station.Sites);
            else row=Enumerable.Range(0,4).First(i=>!planet.Passed(i));
        }
    }
    void Expose(SurveyWorld planet,int amount){
        if(planet.Society==0)return;
        int old=planet.Exposure;planet.Exposure=Math.Min(100,old+amount);
        if(planet.Exposure==100&&old!=100){
            planet.Seen=true;Alert("Fleet detected    /    Surface watches your orbit");
        }
    }
    void Deploy(int i){
        if(Focus.Gas||Focus.Worked[i]||AvailableCraft<=0||parties.Any(t=>t.Site==i&&t.Planet==Focus))return;
        if(!Spend(surveyRules.RoundTripFuel))return;
        var t=new Party{Site=i,Planet=Focus,ID=++serial};
        siteChoice=i;teamIndex=parties.Count;parties.Add(t);
        t.Start(LegState.Descending,surveyRules.FlightDays);
        lookup["launch"].on=true;SwitchTo(Station.Teams);
        if(Focus.Society!=0){
            bool blind=Focus.Blind;
            Expose(Focus,blind?45:Focus.Society*4);
            if(blind){Focus.Seen=true;Alert("Surface observers spotted an unshielded descent");}
        }
    }
    void Decide(Party t,int choice){
        if(t.State!=LegState.Reporting)return;
        if(choice==2){t.Start(LegState.Returning,surveyRules.FlightDays);return;}
        if(choice==1){t.Start(LegState.Holding,surveyRules.ReportDays);return;}
        if(!tutorial&&t.Planet.Risk(t.Site,t.Count)>=surveyRules.DangerLimit){
            losses++;t.Planet.Worked[t.Site]=true;RemoveParty(t);
            Alert($"D{t.ID:00} lost    /    Structural limit exceeded");return;
        }
        Expose(t.Planet,t.Planet.Society*5);
        t.Start(LegState.Sampling,surveyRules.ReportDays);
    }
    void RemoveParty(Party t){
        parties.Remove(t);teamIndex=Math.Clamp(teamIndex,0,Math.Max(0,parties.Count-1));
        lookup["launch"].on=parties.Count>0;
        if(station==Station.Teams)SwitchTo(Station.Teams);
    }
    void Recover(Party t){
        if(t.Count>0)t.Planet.Worked[t.Site]=true;
        haul+=t.Count;
        for(int i=0;i<t.Count&&t.Planet.Life;i++){
            int bay=cradles[0].Sealed?1:cradles[1].Sealed?0:cradles[0].Load<=cradles[1].Load?0:1;
            if(cradles[bay].Sealed)break;
            var sample=new Specimen(t.Planet.Name,t.Planet.Sample(t.Site),!tutorial&&(i+t.Site+t.Planet.Seed)%3==2);
            cradles[bay].Incoming.Enqueue(sample);
        }
        RemoveParty(t);
        Alert($"D{t.ID:00} aboard    /    {t.Count} materials    /    "+(t.Planet.Life&&t.Count>0?
            cradles.All(c=>c.Sealed)?"Both Cradles sealed":"Check the Cradles":"No living sample"));
        if(tutorial)SwitchTo(Station.Lab);
    }
    void TeamStep(Party t,double days){
        if(t.State==LegState.Reporting)return;
        t.Left=Math.Max(0,t.Left-days);if(t.Left>0)return;
        if(t.State==LegState.Returning){Recover(t);return;}
        if(t.State==LegState.Sampling)t.Count++;
        t.State=LegState.Reporting;
        Alert($"D{t.ID:00}    /    {t.Planet.Site(t.Site)}    /    Report ready");
        if(t==SelectedParty&&station==Station.Teams)row=!tutorial&&t.Count>0?2:0;
    }
    void HandleSample(int operation){
        Cradle c=cradles[labIndex];
        if(labLeft>0||!c.Incoming.TryPeek(out var s))return;
        if(operation==0){
            if(!s.Tested){testingBay=labIndex;labLeft=surveyRules.LabDays;}
            return;
        }
        c.Incoming.Dequeue();
        if(operation==2)Alert(s.Unstable?"Hazard isolated":"Viable piece discarded");
        else if(s.Unstable){
            int lost=c.Load+1;c.Seal();
            Alert($"Contamination    /    Cradle {labIndex+1} sealed    /    {lost} lost");
        }else{
            c.Cleared.Add(s);Alert("Cleared    /    "+s.Label+" ready for the Grove");
        }
        row=0;
        if(tutorial){
            recallDays=DaysLeft;
            Alert("Sample secure    /    Advancing to the Gate 04 recall");
        }
    }
    void Recall(string reason){
        if(leg!=Transit.Remote)return;
        StartCrossing(true);FlashNews(reason);
    }
    void PackExpedition(){
        // A recall collects each team's completed work once. No credit for
        // a push still in progress. Untested cargo stays in quarantine.
        foreach(var t in parties.ToArray())Recover(t);
        foreach(var c in cradles){
            foreach(var item in c.Cleared)groveRecords.Add(item.Record);
            sealedCargo.AddRange(c.Incoming);
        }
        knowledge+=scanGain;stores+=haul;
        foreach(var lander in landers)lander.Visible=false;
        scanning=recording=null;job=-1;
        worldMap.SetShaderParameter("layer",0);
        Input.MouseMode=Input.MouseModeEnum.Captured;
        lookup["launch"].on=false;
    }
    void StartJob(int i){
        if(job!=-1)return;
        if(i==2){
            if(losses<1||haul+stores<surveyRules.RebuildCost)return;
            int use=Math.Min(haul,surveyRules.RebuildCost);haul-=use;stores-=surveyRules.RebuildCost-use;
        }
        job=i;jobLeft=i==2?34:24;
    }
    void SurveyStep(float dt){
        if(tutorial&&recallDays>0){
            double step=Math.Min(DaysLeft,dt*recallDays/5);
            TickClock(step/ep.E.Days);
            if(DaysLeft<1e-7){
                TickClock(Math.Max(0,ep.End(flightGate)-ep.Year));
                recallDays=0;Recall("Gate 04 closed    /    Atlas recalled the fleet");
            }
            return;
        }
        if(tutorial&&!TutorialBusy)return;
        double days=Math.Min(DaysLeft,dt*rates[warp]*ep.E.SurveyDaysPerSecond);
        // Stop the fast clock at the next completion, including parallel orders.
        foreach(double d in new[]{scanLeft,signalLeft,labLeft,jobLeft})if(d>0)days=Math.Min(days,d);
        foreach(var t in parties)if(t.Left>0)days=Math.Min(days,t.Left);
        TickClock(days/ep.E.Days);
        if(sweeping&&(scanLeft-=days)<=0)FinishScan();
        foreach(var t in parties.ToArray())TeamStep(t,days);
        if(labLeft>0&&(labLeft-=days)<=0&&cradles[testingBay].Incoming.TryPeek(out var sample)){
            sample.Tested=true;Alert("Cradle "+(testingBay+1)+"    /    "+sample.Pattern);
            if(station==Station.Lab&&labIndex==testingBay)row=tutorial?0:sample.Unstable?2:1;
        }
        if(job!=-1&&(jobLeft-=days)<=0){
            if(job==0){fuel=Min(100,fuel+24);lowWarning=false;}
            if(job==1)haul+=6;
            if(job==2)losses--;
            Alert(new[]{"Harvester returned    /    Fuel replenished","Forge returned    /    Six materials","Replacement ready"}[job]);job=-1;
        }
        SignalStep(days);
        if(tutorial)return;
        if(!finalCall&&DaysLeft<=45){finalCall=true;Alert("Final warning    /    Automatic recall in 45 days");}
        if(DaysLeft<1e-7||ep.First>flightGate)Recall("Window closed    /    Fleet recalled");
    }
    void LinkSample(){
        if(groveRecords.Count==0)return;
        if(!Status("research"))Operate(lookup["research"]);else Imprint("research");
        sampleLinked=true;growTime=0;
        var bay=benches["research"];
        yaw=lookup["research"].angle;pitch=-.164f;
        var medium=ShaderAt("FirstLight/grove");
        medium.SetShaderParameter("strain",(float)siteChoice);
        AddChild(new MeshInstance3D{Position=bay.World(0,2.42f)+Y*1.424f,
            Mesh=new SphereMesh{Radius=.082f,Height=.164f,RadialSegments=64,Rings=36},
            MaterialOverride=medium,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        Ping();
    }
    void DrawGrove(){
        float t=Smooth(growTime/1.4f);
        LessonCard(9,t<1?"Linking the Cradle…":"First Light complete",specimens[siteChoice]+"   /   Grove record 001",
            t<1?"Transferring the first sample":(pad?"A":"E")+"   Continue aboard "+FleetTitle);
        Bar(48,193,571*t,3,new Color("b4ec99"));
        Bar(48,211,571,77,panelBG);
        TxtNav("ATLAS    /    GATE 04 CLOSED",72,240,15,Gold);
        TxtNav("One living sample confirmed, Commander. Welcome home.",72,268,18,Paper,false,512);
    }
}
