public partial class Helios {
    // The alignment test and manual controls share the same ship and helm view.
    bool driveDesk,manualDrive,helmBow;
    bool Sequence=>thrustView||(driveDesk&&!manualDrive);
    bool FromBow=>manualDrive?helmBow:Braking;
    bool OnBridge=>!outside&&!inPod&&!resting&&!listening&&feet.Z<16&&Abs(feet.X)<8.3f;
    (bool seat,V origin,float heading,float elevation,bool hidden) bookmark;
    readonly List<OmniLight3D> driveWash=new();
    void StartDesk(){
        bookmark=(seated,feet,yaw,pitch,bare);
        ChangeSeat(true);
        driveDesk=true;manualDrive=false;burnTime=LegDuration;pulseRemaining=0;
        yaw=0;pitch=-.146f;
    }
    void StowDesk(bool restore=true){
        driveDesk=manualDrive=false;
        pulseRemaining=0;
        if(restore&&seated)(seated,feet,yaw,pitch,bare)=bookmark;
    }
    bool DriveControl(Key k){
        if(!driveDesk){
            if(k!=Key.P||!OnBridge)return false;
            StartDesk();return true;
        }
        if(k is Key.Escape or Key.P){StowDesk();return true;}
        if(k==Key.E){
            if(seated)ChangeSeat(false);
            else if(Near()?.key=="helm"){ChangeSeat(true);pitch=-.146f;}
            return true;
        }
        if(k is Key.R or Key.V or Key.T or Key.B or Key.C or Key.G){
            StowDesk();return false;
        }
        if(k is Key.Enter or Key.Up){
            bool bow=FromBow;
            pulseRemaining=0;manualDrive=!manualDrive;
            helmBow=bow;burnTime=bow?LegDuration:0;Ping();
            return true;
        }
        if(k is Key.Space or Key.Left or Key.Right||seated&&k is Key.A or Key.D){
            if(k==Key.Space&&manualDrive)TriggerBurn(helmBow);
            else if(!PulseActive){
                if(manualDrive)helmBow=!helmBow;
                else burnTime=Braking?0:LegDuration;
            }
            return true;
        }
        return false;
    }
    void BridgeWashLights(){
        foreach(int s in sides)foreach(var loc in new V[]{new(s*5.86f,.68f,-2.241f),new(s*.979f,1.623f,4.051f)}){
            var lamp=new OmniLight3D{Position=loc,LightColor=new Color("65baff"),LightSize=.44f,LightEnergy=0,
                OmniRange=loc.Z<0?7.43f:2.22f,OmniAttenuation=1.27f,LightSpecular=.14f};
            AddChild(lamp);driveWash.Add(lamp);
        }
    }
    void LightCanopy(){
        float wash=Bow*(1+.029f*Sin(15*timer)+.013f*Sin(41*timer));
        foreach(var lamp in driveWash)
            lamp.LightEnergy=lamp.Position.Z<0?wash*1.75f:wash*.105f;
        glaze.SetShaderParameter("brake",wash);
    }
    void DriveHUD(){
        void Label(string s,int y,int h,Color c){
            float x=800-code.GetStringSize(s,HorizontalAlignment.Left,-1,h).X/2;
            overlay.DrawString(code,new(x,y),s,HorizontalAlignment.Left,-1,h,c);
        }
        float flow=FromBow?Bow:Stern;
        string name=FromBow?"BOW  /  04    BRAKING":"AFT  /  05    MAIN DRIVE";
        string state=flow>.001f?$"{flow*100,3:0}%":manualDrive?"IDLE":"COAST";
        string details=manualDrive?$"FUEL  {fuel:0.0}%     {coolant:0} °C":"ENGINE TEST";
        string action=manualDrive?(PulseActive?"Cut":fuel<1?"Refuel":coolant>69?"Cool down":"Fire"):"Next bank";
        string mode=manualDrive?"Test":"Manual";
        string bank=manualDrive&&!PulseActive?"   A D  Bank":"";
        string controls=pad?$"X  {action}{bank}     D-pad up  {mode}     B  Return":$"Space  {action}{bank}     Enter  {mode}     P  Return";
        if(!seated)controls=(pad?"Left stick  Walk    ":"WASD  Walk    ")+controls;
        if(seated||Near()?.key=="helm")controls+=(pad?"    A  ":"    E  ")+(seated?"Stand":"Sit");
        overlay.DrawRect(new Rect2(350,773,900,91),new Color("060a10ea"));
        Label($"{name}    {state}      {details}",809,20,Paper);
        Label(controls,843,17,Gold);
        overlay.DrawRect(new Rect2(350,861,900*flow,3),SteelBlue);
    }
}
