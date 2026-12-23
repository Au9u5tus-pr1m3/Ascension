public partial class Helios {
    // In-engine first-person review. The three cuts use the normal eye
    // position, interaction functions and animated props at 30 frames/s.
    void HandPortrait(string name){
        CancelGesture();
        if(name is not ("130-gilt" or "131-touch" or "132-reach" or "133-helm"))return;
        string id=name switch{"130-gilt"=>"shrine","133-helm"=>"helm",_=>"archive"};
        var station=lookup[id];
        feet=station.p;yaw=station.angle;pitch=Dip(station);
        seated=id=="helm";
        if(seated)pitch=-.229f;
        Imprint(id,name!="132-reach");
        gestureAge=GestureLength*(name=="131-touch"?.51f:.435f);
        View();
        seated=false;
    }
    bool handReel;
    void HandReview(){
        const int rate=30;
        const float dt=1f/rate;
        int f=filmFrame++;
        if(f>=rate*12){Close();return;}
        timer=f*dt;
        release=1;inPod=false;
        if(f==0){
            feet=new V(-20.31f,Low,40);yaw=-pi/2;pitch=-.084f;
            bare=true;
        }
        if(f<120){
            var shrine=lookup["shrine"];
            float u=Smooth((f-57f)/33);
            yaw=-pi/2-u*pi/2;
            pitch=Mathf.Lerp(-.084f,Dip(shrine),u);
            V start=feet;
            feet=MoveFeet(feet,X*Math.Clamp(shrine.p.X-feet.X,0,2.75f*dt));
            stride+=Dist(feet,start)*4.17f;
            walk=1-u;
            if(f==87)Use();
        }
        if(f==120){
            var reader=lookup["archive"];
            feet=reader.p;yaw=reader.angle;pitch=Dip(reader);walk=0;
        }
        if(f==146)Use();
        if(f==199)ServiceRail();
        if(f==255){ChangeSeat(true);occupancy=1;}
        if(f==289)AtHelm(Key.Space);
        foreach(var site in points)site.travel=Mathf.MoveToward(site.travel,site.on?1:0,dt*.79f);
        TickSystems(dt);View();Refresh();Mixer();overlay.QueueRedraw();
    }
}
