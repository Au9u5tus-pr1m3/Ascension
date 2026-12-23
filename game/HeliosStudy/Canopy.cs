public partial class Helios {
    void Glasshouse(){
        Section("Noah   /   command glass",new(0,0,7));
        // The central pane has no mullion. The glass extends below the floor,
        // with two tapered cheeks cut back to the armoured shoulders.
        V[][] shell={
            new V[]{new(-8.03f,-.9f,16),new(-8.03f,-.9f,9),new(-8.03f,-.9f,2),new(-5.95f,-.9f,-2.5f),new(5.95f,-.9f,-2.5f),new(8.03f,-.9f,2),new(8.03f,-.9f,9),new(8.03f,-.9f,16)},
            new V[]{new(-8.12f,0,16),new(-8.12f,0,9),new(-8.12f,0,2),new(-6.12f,0,-2.79f),new(6.12f,0,-2.79f),new(8.12f,0,2),new(8.12f,0,9),new(8.12f,0,16)},
            new V[]{new(-8.12f,4.6f,16),new(-8.12f,4.6f,9),new(-8.12f,4.6f,2),new(-6.4f,4.6f,-3.17f),new(6.4f,4.6f,-3.17f),new(8.12f,4.6f,2),new(8.12f,4.6f,9),new(8.12f,4.6f,16)},
            new V[]{new(-6.64f,5.69f,16),new(-6.64f,5.69f,9),new(-6.64f,5.69f,2),new(-5.7f,5.69f,-1.31f),new(5.7f,5.69f,-1.31f),new(6.64f,5.69f,2),new(6.64f,5.69f,9),new(6.64f,5.69f,16)}
        };
        for(int y=0;y<4;y++)for(int j=0;j<7;j++){
            var a=shell[y][j];var b=shell[y][j+1];
            Beam(a,b,.096f,.091f,Steel);
            Rod(a-Y*.019f,b-Y*.019f,.021f,White);
            if(y==3)continue;
            var c=shell[y+1][j+1];var d=shell[y+1][j];
            Face(a,b,c,d,Glass);
            Rod(a,d,.053f,Steel);Rod(a+X*.027f,d+X*.027f,.013f,White);
        }
        for(int i=0;i<3;i++){
            var p=shell[3];Face(p[i],p[i+1],p[6-i],p[7-i],Glass);
            Rod(p[i],p[7-i],.051f,Steel);
        }
        for(int j=0;j<3;j++){
            V a=shell[1][j],b=shell[1][j+1];
            V r=shell[1][7-j],s=shell[1][6-j];
            for(int k=0;k<6;k++){
                float left=k/6f,right=(k+1)/6f;
                var u=a.Lerp(r,left);var v=b.Lerp(s,left);
                Face(u,v,b.Lerp(s,right),a.Lerp(r,right),Glass);
                Beam(u-Y*.057f,v-Y*.057f,.07f,.101f,Steel);
                Rod(u,v,.012f,Tin);
            }
            Beam(b-Y*.061f,s-Y*.061f,.07f,.106f,Steel);
            Beam(b-Y*.783f,s-Y*.783f,.13f,.144f,Plate);
        }
        foreach(int m in sides){
            B(m*4.63f,2.32f,16.18f,6.87f,6.72f,.52f,Iron);
            for(int i=0;i<5;i++){
                float x=(2.02f+i*1.345f)*m;
                B(x,2.48f,15.82f,1.29f,4.97f,.36f,i==2?Plate:Black);
                for(int k=0;k<5;k++)B(x,.54f+k*.844f,15.59f,1.16f,.78f,.11f,Iron);
                B(x,4.72f,15.47f,.92f,.045f,.13f,Honey);
                if(i%2==0)Line(new(x+.59f,.24f,15.36f),new(x+.59f,4.68f,15.36f),.065f,Bronze);
            }
            B(7.93f*m,.065f,8.88f,.23f,.22f,14.2f,Iron);
            for(int k=0;k<5;k++){
                float z=2.6f+k*3;
                Disc(new(7.67f*m,.29f,z),Y,.097f,.58f,Steel);
                Disc(new(7.67f*m,.673f,z),Y,.071f,.2f,Lamp);
                Light(new(7.5f*m,.78f,z),Lamp,1.45f,3);
            }
        }
        B(0,4.445f,16.25f,4,2.48f,.67f,Iron);
        B(0,3.36f,15.83f,3.19f,.25f,.22f,Black);
        Mark("A T L A S     /     A C C E S S",new(0,3.355f,15.701f),.097f);
        Cockpit();
        for(int i=2;i<4;i++){
            V p=new((i%2==0?-1:1)*4.77f,0,10.02f);
            Island(p,i);
        }
        // Interrupted metal apron at the insertion collar. Keep the central
        // strip completely clear, including the very edge of the glazing.
        B(0,-.138f,14.94f,5.7f,.268f,2.24f,Plate);
        for(int i=-2;i<=2;i++)B(1.068f*i,-.014f,14.96f,1.047f,.05f,2.04f,Iron);
        B(0,.017f,13.991f,2.11f,.011f,.043f,Honey);
        Light(new(0,2.72f,14.94f),Lamp,4,6);
    }
    void Island(V p,int id){
        float r=1.76f;
        Place(p,()=>{
            Disc(-Y*.078f,Y,r+.139f,.176f,Iron);
            Ring(Y*.019f,Y,r+.198f,.017f,Honey,72);
            Animate(V.Zero,t=>Spin(ry((id==2?1:-1)*Value(id==2?"fleet":"comms")*.106f)),()=>{
                Astra("02_Ring_Workstation",new(0,.012f,0),id==2?pi/2:-pi/2,.844f);
            });
            Disc(Y*.299f,Y,.829f,.563f,Black);
            Ring(Y*.611f,Y,.746f,.021f,Blue,48);
            Disc(Y*.727f,Y,.157f,.334f,Iron);
            Disc(Y*.928f,Y,.074f,.055f,Trace);
            var keyName = id==2?"fleet":"comms";
            Place(V.Zero,ry(id==2?pi/2:-pi/2),()=>{
                Round(new(0,.784f,1.199f),new(1.029f,.112f,.426f),.051f,Iron,steps:5);
                Round(new(0,.836f,1.188f),new(.958f,.041f,.345f),.02f,Deck,steps:5);
                CommitCabin();
                foreach(int sign in sides)Animate(new(sign*.259f,.863f,1.216f),t=>Spin(ry(sign*(.111f+Value(keyName)*.978f))),()=>{
                    Disc(V.Zero,Y,.118f,.031f,Black);
                    Ring(.017f*Y,Y,.095f,.007f,Bronze,32);
                    Ring(.025f*Y,Y,.082f,.004f,Trace,16,0,pi*1.43f);
                    Disc(.021f*Y,Y,.052f,.01f,Tin);
                });

            });
            Animate(Y*1.14f,t=>{
                float live=Value(keyName);
                float size=.38f+.62f*live;
                return new T(ry(.23f*t)*Basis.FromScale(S(size)),Y*(.081f+live*.188f));
            },()=>{
                if(id==2){
                    for(int k=-2;k<=2;k++){
                        V q=new(k*.263f,0,Abs(k)*.233f-.202f);
                        foreach(int s in sides)Box(q+X*.04f*s,new(.047f,.038f,.213f),k==0?Honey:Blue);
                        Box(q,new(.167f,.031f,.084f),Honey);
                        Rod(q-Y*.265f,q,.005f,Trace);
                    }
                }else{
                    for(int k=0;k<6;k++)Ring(Y*(k*.068f-.143f),Y,.096f+.05f*k,.009f,k==5?Blue:Honey,32);
                    Ball(Y*.034f,.055f,Lamp);
                }
            });
            Light(Y*1.31f,Honey,3.22f,5);
        });
    }
}
