// Pictures made of grains: millions of small opaque discs with depth, a real shutter, a real lens and one raking light.
// gcc -O3 -march=native -ffast-math -fopenmp -shared -fPIC -o grains.so grains.c -lm
#include <math.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include <omp.h>
#define MIN(a,b) ((a)<(b)?(a):(b))
#define MAX(a,b) ((a)>(b)?(a):(b))
static inline float clampf(float x,float a,float b){return x<a?a:x>b?b:x;}

static inline uint64_t pack(float r,float g,float b){ // square root coded, up to 16
    uint64_t R=(uint64_t)(sqrtf(clampf(r,0,16)*(1.f/16))*65535.f),G=(uint64_t)(sqrtf(clampf(g,0,16)*(1.f/16))*65535.f),B=(uint64_t)(sqrtf(clampf(b,0,16)*(1.f/16))*65535.f);
    return R|(G<<16)|(B<<32)|(1ull<<48);
}

typedef struct { float u,v,z,r; } prj;

// cam: right xyz, up xyz, forward xyz, position xyz, focal px, cx, cy
static inline void look(const float*c,float x,float y,float z,float*u,float*v,float*w){
    x-=c[9];y-=c[10];z-=c[11]; *u=c[0]*x+c[1]*y+c[2]*z; *v=c[3]*x+c[4]*y+c[5]*z; *w=c[6]*x+c[7]*y+c[8]*z;
}

/* p0,p1: where each grain is when the shutter opens and closes. col: lit colour. rad: radius in world units. rnd: one random number per grain.
   lens: S pairs on the unit disc. acc: H*W*3 mean colour, cov: H*W share of the shutter time in which something was there, zav: mean depth */
void splat(int64_t n,const float*p0,const float*p1,const float*col,const float*rad,const float*rnd,const float*cam0,const float*cam1,
           int W,int H,int S,const float*lens,const float*jit,float aperture,float zfocus,float znear,float*acc,float*cov,float*zav)
{
    uint64_t*pc=malloc(n*8);
    #pragma omp parallel for schedule(static)
    for(int64_t i=0;i<n;i++) pc[i]=pack(col[3*i],col[3*i+1],col[3*i+2]);
    int64_t P=(int64_t)W*H; memset(acc,0,P*12); memset(cov,0,P*4); memset(zav,0,P*4);
    #pragma omp parallel
    {
        float*z=malloc(P*4); uint64_t*c=malloc(P*8); float*a=calloc(P*3,4),*cv=calloc(P,4),*za=calloc(P,4);
        #pragma omp for schedule(dynamic,1)
        for(int s=0;s<S;s++){
            float k=(s+.5f)/S,q=1-k; float cam[15]; for(int j=0;j<15;j++) cam[j]=cam0[j]*q+cam1[j]*k;
            float F=cam[12],cx=cam[13]+jit[2*s],cy=cam[14]+jit[2*s+1],lx=lens[2*s],ly=lens[2*s+1];
            for(int64_t i=0;i<P;i++) z[i]=1e30f; memset(c,0,P*8);
            enum{B=512}; float U[B],V[B],R[B],Z[B];
            for(int64_t b=0;b<n;b+=B){
                int m=(int)MIN((int64_t)B,n-b); const float*A=p0+3*b,*E=p1+3*b,*rr=rad+b,*rn=rnd+b;
                #pragma omp simd
                for(int i=0;i<m;i++){
                    float x=A[3*i]*q+E[3*i]*k-cam[9],y=A[3*i+1]*q+E[3*i+1]*k-cam[10],w=A[3*i+2]*q+E[3*i+2]*k-cam[11];
                    float u=cam[0]*x+cam[1]*y+cam[2]*w,v=cam[3]*x+cam[4]*y+cam[5]*w,d=cam[6]*x+cam[7]*y+cam[8]*w;
                    float id=1.f/(d>1e-4f?d:1e-4f); float coc=aperture*F*(1.f/zfocus-id); // px: radius of the blur
                    float th=rn[i]*6.2831853f; float cs=1-th*th*.5f; (void)cs;
                    // each grain turns the lens pattern by an angle of its own, so that a few samples look like a smooth blur
                    float t=rn[i]*2-1, ca=1-2*t*t, sa=2*t*sqrtf(MAX(0.f,1-t*t))*(rn[i]*7919.f-floorf(rn[i]*7919.f)>.5f?1.f:-1.f);
                    U[i]=cx+F*u*id+coc*(lx*ca-ly*sa); V[i]=cy-F*v*id+coc*(lx*sa+ly*ca); R[i]=F*rr[i]*id; Z[i]=d;
                }
                for(int i=0;i<m;i++){
                    float d=Z[i]; if(d<znear||R[i]<=0) continue; float r=R[i],u=U[i],v=V[i];
                    if(u<-r||v<-r||u>W+r||v>H+r) continue;
                    if(r<.72f){ // smaller than a pixel: there only part of the time
                        if(r<.5f){ float h=rnd[b+i]*157.31f+s*.61803399f; h-=floorf(h); if(h>4*r*r) continue; }
                        int x=(int)floorf(u),y=(int)floorf(v); if(x<0||y<0||x>=W||y>=H) continue; int64_t o=(int64_t)y*W+x; if(d<z[o]){z[o]=d;c[o]=pc[b+i];}
                    } else {
                        if(r>14) r=14; float r2=r*r; int y0=MAX(0,(int)ceilf(v-r-.5f)),y1=MIN(H-1,(int)floorf(v+r-.5f));
                        for(int y=y0;y<=y1;y++){ float dy=y+.5f-v,h=r2-dy*dy; if(h<0) continue; h=sqrtf(h); int x0=MAX(0,(int)ceilf(u-h-.5f)),x1=MIN(W-1,(int)floorf(u+h-.5f)); int64_t o=(int64_t)y*W; for(int x=x0;x<=x1;x++) if(d<z[o+x]){z[o+x]=d;c[o+x]=pc[b+i];} }
                    }
                }
            }
            #pragma omp simd
            for(int64_t i=0;i<P;i++){ uint64_t e=c[i]; float r=(float)(uint32_t)(e&0xffff)*(4.f/65535),g=(float)(uint32_t)((e>>16)&0xffff)*(4.f/65535),l=(float)(uint32_t)((e>>32)&0xffff)*(4.f/65535),h=(float)(uint32_t)(e>>48); a[3*i]+=r*r;a[3*i+1]+=g*g;a[3*i+2]+=l*l;cv[i]+=h;za[i]+=h>0?z[i]:0.f; }
        }
        #pragma omp critical
        { float k=1.f/S; for(int64_t i=0;i<P*3;i++) acc[i]+=a[i]*k; for(int64_t i=0;i<P;i++){cov[i]+=cv[i]*k; zav[i]+=za[i];} }
        free(z);free(c);free(a);free(cv);free(za);
    }
    for(int64_t i=0;i<P;i++) zav[i]=cov[i]>0?zav[i]/(cov[i]*S):1e9f;
    free(pc);
}

// depth from the light. M: 3 axes (x,y,depth) and an origin; ext: half size of the map in world units
void shadowmap(int64_t n,const float*p,const float*rad,const float*M,float ext,int R,float*sm)
{
    for(int64_t i=0;i<(int64_t)R*R;i++) sm[i]=1e30f; float k=R/(2*ext);
    int T=omp_get_max_threads(); float**t=malloc(T*sizeof(float*)); t[0]=sm;
    #pragma omp parallel
    {
        int id=omp_get_thread_num(); float*m=sm; if(id>0){ m=malloc((int64_t)R*R*4); for(int64_t i=0;i<(int64_t)R*R;i++) m[i]=1e30f; t[id]=m; }
        #pragma omp for schedule(static)
        for(int64_t i=0;i<n;i++){
            if(rad[i]<=0) continue; float x=p[3*i]-M[9],y=p[3*i+1]-M[10],w=p[3*i+2]-M[11];
            float u=(M[0]*x+M[1]*y+M[2]*w)*k+R*.5f,v=(M[3]*x+M[4]*y+M[5]*w)*k+R*.5f,d=M[6]*x+M[7]*y+M[8]*w;
            int a=(int)floorf(u-.5f),b=(int)floorf(v-.5f); if(a<0||b<0||a>=R-1||b>=R-1) continue; int64_t o=(int64_t)b*R+a;
            if(d<m[o])m[o]=d; if(d<m[o+1])m[o+1]=d; if(d<m[o+R])m[o+R]=d; if(d<m[o+R+1])m[o+R+1]=d;
        }
        #pragma omp barrier
        #pragma omp for schedule(static)
        for(int64_t i=0;i<(int64_t)R*R;i++) for(int j=1;j<omp_get_num_threads();j++) if(t[j][i]<sm[i]) sm[i]=t[j][i];
        if(id>0) free(m);
    }
    free(t);
}

// how much sand stands round about: a coarse grid, softened
static void blur1(float*g,int nx,int ny,int nz,int r){
    float w=1.f/(2*r+1);
    #pragma omp parallel
    { float*t=malloc(sizeof(float)*(MAX(nx,MAX(ny,nz))+2*r+2));
    #pragma omp for
    for(int z=0;z<nz;z++) for(int y=0;y<ny;y++){ float*l=g+((int64_t)z*ny+y)*nx; float s=0; for(int i=0;i<=r&&i<nx;i++) s+=l[i]; for(int x=0;x<nx;x++){ t[x]=s*w; if(x+r+1<nx)s+=l[x+r+1]; if(x-r>=0)s-=l[x-r]; } memcpy(l,t,nx*4); }
    #pragma omp for
    for(int z=0;z<nz;z++) for(int x=0;x<nx;x++){ float*l=g+((int64_t)z*ny)*nx+x; float s=0; for(int i=0;i<=r&&i<ny;i++) s+=l[(int64_t)i*nx]; for(int y=0;y<ny;y++){ t[y]=s*w; if(y+r+1<ny)s+=l[(int64_t)(y+r+1)*nx]; if(y-r>=0)s-=l[(int64_t)(y-r)*nx]; } for(int y=0;y<ny;y++) l[(int64_t)y*nx]=t[y]; }
    #pragma omp for
    for(int y=0;y<ny;y++) for(int x=0;x<nx;x++){ int64_t st=(int64_t)ny*nx; float*l=g+(int64_t)y*nx+x; float s=0; for(int i=0;i<=r&&i<nz;i++) s+=l[i*st]; for(int z=0;z<nz;z++){ t[z]=s*w; if(z+r+1<nz)s+=l[(z+r+1)*st]; if(z-r>=0)s-=l[(z-r)*st]; } for(int z=0;z<nz;z++) l[z*st]=t[z]; }
    free(t);} }
void density(int64_t n,const float*p,const float*rad,const float*lo,float cell,int nx,int ny,int nz,int r,float*g)
{
    int64_t N=(int64_t)nx*ny*nz; memset(g,0,N*4); float k=1.f/cell,v=k*k*k*4.19f;
    for(int64_t i=0;i<n;i++){ int x=(int)((p[3*i]-lo[0])*k),y=(int)((p[3*i+1]-lo[1])*k),z=(int)((p[3*i+2]-lo[2])*k); if(x<0||y<0||z<0||x>=nx||y>=ny||z>=nz) continue; g[((int64_t)z*ny+y)*nx+x]+=v*rad[i]*rad[i]*rad[i]; }
    #pragma omp parallel for
    for(int64_t i=0;i<N;i++) g[i]=MIN(g[i],1.f); // a full cell is full
    blur1(g,nx,ny,nz,r); blur1(g,nx,ny,nz,r);
}

/* key: direction to the light (3), colour (3); rim: direction (3), colour (3); fill from above (3) and from below (3); eye (3); rough, gloss, sparkle, ambient reach.
   emi: light of its own (3 per grain), or NULL. loose: 0 lying in the surface, 1 tumbling in the air */
void shade(int64_t n,const float*p,const float*nr,const float*alb,const float*rnd,const float*emi,const float*loose,const float*L,const float*M,float ext,int R,const float*sm,float bias,
           const float*lo,float cell,int nx,int ny,int nz,const float*g,float aok,float t,float*out)
{
    const float*key=L,*kc=L+3,*rim=L+6,*rc=L+9,*fu=L+12,*fd=L+15,*eye=L+18; float rough=L[21],gloss=L[22],spark=L[23],reach=L[24],wrap=L[25],pen=L[26]; float k=R/(2*ext),ic=1.f/cell;
    #pragma omp parallel for schedule(static)
    for(int64_t i=0;i<n;i++){
        const float*q=p+3*i; float r=rnd[i]; float h1=r*917.13f,h2=r*3571.7f,h3=r*7919.3f; h1=(h1-floorf(h1))*2-1;h2=(h2-floorf(h2))*2-1;h3=(h3-floorf(h3))*2-1;
        float lo_=loose?loose[i]:0.f; float ro=rough+lo_*1.6f; float nx_=nr[3*i]+ro*h1,ny_=nr[3*i+1]+ro*h2,nz_=nr[3*i+2]+ro*h3;
        if(lo_>.01f){ float a=t*(3+9*(h1+1))+r*40; float s=sinf(a),c=cosf(a); nx_+=lo_*s*1.5f; ny_+=lo_*c*1.5f; nz_+=lo_*sinf(a*.73f+h2)*1.5f; }
        float il=1.f/sqrtf(nx_*nx_+ny_*ny_+nz_*nz_+1e-9f); nx_*=il;ny_*=il;nz_*=il;
        // shadow, four taps spread by the grain's own dice
        float x=q[0]-M[9],y=q[1]-M[10],w=q[2]-M[11]; float u=(M[0]*x+M[1]*y+M[2]*w)*k+R*.5f,v=(M[3]*x+M[4]*y+M[5]*w)*k+R*.5f,d=M[6]*x+M[7]*y+M[8]*w-bias; float sh=0;
        for(int j=0;j<4;j++){ float ox=pen*(j&1?h1:-h2),oy=pen*(j&2?h3:-h1); int a=(int)(u+ox),b=(int)(v+oy); if(a<0||b<0||a>=R||b>=R){sh+=.25f;continue;} sh+=d<sm[(int64_t)b*R+a]?.25f:0.f; }
        float ao=1; { float gx=(q[0]+nr[3*i]*reach-lo[0])*ic-.5f,gy=(q[1]+nr[3*i+1]*reach-lo[1])*ic-.5f,gz=(q[2]+nr[3*i+2]*reach-lo[2])*ic-.5f; int a=(int)gx,b=(int)gy,c=(int)gz; if(gx>=0&&gy>=0&&gz>=0&&a<nx-1&&b<ny-1&&c<nz-1){ float fx=gx-a,fy=gy-b,fz=gz-c; const float*e=g+((int64_t)c*ny+b)*nx+a; int64_t sy=nx,sz=(int64_t)nx*ny;
            float c00=e[0]*(1-fx)+e[1]*fx,c10=e[sy]*(1-fx)+e[sy+1]*fx,c01=e[sz]*(1-fx)+e[sz+1]*fx,c11=e[sz+sy]*(1-fx)+e[sz+sy+1]*fx; float de=(c00*(1-fy)+c10*fy)*(1-fz)+(c01*(1-fy)+c11*fy)*fz; ao=expf(-aok*de); } }
        float nl=nx_*key[0]+ny_*key[1]+nz_*key[2]; float di=MAX(0.f,(nl+wrap)/(1+wrap))*sh;
        float ex=eye[0]-q[0],ey=eye[1]-q[1],ez=eye[2]-q[2],el=1.f/sqrtf(ex*ex+ey*ey+ez*ez+1e-9f); ex*=el;ey*=el;ez*=el;
        float hx=ex+key[0],hy=ey+key[1],hz=ez+key[2],hl=1.f/sqrtf(hx*hx+hy*hy+hz*hz+1e-9f); float nh=MAX(0.f,(nx_*hx+ny_*hy+nz_*hz)*hl); float s2=nh*nh;s2*=s2;s2*=s2;s2*=s2; float sp=gloss*s2; // ^16
        if(spark>0){ float f=r*61.7f; f-=floorf(f); if(f<.09f){ float a=nh*nh;a*=a;a*=a;a*=a;a*=a;a*=a; sp+=spark*a*(f<.02f?3.f:1.f); } } // ^64: a few grains are mirrors
        float ri=MAX(0.f,nx_*rim[0]+ny_*rim[1]+nz_*rim[2]); float fr=1-MAX(0.f,nr[3*i]*ex+nr[3*i+1]*ey+nr[3*i+2]*ez); ri*=(.25f+.75f*fr*fr)*ao;
        float up=.5f+.5f*ny_; const float*A=alb+3*i; float lum=.3f*A[0]+.5f*A[1]+.2f*A[2]; float var=.82f+.36f*(h2*.5f+.5f);
        for(int j=0;j<3;j++){ float li=kc[j]*di+(fu[j]*up+fd[j]*(1-up))*ao; out[3*i+j]=var*(A[j]*li+(.55f*A[j]+.45f*lum)*rc[j]*ri)+kc[j]*sp*sh*(.35f+.65f*A[j]); }
        if(emi) for(int j=0;j<3;j++) out[3*i+j]+=emi[3*i+j];
    }
}

/* swirl: a flow without sources, the sum of a few turning waves. Adds amp[i]*flow(p*freq,t) to p */
void swirl(int64_t n,float*p,const float*amp,float freq,float t,int oct)
{
    static const float K[12][3]={{1.1f,.3f,-.7f},{-.5f,1.2f,.6f},{.7f,-.9f,1.0f},{-1.3f,-.4f,.5f},{2.3f,1.1f,-1.7f},{-1.9f,2.2f,.8f},{1.2f,-2.4f,1.9f},{-2.6f,-.7f,-1.4f},{4.7f,-2.1f,3.3f},{-3.6f,4.4f,2.7f},{2.9f,3.8f,-4.6f},{-4.9f,-3.1f,2.2f}};
    static const float A[12][3]={{.2f,.9f,.4f},{.8f,.1f,.6f},{.5f,.6f,-.3f},{.1f,-.7f,.7f},{.6f,.2f,.7f},{-.3f,.5f,.8f},{.9f,.3f,.1f},{.2f,.8f,-.5f},{.4f,.7f,.6f},{.7f,-.2f,.7f},{-.5f,.6f,.6f},{.3f,.9f,-.2f}};
    float X[12][3],G[12]; int m=4*oct; for(int j=0;j<m;j++){ const float*k=K[j],*a=A[j]; X[j][0]=k[1]*a[2]-k[2]*a[1]; X[j][1]=k[2]*a[0]-k[0]*a[2]; X[j][2]=k[0]*a[1]-k[1]*a[0]; float l=1.f/sqrtf(X[j][0]*X[j][0]+X[j][1]*X[j][1]+X[j][2]*X[j][2]); float w=j<4?.5f:j<8?.26f:.14f; for(int c=0;c<3;c++) X[j][c]*=l*w; G[j]=t*(.7f+.23f*j)+j*1.7f; }
    #pragma omp parallel for schedule(static)
    for(int64_t i=0;i<n;i++){ float a=amp[i]; if(a<=1e-6f&&a>=-1e-6f) continue; float x=p[3*i]*freq,y=p[3*i+1]*freq,z=p[3*i+2]*freq,dx=0,dy=0,dz=0; for(int j=0;j<m;j++){ float s=cosf(K[j][0]*x+K[j][1]*y+K[j][2]*z+G[j]); dx+=X[j][0]*s;dy+=X[j][1]*s;dz+=X[j][2]*s; } p[3*i]+=a*dx;p[3*i+1]+=a*dy;p[3*i+2]+=a*dz; }
}

// dust out of focus: soft discs of light laid over the picture. e: x y z r(world) and colour
void bokeh(int n,const float*e,const float*cam,int W,int H,float aperture,float zfocus,const float*zav,float*acc)
{
    float F=cam[12];
    for(int i=0;i<n;i++){ const float*q=e+7*i; float u,v,d; look(cam,q[0],q[1],q[2],&u,&v,&d); if(d<.02f) continue; float id=1/d,x=cam[13]+F*u*id,y=cam[14]-F*v*id,rg=F*q[3]*id,c=fabsf(aperture*F*(1/zfocus-id)),r=sqrtf(rg*rg+c*c+.36f); if(r>170||x<-r||y<-r||x>W+r||y>H+r) continue;
        float k=rg*rg/(r*r); int x0=MAX(0,(int)(x-r-1)),x1=MIN(W-1,(int)(x+r+1)),y0=MAX(0,(int)(y-r-1)),y1=MIN(H-1,(int)(y+r+1)); float edge=1/MAX(1.f,r*.16f);
        for(int b=y0;b<=y1;b++) for(int a=x0;a<=x1;a++){ float dx=a+.5f-x,dy=b+.5f-y,l=sqrtf(dx*dx+dy*dy); float w=clampf((r-l)*edge+.5f,0,1); if(w<=0) continue; int64_t o=(int64_t)b*W+a; if(d>zav[o]+.02f) w*=.12f; w*=k*(.8f+.35f*l/r); acc[3*o]+=q[4]*w;acc[3*o+1]+=q[5]*w;acc[3*o+2]+=q[6]*w; } }
}

void copies(int m,const int64_t*from,const int32_t*k,const int64_t*to,const float*T /* x y z sin cos sx sy sz grow floor dim -- 11 */,const float*p,const float*nr,const float*a,const float*r,const float*u,const float*e,float*P,float*N,float*A,float*Rr,float*U,float*E)
{
    #pragma omp parallel for schedule(dynamic,1)
    for(int j=0;j<m;j++){ const float*t=T+11*j; int64_t f=from[j],o=to[j]; float s=t[3],c=t[4]; for(int i=0;i<k[j];i++,f++,o++){ float x=p[3*f]*t[5],y=p[3*f+1]*t[6],z=p[3*f+2]*t[7]; P[3*o]=t[0]+c*x+s*z;P[3*o+1]=t[1]+y;P[3*o+2]=t[2]-s*x+c*z; float nx=nr[3*f],nz=nr[3*f+2]; N[3*o]=c*nx+s*nz;N[3*o+1]=nr[3*f+1];N[3*o+2]=-s*nx+c*nz; for(int q=0;q<3;q++){A[3*o+q]=a[3*f+q]*t[10]; E[3*o+q]=e[3*f+q]*t[10];} Rr[o]=P[3*o+1]<t[9]?0.f:r[f]*t[8]; U[o]=u[f]; } }
}
/* small lamps inside a picture, no shadows: q: m times x y z, r g b, reach. Adds to the grains' own light */
void lamps(int64_t n,const float*p,const float*nr,const float*alb,int m,const float*q,float*e)
{
    #pragma omp parallel for schedule(static)
    for(int64_t i=0;i<n;i++) for(int j=0;j<m;j++){ const float*l=q+7*j; float x=l[0]-p[3*i],y=l[1]-p[3*i+1],z=l[2]-p[3*i+2],d2=x*x+y*y+z*z,R2=l[6]*l[6]; if(d2>R2) continue; float d=1.f/sqrtf(d2+1e-6f),c=(nr[3*i]*x+nr[3*i+1]*y+nr[3*i+2]*z)*d; c=c>0?c:0; float f=1-d2/R2; f*=f*(.12f+.88f*c)/(d2/R2*14+.25f); for(int k=0;k<3;k++) e[3*i+k]+=alb[3*i+k]*l[3+k]*f; }
}
