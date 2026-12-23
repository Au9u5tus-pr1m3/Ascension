public partial class Helios {
    // Only the story launch opts in. The chart shortcut remains free flight.
    bool lumenOpening,tutorial,sawSol,registered,bridgeArrival,delivered;
    readonly string[] callsigns={"Helios","Aurora","Pioneer","Horizon","Odyssey","Meridian"};
    int callsign;
    string FleetTitle=>callsigns[callsign];
    string GuideGoal=>delivered?"research":"helm";
    bool AtGoal=>Near()?.key==GuideGoal||!delivered&&OnBridge&&Dist(feet,Chair)<2.40f;
    bool OnLesson=>tutorial&&!inPod&&!atlas&&!paused&&!outside&&!listening&&!resting&&!driveDesk;
    V[] trail=Array.Empty<V>();
    V tracedFrom=new(999,999,999);
    float trailDistance;
    int GoalIndex=>Array.FindIndex(points,s=>s.key==GuideGoal);
    void NewTrail(){
        selected=GoalIndex;
        tracedFrom=new(999,999,999);
        replyTime=0;bare=false;
        Ping();
    }
    void GuideStep(float dt){
        if(!OnLesson||leg!=Transit.Home||chartOpen)return;
        if(!bridgeArrival&&OnBridge){
            bridgeArrival=true;
            Ping();
        }
        if(seated)return;
        if(tracedFrom.DistanceTo(feet)>.32f){
            tracedFrom=feet;
            trail=Route(feet,lookup[GuideGoal].p).ToArray();
            trailDistance=0;V prev=feet;
            foreach(V step in trail){trailDistance+=step.DistanceTo(prev);prev=step;}
        }
        if(delivered&&sampleLinked)growTime+=dt;
    }
    bool LessonInput(Key k,bool press,InputEvent ev){
        bool accept=k is Key.E or Key.Space or Key.Enter;
        bool button=ev is InputEventJoypadButton;
        if(press&&(button||ev is InputEventKey))pad=button;
        if(scope){
            if(press&&(accept||k is Key.Z or Key.Escape)){
                sawSol=true;Optics(false);
            }
            return true;
        }
        if(!press||chartOpen||leg!=Transit.Home||paused||atlas||resting||listening||outside||driveDesk||inPod)return false;
        if(seated&&k==Key.Z){Optics(true);return true;}
        if(!tutorial)return false;
        if(!seated){
            if(delivered&&sampleLinked){
                if(accept&&growTime>=1.4f){tutorial=false;Say("First Light complete. Gate 05 is available.");Ping();}
                return true;
            }
            if((k is Key.Tab or Key.K)||(button&&k==Key.L)){
                if(route!=null){route=null;return true;}
                if(!AtGoal){NewTrail();Guide();return true;}
                accept=true;
            }
            if(accept&&AtGoal){
                route=null;
                if(delivered)LinkSample();
                else ChangeSeat(true);
                return true;
            }
            return false;
        }
        if(k==Key.Escape){ChangeSeat(false);return true;}
        if(delivered){
            if(accept){ChangeSeat(false);NewTrail();}
            return true;
        }
        if(!sawSol){
            if(accept||k==Key.K)Optics(true);
            return true;
        }
        if(!registered){
            int turn=k switch{Key.Left or Key.A=>-1,Key.Right or Key.D=>1,_=>0};
            if(turn!=0){callsign=(callsign+turn+callsigns.Length)%callsigns.Length;Ping();}
            if(accept||k==Key.K){
                registered=true;targetGate=0;OpenChart();
            }
            return true;
        }
        if(accept||k==Key.K||k==Key.L){OpenChart();return true;}
        return true;
    }

    void LessonCard(int number,string title,string detail,string action){
        Bar(48,47,571,149,new("060e19ed"));
        Bar(48,47,3,149,Gold);
        TxtNav($"LUMEN    /    FIRST LIGHT                 {number:00}  /  09",72,78,16,Gold);
        TxtNav(title,70,119,28,Paper,false,521);
        TxtNav(detail,72,150,18,SteelBlue,false,515);
        TxtNav(action,72,179,16,Gold,true,520);
    }
    void DrawLesson(){
        string use=pad?"A":"E";
        if(seated){
            if(delivered)LessonCard(9,"Back at Neptune","Gate 04 closed. The Descender returned with a sample.",use+"   Stand and take it to Research");
            else if(!sawSol){
                LessonCard(2,"Look back at the Sun",$"Neptune parking orbit    /    Sol is {HomeRange:0.00} AU away.",use+"   Resolve the Dyson lattice     "+(pad?"B":"Esc")+"   Stand");
                if(!camera.IsPositionBehind(camera.Position+SolDirection)){
                    P at=ChartPoint(camera.UnprojectPosition(camera.Position+SolDirection));
                    if(at.X>70&&at.X<1460&&at.Y>223&&at.Y<810){Target(at,26,Gold);TxtNav("SOL",at.X+35,at.Y+6,16,Gold);}
                }
            }else if(!registered){
                LessonCard(3,"Name your fleet","Choose the callsign Atlas will use for this voyage.",
                    (pad?"D-pad":"A / D")+"   Choose     "+use+"   Register fleet");
                Bar(531,704,538,105,panelBG);
                overlay.DrawString(ui,new P(607,769),FleetTitle,HorizontalAlignment.Center,386,36,Paper);
            }else LessonCard(4,"Read Gate 04",FleetTitle+" is holding at Neptune.",(pad?"Y":"K")+"   Open navigation     "+(pad?"B":"Esc")+"   Stand");
            return;
        }
        if(sampleLinked){DrawGrove();return;}
        if(AtGoal){
            if(delivered)LessonCard(9,"Transfer the sample","Research bank    /    Cradle ready",use+"   Link the Cradle to the Grove");
            else LessonCard(2,"Take the helm","Atlas has aligned the bridge optics with Sol.",use+"   Sit in the command chair");
            return;
        }
        bool auto=route!=null;
        string title=delivered?"Reach the research bank":OnBridge?"Bridge reached   /   Take the helm":"Walk to the bridge";
        string info=$"{Math.Max(1,trailDistance):0} m    /    "+(mapEnabled?"Route on minimap":"M   Show minimap");
        string input=auto?use+"   Take control":(pad?"Left stick   Walk     X   Follow Atlas":"WASD   Walk     Mouse   Look     Tab   Follow Atlas");
        LessonCard(delivered?9:OnBridge?2:1,title,info,input);
        if(OnBridge&&!delivered){
            Bar(48,207,571,71,new("060e19df"));
            TxtNav("ATLAS",72,234,15,Gold);
            TxtNav("Welcome to the bridge, Commander. We’re in Neptune orbit.",72,262,18,Paper,false,518);
        }
    }
    void ChartLesson(){
        var a=pad?"A":"Space";
        string text;
        if(clockStop)text=(pad?"Start":"P")+"    Resume the mission clock";
        else if(inspectBody)text=(pad?"B":"Esc")+"    Return to the gate controls";
        else if(leg==Transit.Window)text=gateDelay>0?"Wait for the launch bearing to reach zero.":$"Hold {a} to launch toward Gate 04.";
        else if(leg==Transit.Outbound)text=(pad?"LS":"F")+"    Change speed     /     Atlas will stop at the gate.";
        else if(heard.Contains(4))text=a+"    Plot a course to Gate 04";
        else if(acquired==0)text=(pad?"X":"L")+"    Listen to the light coming through Gate 04";
        else if(acquired<1)text="Gathering light from the other side…";
        else if(bearing!=Band)text=(pad?"D-pad":"A / D")+"    Line up the gold marks with the dark lines.";
        else text=a+"    Confirm the matching spectrum";
        Bar(58,730,1010,66,panelBG);
        TxtNav($"FIRST LIGHT   /   {FleetTitle.ToUpperInvariant()}    •    "+(leg==Transit.Home?"04   LISTEN":"05   INTERCEPT"),77,755,15,Gold);
        TxtNav(text,76,783,20,Paper,false);
    }
}
