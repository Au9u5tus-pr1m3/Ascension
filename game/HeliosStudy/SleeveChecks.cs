public partial class Helios {
    void CheckNoah(){
        if(rig.GetBoneCount()!=61||library.Count!=22||skinParts.Length!=12||
           library.Values.Any(c=>c.Rot.Count<40||c.hip<0))throw new Exception("Incomplete Aster rig");
        int pathsTested=0;
        const float dt=1f/60;
        // Test both offsets through a complete orbit on each floor segment,
        // independently of the current direction or the player's frame rate.
        foreach(var lane in paths){
            feet=lane.A.Lerp(lane.B,.5f);
            if(!FloorAt(ref feet))continue;
            foreach(int s in sides){
                swap=s;
                for(int k=0;k<12;k++){
                    yaw=k*pi/6;pitch=.56f*Sin(k*1.57f);
                    ResetBoom();ShoulderCamera(dt);
                    V witness=feet;
                    for(int j=1;j<=39;j++){
                        V pt=feet.Lerp(camera.Position,j/39f);pt.Y=witness.Y;
                        if(!pt.IsFinite()||!FloorAt(ref pt))throw new Exception($"Lens left deck {feet} -> {pt} / {camera.Position}");
                        witness=pt;
                    }
                    if(camera.Position.Y<witness.Y+.12f)throw new Exception($"Lens height {feet} -> {witness}");
                    pathsTested++;
                }
            }
        }
        if(pathsTested<5000)throw new Exception("Camera coverage");
        GD.Print($"PASS {pathsTested} shoulder sweeps");
        MarkStart(new(0,0,13.1f),0,-.12f,2.914f);
        HashSet<string> played=new();
        void WalkFrames(V wish,float speed,int frames){
            for(int i=0;i<frames;i++){
                DriveBody(wish,speed,dt);Embody(dt);View(dt);
                CheckBoneTransforms(i);
                played.Add(currentTake);
                if(landing!=null)played.Add(landing);
                foreach(var leg in legs){
                    var ankle=Joint(leg.c).Origin;
                    if(!ankle.IsFinite()||ankle.DistanceTo(leg.target)>.063f)
                        throw new Exception($"Foot contact error {feet} / {currentTake}  {ankle.DistanceTo(leg.target)}");
                }
                V check=feet;
                if(!FloorAt(ref check))throw new Exception("Body left deck");
            }
        }
        WalkFrames(V.Zero,0,450);WalkFrames(-Z,.63f,80);WalkFrames(-Z,1.34f,280);
        WalkFrames(V.Zero,0,25);WalkFrames(Z,1.34f,162);
        WalkFrames(Z,1.68f,75);WalkFrames(Z,3.34f,49);
        // Change the lead foot and the direction of the pivot. Exercise both
        // mirrored versions of each recorded stair entry and exit.
        MarkStart(new(0,0,13.1f),0,-.12f,2.914f);
        phase=.5f;
        WalkFrames(-Z,.63f,80);WalkFrames(-Z,1.34f,280);
        WalkFrames(V.Zero,0,25);WalkFrames(Z,1.34f,162);
        MarkStart(new(0,0,11),0,-.13f,2.91f);
        WalkFrames(new V(-.052f,0,.99865f),1.334f,34);
        MarkStart(new(-Gallery-.621f,Low,55.44f),pi,0,2.73f);
        WalkFrames((Z-X*.19f).Normalized(),1.19f,95);
        if(arms.Max(a=>a.rail)<.85f)throw new Exception("Missing rail response");
        MarkStart(new(0,0,19),-pi/2,0,2.72f);
        WalkFrames(X,1.36f,89);
        if(pressWall<.81f||feet.X>.64f)throw new Exception("Wall stop");
        float near=boom;
        yaw=0;WalkFrames(V.Zero,0,90);
        if(boom<near+.31f)throw new Exception($"Boom did not return {near} to {boom} at {feet}");
        foreach(string name in library.Keys)
            if(!played.Contains(name))throw new Exception("Unreached "+name+" "+string.Join(",",played));
        GD.Print("PASS rail, panel stop, return spring, leg reach and "+string.Join(", ",played));
        Reset();Embody(dt);View(dt);
        following=android.Visible=false;
    }
}
