public partial class Helios{
    Node3D portal;
    MeshInstance3D orbitPlanet;
    ShaderMaterial aperture,neptune;
    bool PortalView=>leg is Transit.Approach or Transit.Crossing or Transit.Returning or Transit.Remote;
    float Crossing=>Sat(passage/(float)ep.E.CrossingSeconds);
    const float GateStandOff=1550;
    MeshInstance3D slipField;
    ShaderMaterial slip;
    bool CrossingGate=>leg is Transit.Crossing or Transit.Returning;
    float JumpLens=>Smooth((Crossing-.13f)/.4f)*(1-Smooth((Crossing-.71f)/.29f));
    float ExitBurn=>leg is Transit.Crossing or Transit.Returning?Smooth(Crossing*4)*(1-Smooth((Crossing-.59f)*3.5f)):0;
    void MakePortal(){
        transitSound=new AudioStreamPlayer{VolumeDb=-80,Stream=Foley(TextureSound.Transit,(float)ep.E.CrossingSeconds)};
        AddChild(transitSound);
        slip=ShaderAt("FirstLight/slip");
        slip.RenderPriority=12;
        slip.SetShaderParameter("noise_map",dust);
        slipField=new MeshInstance3D{Visible=false,Name="Transit light cone",Mesh=new QuadMesh{Size=P.One*2},
            MaterialOverride=slip,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        AddChild(slipField);
        portal=new Node3D{Name="MA1",Visible=false};AddChild(portal);
        // A lens in the star field. The surrounding 185 km of the field
        // on either side contain only the falloff of the caustic.
        aperture=ShaderAt("FirstLight/threshold");aperture.SetShaderParameter("noise_map",dust);
        portal.AddChild(new MeshInstance3D{Mesh=new QuadMesh{Size=P.One*1370},MaterialOverride=aperture,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});

    }
    void PositionPortal(){
        if(portal==null)return;
        slipField.Visible=CrossingGate&&!chartOpen;
        if(slipField.Visible){
            slipField.Transform=camera.Transform*new T(Basis.Identity,-Z*3);
            slip.SetShaderParameter("phase",Crossing);
            slip.SetShaderParameter("recall",leg==Transit.Returning);
        }
        if(chartOpen){orbitPlanet.Visible=portal.Visible=false;return;}
        if(InFlight||leg==Transit.Approach){CruiseSky();return;}
        bool scene=PortalView,home=!scene||(leg==Transit.Returning&&Crossing>.78f);
        bool far=leg==Transit.Remote||leg==Transit.Crossing&&Crossing>.78f;
        portal.Visible=scene&&!home&&!far;
        orbitPlanet.Visible=home||far;
        orbitPlanet.MaterialOverride=far?worldMap:neptune;
        if(far){
            float exit=leg==Transit.Remote?1:Smooth((Crossing-.793f)/.207f);
            orbitPlanet.Position=camera.Position+new V(70,-145,-7600).Lerp(FarWorld,exit);
            orbitPlanet.Scale=V.One*(Mathf.Lerp(1420,1930,exit)/OrbRadius);
            if(leg==Transit.Remote)UpdateLanders();
        }else{
            orbitPlanet.Position=camera.Position+IceGiant;
            orbitPlanet.Scale=V.One;
        }
        bool inSol=home||leg==Transit.Crossing&&Crossing<.46f;
        if(sunPresent!=inSol){
            if(home)RestoreHomeSky();
            sunPresent=inSol;solarSky.SetShaderParameter("solar_system",inSol);
        }
        if(portal.Visible){
            portal.Scale=V.One;
            float u=Pow(Sat(Crossing/.49f),2.65f);
            float z=Mathf.Lerp(GateStandOff,114,u);
            portal.Position=new V((1-u)*-72,1.6f+(1-u)*160,-z);
            portal.Rotation=new V(-.041f,.21f*(1-u),.258f);
            aperture.SetShaderParameter("contact",u);
        }
    }
    void DrawPortal(){
        if(leg is Transit.Crossing or Transit.Returning){
            float flare=1-Smooth(Abs(Crossing-.802f)/.029f);
            if(flare>0)Bar(-2400,-800,6400,2900,new Color(.84f,.936f,1,flare));
            if(Crossing<.16f)TxtNav(leg==Transit.Crossing?"MA1     /     TRANSIT":"RECALL     /     NEPTUNE",72,128,18,Gold);
            return;
        }
        if(leg==Transit.Remote){DrawSurvey();return;}
        Bar(45,52,676,122,new("050913cd"));
        TxtNav("MA1    /    ~1,000 KM ACROSS",70,88,16,SteelBlue);
        TxtNav($"Entropy Gate {flightGate:00}",67,144,39,Paper,false);
        string labels=pad?"A    Cross     B    Return":"Space    Cross the gate      Esc    Return";
        if(tutorial)labels=(pad?"A":"Space")+"   Cross Gate 04     /     "+FleetTitle+"   •   First survey";
        Bar(406,793,788,57,panelBG);
        TxtNav(labels,459,828,18,Gold);
        TxtNav($"{ep.E.Epoch+ep.Year:N3} CE    /    "+SolText(),1033,70,16,Paper);
        if(newsAge>0)TxtNav(news,72,207,18,Gold);
    }
}
