public partial class Helios {
    bool mapEnabled=true;
    bool MiniVisible=>mapEnabled&&!outside&&!bare&&!inPod&&!listening&&!seated&&!atlas&&!paused&&(feet.Z>16||tutorial&&leg==Transit.Home&&!AtGoal||route!=null);
    void Minimap(){
        if(!MiniVisible)return;
        const float cx=1464,top=74,dx=3.13f,dz=1.88f;
        P F(V v)=>new(cx+v.X*dx,top+v.Z*dz);
        Color dim=new("728291"),room=new("435561"),well=new("0a121ae8"),walkway=new("9aaab4");
        void Stroke(P a,P b,float width,Color color)=>overlay.DrawLine(a,b,color,width,true);
        void Name(string s,float x,float y,Color ink,int size=13)=>overlay.DrawString(code,new(x,y),s,HorizontalAlignment.Left,-1,size,ink);
        void Area(float x,float z,float w,float d,Color ink)=>overlay.DrawRect(new Rect2(F(new(x-w*.5f,0,z-d*.5f)),new(w*dx,d*dz)),ink);
        overlay.DrawRect(new Rect2(cx-103,22,206,291),well);
        Stroke(new(cx-103,22),new(cx+103,22),1,new("56636f"));
        Stroke(new(cx-103,22),new(cx-59,22),2,Gold);
        Name("PORT",cx-91,44,dim); Name("BOW",cx-11,44,Paper); Name("STBD",cx+60,44,dim);
        foreach(int s in sides)overlay.DrawColoredPolygon(new P[]{
           F(new(8*s,0,0)),F(new(17.7f*s,0,0)),F(new(25.75f*s,0,35)),
           F(new(25.75f*s,0,105)),F(new(23*s,0,111)),F(new(8*s,0,111))},new Color("202e39"));
        Area(0,6.75f,15.7f,18.5f,room);
        Area(-22,46,7.41f,5.96f,room);
        Area(22,58,7.61f,15.47f,room);
        overlay.DrawCircle(F(Mind),10,room);overlay.DrawCircle(F(Reactor),10,room);
        foreach(var e in paths){
            var a=F(e.A);var b=F(e.B);
            bool upper=e.A.Y>2.45f&&e.B.Y>2.45f;
            if(upper)Stroke(a,b,6,well);
            Stroke(a,b,2.1f,Abs(e.A.X)>23?SteelBlue:upper?new Color("d6d8de"):walkway);
        }
        foreach(var bay in benches.Values)Stroke(F(bay.Centre),F(bay.World(0,2.42f)),3.8f,dim);
        Stroke(F(new(17,0,58)),F(new(25,0,58)),2,SteelBlue);
        Stroke(F(new(-17,0,46.5f)),F(new(-23.75f,0,46.5f)),2,SteelBlue);
        Name("DOCK",cx+51,top+60*dz+17,SteelBlue,12);
        Name("CABIN",cx-90,top+43*dz-9,SteelBlue,12);
        if(tutorial&&leg==Transit.Home&&route==null){
            P a=F(feet);
            foreach(V step in trail){P b=F(step);Stroke(a,b,2.66f,Gold);a=b;}
            overlay.DrawCircle(F(lookup[GuideGoal].p),5,Gold);
        }
        if(route!=null){
            P a=F(feet);
            foreach(V step in route){P b=F(step);Stroke(a,b,2.66f,Gold);a=b;}
            overlay.DrawCircle(F(points[selected].p),5,Gold);
        }
        P pos=F(feet),f=new(-Sin(yaw),-Cos(yaw)),side=new(-f.Y,f.X);
        overlay.DrawCircle(pos,10,new Color("0a1017e6"));
        overlay.DrawArc(pos,10,0,Tau,30,SteelBlue,1.4f,true);
        overlay.DrawColoredPolygon(new P[]{pos+f*8,pos-f*5+side*5,pos-f*3,pos-f*5-side*5},new Color("b9eaff"));
        string zone=OnBridge?"BRIDGE":feet.Y>2.5f?"UPPER WALK":feet.X>16&&Abs(feet.Z-58)<5?"FLIGHT BAY":feet.X< -18&&Abs(feet.Z-46)<5?"QUARTERS":
            feet.Z>96?"REACTOR":Abs(feet.X)<4?"SPINE":feet.X<0?"PORT":"STARBOARD";
        Name(zone,cx-91,302,Paper);
        Name(pad?"Y  MAP":"G  MAP",cx+48,302,Gold);
    }
}
