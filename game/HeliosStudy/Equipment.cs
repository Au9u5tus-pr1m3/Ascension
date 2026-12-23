public partial class Helios {
    // Countersunk bolts and turned switch collars are shared across the
    // workshops, the flight cradles and the cockpit.
    void Stud(V c,V normal,float r=.029f){
        Disc(c,normal,r,.013f,Black);
        Disc(c+normal*.01f,normal,r*.734f,.016f,Tin,6);
        Disc(c+normal*.019f,normal,r*.35f,.004f,Iron,6);
    }
    void Dial(V c,float r,int m){
        Disc(c,Y,r*1.24f,.028f,Black);
        Disc(c+Y*.02f,Y,r,.026f,Tin);
        Disc(c+Y*.039f,Y,.873f*r,.036f,m);
        Box(c+Y*.059f+Z*r*.4f,new(.009f,.005f,.69f*r),Honey);
    }
    void BenchEquipment(string id,float w){
        float size=2*w-.53f;
        B(0,.487f,2.998f,size,.93f,.704f,Iron);
        Round(new(0,.921f,2.887f),new(size+.103f,.131f,.849f),.06f,Steel,steps:5);
        Round(new(0,.973f,2.887f),new(size+.008f,.046f,.806f),.022f,Deck);
        CommitCabin();
        B(0,.992f,2.872f,size-.039f,.029f,.754f,Plate);
        B(0,.891f,2.463f,size-.162f,.103f,.035f,Black);
        foreach(int s in sides){
            B(s*(w-.53f),.617f,2.592f,.397f,.581f,.162f,Plate);
            for(int k=0;k<4;k++)B(s*(w-.53f),.476f+.071f*k,2.507f,.298f,.032f,.016f,Black);
            B(s*(w-.48f),.89f,2.438f,.116f,.024f,.016f,Yellow);
            B(s*(w-.511f),1.643f,3.156f,.388f,1.186f,.283f,Iron);
            Line(new(s*(w-.431f),1.061f,2.977f),new(s*(w-.431f),2.451f,2.977f),.039f,Copper,.479f);
            for(int k=0;k<5;k++)Stud(new(s*(w-.627f),1.224f+k*.191f,3.014f),-Z);
            B(s*(w-.437f),2.148f,2.933f,.113f,.101f,.079f,Tin);
            Curve(new(s*(w-.437f),2.153f,2.93f),new(s*(w-.356f),2.452f,2.72f),
                new(s*.33f,2.432f,2.916f),new(s*.33f,2.915f,2.935f),.032f,Black);
        }
        if(id is "power" or "archive" or "crawler"){ImportedBench(id);return;}
        if(id is "port" or "scrap" or "forge"){
            Place(new(0,0,1.782f),ry(pi/2),()=>{
                if(id=="port")Tether();
                if(id=="scrap")Grinder();
                if(id=="forge")ForgeArm(2);
            });
            if(id=="forge"){
                B(0,2.307f,2.916f,1.393f,.174f,.419f,Plate);
                B(0,2.231f,2.766f,1.109f,.061f,.132f,Black);
                foreach(int s in sides){
                    Line(new(.647f*s,1.093f,3.082f),new(.647f*s,2.313f,3.082f),.06f,Tin);
                    B(s*.497f,1.056f,2.872f,.213f,.096f,.632f,Iron);
                    Stud(new(s*.486f,1.121f,2.621f),Y);
                }
                Disc(new(0,2.16f,2.903f),Y,.182f,.219f,Iron);
                Disc(new(0,2.057f,2.903f),Y,.118f,.18f,Bronze);
                if(id=="forge"){
                    Beam(new(.301f,1.876f,3.182f),new(0,2.033f,2.911f),.117f,.115f,Steel);
                    foreach(int s in sides)for(int k=0;k<4;k++){
                        float z=2.611f+k*.139f;
                        Disc(new(.688f*s,1.147f,z),Y,.047f,.31f,Steel);
                        Disc(new(.688f*s,1.209f,z),Y,.054f,.049f,Bronze);
                    }
                }
            }
        }else if(id=="heat"){
            foreach(int s in sides){
                for(int k=0;k<3;k++){
                    float x=s*(.39f+.117f*k),y=1.68f+k*.16f;
                    {
                        Line(new(x,1.167f,2.907f),new(x,2.218f,2.907f),.053f,k==0?Bronze:Steel);
                        Curve(new(x,2.218f,2.907f),new(x,2.541f,2.899f),new(x+.118f*s,2.541f,2.831f),new(x+.118f*s,2.739f,2.841f),.048f,Steel);
                    }
                }
            }
            B(0,1.517f,3,.584f,.983f,.257f,Iron);
            B(0,1.814f,2.849f,.501f,.241f,.051f,29);
            Animate(new(0,1.364f,2.726f),t=>Spin(rz(-2.3f*Value(id))),()=>{
                Ring(V.Zero,Z,.223f,.029f,Copper);Disc(V.Zero,Z,.058f,.193f,Tin,6);
                for(int i=0;i<3;i++)Rod(V.Zero,rz(i*Tau/3)*X*.22f,.019f,Tin);
            });
        }else if(id=="escape"){
            foreach(int s in sides)Line(new(.433f*s,1.047f,2.976f),new(.433f*s,2.431f,2.976f),.095f,Steel);
            B(0,1.594f,2.989f,.721f,1.193f,.443f,Plate);
            Animate(new(0,1.6f,2.744f),t=>Shift(-Z*.163f*Value(id)),()=>{
                B(0,0,0,.592f,1.041f,.156f,Ivory);
                B(0,.012f,-.095f,.112f,.894f,.037f,Yellow);
                for(int i=0;i<3;i++)Disc(new(0,.034f,-.112f-i*.029f),Z,.181f-.049f*i,.036f,i==1?Bronze:Black);
                Animate(new(0,.034f,-.19f),t=>Spin(rz(Tau*fix)),()=>{
                    for(int i=0;i<7;i++) Box(rz(i*Tau/7)*Y*.11f,new(.009f,.046f,.013f),i==0?Blue:Iron,rz(i*Tau/7));
                });
            });
            Mark("MIND    /    TRANSFER",new(0,2.328f,2.754f),.057f,pi);
        }else Desk(id,w);
        if(id is "port" or "forge" or "scrap" or "escape"){
            foreach(int s in sides)for(int j=0;j<4;j++){
                float x=s*(w-.547f);
                B(x,1.214f+j*.226f,2.893f,.279f,.176f,.329f,j==3?Ivory:Plate);
                B(x,1.214f+j*.226f,2.716f,.142f,.029f,.038f,j==1?Honey:Black);
            }
        }
    }
    void Desk(string id,float w){
        int channel=Array.IndexOf(new[]{"lumen","survey","defence","engine","contact","research"},id);
        // Each station has a different physical input or specimen within reach.
        Place(new(-.774f,1.009f,2.604f),()=>{
            Disc(Y*.022f,Y,.171f,.04f,Black);
            Disc(Y*.045f,Y,.15f,.024f,Tin);
            if(id=="engine"){
                foreach(int s in sides)B(.082f*s,.109f,0,.066f,.141f,.209f,Plate);
                Animate(Y*.144f,t=>Spin(rx(-.397f+.83f*Value(id))),()=>{
                    foreach(int s in sides)Beam(X*.082f*s,new(.082f*s,.133f,0),.031f,.046f,Bronze);
                    Disc(Y*.14f,X,.041f,.279f,Iron);
                    Disc(Y*.14f,X,.044f,.126f,Yellow);
                });
            }else if(id=="survey"){
                Animate(Y*.058f,t=>Spin(ry(.099f*t+Value(id)*2.131f)),()=>Astra("03_Navigation_Gimbal",V.Zero,pi,.131f));
            }else if(id=="defence"){
                Disc(Y*.121f,Y,.079f,.159f,Iron);
                Line(Y*.154f,new(0,.323f,-.047f),.037f,Black);
                B(0,.332f,-.052f,.118f,.107f,.097f,Plate,rx(-.224f));
                Disc(new(.016f,.384f,-.052f),Y,.031f,.026f,Yellow);
            }else if(id=="contact"||id=="lumen"){
                int m=id=="contact"?Copper:Steel;
                foreach(int s in sides)Rod(new(s*.139f,0,0),new(s*.139f,.169f,0),.016f,m);
                Animate(Y*.205f,t=>Spin(ry(t*.72f*Value(id))),()=>{
                    for(int k=0;k<9;k++)Ring(Y*(k-4)*.026f,Y,.052f+.069f*Cos((k-4)*.35f),.009f,k==4?Honey:m,20);
                    Disc(V.Zero,Y,.034f,.316f,Black);
                    Ball(Y*.166f,.029f,Lamp);
                });
            }else{
                for(int i=0;i<3;i++)Disc(Y*(.06f+.032f*i),Y,.131f-.011f*i,.025f,i==1?Bronze:Black);
                Animate(Y*.151f,t=>Spin(ry(.186f*t+3.2f*Value(id))),()=>{
                    for(int j=0;j<6;j++){
                        var r=ry(j*Tau/6);
                        if(id=="research")Disc(r*Z*.083f+Y*.067f,Y,.032f,.154f,j==2?Honey:Steel,6);
                        else Box(r*Z*.058f+Y*.033f,new(.063f,.117f,.071f),j==1?Honey:Ink,r*rx(.564f));
                    }
                });
            }
        });
        InstrumentRack(id,channel);
        Light(new(.256f,1.531f,2.42f),Honey,1.09f,1.968f);
    }
}
