public partial class Helios {
    readonly string[] planets={"Mercury","Venus","Earth","Mars","Jupiter","Saturn","Uranus","Neptune"};
    readonly Color[] tint=new[]{"b0a99f","deaa70","ab6f4e","dd8059","e0af8a","efd8a4","95c9df","729bf8"}.Select(c=>new Color(c)).ToArray();
    readonly MeshInstance3D[] planets3D=new MeshInstance3D[8],tracks=new MeshInstance3D[8],mouths=new MeshInstance3D[3];
    MeshInstance3D star3D,trackShip;
    Node3D lattice,parking,iceRings;
    Env skyEnvironment;
    uint normalMask;
    readonly V arkCentre=new(0,0,74);
    static readonly Basis Tilt=rz(.215f)*rx(.135f)*ry(-.35f);
    static V SystemPoint(V p)=>Tilt*(p.Normalized()*(30*Pow(p.Length()/30,.51f)));
    static V GateSite(Intercept g)=>new(14.7f*Log(1+(float)g.Ahead/16),.162f*(float)g.North,.162f*(float)g.West);
    void BuildDiorama(){
        if(cosmos!=null)return;
        normalMask=camera.CullMask;
        cosmos=new Node3D{Name="Observable volume",Visible=false};AddChild(cosmos);
        var sky=ShaderAt("sky");sky.SetShaderParameter("static_map",dust);sky.SetShaderParameter("solar_system",false);
        skyEnvironment=new Env{BackgroundMode=Env.BGMode.Sky,Sky=new Sky{SkyMaterial=sky},
            AmbientLightSource=Env.AmbientSource.Color,AmbientLightColor=new Color("9db1d3"),AmbientLightEnergy=.63f,
            TonemapMode=Env.ToneMapper.Aces,TonemapExposure=1.16f,TonemapWhite=6,
            GlowEnabled=true,GlowBloom=.02f,GlowIntensity=.68f,GlowHdrThreshold=.93f};
        var ball=new SphereMesh{Radius=1,Height=2,RadialSegments=96,Rings=54};
        for(int i=0;i<8;i++){
            int j=i;
            tracks[i]=Curve3D(320,t=>SystemPoint(Ellipse(j,t*Tau)),i==7?new("86c4f8b9"):new Color("6088b893"));
            Material skin=i==7?neptune:new StandardMaterial3D{AlbedoColor=tint[i],Roughness=.85f};
            planets3D[i]=Model(ball,skin);
            if(i==5)for(int b=0;b<4;b++){
                float r=1.31f+b*.131f;
                Curve3D(90,t=>rz(-.4f)*ry(t*Tau)*X*r,new("f2d1a6be"),planets3D[i]);
            }
        }
        star3D=Model(ball,Ink3D(new Color("ffda93"),7));
        lattice=new Node3D();cosmos.AddChild(lattice);
        for(int i=0;i<14;i++){
            float a=pi*i/14;
            Curve3D(100,t=>ry(a)*(X*Cos(t*Tau)+Y*Sin(t*Tau)),new("ffbb6088"),lattice);
        }
        for(int i=-6;i<=6;i++){
            float h=i*.144f;
            Curve3D(100,t=>Y*h+ry(t*Tau)*X*Sqrt(1-h*h),new("ffb26291"),lattice);
        }
        iceRings=new Node3D();cosmos.AddChild(iceRings);
        // Mean radii in km, from NASA's Neptunian Rings Fact Sheet.
        // Enhanced opacity and width in the chart make the faint rings legible.
        foreach(float km in new[]{41900,53200,53900,54800,55700,56500,57200,62933}){
            float ratio=km/NeptuneKm;
            Color ink=km==62933?new("a9dbffbc"):km is 41900 or 53200 or 57200?new("a1d2ef78"):new("9ac6e034");
            Curve3D(256,t=>rz(-.48f)*ry(t*Tau)*X*ratio,ink,iceRings);
        }
        var lens=ShaderAt("FirstLight/threshold");lens.SetShaderParameter("noise_map",dust);
        for(int i=0;i<3;i++)mouths[i]=Model(new QuadMesh{Size=P.One*2.74f},lens);
        parking=new Node3D();cosmos.AddChild(parking);
        var frame=new Basis(new Quaternion(X,IceGiant.Normalized()));
        Curve3D(232,t=>frame*ry(t*Tau)*X,new("96c9f99c"),parking);
        trackShip=Curve3D(1,t=>Z*t,Gold);
        BuildVolumes();
    }
    V ShipAnchor(){
        if(!InFlight)return SystemPoint(LocationAU(7,ep.E.Epoch+ep.Year));
        return SystemPoint(LocationAU(7,ep.E.Epoch+leftHome)).Lerp(GateSite(ep.Read(flightGate,Remaining)),(float)(Flown/TrackLength));
    }
    void PlaceSystem(V ship){
        float level=chartLevel;
        bool solar=level<2.95f;
        float bodyScale=Smooth((level+2.75f)*1.04f);
        float real=ParkKm/(float)AuKm*mapScale;
        float local=1-Smooth((level+.09f)/1.64f);
        float compressed=viewDepth*(.014f+.135f*local);
        // Blend into a planetary symbol over the otherwise empty interval
        // between the parking orbit and the first visible heliocentric arcs.
        float projected=Min(Sqrt(real*real+compressed*compressed),viewDepth*5.1f);
        V offset=IceGiant.Normalized()*projected;
        // The system floats relative to the ship. Subtract before scaling
        // so the kilometre-scale parking orbit stays stable at hull zoom.
        V Anchor(V p)=>fleetPoint+(p-ship)*mapScale+(InFlight?V.Zero:offset);
        solOrigin=Anchor(V.Zero);
        for(int i=0;i<8;i++){
            var planet=planets3D[i];var rail=tracks[i];
            rail.Visible=solar&&level>-.56f&&level<2.69f;
            if(rail.Visible){rail.Position=solOrigin;rail.Scale=V.One*mapScale;}
            planet.Visible=solar&&(i==7||level>-.61f);
            if(!planet.Visible)continue;
            V p=Anchor(SystemPoint(LocationAU(i,ep.E.Epoch+ep.Year)));
            planet.Position=p;
            float r=i==7&&!InFlight?offset.Length()*NeptuneKm/ParkKm:0;
            float badge=i switch{<4=>.0048f,4=>.013f,5=>.011f,6=>.009f,_=>.0145f};
            float radius=Max(r,Min((i==7?2.8f:i<4?.47f:1.1f)*mapScale,
                badge*viewDepth*(i==7?1:.32f+.68f*bodyScale)));
            planet.Scale=V.One*Max(.002f,radius);
        }
        iceRings.Visible=!InFlight&&level is >-2.72f and <.98f;
        if(iceRings.Visible){iceRings.Position=fleetPoint+offset;iceRings.Scale=planets3D[7].Scale;}
        parking.Visible=!InFlight&&level> -2.9f&&level<.92f;
        if(parking.Visible){parking.Position=fleetPoint+offset;parking.Scale=V.One*offset.Length();}
        star3D.Visible=solar&&level>-.64f;
        lattice.Visible=star3D.Visible&&level<2.48f;
        if(star3D.Visible){
            star3D.Position=lattice.Position=solOrigin;
            float r=Min(1.46f*mapScale,Max(.18f*mapScale,.012f*viewDepth));
            star3D.Scale=V.One*r;lattice.Scale=V.One*Max(r*1.87f,1.1f*mapScale);
        }
        trackShip.Visible=false;
        for(int i=0;i<3;i++){
            var gate=ep.Read(ep.First+i);var lens=mouths[i];
            bool active=gate.Number==LiveGate;
            lens.Visible=level>-.42f&&level<3.54f;
            if(!lens.Visible)continue;
            var p=Anchor(GateSite(gate));lens.Position=p;
            float angle=Atan2(gate.West==0?0:(float)gate.West,200f);
            lens.Basis=ry(angle*.42f)*rx(-.24f);
            lens.Scale=V.One*Min((active?4.6f:3.85f)*mapScale,.047f*viewDepth);
            if(active&&leg is Transit.Window or Transit.Outbound){
                V start=Anchor(SystemPoint(LocationAU(7,ep.E.Epoch+(InFlight?leftHome:ep.Year))));
                V end=Anchor(GateSite(ep.Read(gate.Number,InFlight?Remaining:gate.Duration)));
                trackShip.Visible=true;
                trackShip.Transform=new T(new Basis(new Quaternion(Z,(end-start).Normalized())).Scaled(V.One*(end-start).Length()),start);
            }
        }
    }
}
