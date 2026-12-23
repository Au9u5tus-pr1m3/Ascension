public partial class Helios {
    float feedAngle,gyroAngle,driveAngle;
    void ShaftAngles(float dt){
        feedAngle=(feedAngle+dt*Value("scrap")*4.43f*Pressure)%Tau;
        gyroAngle=(gyroAngle+dt*.152f*(1-Value("gyro")))%Tau;
        driveAngle=(driveAngle+dt*output*.024f)%Tau;
    }
    void ScanTrack(V a,V b,int side){
        string site=side==1?"east":"west";
        var mid=(a+b)*.5f+X*side*1.122f;
        var rail=(b-a)*.343f;
        Line(mid-rail+Y*.247f,mid+rail+Y*.247f,.032f,Iron);
        Animate(mid+Y*.246f,t=>Shift(rail*Value(site)*Sin(.685f*t)),()=>{
            B(0,.039f,0,.104f,.127f,.243f,Tin);
            Animate(Y*.09f,t=>Shift(Y*Value(site)*.396f),()=>{
                Disc(Y*.028f,Y,.092f,.088f,Iron);
                Disc(Y*.077f,Y,.081f,.026f,Bronze);
                Disc(Y*.123f,Y,.038f,.093f,Steel);
                Animate(Y*.202f,t=>Spin(ry(Value(site)*Sin(t*.68f)*.56f)),()=>{
                    Disc(V.Zero,X,.112f,.217f,Iron);
                    Disc(X*.117f*side,X,.084f,.047f,Visor);
                    Disc(-X*.121f*side,X,.056f,.044f,Tin);
                    Disc(-X*.147f*side,X,.033f,.018f,Trace);
                    Ring(X*.094f*side,X,.11f,.01f,Bronze);
                });
            });
            Disc(Y*.226f,Y,.025f,.422f,Steel);
        });
    }
}
