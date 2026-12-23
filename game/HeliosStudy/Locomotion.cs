public partial class Helios {
    V momentum,request,previousDeck;
    float heading,bank,glance,tilt,haltTime,previousSpeed,brake,pressWall;
    bool following,guided;
    static float Ease(float dt,float rate)=>1-Exp(-dt*rate);
    static float DeltaYaw(float a,float b)=>Mathf.Wrap(b-a,-pi,pi);
    static float BearingOf(V f)=>Atan2(-f.X,-f.Z);
    bool Following=>thirdPerson&&!outside&&!inPod&&!seated&&!listening&&!resting&&!driveDesk;
    // This is the same connected floor used by traversal and Atlas. Probe at
    // the current level so a crossing deck cannot catch a hand or a camera.
    float Clearance(V origin,V direction,float span){
        V p=origin;float h=span/6;
        for(int i=0;i<6;i++){
            float y=p.Y;p+=h*direction;
            if(!FloorAt(ref p)||Abs(p.Y-y)>.26f)return i*h;
        }
        return span;
    }
    float Surface(V p){
        p.Y=feet.Y;
        if(p.Z<15.1f&&Abs(p.X)<7.57f)return Platform(p.X,p.Z);
        return FloorAt(ref p)?p.Y:feet.Y;
    }
    static bool NearDais(V p)=>p.Z<9&&Abs(p.X)<3.3f&&Dist(p,Chair)<3.14f;
    void DriveBody(V input,float pace,float dt){
        float amount=input.Length();
        V aim=input.Normalized();
        if(!following||Dist(feet,previousDeck)>.68f)momentum=V.Zero;
        request=aim;
        if(amount>.01f){
            // Look ahead both at the shoulders and near the leading foot.
            // A glancing approach steers away from a protruding jamb. Driving
            // directly at a panel still stops the player at that panel.
            V side=aim.Cross(Y);
            V lead=feet+aim*(.17f+.095f*momentum.Length());
            if(FloorAt(ref lead)){
                float left=Clearance(lead,-side,.205f);
                float right=Clearance(lead,side,.205f);
                float nudge=(right-left)/.205f;
                if(Abs(feet.X)>23.8f&&feet.Z is >31 and <64)nudge*=.19f;
                aim=(aim+side*nudge*.53f).Normalized();
            }
            if(NearDais(feet)&&Abs(Surface(feet+aim*.34f)-Surface(feet-aim*.28f))>.055f)
                pace=Min(pace,.77f);
            float reverse=Abs(DeltaYaw(heading,BearingOf(aim)));
            if(following)pace*=1-Smooth((reverse-.95f)/1.23f);
        }
        var goal=aim*pace*amount;
        float accel=amount<.01f?12.3f:goal.Dot(momentum)<0?17.4f:pace>2?8.9f:7.5f;
        momentum=momentum.MoveToward(goal,dt*accel);
        if(momentum.IsZeroApprox())return;
        var next=BodySlide(MoveFeet(feet,momentum*dt));
        // Remove velocity into solid structure so it cannot build up as the
        // player is pressing against the wall or release in a burst at a door.
        momentum=Flat(next-feet)/dt;
        feet=next;
    }
    void ResetMotion(){
        heading=yaw;previousDeck=feet;
        phase=support=landingTime=glance=tilt=brake=previousSpeed=haltTime=bank=pressWall=0;
        landing=null;currentTake="Idle";momentum=V.Zero;
        foreach(var p in library.Values){p.weight=0;p.clock=0;}
        library["Idle"].weight=1;
        foreach(var leg in legs){leg.locked=false;leg.off=V.Zero;}
        foreach(var arm in arms)arm.reach=arm.rail=0;
        baseHeight=feet.Y;stickHeight=0;
        ResetBoom();
    }
    float baseHeight,stickHeight;
    string ChooseTake(float speed,float grade,float turn,float dt,V forward){
        // Match the leading foot at both boundaries of the three curved treads.
        if(landing!=null){
            landingTime+=dt*Max(1.1f,speed/.87f);
            if(landingTime>=1)landing=null;
        }
        if(NearDais(feet)&&speed>.1f){
            float radius=Dist(feet,Chair);
            float inward=Dir(feet,Chair).Dot(forward);
            if(Abs(inward)>.37f){
                bool up=inward>0;
                float gap=up?radius-2.7f:1.93f-radius;
                float exit=up?radius-1.93f:2.7f-radius;
                if(landing==null&&gap is >.1f and <.40f)
                    landing=up?"UpEnter":"DownEnter";
                if(landing==null&&exit is >-.08f and <.32f)landing=up?"UpExit":"DownExit";
                if(landing!=null&&!landing.Contains('_')){
                    landing+=phase>.25f&&phase<=.75f?"_R":"_L";landingTime=0;
                }
                if(gap<.14f&&exit>-.09f)return up?"StairsUp":"StairsDown";
            }
        }
        if(speed<.084f){
            if(Abs(turn)>.65f)return turn>0?"TurnLeft":"TurnRight";
            if(haltTime%14>6.5f&&haltTime%14<10.87f)return "LookAround";
            return "Idle";
        }
        if(speed>2.06f)return "Run";
        if(grade>.159f)return "SlopeUp";
        if(grade<-.159f)return "SlopeDown";
        if(grade>.057f)return "GentleUp";
        if(grade<-.057f)return "GentleDown";
        return speed<.87f?"WalkSlow":speed<1.48f?"Walk":"WalkFast";
    }
    void Embody(float dt){
        if(!Following){
            following=android.Visible=false;momentum=request=V.Zero;
            return;
        }
        if(!following||feet.DistanceSquaredTo(previousDeck)>.6f)ResetMotion();
        following=android.Visible=true;
        V velocity=Flat(feet-previousDeck)/dt;
        float speed=velocity.Length();
        previousDeck=feet;
        haltTime=speed>.08f?0:haltTime+dt;
        float desired=heading;
        if(speed>.08f)desired=BearingOf(velocity);
        if(guided&&speed<.1f)desired=yaw;
        if(request.LengthSquared()>.01f&&(speed<.1f||Abs(DeltaYaw(heading,BearingOf(request)))>1.77f))
            desired=BearingOf(request);
        if(gesture!=null&&lookup.TryGetValue(gesture,out var station))desired=station.angle;
        float error=DeltaYaw(heading,desired);
        float turn=Math.Clamp(error*Ease(dt,14),-dt*7.92f,dt*7.92f);
        heading=Mathf.Wrap(heading+turn,-pi,pi);
        Basis facing=ry(heading);
        V forward=-facing.Z;
        float grade=(Surface(feet+forward*.32f)-Surface(feet-forward*.32f))/.64f;
        string mode=ChooseTake(speed,grade,turn/dt,dt,forward);
        android.Transform=new T(ry(heading+pi)*Basis.FromScale(S(SuitScale)),feet);
        Pose(mode,speed,grade,dt);
        float room=Min(Clearance(feet,forward,.3f),Max(0,RackGap(feet,forward)-.386f));
        float pressure=!guided&&request.LengthSquared()>.08f?Smooth((.27f-room)/.27f):0;
        pressWall=Mathf.Lerp(pressWall,pressure,Ease(dt,11));
        float left=Clearance(feet,-facing.X,.47f),right=Clearance(feet,facing.X,.47f);
        left=Min(left,Max(0,RackGap(feet,-facing.X)-.386f));
        right=Min(right,Max(0,RackGap(feet,facing.X)-.386f));
        float space=Smooth((right-left)/.45f)-Smooth((left-right)/.45f);
        float speedChange=(previousSpeed-speed)/dt;
        previousSpeed=speed;
        brake=Mathf.Lerp(brake,Math.Clamp(speedChange*.009f,-.065f,.119f),Ease(dt,9));
        float steer=turn/dt;
        bank=Mathf.Lerp(bank,Math.Clamp(.012f*steer*speed,-.149f,.149f)+space*.092f,Ease(dt,10));
        float angle=DeltaYaw(heading,yaw);
        float look=angle*(1-Smooth((Abs(angle)-1.11f)/1.17f));
        if(request.LengthSquared()>.1f||guided)look=.57f*error+.12f*look;
        glance=Mathf.Lerp(glance,Math.Clamp(look,-.87f,.87f),Ease(dt,8));
        tilt=Mathf.Lerp(tilt,Math.Clamp(pitch*.32f+grade*.3f,-.28f,.36f),Ease(dt,7));
        RotateJoint(chest,rz(bank)*ry(.21f*glance-.21f*space)*rx(-brake-pressWall*.121f));
        RotateJoint(neck,ry(.32f*glance)*rx(-tilt*.31f)*rz(-.37f*bank));
        RotateJoint(head,ry(.46f*glance)*rx(-tilt*.56f)*rz(-.41f*bank));
        SolveFeet(dt,forward,speed);
        foreach(var arm in arms)Reach(arm,dt,arm.sign<0?left:right,speed);
    }
    // Hand and foot targets use world metres. Preserve the roll in the motion
    // capture by swinging each bone onto the solved axis in skeleton space.
    void Bend(Limb chain,V target,V pole){
        var a=Joint(chain.a).Origin;
        V axis=(target-a).Normalized();
        float l=chain.length1,r=chain.length2;
        float dist=Math.Clamp(target.DistanceTo(a),Abs(l-r)+.002f,l+r-.001f);
        float mid=(l*l-r*r+dist*dist)/(2*dist);
        V elbow=a+mid*axis+pole.Slide(axis).Normalized()*Sqrt(Max(0,l*l-mid*mid));
        void Aim(int b,V from,V to){
            if(from.LengthSquared()<.000001f||to.LengthSquared()<.000001f)return;
            RotateJoint(b,new Basis(new Quaternion(from.Normalized(),to.Normalized()).Normalized()));
        }
        Aim(chain.a,Joint(chain.b).Origin-a,elbow-a);
        V pivot=Joint(chain.b).Origin;
        Aim(chain.b,Joint(chain.c).Origin-pivot,a+axis*dist-pivot);
    }
    void SolveFeet(float dt,V forward,float speed){
        float drop=.07f;
        baseHeight=Mathf.Lerp(baseHeight,feet.Y,Ease(dt,20));
        var model=rig.GlobalTransform;
        var inv=model.AffineInverse();
        foreach(var leg in legs){
            int s=leg.sign;
            var foot=Joint(leg.c);var toe=Joint(leg.toe);
            V ankle=model*foot.Origin;
            float t=(phase+(s<0?0:.5f))%1;
            float swing=Smooth((t-support)/(1-support));
            float lifted=Sin(pi*swing)*movingBlend;
            bool stairs=NearDais(feet);
            float grade=stairs?0:(Surface(ankle+.096f*forward)-Surface(ankle-.096f*forward))/.192f;
            float baked=currentTake switch{"SlopeUp"=>.24f,"SlopeDown"=>-.24f,"GentleUp"=>.12f,"GentleDown"=>-.12f,_=>0};
            Basis warp=rx((Atan(baked)*movingBlend-Atan(grade))*(1-lifted));
            leg.aim=warp*foot.Basis;leg.tip=warp*toe.Basis;
            Basis sole=model.Basis*leg.aim*rig.GetBoneGlobalRest(leg.c).Basis.Inverse();
            Basis tip=model.Basis*leg.tip*rig.GetBoneGlobalRest(leg.toe).Basis.Inverse();
            V heel=sole*new V(0,-.095f,-.054f),ball=sole*new V(0,-.095f,.083f);
            V front=sole*new V(0,-.06f,.116f)+tip*new V(0,-.032f,.081f);
            bool stance=speed>.085f&&movingBlend>.72f&&t<support;
            if(stance){
                bool onBall=t>.255f;
                V contact=ankle+(onBall?ball:heel);
                if(!leg.locked||t<leg.lastTime)leg.contact=contact;
                else if(onBall!=leg.ball)leg.contact+=onBall?ball-heel:heel-ball;
                leg.off=Flat(leg.contact-contact).LimitLength(stairs?.057f:.095f);
                leg.ball=onBall;
            }else leg.off=leg.off.Lerp(V.Zero,Ease(dt,23));
            leg.lastTime=t;leg.locked=stance;
            ankle+=leg.off;
            float Gap(V offset)=>Surface(ankle+offset)-ankle.Y-offset.Y;
            float gap=Max(Gap(heel),Max(Gap(front),Gap(ball)));
            ankle.Y+=Max(gap,gap*(1-Smooth(lifted*3.2f)))+.002f+(stairs?.033f:0)*lifted;
            leg.target=inv*ankle;
            var d=leg.target-Joint(leg.a).Origin;
            float len=leg.length1+leg.length2-.003f;
            drop=Min(drop,d.Y+Sqrt(Max(.001f,len*len-d.X*d.X-d.Z*d.Z)));
        }
        float settle=Min(drop,(baseHeight-feet.Y)/SuitScale);
        stickHeight=Max(-.235f,Min(drop,Mathf.Lerp(stickHeight,settle,Ease(dt,18))));
        int parent=rig.GetBoneParent(hips);
        V lift=Y*stickHeight;
        if(parent>=0)lift=Joint(parent).Basis.Inverse()*lift;
        rig.SetBonePosePosition(hips,rig.GetBonePosePosition(hips)+lift);
        foreach(var leg in legs){
            Bend(leg,leg.target,new V(-leg.sign*.095f,0,1));
            AimJoint(leg.c,leg.aim);
            AimJoint(leg.toe,leg.tip);
        }
    }
    // Sample the sloping bronze rail built in SidePane.
    readonly List<(V start,V end)> rails=new();
    float RailWeight(int sign,V at,out V handTarget){
        handTarget=V.Zero;
        V side=ry(heading).X*sign;
        float best=.64f;
        foreach(var (a,b) in rails){
            V delta=b-a;
            float t=Sat(Flat(at-a).Dot(delta)/Flat(delta).LengthSquared());
            V h=a.Lerp(b,t);
            float d=Dist(at,h);
            if(d>=best||Abs(h.Y-at.Y-.902f)>.26f||side.Dot(Dir(at,h))<.86f)continue;
            handTarget=h+.103f*Y-side*.026f;best=d;
        }
        return Smooth((.64f-best)/.156f);
    }
    void Reach(Limb arm,float dt,float clearance,float speed){
        int s=arm.sign;
        float touch=GesturePose;
        float rail=RailWeight(s,feet,out V handTarget)*(1-Smooth((speed-1.48f)/.91f));
        arm.rail=Mathf.Lerp(arm.rail,rail,Ease(dt,12));
        if(rail>.001f)arm.railTarget=rig.ToLocal(handTarget);
        float side=Smooth((.321f-clearance)/.267f)*(1-.45f*Smooth(speed-1.46f));
        arm.reach=Mathf.Lerp(arm.reach,side,Ease(dt,10));
        float brace=pressWall*(s>0?1:.67f);
        float action=Max(arm.reach,Max(arm.rail,Max(brace,touch)));
        if(action<.002f)return;
        var wrist=Joint(arm.c);
        float flank=RackGap(feet,ry(heading).X*s);
        float palmX=Min(.491f+clearance*.28f,(flank-.05f)/SuitScale);
        V near=new(-s*palmX,1.294f+.064f*arm.reach,.305f+.037f*Sin(phase*Tau+s));
        var target=wrist.Origin.Lerp(near,arm.reach);
        target=target.Lerp(arm.railTarget,arm.rail);
        target=target.Lerp(new V(-s*.195f,1.492f+s*.058f,.337f),brace);
        target=target.Lerp(new V(-s*.133f-.121f,1.377f+.029f*Sin(gestureAge*16+s),.411f),touch);
        Bend(arm,target,new V(-s*.11f,-.88f,-.58f));
        // The thumb points inwards along local -Z when the hand is palm-down.
        var solved=Joint(arm.c);
        Basis flat=new(Y*(-s),Z,X*(-s));
        Basis skim=rx(-.42f)*rz(-s*1.48f)*flat;
        Basis palm=rx(-1.54f)*flat;
        Basis to=skim.Slerp(flat*rx(.076f),arm.rail).Slerp(palm,brace).Slerp(rx(.57f)*flat,touch);
        solved.Basis=solved.Basis.Orthonormalized().Slerp(to,action);
        AimJoint(arm.c,solved.Basis);
        // Alternate fingertip contact only while the projection is active.
        for(int j=0;j<4;j++){
            foreach(int id in arm.knuckles[j]){
                float curl=.14f*arm.rail+.035f*arm.reach;
                if(j<2)curl+=touch*(.09f+.13f*Sin(gestureAge*17+j*pi+s));
                Quaternion q=rests[id]*new Quaternion(Z,s*curl);
                rig.SetBonePoseRotation(id,mix[id].Slerp(q.Normalized(),action).Normalized());
            }
        }
    }
}
