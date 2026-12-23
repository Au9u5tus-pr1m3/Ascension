public partial class Helios {
    enum SkyMark { None, Planet, Sun, Ark, Gate, Host, Distant, Home }
    readonly record struct Hit(SkyMark Kind,int Id,P At,float Radius,Rect2 Label=default);
    readonly List<Hit> landmarks=new();
    P chartCursor=new(-100,-100),wheelOrigin;
    bool tracing;
    float followWheel;
    void Plot(SkyMark kind,int index,P at,float radius,string name,Color ink,float gap=20){
        Rect2 box=default;
        if(name!=null&&(Caption(at,name,ink,gap)||kind==SkyMark.Planet&&Caption(at,name,ink,gap+34)))box=captions[^1];
        landmarks.Add(new(kind,index,at,radius,box));
    }
    Hit Pick(P p){
        if(p.X<0||p.X>=1146||p.Y<=87||p.Y>=812)return default;
        float best=float.PositiveInfinity;Hit hit=default,label=default;
        foreach(var mark in landmarks){
            float d=p.DistanceTo(mark.At);
            if(mark.Label.HasArea()&&mark.Label.HasPoint(p))label=mark;
            if(d>Max(8,mark.Radius+3))continue;
            if(d<best){best=d;hit=mark;}
        }
        if(label.Kind!=SkyMark.None&&best>4)return label;
        if(hit.Kind!=SkyMark.None)return hit;
        // Only catalogue points that made it through the 3D visibility pass
        // can be selected. Dust, background stars and filaments have no IDs.
        foreach(var q in picks){
            float d=p.DistanceTo(q.at);
            if(d>=best||d>6)continue;
            best=d;hit=new(chartLevel<8.42f?SkyMark.Host:SkyMark.Distant,q.index,q.at,3);
        }
        return hit;
    }
    void HoverChart(){
        if(pad||dragChart||panChart||acquired>0)return;
        var hit=Pick(chartCursor);
        if(hit.Kind==SkyMark.None)return;
        string title=hit.Kind switch{
            SkyMark.Planet=>planets[hit.Id],SkyMark.Sun=>"Sol",SkyMark.Ark=>"Atlas",
            SkyMark.Gate=>$"Gate {ep.First+hit.Id:00}",
            SkyMark.Host=>catalogue.Local[hit.Id].Name,SkyMark.Distant=>catalogue.Deep[hit.Id].Name,
            _=>chartLevel>8.35f?"Milky Way":"Solar System"
        };
        Target(hit.At,Max(12,hit.Radius+5),Gold);
        float width=Math.Clamp(code.GetStringSize(title,HorizontalAlignment.Left,-1,16).X+28,66,330);
        P pos=new(Math.Clamp(chartCursor.X+16,18,1128-width),Math.Clamp(chartCursor.Y+18,103,763));
        Bar(pos.X,pos.Y,width,34,panelBG);Bar(pos.X,pos.Y,2,34,Gold);
        TxtNav(title,pos.X+12,pos.Y+22,16,Gold,true,width-19);
    }
    void ClickMark(P p){
        var hit=Pick(p);
        switch(hit.Kind){
            case SkyMark.Gate:TuneGate(hit.Id);break;
            case SkyMark.Host:case SkyMark.Distant:Inspect(hit.Kind==SkyMark.Host?1:2,hit.Id);break;
            case SkyMark.Planet:case SkyMark.Sun:ZoomSky(1,p,true);break;
            case SkyMark.Home:SelectScale(chartLevel>8.35f?1:0);break;
            case SkyMark.Ark:SelectScale(-1);break;
        }
    }
    void ZoomSky(float steps,P focus,bool mouse=false){
        if(steps==0||acquired>0)return;
        if(Studying){
            if(mouse&&steps>0&&magnification>=.99f){
                float r=StudyRadius*Pow(1.48f,magnification-1);
                bool same=followWheel>0&&wheelOrigin.DistanceTo(focus)<4;
                if(!same&&focus.DistanceTo(mapCentre+studyOffset)>r*(studyId==5?2.34f:1.03f)){NoData();return;}
            }
            ShiftStudy(steps,mouse?focus:mapCentre);
            followWheel=.45f;wheelOrigin=focus;return;
        }
        if(steps>0&&inspectBody&&(!mouse||focus.X>=1147)){
            ZoomSelected(steps);return;
        }
        if(mouse&&(focus.X>=1147||focus.X<0||focus.Y<=87||focus.Y>=812))return;
        if(mouse&&steps>0){
            var hit=Pick(focus);
            if(!(tracing&&followWheel>0&&focus.DistanceTo(wheelOrigin)<4)){
                tracing=false;
                switch(hit.Kind){
                    case SkyMark.Planet:case SkyMark.Sun:
                        BeginStudy(hit.Kind==SkyMark.Sun?SunStudy:hit.Id,hit.At,hit.Radius,steps);return;
                    case SkyMark.Host:
                        ZoomWorld(hit.Id,inspectBody&&scaleIndex==1&&skyChoice==hit.Id?worldChoice:0,hit.At,steps);return;
                    case SkyMark.Gate:
                        BeginStudy(GateStudy,hit.At,hit.Radius,steps,ep.First+hit.Id);return;
                    case SkyMark.Home:case SkyMark.Ark:
                        tracing=true;wheelOrigin=focus;break;
                    default:
                        if(chartLevel<=HullLevel&&focus.DistanceTo(mapCentre)<217&&goalLevel>MinLevel)break;
                        NoData();return;
                }
            }
            followWheel=.5f;
        }else tracing=false;
        if(goalLevel<=MinLevel&&steps>0){NoData();return;}
        unavailable=0;
        goalLevel=Math.Clamp(goalLevel-.425f*steps,MinLevel,MaxLevel);
        pivot=(focus-mapCentre).LimitLength(500);
        if(goalLevel<=SolLevel+.29f||goalLevel>MaxLevel-.15f)centred=false;
    }
    void ZoomSelected(float steps){
        if(scaleIndex!=1||!Entries[skyChoice].Located||Entries[skyChoice].Planets.Length==0){NoData();return;}
        var marker=landmarks.Find(h=>h.Kind==SkyMark.Host&&h.Id==skyChoice);
        ZoomWorld(skyChoice,worldChoice,marker.Kind==SkyMark.Host?marker.At:mapCentre,steps);
    }
    bool StudyKey(Key key){
        if(!Studying)return false;
        if(key is Key.Escape or Key.Space or Key.Enter){CloseStudy();return true;}
        if(key is Key.Up or Key.Down or Key.Left or Key.Right){
            int sign=key is Key.Up or Key.Left?-1:1;
            if(StudyHost&&key is Key.Up or Key.Down){
                int n=Entries[skyChoice].Planets.Length;
                int next=(worldChoice+sign+n)%n;
                if(catalogue.Worlds[Entries[skyChoice].Planets[next]].radius_e is not >0)NoData();
                else{worldChoice=next;unavailable=0;}
            }else SpinSky(key is Key.Left or Key.Right?sign*.19f:0,key is Key.Up or Key.Down?sign*.12f:0);
            return true;
        }
        return key is Key.I or Key.L;
    }
}
