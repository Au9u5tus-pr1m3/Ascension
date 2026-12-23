public partial class Helios {
    void Gyro(){
        Section("Inertial reference",new(0,0,79),31);
        // Three independent gimbals around the ship's longitudinal datum.
        Place(new(-.763f,-.16f,79),()=>{
            B(-2.91f,1.516f,0,.286f,4.02f,9.927f,Iron);
            B(0,-.303f,0,5.57f,.151f,9.86f,Black);
            foreach(int s in sides){
                B(-1.478f,1.676f,4.939f*s,3.066f,3.98f,.14f,Plate);
                B(-.23f,1.202f,1.665f*s,.153f,2.476f,.219f,Tin);
                B(-.2f,1.18f,1.664f*s,.193f,2.572f,.06f,Bronze);
                Line(new(0,1.51f,1.42f*s),new(0,1.51f,2.349f*s),.262f,Plate);
            }
            // Shock-isolated race, visible springs and an indexed turntable.
            Disc(Y*.041f,Y,2.026f,.261f,Iron);
            Race(.191f*Y,Y,1.939f,.124f,.249f,Steel,128);
            Race(.363f*Y,Y,1.887f,.107f,.221f,Plate,128);
            Race(.437f*Y,Y,1.909f,.043f,.069f,Bronze,128);
            for(int k=0;k<24;k++){
                float angle=k*Tau/24;
                Place(ry(angle)*Z*1.882f,ry(angle),()=>{
                    if(k%2==0){
                        Disc(Y*.282f,Y,.08f,.172f,Black);
                        Drawn(t=>new(.087f*Cos(t*Tau*4),.209f+.142f*t,.087f*Sin(t*Tau*4)),Y,.013f,.013f,Tin,66,8);
                        Disc(Y*.362f,Y,.106f,.048f,Bronze);
                        Socket(Y*.427f,Y,.058f);
                        B(0,.137f,.158f,.211f,.098f,.058f,Iron);
                        B(0,.142f,.192f,.147f,.049f,.012f,Lamp);
                    }else{
                        B(0,.29f,0,.192f,.259f,.244f,Plate);
                        B(0,.411f,0,.059f,.02f,.216f,Yellow);
                        Socket(new(0,.304f,.127f),Z,.04f);
                    }
                });
            }
            V p=Y*1.723f;
            // Successive axes belong to the parent ring, so each trunnion always seats
            // in the next race while that ring precesses. No unsupported drifting hoops.
            foreach(int s in sides){
                V foot=new(0,.398f,s*1.674f);
                foreach(int k in sides){
                    V toe=foot+X*k*.531f;
                    Beam(toe,p+Z*1.567f*s,.128f,.17f,Plate,Z);
                    Disc(toe,Y,.124f,.088f,Steel);
                    Stud(toe+Y*.059f,Y,.043f);
                }
                Disc(p+Z*(1.549f*s),Z,.151f,.381f,Tin);
                Disc(p+Z*(1.584f*s),Z,.176f,.089f,Iron);
            }
            void Gimbal(int i){
                float radius=1.396f-i*.194f;
                if(i==3){
                    // Rotor axis goes through the innermost bearing pair.
                    Ball(V.Zero,.869f,Iron);
                    Race(V.Zero,X,.868f,.009f,.007f,Bronze,128);
                    for(int k=0;k<180;k++){
                        var b=rx(k*Tau/180);
                        Box(b*Z*.871f,new(k%10==0?.111f:k%5==0?.069f:.032f,.0039f,.006f),k%5==0?Ivory:Tin,b);
                    }
                    foreach(int s in sides)Disc(X*.87f*s,X,.139f,.064f,Plate);
                    return;
                }
                V axis=i==1?X:Z;
                Animate(V.Zero,t=>Spin(new Basis(axis,i switch{0=>1.377f+.378f*Sin(gyroAngle),1=>1.201f+.451f*Sin(gyroAngle*1.561f),_=>-1.071f+gyroAngle*1.414f})),()=>{
                    Race(V.Zero,Y,radius,.16f,.119f,i==1?Steel:Tin,128);
                    foreach(int s in sides){
                        Race(Y*.072f*s,Y,radius+.048f,.009f,.009f,Bronze,112);
                        V axle=(i==1?Z:X)*s;
                        Disc(axle*(radius-.104f),axle,.076f,.229f,Bronze);
                        Disc(axle*(radius-.059f),axle,.112f,.086f,Iron);
                        Disc(axle*(radius+.034f),axle,.106f,.094f,Plate);
                        Socket(axle*(radius+.082f),axle,.067f);
                    }
                    for(int k=0;k<96;k++){
                        var b=ry(k*Tau/96);
                        if(k%24==0)continue;
                        if(k%6==0)Socket(b*Z*(radius+.058f),b*Z,.021f);
                        else Box(b*Z*(radius+.06f)-Y*.044f,new(.004f,k%3==0?.054f:.021f,.003f),Iron,b);
                    }
                    Gimbal(i+1);
                });
            }
            Place(p,()=>Gimbal(0));
            Light(new(1.841f,.337f,-.54f),Lamp,3.339f,2.548f);
            Disc(Y*3.39f,Y,1.247f,.149f,Iron);
            Race(Y*3.292f,Y,1.22f,.083f,.088f,Steel);
            Light(new(1.369f,2.83f,-.597f),Lamp,8.41f,4.37f,true);
            bulbs[^1].l.LightSpecular=.641f;
            bulbs[^1].l.LightSize=.159f;
            Light(new(1.616f,.451f,.76f),Lamp,3.56f,3.63f);
        });
    }
    void Window(int side,float z,float y,float length){
        Place(new(side*25.68f,y,z),side<0?Basis.Identity:ry(pi),()=>{
            // Only one pressure pane, shared with the exterior inspection port.
            B(0,-1.636f,0,.37f,3.48f,length+.04f,Iron);
            B(0,2.899f,0,.37f,1.049f,length+.04f,Plate);
            Face(new(-.086f,.104f,-length/2),new(-.086f,.104f,length/2),
                 new(-.086f,2.377f,length/2),new(-.086f,2.377f,-length/2),Visor);
            foreach(int n in sides){
                B(-.127f,1.24f+n*1.136f,0,.281f,.18f,length+.06f,Black);
                B(-.134f,1.24f,n*(length*.5f-.081f),.254f,2.361f,.219f,Iron);
            }
            foreach(int s in sides){
                B(.12f,1.211f,s*(length*.5f-.106f),.4f,2.669f,.257f,Plate);
                B(.125f,1.24f+s*1.136f,0,.434f,.198f,length,Steel);
                B(.291f,1.24f+s*1.061f,0,.084f,.018f,length,Blue);
            }
            Light(new(.47f,1.92f,0),Blue,2.18f,5);
        });
    }
    void Quarters(){
        Home();
        Section("Inspection port",new(-25,High,72));
        Window(-1,72,High,4);
        // Round inspection port at the end of the return tube.
        Place(new(-25.034f,High+1.31f,72),()=>{
            for(int i=0;i<36;i++){
                V Q(int k,float r)=>new(0,r*Cos(k*Tau/36),r*Sin(k*Tau/36));
                Face(Q(i,.796f),Q(i+1,.796f),Q(i+1,2.25f),Q(i,2.25f),Plate);
                if(i%3==0)Disc(Q(i,1.03f),X,.057f,.19f,Tin,6);
            }
            Race(V.Zero,X,.843f,.203f,.169f,Steel,112);
            Race(X*.093f,X,.901f,.076f,.038f,Bronze);
            Race(X*.072f,X,.769f,.062f,.048f,Black);
            for(int i=0;i<16;i++){
                var mount=rx(i*Tau/16);
                Socket(mount*Y*.846f+.104f*X,X,.03f);
            }
            foreach(int s in sides){
                V a=Z*1.09f*s;
                Disc(a,Y,.094f,.94f,Iron);
                for(int h=-3;h<=3;h++)Disc(a+Y*(h*.145f),Y,.113f,.073f,h%2==0?Steel:Plate);
                Animate(a,t=>Spin(ry(s*.396f*check)),()=>{
                    foreach(int n in sides){
                        B(.122f,.214f*n,0,.28f,.079f,.094f,Plate);
                        Socket(new(.248f,.215f*n,0),X,.022f);
                    }
                    Disc(X*.222f,Y,.039f,.432f,Bronze);
                });
            }
        });
    }
}
