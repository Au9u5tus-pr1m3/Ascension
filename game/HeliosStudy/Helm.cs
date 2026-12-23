public partial class Helios {
    bool seated;
    float occupancy;
    int page,targetGate,bearing;
    bool charted,scanned,locked;
    static readonly V Chair=new(0,.39f,5.36f);
    static readonly string[] tabs={"Course","Listen","Survey","Fleet","Lumen"};
    string GateName=>GateTag((ep?.First??4)+targetGate);
    static float Platform(float x,float z){
        float r=Dist(new(x,0,z),Chair);
        return .13f*(Sat((2.704f-r)*6)+Sat((2.386f-r)*6)+Sat((2.068f-r)*6));
    }
    void Cockpit(){
        BridgeWashLights();
        Place(Chair-Y*.39f,()=>{
            for(int i=0;i<3;i++){
                float r=2.63f-.314f*i,h=.13f*(i+1);
                Disc(Y*(h-.071f),Y,r,.14f,i==2?Plate:Iron);
                Ring(Y*(h-.032f),Y,r,.013f,Tin,96);
                for(int k=0;k<6;k++)Ring(Y*(h-.051f),Y,r+.006f,.009f,Lamp,14,Tau*k/6+.094f,.86f);
            }
            Disc(Y*.394f,Y,1.914f,.018f,Iron);
            for(int j=0;j<6;j++)Ring(Y*(.415f+.051f*j),Y,.414f-.031f*j,.041f,j==2?Bronze:Steel);
            Disc(Y*.589f,Y,.256f,.405f,Black);
            Round(new(0,.769f,0),new(.767f,.162f,.798f),.071f,Steel,steps:5);
            Cushion(new(0,.907f,-.044f),new(.676f,.178f,.676f),.47f,Deck,rx(-.079f));
            Round(new(0,1.307f,.376f),new(.671f,.938f,.173f),.083f,Ivory,rx(.121f),6);
            Cushion(new(0,1.328f,.234f),new(.559f,.857f,.211f),.482f,Deck,rx(.121f));
            foreach(int side in sides){
                Cushion(new(.272f*side,1.287f,.179f),new(.119f,.684f,.211f),.66f,Cocoa,rx(.121f)*ry(-side*.22f));
                Disc(new(.156f*side,1.681f,.367f),Y,.034f,.388f,Tin);
            }
            Round(new(0,1.309f,.456f),new(.463f,.741f,.117f),.057f,Iron,rx(.121f));
            Rim(new(0,1.399f,.541f),.315f,.105f,.041f,.014f,.018f,Brass);
            B(0,1.399f,.544f,.207f,.016f,.025f,Honey);
            CommitCabin();
            Animate(new(0,1.813f,.377f),t=>Shift(Y*.046f*occupancy),()=>{
                Cushion(new(0,.016f,-.034f),new(.549f,.318f,.217f),.574f,Deck,rx(.114f));
                Round(new(0,.035f,.083f),new(.489f,.238f,.072f),.036f,Plate,rx(.114f));
                foreach(int sign in sides)Stud(new(.178f*sign,.031f,.121f),Z);
                CommitCabin();
            });
            foreach(int s in sides){
                Beam(new(.311f*s,.796f,.241f),new(.342f*s,1.57f,.393f),.138f,.119f,Steel);
                Beam(new(.348f*s,1.594f,.358f),new(.231f*s,1.903f,.436f),.103f,.106f,Ivory);
                for(int j=0;j<8;j++){
                    float h=1.018f+.042f*j;
                    B(s*.119f,h,.499f+.119f*(h-1.201f),.139f,.024f,.082f,Black,rx(.121f));
                }
                Disc(new(s*.363f,.889f,.319f),X,.093f,.099f,Black);
                Stud(new(s*.414f,.889f,.319f),s*X,.046f);
                Line(new(s*.244f,.834f,.446f),new(s*.244f,1.738f,.56f),.018f,Bronze,.183f);
                Stud(new(s*.146f,1.573f,.592f),Z);
                B(s*.411f,1.027f,.142f,.132f,.427f,.164f,Iron);
                Animate(new(s*.411f,1.159f,.145f),t=>Spin(rx((occupancy-1)*.399f)),()=>Place(new(-s*.411f,-1.159f,-.145f),()=>{
                B(s*.441f,1.155f,-.18f,.187f,.114f,.797f,Ivory,rx(.092f));
                B(s*.438f,1.228f,-.312f,.148f,.032f,.389f,Black,rx(.142f));
                Animate(new(s*.434f,1.235f,-.32f),t=>Shift(-Z*.042f*(page-2)),()=>{
                    Disc(V.Zero,Y,.046f,.028f,Steel);
                    Ring(Y*.018f,Y,.028f,.005f,Blue,16);
                });
                }));
            }

            Animate(new(0,.395f,-1.106f),t=>Shift(Z*.056f*Smooth(occupancy)),()=>Astra("01_Pilot_Console",V.Zero,0,.852f));
            foreach(int s in sides){
                Place(new(s*1.082f,.392f,-.457f),ry(-s*.766f),()=>{
                    Disc(Y*.324f,Y,.067f,.634f,Steel);
                    Disc(Y*.063f,Y,.151f,.112f,Iron);
                    B(0,.64f,0,.47f,.071f,.416f,Iron);
                    B(0,.768f,-.043f,.414f,.314f,.046f,Black,rx(-.656f));
                    B(0,.774f,-.019f,.371f,.269f,.015f,s==1?Gauge:26,rx(-.656f));
                    Animate(new(0,.688f,.133f),t=>Spin(ry((s<0?bearing:targetGate)*.49f)),()=>Dial(V.Zero,.053f,Bronze));
                    Light(new(0,.968f,.241f),Honey,1.422f,2.636f);
                });
            }
            Light(new(0,2.39f,1.22f),Lamp,3.42f,5);
        });
    }
    void ChangeSeat(bool sit){
        CancelGesture();seated=sit;route=null;walk=0;replyTime=0;outside=false;
        yaw=0;pitch=sit?-.229f:-.123f;
        if(sit){feet=new(0,.39f,7.115f);bare=false;}
        Ping();
    }
    bool AtHelm(Key k){
        if(!seated||outside||paused||atlas)return false;
        if(k is Key.E or Key.Escape){ChangeSeat(false);return true;}
        if(k==Key.G||k==Key.B||k==Key.C){ChangeSeat(false);return false;}
        if(k is Key.Left or Key.Right or Key.A or Key.D){
            page=(page+tabs.Length+(k is Key.Left or Key.A?-1:1))%tabs.Length;Ping();return true;
        }
        if(k is Key.W or Key.S or Key.Up or Key.Down){
            int delta=k is Key.W or Key.Up?1:-1;
            if(page==0){
                targetGate=(targetGate+3+delta)%3;charted=scanned=locked=false;
            }else if(page==1){bearing=(bearing+12+delta)%12;locked=false;}
            Ping();return true;
        }
        if(k is Key.Space or Key.Enter){
            switch(page){
                case 0:charted=!charted;break;
                case 1:locked=bearing==Band;if(locked&&ep!=null)heard.Add(SelectedGate);break;
                case 2:scanned=true;scan=1;break;
                case 3:UseRemote("fleet");break;
                case 4:UseRemote("lumen");break;
            }
            Imprint("helm");Ping();return true;
        }
        return false;
    }
    int Band=>new[]{3,8,5}[targetGate];
    void UseRemote(string id)=>Operate(lookup[id]);
    void InstrumentsHUD(){
        void Txt(string s,float x,float y,int h,Color c)=>overlay.DrawString(code,new(x,y),s,HorizontalAlignment.Left,-1,h,c);
        void Stroke(P a,P b,Color c,float w=1)=>overlay.DrawLine(a,b,c,w,true);
        void Tile(float x,float y,float w,float h,Color c)=>overlay.DrawRect(new Rect2(x,y,w,h),c);
        Tile(394,684,812,177,new("090e14f3"));
        for(int j=0;j<5;j++){
            int x=404+158*j;
            if(j==page){Tile(x,685,151,41,new("372b1f"));Tile(x,685,151,2,Gold);}
            Txt(tabs[j].ToUpperInvariant(),x+35,712,18,j==page?Gold:Faint);
        }
        string act=pad?"X":"Space";
        string result=page switch{
            0=>GateName+(charted?"   /   Course plotted":"   /   Select gate"),
            1=>locked?"Carrier isolated":$"Band {bearing+1:00}   /   Strength {100-Abs(Band-bearing)*9}%",
            2=>scanned?"Neptune   /   Ice giant":"Passive sensors ready",
            3=>Status("fleet")?FlightCount:"Check fleet formation",
            _=>Status("lumen")?(wakeLink?"Noah's signal received":"Private channel open"):"Lumen   /   Private channel"
        };
        string verb=page switch{0=>charted?"Clear course":"Plot course",1=>"Isolate signal",2=>"Scan",3=>"Check",_=>Status("lumen")?"Close":"Connect"};
        Txt(result,423,777,21,Paper);
        for(int j=0;j<72;j++){
            float h=page==1?3+24*Exp(-Abs(Band-bearing)*.36f)*Abs(Sin(j*.639f+timer*2.42f)*Sin(.16f*j)):j%24==targetGate*8?19:j%8==0?9:3;
            Stroke(new(871+j*4,769-h),new(871+j*4,769+h),j%8==0?Gold:SteelBlue,2);
        }
        Stroke(new(412,808),new(1184,808),new("474550"));
        Txt((pad?"D-pad":"A D")+"  Panel    "+(page<2?(pad?"D-pad":"W S")+"  Tune    ":"")+act+"  "+verb+"      "+(pad?"B":"E")+"  Stand      "+(pad?"LS":"P")+"  Drives",424,840,17,Gold);
        if(page==0){
            Tile(551,635,498,43,new("070d16ed"));
            Txt(pad?"Y   Star chart   /   Plot and depart":"K   Chart     Tab   Work     Z   Solar optics",580,663,17,SteelBlue);
        }
        if(newsAge>0)Txt(news,555,603,19,Gold);
        if(page==0&&charted){
            overlay.DrawArc(new(800,398),32,0,Tau,64,Gold,1.6f,true);
            Stroke(new(752,398),new(785,398),Gold,2);Stroke(new(815,398),new(848,398),Gold,2);
            Txt(GateName,766,351,17,Paper);
        }
    }
}
