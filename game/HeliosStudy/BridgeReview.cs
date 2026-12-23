public partial class Helios {
    // Repeatable 24 fps capture from the helm and the service passages.
    bool bridgeReel;
    void BridgeReview(){
        const int rate=24;
        const float dt=1f/rate;
        int f=filmFrame++;
        float time=f*dt;
        if(f>=rate*42){GD.Print("Bridge inspection  /  42 s");Close();return;}
        timer=time;
        release=1;inPod=false;bare=false;
        overlay.Visible=time>=1&&time<13||time>=36.65f;
        showHand=false;
        if(f==0){ChangeSeat(true);pitch=-.146f;occupancy=1;}
        if(f==24)ThrusterKey(Key.P);
        if(f==342)ThrusterKey(Key.E);
        if(f==444){ThrusterKey(Key.P);Operate(lookup["optic"]);}
        if(f==669)Operate(lookup["forge"]);
        if(f==864){ChangeSeat(true);StartDesk();ThrusterKey(Key.Enter);ThrusterKey(Key.Right);}
        if(f==893)ThrusterKey(Key.Space);
        void ShotAt(V eye,V point,float lens){
            camera.Position=eye;camera.Fov=lens;camera.LookAt(point);
        }
        foreach(var site in points)site.travel=Mathf.MoveToward(site.travel,site.on?1:0,dt*.79f);
        TickSystems(dt);
        if(time<14.25f||time>=36){
            yaw=.289f*(Smooth((time-2.12f)/1.75f)-Smooth((time-4.22f)/1.74f));
            View();
        }else if(time<18.5f){
            float u=Smooth((time-14.25f)/4.25f);
            feet=new V(-4.74f+.48f*u,0,-1.47f);
            ShotAt(feet+Y*1.607f,new V(-14.31f,-.2f,-5.69f-6.57f*u),64);
        }else if(time<24.5f){
            float u=Smooth((time-18.5f)/6);
            float z=28.132f+7.895f*u;
            V a=new(-.16f,-.49f,30),b=new(.49f,Low,34);
            feet=z<30?new V(-.52f,-.23f,27).Lerp(a,(z-27)/3):z<34?a.Lerp(b,(z-30)/4):b.Lerp(new(0,Low,38),(z-34)/4);
            ShotAt(feet+Y*1.58f,new V(.25f,feet.Y+1.52f+.306f*Sin(pi*u),z+2.046f),72);
        }else if(time<28){
            float u=Smooth((time-24.5f)/3.5f);
            feet=new V(-.61f+.944f*u,Low,37.486f+1.45f*u);
            ShotAt(feet+Y*1.577f,new V(0,1.25f+.399f*u,40),55-13*u);
        }else if(time<32){
            float u=Smooth((time-28)/4);
            var bay=benches["forge"];
            feet=bay.World(.294f+.155f*u,1.29f+.511f*u);
            ShotAt(feet+Y*(1.593f-.135f*u),bay.World(.136f,2.889f)+Y*(1.486f-.203f*u),62-12*u);
        }else{
            var worker=tenders.First(t=>Abs(t.size-.699f)<.001f&&!t.manual&&!t.inside);
            worker.Move(timer,dispatch,false);
            feet=worker.world;
            ShotAt(feet+new V(-.688f,.305f,.89f),feet+Y*.116f,36);
        }
        Refresh();Mixer();overlay.QueueRedraw();
    }
}
