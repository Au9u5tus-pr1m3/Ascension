public partial class Helios {
    void Readout(int row,string label,string value,Color? colour=null){
        float y=370+row*34;
        TxtNav(label,1189,y,15,dimInk);TxtNav(value,1362,y,17,colour??Paper,true,202);
    }
    void ButtonNav(string text,bool enabled=true){
        Bar(1188,716,368,55,enabled?Gold:ruleInk);
        TxtNav(text,1206,750,18,enabled?Pen:Paper,true,337);
    }
    void SystemPanel(){
        int id=LiveGate;
        var g=ep.Read(id);
        var p=leg==Transit.Outbound?departure:g;
        string action=pad?"A":"SPACE";
        TxtNav("ENTROPY GATES    /    MA1",1189,135,16,Gold);
        for(int i=0;i<3;i++){
            var gate=ep.Read(ep.First+i);bool current=gate.Number==id;
            float y=156+i*57;
            if(current){Bar(1174,y,392,52,new("32271e"));Bar(1174,y,3,52,Gold);}
            GateGlyph(new P(1207,y+26),12,current?Gold:dimInk,false);
            TxtNav($"Gate {gate.Number:00}",1237,y+33,23,current?Paper:Faint,false);
            TxtNav($"{gate.Left,6:0.0} years",1410,y+32,16,current?Gold:SteelBlue);
        }
        Bar(1188,339,368,1,ruleInk);
        if(inspectBody){SkyPanel();return;}
        Readout(0,"RANGE",$"{g.Range:N1} AU");
        Readout(1,"BEARING",$"{(leg==Transit.Window?gateDelay*360/ep.E.WindowDays:g.Azimuth):000.0}°");
        Readout(2,"ELEVATION",$"{g.Elevation:+0.0;-0.0;0}°");
        Readout(3,"APPROACH",$"{g.Approach:0.0}°");
        Readout(4,"FLIGHT",$"{p.Duration*ep.E.Days:N0} days");
        Readout(5,leg==Transit.Remote?"RECALL IN":"FAR SIDE",Math.Max(0,leg==Transit.Remote?g.Left:leg==Transit.Outbound?p.Budget:g.Budget).ToString("0.00")+" years",Gold);
        Bar(1188,564,368,1,ruleInk);
        string match=heard.Contains(id)?catalogue.Local[catalogue.Echo(id,ep.E.Seed)].Name:null;
        TxtNav(InFlight?"ON COURSE    /    "+(pad?"A":"SPACE")+"   RESUME VIEW":match!=null?"TWIN    /    CATALOGUE MATCH":"LISTEN    /    LIGHT THROUGH GATE",1188,594,15,SteelBlue);
        if(acquired>0){
            TxtNav((pad?"D-pad":"A / D")+"    Align the gold ticks",1189,620,16,Paper);
            Bar(1188,642,369,43,ruleInk);
            Bar(1188,642,369*acquired,43,new("437499"));
            foreach(int x in new[]{8,29,37,96,115}){
                Bar(1188+x+Band*21,642,5,43,Pen);
                Bar(1188+x+bearing*21,634,4,22,Gold);
                Bar(1188+x+bearing*21,671,4,22,Gold);
            }
            ButtonNav(acquired<1?$"GATHERING    {100*acquired:F0}%":bearing==Band?action+"    /    MATCH LIGHT":"ALIGN SPECTRUM",bearing==Band&&acquired==1);
            return;
        }else{
            TxtNav(InFlight?$"{Remaining*ep.E.Days:N1} days left":match??"Unresolved",1188,641,26,Paper,false,347);
            TxtNav(leg is Transit.Home or Transit.Window?(pad?"X":"L")+(match!=null?"    View system":"    Gather signal"):InFlight?$"{CruiseFraction:0.00}% c    /    {ToGo:N1} AU left":"Channel locked",1188,674,16,SteelBlue);
        }
        string prompt=leg switch{
            Transit.Window=>gateDelay>0?$"WINDOW IN   {gateDelay:0.00} DAYS":$"HOLD {action}    /    COMMIT",
            Transit.Outbound=>action+"    /    RETURN TO FLIGHT",
            Transit.Remote=>action+"    /    RESUME SURVEY",
            _=>tutorial&&!heard.Contains(4)?(pad?"X":"L")+"    /    LISTEN":!seated?action+"    /    GUIDE TO HELM":action+"    /    PLOT INTERCEPT"
        };
        ButtonNav(prompt,!clockStop&&(InFlight||seated));
        float progress=leg==Transit.Outbound?(float)(tripTime/departure.Duration):Math.Clamp(confirm/(float)ep.E.ConfirmSeconds,0,1);
        Bar(1188,771,368*progress,5,SteelBlue);
    }
    void SkyPanel(){
        var item=Entries[skyChoice];int n=item.Planets.Length;
        TxtNav(item.Family,1189,374,15,Gold);
        TxtNav(item.Name,1188,417,32,Paper,false,358);
        string distance=item.Distance==null?"Unknown":scaleIndex==1?$"{item.Distance*3.26156:N2} ly":$"~{item.Distance:N4} Mpc";
        Readout(3,"DISTANCE",distance);Readout(4,"CLASS",item.Type??"Unknown");
        Readout(5,"POSITION",item.Located?"Plotted":"Index only");
        if(n>0){
            var name=item.Planets[worldChoice];var obj=catalogue.Worlds[name];
            TxtNav($"PLANET   {worldChoice+1} / {n}    "+(pad?"D-pad":"W S"),1189,579,15,Gold);
            TxtNav(name,1189,615,25,Paper,false,361);
            Readout(8,"RADIUS",obj.radius_e is double radius?$"{radius:0.##} Earth":"Unknown");
            Readout(9,"MASS",obj.mass_e is double mass?$"{mass:N2} Earth":"Unknown");
        }else{
            TxtNav(item.Alias??item.Method??"Catalogue object",1188,593,17,SteelBlue,true,360);
            TxtNav($"{skyChoice+1:N0} / {Entries.Count:N0}",1188,638,16,Paper);
        }
        bool available=item.Located&&(n==0||catalogue.Worlds[item.Planets[worldChoice]].radius_e is >0);
        ButtonNav(available?(pad?"A":"SPACE")+(n>0?"    /    VIEW PLANET":"    /    CENTRE OBJECT"):"Data unavailable",available);
        TxtNav((pad?"B":"Esc")+"   Gate controls",1188,798,15,SteelBlue);
    }
    string SolText(){
        var s=ep.Sol.ToString("F9",System.Globalization.CultureInfo.InvariantCulture);
        return "GY 21   /   "+s.Insert(8," ").Insert(5," ")+" rad";
    }
    void DrawNavigation(){
        Bar(-2600,-1550,6800,1550,Colors.Black);Bar(-2600,900,6800,1550,Colors.Black);
        Bar(-2600,0,2600,900,Colors.Black);Bar(1600,0,2600,900,Colors.Black);
        if(!Studying){Labels3D();HoverChart();}
        Bar(1147,85,453,728,panelBG);Bar(1147,85,1,728,ruleInk);
        Bar(0,0,1600,86,panelBG);Bar(0,86,1600,1,ruleInk);
        TxtNav("A T L A S",53,55,24,Gold);
        TxtNav("STELLAR NAVIGATION    /    3D",236,54,17,Paper);
        TxtNav($"{ep.E.Epoch+ep.Year:N4} CE",777,54,18,Paper);
        TxtNav(SolText(),1030,54,17,SteelBlue);
        TxtNav(clockStop?"PAUSED":leg==Transit.Home?"PLANNING":rates[warp]+"×",1447,54,18,Gold);
        if(Studying)StudyPanel();
        else DrawScaleInfo();
        if(unavailable>0){
            Bar(405,689,335,52,panelBG);Bar(405,689,3,52,Gold);
            TxtNav("Data unavailable",471,722,21,Gold,false);
        }else if(!Studying&&newsAge>0){Bar(58,681,782,48,panelBG);TxtNav(news,78,712,19,Gold);}
        DrawChartControls();
    }
    void DrawScaleInfo(){
        string title=chartLevel switch{
            <HullLevel=>"Helios",<.87f=>InFlight?"Interplanetary flight":"Neptune orbit",<2.65f=>"Solar System",
            <5.13f=>"Solar neighbourhood",<8.28f=>"Milky Way",<10.13f=>"Local Group",
            <11.65f=>"Superclusters",<13.27f=>"Cosmic web",_=>"Observable universe"};
        string subtitle=chartLevel switch{
            <HullLevel=>"ATLAS    /    HULL ORBIT",
            <.87f=>InFlight?$"{ToGo:N1} AU    /    GATE {flightGate:00}":"NEPTUNE    /    PARKING ORBIT",
            <2.65f=>"COMPRESSED ORBITS    /    AU",
            <8.28f=>"NASA EXOPLANET ARCHIVE   +   HYG",
            <11.65f=>"OPENNGC   +   NED    /    Mpc",
            _=>"ILLUSTRATIVE LARGE-SCALE STRUCTURE"};
        TxtNav(subtitle,56,134,15,SteelBlue);
        TxtNav(title,53,181,37,Paper,false);
        if(!tutorial){
            string desc=chartLevel switch{
                <2.65f=>InFlight?$"{Remaining*ep.E.Days:N1} days to intercept    /    "+(pad?"RS   Work":"Tab   Work    /    Z   Sleep"):$"Closed  00–{ep.First-1:00}    /    {visited.Count} visited",
                <8.28f=>$"{catalogue.Hosts.Count:N0} hosts    /    {catalogue.Worlds.Count:N0} exoplanets    /    Illustrated disc",
                <11.65f=>"891 galaxies    /    99 structures    /    Illustrative filaments",
                _=>"Observable diameter    /    ~93 billion light-years"};
            TxtNav(desc,55,784,16,dimInk);
        }
        SystemPanel();
        if(tutorial)ChartLesson();
    }
    void DrawChartControls(){
        Bar(0,813,1600,87,panelBG);Bar(0,813,1600,1,ruleInk);
        for(int j=0;j<=105;j++){
            float t=j/105f;float x=53+1491*t;
            Bar(x,813,1,j%7==0?10:5,ruleInk);
        }
        float u=(chartLevel-MinLevel)/(MaxLevel-MinLevel);
        Bar(53,813,1491*u,2,new("926e43"));Dot(new P(53+1491*u,814),4,Gold);
        string prompt=pad?"LT RT   Zoom     RS   Orbit     LB RB   Frame     D-pad   Select     LS   Rate     Start   Pause     B   Back":
            "Wheel  Zoom    Drag  Orbit    RMB  Pan    0  Hull    1  Sol    2  Galaxy    3  Universe    A D  Select    I  Index    F  Rate    P  Pause    Esc  Back";
        if(Studying)prompt=pad?"LT RT   Zoom      RS   Orbit      B   Back":"Wheel   Zoom to pointer        Drag   Rotate        RMB   Pan        Esc   Return to chart";
        TxtNav(prompt,53,866,17,Paper,true,1490);
    }
}
