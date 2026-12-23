public partial class Helios {
    Env environment;
    DirectionalLight3D key,exteriorLight;
    void Vacuum(){
        var sky=solarSky=ShaderAt("sky");sky.SetShaderParameter("static_map",dust);
        sky.SetShaderParameter("sol_dir",SolDirection);
        sky.SetShaderParameter("disk_radius",SolarAngle);
        sky.SetShaderParameter("shell_radius",LatticeAngle);
        environment=new Env{BackgroundMode=Env.BGMode.Sky,Sky=new Sky{SkyMaterial=sky},
            AmbientLightSource=Env.AmbientSource.Color,AmbientLightColor=new Color("8d9db8"),AmbientLightEnergy=.225f,
            ReflectedLightSource=Env.ReflectionSource.Sky,
            TonemapMode=Env.ToneMapper.Aces,TonemapExposure=1.18f,TonemapWhite=4f,
            GlowEnabled=true,GlowBloom=.042f,GlowIntensity=.378f,GlowHdrThreshold=1.12f,
            SsilEnabled=true,SsilRadius=1.48f,SsilIntensity=.924f,
            SsaoEnabled=true,SsaoRadius=.615f,SsaoIntensity=2.31f,SsrEnabled=true,SsrMaxSteps=48};
        AddChild(new WorldEnvironment{Environment=environment});
        key=new DirectionalLight3D{LightColor=new Color("ffdeb5"),LightEnergy=3.42f,ShadowEnabled=true,
            DirectionalShadowMaxDistance=69,ShadowBias=.037f,ShadowNormalBias=1.4f};
        AddChild(key);key.LookAt(-SolDirection);
        bounce=new DirectionalLight3D{LightColor=new Color("91baff"),LightEnergy=.194f,ShadowEnabled=false};
        AddChild(bounce);bounce.LookAt(new V(-.71f,.41f,.48f));
        var rim=new DirectionalLight3D{LightColor=new Color("ffd397"),LightEnergy=.463f,ShadowEnabled=false};
        AddChild(rim);rim.LookAt(new V(-.95f,-.32f,-.63f));
        rim.Visible=false;exteriorLight=rim;
        worldMap=ShaderAt("ice");worldMap.SetShaderParameter("ice_noise",dust);
        neptune=ShaderAt("FirstLight/neptune");
        neptune.SetShaderParameter("grain",dust);
        neptune.SetShaderParameter("sunward",SolDirection);
        AddChild(orbitPlanet=new MeshInstance3D{Position=IceGiant,Mesh=new SphereMesh{Radius=OrbRadius,Height=2*OrbRadius,RadialSegments=320,Rings=192},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,MaterialOverride=neptune});
    }
    static float Width(float z)=>z<35?17.7f+.23f*z:z<=104?25.75f:z<132?25.75f-(z-104)*.151f:21.522f-(z-132)*.053f;
    static float Crest(float z)=>z<40?2.68f+.116f*z:z<=110?7.32f:7.32f-.05655f*(z-110);
    // Both outriggers have a full height service face. Omit the skin where
    // the port windows, transfer tubes and flight aperture meet it.
    void Spar(int s){
        Section(s<0?"Port body":"Starboard body",V.Zero);
        float[] stations={0,6,16,22,32,35,38,42,43,48,50,55,58,63,66,70,74,88,100,104,110,119,132,141,149,155};
        V Pt(float z,int k,float f){
            float x=Width(z),h=Crest(z),i=8.31f+Max(0,z-114)*.025f;
            V A(int j)=>j switch{
                0=>new(i,-2.61f,z),1=>new(i,h-1.53f,z),2=>new(i+1.69f,h,z),3=>new(x-2.67f,h,z),
                4=>new(x,Min(3.29f,h-1.21f),z),5=>new(x,-2.82f,z),
                6=>new(x-2.48f,-5.15f,z),_=>new(i+1.35f,-5.15f,z)};
            V v=A(k).Lerp(A((k+1)%8),f);v.X*=s;return v;
        }
        for(int u=0;u<stations.Length-1;u++){
            float lo=stations[u],hi=stations[u+1];
            bool cross=lo==38||lo==70||s<0&&lo==100;
            for(int j=0;j<8;j++){
                if(j==0&&cross)continue;
                if(j==4&&(s>0&&lo>=32&&lo<38||s<0&&lo>=55&&lo<63))continue;
                if(j==4&&((s>0&&lo>=50&&lo<66)||(s<0&&(lo==43||lo==70))))continue;
                V p=Pt(lo,j,0),q=Pt(lo,j,1),r=Pt(hi,j,1),h=Pt(hi,j,0);
                Face(p,q,r,h,Black);
                var normal=(q-p).Cross(h-p).Normalized()*(-s);
                int columns=j==2?5:j==4||j==6||j==0?3:1;
                for(int k=0;k<columns;k++){
                    int rows=(int)Ceiling((hi-lo)/Dice(2.4f,4.29f));
                    for(int n=0;n<rows;n++){
                        float a=Mathf.Lerp(lo,hi,n/(float)rows)+.041f,b=Mathf.Lerp(lo,hi,(n+1f)/rows)-.041f;
                        float e=(k+.012f)/columns,f=(k+.988f)/columns;
                        V aa=Pt(a,j,e),bb=Pt(a,j,f),cc=Pt(b,j,f),dd=Pt(b,j,e);
                        bool channel=j==4&&k==1||j==0&&k==1||j==2&&k==1&&(lo>=48||lo<16);
                        if(channel){
                            V c=(aa+bb)*.5f,d=(cc+dd)*.5f;
                            Beam(c,d,.89f,.36f,Iron,normal);
                            for(int l=0;l<6;l++){
                                float z=(l+.5f)/6;
                                Beam(aa.Lerp(dd,z),bb.Lerp(cc,z),.085f,.58f,Plate,normal);
                            }
                            if(j!=2)Beam(c.Lerp(d,.15f)+normal*.219f,c.Lerp(d,.56f)+normal*.219f,.056f,.045f,Honey,normal);
                            continue;
                        }
                        int tint=j==2&&s>0&&k==3?Yellow:j==2&&k!=1&&lo>6&&lo<141?(Dice()<.18f?Tin:Ivory):
                            j==0||j==6?Iron:Dice()>.53f?Plate:Iron;
                        if(s>0&&lo==22&&j==3)tint=Yellow;
                        var lift=normal*Dice(.055f,.174f);
                        Face(aa+lift,bb+lift,cc+lift,dd+lift,tint);
                        Face(aa,bb,bb+lift,aa+lift,Plate);Face(bb,cc,cc+lift,bb+lift,Black);
                        Face(cc,dd,dd+lift,cc+lift,Plate);Face(dd,aa,aa+lift,dd+lift,Iron);
                        if(b-a<1.2f)continue;
                        foreach(float o in new[]{.07f,.93f}){
                            var bolt=aa.Lerp(bb,o).Lerp(dd.Lerp(cc,o),.087f)+lift;
                            Disc(bolt,normal,.046f,.041f,Black,6);
                        }
                        if(Dice()<.42f){
                            var panel=aa.Lerp(bb,.46f).Lerp(dd.Lerp(cc,.46f),.57f)+lift;
                            Beam(panel-Z*.22f,panel+Z*.22f,.57f,.086f,tint==Ivory?Tin:Black,normal);
                        }
                    }
                }
            }
        }
        foreach(float z in new[]{38,70}){
            B(s*8.38f,4.54f,z+2,.23f,2.5f,4,Iron);
            B(s*8.38f,-2.05f,z+2,.23f,1.36f,4,Iron);
        }
        // Radiator fins flank the buried archive. Keep both window cuts clear.
        for(int j=0;j<194;j++){
            float z=2+.78f*j;
            if(s>0&&z>=31&&z<=39||s<0&&z>=54&&z<=64)continue;
            if(s>0&&z>49&&z<67||s<0&&(z>42&&z<49||z>69&&z<75))continue;
            float x=Width(z);
            B(s*(x+.13f),-2.38f,z,.29f,.51f,.765f,Black);
            B(s*(x+.285f),-2.38f,z,.032f,.123f,j%7==1?.61f:.275f,j%5==0?Steel:Honey);
            if(!(z>14&&z<33||z>79&&z<101||z>112&&z<130))continue;
            B(s*(x+.24f),.105f,z,.38f,4.23f,.87f,Void);
            B(s*(x+.43f),.105f,z,.46f,4.12f,.166f,j%9==0?Steel:Iron,rx(-.061f));
            B(s*(x+.56f),2.24f,z,.28f,.253f,.821f,Plate);
            if(j%4==1)B(s*(x+.691f),2.22f,z,.031f,.096f,.492f,Honey);
        }
        // A recessed row of service panels along the inner chine.
        for(int j=0;j<63;j++){
            float z=3.73f+j*2.348f;
            float h=Crest(z);
            if(Abs(z-40)<3||Abs(z-72)<3||s<0&&Abs(z-102)<3)continue;
            float x=s*(8.31f+Max(0,z-114)*.025f);
            B(x,.29f,z,.42f,1.084f,2.06f,Iron);
            B(x-s*.231f,.249f,z,.089f,.69f,1.87f,Black);
            for(int u=-2;u<=2;u++)B(x-s*.289f,.292f,z+u*.32f,.127f,.115f,.189f,(j+u)%4==0?Plate:Honey);
            if(z<16)continue;
            B(x-s*.17f,h-1.97f,z,.377f,.631f,2.23f,j%5==1?Plate:Iron);
            B(x-s*.36f,h-2.018f,z,.046f,.064f,1.66f,Honey);
            if(j%3==0){
                B(x-s*.43f,h-2.986f,z,.591f,2.55f,.444f,Plate);
                B(x-s*.72f,h-2.986f,z,.1f,2.41f,.226f,Iron);
                B(x-s*.78f,h-2.746f,z,.033f,.539f,.088f,Honey);
            }
        }
        // Paired braking jets face forward. The centre drive is mounted on the aft keel.
        V mid=new(s*13.02f,-.43f,0);
        for(int j=0;j<8;j++)Face(Pt(0,j,0),Pt(0,j,1),mid,mid,Black);
        foreach(int sign in sides)Nozzle(mid+X*(2.12f*sign),-Z,1.968f,false);
        var aft=new V(s*14.1f,-.12f,155);
        for(int j=0;j<8;j++)Face(Pt(155,j,0),Pt(155,j,1),aft,aft,Iron);
        foreach(int sign in sides)Nozzle(aft+X*(2.656f*sign),Z,2.43f,true);
        for(int j=0;j<36;j++){
            float z=18+j*3.72f;
            if(s<0&&Abs(z-102)<3.87f)continue;
            B(s*8.02f,-2.2f,z,.45f,2.42f,3.38f,Iron);
            for(int k=0;k<3;k++)B(s*7.72f,-2.62f+k*.323f,z,.2f,.105f,2.97f,(j+k)%5==0?Honey:Steel);
            B(s*8.24f,2.85f,z,.49f,.66f,1.31f,Black);
            B(s*7.972f,2.86f,z,.039f,.079f,.85f,Honey);
        }
    }
    void Body(){
        foreach(int s in sides)Spar(s);
        Section("Dorsal trench",V.Zero);
        B(0,-3.87f,84.74f,16.92f,1.14f,138.22f,Iron);
        for(int j=0;j<33;j++){
            float z=17.94f+j*4.22f;
            B(0,3.82f,z,8.64f,.63f,4.16f,j%6==0?Tin:Iron);
            B(0,4.22f,z,5.29f,.34f,4.08f,Plate);
            for(int k=0;k<6;k++){
                B(0,4.411f,z-1.38f+.47f*k,3.87f,.066f,.16f,Black);
                if(j%3==0)Animate(new(0,4.456f,z-1.412f+.47f*k),t=>Spin(rx(.18f+.931f*Value("heat"))),()=>{
                    B(0,0,-.139f,3.806f,.051f,.298f,Plate);
                    foreach(int m in sides)Disc(X*1.943f*m,X,.071f,.113f,Bronze,8);
                });
            }
            foreach(int s in sides){
                if(Abs(z-40)>3.87f&&Abs(z-72)>3.74f&&(s>0||Abs(z-102)>4.37f))B(s*4.05f,.06f,z,.45f,7.39f,4.24f,Black);
                B(s*3.88f,4.19f,z,.17f,.13f,3.94f,j%5==0?Honey:Steel);
                B(s*5.28f,-2.46f,z,1.49f,1.84f,4.09f,Plate);
                for(int q=0;q<3;q++)Line(new(s*(4.47f+.24f*q),3.77f-.21f*q,z-2.12f),new(s*(4.47f+.24f*q),3.77f-.21f*q,z+2.12f),.116f,q==1?Copper:Tin);
            }
        }
        for(int j=0;j<5;j++){
            float z=29+j*19.25f;
            foreach(int s in sides){
                B(0,5.09f,z+s*.492f,17.63f,.193f,.214f,Plate);
                B(0,5.969f,z+s*.492f,17.63f,.182f,.199f,Steel);
                B(0,5.881f,z+s*.581f,17.63f,.044f,.078f,Honey);
                B(7.61f*s,5.229f,z,1.833f,1.82f,1.89f,Iron);
                B(7.47f*s,6.158f,z,1.679f,.097f,1.57f,Plate);
                for(int k=-7;k<=6;k++){
                    float lo=k%2==0?5.12f:5.961f;
                    Beam(new(k,lo,z+s*.502f),new(k+1,11.08f-lo,z+s*.502f),.118f,.144f,Plate,Z);
                    B(k,lo,z+s*.598f,.109f,.081f,.043f,Lamp);
                    B(k,5.983f,z,.106f,.112f,.979f,Iron);
                }
            }
        }
        foreach(int s in sides){
            for(int j=0;j<18;j++){
                float z=118.27f+j*2.09f;
                B(s*4.371f,1.37f,z,.924f,5.739f,1.969f,Plate);
                B(s*4.84f,2.73f,z,.128f,1.184f,1.84f,Black);
                B(s*4.94f,2.673f,z,.137f,.144f,1.493f,Honey);
                B(s*4.78f,1.81f,z,.628f,.419f,.324f,Tin);
                B(s*6.411f,-.293f,z,2.952f,.476f,1.921f,Black);
            }
            for(int i=0;i<3;i++)Line(new(s*(5.42f+i*.62f),0,118),new(s*(5.42f+i*.62f),0,155),.233f,i==0?Bronze:Iron,3.58f);
            for(int j=0;j<10;j++){
                float z=126+j*2.75f;
                B(s*3.11f,4.501f,z,1.39f,.663f,2.694f,j%3==0?Iron:Plate);
                B(s*2.426f,4.561f,z,.169f,.21f,1.996f,Honey);
            }
        }
        B(0,4.91f,135,6.348f,1.774f,12.54f,Iron);
        B(0,5.968f,135,5.524f,.35f,11.92f,Plate);
        B(0,6.297f,136,3.934f,.549f,7.21f,Iron);
        for(int i=-6;i<=6;i++)B(i*.41f,5.331f,141.31f,.278f,.217f,.103f,i%3==0?Black:Honey);
        B(0,-.17f,154,9.31f,8.02f,12.5f,Iron);
        for(int j=0;j<6;j++)B(0,4.03f,153.8f+j,7.2f,.5f,.91f,j%2==0?Plate:Black);
        Nozzle(new(0,0,160),Z,3.81f,true);
        B(0,0,107,7.99f,7.97f,1,Iron);
        B(-8.38f,3.81f,102,.38f,4.12f,4,Iron);
        B(-8.38f,-2.52f,102,.38f,2.26f,4,Iron);
        ObservationSkin();
    }
}
