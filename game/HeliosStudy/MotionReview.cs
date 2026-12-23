public partial class Helios {
    // Optional deterministic Godot movie capture. Use --fixed-fps 24 with
    // --write-movie and pass --reel after the engine's argument separator.
    bool reel;
    int filmFrame;
    Shot[] cameraList;
    // The gallery and the film use the same in-world positions and live controls.
    void MechanicalReview(int frameIndex,float dt){
        float time=frameIndex*dt;
        if(time<12){
            thrustView=outside=true;
            burnTime=time;
            TrackThrusters();
            // Set the exact trace time after the simulation update.
            TickSystems(dt);burnTime=time;Refresh();Mixer();
            return;
        }
        camera.Near=.036f;
        thrustView=outside=false;
        cameraList??=new[]{"91-","95-","99-","97-","92-","98-","10-","65-","17-","90-","26-"}
            .Select(prefix=>Views().First(s=>s.name.StartsWith(prefix))).ToArray();
        int cut=(frameIndex-288)/72;
        float u=Smooth((frameIndex%72)/72f);
        var shot=cameraList[cut];
        V look=shot.target;
        V drift=cut switch{
            0=>Z*.289f,1=>Z*.541f,2=>Z*.612f,3=>Z*.567f,4=>Z*.335f,
            5=>Z*.421f,6=>Z*.817f,7=>X*.437f,8=>-X*.378f,9=>Z*.442f,_=>-Z*.914f};
        V eye=shot.eye+drift*(u-.433f);
        if(cut==10)look=benches["scrap"].World(0,2.733f)+Y*1.382f;
        feet=eye-Y*1.57f;
        if(frameIndex%72==9){
            string action=cut switch{0=>"archive",2=>"optic",3=>"coil",4=>"power",5=>"heat",7=>"reactor",8=>"port",10=>"scrap",_=>null};
            if(action!=null)Operate(lookup[action]);
        }
        camera.Position=eye;camera.LookAt(look);camera.Fov=shot.lens-4*u;
        foreach(var site in points)site.travel=Mathf.MoveToward(site.travel,site.on?1:0,dt*.79f);
        TickSystems(dt);Refresh();Mixer();
    }
    void MotionReview(){
        const int rate=24;
        const float dt=1f/rate;
        int frameIndex=filmFrame++;
        float time=frameIndex*dt;
        timer=time;
        overlay.Visible=false;
        showHand=false;inPod=false;release=1;replyTime=0;
        if(frameIndex<45*rate){
            MechanicalReview(frameIndex,dt);
            return;
        }
        frameIndex-=45*rate;time=frameIndex*dt;timer=time;
        void Look(V eye,V to,float fov){
            camera.Position=eye;camera.Fov=fov;camera.LookAt(to);
        }
        void Station(string id,float d,float lift,V look,float fov){
            var bay=benches[id];
            feet=lookup[id].p;
            Look(bay.World(look.X,d)+Y*lift,bay.World(0,look.Z)+Y*look.Y,fov);
        }
        if(time<3.25f){
            var track=tenders.First(t=>Abs(t.path[0].X+16.679f)<.05f);
            var p=track.Sample(track.speed*time);
            feet=p;
            Look(p+new V(-.318f,.312f,.781f),p+Y*.109f,33);
        }else if(time<5.41666f){
            feet=new(-17,Low,53);
            Look(feet+new V(-.139f+.057f*(time-3.25f),.42f,.35f),feet+new V(1.822f,.231f,0),39);
        }else if(time<10){
            float focus=Smooth((time-5.63f)*.343f);
            Station("forge",1.24f+.625f*focus,1.666f-.117f*focus,new(.271f+.074f*focus,1.469f-.208f*focus,2.873f),61-19*focus);
            if(frameIndex==135){Operate(lookup["forge"]);Ping();}

            if(frameIndex==187)ServiceRail();
            if(frameIndex==219)ServiceRail();
        }else if(time<15.25f){
            var b=benches["crawler"];feet=lookup["crawler"].p;
            if(frameIndex==243){Operate(lookup["crawler"]);Ping();}

            float zoom=Smooth((time-10.3f)*.498f);
            Look(b.World(.233f+.507f*zoom,1.29f+.927f*zoom)+Y*(1.61f-.207f*zoom),
                 b.World(.476f*zoom,2.718f+.215f*zoom)+Y*(1.359f-.175f*zoom),62-27*zoom);
        }else if(time<18.25f){
            showHand=true;
            Station("lumen",1.138f+.186f*(time-15.25f),1.51f,new(.302f-.15f*(time-15.25f),1.541f,2.709f),62);
            if(frameIndex==371){Operate(lookup["lumen"]);Ping();}

        }else if(time<23.5f){
            float u=Smooth((time-18.25f)/5.25f);
            V eye=InLibrary(-1+.366f*u,1.574f-.278f*u,5.151f-3.716f*u);
            feet=eye-Y*1.58f;
            Look(eye,InLibrary(-.553f+1.701f*u,1.154f-.239f*u,-1.133f+1.211f*u),69f-8*u);
            if(frameIndex==18*rate+6&&repairs!=1)GD.PrintErr("Unfinished shop cycle");
        }else if(time<27.5f){
            showHand=true;feet=Chair;
            if(frameIndex==573)ChangeSeat(true);
            if(frameIndex==604)AtHelm(Key.Right);
            if(frameIndex==619)AtHelm(Key.W);
            if(frameIndex==625)AtHelm(Key.Space);

            Look(Chair+new V(0,1.212f,-.103f),new(0,.567f,1),68);
        }else{
            GD.Print("Motion review ended after "+filmFrame+" frames, seal repairs "+repairs);
            Close();return;
        }
        foreach(var site in points)site.travel=Mathf.MoveToward(site.travel,site.on?1:0,dt*.79f);
        TickSystems(dt);Refresh();Mixer();
    }
}
