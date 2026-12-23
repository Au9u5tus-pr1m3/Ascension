// small z-buffer renderer for looking at sculpts. gcc -O3 -march=native -fPIC -shared -fopenmp-simd raster.c -o raster.so
#include <math.h>
#include <stdlib.h>
#include <string.h>
static inline float mn(float a,float b){return a<b?a:b;} static inline float mx(float a,float b){return a>b?a:b;}
// p: nv*3 pixel x, pixel y, depth (positive, larger is farther). persp: interpolate with 1/z. cull: 1 drop back faces (clockwise on screen, y down)
void raster(int w,int h,int nt,const int*t,const float*p,int persp,int cull,float*zb,int*id,float*bc){
  for(int i=0;i<w*h;i++){zb[i]=1e30f;id[i]=-1;}
  for(int k=0;k<nt;k++){const float*a=p+3*t[3*k],*b=p+3*t[3*k+1],*c=p+3*t[3*k+2]; if(a[2]<=1e-4f||b[2]<=1e-4f||c[2]<=1e-4f)continue;
    float ar=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]); if(ar==0)continue; if(cull&&ar>0)continue; float ia=1.f/ar;
    int x0=(int)floorf(mx(0,mn(a[0],mn(b[0],c[0])))),x1=(int)ceilf(mn(w-1,mx(a[0],mx(b[0],c[0])))),y0=(int)floorf(mx(0,mn(a[1],mn(b[1],c[1])))),y1=(int)ceilf(mn(h-1,mx(a[1],mx(b[1],c[1]))));
    float iza=1/a[2],izb=1/b[2],izc=1/c[2];
    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){float px=x+.5f,py=y+.5f; float u=((c[0]-b[0])*(py-b[1])-(c[1]-b[1])*(px-b[0]))*ia,v=((a[0]-c[0])*(py-c[1])-(a[1]-c[1])*(px-c[0]))*ia,q=1-u-v; if(u<-1e-6f||v<-1e-6f||q<-1e-6f)continue;
      float z; if(persp){float iz=u*iza+v*izb+q*izc; z=1/iz; u*=iza*z;v*=izb*z;} else z=u*a[2]+v*b[2]+q*c[2];
      int i=y*w+x; if(z<zb[i]){zb[i]=z;id[i]=k;bc[2*i]=u;bc[2*i+1]=v;}}}
}
// ambient occlusion: nd directions (unit, pointing to the sky), depth maps of res*res. out: nv, bent: nv*3
void ao(int nv,const float*v,const float*n,int nt,const int*t,int nd,const float*dir,int res,float bias,float*out,float*bent){
  float c[3]={0,0,0},r=0; float lo[3]={1e9,1e9,1e9},hi[3]={-1e9,-1e9,-1e9}; for(int i=0;i<nv;i++)for(int k=0;k<3;k++){lo[k]=mn(lo[k],v[3*i+k]);hi[k]=mx(hi[k],v[3*i+k]);} for(int k=0;k<3;k++)c[k]=(lo[k]+hi[k])/2; for(int i=0;i<nv;i++){float d=0;for(int k=0;k<3;k++)d+=(v[3*i+k]-c[k])*(v[3*i+k]-c[k]);r=mx(r,d);} r=sqrtf(r)*1.001f;
  float*z=malloc(sizeof(float)*res*res),*q=malloc(sizeof(float)*3*nv),*wsum=calloc(nv,sizeof(float)); memset(out,0,sizeof(float)*nv); memset(bent,0,sizeof(float)*3*nv);
  for(int d=0;d<nd;d++){const float*D=dir+3*d; float ax[3]={fabsf(D[1])<.9f?0:1,fabsf(D[1])<.9f?1:0,0}; float X[3]={ax[1]*D[2]-ax[2]*D[1],ax[2]*D[0]-ax[0]*D[2],ax[0]*D[1]-ax[1]*D[0]}; float l=1/sqrtf(X[0]*X[0]+X[1]*X[1]+X[2]*X[2]); for(int k=0;k<3;k++)X[k]*=l; float Y[3]={D[1]*X[2]-D[2]*X[1],D[2]*X[0]-D[0]*X[2],D[0]*X[1]-D[1]*X[0]};
    float s=res/(2*r); for(int i=0;i<nv;i++){float x=0,y=0,zz=0;for(int k=0;k<3;k++){float e=v[3*i+k]-c[k];x+=e*X[k];y+=e*Y[k];zz+=e*D[k];} q[3*i]=(x+r)*s;q[3*i+1]=(y+r)*s;q[3*i+2]=zz;}
    for(int i=0;i<res*res;i++)z[i]=-1e30f;
    for(int k=0;k<nt;k++){const float*a=q+3*t[3*k],*b=q+3*t[3*k+1],*e=q+3*t[3*k+2]; float ar=(b[0]-a[0])*(e[1]-a[1])-(b[1]-a[1])*(e[0]-a[0]); if(ar==0)continue; float ia=1/ar; int x0=(int)mx(0,mn(a[0],mn(b[0],e[0]))),x1=(int)mn(res-1,mx(a[0],mx(b[0],e[0]))+1),y0=(int)mx(0,mn(a[1],mn(b[1],e[1]))),y1=(int)mn(res-1,mx(a[1],mx(b[1],e[1]))+1);
      for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){float px=x+.5f,py=y+.5f,u=((e[0]-b[0])*(py-b[1])-(e[1]-b[1])*(px-b[0]))*ia,w=((a[0]-e[0])*(py-e[1])-(a[1]-e[1])*(px-e[0]))*ia,g=1-u-w; if(u<0||w<0||g<0)continue; float zz=u*a[2]+w*b[2]+g*e[2]; if(zz>z[y*res+x])z[y*res+x]=zz;}}
    for(int i=0;i<nv;i++){float co=n[3*i]*D[0]+n[3*i+1]*D[1]+n[3*i+2]*D[2]; if(co<=0.02f)continue; wsum[i]+=co; float bx=q[3*i]+n[3*i]*0,by=q[3*i+1]; int x=(int)bx,y=(int)by; if(x<0||y<0||x>=res||y>=res){out[i]+=co;continue;} float sl=bias*(1+2*sqrtf(1-co*co)/mx(co,.15f)); if(z[y*res+x]<=q[3*i+2]+sl){out[i]+=co;for(int k=0;k<3;k++)bent[3*i+k]+=D[k]*co;}}
  }
  for(int i=0;i<nv;i++)out[i]=wsum[i]>0?out[i]/wsum[i]:0; free(z);free(q);free(wsum);
}
// ---------------------------------------------------------------- strands: noise in space, smeared along a direction field
#include <stdint.h>
static inline float h3(int x,int y,int z,uint32_t s){uint32_t n=((uint32_t)x*73856093u)^((uint32_t)y*19349663u)^((uint32_t)z*83492791u)^(s*2654435761u);n=(n^(n>>15))*2246822519u;n=(n^(n>>13))*3266489917u;n^=n>>16;return n*2.3283064e-10f;}
static inline float vn(float x,float y,float z,uint32_t s){int i=(int)floorf(x),j=(int)floorf(y),k=(int)floorf(z);float u=x-i,v=y-j,w=z-k;u=u*u*(3-2*u);v=v*v*(3-2*v);w=w*w*(3-2*w);
  float a=h3(i,j,k,s)*(1-u)+h3(i+1,j,k,s)*u,b=h3(i,j+1,k,s)*(1-u)+h3(i+1,j+1,k,s)*u,c=h3(i,j,k+1,s)*(1-u)+h3(i+1,j,k+1,s)*u,d=h3(i,j+1,k+1,s)*(1-u)+h3(i+1,j+1,k+1,s)*u;return (a*(1-v)+b*v)*(1-w)+(c*(1-v)+d*v)*w;}
static inline int fl(const float*G,int a,int b,int c,const double*lo,float ih,double px,double py,double pz,const float*was,float*r){float x=(px-lo[0])*ih,y=(py-lo[1])*ih,z=(pz-lo[2])*ih;int i=(int)x,j=(int)y,k=(int)z;if(x<0||y<0||z<0||i>=a-1||j>=b-1||k>=c-1)return 0;float u=x-i,v=y-j,w=z-k,s[3]={0,0,0},p[3]={was[0],was[1],was[2]};
  if(p[0]==0&&p[1]==0&&p[2]==0){const float*g=G+3*(((size_t)(i+(u>.5f))*b+(j+(v>.5f)))*c+(k+(w>.5f)));p[0]=g[0];p[1]=g[1];p[2]=g[2];}
  for(int di=0;di<2;di++)for(int dj=0;dj<2;dj++)for(int dk=0;dk<2;dk++){float q=(di?u:1-u)*(dj?v:1-v)*(dk?w:1-w);const float*g=G+3*(((size_t)(i+di)*b+(j+dj))*c+(k+dk));if(g[0]*p[0]+g[1]*p[1]+g[2]*p[2]<0)q=-q;s[0]+=q*g[0];s[1]+=q*g[1];s[2]+=q*g[2];}
  float n=sqrtf(s[0]*s[0]+s[1]*s[1]+s[2]*s[2]);if(n<1e-4f)return 0;r[0]=s[0]/n;r[1]=s[1]/n;r[2]=s[2]/n;return 1;}
void lic(int n,const double*P,const float*G,int a,int b,int c,const double*lo,double ih,double cell,double length,int K,int seed,float*out){double ds=length/(2*K);float ic=1/cell;
  #pragma omp parallel for schedule(dynamic,4096)
  for(int t=0;t<n;t++){float s=vn(P[3*t]*ic,P[3*t+1]*ic,P[3*t+2]*ic,seed),ws=1,z0[3]={0,0,0},f0[3];if(fl(G,a,b,c,lo,ih,P[3*t],P[3*t+1],P[3*t+2],z0,f0))for(int sg=-1;sg<2;sg+=2){double x=P[3*t],y=P[3*t+1],z=P[3*t+2];float f[3]={f0[0]*sg,f0[1]*sg,f0[2]*sg};for(int k=1;k<=K;k++){float g[3];if(!fl(G,a,b,c,lo,ih,x,y,z,f,g))break;f[0]=g[0];f[1]=g[1];f[2]=g[2];x+=f[0]*ds;y+=f[1]*ds;z+=f[2]*ds;float w=1-(float)(k*k)/((K+1)*(K+1));s+=w*vn(x*ic,y*ic,z*ic,seed);ws+=w;}}out[t]=s/ws;}}
