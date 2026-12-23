public partial class Helios {
    static readonly string[] sections={"Scans","Sites","Teams","Cradles","Signals","Fleet","Worlds","Return"};
    readonly record struct Order(string Name,string Detail,bool Enabled=true);
    string RiskText(Party t){
        int risk=t.Planet.Risk(t.Site,t.Count);
        return risk>=surveyRules.DangerLimit?"Lethal    /    This push destroys D"+t.ID.ToString("00"):
            $"Stress after push   {risk} / {surveyRules.DangerLimit}";
    }
    Order[] Orders(){
        switch(station){
            case Station.Scans:
                return passes.Select((label,i)=>{
                    bool have=Focus.Passed(i),busy=scanning==Focus&&pass==i;
                    string text=have?Focus.Finding(i):busy?$"Scanning    /    {Coverage:P0}":
                        $"Unknown    /    {surveyRules.PassDays[i]} d    /    {surveyRules.PassFuel[i]} fuel";
                    return new Order(label,text,have||!sweeping);
                }).ToArray();
            case Station.Sites:
                if(Focus.Gas)return new[]{new Order("Gas giant","No landing surface",false)};
                return Enumerable.Range(0,3).Select(i=>{
                    var t=parties.FirstOrDefault(p=>p.Planet==Focus&&p.Site==i);
                    string detail=t!=null?$"Occupied    /    D{t.ID:00}":Focus.Worked[i]?"Surveyed":
                        tutorial?"Protected landing":Focus.Hazard(i)+"    /    Stress "+Focus.Risk(i,0);
                    return new Order($"{i+1}    "+Focus.Site(i),detail,t==null&&!Focus.Worked[i]&&AvailableCraft>0);
                }).ToArray();
            case Station.Teams:
                Party team=SelectedParty;
                if(team==null)return new[]{new Order("Choose a landing site","Send a Descender from orbit")};
                if(team.State!=LegState.Reporting)return new[]{new Order(team.State.ToString(),$"{team.Left:N1} days to next report",false)};
                if(tutorial)return new[]{new Order(team.Count==0?"Collect a sample":"Pull out",team.Count==0?"Take one living sample":"Return the sample to a Cradle")};
                return new[]{
                    new Order("Push on",RiskText(team)),new Order("Hold",$"Stay put for {surveyRules.ReportDays} days"),
                    new Order("Pull out",$"Retrieve cargo    /    {surveyRules.FlightDays} d")
                };
            case Station.Lab:
                if(recallDays>0)return new[]{new Order("Waiting for recall",$"{DaysLeft:N1} days left",false)};
                var bay=cradles[labIndex];
                if(bay.Sealed)return new[]{new Order("Cradle sealed","All contents lost until return",false)};
                if(!bay.Incoming.TryPeek(out var s))return new[]{new Order("Awaiting cargo","Pull a team out to receive its samples",false)};
                if(labLeft>0)return new[]{new Order($"Testing Cradle {testingBay+1}",$"{labLeft:N1} days remaining",false)};
                if(tutorial)return new[]{new Order(s.Tested?"Clear for the Grove":"Test the sample",s.Tested?"All peaks below 6    /    Safe":"Read all three peaks")};
                return new[]{
                    new Order("Test sample",$"Read three peaks    /    {surveyRules.LabDays} d",!s.Tested),
                    new Order("Clear for the Grove",s.Tested?s.Unstable?"Danger    /    Seals this Cradle":"All peaks within range":"Untested    /    Risk of losing this bay"),
                    new Order("Isolate","Discard just this sample")
                };
            case Station.Signals:return SignalOrders();
            case Station.Fleet:return new[]{
                new Order("Harvester    /    Gas giant","24 days    /    +24 fuel",job<0&&fuel<100),
                new Order("Forge    /    Asteroid belt","24 days    /    +6 materials",job<0),
                new Order("Build a Descender",$"34 days    /    {surveyRules.RebuildCost} materials",job<0&&losses>0&&haul+stores>=surveyRules.RebuildCost)
            };
            case Station.Worlds:return worlds.Select(p=>new Order(p.Name,
                (p.Gas?"Gas giant":"Surface")+"    /    "+Enumerable.Range(0,4).Count(p.Passed)+" of 4 passes")).ToArray();
            default:return new[]{
                new Order("Recall fleet and leave","Recover all completed collections"),
                new Order("Keep exploring","Stay in this system")
            };
        }
    }
    void Activate(){
        var items=Orders();
        if(clockStop||row>=items.Length||!items[row].Enabled||tutorial&&TutorialBusy)return;
        Ping();
        switch(station){
            case Station.Scans:BeginScan(row);break;
            case Station.Sites:Deploy(row);break;
            case Station.Teams:
                if(SelectedParty==null)SwitchTo(Station.Sites);
                else Decide(SelectedParty,tutorial?(SelectedParty.Count==0?0:2):row);
                break;
            case Station.Lab:
                HandleSample(tutorial?(cradles[labIndex].Incoming.Peek().Tested?1:0):row);break;
            case Station.Signals:SignalChoice(row);break;
            case Station.Fleet:StartJob(row);break;
            case Station.Worlds:planetIndex=row;SwitchTo(Station.Scans);break;
            case Station.Recall:if(row==0)Recall("Fleet returning");else SwitchTo(Station.Scans);break;
        }
    }
    void PickOrder(int index){
        row=index;
        if(station==Station.Scans)shown=Focus.Passed(row)?row:-1;
        if(station==Station.Sites)siteChoice=row;
    }
    int TopOrder=>Math.Max(0,row-3);
    void SurveyClick(InputEventMouseButton mb){
        if(mb.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp){SurveyInput(mb.ButtonIndex==MouseButton.WheelDown?Key.Down:Key.Up);return;}
        if(mb.ButtonIndex!=MouseButton.Left)return;
        P p=ChartPoint(mb.Position);
        if(!tutorial&&p.Y>=768&&p.Y<825&&p.X>=48&&p.X<1552){
            SwitchTo((Station)(int)((p.X-48)/188));return;
        }
        if(tutorial&&TutorialBusy)return;
        if(p.X>=48&&p.X<544&&p.Y>=252&&p.Y<512){
            int i=TopOrder+(int)((p.Y-252)/65);
            if(i<Orders().Length){PickOrder(i);Activate();}
        }else if(p.X>=72&&p.X<519&&p.Y>=655&&p.Y<707)Activate();
        else if(station==Station.Sites&&!Focus.Gas){
            for(int i=0;i<3;i++)if(p.DistanceTo(LandingMark(i))<30){PickOrder(i);break;}
        }else if(p.X>=48&&p.X<544&&p.Y>=174&&p.Y<245)SurveyInput(p.X>295?Key.Right:Key.Left);
    }
    void SurveyInput(Key k){
        if(k==Key.P){clockStop=!clockStop;return;}
        if(tutorial&&TutorialBusy)return;
        if(!tutorial){
            if(k==Key.F){clockStop=false;warp=(warp+1)%rates.Length;return;}
            if(k is Key.R or Key.Escape){SwitchTo(station==Station.Recall?Station.Scans:Station.Recall);return;}
            if(k==Key.K){SwitchTo(Station.Worlds,planetIndex);return;}
            if(k is Key.Q or Key.E or Key.Tab){
                SwitchTo((Station)(((int)station+(k==Key.Q?7:1))%8));return;
            }
            if(k>=Key.Key1&&k<=Key.Key8){SwitchTo((Station)((int)k-(int)Key.Key1));return;}
        }
        int dir=k switch{Key.Left or Key.A or Key.W or Key.Up=>-1,Key.Right or Key.D or Key.S or Key.Down=>1,_=>0};
        if(dir!=0){
            bool side=k is Key.Left or Key.Right or Key.A or Key.D;
            if(!tutorial&&side&&station==Station.Teams&&parties.Count>0){
                teamIndex=(teamIndex+parties.Count+dir)%parties.Count;SwitchTo(Station.Teams);
            }else if(!tutorial&&side&&station==Station.Lab){labIndex=1-labIndex;row=0;}
            else if(!tutorial&&side&&station==Station.Signals&&Focus.Records.Count>0){
                int i=Focus.Records.IndexOf(Focus.Record);
                Focus.Record=Focus.Records[(i+dir+Focus.Records.Count)%Focus.Records.Count];row=0;
            }else{
                int n=Orders().Length;PickOrder((row+dir+n)%n);
            }
        }
        if(k is Key.Space or Key.Enter||tutorial&&k==Key.E)Activate();
    }
    V SitePoint(int index){
        var n=new V(-.72f+index*.55f,index==0?.29f:index==1?-.32f:.42f,1).Normalized();
        return orbitPlanet.Position+n*1930;
    }
    P LandingMark(int i)=>ChartPoint(camera.UnprojectPosition(SitePoint(i)));
    void SetSurveySurface(){
        worldMap.SetShaderParameter("climate",Focus.Climate);
        worldMap.SetShaderParameter("society",Focus.Society);
        worldMap.SetShaderParameter("longitude",(Focus.Seed%631)*.001f);
    }
    void UpdateLanders(){
        SetSurveySurface();
        bool local=scanning==Focus;
        worldMap.SetShaderParameter("layer",station==Station.Scans?(local?pass:shown)+1:0);
        worldMap.SetShaderParameter("sweep",local?Coverage:1f);
        foreach(var node in landers)node.Visible=false;
        int count=0;
        foreach(var t in parties){
            if(t.Planet!=Focus||t.State is not (LegState.Descending or LegState.Returning))continue;
            if(landers.Count<=count){
                Flush();var old=host;var basis=frame;
                host=new Node3D();AddChild(host);landers.Add(host);frame=T.Identity;
                Craft(true);Flush();host=old;frame=basis;
            }
            var craft=landers[count++];craft.Visible=true;
            bool outbound=t.State==LegState.Descending;
            float u=outbound?t.Travel:1-t.Travel;
            var destination=(SitePoint(t.Site)-camera.Position).Normalized();
            var ray=new V(.49f,-.168f,-1).Normalized().Lerp(destination,Smooth(u));
            float distance=14+52*u+286*u*u*u;
            craft.Position=camera.Position+ray*distance+Y*(Mathf.Sin(pi*u)*.19f*distance);
            craft.Rotation=new V(.23f,outbound?2.31f:-.83f,.32f-u*.59f);
            craft.Scale=V.One*(1+3*u*u);
        }
    }
    (string title,string a,string b,string c) ContextLines(){
        switch(station){
            case Station.Scans:return ("Orbital survey",Focus.Verdict,
                Focus.Passed(0)?Focus.Life?"Chemistry suggests life. Verify on site.":"No clear chemical marker.":"Life chemistry unknown.",
                tutorial?"Complete all four passes, one at a time.":"Choose Sites to land or Signals to listen.");
            case Station.Sites:return ("Landing sites",Focus.Verdict,
                tutorial?"Lumen guarantees a safe landing.":Focus.Blind?"Blind landing can expose the fleet.":"Surveyed approach lowers detection.",
                $"{surveyRules.RoundTripFuel} fuel covers launch and recovery.");
            case Station.Teams:
                var t=SelectedParty;
                if(t==null)return ("Descenders","No teams on the surface.","Select Sites to launch.","");
                return ($"D{t.ID:00}    /    "+t.Planet.Site(t.Site),t.State!=LegState.Reporting?"Link active":t.Count==0?
                    t.Planet.Life?"Surface team found living structures.":"Mineral deposits. No life detected.":
                    t.Planet.Life?"A living sample is secured.":"Mineral collection secured.",
                    $"{t.Count} material    /    Samples aboard   "+(t.Planet.Life?t.Count:0),
                    tutorial?"Atlas will guide recovery.":t.Planet.Hazard(t.Site)+"    /    Stress limit "+surveyRules.DangerLimit);
            case Station.Lab:
                if(recallDays>0)return ("Gate 04    /    Recall","Sample secure. The gate is closing.",
                    "Atlas is advancing to the end of the window.","The fleet will be recalled automatically.");
                var c=cradles[labIndex];var s=c.Incoming.FirstOrDefault();
                return ($"Cradle {labIndex+1}    /    "+(c.Sealed?"Sealed":s?.Label??"Standby"),
                    s?.Pattern??"No pending test",s==null?"": "Clear below 6. Isolate if any peak reaches 6.",
                    $"{c.Cleared.Count} cleared    /    {c.Incoming.Count} awaiting analysis");
            case Station.Signals:return SignalContext();
            case Station.Fleet:return ("Fleet support",job<0?"Support crews ready":$"Working    /    {jobLeft:N1} days left",
                    $"{stores+haul} materials    /    {losses} lost craft",$"Return reserve    /    {surveyRules.Reserve} fuel");
            case Station.Worlds:return ("Destination system",worlds.Count+" worlds in this system",
                    "Scans and teams stay active across worlds.","Select a planet to inspect it.");
            default:return ("Return to Neptune",$"{cradles.Sum(c=>c.Cleared.Count)} cleared    /    {haul} materials    /    {scanGain} knowledge",
                    "Untested cargo stays in quarantine.","Unfinished orders will be cancelled.");
        }
    }
    void DrawSurvey(){
        var items=Orders();row=Math.Min(row,items.Length-1);
        var ctx=ContextLines();
        var bright=new Color("9de3c5");var red=new Color("ff9879");
        Bar(48,46,496,687,panelBG);Bar(48,46,496,3,Gold);
        string prefix=tutorial?"LUMEN    /    FIRST LIGHT":"ATLAS    /    FAR SIDE";
        TxtNav(prefix+$"     •     GATE {flightGate:00}",74,85,16,Gold);
        TxtNav(Focus.Name,71,133,36,Paper,false,435);
        TxtNav(ctx.title,73,175,23,SteelBlue,false,444);
        string subject=station switch{
            Station.Lab when !tutorial=>$"Cradle {labIndex+1} of 2",
            Station.Teams when !tutorial&&parties.Count>0=>$"Team {teamIndex+1} of {parties.Count}",
            Station.Signals when Focus.Record>=0=>$"Signal {Focus.Records.IndexOf(Focus.Record)+1} of {Focus.Records.Count}",
            _=>""};
        TxtNav(subject==""?sections[(int)station].ToUpperInvariant()+$"    /    {row+1:00}   OF   {items.Length:00}":
            (pad?"Left / Right":"A / D")+"    "+subject,74,222,16,Faint);
        Bar(72,240,447,1,ruleInk);
        for(int i=TopOrder;i<Math.Min(items.Length,TopOrder+4);i++){
            var item=items[i];float y=252+(i-TopOrder)*65;
            if(i==row){Bar(60,y,472,62,new("352a20"));Bar(60,y,3,62,Gold);}
            TxtNav(item.Name,76,y+25,20,i==row?Gold:item.Enabled?Paper:Faint,false,431);
            TxtNav(item.Detail,76,y+48,16,item.Detail.StartsWith("Lethal")||item.Detail.StartsWith("Danger")?red:item.Enabled?SteelBlue:Faint,true,430);
        }
        Bar(72,521,447,1,ruleInk);
        TxtNav(ctx.a,74,558,19,Focus.Intelligent?bright:Paper,false,442);
        TxtNav(ctx.b,74,590,18,Paper,false,442);
        TxtNav(ctx.c,74,623,17,SteelBlue,false,442);
        string action=clockStop?(pad?"Start":"P")+"    Resume clock":tutorial&&TutorialBusy?"Working…":
            items[row].Enabled?(pad?"A":"Space")+"    "+(station switch{
                Station.Scans=>Focus.Passed(row)?"View layer":"Scan "+passes[row].ToLowerInvariant(),
                Station.Sites=>"Launch Descender",Station.Worlds=>"Inspect world",_=>items[row].Name}):"Stand by";
        Bar(72,655,447,52,new("252831"));TxtNav(action,89,687,18,Gold,true,418);
        Bar(581,46,971,87,new("070f1bcf"));
        TxtNav($"{ep.E.Epoch+ep.Year:N4} CE    /    "+SolText(),604,80,16,SteelBlue);
        string rate=clockStop?"Paused":tutorial&&!TutorialBusy?"Decision hold":rates[warp]+"×";
        TxtNav($"{rate}    /    {DaysLeft:N1} d to recall    /    {(ep.Year-surveyStart)*ep.E.Days:N1} d in system",604,112,17,finalCall?red:Paper);
        TxtNav($"Fuel   {fuel:0}    /    Ready   {AvailableCraft} of {surveyRules.Fleet}",1240,80,17,lowWarning?red:Gold);
        int exposure=ExposureLevel;
        TxtNav(exposure>=100?"Fleet detected":exposure>0?$"Detection   {exposure}%":"Fleet hidden",1240,112,16,exposure>0?red:bright);
        if(station is Station.Sites or Station.Teams&&!Focus.Gas){
            for(int i=0;i<3;i++){
                bool selected=station==Station.Sites?siteChoice==i:SelectedParty?.Site==i;
                P p=LandingMark(i);var col=selected?Gold:Paper;
                Dot(p,19,new("071423df"));Target(p,23,col);
                if(selected)Loop(p,28+3*Sin(timer*3),Gold);
                TxtNav((i+1).ToString(),p.X-5,p.Y+6,18,col);
            }
        }
        if(recallDays>0)Bar(72,649,447*(1-(float)(DaysLeft/recallDays)),3,Gold);
        if(newsAge>0||lowWarning){
            Bar(586,681,958,50,panelBG);
            TxtNav(lowWarning?"Low reserve    /    Send a Harvester or return. Another fuel order may force recall.":news,606,713,18,lowWarning?red:Gold,true,914);
        }
        var running=new List<string>();
        if(sweeping)running.Add(passes[pass]+"    /    "+scanning.Name+"    "+Coverage.ToString("P0"));
        if(labLeft>0)running.Add($"Testing    /    {labLeft:N1} d");
        if(recording!=null)running.Add($"Listening    /    {signalLeft:N1} d");
        if(job>=0)running.Add($"Fleet    /    {jobLeft:N1} d");
        if(parties.Count>0)running.Add($"Reports    /    {parties.Count(t=>t.State==LegState.Reporting)} waiting");
        if(station==Station.Lab&&cradles[labIndex].Incoming.TryPeek(out var current)&&current.Tested){
            Bar(584,471,330,184,panelBG);
            TxtNav("CRADLE    /    TRACE",605,499,15,Faint);
            Bar(605,553,281,1,red);TxtNav("6",888,557,14,red);
            for(int i=0;i<3;i++){
                int n=current.Reading(i);float x=632+i*87;
                Bar(x,613-n*10,29,n*10,n>=6?red:bright);
                TxtNav(n.ToString(),x+8,639,16,Paper);
            }
        }
        if(running.Count>0){
            Bar(585,145,946,36,new("071423cc"));
            TxtNav(string.Join("      ",running),605,169,15,Paper,true,906);
        }
        if(!tutorial){
            for(int i=0;i<8;i++){
                float x=48+i*188;
                bool pick=i==(int)station;Bar(x,768,185,55,pick?new Color("382c22"):panelBG);
                if(pick)Bar(x,768,185,2,Gold);
                int n=i==2?parties.Count(t=>t.State==LegState.Reporting):i==3?cradles.Sum(c=>c.Incoming.Count):0;
                TxtNav((pad?"":(i+1)+"  ")+sections[i]+(n==0?"":"  • "+n),x+17,802,17,pick?Gold:n>0?bright:Paper,true,154);
            }
        }
        string keys=tutorial?(pad?"D-pad   Choose       A   Confirm       Start   Pause":"W S   Choose       Space   Confirm       P   Pause"):
            pad?"LB RB   Panels      D-pad   Select      A   Confirm      Y   Worlds      B   Return      LS   Rate      Start   Pause":
                "Q E   Panels       W S   Choose       Space   Confirm       K   Worlds       R   Return       F   Rate       P   Pause";
        TxtNav(keys,50,tutorial?795:862,17,Paper,true,1496);
    }
}
