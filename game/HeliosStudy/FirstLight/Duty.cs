public partial class Helios {
    // Orders from the bridge, space and a walk-up station all use Operate.
    readonly string[] workKeys={"scrap","forge","charge","crawler","heat","optic","research"};
    bool duties,atThreshold;
    int workRow,archiveRow;
    bool labReview,isolate;
    Specimen Locker=>sealedCargo.FirstOrDefault();
    readonly List<string> groveRecords=new();
    int knowledge,stores;
    double calibratedAt=double.PositiveInfinity;
    bool integrated;
    bool LabAvailable=>!tutorial&&(knowledge>0||groveRecords.Count>0||Locker!=null||integrated||double.IsFinite(calibratedAt));
    int WorkCount=>workKeys.Length+3;
    void WorkLab(Key k,bool confirm){
        if(Locker==null||k==Key.Escape){labReview=false;return;}
        if(k is Key.Left or Key.A or Key.Right or Key.D)isolate=!isolate;
        if(!confirm)return;
        if(!Locker.Tested){Locker.Tested=true;Ping();return;}
        if(!isolate&&Locker.Unstable){
            Say("Lockout. Isolate this sample.");return;
        }
        if(!isolate){groveRecords.Add(Locker.Record);Say("Cleared for the Grove.");}
        else Say("Sample isolated.");
        sealedCargo.RemoveAt(0);labReview=isolate=false;Ping();
    }
    bool WorkEvent(InputEvent ev,Key keyCode,bool pressed){
        if(SleepScreen||chartOpen||atlas||paused||inPod||resting||listening||driveDesk||scope||thrustView)return false;
        if(!InFlight&&(leg!=Transit.Home||tutorial))return false;
        if(pressed&&(keyCode==Key.Tab||keyCode==Key.Home&&InFlight)){
            pad=ev is InputEventJoypadButton;
            duties=!duties;labReview=false;CancelGesture();replyTime=0;Ping();return true;
        }
        if(!duties)return false;
        if(!pressed)return true;
        if(keyCode==Key.F11)return false;
        if(ev is InputEventKey or InputEventJoypadButton)pad=ev is InputEventJoypadButton;
        if(InFlight&&keyCode==Key.P){clockStop=!clockStop;return true;}
        if(InFlight&&keyCode==Key.F){warp=(warp+1)%3;clockStop=false;return true;}
        if(keyCode==Key.K){duties=labReview=false;OpenChart();return true;}
        bool confirm=keyCode is Key.Space or Key.Enter or Key.E||ev is InputEventMouseButton {ButtonIndex:MouseButton.Left};
        if(labReview){WorkLab(keyCode,confirm);return true;}
        if(keyCode==Key.Escape){duties=false;return true;}
        if(ev is InputEventMouseButton mb&&mb.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
            keyCode=mb.ButtonIndex==MouseButton.WheelUp?Key.Up:Key.Down;
        int dir=keyCode switch{Key.Up or Key.W=>-1,Key.Down or Key.S=>1,_=>0};
        if(dir!=0){workRow=(workRow+WorkCount+dir)%WorkCount;replyTime=0;}
        if(confirm){
            if(workRow<workKeys.Length)Operate(lookup[workKeys[workRow]]);
            else if(workRow==workKeys.Length){
                if(integrated||double.IsFinite(calibratedAt))return true;
                if(knowledge<1){Say("Complete an orbital scan to earn knowledge.");return true;}
                knowledge--;calibratedAt=ep.Year+surveyRules.IntegrationDays/ep.E.Days;
                Say("Deep integration started. It advances on the flight clock.");
            }else if(workRow==workKeys.Length+1){
                if(Locker==null)Say("No quarantined samples.");
                else{labReview=true;isolate=false;replyTime=0;}
            }else if(groveRecords.Count>0){
                archiveRow=(archiveRow+1)%groveRecords.Count;Say(groveRecords[archiveRow]);
            }
            else Say("Cleared samples are archived on return.");
        }
        return true;
    }
    void UpdateIntegration(){
        if(ep.Year<calibratedAt)return;
        integrated=true;calibratedAt=double.PositiveInfinity;
        if(asleep)WakeFromFlight("Research complete    /    Deep integration");
        else{warp=0;FlashNews("Research complete    /    Faster signal gathering");if(!InFlight&&leg==Transit.Home)Say(news);}
    }
    void DutyPanel(){
        Bar(44,40,498,805,panelBG);Bar(44,40,498,3,Gold);
        TxtNav("ATLAS    /    OPERATIONS",70,80,17,Gold);
        TxtNav($"Knowledge {knowledge}    Materials {stores}    Grove {groveRecords.Count}",70,110,16,Paper);
        for(int i=0;i<WorkCount;i++){
            bool pick=i==workRow;float y=126+i*62;
            if(pick){Bar(56,y,473,59,new("32271e"));Bar(56,y,3,59,Gold);}
            string name,info;float completion;
            if(i<workKeys.Length){
                var id=workKeys[i];var item=lookup[id];name=item.name;
                var job=Readout(id);info=job.line;completion=job.progress;
                TxtNav(item.on?"ON":"OFF",477,y+23,14,item.on?Gold:dimInk);
            }else if(i==workKeys.Length){
                name="Science    /    Deep integration";
                double left=(calibratedAt-ep.Year)*ep.E.Days;
                info=integrated?"Complete    /    Faster Listen":double.IsFinite(left)?$"{left:N1} days left":$"1 knowledge    /    {surveyRules.IntegrationDays} flight days";
                completion=integrated?1:double.IsFinite(left)?Sat(1-(float)(left/surveyRules.IntegrationDays)):0;
            }else if(i==workKeys.Length+1){
                name="Quarantine    /    "+sealedCargo.Count+" pending";
                info=Locker?.Record??"No untested returns";completion=0;
            }else{
                name="Grove    /    Cleared records";
                info=groveRecords.Count==0?"No records yet":groveRecords[archiveRow];completion=0;
            }
            TxtNav(name,72,y+24,19,pick?Gold:Paper,false,394);
            TxtNav(info,72,y+46,15,SteelBlue,true,434);
            Bar(72,y+56,431*Sat(completion),2,SteelBlue);
        }
        string action=workRow<workKeys.Length?ActionFor(lookup[workKeys[workRow]]):workRow==workKeys.Length?"Research":workRow==workKeys.Length+1?"Review quarantined samples":"Next record";
        TxtNav(replyTime>0?answer:action,70,778,18,Gold,false,446);
        TxtNav(pad?"D-pad   Choose     A   Use     B   Close":"W S   Choose     Space   Use     Tab   Close",70,819,15,Paper);
        if(!labReview||Locker==null)return;
        Bar(570,242,550,314,panelBG);Bar(570,242,550,3,SteelBlue);
        TxtNav("CRADLE    /    QUARANTINE",600,284,17,SteelBlue);
        TxtNav(Locker.Record,600,327,24,Paper,false,492);
        TxtNav(Locker.Pattern,600,371,21,Gold);
        TxtNav("Isolate if any peak reaches 6.",600,410,18,Paper,false);
        string control=pad?"A":"Space";
        if(Locker.Tested){
            TxtNav("Clear for Grove",600,462,18,!isolate?Gold:Faint);
            TxtNav("Isolate",892,462,18,isolate?Gold:Faint);
            TxtNav((pad?"D-pad":"A D")+"   Choose     "+control+"   Confirm",600,522,17,SteelBlue);
        }else TxtNav(control+"    Test sample",600,522,17,Gold);
    }
    void WatchFlight(){
        float x=duties?570:768;
        Bar(x,40,500,104,new("060d18e6"));
        TxtNav($"GATE {flightGate:00}    /    "+(atThreshold?"HOLDING":clockStop?"PAUSED":rates[warp]+"×")+ $"    /    {CruiseFraction:0.00}% c",x+19,70,16,Gold);
        TxtNav($"{Remaining*ep.E.Days:N1} d left   /   Window {ep.End(flightGate)-ep.Year:0.00} y   /   Fuel {fuel:0}%",x+19,99,16,Paper);
        TxtNav($"{ep.E.Epoch+ep.Year:N4} CE    /    "+SolText(),x+19,127,14,SteelBlue);
        if(newsAge>0||atThreshold){
            Bar(x,151,500,38,panelBG);
            TxtNav(atThreshold?(pad?"Y":"K")+"    At the gate    /    Take the helm":news,x+19,176,16,Gold,true,458);
        }
    }
}
