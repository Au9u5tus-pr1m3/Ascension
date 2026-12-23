public partial class Helios {
    // This is the walkthrough's own simulation. It never reads or writes a campaign save.
    int stock=2,kits,repairs;
    float fuel=74,cell=66,charge=62,hull=86,coolant=41,output=24;
    float recovered,formed,patch,solve,packet,check,scan,carrier,fix,elapsedAtConsole;
    string watch="";
    bool wakeLink,resting;
    float Pressure=>Status("power")?1.52f:1;
    float Limit=>Min(100,(Status("gyro")?12:0)+(Status("coil")?14:0)+(Status("return")?8:0)
                        +(Status("reactor")?10:0)+56f);
    int Outbound=>(Status("launch")?1:0)+(Status("scout")?1:0);
    string FlightCount=>Outbound==0?"Both cradles occupied":Outbound==2?"Both spacecraft away":Status("launch")?"Descender away":"Scout away";
    bool AtBed=>feet.X is >-22.46f and < -19.74f && feet.Z is >44.55f and <45.49f && feet.Y<-.5f;
    bool AtTray=>feet.Z is >47.24f and <47.91f && feet.X is >-22.41f and < -20.33f && feet.Y<-.5f;
    bool BunkKey(Key k){
        if(!resting||paused)return false;
        if(k is Key.E or Key.Enter or Key.Escape or Key.B or Key.G or Key.C or Key.R or Key.V){
            resting=false;yaw=-.16f;pitch=-.25f;
            return k is Key.E or Key.Enter or Key.Escape;
        }
        return k is Key.W or Key.S or Key.A or Key.D or Key.Space;
    }
    void TickSystems(float dt){
        if(Sequence)burnTime=(burnTime+dt)%(2*LegDuration);
        SteerRelays(dt);
        elapsedAtConsole+=dt;
        occupancy=Mathf.MoveToward(occupancy,seated?1:0,dt*2);
        ShaftAngles(dt);
        UpdateDisplays(dt);
        dispatch=Mathf.MoveToward(dispatch,Status("crawler")?1:0,dt*.654f);
        float time=Pressure*dt;
        if(Status("charge"))charge=Min(100,charge+time*5.5f);
        if(resting||Status("sleeve"))cell=Min(100,cell+dt*(resting?8:2));
        else cell=Max(0,cell-dt*walk*.063f);
        if(leg!=Transit.Remote&&Status("tank"))fuel=Min(100,fuel+time*4);
        TickPulse(dt);
        float drive=Status("engine")&&fuel>0?Limit:24;
        output=Mathf.MoveToward(output,drive,dt*11);
        if(leg!=Transit.Remote&&output>25&&!PulseActive)fuel=Max(0,fuel-dt*output*.002f);
        float load=PulseActive?Max(24,Pulse*100):output;
        float targetTemp=32+load*.37f+(Status("power")?9:0)+(Status("forge")?5:0)-(Status("heat")?16:0);
        coolant=Mathf.MoveToward(coolant,targetTemp,dt*2);
        if(coolant>=75){lookup["engine"].on=false;pulseRemaining=0;}
        if(Status("scrap")){
            recovered=Min(1,recovered+time/3);
            if(recovered>=1){stock=Math.Min(stock+2,12);recovered=0;lookup["scrap"].on=false;}
        }
        if(Status("forge")){
            formed=Min(1,formed+time/4);
            if(formed>=1){stock-=2;kits++;formed=0;lookup["forge"].on=false;}
        }
        if(Status("crawler")){
            if(dispatch>=1)patch=Min(1,patch+dt/3.4f);
            if(patch>=1){
                charge-=20;kits--;hull=Min(100,hull+7);repairs++;
                patch=0;lookup["crawler"].on=false;
            }
        }
        if(Status("research"))solve=Min(1,solve+time*(1+Value("survey")+Value("mind")+Value("scout"))/22);
        if(Status("optic"))packet=Min(1,packet+time*(1+Value("archive"))/9);
        if(Status("port"))check=Min(1,check+dt/4);
        if(Status("survey")||Status("west")||Status("scout"))scan=Min(1,scan+dt*(1+Value("scout"))/6);
        if(scan>=1)scanned=true;
        if(Status("comms")||Status("contact"))carrier=Min(1,carrier+time*(locked?3:1)/12);
        if(Status("escape"))fix=Min(1,fix+dt*(packet>=1?3:1)/8);
        if(Status("lumen")&&packet>=1)wakeLink=true;
    }
    string ActionFor(Site site){
        if(site.on)return site.key switch{
            "launch" or "scout"=>"Recall craft","shrine"=>"Dim light","cabin"=>site.use,
            "dock"=>"Close hangar doors","crawler"=>"Suspend repair","forge" or "scrap"=>"Pause tool",
            "tank"=>"Close crossfeed","power"=>"Restore primary bus","heat"=>"Return to normal cooling",
            "engine"=>"Idle drives","defence"=>"End tracking","gyro"=>"Release lock",_=>"Standby"};
        return site.key switch{
            "charge"=>"Charge crawler","power"=>"Transfer to auxiliary","heat"=>"Open coolant bypass",
            "engine"=>"Test all five drives","coil"=>"Phase lock coils","tank"=>"Open crossfeed",
            "gyro"=>"Lock inertial reference","return"=>"Link port drive","research"=>"Process survey data",
            "crawler"=>"Send repair crawler","forge"=>"Fabricate repair kit","scrap"=>"Recover two alloy units",
            "defence"=>"Test tracking","sleeve"=>"Recharge sleeve","escape"=>"Verify memory carrier",
            "contact"=>"Decode transmission","reactor"=>"Raise shielding",_=>site.use};
    }
    void Operate(Site item){
        string id=item.key;
        CancelGesture();watch=id;elapsedAtConsole=0;
        if(!item.on){
            string reason=id switch{
                "scrap" when stock>10=>"Alloy hopper full. Fabricate a kit first.",
                "forge" when stock<2=>"Recover two alloy units at the scrap rollers.",
                "crawler" when hull>=100=>"Hull sealed. Check the pressure at Hull inspection.",
                "crawler" when kits<1=>"Build a repair kit at Fabrication.",
                "crawler" when charge<20=>"Recharge the crawler at Machine charging.",
                "engine" when fuel<1=>"Open propellant crossfeed before running the drives.",
                "engine" when coolant>69=>"Open the bypass at Thermal exchange.",
                "launch" or "scout" when fuel<5=>"Open propellant crossfeed. Recall remains available.",
                _=>null};
            if(reason!=null){Say(reason);return;}
            if(id is "launch" or "scout")fuel-=5;
            if(id=="port")check=0;
            if(id=="escape")fix=0;
            if(id=="west")scan=0;
        }
        item.on=!item.on;
        if(!seated&&!duties)Imprint(id,item.on);
        Say(item.on?id switch{
            "west" when InFlight=>$"Gate {flightGate:00}    /    {ToGo:N1} AU remaining.",
            "power"=>"Auxiliary bus online. Fabrication and charging accelerated.",
            "charge"=>"Power routed to the maintenance cradle.",
            "scrap"=>"Recovery rollers engaged.","forge"=>"Forming a crawler repair kit.",
            "crawler"=>"Crawler deployed to the damaged seal.",
            "tank"=>"Crossfeed open. Replenishing the drive and launch tanks.",
            "heat"=>"Bypass open. Radiators shedding excess heat.",
            "engine"=>"Drive test running. Monitor coolant and propellant.",
            "reactor"=>"Shielding raised. Drive output limit increased.",
            "coil"=>"Magnetic confinement locked.","return"=>"Port drive linked to the main bus.",
            "sleeve"=>"Sleeve connected to the charging rail.",
            "research"=>"Analysing returns. The scout can accelerate processing.",
            "defence"=>"Tracking test active. Weapons remain safe.",
            "fleet"=>FlightCount+".","escape"=>"Verifying memory carrier. No transfer started.",
            "port"=>"Testing pressure at the outer seal.",
            "comms" or "contact"=>"Decoding carrier. Tune the helm receiver to accelerate.",
            _=>item.message}:id switch{
            "shrine"=>"Light dimmed.","launch" or "scout"=>"Recalling the craft.",
            "dock"=>"Flight doors returning to automatic control.","crawler"=>"Repair suspended.",
            "power"=>"Primary circuit restored.","engine"=>"Drives returning to idle.",_=>"Back to standby."});
    }
    (string line,float progress) Readout(string id){
        string Percent(float f)=>$"{100*f:0}%";
        string Job(float f)=>f>=1?"Complete":Status(id)?Percent(f):f>0?"Paused":"Ready";
        return id switch{
            "sleeve"=>($"Sleeve charge   {cell:0}%",cell/100),
            "shrine"=>(Status(id)?"Votive light burning":"Light extinguished",Value(id)),
            "archive"=>("1M active    /    2M standby",Value(id)),
            "optic"=>(packet>=1?"Signal path verified":"Path trace    "+Job(packet),packet),
            "mind"=>($"Reconstruction    {Percent(solve)}",Value(id)),
            "lumen"=>(wakeLink?"Noah's signal received":"Trace signal at optical junction",packet),
            "research"=>(solve>=1?"Basin model resolved":"Basin model    "+Job(solve),solve),
            "west" when InFlight=>($"Gate {flightGate:00}    /    {Remaining*ep.E.Days:N1} days",(float)(Flown/TrackLength)),
            "west" or "survey"=>(scanned?"Neptune    /    ice giant":"Atmosphere scan    "+Percent(scan),scanned?1:scan),
            "east" or "defence"=>(Status(id)?$"Escort   {12+.4f*Sin(timer*.3f):0.0} km   /   safe":"Tracker idle",Value(id)),
            "contact" or "comms"=>(carrier>=1?"Distress call    /    18 s loop":"Carrier    "+Percent(carrier),carrier),
            "escape"=>(fix>=1?"Carrier verified":"Integrity check    "+Job(fix),fix),
            "dock" or "fleet"=>(FlightCount,Outbound/2f),
            "scout" or "launch"=>($"Travel   {Percent(FlightTravel(Value(id)))}    Fuel   {fuel:0}%",FlightTravel(Value(id))),
            "scrap"=>($"Alloy   {stock}/12    Rollers   {Job(recovered)}",recovered),
            "forge"=>($"Alloy   {stock}    Kits   {kits}    {Job(formed)}",formed),
            "charge"=>($"Crawler charge   {charge:0}%",charge/100),
            "crawler"=>($"Kits {kits}   Hull {hull:0}%   Seams {MaintenanceCount}",patch),
            "port"=>(check>=1?(hull==100?"Seal holding":"Seal worn    /    dispatch crawler"):"Pressure test    "+Job(check),check),
            "engine" or "tank"=>($"Thrust   {output:0}%    Fuel   {fuel:0}%",id=="tank"?fuel/100:output/100),
            "power"=>($"Workshop speed   {Pressure:0.00}x",Value(id)),
            "heat"=>($"Coolant   {coolant:0.0} °C   /   Trip   75 °C",coolant/75),
            "reactor" or "coil" or "gyro" or "return"=>($"Drive limit   {Limit:0}%    {coolant:0.0} °C",Limit/100),
            _=>("",0)};
    }
    void Telemetry(){
        if(watch==""||elapsedAtConsole>10||outside||route!=null||Near()?.key!=watch)return;
        var (line,v)=Readout(watch);
        void Print(string text,float y,int h,Color ink)=>overlay.DrawString(code,new(59,y),text,HorizontalAlignment.Left,-1,h,ink);
        overlay.DrawRect(new Rect2(36,38,392,103),new Color("0b1018ec"));
        Print(lookup[watch].name.ToUpperInvariant(),70,16,Gold);

        Print(line,103,18,Paper);
        overlay.DrawRect(new Rect2(59,119,346,3),new Color("434752"));
        overlay.DrawRect(new Rect2(59,119,346*Sat(v),3),SteelBlue);
    }
}
