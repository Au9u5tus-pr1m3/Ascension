public partial class Helios {
    // All movement in the recording uses the game's step, turn and contact
    // solvers. Only the two tracking shots override the normal player lens.
    bool asterReel;
    const int Frames=30;
    void AsterReview(){
        int frame=filmFrame++;
        if(frame>=35*Frames){GD.Print("Noah  /  35 s");Close();return;}
        AsterFrame(frame);
        Refresh();Mixer();overlay.QueueRedraw();
    }
    void MarkStart(V at,float angle,float look,float distance,int side=1){
        feet=at;yaw=angle;pitch=look;zoom=distance;swap=side;
        FloorAt(ref feet);following=true;ResetMotion();guided=false;request=V.Zero;
    }
    void AsterFrame(int frame){
        const float dt=1f/Frames;
        float sec=frame*dt;
        release=1;inPod=false;bare=true;overlay.Visible=false;
        timer=sec+1.71f;
        if(frame==0)MarkStart(new(0,0,18.72f),pi,0,2.84f);
        if(frame==Frames*4)MarkStart(new(0,0,13.16f),0,-.105f,3.05f);
        if(frame==Frames*10)MarkStart(new(-Gallery-.264f,Low,55.28f),pi,-.086f,2.54f);
        if(frame==Frames*15)MarkStart(new(0,0,16.58f),pi,-.122f,2.738f,-1);
        if(frame==Frames*20){
            var bay=benches["archive"];
            MarkStart(bay.World(0,.218f),BearingOf(bay.Forward),-.105f,2.37f);
        }
        if(frame==Frames*25)MarkStart(new(-.21f,0,18.13f),pi,-.063f,2.44f,1);
        if(frame==Frames*30)MarkStart(new(-2.067f,0,12.46f),0,-.11f,3.10f);
        V move=V.Zero;
        float pace=1.334f;
        if(sec>=4&&sec<9.39f)move=-Z;
        if(sec>=10&&sec<14.67f){
            pace=1.19f;
            move=(Z+X*(sec<11.5f?-.304f:sec<13.46f?-.087f:.26f)).Normalized();
            yaw=pi+.061f*Sin((sec-10)*1.35f);
        }
        if(sec>=15&&sec<19.855f){
            float z=feet.Z;
            float slope=z<23.67f?0:z<26.74f?-.17f:z<29.81f?.112f:.16f;
            move=(Z+X*slope).Normalized();
            yaw=Mathf.Lerp(yaw,pi+Atan(slope),Ease(dt,5));
            pace=sec<15.71f?1.33f:sec<19.17f?3.34f:1.28f;
        }
        if(sec>=20&&sec<20.96f)move=benches["archive"].Forward;
        if(frame==21*Frames+13)Operate(lookup["archive"]);
        if(sec>=22.68f&&sec<24.23f)yaw+=dt*.598f;
        if(sec>=25&&sec<30){
            float t=sec-25;
            float turn=Smooth((t-.128f)/1.14f)-Smooth((t-2.26f)/1.41f);
            yaw=pi+.31f*turn;
            pace=t<3?.887f:1.334f;
            if(t<4.79f)move=(Z*(1-turn)+X*(turn-.312f*Smooth((t-3.2f)/.97f))).Normalized();
        }
        if(sec>=30&&sec<34.45f){
            move=-Z;pace=1.194f;
        }
        foreach(var t in points)t.travel=Mathf.MoveToward(t.travel,t.on?1:0,dt*.79f);
        TickSystems(dt);
        DriveBody(move,pace,dt);
        Embody(dt);View(dt);
        void Track(V offset,V target,float lens){
            camera.Position=feet+offset;camera.LookAt(feet+target);camera.Fov=lens;
            android.Visible=true;
            foreach(var mesh in skinParts)mesh.Transparency=0;
        }
        if(sec<4){
            float u=Smooth(sec/4);
            float orbit=1.531f-1.59f*u;
            Track(new(-.552f*Sin(orbit),1.775f+.03f*u,.015f+.528f*Cos(orbit)),new(0,1.756f,.018f),33.7f-1.8f*u);
        }else if(sec>=30){
            float a=Smooth((sec-30)/5)*1.33f;
            Track(new(2.83f*Sin(a),1.186f+.301f*Sin(a),-2.83f*Cos(a)),new(0,1.023f,0),45);
        }
    }
    bool SleeveShot(string name){
        if(name is "123-profile" or "124-shrine" or "125-palm" or "126-temple"){
            gesture=null;
            bool shrine=name=="124-shrine",palm=name=="125-palm";
            if(shrine)MarkStart(lookup["shrine"].p,0,0,1.6f);
            else MarkStart(new(0,0,18.72f),palm?-pi/2:pi,0,2.84f);
            for(int i=0;i<(shrine?1500:105);i++){
                if(shrine)yaw=i<1450?1.81f*Sin(i*.025f):0;
                DriveBody(palm?X:V.Zero,1.34f,1f/60);Embody(1f/60);
            }
            V offset=name switch{
                "123-profile"=>new(-.563f,1.783f,.05f),
                "124-shrine"=>new(1.48f,1.63f,-.63f),
                "125-palm"=>new(-.52f,1.56f,1.10f),
                _=>new(-.423f,1.756f,.38f)};
            camera.Position=feet+offset;
            camera.LookAt(feet+(shrine?new V(0,1.064f,0):palm?new V(.28f,1.452f,0):new V(0,1.767f,.015f)));
            camera.Fov=shrine?61:palm?49:32;
            foreach(var mesh in skinParts)mesh.Transparency=0;
            return true;
        }
        int f=name switch{
            "109-amber"=>54,"110-spine"=>-2,"111-deck"=>929,"112-archive"=>529,
            "113-stairs"=>264,"114-wall"=>365,"115-contact"=>661,"116-bridge"=>171,"117-pod"=>-3,"118-turn"=>726,"119-iris"=>86,"120-berth"=>-4,"121-brace"=>811,"122-pass"=>862,
            _=>-1};
        if(f==-1)return false;
        gesture=null;
        lookup["archive"].travel=0;lookup["archive"].on=false;
        if(f<0){
            if(f==-4)MarkStart(lookup["dock"].p,-pi/2,-.05f,2.914f);
            else if(f==-2)MarkStart(new(0,0,19.64f),pi,-.056f,1.024f);
            else MarkStart(new(-20.31f,Low,40),-pi/2,-.231f,2.914f);
            for(int i=0;i<35;i++){Embody(.033f);View(.033f);}
            if(f==-2){
                camera.Position=feet+new V(.28f,1.841f,-.561f);
                camera.LookAt(feet+new V(0,1.57f,0));camera.Fov=48;
            }
        }else{
            int first=f<120?0:f<300?120:f/150*150;
            for(int i=first;i<=f;i++)AsterFrame(i);
        }
        return true;
    }
}
