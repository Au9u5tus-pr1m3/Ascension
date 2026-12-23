public partial class Helios {
    AudioStreamPlayer bed,tool,tone,slide,airlock,servo,transitSound;
    AudioStreamPlayer3D feetMotor,induction,toolHead;
    float lastAperture,mechanical;
    readonly List<AudioStreamPlayer> soles=new();
    float stepDistance,stepLength=.76f,doorOpen;
    bool footfalls;
    int footIndex;
    // Aperiodic filtered air and friction. Use a tail overlaps head crossfade
    // so the rolling layers have no regular dip or high frequency seam.
    enum TextureSound { Air,Hull,Seal,Latch,Cloth,Gate,Drive,Legs,Arc,Press,Transit }
    AudioStreamWav Foley(TextureSound f,float seconds,bool loop=false){
        const int rate=24000;
        int frames=(int)(rate*seconds),overlap=loop?rate/3:0;
        var signal=new float[frames+overlap];
        float low=0,mid=0,high=0,dc=0,mid2=0,murmur=0,press=0;
        float material=Dice(.86f,1.13f),drift=Dice(.6f,1.48f);
        float Burst(float t,float start,float attack,float decay){
            float age=t-start;
            return age>0?Min(age/attack,1)*Exp(-age/decay):0;
        }
        for(int i=0;i<signal.Length;i++){
            float t=i/(float)rate,u=t/seconds;
            float n=Dice(-1,1);
            high+=.38f*(n-high);
            mid+=.113f*material*(high-mid);
            mid2+=.083f*(mid-mid2);
            low+=.023f*(mid2-low);
            dc+=.0071f*(low-dc);
            murmur+=.000037f*(n-murmur);
            float a=low-dc,b=mid2-low,c=high-mid;
            float swell=1+Math.Clamp(murmur*48,-.42f,.42f);
            if(i%466==0&&f is TextureSound.Arc or TextureSound.Legs or TextureSound.Press)press=Dice(.04f,.96f);
            press*=.9991f;
            signal[i]=f switch{
                TextureSound.Air=>(.722f*b+.087f*c+.933f*a)*swell,
                TextureSound.Hull=>(2.652f*a+.24f*b)*(1.4f-.42f*swell),
                TextureSound.Seal=>(.91f*a+.44f*b+.081f*c)*Sin(pi*u)+
                    (2.9f*a+.45f*b)*(Burst(u,.054f,.005f,.046f)+Burst(u,.813f,.01f,.057f))+
                    .427f*c*Burst(u,.63f,.022f,.065f),
                TextureSound.Gate=>(2.3f*a+.499f*b+.061f*c)*Sin(pi*u)*swell+
                    (3.14f*a+.636f*b)*(Burst(u,.044f,.008f,.064f)+Burst(u,.832f,.004f,.063f)),
                TextureSound.Latch=>(1.69f*a+1.39f*b+.54f*c)*Burst(t,0,.002f,.014f)+
                    (2.517f*a+.55f*b)*Burst(t,.027f,.004f,.038f),
                TextureSound.Cloth=>(2.166f*a+.531f*b)*Burst(t,.012f,.011f,.049f)
                    +(.51f*b+.17f*c)*Burst(t,.047f*drift,.022f,.067f),
                TextureSound.Transit=>.134f*Sin(Tau*(42*t+5.4f*t*t*t))*Smooth(u*4)*(1-Smooth((u-.27f)*5))+
                    (.91f*a+.32f*b+.033f*c)*Smooth((u-.12f)*3)*(1-Smooth((u-.74f)*4))*swell+
                    (2.3f*a+.45f*b+.071f*c)*(Burst(u,.36f,.031f,.113f)+Burst(u,.772f,.022f,.059f))+
                    .284f*Sin(Tau*(69*t-4.3f*t*t))*Burst(u,.37f,.019f,.244f),
                TextureSound.Drive=>(1.66f*a+.74f*b+.048f*c)*swell,
                TextureSound.Legs=>(.85f*b+.257f*c+.366f*a)*press,
                TextureSound.Press=>(2.261f*a+.725f*b+.17f*c)*(.216f+press),
                _=>(.18f*c+.53f*b+.063f*n)*(.22f+1.42f*press)
            };
        }
        byte[] pcm=new byte[2*frames];
        for(int i=0;i<frames;i++){
            float v=signal[i];
            if(i<overlap)v=Mathf.Lerp(signal[i+frames],v,Smooth(i/(float)overlap));
            if(!loop)v*=Smooth((frames-i)/345f)*Smooth(i/37f);
            short sample=(short)(Math.Clamp(v,-.981f,.981f)*31000);
            pcm[2*i]=(byte)sample;pcm[2*i+1]=(byte)(sample>>8);
        }
        return new AudioStreamWav{MixRate=rate,Data=pcm,Format=AudioStreamWav.FormatEnum.Format16Bits,
            LoopEnd=frames,LoopMode=loop?AudioStreamWav.LoopModeEnum.Forward:AudioStreamWav.LoopModeEnum.Disabled};
    }
    void Sound(){
        AudioStreamPlayer Sample(TextureSound fx,float length,bool loop=false){
            var channel=new AudioStreamPlayer{VolumeDb=-80,Stream=Foley(fx,length,loop)};
            AddChild(channel);if(loop)channel.Play();return channel;
        }
        AudioStreamPlayer3D Local(TextureSound fx){
            var channel=new AudioStreamPlayer3D{Stream=Foley(fx,4.37f,true),VolumeDb=-80,UnitSize=1.4f,
                MaxDistance=6.1f,AttenuationFilterCutoffHz=3900,MaxDb=-14};
            AddChild(channel);channel.Play();return channel;
        }
        bed=Sample(TextureSound.Hull,12.83f,true);
        tool=Sample(TextureSound.Air,9.9f,true);
        servo=Sample(TextureSound.Drive,8.66f,true);
        slide=Sample(TextureSound.Seal,1.042f);
        tone=Sample(TextureSound.Latch,.247f);
        airlock=Sample(TextureSound.Gate,2.051f);
        feetMotor=Local(TextureSound.Legs);induction=Local(TextureSound.Arc);toolHead=Local(TextureSound.Press);
        for(int j=0;j<6;j++)soles.Add(Sample(TextureSound.Cloth,.39f));
    }
    void Ping(){
        if(tone==null||muted||outside||paused)return;
        tone.PitchScale=Dice(.823f,1.043f);tone.Play();
    }
    void Step(){
        if(!footfalls||outside||muted||paused||soles.Count==0)return;
        var foot=soles[footIndex++%soles.Count];
        foot.PitchScale=Dice(.78f,1.05f)*(feet.Z<16?1.16f:1);
        foot.Play();
    }
    void Mixer(){
        bool silent=muted||paused||outside;
        float db=silent?-84:0;
        recorder.VolumeDb=db-4;
        transitSound.VolumeDb=db-10;
        float cabin=feet.Z is >42 and <51?Smooth((-feet.X-17.87f)*1.29f):0;
        float under=Smooth((feet.Z-15.2f)/3);
        float proximity(string id)=>Smooth(1-feet.DistanceTo(lookup[id].p)/6);
        float doors=Max(Value("dock"),Max(Hatch(Value("launch")),Hatch(Value("scout"))));
        float bay=Smooth(1-feet.DistanceTo(lookup["dock"].p)/13);
        if(bay>.13f&&!silent&&((lastAperture<.04f&&doors>=.04f)||(lastAperture>.96f&&doors<=.96f))){
            airlock.PitchScale=doors>.5f?.94f:1.062f;airlock.Play();
        }
        lastAperture=doors;
        airlock.VolumeDb=db-15-45*(1-bay);
        float work=Max(proximity("scrap")*Value("scrap"),proximity("forge")*Value("forge"));
        mechanical=Mathf.Lerp(mechanical,Max(proximity("reactor"),bay*Max(Value("launch"),Value("scout"))),.093f);
        servo.VolumeDb=db-65+39*mechanical;
        servo.PitchScale=.61f+.17f*output/100f;
        if((outside||driveDesk||PortalView||InFlight)&&!paused&&!muted){
            float f=Max(Stern,Bow);
            servo.PitchScale=(Bow>0?.592f:.433f)+.186f*f;
            servo.VolumeDb=Mathf.LinearToDb((outside?.167f:.096f)*f*f+.00001f);
        }
        bed.VolumeDb=db-32+under*4-cabin*20+3*proximity("reactor");
        tool.VolumeDb=db-35+under*7-cabin*19+2*Value("power")+4*proximity("heat");
        tool.PitchScale=.71f+Smooth((feet.Z-34)/47)*.23f;
        foreach(var foot in soles)foot.VolumeDb=footfalls?db-24-cabin*11:-80;
        tone.VolumeDb=db-27;
        slide.VolumeDb=db-16;
        float openingNow=DoorClearance(feet);
        if(!silent&&(doorOpen<=.07f&&openingNow>.07f||doorOpen>=.93f&&openingNow<.93f)){
            slide.PitchScale=openingNow>doorOpen?1.34f:1.09f;slide.Play();
        }
        doorOpen=openingNow;
        if(listening||resting||SleepScreen){bed.VolumeDb-=9;tool.VolumeDb-=12;}
        var nearest=tenders.MinBy(b=>camera.Position.DistanceSquaredTo(b.world));
        feetMotor.Position=induction.Position=nearest.world+Y*.125f;
        float local=db-23*cabin;
        feetMotor.VolumeDb=local-67+47*nearest.stride;
        feetMotor.PitchScale=.962f/nearest.size;
        induction.VolumeDb=local-76+61*nearest.joint;
        induction.PitchScale=.93f+.155f*nearest.arc;
        string id=Value("scrap")*proximity("scrap")>Value("forge")*proximity("forge")?"scrap":"forge";
        toolHead.Position=benches[id].World(0,2.47f)+Y*1.212f;
        toolHead.VolumeDb=local-72+57*work;
        toolHead.PitchScale=id=="scrap"?.836f:1.184f;
    }
    public override void _Notification(int what){
        if(what==NotificationWMCloseRequest&&IsInsideTree()&&!checks&&!proof)Close();
    }
    async void Close(int result=0){
        if(closing)return;closing=true;
        Input.MouseMode=Input.MouseModeEnum.Visible;
        if(recorder!=null){
            recorder.Stop();recorder.Stream=null;
            foreach(var clip in samples)clip.Dispose();
        }
        foreach(var voice in new[]{bed,tool,tone,slide,airlock,servo,transitSound}.Concat(soles)){
            if(voice==null)continue;
            voice.Stop();var stream=voice.Stream;voice.Stream=null;stream?.Dispose();
        }
        foreach(var voice in new[]{feetMotor,induction,toolHead}){
            if(voice==null)continue;
            voice.Stop();var stream=voice.Stream;voice.Stream=null;stream?.Dispose();
        }
        var tree=GetTree();ulong until=Time.GetTicksMsec()+250;
        do{await ToSignal(tree,SceneTree.SignalName.ProcessFrame);}while(Time.GetTicksMsec()<until);
        tree.Quit(result);
    }
}
