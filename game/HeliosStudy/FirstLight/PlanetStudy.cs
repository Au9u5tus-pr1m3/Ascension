public partial class Helios {
    // km, 10^24 kg, sidereal rotation days and orbital years, respectively.
    // Sources, model credits and display conventions are in ChartSources.md.
    readonly record struct Physical(double Radius,double Mass,double Day,double Year);
    static readonly Physical[] physical={
        new(2439.4,.330103,58.6462,.2408467), new(6051.8,4.86731,-243.018,.61519726),
        new(6371.0084,5.97217,.99726968,1.0000174), new(3389.5,.641691,1.02595676,1.8808476),
        new(69911,1898.125,.41354,11.862615), new(58232,568.317,.44401,29.447498),
        new(25362,86.8099,-.71833,84.016846), new(24622,102.4092,.67125,164.79132)
    };
    const int SunStudy=8,RadiusStudy=9,GateStudy=10;
    const uint CloseLayer=1u<<17;
    readonly Dictionary<int,Node3D> chartModels=new();
    Node3D study;
    int studyId,studyGate;
    float magnification,zoomGoal,longitude,latitude,initialRadius;
    P studyOrigin,studyOffset,panGoal;
    V studyCentre;
    float symbolScale;
    float unavailable;
    bool Studying=>study!=null;
    bool StudyHost=>Studying&&studyId==RadiusStudy;
    string WorldName=>Entries[skyChoice].Planets[worldChoice];
    float StudyLimit=>studyId switch{RadiusStudy=>2,GateStudy=>2,5=>5,_=>4};
    float StudyRadius=>studyId switch{5=>187,GateStudy=>240,RadiusStudy=>225,_=>277};
    float ProjectionPixels{
        get{
            var size=GetViewport().GetVisibleRect().Size;
            return size.Y*.5f/Min(size.X/1600,size.Y/900)/Tan(Mathf.DegToRad(camera.Fov)*.5f);
        }
    }
    void NoData(){unavailable=2.25f;}
    Node3D ChartModel(int id){
        if(chartModels.TryGetValue(id,out var ready))return ready;
        var root=new Node3D{Visible=false};
        try{
            if(id==GateStudy){
                var glass=ShaderAt("FirstLight/threshold");
                glass.SetShaderParameter("noise_map",dust);
                Model(new QuadMesh{Size=P.One*2.74f},glass,root).Layers=CloseLayer;
            }else if(id==RadiusStudy){
                var grid=ShaderAt("FirstLight/globe");grid.SetShaderParameter("body",id);
                Model(new SphereMesh{Radius=1,Height=2,RadialSegments=128,Rings=80},grid,root).Layers=CloseLayer;
            }else{
                string key=id==SunStudy?"sun":planets[id].ToLowerInvariant();
                string path=System.IO.Path.Combine(MissionRoot,key+".glb");
                // Import the original mesh and UVs. Several NASA textures use
                // a cube net and cannot be wrapped on a latitude/longitude ball.
                using var doc=new GltfDocument();
                using var state=new GltfState();
                if(!System.IO.File.Exists(path)||doc.AppendFromFile(path,state)!=Error.Ok)
                    throw new Exception("Missing model for "+key);
                var model=doc.GenerateScene(state);
                if(model==null)throw new Exception("Empty model for "+key);
                root.AddChild(model);
                int parts=0;
                void Shade(Node node){
                    if(node is MeshInstance3D mi){
                        bool ring=id==5&&mi.Mesh.GetAabb().Size.Y<1;
                        var mat=mi.GetActiveMaterial(0) as BaseMaterial3D;
                        var tex=id==SunStudy?mat?.EmissionTexture:mat?.AlbedoTexture;
                        if(tex==null)throw new Exception("No texture for "+key);
                        var shader=ShaderAt(ring?"FirstLight/rings":"FirstLight/globe");
                        shader.SetShaderParameter(ring?"ring_map":"surface_image",tex);
                        if(!ring)shader.SetShaderParameter("body",id);
                        mi.MaterialOverride=shader;mi.Layers=CloseLayer;
                        mi.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                        parts++;
                    }
                    foreach(var child in node.GetChildren())Shade(child);
                }
                Shade(model);
                if(parts==0)throw new Exception("No renderable mesh for "+key);
                // Each published model has a 500-unit equatorial radius.
                ((Node3D)model).Scale/=500;
            }
            cosmos.AddChild(root);
            chartModels.Add(id,root);
            return root;
        }catch(Exception e){
            root.Free();GD.PushWarning(e.Message);return null;
        }
    }
    void CloseStudy(){
        if(Studying)study.Visible=false;
        study=null;zoomGoal=magnification=unavailable=0;
        studyOffset=panGoal=P.Zero;
    }
    void BeginStudy(int id,P at,float radius,float steps,int gate=0){
        var node=ChartModel(id);
        if(node==null){NoData();return;}
        CloseStudy();
        study=node;studyId=id;studyGate=gate;study.Visible=true;
        studyOrigin=wheelOrigin=at;initialRadius=Math.Clamp(radius,2,StudyRadius);
        tracing=false;
        // A close view keeps the map's viewing direction and the selected
        // object's 3D centre. Only a remote host uses a proxy at map depth.
        V origin=id switch{
            SunStudy=>solOrigin,GateStudy=>mouths[gate-ep.First].Position,
            RadiusStudy=>arkCentre,_=>planets3D[id].Position
        };
        var xy=at-new P(800,450);
        float depth=Max(.5f,(camera.Position-origin).Dot(camera.Basis.Z));
        studyCentre=camera.Position+camera.Basis*new V(xy.X/ProjectionPixels,-xy.Y/ProjectionPixels,-1)*depth;
        symbolScale=depth*initialRadius/ProjectionPixels;
        if(id<SunStudy)planets3D[id].Visible=false;
        else if(id==SunStudy)star3D.Visible=lattice.Visible=false;
        else if(id==GateStudy)mouths[gate-ep.First].Visible=false;
        longitude=id==4?-.52f:0;latitude=id==5?.37f:id==GateStudy?0:.12f;
        goalLevel=chartLevel;holdCourse=false;confirm=0;
        inspectBody=id==RadiusStudy;
        zoomGoal=Math.Clamp(steps,1,StudyLimit);
    }
    void ZoomWorld(int index,int world,P at,float steps){
        var item=catalogue.Local[index];
        if(!item.Located||world<0||world>=item.Planets.Length||
           !catalogue.Worlds.TryGetValue(item.Planets[world],out var data)||data.radius_e is not >0){
            NoData();return;
        }
        if(!inspectBody||scaleIndex!=1||skyChoice!=index)Inspect(1,index);
        worldChoice=world;
        BeginStudy(RadiusStudy,at,4,steps);
    }
    void ShiftStudy(float steps,P cursor){
        if(steps>0&&zoomGoal>=StudyLimit){NoData();return;}
        float next=Math.Clamp(zoomGoal+steps,0,StudyLimit);
        float factor=Pow(1.48f,Max(0,next-1)-Max(0,zoomGoal-1));
        // First frame the entire globe, then preserve the point on the
        // visible hemisphere beneath the pointer while moving closer.
        if(next<=1)panGoal=P.Zero;
        else{
            P anchor=(cursor-mapCentre-panGoal).LimitLength(StudyRadius*Pow(1.48f,Max(0,zoomGoal-1))*.91f);
            panGoal=(panGoal+anchor*(1-factor)).LimitLength(StudyRadius*(Pow(1.48f,next-1)-1));
        }
        zoomGoal=next;unavailable=0;
    }
    void MoveStudy(float dt){
        float ease=1-Exp(-dt*9);
        magnification=Mathf.MoveToward(magnification,zoomGoal,Min(dt*3.65f,Abs(zoomGoal-magnification)*ease+.0004f));
        studyOffset=studyOffset.Lerp(panGoal,ease);
        if(magnification==0&&zoomGoal==0)CloseStudy();
    }
    void ViewStudy(){
        float blend=Smooth(magnification);
        float r=Mathf.Lerp(initialRadius,StudyRadius,blend)*Pow(1.48f,Max(0,magnification-1));
        var focus=studyOrigin.Lerp(mapCentre,blend)+studyOffset;
        float f=ProjectionPixels;
        float units=studyId==RadiusStudy?Mathf.Lerp(symbolScale,(float)catalogue.Worlds[WorldName].radius_e,blend):symbolScale;
        // Use perspective, solving the angular radius of a sphere for distance.
        float distance=units*(studyId==GateStudy?f/r:Sqrt(1+f*f/(r*r)));
        camera.Near=units*.002f;camera.Far=Max(18000,distance*2);
        camera.CullMask=CloseLayer|(blend<.34f?Diorama:0u);
        var offset=focus-new P(800,450);
        camera.Transform=new T(EyeBasis,studyCentre+EyeBasis*new V(-offset.X*distance/f,offset.Y*distance/f,distance));
        Basis attitude=rz(studyId==5?-.28f:0)*rx(latitude)*ry(longitude);
        study.Transform=new T((EyeBasis*attitude).Scaled(V.One*units),studyCentre);
        camera.ResetPhysicsInterpolation();
    }
    void StudyPanel(){
        bool isSun=studyId==SunStudy,gate=studyId==GateStudy;
        string title=gate?$"Gate {studyGate:00}":StudyHost?WorldName:isSun?"Sol":planets[studyId];
        string source=gate?"ATLAS    /    ENTROPY GATE":StudyHost?"NASA EXOPLANET ARCHIVE    /    RADIUS MODEL":"NASA SCIENCE    /    3D MODEL";
        TxtNav(source,55,134,15,SteelBlue);
        TxtNav(title,53,183,38,Paper,false,495);
        TxtNav(gate?"APERTURE":StudyHost?"PLANETARY RECORD":"PHYSICAL PARAMETERS",1189,143,16,Gold);
        TxtNav(title,1186,199,33,Paper,false,367);
        Bar(1189,227,365,1,ruleInk);
        void Field(int row,string key,string value){
            TxtNav(key,1189,267+row*52,15,dimInk);
            TxtNav(value,1351,267+row*52,18,Paper,true,207);
        }
        string note,credit;
        if(gate){
            var g=ep.Read(studyGate);
            Field(0,"DIAMETER","~1,000 km");Field(1,"RANGE",$"{g.Range:N1} AU");
            Field(2,"BEARING",$"{g.Azimuth:N1}°");Field(3,"REMAINING",$"{g.Left:N2} years");
            note="Atlas simulation";credit="MA1    /    GATE TELEMETRY";
        }else if(StudyHost){
            var entry=Entries[skyChoice];var data=catalogue.Worlds[WorldName];
            Field(0,"HOST",entry.Name);
            Field(1,"RADIUS",$"{data.radius_e:0.###} Earth");
            Field(2,"MASS",data.mass_e is double m?$"{m:N2} Earth":"Unknown");
            Field(3,"EQUIL. TEMP.",data.eq_temp_k is double k?$"{k:N0} K":"Unknown");
            Field(4,"DISCOVERY",data.disc_year?.ToString()??"Unknown");
            Field(5,"WORLD",$"{worldChoice+1} / {entry.Planets.Length}    "+(pad?"D-pad":"W S"));
            note="Size only. No surface imagery.";credit="NASA EXOPLANET ARCHIVE";
            // Comparison circles share one scale, independent of the camera.
            float ratio=(float)data.radius_e.Value,a=35/Max(1,ratio);
            Loop(new P(108,673),a,SteelBlue,2);Loop(new P(247,673),a*ratio,Gold,2);
            TxtNav("Earth",85,729,15,SteelBlue);TxtNav(WorldName,182,729,15,Gold,true,238);
        }else if(isSun){
            Field(0,"CLASS","Star");Field(1,"RADIUS",$"{SunKm:N0} km");
            note="Solar archive before enclosure";credit="NASA SCIENCE    /    SOL";
        }else{
            var p=physical[studyId];
            Field(0,"MEAN RADIUS",$"{p.Radius:N1} km");Field(1,"MASS",$"{p.Mass:0.####} × 10²⁴ kg");
            Field(2,"ROTATION",$"{Abs((float)p.Day)*24:N2} h");
            Field(3,"DIRECTION",p.Day<0?"Retrograde":"Prograde");
            Field(4,"ORBIT",$"{p.Year:0.####} years");
            Field(5,"SEMI-MAJOR AXIS",$"{elements[studyId].a:0.###} AU");
            note=studyId==2?"Drained Earth • simulated tint":"Archival planetary model";
            credit="NASA SCIENCE    /    JPL SSD";
        }
        Bar(1189,566,365,1,ruleInk);
        TxtNav(credit,1189,606,15,SteelBlue);
        TxtNav(note,1189,649,19,Paper,false,364);
        ButtonNav((pad?"B":"ESC")+"    /    RETURN TO CHART");
        for(int i=0;i<StudyLimit;i++)Bar(55+i*47,781,40,3,zoomGoal>i?Gold:ruleInk);
    }
}
