public partial class Helios {
    enum Transit { Home, Window, Outbound, Approach, Crossing, Remote, Returning }
    Expedition ep;
    SkyIndex catalogue;
    Transit leg;
    bool chartOpen,holdCourse,dragChart,clockStop;
    int scaleIndex,skyChoice,worldChoice,warp,flightGate;
    float skySpin,skyPitch,confirm,passage,newsAge,acquired;
    double leftHome,tripTime,gateDelay;
    Intercept departure;
    string news="";
    readonly int[] rates={1,4,16};
    readonly HashSet<int> heard=new(),visited=new();
    readonly List<(P at,int index)> picks=new();
    List<SkyIndex.Entry> Entries=>scaleIndex==2?catalogue.Deep:catalogue.Local;
    int SelectedGate=>ep.First+targetGate;
    int LiveGate=>leg==Transit.Home?SelectedGate:flightGate;
    string GateTag(int i)=>"EG  "+i.ToString("00");
    string MissionRoot=>ProjectSettings.GlobalizePath("res://FirstLight");
    void PrepareNavigation(){
        ep=new Expedition(System.IO.Path.Combine(MissionRoot,"flight.json"));
        surveyRules=FieldRules.Load(MissionRoot);
        lumenOpening=!testing&&!args.Contains("--audio-review");
        if(checks){CheckNavigation();return;}
        if(proof||reel&&!transitReel)return;
        ChartResources();
        MakePortal();
        if(args.Contains("--waking")||args.Contains("--lesson-test")){
            tutorial=true;wakeTime=0;
        }
        if(args.Contains("--chart")){
            Reset();ChangeSeat(true);occupancy=1;View();Refresh();OpenChart();
        }
    }
    void LoadSky()=>catalogue??=new SkyIndex(MissionRoot);
    void OpenChart(){
        LoadSky();CancelGesture();
        BuildDiorama();chartOpen=true;cosmos.Visible=true;SelectScale(0);
        chartLevel=goalLevel;flightFocus=0;ChartView();
        Input.MouseMode=Input.MouseModeEnum.Visible;
        Ping();
    }
    void HideChart(){
        if(!chartOpen)return;
        CloseStudy();chartOpen=false;cosmos.Visible=false;camera.CullMask=normalMask;
        camera.Environment=null;camera.Far=8500;panChart=false;acquired=0;holdCourse=dragChart=false;confirm=0;
        Input.MouseMode=Input.MouseModeEnum.Captured;
        if(leg==Transit.Window){leg=Transit.Home;charted=false;}
        if(!InFlight){clockStop=false;warp=0;}
    }
    void SelectScale(int n){
        CloseStudy();tracing=false;landmarks.Clear();
        scaleIndex=(n+3)%3;
        goalLevel=n<0?MinLevel:scaleIndex switch{0=>SolLevel,1=>DiscLevel,_=>MaxLevel};
        if(n==0||n<0){skySpin=-.24f;skyPitch=.62f;}
        pivot=chartShift=P.Zero;
        inspectBody=centred=panChart=dragChart=false;
        picks.Clear();gatePicks.Clear();
    }
    void Inspect(int band,int id){
        scaleIndex=band;skyChoice=Math.Max(0,id);worldChoice=0;
        inspectBody=true;centred=false;flightFocus=0;Ping();
    }
    void FlashNews(string msg){news=msg;newsAge=4;Ping();}
    void TuneGate(int slot){
        if(leg!=Transit.Home&&leg!=Transit.Window)return;
        if(tutorial&&slot!=0){FlashNews("First Light    /    Read Gate 04 first");return;}
        inspectBody=centred=false;
        leg=Transit.Home;targetGate=(slot+3)%3;
        locked=charted=holdCourse=false;acquired=confirm=0;Ping();
    }
    P ChartPoint(P xy){
        var size=GetViewport().GetVisibleRect().Size;
        float s=Min(size.X/1600,size.Y/900);
        return (xy-size*.5f)/s+new P(800,450);
    }
    bool NavEvent(InputEvent ev){
        if(ep==null)return false;
        bool pressed=ev.IsPressed()&&!ev.IsEcho();
        Key key=ev is InputEventKey kb?kb.Keycode:ev is InputEventJoypadButton jb?jb.ButtonIndex switch{
            JoyButton.A=>Key.Space,JoyButton.B=>Key.Escape,JoyButton.X=>Key.L,JoyButton.Y=>Key.K,
            JoyButton.LeftShoulder=>Key.Q,JoyButton.RightShoulder=>Key.E,
            JoyButton.DpadUp=>Key.Up,JoyButton.DpadDown=>Key.Down,
            JoyButton.DpadLeft=>Key.Left,JoyButton.DpadRight=>Key.Right,
            JoyButton.LeftStick=>Key.F,JoyButton.RightStick=>Key.Home,JoyButton.Start=>Key.P,_=>Key.None}:Key.None;
        if(wakeTime>=0){if(pressed)pad=ev is InputEventJoypadButton;WakeEvent(key,pressed);return true;}
        if(pressed&&InFlight&&atThreshold&&!paused&&key==Key.K){Arrive();return true;}
        if(pressed&&InFlight&&chartOpen&&(key==Key.Tab||key==Key.Home&&ev is InputEventJoypadButton))HideChart();
        if(WorkEvent(ev,key,pressed))return true;
        if(LessonInput(key,pressed,ev))return true;
        if(!chartOpen&&InFlight)return FlightInput(ev,key,pressed);
        if(!chartOpen&&leg==Transit.Home){
            if(key!=Key.K||!pressed||inPod||outside||paused||atlas||driveDesk||resting||listening||
               route!=null||ev is InputEventJoypadButton&&!seated)return false;
            pad=ev is InputEventJoypadButton;OpenChart();return true;
        }
        if(ev is InputEventMouseMotion motion&&chartOpen){
            chartCursor=ChartPoint(motion.Position);
            P d=ChartPoint(motion.Position)-ChartPoint(motion.Position-motion.Relative);
            pickTravel+=d.Length();
            if(dragChart&&pickTravel>3)SpinSky(d.X*.006f,d.Y*.004f);
            if(panChart&&Studying)panGoal=(panGoal+d).LimitLength(350);
            else if(panChart)chartShift=(chartShift+d).LimitLength(475);
            return true;
        }
        if(ev is InputEventMouseButton mb&&chartOpen){
            pad=false;
            P pos=chartCursor=ChartPoint(mb.Position);
            if(mb.ButtonIndex==MouseButton.Right){panChart=pressed&&pos.X<1146;return true;}
            if(mb.ButtonIndex==MouseButton.Left){
                if(!pressed){
                    if(dragChart&&pickTravel<5&&acquired==0&&!Studying)ClickMark(mouseDown);
                    dragChart=false;holdCourse=false;confirm=0;return true;
                }
                if(!Studying&&pos.X>=1150&&pos.Y>=156&&pos.Y<327){
                    if(InFlight||leg==Transit.Remote)inspectBody=centred=false;
                    else TuneGate((int)((pos.Y-156)/57));
                    return true;
                }
                if(pos.X>=1150&&pos.Y>=699&&pos.Y<796)key=Key.Space;
                else if(pos.X>=1150&&pos.Y>=598&&pos.Y<691&&!Studying&&!inspectBody&&acquired==0)key=Key.L;
                else if(pos.X<1146&&pos.Y>88&&pos.Y<811){
                    dragChart=true;mouseDown=pos;pickTravel=0;return true;
                }else return true;
            }else if(pressed&&mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown){
                ZoomSky((mb.ButtonIndex==MouseButton.WheelUp?1:-1)*(mb.Factor>0?mb.Factor:1),pos,true);return true;
            }
        }
        if(ev is InputEventJoypadButton)pad=true;
        if(ev is InputEventKey)pad=false;
        if(!ev.IsPressed()&&key is Key.Space or Key.Enter){holdCourse=false;confirm=0;}
        if(!pressed)return true;
        if(key==Key.F11)return false;
        if(!chartOpen){
            if(leg==Transit.Remote){
                if(ev is InputEventMouseButton mb2)SurveyClick(mb2);
                else SurveyInput(key);
                return true;
            }
            if(tutorial&&leg==Transit.Approach&&key==Key.Escape){FlashNews("Gate 04    /    Awaiting confirmation");return true;}
            if(tutorial&&leg==Transit.Approach&&key==Key.E)key=Key.Space;
            if(leg==Transit.Approach&&key is Key.Space or Key.Enter or Key.Escape)StartCrossing(key==Key.Escape);
            return true;
        }
        if(key==Key.A)key=Key.Left;if(key==Key.D)key=Key.Right;
        if(key==Key.W)key=Key.Up;if(key==Key.S)key=Key.Down;
        if(StudyKey(key))return true;
        if(acquired>0&&TuneLight(key))return true;
        if(key==Key.Escape&&inspectBody){inspectBody=centred=false;return true;}
        if(key==Key.Z&&InFlight){SleepPrompt();return true;}
        if(tutorial&&leg==Transit.Window&&key==Key.L)return true;
        if(tutorial&&leg==Transit.Window&&key is Key.Up or Key.Down or Key.Left or Key.Right)return true;
        if(key is Key.K or Key.Escape){
            HideChart();
            return true;
        }
        if(key is Key.Key0 or Key.Key1 or Key.Key2 or Key.Key3 or Key.Q or Key.E or Key.Tab){
            int band=goalLevel<=MinLevel+.1f?-1:goalLevel<2.9f?0:goalLevel<8.45f?1:2;
            SelectScale(key switch{Key.Key0=>-1,Key.Key1=>0,Key.Key2=>1,Key.Key3=>2,
                Key.Q=>band<=-1?2:band-1,_=>band==2?-1:band+1});Ping();return true;
        }
        if(key==Key.Home){SelectScale(0);return true;}
        if(key==Key.I&&ScaleBand>0&&acquired==0){
            Inspect(ScaleBand,ScaleBand==2?catalogue.Deep.FindIndex(e=>e.Name=="M31"):catalogue.Hosts.Count);return true;
        }
        if(key==Key.P){clockStop=!clockStop;return true;}
        if(key==Key.F){warp=(warp+1)%3;clockStop=false;return true;}
        if(key is Key.Equal or Key.Minus or Key.KpAdd or Key.KpSubtract)ZoomSky(key is Key.Equal or Key.KpAdd?1:-1,mapCentre);
        int delta=key switch{Key.Up or Key.Left=>-1,Key.Down or Key.Right=>1,_=>0};
        if(inspectBody){
            if(delta!=0){
                if(key is Key.Up or Key.Down&&Entries[skyChoice].Planets.Length>0){
                    int n=Entries[skyChoice].Planets.Length;worldChoice=(worldChoice+delta+n)%n;
                }else{
                    skyChoice=(skyChoice+delta+Entries.Count)%Entries.Count;worldChoice=0;centred=false;
                }
            }
            if(key is Key.Space or Key.Enter){
                if(Entries[skyChoice].Planets.Length>0)ZoomSelected(1);
                else FocusObject();
            }
            return true;
        }
        if(leg==Transit.Remote){if(key is Key.Space or Key.Enter)HideChart();return true;}
        if(InFlight){if(key is Key.Space or Key.Enter)HideChart();return true;}
        if(delta!=0)TuneGate(targetGate+delta);
        if(tutorial&&leg==Transit.Home&&!heard.Contains(4)&&key is Key.Space or Key.Enter)key=Key.L;
        if(key==Key.L){
            if(heard.Contains(SelectedGate)){Inspect(1,catalogue.Echo(SelectedGate,ep.E.Seed));FocusObject();}
            else{acquired=.001f;bearing=0;clockStop=false;Ping();}
        }
        if(key is Key.Space or Key.Enter){
            if(!seated){
                HideChart();
                selected=Array.FindIndex(points,p=>p.key=="helm");
                if(Near()?.key=="helm")ChangeSeat(true);else Guide();
                return true;
            }
            if(leg==Transit.Home){
                if(ep.Read(SelectedGate,ep.Window(SelectedGate)/ep.E.Days).Budget<=0){
                    FlashNews("Intercept falls after closure");return true;
                }
                flightGate=SelectedGate;leg=Transit.Window;charted=true;
                gateDelay=ep.Window(flightGate);clockStop=false;Ping();
            }else holdCourse=true;
        }
        return true;
    }
    bool TuneLight(Key key){
        if(key is Key.Escape or Key.L or Key.K){acquired=0;return true;}
        if(key is Key.Right or Key.Left or Key.Up or Key.Down){
            bearing=(bearing+(key is Key.Right or Key.Up?1:11))%12;
            if(bearing==Band)Ping();
            return true;
        }
        if(key is not(Key.Enter or Key.Space))return false;
        if(acquired<1)FlashNews("Gathering light");
        else if(bearing!=Band)FlashNews("Align the gold ticks with the absorption lines");
        else{
            heard.Add(LiveGate);acquired=0;locked=true;
            FlashNews("Light matched    /    "+catalogue.Local[catalogue.Echo(LiveGate,ep.E.Seed)].Name);
        }
        return true;
    }
    void StartCrossing(bool back){
        if(chartOpen)HideChart();
        if(back&&leg==Transit.Remote)PackExpedition();
        if(!back)PrepareArrival();
        leg=back?Transit.Returning:Transit.Crossing;warp=0;clockStop=false;passage=0;
        if(!muted)transitSound?.Play();
    }
    void MissionStep(float dt){
        newsAge-=dt;
        if(chartOpen){
            SpinSky(dt*Axis(JoyAxis.RightX)*1.3f,dt*Axis(JoyAxis.RightY)*.95f);
            float z=Axis(JoyAxis.TriggerRight)-Axis(JoyAxis.TriggerLeft);
            if(z!=0)ZoomSky(z*dt*6,mapCentre);
            ChartMotion(dt);
        }
        if(wakeTime>=0){WakeStep(dt);return;}
        if(!chartOpen&&leg==Transit.Home)return;
        if(clockStop)return;
        if(acquired>0)acquired=Min(1,acquired+dt*(integrated?1.36f:.68f));
        switch(leg){
            case Transit.Home:break; // planning is timeless until a course is plotted
            case Transit.Window:
                double tick=Math.Min(gateDelay,dt*rates[warp]*ep.E.HomeDaysPerSecond);
                ep.Advance(tick/ep.E.Days);gateDelay-=tick;
                if(gateDelay<=0&&holdCourse){
                    confirm+=dt;
                    if(confirm>=ep.E.ConfirmSeconds){
                        Depart();
                    }
                }
                break;
            case Transit.Outbound:
                Fly(dt);break;
            case Transit.Approach:passage+=dt;break;
            case Transit.Crossing:case Transit.Returning:
                passage+=dt;
                if(passage<ep.E.CrossingSeconds)break;
                if(leg==Transit.Returning){
                    leg=Transit.Home;charted=locked=false;targetGate=page=0;yaw=0;pitch=-.229f;RestoreHomeSky();
                    if(tutorial){delivered=true;NewTrail();}
                    FlashNews("Neptune orbit");
                    if(!tutorial&&visited.Contains(flightGate))Say($"Home    /    {groveRecords.Count} Grove records    /    {knowledge} knowledge    /    Tab for work");
                    if(visited.Contains(flightGate))RememberVisit();
                }else{
                    leg=Transit.Remote;visited.Add(flightGate);heard.Add(flightGate);pitch=-.08f;
                    StartSurvey();
                }
                passage=0;Ping();break;
            case Transit.Remote:
                SurveyStep(dt);break;
        }
    }
    void TickClock(double step){
        string msg=ep.Advance(step);
        if(msg!=null){warp=0;FlashNews(msg);}
    }
    const string logPath="user://first-light-v1.json";
    void RememberVisit(){
        if(testing||checks||proof||navTest||reel)return;
        try{
            string path=ProjectSettings.GlobalizePath(logPath);
            System.IO.File.WriteAllText(path+".tmp",System.Text.Json.JsonSerializer.Serialize(visited.OrderBy(i=>i).ToArray()));
            System.IO.File.Move(path+".tmp",path,true);
        }catch(Exception e){GD.PrintErr(e.Message);FlashNews("Log unavailable    /    Session only");}
    }
    void ReadVisits(){
        var path=ProjectSettings.GlobalizePath(logPath);
        if(testing||checks||proof||navTest||reel||!System.IO.File.Exists(path))return;
        try{
            int[] archive=System.Text.Json.JsonSerializer.Deserialize<int[]>(System.IO.File.ReadAllText(path));
            if(archive!=null)visited.UnionWith(archive.Where(i=>i>=4&&i<100000));
        }catch(Exception){GD.PrintErr("Previous flight log unreadable");}
    }
}
