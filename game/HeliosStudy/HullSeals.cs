public partial class Helios {
    // The exterior owns the frame, jambs and glazing even when the inboard
    // service tunnel has been culled. The glass shader changes on the hull side.
    void ObservationSkin(){
        Section("Window pressure frames",V.Zero);
        // Close the taper between the rectangular window and the sloping bow.
        foreach(int s in sides)B(25.447f,.224f,35+3*s,.892f,6.175f,.139f,Iron);
        B(25.458f,-2.739f,35,.865f,.22f,6.05f,Iron);
        B(25.397f,3.277f,35,.928f,.193f,6.05f,Iron);
    }
    // Use the same clock in both directions. The shuttle is stationary
    // until all three leaves on either side have telescoped into their jambs.
    static float Aperture(float k)=>Smooth(k/.212f)*Smooth((.857f-k)/.233f);
    static float FlightTravel(float k)=>Smooth((k-.219f)/.781f);
    float Hatch(float k)=>Max(Aperture(k),Value("dock"));
    void HangarLocks(){
        Section("Telescoping launch doors",new(26,0,58));
        B(25.849f,-1.386f,58,.538f,3.019f,16.114f,Iron);
        B(25.816f,3.393f,58,.447f,.329f,16.176f,Plate);
        B(25.937f,1.693f,58,.045f,3.209f,1.88f,Visor);
        foreach(int s in sides){
            float z=58+s*3.6f;
            string id=s<0?"launch":"scout";
            B(25.952f,1.701f,58+s*6.99f,.489f,3.246f,2.134f,Iron);
            B(25.927f,1.701f,58+s*.924f,.472f,3.237f,.279f,Plate);
            B(26.144f,.148f,z,.197f,.149f,5.675f,Plate);
            B(26.191f,.182f,z,.089f,.034f,5.535f,Bronze);
            for(int k=-5;k<=5;k++)B(26.149f,-.216f,z+k*.464f,.088f,.071f,.213f,k%3==0?Lamp:Honey);
            B(26.06f,3.457f,z,.527f,.492f,5.785f,Black);
            Mark(s<0?"01":"02",new(26.349f,3.452f,z),.311f,pi/2);
            foreach(int d in sides){
                B(26.304f,3.44f,z+d*1.502f,.051f,.045f,1.762f,Honey);
                B(26.073f,1.682f,z+d*2.636f,.497f,3.122f,.257f,Plate);
                for(int j=0;j<10;j++)B(26.324f,.359f+.283f*j,z+d*2.638f,.046f,.102f,.203f,Yellow,rx(.358f));
                for(int i=0;i<3;i++){
                    float depth=i*.11f,home=.446f+i*.865f,distance=(2.989f-home)*d;
                    Animate(new(25.775f+depth,1.699f,z+home*d),t=>Shift(Z*distance*Hatch(Value(id))),()=>{
                        Box(V.Zero,new(.103f,3.162f,.931f),Black,square:true);
                        for(int k=-1;k<=1;k++){
                            B(0,k*1.023f,0,.139f,.992f,.849f,k==0?Plate:Iron);
                            foreach(int a in sides){
                                if(i==0)B(.071f*a,k*1.023f,d*-.405f,.033f,.926f,.031f,Bronze);
                                if(i==2)B(.071f*a,k*1.023f,d*.285f,.031f,.912f,.108f,Yellow);
                                B(.078f*a,k*1.023f+.389f,0,.018f,.057f,.355f,Black);
                                B(.094f*a,k*1.023f+.391f,0,.014f,.02f,.192f,k==0?Honey:Tin);
                            }
                        }
                    });
                }
            }
            Light(new(27.135f,2.886f,z),Lamp,4.327f,5.35f);
            Light(new(24.775f,1.771f,z),Lamp,2.63f,3.98f);
        }
    }
}
