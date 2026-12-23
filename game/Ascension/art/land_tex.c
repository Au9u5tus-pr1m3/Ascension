// Ground surfaces for the landing sites, made from nothing but arithmetic. Every picture repeats without a seam.
// Called from land_textures.py. Each maker fills four planes: height (metres), and three masks the painter colours by.
#include <math.h>
#include <stdint.h>
#include <string.h>
#include <stdlib.h>
typedef float f; 
static inline uint32_t mix(uint32_t h){h^=h>>15;h*=0x85EBCA6Bu;h^=h>>13;h*=0xC2B2AE35u;return h^(h>>16);} 
static inline uint32_t H(int x,int y,uint32_t s){return mix((uint32_t)x*0x9E3779B1u^(uint32_t)y*0x85EBCA77u^s*0x27D4EB2Fu);} 
static inline f U(int x,int y,uint32_t s){return (H(x,y,s)&0xFFFFFF)/(f)0xFFFFFF;}
static inline int M(int a,int p){a%=p;return a<0?a+p:a;}
static inline f cl(f v){return v<0?0:v>1?1:v;} static inline f ss(f a,f b,f x){x=cl((x-a)/(b-a));return x*x*(3-2*x);} static inline f lr(f a,f b,f t){return a+(b-a)*t;}
// smooth noise that repeats every p cells
static f N(f x,f y,int p,uint32_t s){int i=(int)floorf(x),j=(int)floorf(y);f u=x-i,v=y-j;f g[4];for(int k=0;k<4;k++){int a=k&1,b=k>>1;uint32_t h=H(M(i+a,p),M(j+b,p),s);f t=(h&1023)*(6.2831853f/1024);g[k]=cosf(t)*(u-a)+sinf(t)*(v-b);}
 f q=u*u*u*(u*(u*6-15)+10),r=v*v*v*(v*(v*6-15)+10);return ((g[0]+(g[1]-g[0])*q)*(1-r)+(g[2]+(g[3]-g[2])*q)*r)*1.5f;}
static f fbm(f x,f y,int p,int o,f gain,uint32_t s){f a=1,w=0,t=0;for(int k=0;k<o;k++){t+=a*N(x,y,p,s+k*17);w+=a;a*=gain;x*=2;y*=2;p*=2;}return t/w;}
static f ridge(f x,f y,int p,int o,f gain,uint32_t s){f a=1,w=0,t=0,pr=1;for(int k=0;k<o;k++){f n=1-fabsf(N(x,y,p,s+k*17));n*=n;t+=a*n*pr;w+=a;pr=cl(n*1.4f);a*=gain;x*=2;y*=2;p*=2;}return t/w;}
typedef struct{f d,e,x,y;int i,j;uint32_t h;} C;
// cells: nearest point, distance to the shared edge
static C cells(f x,f y,int p,f jit,uint32_t s){int i=(int)floorf(x),j=(int)floorf(y);C c={9,9,0,0,0,0,0};for(int b=-1;b<=1;b++)for(int a=-1;a<=1;a++){int q=M(i+a,p),r=M(j+b,p);f px=i+a+.5f+(U(q,r,s)-.5f)*jit,py=j+b+.5f+(U(q,r,s+1)-.5f)*jit,d=(px-x)*(px-x)+(py-y)*(py-y);if(d<c.d){c.d=d;c.i=i+a;c.j=j+b;c.x=px;c.y=py;c.h=H(q,r,s+2);}}
 for(int b=-2;b<=2;b++)for(int a=-2;a<=2;a++){if(!a&&!b)continue;int q=M(c.i+a,p),r=M(c.j+b,p);f px=c.i+a+.5f+(U(q,r,s)-.5f)*jit,py=c.j+b+.5f+(U(q,r,s+1)-.5f)*jit,ex=px-c.x,ey=py-c.y,l=sqrtf(ex*ex+ey*ey),e=((c.x+px)*.5f-x)*ex/l+((c.y+py)*.5f-y)*ey/l;if(e<c.e)c.e=e;}c.d=sqrtf(c.d);return c;}
static inline f h01(uint32_t h,int k){return ((mix(h+k*7919u))&0xFFFFFF)/(f)0xFFFFFF;}
// flat faces, each tilted its own way, as if split off with a hammer
static f facets(f x,f y,int p,f tilt,uint32_t s,f*edge){C c=cells(x,y,p,.95f,s);f a=h01(c.h,1)*6.2831853f,t=tilt*(.3f+.7f*h01(c.h,2));*edge=c.e;return (cosf(a)*(x-c.x)+sinf(a)*(y-c.y))*t+(h01(c.h,3)-.5f)*tilt*.8f;}
// stones lying on each other: returns height, gives the stone's own number
static f stones(f x,f y,int p,f size,f fill,uint32_t s,uint32_t*who){int i=(int)floorf(x),j=(int)floorf(y);f best=0;for(int b=-1;b<=1;b++)for(int a=-1;a<=1;a++){int q=M(i+a,p),r=M(j+b,p);uint32_t h=H(q,r,s+5);if(h01(h,9)>fill)continue;f px=i+a+.5f+(h01(h,1)-.5f)*.8f,py=j+b+.5f+(h01(h,2)-.5f)*.8f,an=h01(h,3)*3.14159f,cs=cosf(an),sn=sinf(an),dx=x-px,dy=y-py,ra=size*(.62f+.38f*h01(h,4)),rb=ra*(.58f+.36f*h01(h,5));f u=(dx*cs+dy*sn)/ra,v=(-dx*sn+dy*cs)/rb;f k=powf(powf(fabsf(u),2.4f)+powf(fabsf(v),2.4f),1/2.4f);if(k<1){f z=powf(1-powf(k,2.3f),.5f)*(.75f+.5f*h01(h,6))*ra;z+=u*(h01(h,7)-.5f)*.35f*ra+v*(h01(h,8)-.5f)*.3f*ra;if(z>best){best=z;*who=h;}}}return best;}
#define LOOP(n) _Pragma("omp parallel for schedule(dynamic,16)") for(int j=0;j<n;j++)for(int i=0;i<n;i++)
#define OUT(a,b,c,d) {h[j*n+i]=(a);m1[j*n+i]=(b);m2[j*n+i]=(c);m3[j*n+i]=(d);}
static inline void w2(f*u,f*v,f k,int p,f amp,uint32_t s){f a=N(*u*k,*v*k,p,s)*amp,b=N(*u*k,*v*k,p,s+9)*amp;*u+=a;*v+=b;}
// broken cracks: strong here, gone there
static f crack(f u,f v,int p,f wide,uint32_t s,f keep){f x=u*p,y=v*p;x+=fbm(u*8,v*8,8,3,.5f,s+3)*.55f*p/8;y+=fbm(u*8,v*8,8,3,.5f,s+4)*.55f*p/8;C c=cells(x,y,p,.95f,s);f on=ss(keep-.16f,keep+.16f,N(u*5,v*5,5,s+77)*.5f+.5f);f w=wide*(.35f+.65f*on);return on*(1-ss(0,w,c.e));}

// steps, like the shells that break off glass and lava
static inline f shelf(f v,f k){f t=v*k,b=floorf(t);t-=b;return (b+ss(.0f,.30f,t)*.86f+t*.14f)/k;}
// 0: dark lava stone, split, chipped and pitted. 4 m
void rock(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n,uu=u,vv=v;w2(&uu,&vv,4,4,.045f,1);w2(&uu,&vv,13,13,.016f,2);w2(&uu,&vv,40,40,.0035f,3);f e1,e2,e3,e4;f big=facets(uu*4,vv*4,4,1.0f,11,&e1),big2=facets(uu*7+.4f,vv*7+.2f,7,.95f,16,&e4),mid=facets(uu*15+.3f,vv*15,15,.9f,12,&e2),small=facets(uu*41,vv*41,41,.8f,13,&e3);
 f mass=fbm(u*3,v*3,3,6,.56f,14);f broke=ss(.38f,.60f,N(u*4,v*4,4,15)*.5f+.5f);f ch=shelf(fbm(u*6,v*6,6,5,.55f,17)+big*.25f,9),ch2=shelf(fbm(u*17,v*17,17,4,.55f,18)+mid*.3f,7);f z=mass*.10f+(big*.075f+big2*.050f)+ch*.075f+ch2*.020f*(.3f+.7f*broke)+mid*.022f*(.25f+.75f*broke)+small*.0062f*(.3f+.7f*broke);
 f c1=crack(u,v,3,.020f,21,.56f),c2=crack(u+.37f,v+.11f,8,.040f,22,.58f),c3=crack(u+.7f,v+.4f,27,.080f,23,.62f);z-=c1*.050f+c2*.018f+c3*.0045f;
 f p1=0;{C c=cells(u*84,v*84,84,1,31);f on=ss(.50f,.72f,N(u*7,v*7,7,32)*.5f+.5f);if(h01(c.h,1)<.45f)p1=on*(1-ss(.08f,.20f+.18f*h01(c.h,2),c.d));}z-=p1*.0060f;f grain=fbm(u*64,v*64,64,4,.66f,33);z+=grain*.0046f;
 OUT(z,cl(c1*.9f+c2*.7f+c3*.4f+p1*.5f),broke,grain*.5f+.5f)}}
// 1: a wall of old lava flows, thick and thin, with upright joints, blocks fallen out and edges knocked off. v runs down the wall. 6 m
static f bed(f v,int p,uint32_t s,int*id){f t=v*p;int k=(int)floorf(t);f a=t-k;f c0=(U(M(k,p),1,s)-.5f)*.72f+.5f;if(U(M(k,p),2,s)<.35f){*id=2*k;return a;}if(a<c0){*id=2*k;return a/c0;}*id=2*k+1;return (a-c0)/(1-c0);}
void cliff(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n;f sag=fbm(u*2,v*2,2,5,.55f,41)*.085f+fbm(u*11,v*11,11,3,.55f,42)*.013f;f vv=v+sag;int id,id2;f t=bed(vv,5,43,&id),t2=bed(vv+.013f+fbm(u*5,v*5,5,3,.5f,60)*.01f,21,44,&id2);int q=M(id,10),q2=M(id2,42);f rough=fbm(u*7,v*7,7,4,.55f,61);
 f lip=ss(0,.10f,t)*(1-ss(.70f+.2f*rough,1,t));f thin=ss(0,.25f,t2)*(1-ss(.6f,1,t2))*ss(-.35f,.35f,N(u*6,v*6,6,62));f z=(U(q,3,45)-.5f)*.24f+lip*.085f+(U(q2,5,46)-.5f)*.040f*(.2f+.8f*U(q,9,47))+thin*.020f;
 // upright joints at uneven distances, and each block its own way in or out
 int jp=4+(int)(U(q,6,48)*5);f x=u*jp+fbm(u*5,v*5,5,4,.55f,50)*.75f+U(q,7,49)*jp;int c=(int)floorf(x);f b0=1e9f,b1=1e9f;int who=0;for(int k=c-2;k<=c+2;k++){f px=k+.5f+(U(M(k,jp),q,51)-.5f)*.9f,d=fabsf(x-px);if(d<b0){b1=b0;b0=d;who=M(k,jp);}else if(d<b1)b1=d;}f w=(b1-b0)*.5f/jp*6;f joint=(1-ss(0,.10f,w+rough*.05f))*ss(.2f,.5f,U(q,13,63)+.3f*rough+.2f);
 f out=U(who,q,64);z+=(out-.5f)*.10f+(out<.13f?-.14f*ss(0,.14f,w)*lip:0)+(x-c-.5f)*(U(who,q,52)-.5f)*.16f;z-=joint*.060f;
 f e;f uu=u,wv=v;w2(&uu,&wv,14,14,.012f,65);f fc=facets(uu*14,wv*14,14,.9f,53,&e),fs=facets(uu*43,wv*43,43,.8f,54,&e);f g=fbm(u*48,v*48,48,4,.66f,55),broad=fbm(u*3,v*3,3,5,.58f,56),ch=shelf(fbm(u*9,v*9,9,5,.55f,66),7);z+=fc*.030f+fs*.0070f+g*.0060f+broad*.13f+ch*.055f;f c2=crack(u,v,7,.045f,57,.58f);z-=c2*.022f;OUT(z,cl(joint*.8f+c2*.6f+(1-lip)*.35f),U(q,11,58)*.6f+.4f*U(q2,12,59),g*.5f+.5f)}}
// 2: a beach of rounded stones, big ones on small ones, grit between. 1.8 m
void shingle(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n;f uu=u,vv=v;w2(&uu,&vv,24,24,.0016f,60);uint32_t a=0,b=0,c=0,d=0;f patch=fbm(u*3,v*3,3,3,.5f,61)*.5f+.5f;f s1=stones(uu*9,vv*9,9,.60f,.30f+.35f*patch,62,&a)/9,s2=stones(uu*19+.5f,vv*19,19,.58f,.75f,63,&b)/19,s3=stones(uu*43,vv*43,43,.60f,.9f,64,&c)/43,s4=stones(uu*97,vv*97,97,.62f,.95f,65,&d)/97;
 f base=fbm(u*5,v*5,5,3,.5f,66)*.006f;f z=s4*.8f+base,id=h01(d,1),big=0;if(s3*.9f+base+.001f>z){z=s3*.9f+base+.001f;id=h01(c,1);big=.3f;}if(s2*.9f+base>z){z=s2*.9f+base;id=h01(b,1);big=.7f;}if(s1*.85f+base-.004f>z){z=s1*.85f+base-.004f;id=h01(a,1);big=1;}f g=fbm(u*150,v*150,150,3,.6f,67);z+=g*.0006f;OUT(z*1.8f,id,big,g*.5f+.5f)}}
// 3: dark sand, ribbed by water, with grit and chips of shell. 2.4 m
void sand(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n;f wv=fbm(u*3,v*3,3,4,.5f,70);f x=(v+wv*.085f+N(u*7,v*7,7,71)*.012f)*22;f k=x-floorf(x);f rib=k<.62f?ss(0,.62f,k):1-ss(.62f,1,k);f amp=.35f+.65f*ss(.35f,.65f,fbm(u*2,v*2,2,3,.5f,72)*.5f+.5f);uint32_t a=0,b=0;f s1=stones(u*46,v*46,46,.42f,.10f,73,&a)/46,s2=stones(u*120,v*120,120,.46f,.16f,74,&b)/120;f g=fbm(u*180,v*180,180,3,.75f,75);f z=rib*.0085f*amp+wv*.012f+g*.0010f;f chip=0,id=0;if(s2>.0004f){z+=s2*1.3f;chip=.6f;id=h01(b,1);}if(s1>.001f){z+=s1*1.5f;chip=1;id=h01(a,1);}OUT(z,chip,id,g*.5f+.5f)}}
// 4: the brown ground of an old moor: crumbs, small stones, dry threads. 2.6 m
static f threads(f u,f v,int p,f w,f fill,uint32_t s){f best=0;f x=u*p,y=v*p;int i=(int)floorf(x),j=(int)floorf(y);for(int b=-1;b<=1;b++)for(int a=-1;a<=1;a++){uint32_t h=H(M(i+a,p),M(j+b,p),s);if(h01(h,0)>fill)continue;f px=i+a+h01(h,1),py=j+b+h01(h,2),an=h01(h,3)*6.283f,cs=cosf(an),sn=sinf(an),dx=x-px,dy=y-py,al=dx*cs+dy*sn,ac=-dx*sn+dy*cs+(h01(h,4)-.5f)*.9f*al*al;f L=.55f+.35f*h01(h,5);if(fabsf(al)>L)continue;f r=w*(1-powf(fabsf(al)/L,3));f k=1-fabsf(ac)/r;if(k>0){f z=sqrtf(k*(2-k))*r;if(z>best)best=z;}}return best/p;}
void soil(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n;f cl1=fbm(u*6,v*6,6,6,.6f,80),bill=1-fabsf(fbm(u*16,v*16,16,4,.55f,81))*2;uint32_t a=0,b=0;f s1=stones(u*15,v*15,15,.44f,.13f,82,&a)/15,s2=stones(u*52,v*52,52,.46f,.22f,83,&b)/52;f t=fmaxf(threads(u,v,14,.030f,.75f,84),fmaxf(threads(u+.31f,v+.17f,19,.034f,.7f,85),threads(u+.63f,v+.71f,31,.05f,.7f,86)));f g=fbm(u*120,v*120,120,3,.65f,87);f z=cl1*.032f+bill*.010f+g*.0022f,st=0,id=.5f;if(s2>.0008f){z+=s2*1.5f;st=.6f;id=h01(b,1);}if(s1>.002f){z+=s1*1.5f;st=1;id=h01(a,1);}f th=0;if(t>.0001f&&st<.9f){z+=t*2.0f+.0015f;th=1;}OUT(z,st+th*2,id,cl(.5f+cl1*.8f+g*.25f))}}
// 5: living mat: soft cushions, each made of many small tips, with seams between. 1.8 m
void mat(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n,uu=u,vv=v;w2(&uu,&vv,6,6,.022f,90);w2(&uu,&vv,19,19,.006f,91);C a=cells(uu*7,vv*7,7,.95f,92),b=cells(uu*19,vv*19,19,.95f,93),c=cells(u*110,v*110,110,.95f,94);f A=1-powf(cl(a.d/.78f),2.2f),B=1-powf(cl(b.d/.80f),2.0f),T=1-powf(cl(c.d/.72f),1.6f);f seam=ss(0,.22f,a.e)*.6f+.4f*ss(0,.25f,b.e);f thick=.55f+.45f*h01(a.h,2);f z=(A*.052f*thick+B*.016f+T*.0060f*(.6f+.4f*seam))+fbm(u*4,v*4,4,3,.5f,95)*.022f;OUT(z,seam,h01(a.h,1)*.55f+h01(b.h,1)*.45f,T)}}
// 6: stone that has settled out of warm water: tiny terraces, each with a scalloped lip. 2.2 m
void sinter(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n,uu=u,vv=v;w2(&uu,&vv,9,9,.020f,130);w2(&uu,&vv,31,31,.0055f,131);f z0=fbm(uu*3,vv*3,3,5,.52f,132)*.16f+fbm(uu*13,vv*13,13,3,.5f,133)*.018f;f st=.021f,t=z0/st,b=floorf(t);t-=b;f lip=ss(.72f,.97f,t)*(1-ss(.985f,1.f,t));f z=b*st+st*(ss(.0f,.12f,t)*.72f+t*.28f)+lip*.0065f;f g=fbm(u*90,v*90,90,3,.6f,134);C c=cells(u*70,v*70,70,1,135);f knob=(1-ss(.12f,.36f,c.d))*ss(.45f,.7f,N(u*6,v*6,6,136)*.5f+.5f);z+=g*.0011f+knob*.0040f;OUT(z,cl(lip+knob*.6f),h01(H((int)b,3,137),1),t)}}
// the web of a living sail: great veins, small veins, the smallest net between them, and which meshes have torn out. Across is u, out from the foot is v
void web(int n,f*h,f*m1,f*m2,f*m3){LOOP(n){f u=i/(f)n,v=j/(f)n;f sp=.30f+1.1f*v;f x=(u-.5f)*sp+.5f,y=v*.95f;f a=fbm(u*5,v*5,5,3,.5f,120)*.030f,b=fbm(u*5,v*5,5,3,.5f,121)*.030f;x+=a;y+=b;C c1=cells(x*13,y*7.5f,1<<12,.9f,122),c2=cells(x*34,y*24,1<<12,.9f,123),c3=cells(x*92,y*72,1<<12,.9f,124);f v1=1-ss(.02f,.060f,c1.e/1.0f),v2=1-ss(.02f,.085f,c2.e),v3=1-ss(.02f,.13f,c3.e);f vein=fmaxf(v1,fmaxf(v2*.72f,v3*.40f));f thick=.35f+.4f*(fbm(u*6,v*6,6,4,.55f,125)*.5f+.5f)+.25f*h01(c2.h,3);f torn=1;if(h01(c2.h,1)>.93f-.16f*v*v&&c2.e>.10f)torn=0;if(h01(c3.h,1)>.965f-.10f*v&&c3.e>.12f)torn=fminf(torn,.0f);OUT(vein,thick,torn,h01(c1.h,2))}}
