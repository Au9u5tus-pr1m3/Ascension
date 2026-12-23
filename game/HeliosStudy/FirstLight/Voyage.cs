public partial class Helios {
    bool InFlight=>leg==Transit.Outbound;
    bool sleepMenu,asleep,trackingFlight;
    bool SleepScreen=>asleep||sleepMenu;
    double sleepStart,sleepUntil;
    int nap;
    float driftShot;
    double Ramp=>ep.E.ThrottleDays/ep.E.Days;
    double Remaining=>Math.Max(0,departure.Duration-tripTime);
    double Flown=>ep.Distance(tripTime,departure.Duration);
    double TrackLength=>ep.Distance(departure.Duration,departure.Duration);
    double ToGo=>Math.Max(0,TrackLength-Flown);
    float BrakePhase=>Sat((float)(Remaining/Ramp));
    float CruiseFraction=>tripTime<Ramp?Sat((float)(tripTime/Ramp)):Smooth(BrakePhase);
    float MainDrive=>tripTime<Ramp?Smooth((float)(tripTime/Ramp)*8)*Smooth((float)(1-tripTime/Ramp)*6):0;
    float BrakeDrive=>4*BrakePhase*(1-BrakePhase);
    V TravelSun=>SolDirection*(float)HomeRange+Z*(float)Flown;
    void Depart(){
        departure=ep.Read(flightGate);leftHome=ep.Year;tripTime=0;
        leg=Transit.Outbound;HideChart();
        clockStop=sleepMenu=asleep=false;warp=0;
        pulseRemaining=driftShot=0;outside=trackingFlight=true;
        az=-.93f;elev=.32f;range=228;
        yaw=0;pitch=.035f;newsAge=0;Ping();
    }
    void Arrive(){
        if(chartOpen)HideChart();
        labReview=duties=atThreshold=false;
        clockStop=asleep=sleepMenu=resting=atlas=false;warp=0;
        if(listening)Librarian(false);
        if(!seated||outside){ChangeSeat(true);pitch=.036f;occupancy=1;}
        leg=Transit.Approach;passage=0;
        CruiseSky();
    }
    void RestoreHomeSky(){
        solarSky.SetShaderParameter("velocity",0f);
        solarSky.SetShaderParameter("glare",1f);
        solarSky.SetShaderParameter("sol_dir",SolDirection);
        solarSky.SetShaderParameter("disk_radius",SolarAngle);
        solarSky.SetShaderParameter("shell_radius",LatticeAngle);
        neptune.SetShaderParameter("sunward",SolDirection);
    }
    void CruiseSky(){
        // Floating origin at the hull. The bow points along -Z. Preserve the
        // angular diameter of distant objects within the camera far plane.
        V ice=IceGiant*10+Z*(float)(Flown*AuKm);
        float km=ice.Length();
        orbitPlanet.Visible=km<NeptuneKm*3500;
        orbitPlanet.Position=camera.Position+ice.Normalized()*3145;
        orbitPlanet.Scale=V.One*(ParkKm/km);
        orbitPlanet.MaterialOverride=neptune;
        V star=TravelSun;
        neptune.SetShaderParameter("sunward",star.Normalized());
        solarSky.SetShaderParameter("sol_dir",star.Normalized());
        solarSky.SetShaderParameter("disk_radius",(float)(SunKm/AuKm)/star.Length());
        solarSky.SetShaderParameter("shell_radius",CollectorAU/star.Length());
        solarSky.SetShaderParameter("glare",Math.Clamp((float)HomeRange/star.Length(),.045f,1));
        solarSky.SetShaderParameter("velocity",CruiseFraction*.01f);
        // Apparent 1,000 km throat. Compress distant ranges, never the angle.
        double gap=GateStandOff+ToGo*AuKm;
        portal.Visible=gap<2.2e6;
        if(portal.Visible){
            float scale=(float)(Math.Min(gap,5300)/gap);
            portal.Scale=V.One*scale;
            portal.Position=new V(-72*scale,1.6f+160*scale,-(float)Math.Min(gap,5300));
            portal.Rotation=new(-.041f,.21f,.258f);aperture.SetShaderParameter("contact",0f);
        }
    }
    void SleepPrompt(){
        if(tutorial){FlashNews("Lumen    /    Stay awake for this first approach");return;}
        if(Remaining<=Ramp){FlashNews("Final braking already in progress");return;}
        if(chartOpen)HideChart();
        sleepMenu=true;nap=0;warp=0;clockStop=false;Ping();
    }
    double NapDuration=>Math.Min(Math.Max(0,Remaining-Ramp),nap switch{1=>7/ep.E.Days,2=>30/ep.E.Days,3=>1,_=>double.MaxValue});
    void WakeFromFlight(string message){
        sleepMenu=asleep=false;warp=0;clockStop=false;
        if(resting)BunkKey(Key.E);
        FlashNews(message);
    }
    bool FlightInput(InputEvent ev,Key k,bool press){
        if(paused)return false;
        if(atlas){
            if(press&&k==Key.P){clockStop=!clockStop;return true;}
            if(press&&k==Key.F){clockStop=false;warp=(warp+1)%rates.Length;return true;}
            return false;
        }
        bool button=ev is InputEventJoypadButton;
        if(press&&(button||ev is InputEventKey))pad=button;
        if(SleepScreen){
            if(!press)return true;
            if(k==Key.Escape){WakeFromFlight(asleep?"Sleep interrupted":"Standing by");return true;}
            if(asleep){if(k==Key.P)clockStop=!clockStop;return true;}
            if(k is Key.Left or Key.Right or Key.A or Key.D)nap=(nap+(k is Key.Left or Key.A?3:1))%4;
            if(k is Key.E or Key.Space or Key.Enter){
                sleepStart=tripTime;sleepUntil=tripTime+NapDuration;
                sleepMenu=false;asleep=true;Ping();
            }
            return true;
        }
        if(outside&&(ev is InputEventMouseMotion mm&&mm.Relative.Length()>1||ev is InputEventMouseButton))trackingFlight=false;
        if(!press)return false;
        if(k==Key.P){clockStop=!clockStop;return true;}
        if(k==Key.F){warp=(warp+1)%rates.Length;clockStop=false;return true;}
        if(k==Key.G||button&&k==Key.Escape&&!outside&&!seated&&!listening&&!resting){
            if(listening)Librarian(false);
            if(resting)BunkKey(Key.G);
            if(seated)ChangeSeat(false);
            outside=false;CancelGesture();route=null;atlas=true;bare=false;return true;
        }
        if(k==Key.K&&!listening){OpenChart();return true;}
        if(k==Key.Z||button&&k==Key.E){SleepPrompt();return true;}
        if(button&&k==Key.L)k=Key.V;
        if(k==Key.V){
            if(listening)Librarian(false);
            if(resting)BunkKey(Key.V);
            CancelGesture();route=null;outside=!outside;trackingFlight=false;return true;
        }
        if(k==Key.C||button&&k==Key.Q){
            if(listening)Librarian(false);
            if(resting)BunkKey(Key.E);
            if(seated)ChangeSeat(false);
            selected=Array.FindIndex(points,p=>p.key=="cabin");Guide();
            route=Route(feet,InLibrary(.46f,0,.61f));return true;
        }
        if(k is Key.E or Key.Enter or Key.Space){
            if(resting){if(k==Key.Space)SleepPrompt();else BunkKey(Key.E);return true;}
            if(!outside&&route==null&&AtBed){Use();if(!tutorial)SleepPrompt();return true;}
            if(outside||seated){if(outside)outside=false;else ChangeSeat(false);return true;}
        }
        if(seated&&!outside&&k is Key.Left or Key.Right or Key.Up or Key.Down or Key.A or Key.D or Key.W or Key.S)return true;
        if(k==Key.T||button&&k==Key.Home)return true;
        return false;
    }
    void Fly(float dt){
        if(sleepMenu||atThreshold)return;
        double next;
        if(asleep){
            next=Math.Min(sleepUntil,tripTime+dt*(sleepUntil-sleepStart)/4.5);
            if(calibratedAt>ep.Year)next=Math.Min(next,calibratedAt-leftHome+1e-11);
            // Stop at the first warning or closure, even across a long sleep.
            for(int j=ep.First;j<ep.First+3;j++){
                double end=ep.End(j),life=end-ep.Opening(j);
                foreach(double t in new[]{end-life*ep.E.Early,end-life*ep.E.Urgent,end}){
                    if(t>ep.Year+1e-10&&t<leftHome+next)next=t-leftHome+1e-11;
                }
            }
        }else{
            // Spend a few seconds on each burn. The simulation clock eases
            // through the first and last kilometres, distance stays physical.
            double step=dt*Math.Sqrt(rates[warp])/8;
            if(tripTime<Ramp){
                double u=Math.Pow(tripTime/Ramp,1.0/3);
                next=Ramp*Math.Pow(Math.Min(1,u+step),3);
            }else if(Remaining>Ramp+1e-10){
                next=Math.Min(departure.Duration-Ramp,tripTime+dt*rates[warp]*ep.E.TransitDaysPerSecond/ep.E.Days);
                if(next>=departure.Duration-Ramp){
                    warp=0;FlashNews("Atlas    /    Braking for Gate "+flightGate.ToString("00"));
                }
            }else{
                // Give the last kilometres enough screen time to resolve the
                // aperture without spending half the burn at near-zero speed.
                const double exponent=1.52;
                double u=Math.Pow(Math.Min(1,Remaining/Ramp),1/exponent);
                next=departure.Duration-Ramp*Math.Pow(Math.Max(0,u-step),exponent);
            }
        }
        string notice=ep.Advance(Math.Max(0,next-tripTime));tripTime=next;
        if(notice!=null)WakeFromFlight(notice);
        else if(asleep&&tripTime>=sleepUntil-1e-10){
            bool final=Remaining<=Ramp+1e-10;
            if(final){ChangeSeat(true);pitch=.036f;occupancy=1;}
            WakeFromFlight(final?"Atlas    /    Final braking":"Atlas    /    Sleep complete");
        }
        if(outside&&!chartOpen&&trackingFlight){
            if(Abs(Axis(JoyAxis.RightX))+Abs(Axis(JoyAxis.RightY))>.03f)trackingFlight=false;
            driftShot+=dt;
            az=-.93f+.52f*Smooth(driftShot/11)+.31f*Sin(driftShot*.112f);
            elev=.315f+.092f*Sin(driftShot*.137f);
        }
        if(Remaining<=1e-12){
            if(!duties&&!atlas&&seated&&!chartOpen)Arrive();
            else{
                if(chartOpen)HideChart();
                atThreshold=true;warp=0;clockStop=false;bare=false;
                FlashNews("At the gate    /    Take the helm when ready");
            }
        }
    }
    void DrawVoyage(){
        if(SleepScreen){
            Bar(-1800,-1500,5600,4000,new Color("030910e9"));
            float ratio=asleep?Sat((float)((tripTime-sleepStart)/(sleepUntil-sleepStart))):0;
            TxtNav($"ATLAS    /    GATE {flightGate:00}    /    "+(asleep?"SUSPENDED":"SLEEP"),478,325,18,Gold);
            string duration=nap switch{0=>"Until final braking",1=>"Seven days",2=>"Thirty days",_=>"One year"};
            TxtNav(asleep?$"{(tripTime-sleepStart)*ep.E.Days:N1} days asleep":duration,475,394,46,Paper,false);
            Bar(478,434,642,3,ruleInk);Bar(478,434,642*ratio,3,Gold);
            TxtNav($"{ep.E.Epoch+ep.Year:N4} CE    /    "+SolText(),478,478,18,SteelBlue);
            TxtNav(asleep?$"{(sleepUntil-tripTime)*ep.E.Days:N1} days to wake    /    "+(clockStop?"Paused":"In transit"):
                $"{NapDuration*ep.E.Days:N1} days    /    Atlas will wake you for alerts",478,518,18,Paper);
            TxtNav(asleep?(pad?"B   Wake     Start   Pause":"Esc   Wake     P   Pause"):
                (pad?"D-pad   Duration      A   Sleep      B   Cancel":"A D   Duration      Space   Sleep      Esc   Cancel"),478,586,18,Gold);
            return;
        }
        if(bare)return;
        if(listening){PlayerPanel();return;}
        Minimap();
        string phase=atThreshold?"HOLDING":tripTime<Ramp?"ACCELERATION":Remaining<=Ramp+1e-10?"BRAKING":"CRUISE";
        Bar(48,45,464,191,new("060d18dc"));Bar(48,45,3,148,Gold);
        TxtNav($"GATE {flightGate:00}    /    {phase}    /    "+(clockStop?"PAUSED":rates[warp]+"×"),72,78,17,Gold);
        string speed=CruiseFraction is >0 and <.005f?"<0.005":CruiseFraction.ToString("0.00");
        TxtNav($"{speed}% c     {CruiseFraction*2997.92458f:N0} km/s",70,119,29,Paper,false);
        string rangeText=ToGo<.01?$"{ToGo*AuKm:N0} km":$"{ToGo:N2} AU";
        string timeText=Remaining<Ramp?$"{Remaining*ep.E.Days*86400:N0} s":$"{Remaining*ep.E.Days:N2} days";
        TxtNav($"{rangeText} left    /    {timeText}",72,152,17,SteelBlue);
        Bar(72,174,414,2,ruleInk);Bar(72,174,414*(float)(Flown/TrackLength),2,Gold);
        TxtNav($"{ep.E.Epoch+ep.Year:N4} CE    /    "+SolText(),50,221,16,Paper);
        if(atThreshold)TxtNav((pad?"Y":"K")+"    Take the helm to cross",51,253,17,Gold);
        else if(newsAge>0)TxtNav(news,51,253,17,Gold);
        string context=route!=null?"Take control":AtBed?"Sleep":seated?(outside?"Bridge":"Stand"):outside?"Deck":Near()!=null?"Use":"Interact";
        string sleep=tutorial||atThreshold?"":pad?"RB   Sleep    ":"Z   Sleep    ";
        string prompt=pad?$"A   {context}    RS   Work    X   View    Y   Chart    {sleep}LB   Cabin    LS   Rate    Start   Pause":
            $"E   {context}    Tab   Work    G   Decks    V   View    K   Chart    {sleep}C   Bunk    F   Rate    P   Pause";
        Bar(243,798,1114,56,panelBG);TxtNav(prompt,271,833,18,Paper,true,1056);
    }
}
