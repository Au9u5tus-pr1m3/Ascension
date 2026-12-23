public partial class Helios {
    float comfort,bedDim;
    readonly List<OmniLight3D> berthLights=new();
    // The upholstered return is at cabin x=2.36. Keep the bed, lamp and
    // rolled linen within x=2.28. Separate low plinth for the floating base.
    static readonly V BedSocket=new(1.605f,0,.944f);
    void Bunk(){
        Place(BedSocket,()=>{
            Round(new(.041f,.091f,0),new(1.052f,.182f,2.297f),.084f,Black,steps:6);
            Round(Y*.18f,new(1.256f,.146f,2.466f),.067f,Iron,steps:6);
            Round(Y*.235f,new(1.274f,.035f,2.473f),.016f,Brass,steps:5);
            Round(Y*.285f,new(1.26f,.098f,2.459f),.046f,Cocoa,steps:5);
            for(int j=-1;j<=1;j++){
                Round(new(-.62f,.192f,j*.777f),new(.047f,.148f,.758f),.021f,Deck);
                foreach(int s in sides)Stud(new(-.646f,.181f,j*.777f+s*.327f),-X,.017f);
                B(-.523f,.099f,j*.777f,.03f,.034f,.721f,Honey);
                Light(new(-.556f,.107f,j*.777f),Honey,.355f,.813f);
            }
            Round(Y*.437f,new(1.2f,.245f,2.398f),.107f,Ecru,steps:8,tint:.87f);
            foreach(float h in new[]{.376f,.497f})
                Rod(new(-.6f,h,-1.084f),new(-.6f,h,1.084f),.004f,Canvas);
            // Soft head bolster, cut well below the window line.
            Round(new(0,.557f,-1.268f),new(1.283f,.908f,.143f),.068f,Iron,steps:7);
            Round(new(0,.735f,-1.194f),new(1.202f,.481f,.109f),.052f,Nubuck,steps:6);
            CommitCabin();
            Animate(Y*.556f,t=>new T(Basis.FromScale(new(1,1-.134f*bedDim,1)),V.Zero),()=>Place(-Y*.556f,()=>{
                Pillow();CommitCabin();
            }));
            Animate(new(0,.52f,.291f),t=>Spin(rx(.042f*bedDim)),()=>Place(new(0,-.52f,-.291f),()=>{
                Drape(false);Drape(true);CommitCabin();
            }));
        });
        Place(new(2.397f,1.254f,.905f),ry(-pi/2),()=>{
            Round(-Z*.039f,new(3.177f,2.353f,.117f),.049f,Iron);
            Rim(V.Zero,3.036f,2.242f,.294f,.089f,.048f,Deck,6);
            Rim(Z*.033f,2.867f,2.097f,.271f,.018f,.02f,Brass,6);
            for(int i=-3;i<=3;i++){
                float x=i*.391f;
                Round(new(x,.051f,0),new(.384f,1.941f,.148f),.07f,Nubuck,steps:6,tint:.9f+.04f*Cos(i*2.53f));
                for(int j=-1;j<=1;j+=2)
                    Rod(new(x+j*.145f,-.857f,.073f),new(x+j*.145f,.937f,.073f),.0029f,Cloth);
            }
            Round(new(0,1.129f,.087f),new(2.855f,.191f,.398f),.062f,Iron);
            Round(new(0,1.032f,.119f),new(2.521f,.028f,.231f),.013f,Black);
            B(0,1.014f,.172f,2.422f,.014f,.028f,Honey);
            foreach(int i in sides){
                Light(new(i*.727f,.853f,.321f),Lamp,1.412f,2.16f);
                berthLights.Add(bulbs[^1].l);
            }
            CommitCabin();
            // Hinged reading light folds parallel to the bolster when resting.
            Disc(new(-1.176f,.204f,.131f),Z,.101f,.132f,Bronze);
            Animate(new(-1.176f,.205f,.194f),t=>Spin(ry(.962f*bedDim)),()=>{
                Rod(V.Zero,Z*.303f,.027f,Bronze);
                Disc(Z*.305f,Y,.057f,.094f,Iron);
                Round(new(.046f,0,.306f),new(.211f,.087f,.171f),.043f,Brass);
                Disc(new(.046f,-.042f,.306f),Y,.058f,.013f,Lamp);
                Light(new(.051f,-.106f,.311f),Lamp,1.021f,1.131f,true);
                berthLights.Add(bulbs[^1].l);
                CommitCabin();
            });
        });
    }
    void Pillow(){
        // Start with an oval rectangle, pinch its perimeter into a single
        // welt and flatten the underside against the mattress.
        const int w=86,h=54;
        V Shape(float u,float v,float side){
            float e=Max(0,(1-u*u)*(1-v*v)),s=Pow(e,.415f);
            float seam=.633f-.037f*v+.018f*Cos(u*5.3f)-.026f*u*u;
            float pleat=.013f*(Sin(33*u+v*8)+.54f*Sin(v*41-u*6))*Sin(s*pi)*Exp(-s*1.22f);
            float top=seam+.191f*s-.036f*Exp(-5*u*u-5*v*v)+pleat;
            float bottom=Max(.557f,seam-.136f*s);
            return new(.532f*u*(1-.058f*v*v)+.023f*v,side>0?top:bottom,-.807f+.309f*v*(1-.086f*u*u)-.034f*u);
        }
        V P(int i,int j,int n)=>Shape(2f*i/w-1,2f*j/h-1,n);
        foreach(int sign in sides){
            Patch(w,h,(i,j)=>P(i,j,sign),Ecru,sign>0,sign>0?1:.69f);
            int x=sign>0?w:0,z=sign>0?h:0;
            for(int i=0;i<w;i++)Rod(P(i,z,1),P(i+1,z,1),.0039f,Canvas);
            for(int j=0;j<h;j++)Rod(P(x,j,1),P(x,j+1,1),.0039f,Canvas);
        }
    }
    void Drape(bool turn){
        const int w=98;
        int length=turn?42:142;
        int mat=turn?Ecru:Weave;
        V Panel(int i,int j,float lining=0){
            float u=i/(float)w,v=j/(float)length;
            float lip=turn?.073f:0;
            float x=.563f-1.048f*Min(1,u/.715f);
            float z=turn?-.563f+.396f*v:-.318f+1.398f*Min(1,v/.87f);
            float a=Min(1,Max(0,u-.715f)/.15f)*pi*.5f;
            float b=turn?0:Min(1,Max(0,v-.87f)/.093f)*pi*.5f;
            float ca=Cos(a),sa=Sin(a),cb=Cos(b),sb=Sin(b);
            float drape=Smooth((u-.865f)/.135f),end=Smooth((v-.963f)/.037f);
            float grain=z+.058f*Sin(6*x+3*z)+.037f*Cos(4*z+6*x);
            float fold=.019f*Sin(17*grain+1.31f+x*3)*Exp(-2*Abs(z+.081f))+.009f*Sin(26*grain+.4f+x*5)
                 +.006f*Sin(63*grain+5*x)+.004f*Cos(51*x-28*z)+.012f*Sin(x*9-z*4);
            float ridge=.038f*Exp(-Pow(16*(grain-.107f+.197f*x),2))+.037f*Exp(-Pow(15*(grain-.724f-.107f*x),2));
            float billow=.032f*Cos(2.47f*x)*Sin(pi*v)+.022f*Sin(4*x+5*z);
            float loft=turn?.011f*Cos(9*x)+.016f*Sin(v*8+x*5):fold+ridge+billow;
            float seam=(turn?.024f:.018f)*Exp(-Pow((v-.96f)*27,2));
            float r=.152f+lip+loft+seam-lining;
            x-=r*sa*(1-.22f*sb)+.013f*drape*Sin(z*19);
            z+=r*sb*(1-.22f*sa)+.025f*Sin(6*x+v*3)+.029f*Cos(x*3+v);
            float y=.522f+r*ca*cb-drape*(.202f+.027f*Sin(z*8)+.019f*Cos(z*18))
                 -(turn?0:end*.122f*(1-drape))+.008f*Sin(11*z)*sa;
            if(turn){z-=.054f*u+.042f*Cos(5*x);y+=.011f*Sin(14*x);}
            return new(x,y,z);
        }
        Patch(w,length,(i,j)=>Panel(i,j),mat,false);
        // Return the edge along the actual cloth normal so the hem follows
        // the folds on the top, waterfall and foot of the bed.
        foreach(int end in new[]{0,length}){
            float dir=end==0?-1:1;
            Patch(w,10,(i,k)=>Panel(i,end,.023f*(1-Cos(k*pi/10)))+Z*(dir*.022f*Sin(k*pi/10)),mat,end!=0,.87f);
            for(int i=0;i<w;i++)Rod(Panel(i,end),Panel(i+1,end),.002f,turn?Canvas:Timber);
        }
        Patch(9,length,(k,j)=>Panel(w,j,.023f*(1-Cos(pi*k/9)))-Y*.022f*Sin(pi*k/9),mat,true,.79f);
        for(int j=0;j<length;j++)Rod(Panel(w-1,j),Panel(w-1,j+1),.0024f,turn?Canvas:Timber);
    }
}
