public partial class Helios {
    // JPL physical parameters and J2000 elements. Fixed ellipses are a model
    // for a fictional epoch well beyond DE441, not a Horizons ephemeris.
    const double AuKm=149597870.7,SunKm=695700;
    const float NeptuneKm=24622,ParkKm=31450,OrbRadius=2462.2f;
    const float CollectorAU=.18f; // Lumen's fiction, entirely inside Mercury's orbit
    static readonly V SolDirection=new V(-.296f,.066f,-1).Normalized();
    static readonly V IceGiant=new V(.679f,-.64f,-.352f).Normalized()*(OrbRadius*ParkKm/NeptuneKm);
    static readonly V FarWorld=new(1190,0,-5750);
    static readonly (double a,double e,double inc,double lon,double peri,double node)[] elements={
        (.38709927,.20563593,7.00497902,252.25032350,77.45779628,48.33076593),
        (.72333566,.00677672,3.39467605,181.97909950,131.60246718,76.67984255),
        (1.00000261,.01671123,-.00001531,100.46457166,102.93768193,0),
        (1.52371034,.09339410,1.84969142,-4.55343205,-23.94362959,49.55953891),
        (5.202887,.04838624,1.30439695,34.39644051,14.72847983,100.47390909),
        (9.53667594,.05386179,2.48599187,49.95424423,92.59887831,113.66242448),
        (19.18916464,.04725744,.77263783,313.23810451,170.95427630,74.01692503),
        (30.06992276,.00859048,1.77004347,-55.12002969,44.96476227,131.78422574)
    };
    static V Ellipse(int i,double eccentric){
        var el=elements[i];const double rad=Math.PI/180;
        var p=new V((float)(el.a*(Math.Cos(eccentric)-el.e)),0,
            (float)(-el.a*Math.Sqrt(1-el.e*el.e)*Math.Sin(eccentric)));
        return ry((float)(el.node*rad))*rx((float)(el.inc*rad))*ry((float)((el.peri-el.node)*rad))*p;
    }
    static V LocationAU(int i,double year){
        var el=elements[i];
        double mean=Math.IEEERemainder((el.lon-el.peri)*Math.PI/180+
            Math.Tau*(year-2000)/Math.Pow(el.a,1.5),Math.Tau);
        double anomaly=mean;
        for(int n=0;n<7;n++)anomaly-=(anomaly-el.e*Math.Sin(anomaly)-mean)/(1-el.e*Math.Cos(anomaly));
        return Ellipse(i,anomaly);
    }
    double HomeRange=>LocationAU(7,ep==null?202060:ep.E.Epoch+ep.Year).Length();
    float SolarAngle=>(float)Math.Asin(SunKm/(HomeRange*AuKm));
    float LatticeAngle=>(float)Math.Asin(CollectorAU/HomeRange);
    ShaderMaterial solarSky;
    bool sunPresent=true,scope;
    float savedYaw,savedPitch;
    void Optics(bool on){
        if(scope==on)return;
        scope=on;
        if(on){
            savedYaw=yaw;savedPitch=pitch;
            yaw=Atan2(-SolDirection.X,-SolDirection.Z);pitch=Asin(SolDirection.Y);
            solarSky.SetShaderParameter("disk_radius",SolarAngle);
            solarSky.SetShaderParameter("shell_radius",LatticeAngle);
        }else{yaw=savedYaw;pitch=savedPitch;}
        solarSky.SetShaderParameter("filtered",on);
        Ping();
    }
    void DrawScope(){
        var mid=new P(800,450);
        float radius=450*Tan(LatticeAngle)/Tan(Mathf.DegToRad(1.38f)*.5f);
        Loop(mid,radius+34,new Color("9fcadc62"));
        for(int j=0;j<120;j++){
            var dir=P.Right.Rotated(Tau*j/120);
            TraceLine(mid+dir*(radius+34),mid+dir*(radius+(j%5==0?46:38)),j%5==0?SteelBlue:dimInk);
        }
        Bar(45,48,407,143,panelBG);
        TxtNav("ATLAS    /    SOLAR FILTER",68,85,16,Gold);
        TxtNav("Dyson lattice",66,132,33,Paper,false);
        TxtNav($"SOL   {HomeRange:0.00} AU    /    {SolarAngle*2*206264.806:0.0}″",68,167,17,SteelBlue);
        TxtNav("FOV  1.38°     /     OPTICAL",1250,85,17,SteelBlue);
        Bar(417,782,766,81,panelBG);
        TxtNav("The collectors surround the Sun inside Mercury’s orbit.",450,814,21,Paper,false);
        TxtNav((pad?"A":"E")+"    "+(tutorial&&!sawSol?"Continue to fleet registration":"Return to bridge"),450,845,17,Gold);
    }
}
