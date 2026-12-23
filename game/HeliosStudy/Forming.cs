public partial class Helios {
    // Sweep a closed, rounded rectangular section in a fixed tooling plane.
    // The cross-section stays square to the bend. No elbows made from overlapping cylinders.
    void Drawn(Func<float,V> path,V normal,float depth,float width,int mat,int cuts=24,int around=12,float shape=1,float wrinkle=0,float tint=1){
        for(int j=0;j<=cuts;j++){
            float u=j/(float)cuts;
            V p=path(u),dir=(path(Min(u+.001f,1))-path(Max(u-.001f,0))).Normalized();
            V b=dir.Cross(normal).Normalized(),a=b.Cross(dir);
            for(int i=0;i<=around;i++){
                float k=Tau*i/around;
                float ca=Cos(k),sa=Sin(k);
                if(Abs(ca)<.00001f)ca=0;if(Abs(sa)<.00001f)sa=0;
                V r=a*(depth*Power(ca,shape))+b*(width*Power(sa,shape));
                V n=(a*(Power(ca,2-shape)/depth)+b*(Power(sa,2-shape)/width)).Normalized();
                if(wrinkle>0){
                    float d=Sin(11*k+62*u)+Sin(19*k-97*u)+.7f*Sin(6*k+201*u);
                    r+=n*(wrinkle*d);
                    n=(n+wrinkle*13*(b*Cos(18*k+59*u)+dir*Sin(5*k-132*u))).Normalized();
                }
                int q=cv.Count;CV(p+r,n,mat,tint);
                if(j*i==0)continue;
                int h=q-around-2;
                Index(h,h+1,q);Index(h,q,q-1);
            }
        }
    }
    void Loom(V a,V b,V c,V d,V normal,float radius,int m,int steps=20,int radial=8,float tint=1){
        Drawn(t=>a.BezierInterpolate(b,c,d,t),normal,radius,radius,m,steps,radial,tint:tint);
    }
    void Race(V center,V axis,float radius,float height,float radial,int m,int cuts=80,float start=0,float span=Tau){
        var b=Along(axis);
        Drawn(t=>center+b*(ry(start+t*span)*Z)*radius,axis,height*.5f,radial*.5f,m,cuts,16,.28f);
    }
    void Socket(V p,V axis,float r){
        Disc(p,axis,r,.011f,Black);
        Disc(p+axis*.005f,axis,r*.743f,.014f,Steel);
        Disc(p+axis*.012f,axis,r*.386f,.004f,Void,6);
    }
    void ServiceCover(V p,float h,float w,int mat,bool stripe=false){
        Round(p,new(.078f,h,w),.026f,mat,steps:2);
        foreach(int i in sides)foreach(int k in sides)
            Socket(p+new V(.04f,i*(h*.5f-.044f),k*(w*.5f-.044f)),X,.016f);
        if(stripe)Box(p+new V(.04f,h*.244f,w*.35f),new(.005f,.132f,.029f),Yellow,rx(-.78f));
    }
    // Ridged porcelain feed-through with metal terminals.
    void Insulator(V p,float r){
        Disc(p,Y,.74f*r,3.1f*r,Ivory);
        for(int j=-1;j<=1;j++)Disc(p+Y*(j*.83f*r),Y,1.08f*r,.285f*r,Ivory);
        foreach(int k in sides){
            Disc(p+Y*(k*1.37f*r),Y,.908f*r,.259f*r,Ivory);
            Disc(p+Y*(k*1.704f*r),Y,.717f*r,.421f*r,Bronze,6);
        }
    }
}
