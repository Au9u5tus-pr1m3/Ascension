public partial class Helios {
    static float Dist(V a,V b)=>Flat(a-b).Length();
    static V Project(V p,Lane e){
        V line=Flat(e.B-e.A);
        return e.A.Lerp(e.B,Sat(line.Dot(p-e.A)/line.LengthSquared()));
    }
    // Each floor strip has its own rise. Noah slides along the tangent at
    // the edges instead of colliding with seams between adjacent strips.
    bool FloorAt(ref V p){
        float x=p.X,z=p.Z;
        if(z<=16&&z>=-2.47f&&Abs(x)<Min(7.48f,5.796f+(z+2.51f)*.407f)){
            if(z>15.03f&&Abs(x)> .89f)return false;
            if(Dist(p,Chair)<1.63f||Dist(new(Abs(x),0,z),new(4.77f,0,10.02f))<2.06f)return false;
            p.Y=Platform(x,z);return true;
        }
        if(WorkFloor(ref p))return true;
        if(x< -17.585f&&x> -24.626f&&z>=43.374f&&z<=47.891f){
            float u=45.5f-z,v=x+22;
            // Clear path through the physical two-metre door. The pad is centred on Noah's approach.
            if(v>2.864f&&Abs(u+1)>.81f)return false;
            if(u< -2.102f&&(v< -1.79f||v>2.155f))return false;
            if(u>.693f&&v>-.762f)return false;
            if(u<.102f&&u> -2.051f&&v<-.548f)return false;
            if(u< -1.882f&&v<-.55f)return false;
            p.Y=Low;return true;
        }
        if(x>=17&&x<25.15f&&z>=54.32f&&z<=63.72f){
            if(x>19.083f&&Abs(z-58)>1.18f)return false;
            p.Y=High;return true;
        }
        float best=99,level=p.Y;
        if(!nearbyDeck.TryGetValue((Bucket(x),Bucket(z)),out var candidates))return false;
        foreach(var e in candidates){
            V q=Project(p,e);float d=Dist(p,q);
            if(Abs(q.Y-p.Y)<.62f&&d<=e.Half&&d<best){best=d;level=q.Y;}
        }
        if(best>5)return false;
        p.Y=level;return true;
    }
    V MoveFeet(V start,V delta){
        delta=Flat(delta);
        int n=Math.Max(1,(int)Ceiling(delta.Length()/.065f));delta/=n;
        for(int i=0;i<n;i++){
            var to=start+delta;
            if(FloorAt(ref to)){start=to;continue;}
            V tangent=V.Zero;float dmin=1.41f;
            foreach(var ln in paths){
                float d=Dist(start,Project(start,ln));
                if(d<dmin&&Abs(start.Y-Project(start,ln).Y)<.69f){dmin=d;tangent=Dir(ln.A,ln.B);}
            }
            var slide=tangent*delta.Dot(tangent);
            to=start+slide;
            if(slide.LengthSquared()>.000001f&&FloorAt(ref to)){start=to;continue;}
            to=start+X*delta.X;if(FloorAt(ref to))start=to;
            to=start+Z*delta.Z;if(FloorAt(ref to))start=to;
        }
        return start;
    }
    List<V> Approach(V p){
        var path=new List<V>();
        if(p.Z<=16){
            int s=p.X<0?-1:1;
            if(Abs(p.X)>2.4f){
                foreach(var (z,x,r) in new[]{(10.02f,4.77f,2.06f)}){
                    if(Abs(z-p.Z)>r+.07f||Abs(p.X)<x-r)continue;
                    // Arc around either island to the unobstructed centre.
                    var c=new V(x*s,0,z);float a=Atan2(p.Z-z,Abs(p.X)-x);float sign=a<0?-1:1;
                    float radius=r+.094f;
                    for(int k=0;k<=16;k++){
                        float b=Mathf.Lerp(a,pi*sign,k/16f);
                        path.Add(c+radius*new V(s*Cos(b),0,Sin(b)));
                    }
                }
            }
            if(p.Z<7.13f){
                float a=Atan2(Abs(p.X),p.Z-Chair.Z);
                for(int i=0;i<=15;i++){
                    float theta=a*(1-i/15f);
                    path.Add(Chair+new V(s*Sin(theta),0,Cos(theta))*1.755f);
                }
            }else path.Add(new(0,0,path.Count==0?p.Z:path[^1].Z));
            path.Add(new(0,0,16));return path;
        }
        if(InsideBay(p,out var bay)){
            path.Add(bay.Centre);
            return path;
        }
        if(p.X< -17.585f&&p.Z>=43.374f&&p.Z<=47.891f){
            float u=45.5f-p.Z,v=p.X+22;
            if(u>.693f)path.Add(InLibrary(.443f,0,v));
            if(v<1.1f)path.Add(InLibrary(Min(.443f,u),0,1.14f));
            path.Add(InLibrary(-1,0,Math.Clamp(v,1.14f,2.64f)));
            path.Add(InLibrary(-1,0,5));return path;
        }
        if(p.X>17&&p.Z>=54&&p.Z<=64){
            path.Add(new(17,High,p.Z));p=path[^1];
        }
        V start=p;
        Lane lane=paths.MinBy(e=>start.DistanceSquaredTo(Project(start,e)));
        var proj=Project(start,lane);
        path.Add(proj);
        path.Add(Dist(lane.A,proj)<Dist(lane.B,proj)?lane.A:lane.B);
        return path;
    }
    Queue<V> Route(V from,V target){
        // Between cradles the catwalk is continuous, with no return trip to the corridor.
        if(from.X>=17&&target.X>=17&&Abs(from.Z-58)<=1.18f&&Abs(target.Z-58)<=1.18f)
            return new Queue<V>(new[]{target});
        var a=Approach(from);var b=Approach(target);
        V start=a[^1],end=b[^1];
        var tree=new Dictionary<V,V>{{start,start}};var cost=new Dictionary<V,float>{{start,0}};
        var search=new PriorityQueue<V,float>();search.Enqueue(start,0);
        while(search.TryDequeue(out var p,out float d)){
            if(p==end)break;
            if(cost[p]<d)continue;
            foreach(var q in network[p]){
                float len=d+p.DistanceTo(q);
                if(cost.TryGetValue(q,out var best)&&best<=len)continue;
                tree[q]=p;cost[q]=len;search.Enqueue(q,len);
            }
        }
        if(!tree.ContainsKey(end))throw new Exception($"No link {start} > {end}");
        var middle=new List<V>();
        for(V p=end;p!=start;p=tree[p])middle.Add(p);
        middle.Reverse();b.Reverse();
        if(from.Z<=16&&target.Z<=16){a.RemoveAt(a.Count-1);b.RemoveAt(0);}
        return new Queue<V>(a.Concat(middle).Concat(b).Append(target));
    }
    int selected=0;
    Queue<V> route;
    float stuck,guideSpeed;
    Site Near(){
        Site nearest=null;float best=2.23f;
        foreach(var s in points){
            float d=feet.DistanceTo(s.p);
            if(benches.TryGetValue(s.key,out var b)&&b.Depth(feet)<.72f)continue;
            if(s.key is "launch" or "scout"){
                if(Abs(feet.Z-58)<.086f){
                    bool forward=Cos(yaw)>0;
                    if((s.key=="launch")!=forward)continue;
                }else if((feet.Z<58)!=(s.key=="launch"))continue;
            }
            if(d<best){nearest=s;best=d;}
        }
        if(feet.Z>44.97f&&feet.Z<47.89f&&feet.X< -20.12f&&feet.X> -24.62f)return lookup["cabin"];
        return nearest;
    }
    void Guide(){
        CancelGesture();atlas=false;outside=false;replyTime=0;stuck=guideSpeed=0;
        route=Route(feet,points[selected].p);
    }
    void Lead(float dt){
        while(route.Count>0&&Dist(route.Peek(),feet)<.026f)route.Dequeue();
        var site=points[selected];
        bool done=route.Count==0;
        V dir=done?V.Zero:Dir(feet,route.Peek());
        float facing=done?site.angle:Atan2(-dir.X,-dir.Z);
        float error=Mathf.Wrap(facing-yaw,-pi,pi);
        yaw+=Math.Clamp(error,-dt*2.92f,dt*2.92f);
        float dip=Dip(site);
        pitch=Mathf.MoveToward(pitch,done?dip:-.069f,dt*1.44f);
        if(done){
            if(Abs(error)<.042f&&Abs(pitch-dip)<.016f){route=null;Ping();}
            return;
        }
        if(Abs(error)>1.01f){guideSpeed=0;return;}
        float remaining=Dist(feet,route.Peek());
        float top=Fast?5.22f:3.117f;
        if(route.Count==1)top=Min(top,Sqrt(11*remaining));
        if(route.Count>1&&remaining<.64f&&dir.Dot(Dir(route.Peek(),route.ElementAt(1)))<.64f)
            top=Min(top,.412f+2.31f*remaining);
        guideSpeed=Mathf.MoveToward(guideSpeed,top,dt*8.8f);
        V q=MoveFeet(feet,dir*Min(remaining,dt*guideSpeed));
        stuck=Dist(q,feet)<.0001f?stuck+dt:0;
        if(stuck>.62f){route=null;Say("Let me pick you up from the centre of the path.");}
        feet=q;
    }
    static bool Press(Key k)=>Input.IsPhysicalKeyPressed(k);
    static float Keys(Key a,Key b)=>(Press(a)?1:0)-(Press(b)?1:0);
    static bool Fast=>Press(Key.Shift)||Input.IsJoyButtonPressed(0,JoyButton.LeftStick);
    static float Axis(JoyAxis a){
        float k=Input.GetJoyAxis(0,a);return CopySign(Max(0,(Abs(k)-.175f)/.825f),k);
    }
    void Pan(float h,float v){
        if(thrustView||scope)return;
        if(outside){az-=h;elev=Math.Clamp(elev+v,-1.53f,1.53f);}
        else if(resting){yaw=Math.Clamp(yaw-h,1.06f,3.99f);pitch=Math.Clamp(pitch-v,-.57f,1.41f);}
        else if(seated||inPod||listening){float centre=seated?0:listening?pi/2+ReclineYaw:-pi/2;yaw=Math.Clamp(yaw-h,centre-1.18f,centre+1.18f);pitch=Math.Clamp(pitch-v,-.984f,1.13f);}
        else {yaw=Mathf.Wrap(yaw-h,-pi,pi);pitch=Math.Clamp(pitch-v,-1.491f,1.44f);}
    }
    void UpdateMove(float dt){
        if(thrustView)return;
        float f=Keys(Key.W,Key.S)-Axis(JoyAxis.LeftY);
        float r=Keys(Key.D,Key.A)+Axis(JoyAxis.LeftX);
        Pan(dt*1.94f*((driveDesk?0:Keys(Key.Right,Key.Left))+Axis(JoyAxis.RightX)),dt*1.94f*((driveDesk?0:Keys(Key.Down,Key.Up))+Axis(JoyAxis.RightY)));
        if(outside){range=Math.Clamp(range-f*dt*72,47,348);return;}
        if(inPod){Unseal(dt);return;}
        if(seated||listening||resting)return;
        V prev=feet;
        if(f*f+r*r>.004f)route=null;
        if(route!=null)Lead(dt);
        else if(f!=0||r!=0){
            V input=ry(yaw)*new V(r,0,-f).LimitLength();
            float pace=Press(Key.Ctrl)?.94f:Fast?4.68f:Press(Key.Alt)?3.38f:2.59f;
            feet=BodySlide(MoveFeet(feet,input*pace*dt));
        }
        float d=Dist(prev,feet);
        walk=Mathf.MoveToward(walk,d>dt*.51f?1:0,dt*5);
        stride+=d*4.17f;
        if(d>.001f&&stepDistance>=stepLength){Step();stepDistance=0;stepLength=Dice(.715f,.854f);}
        stepDistance+=d;
    }
}
