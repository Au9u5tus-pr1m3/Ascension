public partial class Helios {
    bool pad;
    SystemFont ui,code;
    static Color Paper=new("ebe8df"),Faint=new("abaeb3"),Gold=new("f4ba71"),SteelBlue=new("91c7f1"),Pen=new("101216");
    void Interface(){
        var layer=new CanvasLayer();AddChild(layer);
        overlay=new Control{Size=new P(1600,900),MouseFilter=Control.MouseFilterEnum.Ignore};layer.AddChild(overlay);
        ui=new SystemFont{FontNames=new[]{"Segoe UI","Arial"}};
        code=new SystemFont{FontNames=new[]{"Consolas","Courier New"}};
        overlay.Draw+=PaintHUD;
    }
    void Say(string text){answer=text;replyTime=4.65f;}
    void Use(){
        if(inPod){opening=true;Ping();return;}
        if(route!=null){route=null;return;}
        if(outside)return;
        var item=Near();
        if(AtBed){resting=true;walk=replyTime=0;bare=false;yaw=2.232f;pitch=-.018f;Ping();return;}
        if(AtTray){Librarian(true);PlaySample();return;}
        if(item==null){Say("Open the route map and I can guide you.");return;}
        if(item.key=="cabin"){Librarian(true);return;}
        if(item.key=="helm"){ChangeSeat(true);return;}
        if(item.key=="research"&&LabAvailable){
            duties=true;workRow=workKeys.Length+(Locker!=null?1:0);replyTime=0;Ping();return;
        }
        Operate(item);
        Ping();
    }
    void Reset(){
        CancelGesture();seated=inPod=opening=false;release=1;feet=new(0,0,12.86f);yaw=0;pitch=-.084f;walk=0;atlas=outside=paused=false;route=null;replyTime=0;
    }
    public override void _Input(InputEvent e){
        if(proof||checks||closing||reel)return;
        if(NavEvent(e))return;
        if(e is InputEventMouseMotion mm){
            if(!paused&&!atlas&&!testing&&Input.MouseMode==Input.MouseModeEnum.Captured)Pan(mm.Relative.X*.0022f,mm.Relative.Y*.0022f);
            return;
        }
        if(!e.IsPressed()||e.IsEcho())return;
        if(e is InputEventMouseButton m){

            int dir=m.ButtonIndex==MouseButton.WheelUp?-1:m.ButtonIndex==MouseButton.WheelDown?1:0;
            if(outside)range=Math.Clamp(range+dir*8,47,348);
            if(atlas&&dir!=0)selected=(selected+dir+points.Length)%points.Length;return;
        }
        pad=e is InputEventJoypadButton;
        Key k=e is InputEventKey key?key.Keycode:Key.None;
        if(e is InputEventJoypadButton j)k=j.ButtonIndex switch{
            JoyButton.A=>Key.E,JoyButton.B=>atlas||paused||driveDesk?Key.Escape:outside?Key.V:seated||listening||resting||route!=null?Key.E:Key.Escape,
            JoyButton.Y=>Key.G,JoyButton.X=>(seated||driveDesk||listening)&&!outside?Key.Space:Key.V,JoyButton.Start=>Key.Escape,JoyButton.Back=>paused?Key.Q:Key.H,
            JoyButton.DpadLeft=>atlas||seated||driveDesk||listening?Key.Left:Key.R,JoyButton.DpadRight=>atlas||seated||driveDesk||listening?Key.Right:Key.N,
            JoyButton.DpadDown=>atlas||seated||driveDesk||listening?Key.Down:Key.U,JoyButton.DpadUp=>atlas||seated||driveDesk||listening?Key.Up:Key.F2,
            JoyButton.LeftStick when seated=>Key.P,JoyButton.RightStick=>Key.T,JoyButton.LeftShoulder=>Key.J,JoyButton.RightShoulder=>Key.F11,_=>Key.None};

        if(ThrusterKey(k))return;
        if(!paused&&!outside&&!inPod&&!atlas&&(k==Key.Q||e is InputEventJoypadButton {ButtonIndex:JoyButton.Misc1})&&ServiceRail())return;
        if(BunkKey(k)||PlayerKey(k)||AtHelm(k))return;
        if(k==Key.C&&!paused&&!inPod&&!seated&&!listening){
            selected=Array.FindIndex(points,p=>p.key=="cabin");Guide();return;
        }
        if(!inPod&&!paused&&!seated&&(k==Key.B||(atlas&&e is InputEventJoypadButton {ButtonIndex:JoyButton.X}))){
            selected=Array.FindIndex(points,p=>p.key=="dock");Guide();return;
        }
        if(atlas){
            int d=k switch{Key.W or Key.Up=>-1,Key.S or Key.Down=>1,Key.Left or Key.A=>-16,Key.Right or Key.D=>16,_=>0};
            selected=(selected+points.Length+d)%points.Length;
            if(k==Key.G||k==Key.Escape)atlas=false;
            if(k==Key.E||k==Key.Enter)Guide();
            return;
        }
        if(k==Key.Escape){
            CancelGesture();paused=!paused;
            if(!testing)Input.MouseMode=paused?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
            return;
        }
        if(paused){if(k==Key.Q)Close();return;}
        if(inPod&&k is Key.G or Key.V)return;
        switch(k){
            case Key.G:CancelGesture();route=null;atlas=true;bare=false;break;
            case Key.M:mapEnabled=!mapEnabled;break;
            case Key.J:showHand=!showHand;CancelGesture();Say(showHand?"Interaction hand on.":"Interaction hand off.");break;
            case Key.H:bare=!bare;break;
            case Key.E:case Key.Enter:Use();break;
            case Key.R:Reset();break;
            case Key.V:CancelGesture();outside=!outside;route=null;break;
            case Key.U:muted=!muted;break;
            case Key.F:footfalls=!footfalls;Say(footfalls?"Soft footsteps on.":"Footsteps off.");break;
            case Key.N:dark=!dark;energy=dark?.315f:1;foreach(var (light,power) in bulbs)light.LightEnergy=power*energy;break;
            case Key.F2:economy=!economy;GetViewport().Scaling3DScale=economy?.63f:.91f;break;
            case Key.F11:DisplayServer.WindowSetMode(DisplayServer.WindowGetMode()==DisplayServer.WindowMode.Fullscreen?DisplayServer.WindowMode.Windowed:DisplayServer.WindowMode.Fullscreen);break;
        }
    }
    void PaintHUD(){
        P size=GetViewport().GetVisibleRect().Size;
        float scale=Min(size.X/1600,size.Y/900);
        overlay.DrawSetTransform((size-new P(1600,900)*scale)/2,0,P.One*scale);
        void Text(string s,float x,float y,int h,Color col,bool mono=false)=>overlay.DrawString(mono?code:ui,new(x,y),s,HorizontalAlignment.Left,-1,h,col);
        void Rect(float x,float y,float w,float h,Color c)=>overlay.DrawRect(new Rect2(x,y,w,h),c);
        void Line(P a,P b,float w,Color c)=>overlay.DrawLine(a,b,c,w,true);
        void Mid(string s,float y,int h,Color c){
            float x=800-ui.GetStringSize(s,HorizontalAlignment.Left,-1,h).X/2;
            Text(s,x+1,y+2,h,Colors.Black);Text(s,x,y,h,c);
        }
        if(wakeTime>=0){DrawWaking();return;}
        if(scope){DrawScope();return;}
        if(chartOpen){DrawNavigation();return;}
        if(PortalView){DrawPortal();return;}
        if(duties&&!paused){if(InFlight)WatchFlight();DutyPanel();return;}
        if(paused){
            Rect(0,0,1600,900,new("07090df3"));
            Text("HELIOS     /     ASCENSION",530,192,18,Gold,true);
            Text("Walkthrough paused",530,248,41,Paper);
            var rows=pad?new[]{"Left stick    Walk    /    Press to run","Right stick   Look","A             Use or release guidance","Y             Route map","X             Exterior","RS            Thrusters","D-pad         Reset, lighting, audio, quality","LB / RB       Interaction hand / Full screen","Back          Quit","Start         Resume"}:
                new[]{"WASD   /   Shift     Walk   /   Run","Mouse                Look","Ctrl   /   Alt       Slow   /   Brisk","G   /   M            Route map   /   Minimap","E                    Use or follow route","V   /   Wheel        Exterior   /   Zoom","P   /   T            Bridge drives   /   Exterior test","R   /   N   /   U    Bridge   /   Night   /   Sound","J   /   H            Interaction hand   /   Prompts","F                    Soft footsteps   /   "+(footfalls?"On":"Off"),"F2  /   F11          Quality   /   Full screen","Esc /   Q            Resume   /   Quit"};
            for(int i=0;i<rows.Length;i++)Text(rows[i],530,302+i*41,19,Paper,true);
            return;
        }
        if(atlas){
            Rect(0,0,1600,900,new("05070bba"));
            Rect(127,90,1346,720,new("10141afc"));
            Rect(127,90,1346,2,Gold);
            Text(InFlight?(atThreshold?(pad?"Y":"K")+"    At the gate    /    Take the helm":$"GATE {flightGate:00}    /    {Remaining*ep.E.Days:N1} DAYS    /    "+(clockStop?"PAUSED":rates[warp]+"×")):"ATLAS     /     LUMEN ACCESS",180,148,18,Gold,true);
            Text("Noah's route",178,210,43,Paper);
            bool dockTarget=points[selected].key=="dock";
            Rect(879,172,531,46,dockTarget?new Color("483524"):new Color("1a2937"));
            Text((pad?"X":"B")+"   Spacecraft dock    /    Starboard    01 + 02",900,203,18,dockTarget?Gold:SteelBlue,true);
            Text("THINKERS     1,000,000   ACTIVE     2,000,000   STANDBY",831,153,17,Faint,true);
            Line(new(180,245),new(1421,245),1,new("42454b"));
            P Proj(V p)=>new P(402+p.X*7.14f,274+p.Z*4.14f);
            Color shell=new("242c36");
            foreach(int s in sides){
                for(int k=0;k<107;k++){
                    float x=Width(k);Line(Proj(new(s*8.51f,0,k)),Proj(new(s*x,0,k)),4.24f,shell);
                }
            }
            foreach(var edge in paths){
                var a=Proj(edge.A);var b=Proj(edge.B);
                bool over=edge.A.Y>2.45f&&edge.B.Y>2.45f;
                if(over)Line(a,b,8,Pen);
                Line(a,b,over?4:3,Abs(edge.A.X)>23.5f?SteelBlue:new Color("87919a"));
            }
            Rect(345,262,114,79,new("343f48"));
            Rect(221,447,56,40,new("394148"));Rect(528,482,55,59,new("394148"));
            foreach(var b in benches.Values)Line(Proj(b.Centre),Proj(b.World(0,2.42f)),10,new Color("73808a"));
            Line(Proj(new(17,High,58)),Proj(new(25,High,58)),6,SteelBlue);
            for(int i=0;i<points.Length;i++){
                var p=points[i];
                var dot=Proj(p.p);
                bool on=i==selected;
                overlay.DrawCircle(dot,on?7:3.3f,on?Gold:Paper);
                if(on)overlay.DrawArc(dot,12,0,Tau,40,Gold,1,true);
                if(p.key=="dock")continue;
                float x=659+(i/16)*385,y=275+i%16*29;
                if(on){Rect(x-11,y-21,354,27,new("3a3025"));Rect(x-11,y-21,3,27,Gold);}
                Text((i+1).ToString("00"),x+4,y,16,on?Gold:Faint,true);
                Text(p.name,x+47,y,18,on?Gold:Paper);
            }
            overlay.DrawCircle(Proj(feet),6,SteelBlue);
            overlay.DrawArc(Proj(feet),10,0,Tau,40,SteelBlue,1.6f,true);
            Line(new(180,732),new(1421,732),1,new("42454b"));
            Text("●    Noah",206,772,18,SteelBlue);
            Text(points[selected].name,371,772,18,Gold);
            Text(pad?"D-pad   Choose      A   Walk      B   Close":"W S   Choose       E   Walk       G   Close",838,772,18,Paper,true);
            return;
        }
        if(inPod){
            if(release<1){
                float fade=Sat(1-timer*.97f);
                Rect(0,0,1600,900,new(0,0,0,.15f+.84f*fade));
                Rect(531,674,538,115,new("080d13e7"));
                Mid("N O A H     /     S L E E V E    0 1",716,18,Gold);
                Mid(opening?"Releasing clamps":(pad?"A":"E")+"    Open pod",758,25,Paper);
                Rect(531,786,538*release,3,Gold);
            }
            return;
        }
        if(InFlight){
            if(SleepScreen||outside||seated){DrawVoyage();return;}
            if(!bare)WatchFlight();
        }
        if(OnLesson&&leg==Transit.Home){
            Minimap();DrawLesson();return;
        }
        if(bare)return;
        if(driveDesk){DriveHUD();return;}
        if(thrustView){
            Rect(476,781,648,86,new("06090edc"));
            Mid((Braking?"BOW    /    04     BRAKING":"STERN    /    05     MAIN DRIVE")+"       "+(Firing<.015f?"COAST":$"{Firing*100:0}%"),815,21,Paper);
            Mid(pad?"A   Switch bank       RS   Return       X   Orbit":"Space   Switch bank       T   Return       V   Orbit",844,16,Gold);
            Rect(476,861,648*Firing,2,SteelBlue);return;
        }
        if(listening){PlayerPanel();return;}
        if(resting){
            Rect(548,791,504,63,new("06090edd"));
            Mid($"Sleeve charge   {cell:0}%         "+(pad?"A":"E")+"   Get up",831,21,Paper);
            return;
        }
        Minimap();
        if(seated&&!outside){InstrumentsHUD();return;}
        Telemetry();
        string use=pad?"A":"E",map=pad?"Y":"G";
        string hint=pad?"Y   Map       X   Exterior       Start   Controls":"G   Map       C   Cabin       B   Dock       V   Exterior       T   Thrusters       Esc   Controls";
        if(InFlight)hint=pad?"RS   Work       B   Decks       Y   Chart       X   Exterior       Start   Pause":"Tab   Work       G   Decks       K   Chart       V   Exterior       F   Rate       P   Pause";
        string headline="";
        if(outside){
            headline=OrbitReadout();
            hint=pad?"Right stick   Orbit      A   Fire / Cut      RS   Cameras      X   Return":"Mouse   Orbit       Wheel   Zoom       Space   Fire / Cut       T   Cameras       V   Return";
        }else if(route!=null){
            headline="ATLAS     /     "+points[selected].name;
            hint=use+"   Take control";
        }else if(replyTime>0)headline="ATLAS     /     "+answer;
        else if(InFlight&&AtBed&&!tutorial)headline="Bunk      /      "+use+"   Sleep through transit";
        else if(AtBed)headline="Bunk      /      "+use+"   Rest and recharge";
        else if(AtTray)headline=(lumenOpening?"Private archive":"Recordings")+"      /      "+use+"   Sit by the window";
        else if(Near() is Site s){

            string action=s.key=="research"&&LabAvailable?"Research and quarantine":ActionFor(s);
            if(!pad&&benches.ContainsKey(s.key))hint="Q   Slide carriage       G   Route map       Tab   Work";
            headline=s.name+"      /      "+use+"   "+action;
        }else if(timer>12&&!InFlight)hint=pad?map+"   Route map":"G   Route map       K   Star chart       C   Cabin       B   Spacecraft dock";
        if(!InFlight&&OnBridge&&!pad&&route==null)hint="K   Chart       Tab   Work       P   Drives       G   Decks       Esc   Controls";
        if(headline!=""){
            Rect(385,777,830,84,new("06090edb"));Mid(headline,812,21,Paper);
        }else Rect(374,822,852,39,new("06090eb0"));
        Mid(hint,847,16,Gold);
    }
}
