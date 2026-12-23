public partial class Helios {
    void CheckEyeView(){
        int samples=0;
        Reset();
        foreach(var lane in paths){
            feet=lane.A.Lerp(lane.B,.5f);
            if(!FloorAt(ref feet))continue;
            for(int i=0;i<12;i++){
                yaw=i*pi/6;pitch=.82f*Sin(i*pi/6);
                View();
                if(!camera.Position.IsEqualApprox(feet+Y*1.607f)||
                    !camera.Basis.Z.IsEqualApprox(ry(yaw)*rx(pitch)*Z))
                    throw new Exception("Eye offset on path at "+feet);
                samples++;
            }
        }
        if(samples<2500||hand.GetParent()!=camera||keyImage.GetParent()!=camera||
            hand.Visible||keyImage.Visible||FindChildren("*","Skeleton3D",true,false).Count!=1||
            !hand.IsAncestorOf(fingers)||fingers.GetBoneCount()!=17)
            throw new Exception("First-person scene or path coverage");
        Reset();View();
        GD.Print($"PASS {samples} first-person views, hidden interaction hand, no full-body rig");
    }
    void CheckHandMotion(){
        // Replaying the same gesture must not accumulate pose or scale errors.
        Reset();
        feet=lookup["archive"].p;
        View();
        const int steps=90,cycles=20;
        V[,] trace=new V[2,steps];
        for(int pass=0;pass<cycles;pass++){
            int kind=pass%2;
            Imprint("archive",kind==0);
            for(int i=0;i<steps;i++){
                gestureAge=GestureLength*(i+.5f)/steps;
                RenderDisplays();
                for(int j=0;j<fingers.GetBoneCount();j++){
                    T pose=fingers.GetBoneGlobalPose(j);
                    if(!pose.IsFinite()||!pose.Basis.Scale.IsEqualApprox(V.One)||pose.Origin.Length()>.224f)
                        throw new Exception($"Hand deformation at {fingers.GetBoneName(j)} / {i}");
                }
                V tip=camera.ToLocal(IndexContact());
                float reach=hand.ToLocal(IndexContact()).Length();
                if(!hand.Visible||!tip.IsFinite()||reach<.17f||reach>.229f)
                    throw new Exception("Invalid fingertip position "+tip);
                if(pass<2)trace[kind,i]=tip;
                else if(trace[kind,i].DistanceTo(tip)>.0001f)throw new Exception("Gesture drift");
            }
            CancelGesture();
        }
        if(trace[0,32].DistanceTo(trace[0,56])<.016f||trace[1,32].DistanceTo(trace[1,45])<.016f)
            throw new Exception("Missing swipe or reach");
        Reset();View();
        GD.Print($"PASS {cycles*steps} hand poses, stable wrist and 15 finger joints");
    }
    void Validate(){
        CheckEyeView();CheckHandMotion();
        if(sternCount!=5||bowCount!=4||engineLights.Count!=9)throw new Exception("Thruster count");
        thrustView=true;
        for(int i=0;i<=1200;i++){
            burnTime=i*.01f;
            if(Stern*Bow!=0||i==300&&Stern<.99f||i==900&&Bow<.99f||i%600==0&&Max(Stern,Bow)>.001f)
                throw new Exception("Bank timing "+burnTime);
        }
        thrustView=false;
        GD.Print("PASS 5 main drives, 4 braking jets, isolated firing and coast");
        if(fittings.Count!=9||tenders.Count!=13||tenders.Count(u=>u.inside)!=4||carriages.Count!=14||keyImage==null)throw new Exception($"Assemblies {fittings.Count} tools, {tenders.Count} workers, {carriages.Count} carriages");
        foreach(var t in tenders.Where(t=>!t.manual)){
            if(t.inside){
                V stub=t.mount*t.path[0];
                if(FloorAt(ref stub))throw new Exception("Unrestricted worker passage at "+stub);
            }
            t.Move(0,0,false);
            t.Move(t.length/t.speed+.68f-t.offset,0,false);
            if(t.joint<.99f||!t.world.IsFinite()||!t.Bone(1,1,0).IsFinite())throw new Exception("Repair stroke");
            t.Move(t.length/t.speed*2f+4-t.offset,0,false);
            if(t.pose.Origin.DistanceTo(t.path[0])>.001f||t.joint>.01f)throw new Exception("Return to socket");
        }
        GD.Print("PASS 9 imported tools, one automatic sleeve projection, 12 autonomous crawlers including four ducts and one dispatchable unit");
        int trips=0,errors=0;
        void Visit(int i){
            var begin=feet;
            selected=i;Guide();
            for(int n=0;route!=null&&n<6400;n++)Lead(.033f);
            if(Dist(feet,points[i].p)>.076f||route!=null||Near()!=points[i]){
                if(++errors<12)GD.PrintErr($"From {begin} stalled at {feet} to {points[i].key} after {trips} trips");
            }
            trips++;
        }
        V home=feet;
        for(int j=0;j<points.Length;j++){
            feet=home;Visit(j);Visit(0);
        }
        for(int j=0;j<points.Length;j++){
            for(int i=0;i<points.Length;i++){
                if(i==j)continue;
                feet=points[j].p;Visit(i);
            }
        }
        // Sample non-station starts, including the vertically separated crossing.
        int pairs=trips;
        foreach(var lane in paths){
            feet=lane.A.Lerp(lane.B,.5f);
            Visit(0);
        }
        for(int i=0;i<24;i++){
            var target=new V(6.86f*Sin(i*Tau/24),0,6.2f+6.9f*Cos(i*Tau/24));
            if(FloorAt(ref target)){feet=target;Visit(0);}
        }
        if(benches.Count!=14)throw new Exception("Missing recess");
        foreach(var b in benches.Values){
            foreach(int sign in sides){
                V target=b.World(sign*(b.Width*.5f-.72f),2.04f);
                feet=MoveFeet(b.Centre,target-b.Centre);
                if(feet.DistanceTo(target)>.01f)throw new Exception("Workspace "+b.Id+" stalled at "+feet+" wanted "+target);
                Visit(0);
            }
        }
        GD.Print($"PASS {benches.Count} walk-in workspaces");
        for(int i=0;i<=1000;i++){
            float t=i/1000f;
            if(FlightTravel(t)<.27f&&FlightTravel(t)>0&&Aperture(t)<.999f)
                throw new Exception("Flight interlock "+t);
        }
        for(float x=-24.548f;x< -17.585f;x+=.172f)for(float z=42.124f;z<50.06f;z+=.154f){
            var p=new V(x,Low,z);if(!FloorAt(ref p))continue;
            feet=p;Visit(Array.FindIndex(points,s=>s.key=="cabin"));
        }
        foreach(float x in new[]{-18.98f,-18.656f,-18.32f}){
            for(float z=45.743f;z<47.273f;z+=.034f){
                V p=new(x,Low,z);
                if(!FloorAt(ref p)||DoorClearance(p)<.999f)throw new Exception("Quarters door obstruction "+p);
            }
        }
        if(DoorClearance(lookup["cabin"].p)!=0)throw new Exception("Cabin door still open");
        foreach(float offset in new[]{-.697f,0,.697f}){
            V start=new(-17,Low,46.5f+offset);
            V entered=MoveFeet(start,-X*4.63f),exited=MoveFeet(entered,X*4.63f);
            if(entered.X> -21.62f||Dist(start,exited)>.015f)throw new Exception("Manual cabin access");
        }
        GD.Print("PASS straight entrance and exit at three offsets, cabin circulation and launch clearance");
        if(errors>0)throw new Exception(errors+" failed journeys");
        foreach(float y in new[]{Low,Over}){
            var crossing=new V(11.5f,y,40);
            if(!FloorAt(ref crossing)||Abs(crossing.Y-y)>.01f)
                throw new Exception("Crossing level "+crossing);
        }
        GD.Print($"PASS {pairs} station journeys, {trips-pairs} free-walk returns, both crossing levels");
        feet=new(2.42f,0,13);
        for(int i=0;i<160;i++)feet=MoveFeet(feet,-Z*.108f);
        if(feet.Z> -2.357f||feet.Z< -2.5f)throw new Exception("Window edge "+feet);
        feet.X=2.32f;
        for(int i=0;i<348;i++)feet=MoveFeet(feet,Z*.064f);
        for(int i=0;i<34;i++)feet=MoveFeet(feet,-X*.069f);
        for(int i=0;i<95;i++)feet=MoveFeet(feet,Z*.068f);
        if(feet.Z<19)throw new Exception("Threshold "+feet);
        GD.Print($"PASS full glass approach, return through entry collar");
        TestSystems();
    }
    void TestSystems(){
        void PressAt(string id){
            var spot=lookup[id];
            feet=spot.p;yaw=spot.angle;
            if(Near()!=spot)throw new Exception("Wrong prompt for "+id);
            Use();
            if(watch!=id||Readout(id).line=="")throw new Exception("No telemetry for "+id);
        }
        void Advance(float seconds){for(int j=0;j<(int)(seconds*20);j++)TickSystems(.05f);}
        void Verify(bool ok,string reason){if(!ok)throw new Exception(reason);}
        float before=fuel,previousAz=az;
        outside=true;az=pi;ThrusterKey(Key.Space);TickPulse(1);
        az=0;TickPulse(.25f);
        Verify(Bow>.5f&&Stern==0&&fuel<before,"Bow firing or bank changed with orbit");
        ThrusterKey(Key.Space);TickPulse(.8f);
        Verify(!PulseActive,"Missed cutoff");
        ThrusterKey(Key.Space);TickPulse(.84f);
        Verify(Stern>.5f&&Bow==0,"Live drive burn");
        float prevTemp=coolant;coolant=75;TickPulse(.01f);
        ThrusterKey(Key.Space);Verify(!PulseActive,"Thermal lockout");
        coolant=prevTemp;fuel=0;ThrusterKey(Key.Space);Verify(!PulseActive,"Dry ignition");
        fuel=before;az=previousAz;outside=false;
        if(taskSpots.Count!=14||windows.Count<3||stepLights.Count<80||relays.Count<3||tenders.Any(t=>t.finder==null))
            throw new Exception("Missing lamp or moving joint");
        GD.Print($"PASS {stepLights.Count} footlights, {taskSpots.Count} work lights, {relays.Count} junctions, {windows.Count} window shafts, {tenders.Count} search lamps");
        Reset();
        var oldFeet=feet;
        ThrusterKey(Key.P);Advance(1.75f);
        Verify(driveDesk&&seated&&Bow>.99f&&Stern==0,"Cockpit braking");
        Advance(6);
        Verify(driveDesk&&Stern>.99f&&Bow==0&&fuel==before,"Stern firing or unmetered diagnostic");
        ThrusterKey(Key.Enter);ThrusterKey(Key.Space);Advance(.8f);ThrusterKey(Key.Left);
        Verify(manualDrive&&!FromBow&&Stern>.5f&&Bow==0&&fuel<before,"Stern interlock");
        ThrusterKey(Key.Space);Advance(.8f);ThrusterKey(Key.Left);ThrusterKey(Key.Space);
        Advance(1);Verify(FromBow&&Bow>.5f&&Stern==0,"Manual retro");
        ThrusterKey(Key.P);Verify(!driveDesk&&!manualDrive&&!PulseActive&&feet==oldFeet&&!seated,"Restore on foot");
        ChangeSeat(true);ThrusterKey(Key.P);ThrusterKey(Key.Space);Advance(1);
        ThrusterKey(Key.Escape);Advance(1);
        Verify(seated&&!driveDesk,"Restore occupied chair");
        ChangeSeat(false);fuel=before;coolant=prevTemp;
        GD.Print("PASS bridge sequence, chair restore, manual isolation and cutoff");
        GD.Print("PASS orbit ignition, selection latch, fuel, manual cutoff and thermal interlock");
        foreach(var (id,bay) in benches){
            var rig=carriages[id];
            feet=lookup[id].p;
            Verify(ServiceRail(),"Cannot operate rail at "+id);
            UpdateDisplays(.74f);
            Verify(rig.rail>.99f&&!projecting,"Rail started an imprint at "+id);
            feet=bay.World(0,2.10f);
            UpdateDisplays(.74f);
            Verify(rig.rail<.01f,"Carriage clearance "+id);
            feet=Chair;
            watch="";UpdateDisplays(.74f);
            Verify(!rig.extended&&!keyImage.Visible,"Unattended rail or projection "+id);
        }
        GD.Print("PASS 14 carriage strokes, close clearance, automatic stow and hidden keys");
        foreach(var site in points){
            if(site.key is "helm" or "cabin" or "crawler")continue;
            PressAt(site.key);Verify(site.on,"Station unavailable "+site.key);
            UpdateDisplays(.36f);RenderDisplays();
            bool animated=site.key is "archive" or "optic" or "survey" or "research" or "lumen" or "contact" or "comms" or "mind";
            Verify(hand.Visible&&keyImage.Visible==animated,"Gesture mismatch "+site.key);
            UpdateDisplays(.86f);RenderDisplays();
            Verify(!hand.Visible&&!keyImage.Visible,"Stale hand or keys at "+site.key);
            PressAt(site.key);Verify(!site.on,"Unable to disengage "+site.key);
        }
        PressAt("crawler");Verify(!Status("crawler"),"Missing kit accepted");
        PressAt("forge");Advance(4.5f);Verify(kits==1&&stock==0,"Fabrication");
        PressAt("forge");Verify(!Status("forge"),"Insufficient stock");
        PressAt("scrap");Advance(3.5f);Verify(stock==2,"Recycling");
        PressAt("crawler");Advance(5.5f);Verify(kits==0&&charge==42&&repairs==1&&hull==93,"Seal repair");
        PressAt("charge");PressAt("power");Advance(8);Verify(charge==100,"Power transfer");
        PressAt("port");Advance(5);Verify(check==1,"Pressure check");
        PressAt("engine");PressAt("gyro");PressAt("coil");PressAt("return");PressAt("reactor");
        Advance(27);Verify(!Status("engine"),"Thermal protection");
        PressAt("heat");PressAt("tank");Advance(19);Verify(coolant<60&&fuel==100,"Recovery");
        PressAt("research");PressAt("survey");PressAt("contact");PressAt("optic");PressAt("escape");PressAt("lumen");
        Advance(23);Verify(scanned&&solve==1&&carrier==1&&fix==1&&wakeLink,"Signal and research");
        GD.Print("PASS 31 field controls, material limits, repairs, thermal trip and reset, survey and signal links");
    }
    async void Simulate(){
        async System.Threading.Tasks.Task Wait(int count,string snap=null){
            for(int i=0;i<count;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(snap!=null){
                var folder=ProjectSettings.GlobalizePath("res://Views");System.IO.Directory.CreateDirectory(folder);
                using var pic=GetViewport().GetTexture().GetImage();pic.SavePng(folder+"/"+snap+".png");
            }
        }
        void KeyEvent(Key k,bool down){Input.ParseInputEvent(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down});Input.FlushBufferedEvents();}
        void Tap(Key k){KeyEvent(k,true);KeyEvent(k,false);}
        void Verify(bool cond,string note){if(!cond)throw new Exception(note+" at "+feet);}
        try{
            async System.Threading.Tasks.Task To(string id){
                Tap(Key.G);Verify(atlas,"Map available");
                for(int i=0;i<points.Length&&points[selected].key!=id;i++)Tap(Key.Down);
                Verify(points[selected].key==id,"Selection "+id);
                Tap(Key.E);
                for(int i=0;i<1400&&route!=null;i++)await Wait(1);
                Verify(Near()?.key==id,"Destination "+id);
            }
            Verify(inPod,"Start inside pod");
            await Wait(23,"21-wake");Tap(Key.E);await Wait(56);
            Verify(!inPod&&release>=1,"Pod opening");
            void OnFoot(){
                Verify(camera.Position.IsEqualApprox(feet+Y*(1.607f+walk*.009f*Sin(stride))),"Camera left eye position");
                Verify(!hand.Visible&&!keyImage.Visible,"Idle hand");
            }
            OnFoot();Tap(Key.F3);Tap(Key.Z);await Wait(3,"127-on-foot");OnFoot();
            Tap(Key.G);await Wait(5,"22-map");
            Verify(atlas,"Route map");Tap(Key.E);await Wait(14);Verify(route!=null,"Guidance");
            KeyEvent(Key.W,true);await Wait(3);KeyEvent(Key.W,false);Verify(route==null,"Manual override");
            Verify(!footfalls,"Quiet default");Tap(Key.F);Verify(footfalls,"Footsteps on");Tap(Key.F);replyTime=0;
            feet=new(-17,Low,46.5f);yaw=pi/2;pitch=0;
            KeyEvent(Key.W,true);await Wait(23,"70-walk");await Wait(22);KeyEvent(Key.W,false);
            OnFoot();Verify(feet.X< -20.16f&&Abs(feet.Z-46.5f)<.07f,"Walking through sliding door");
            KeyEvent(Key.S,true);await Wait(51);KeyEvent(Key.S,false);
            Verify(feet.X> -17.45f,"Back out through door");
            feet=InLibrary(.46f,0,.61f);Tap(Key.E);float before=cell;
            await Wait(10,"71-rest");Verify(resting&&cell>before,"Rest at bunk");Tap(Key.E);Verify(!resting,"Get up");
            feet=InLibrary(-1.966f,0,.61f);Tap(Key.E);await Wait(2);
            Verify(listening&&recorder.Playing,"Tray playback");Tap(Key.E);
            feet=new(-17,Low,46.5f);
            Tap(Key.C);for(int i=0;route!=null&&i<1200;i++)await Wait(1);
            Verify(Near()?.key=="cabin","Cabin shortcut");await Wait(7,"63-arrival");Tap(Key.E);await Wait(6,"57-listen");Verify(listening,"Mira seat");
            Tap(Key.Space);await Wait(2);Verify(recorder.Playing,"Sample");
            Tap(Key.Space);Verify(recorder.StreamPaused,"Pause recording");Tap(Key.Space);
            for(int i=1;i<=4;i++){Tap(Key.Right);Verify(track==i%4&&recorder.Playing,"Select recording");}
            Tap(Key.W);await Wait(24);Verify(Value("cabin")>.9f,"Shade");Tap(Key.W);
            Tap(Key.E);Verify(!listening&&!recorder.Playing,"Stand up");
            await To("helm");Verify(!MiniVisible,"Clear bridge");Tap(Key.E);await Wait(9,"23-course");Verify(seated&&!keyImage.Visible,"Idle chair");
            Tap(Key.Space);Verify(charted,"Course");
            Tap(Key.Right);Tap(Key.W);Tap(Key.W);Tap(Key.W);Tap(Key.Space);
            await Wait(6,"24-listen");Verify(locked&&page==1&&hand.Visible&&keyImage.Visible,"Listen");
            Tap(Key.Right);Tap(Key.Space);Verify(scanned,"Scanner");
            Tap(Key.E);Verify(!seated,"Leave seat");
            KeyEvent(Key.Shift,true);
            await To("archive");Verify(MiniVisible,"Passage map");Tap(Key.M);Verify(!MiniVisible,"Hide passage map");Tap(Key.M);await Wait(5,"50-mini");Tap(Key.E);
            await Wait(8,"128-imprint");Verify(Status("archive")&&hand.Visible&&keyImage.Visible,"Reader gesture");
            await Wait(13);OnFoot();
            Tap(Key.Q);await Wait(6,"129-carriage");Verify(hand.Visible&&!keyImage.Visible,"Carriage gesture");
            Tap(Key.G);Verify(!hand.Visible&&!keyImage.Visible,"Map cancelled gesture");Tap(Key.G);
            Tap(Key.J);Tap(Key.Q);await Wait(6);OnFoot();Tap(Key.J);
            await To("survey");await Wait(6,"38-survey");Verify(feet.Y>2.6f,"Overpass");
            Tap(Key.G);Tap(Key.B);for(int i=0;i<1200&&route!=null;i++)await Wait(1);
            Verify(Near()?.key=="dock","Dock shortcut");await Wait(9,"46-berths");
            Tap(Key.E);await Wait(28,"58-open");Verify(Value("dock")==1,"Open dock");
            Tap(Key.E);await Wait(28);Verify(Value("dock")==0,"Shut dock");
            await To("launch");Tap(Key.E);await Wait(43,"25-launch");Verify(Value("launch")>.4f,"Launch");
            Tap(Key.E);await Wait(51);Verify(Value("launch")==0,"Recall");
            await To("scout");Tap(Key.E);await Wait(46);Verify(Value("scout")>.4f,"Scout");
            Tap(Key.E);await Wait(52);Verify(Value("scout")==0,"Scout recall");
            Tap(Key.B);for(int i=0;i<120&&route!=null;i++)await Wait(1);
            Verify(Near()?.key=="dock","Walk to dock");
            await To("reactor");Tap(Key.E);await Wait(18,"39-inside");Verify(Status("reactor"),"Reactor controls");
            feet=lookup["scrap"].p;yaw=lookup["scrap"].angle;pitch=Dip(lookup["scrap"]);Tap(Key.E);await Wait(25,"72-reclaim");await Wait(27);
            Verify(stock==4,"Recovery cycle");
            feet=lookup["forge"].p;yaw=lookup["forge"].angle;pitch=Dip(lookup["forge"]);Tap(Key.E);await Wait(68);Verify(kits==1,"Fabricated kit");
            feet=lookup["crawler"].p;yaw=lookup["crawler"].angle;pitch=Dip(lookup["crawler"]);
            Tap(Key.Q);await Wait(11);Verify(carriages["crawler"].rail>=.99f&&!Status("crawler"),"Inspect at rest");
            Tap(Key.Tab);await Wait(6);Verify(!keyImage.Visible,"Unexpected manual keyboard");
            Tap(Key.Q);Tap(Key.E);await Wait(41,"73-repair");
            Verify(tenders.Single(t=>t.manual).joint>.99f&&patch>0&&carriages["crawler"].rail<.01f,"Crawler welding");
            await Wait(44);
            Verify(repairs==1&&kits==0,"Crawler cycle");
            Tap(Key.U);await Wait(2);Verify(muted&&induction.VolumeDb<=-80&&bed.VolumeDb<=-80,"Quiet mix");Tap(Key.U);
            feet=lookup["reactor"].p;
            await To("engine");Verify(feet.X< -13,"Return to port");
            KeyEvent(Key.Shift,false);
            Tap(Key.V);await Wait(5);Verify(outside,"Orbit");
            az=pi;Tap(Key.Space);await Wait(14);Verify(Bow>0&&Stern==0,"Live braking");
            Tap(Key.Space);await Wait(12);Verify(!PulseActive,"Stop braking");Tap(Key.V);
            var here=feet;Tap(Key.T);await Wait(29);Verify(outside&&Stern>.96f&&Bow==0,"Drive camera");
            Tap(Key.Space);await Wait(29);Verify(Bow>.96f&&Stern==0,"Brake camera");
            Tap(Key.T);await Wait(2);Verify(!outside&&!thrustView&&feet==here,"Drive return");
            Tap(Key.R);var original=feet;Tap(Key.P);await Wait(29,"106-braking-test");
            Verify(!outside&&seated&&driveDesk&&Bow>.99f,"Through the canopy");
            var forwardView=camera.GlobalTransform;
            var forwardFov=camera.Fov;
            Tap(Key.Space);await Wait(31,"107-stern-test");
            Verify(!outside&&seated&&driveDesk&&Stern>.99f&&Bow==0,"Stern ignition at helm");
            Verify(camera.GlobalTransform.IsEqualApprox(forwardView)&&Mathf.IsEqualApprox(camera.Fov,forwardFov),
                "View moved during bank switch");
            Verify(FindChildren("*","Camera3D",true,false).Count==1,"Unexpected extra camera");
            Tap(Key.Enter);Tap(Key.Space);await Wait(19,"108-manual");
            Verify(manualDrive&&Stern>.5f&&Bow==0,"Fire mains from bridge");
            Tap(Key.Space);await Wait(13);Tap(Key.Right);Tap(Key.Space);await Wait(17);
            Verify(Bow>.5f&&Stern==0,"Manual brake");
            Tap(Key.P);await Wait(3);
            Verify(!driveDesk&&!PulseActive&&!seated&&feet==original,"Exit drive controls");
            Tap(Key.P);Tap(Key.E);await Wait(2);
            Verify(!seated&&driveDesk,"Walk around during test");
            KeyEvent(Key.S,true);await Wait(10);KeyEvent(Key.S,false);
            Verify(feet.Z>7.35f&&driveDesk,"Walk on bridge");
            feet=new(0,0,15.725f);KeyEvent(Key.S,true);await Wait(8);KeyEvent(Key.S,false);
            Verify(!driveDesk&&feet.Z>16,"Automatic cutoff at collar");
            GD.Print("PASS unobstructed helm, fixed field of view, both banks, manual ignition, walking and cutoff");
            Tap(Key.R);Tap(Key.N);Tap(Key.F2);Tap(Key.Escape);await Wait(3);
            Verify(paused&&dark&&economy&&feet.Z<14,"Pause");
            GD.Print("PASS pod, minimap, manual doorway, quiet steps, bunk, tray, recycler, forge, crawler, voice samples, shade, hangar doors, map, takeover, chair, course, Listen, scans, archive, overpass, dock shortcuts, both launches and recalls, reactor, bypass, idle cockpit, sleeve gesture, orbit, stern, braking and return, pause");Close();
        }catch(Exception e){GD.PrintErr(e);Close(1);}
    }
}
