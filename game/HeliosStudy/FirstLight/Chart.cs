public partial class Helios {
    Texture2D halo;
    readonly P mapCentre=new(572,451);
    P chartShift;
    readonly Color dimInk=new("8298ae"),panelBG=new("080f19f6"),ruleInk=new("2a3b4e"),dotBlue=new("a9d9ff");
    void ChartResources(){
        var pixels=new byte[64*64*4];
        for(int i=0;i<4096;i++){
            float r=new P(i%64-31.5f,i/64-31.5f).Length()/32;
            pixels[4*i]=pixels[4*i+1]=pixels[4*i+2]=255;
            pixels[4*i+3]=(byte)(255*Sat(Exp(-r*r*6)*.36f+.64f*Exp(-r*10)));
        }
        using var img=Image.CreateFromData(64,64,false,Image.Format.Rgba8,pixels);
        halo=ImageTexture.CreateFromImage(img);
        ReadVisits();
    }
    void TxtNav(string text,float x,float y,int font,Color ink,bool mono=true,float width=0){
        var type=mono?code:ui;
        if(width>0)while(font>12&&type.GetStringSize(text,HorizontalAlignment.Left,-1,font).X>width)font--;
        overlay.DrawString(type,new P(x,y),text,HorizontalAlignment.Left,width>0?width:-1,font,ink);
    }
    void Bar(float x,float y,float w,float h,Color col)=>overlay.DrawRect(new Rect2(x,y,w,h),col);
    void TraceLine(P p,P q,Color c,float w=1)=>overlay.DrawLine(p,q,c,w,true);
    void Dot(P at,float r,Color c)=>overlay.DrawCircle(at,r,c,true,-1,true);
    void Loop(P at,float r,Color c,float w=1,float a=0,float b=Tau)=>overlay.DrawArc(at,r,a,b,64,c,w,true);
    void Glow(P at,float r,Color c)=>overlay.DrawTextureRect(halo,new Rect2(at-P.One*r,P.One*2*r),false,c);
    void Target(P at,float r,Color c){
        for(int i=0;i<4;i++)Loop(at,r,c,1.8f,i*pi*.5f+.197f,i*pi*.5f+1.37f);
    }
    void GateGlyph(P at,float radius,Color c,bool sel){
        Glow(at,radius*2.32f,new Color(c,sel?.64f:.38f));
        Target(at,radius,c);Loop(at,radius*.62f,c,1.1f);
        if(sel){
            Loop(at,radius+6,new Color(c,.38f));
            Loop(at,radius+6,c,2.2f,timer*.6f,timer*.6f+1.1f);
            Dot(at,2,Paper);
        }
    }
    // Distance is logarithmic. Below one tenth of a displayed AU, run
    // through the empty decades faster, with continuous position at the join.
    const float HullLevel=-4.06f,MinLevel=-4.894f,SolLevel=2.11f,DiscLevel=7.79f,MaxLevel=13.93f;
    float chartLevel,goalLevel,mapScale,viewDepth;
    bool panChart,inspectBody,centred;
    float pickTravel,flightFocus;
    V catalogueFocus;
    V solOrigin,fleetPoint;
    P mouseDown,pivot;
    // Make room for the long axis of the hull on the final descent.
    float ChaseBlend=>1-Smooth((chartLevel-MinLevel)/1.39f);
    Basis EyeBasis=>ry(skySpin-.56f*ChaseBlend)*rx(-skyPitch+.27f*ChaseBlend);
    float ChartDistance=>Pow(10,chartLevel+Min(0,chartLevel+1));
    int ScaleBand=>chartLevel<2.9f?0:chartLevel<8.45f?1:2;
    void SpinSky(float x,float y){
        if(Studying){
            longitude=Mathf.Wrap(longitude+x,-pi,pi);latitude=Math.Clamp(latitude-y,-1.5f,1.5f);return;
        }
        skySpin=Mathf.Wrap(skySpin-x,-pi,pi);skyPitch=Math.Clamp(skyPitch+y,-1.53f+.27f*ChaseBlend,1.53f);
    }
    void ChartMotion(float dt){
        unavailable=Max(0,unavailable-dt);followWheel=Max(0,followWheel-dt);
        if(Studying){MoveStudy(dt);return;}
        float before=chartLevel;
        chartLevel=Mathf.MoveToward(chartLevel,goalLevel,Min(5.9f*dt,Abs(goalLevel-chartLevel)*(1-Exp(-10.8f*dt))+.00014f));
        float delta=chartLevel-before;
        if(delta!=0){
            // Preserve the screen anchor on the map plane as scale changes.
            float ratio=Pow(10,-delta+Min(before+1,0)-Min(chartLevel+1,0));
            chartShift=(pivot+(chartShift-pivot)*ratio).LimitLength(475);
            if(goalLevel is MinLevel or MaxLevel)chartShift*=Exp(-dt*14);
        }
        flightFocus=Mathf.Lerp(flightFocus,centred?1:0,1-Exp(-dt*7.6f));
        if(Abs(flightFocus-(centred?1:0))<.0004f)flightFocus=centred?1:0;
    }
    void FocusObject(){
        var obj=Entries[skyChoice];
        if(!obj.Located){NoData();return;}
        float d=SkyXYZ(obj).Length()*(scaleIndex==2?Mpc:Pc);
        goalLevel=Math.Clamp(Log10(Max(1,d))+.08f,scaleIndex==2?8.63f:3.62f,scaleIndex==2?13.16f:DiscLevel);
        catalogueFocus=SkyXYZ(obj)*(scaleIndex==2?Mpc:Pc);
        centred=true;pivot=chartShift=P.Zero;
    }
    void ChartView(){
        bool hull=chartLevel<=HullLevel;
        camera.CullMask=Diorama|(hull?1u:0u);
        camera.Environment=skyEnvironment;
        if(hull)orbitPlanet.Visible=portal.Visible=false;
        camera.Fov=48;camera.Near=.45f;camera.Far=18000;
        if(Studying){ViewStudy();return;}
        float r=ChartDistance;
        viewDepth=Min(1000,r*(float)AuKm*1000);
        mapScale=viewDepth/r;
        Basis eye=EyeBasis;
        V ship=ShipAnchor();
        V solar=ship.Lerp(X*25,Smooth((chartLevel-1.32f)/.78f));
        V focus=solar.Lerp(V.Zero,Smooth((chartLevel-2.13f)*1.62f));
        focus+=X*(8200*Pc*Smooth((chartLevel-7.01f)/.72f)*(1-Smooth((chartLevel-7.94f)/.77f)));
        if(flightFocus>0){
            V target=catalogueFocus;
            float ratio=target.Length()/r;
            focus=focus.Lerp(target,flightFocus*Smooth((3.2f-ratio)/2.15f)*Smooth(ratio*18));
        }
        fleetPoint=arkCentre+(ship-focus)*mapScale;
        float pix=viewDepth/ProjectionPixels;
        P shift=new P(800,450)-mapCentre-chartShift;
        camera.Transform=new T(eye,arkCentre+eye*new V(shift.X*pix,-shift.Y*pix,viewDepth));
        camera.ResetPhysicsInterpolation();
        PlaceSystem(ship);PlaceVolumes();
    }
    bool ProjectMap(V point,out P xy){
        xy=P.Zero;
        if(camera.IsPositionBehind(point))return false;
        xy=ChartPoint(camera.UnprojectPosition(point));
        return xy.X>18&&xy.X<1126&&xy.Y>103&&xy.Y<792;
    }
    readonly List<(P at,int slot)> gatePicks=new();
    readonly List<Rect2> captions=new();
    bool Caption(P p,string title,Color colour,float shift=20){
        float width=code.GetStringSize(title,HorizontalAlignment.Left,-1,15).X+13;
        foreach(P offset in new[]{new P(shift,-shift),new P(shift,shift+4),new P(-width-shift,shift+4),new P(-width-shift,-shift)}){
            P at=p+offset;
            var area=new Rect2(at-new P(0,17),new P(width,24));
            if(at.X<36||at.X+width>1118||at.Y<119||at.Y>(tutorial?680:748)||captions.Any(r=>r.Intersects(area)))continue;
            captions.Add(area.Grow(5));
            P tip=at+new P(offset.X<0?width:0,-5);
            TraceLine(p.DirectionTo(tip)*Min(shift*.68f,27)+p,tip,new Color(colour,.63f));
            overlay.DrawRect(area,new Color("040b17b9"));
            TxtNav(title,at.X+6,at.Y,15,colour);
            return true;
        }
        return false;
    }
    void Labels3D(){
        picks.Clear();gatePicks.Clear();captions.Clear();landmarks.Clear();
        captions.Add(new Rect2(0,80,444,137));
        if(chartLevel<2.87f){
            foreach(var mouth in mouths)if(mouth.Visible&&ProjectMap(mouth.Position,out var pin)){
                float size=Math.Clamp(mouth.Scale.X*ProjectionPixels/camera.Position.DistanceTo(mouth.Position),6,45);
                captions.Add(new Rect2(pin-P.One*size,P.One*size*2));
            }
            for(int i=0;i<3;i++){
                var obj=mouths[i];
                if(!obj.Visible||!ProjectMap(obj.Position,out var pt))continue;
                var g=ep.Read(ep.First+i);bool live=LiveGate==g.Number;
                Color ink=live?Gold:SteelBlue;
                float r=Math.Clamp(obj.Scale.X*ProjectionPixels/camera.Position.DistanceTo(obj.Position),6,45);
                Glow(pt,r*2.5f,new Color(ink,.36f));Target(pt,r+7,ink);
                gatePicks.Add((pt,i));Plot(SkyMark.Gate,i,pt,r,$"GATE {g.Number:00}   {g.Left:0.0} y",ink,r+14);
            }
        }
        if(chartLevel>HullLevel&&chartLevel<2.72f&&ProjectMap(fleetPoint,out var ship)){
            captions.Add(new Rect2(ship-P.One*12,P.One*24));
            Glow(ship,22,Gold);Dot(ship,3.4f,Paper);Loop(ship,9,Gold);
            Plot(SkyMark.Ark,0,ship,8,"ATLAS",Gold);
        }
        if(chartLevel<2.5f){
            for(int j=0;j<7;j++)if(planets3D[j].Visible&&ProjectMap(planets3D[j].Position,out var c)){
                float r=j==5?17:j==4?12:6;
                captions.Add(new Rect2(c-P.One*r,P.One*r*2));
            }
        }
        if(chartLevel>-.64f&&ProjectMap(solOrigin,out var sun)){
            if(chartLevel<2.96f){
                Glow(sun,88,Gold);Glow(sun,39,new Color("ffdfaaba"));
                captions.Add(new Rect2(sun-new P(28,28),new P(56,56)));
            }
            else{Dot(sun,3,Gold);Loop(sun,8,Gold);}
            Plot(chartLevel<2.52f?SkyMark.Sun:SkyMark.Home,0,sun,
                chartLevel<2.52f?star3D.Scale.X*ProjectionPixels/camera.Position.DistanceTo(solOrigin):11,
                chartLevel>8.35f?"MILKY WAY":"SOL",Gold,chartLevel<2.96f?39:16);
        }
        if(chartLevel<2.95f){
            for(int i=7;i>=0;i--){
                var obj=planets3D[i];if(!obj.Visible||!ProjectMap(obj.Position,out var pt))continue;
                if(i!=7||!iceRings.Visible)Glow(pt,23,new Color(tint[i],.31f));
                float r=obj.Scale.X*ProjectionPixels/camera.Position.DistanceTo(obj.Position);
                string name=r<205&&chartLevel<2.22f?planets[i]:null;
                Plot(SkyMark.Planet,i,pt,r,name,dotBlue,i<4?47:Max(18,r+9));
            }
        }
        if(chartLevel<2.36f)return;
        int band=chartLevel<8.42f?1:2;
        var list=band==2?catalogue.Deep:catalogue.Local;
        float units=(band==2?Mpc:Pc)*mapScale;
        bool own=inspectBody&&scaleIndex==band;
        if(own&&Entries[skyChoice].Located&&ProjectMap(solOrigin+SkyXYZ(Entries[skyChoice])*units,out var selected)){
            Target(selected,16,Gold);Glow(selected,28,Gold);Dot(selected,3,Paper);Plot(band==1?SkyMark.Host:SkyMark.Distant,skyChoice,selected,10,Entries[skyChoice].Name,Gold,26);
        }
        if(band==1&&chartLevel>=7.63f||chartLevel>=13.92f)return;
        int count=0;
        for(int i=0;i<list.Count;i++){
            var item=list[i];if(!item.Located)continue;
            V place=solOrigin+SkyXYZ(item)*units;
            if(place.DistanceSquaredTo(arkCentre)>viewDepth*viewDepth*10||!ProjectMap(place,out var pt))continue;
            float depth=(camera.Position-place).Dot(camera.Basis.Z)/viewDepth;
            if(depth<.12f||depth>3.2f)continue;
            picks.Add((pt,i));
            if(own&&i==skyChoice||count>=6||pt.DistanceTo(mapCentre)<135)continue;
            if(band==1&&i<catalogue.Hosts.Count&&i%157!=0||band==2&&i<891&&item.Alias==null)continue;
            if(captions.Any(box=>box.Grow(89).HasPoint(pt)))continue;
            if(Caption(pt,item.Name,dotBlue,16)){
                landmarks.Add(new(band==1?SkyMark.Host:SkyMark.Distant,i,pt,4,captions[^1]));
                Dot(pt,2.35f,Paper);count++;
            }
        }
    }
}
