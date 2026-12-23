"""Muscles as strokes: origin to insertion, with a width and a height. Read off the ruled views (relaxed stance, cm: across, up). They shape him, and later they tell the pearl which way to run."""
from shape import *
from scipy.interpolate import PchipInterpolator
# region, [ (view, a, up), ... ], half width mm, height mm, kind.   views: F front, B back, L his left side, I inner side.  kind: b belly, l line (even along its length), p a single place
T_='torso'; A_='arm'; L_='leg'
MUS=[
 
 (T_,'F 1.6 137.8,F 6 136.0,F 10.5 136.8,F 14.6 140.6,F 16.6 145.2',12,-2.0,'l'),(T_,'F 3 151.5,F 10 151.5,F 16 150.6',7,-1.0,'l'),(T_,'F 0 157,F 0 148,F 0 139.5',10,-3.6,'l'),
 (T_,'F 3.4 135.6,F 3.7 125,F 3.4 114.5,F 2.2 103',28,4.0,'b'),(T_,'F 0 137.5,F 0 122,F 0 106',7,-2.4,'l'),(T_,'F .8 130.8,F 3.5 130.3,F 6.2 131.6',9,-2.6,'l'),(T_,'F .8 124.4,F 3.5 124.1,F 6.2 125.2',9,-2.6,'l'),(T_,'F .8 117.6,F 3.5 117.3,F 6.2 118.2',9,-2.2,'l'),
 (T_,'F 3.6 133.9',27,2.2,'p'),(T_,'F 3.6 127.4',27,2.6,'p'),(T_,'F 3.6 120.9',27,2.6,'p'),(T_,'F 3.3 112.5',32,1.8,'p'),
 (T_,'F 7 136,F 7.3 125,F 7.4 115,F 5.6 107',12,-3.0,'l'),
 (T_,'F 14.8 138.5,F 10.6 128,F 8.8 116',10,2.4,'b'),(T_,'F 13.4 131.5,F 10.9 123,F 9.2 113.5',10,2.6,'b'),(T_,'F 12.5 126,F 11.5 119.5,F 10.4 113.5',11,3.0,'b'),(T_,'F 15.6 141,F 12.2 137.2',9,3.4,'b'),(T_,'F 15.2 137,F 11.6 133',9,3.6,'b'),(T_,'F 14.6 133,F 11.2 128.8',9,3.6,'b'),(T_,'F 13.6 129,F 10.6 124.8',9,3.2,'b'),(T_,'F 15.8 139.2,F 11.9 135.1',5,-1.6,'l'),(T_,'F 15 135,F 11.4 130.9',5,-1.6,'l'),(T_,'F 14 131,F 10.9 126.8',5,-1.5,'l'),
 (T_,'F 13.4 114,F 10.7 109.2,F 6.6 104.2,F 3 100.6',10,-3.2,'l'),(T_,'F 12.1 112.4',26,3.2,'p'),(T_,'F 0 110,F 0 102',26,2.0,'b'),
 (A_,'F 17.4 156.5,F 20.2 151,F 22.8 144,L 2.4 137.6',17,3.0,'b'),(A_,'L 1.2 158,L 0.8 150,L 0.9 143,L 1.4 136.8',18,3.2,'b'),(A_,'B 16.6 156,B 21 150.5,B 24 144,L -.6 137.6',17,3.0,'b'),
 (A_,'F 20.4 147.6,F 22.4 141,F 22.8 134.5,F 22 127.6',19,8.0,'b'),(A_,'L 4.6 141,L 5.1 133.5,L 4.5 127.5',7,-2.4,'l'),(A_,'L 3.2 137,L 3.5 128.5',10,2.8,'b'),
 (A_,'B 18.8 147.5,B 18.2 139,B 19.4 130.5',15,6.0,'b'),(A_,'B 24.2 147,B 25.3 139,B 24.2 131',14,6.8,'b'),(A_,'B 21.8 137,B 21.8 127.5',9,-2.2,'l'),(A_,'B 21.4 125.6',17,3.0,'p'),
 (A_,'L 4.0 131.5,L 5.2 125,L 6.5 117,L 8.5 108.5',13,6.4,'b'),(A_,'L -.2 126.5,L 1.5 119,L 4.2 110,L 7 101',12,4.6,'b'),(A_,'F 20.2 125.5,F 20.7 119,F 23 112,F 25.6 103.5',15,5.8,'b'),(A_,'L 2.0 125.5,L 3.5 117,L 5.9 108.5',5.5,-1.8,'l'),(A_,'F 21.9 127.6,F 23.2 122.5,F 25.2 115',7,-2.2,'l'),(A_,'F 26.9 105,F 27.3 98.6',4,1.4,'l'),
 (T_,'B 1.9 153,B 2.8 143,B 1.4 131.5',20,4.4,'b'),(T_,'B 5 154.6,B 10 155.6,B 15.4 157',8,2.4,'l'),(T_,'B 4.7 154,B 5.3 147,B 6.8 141',9,-3.2,'l'),(T_,'B 9 143.2,B 14 146.4,B 16 148.6',13,5.4,'b'),(T_,'B 7.6 144.6,B 12 147.4',6,-2.4,'l'),(T_,'B 6.6 139.6,B 11.4 142.6,B 15.4 145',6,-2.6,'l'),(T_,'B 3.6 139,B 6.2 130,B 5.4 121,B 3.8 114.5',9,-3.0,'l'),(T_,'B 11.4 150.6',36,3.0,'p'),
 (T_,'B 15.6 144,B 14.6 137,B 11.4 128.5,B 6.4 120',30,4.0,'b'),(T_,'B 2.5 139,B 3.0 128,B 3.0 116',16,5.6,'b'),(T_,'B 0 160,B 0 140,B 0 118.5',9,-5.0,'l'),(T_,'B 5.3 134,B 6.2 125,B 6.8 118',10,-2.0,'l'),
 (T_,'L -1.6 141,L -2.8 133,L -4.6 125,L -6.2 118',15,4.6,'b'),(T_,'L 1.2 138,L 0 131,L -2 124,L -3.8 118',7,-2.4,'l'),(T_,'L -.6 113.5,L -1.4 106',26,3.4,'b'),(T_,'L -2.8 101.5',46,-5.0,'p'),(T_,'B 3.3 117.6',18,-1.6,'p'),(T_,'B 3 97.6,B 8 97.8,B 12.5 99.6',10,-1.6,'l'),
 (L_,'F 13.4 95,F 15.3 84.5,F 14.4 73,F 12.8 64.4',21,6.4,'b'),(L_,'F 9 99,F 10 86,F 10.3 75,F 10.7 65.6',18,6.2,'b'),(L_,'F 6.3 80,F 6.8 70.5,F 7.8 62.6',16,8.0,'b'),(L_,'F 12.2 109,F 8.4 99,F 4.7 88,F 3.3 77,F 4.7 66,F 6.7 56.5',8,2.4,'l'),(L_,'F 3.3 94,F 2.3 86,F 2.6 77',18,3.0,'b'),(L_,'F 12.3 92,F 12.6 80,F 12 69',6,-2.0,'l'),
 (L_,'B 11.6 93,B 12.5 80,B 13.3 68,B 13.9 59.5',16,6.0,'b'),(L_,'B 6.4 92,B 6.1 80,B 6.8 68,B 7.2 58',16,6.0,'b'),(L_,'B 9 89,B 9.7 76,B 10.3 65',9,-2.8,'l'),(L_,'B 10.4 60.5',34,-3.2,'p'),(L_,'L -.2 93,L .9 78,L 1.4 65.5',10,-2.8,'l'),
 (L_,'F 9.4 58.6',30,6.0,'p'),(L_,'F 9.8 54.6,F 10.4 50.5',8,3.0,'l'),(L_,'F 6.5 57.6,F 6.9 53.6',9,-3.0,'l'),(L_,'F 12.7 58,F 13 54',9,-3.0,'l'),(L_,'F 6.4 63,F 9.4 62.2,F 12.6 63.4',8,-1.8,'l'),
 (L_,'B 7.6 56,B 7.7 47,B 8.7 38',19,7.5,'b'),(L_,'B 15.4 55,B 16.7 47,B 15.6 39.5',17,6.6,'b'),(L_,'B 11.5 54,B 11.8 44,B 11.9 35',8,-2.8,'l'),(L_,'L -6 42,L -5.4 32,L -5 24',12,3.4,'b'),(L_,'B 12.8 28,B 13 17,B 12.6 8.5',8,3.0,'l'),(L_,'L -3.5 18,L -3.8 11.5',8,-3.0,'l'),(L_,'I -3.2 18,I -3.4 11.5',8,-3.0,'l'),
 (L_,'F 13.4 53,F 13.7 42,F 12.9 30,F 12.3 18.5',12,4.6,'b'),(L_,'F 10.6 51,F 11.3 38,F 11.6 24',5,1.4,'l'),(L_,'L -1.4 52,L -2 40,L -3 26,L -3.3 15',10,3.2,'b'),(L_,'L -2.4 10.2',19,4.6,'p'),(L_,'I -.6 11.6',19,4.6,'p'),
]
# broad muscles as areas: region, view, outline (cm), height mm, how far in from the edge it takes to rise (mm, one per corner)
AREA=[(T_,'F','1.1 155,5 157,10.5 156.6,15.5 153.8,17.4 150.2,16.3 145.8,14 141.2,10.2 138.1,5.8 137.2,2.3 138.9,1.1 143.5',5.6,(60,90,90,80,50,42,34,30,28,28,34)),
 (T_,'B','.9 112,3.5 115.2,8 115,12.6 111,14.4 104.5,13 99.6,8.5 97.8,3.2 97.4,.9 101',8.5,(24,70,80,70,60,40,32,30,24)),
 (A_,'L','-4.6 157.4,0 160.4,5 158.4,6.4 153,5.7 147,3.5 141.5,1.2 136.4,-1.3 141,-4 147,-5.4 152.5',7.5,(40,44,44,32,28,26,24,26,28,34)),
 (T_,'B','5 154,10 155.2,15.4 156,15.8 151.5,12 146.5,7.2 141.5,5.4 147',3.2,(36,40,44,40,34,30,32)),
 # the lats as one broad sheet, with an edge against the waist; the trapezius as a kite between them
 (T_,'B','3.2 113.5,7.4 118,11.6 124.5,15.2 132,17.2 139.5,17 145.8,12.8 143.6,8.6 139.8,5.2 132.5,3.4 122.5',7.2,(20,20,22,26,34,36,30,28,30,26)),
 (T_,'B','.5 129.5,2.7 136.5,4.7 143,6.6 148.6,10.8 152.6,15.2 156,9 158.4,3.4 161.5,.5 159',4.6,(16,22,22,24,30,36,40,36,20))]
# the neck: long cords from behind the ear to the notch, as in the portrait (points in space, cm)
NECK=[('6.6 172 -.2,6.0 167.4 2.0,4.7 163.2 5.2,3 159.8 7.2,1.3 157.2 8.6',12.5,7.6,'b'),('5.3 164.5 3.6,5.7 161 4.6,5.7 158.4 6',8,2.6,'b'),('8.4 160.4 2.4',34,-5.5,'p'),('6.4 166.5 -1.4,9.4 163.6 -.8,13 161.6 0,16.5 160.2 .6',26,6.5,'b'),('1.8 157.5 8.4,6 158.4 6.8,11 159.6 4,15.5 160 2',7,3.6,'l'),('0 165.5 9.8,0 159.5 8.8',9,1.6,'b'),('2.2 165.5 8.6,1.9 160.2 8.2',7,-2.0,'l'),('0 157.6 8.6',20,-3.4,'p'),('16.4 159.6 1.2',26,-3.2,'p'),('5.6 169.2 .6',46,7.0,'p')]
# the face, in cm on the finished head: a lower, firmer brow, a jaw with an edge, a chin with two highlights
FACE=[('1.3 176.15 14.6,2.4 176.55 14.2,3.6 176.6 13.4,4.6 176.2 12.0,5.3 175.2 10.4',8,2.5,'b'),('0 176.4 14.9,0 175.6 14.9',9,1.2,'b'),
 ('6.6 172.2 5.4,6.2 169.6 6.4,5.2 167.2 7.8,3.9 165.6 9.6,2.2 164.7 11.6',8,2.6,'l'),('5.9 168.6 5.4,4.8 166.2 7.2,3.4 164.7 9.2',8,-1.8,'l'),
 ('5.0 172.4 10.6,5.9 173.0 8.4',22,2.2,'p'),('3.9 169.8 11.8',30,-2.0,'p'),('.65 165.5 14.2',9,1.0,'p'),('0 166.9 14.0',12,-.8,'p'),
 ('5.4 179.2 9.6,7.0 178.8 5.6,8.4 178.2 2.2',9,1.6,'b'),('5.6 180.2 8.8,7.0 180.4 4.6,7.6 180 1.0,7.2 178.6 -3.6',8,-1.4,'l'),('4.4 182 9.6,5.6 182.4 5,6 181.8 0,5.2 180 -5',9,-.9,'l')]
VD={'F':np.array([0,0,1.]),'B':np.array([0,0,-1.]),'L':np.array([1.,0,0]),'I':np.array([-1.,0,0])}
def region(W2,g):
    s=lambda *n:sum(W2[:,g.i[k]] for k in n if k in g.i); arm=sum(s(k+e) for k in('arm1','arm2','fore1','fore2','hand') for e in('.L','.R'))+.75*sum(s('delt'+e) for e in('.L','.R')); leg=sum(s(k+e) for k in('leg1','leg2','shin1','shin2','foot','toe1','toes') for e in('.L','.R')); hand=sum(W2[:,i] for i,n in enumerate(g.n) if n[:2] in('f1','f2','f3','f4','f5','me','ha')); return arm,leg,hand
BS=.9888   # the tables were read before the neck was lengthened
class Strokes:
    """Z: relaxed mesh (heights from the floor), N its normals, masks per region. Everything is worked out on his left half and mirrored."""
    def __init__(s,Z,N,arm,leg,ref=None):
        s.P=Z*np.where(Z[:,:1]<0,M,1.); s.N=N*np.where(Z[:,:1]<0,M,1.); s.P0,s.N0=(s.P,s.N) if ref is None else [q*np.where(Z[:,:1]<0,M,1.) for q in ref]      # P0: the lean man the tables were read from, point for point the same net
        s.m={'arm':arm,'leg':leg,'torso':1-np.clip(arm,0,1)}; s.left=np.nonzero(Z[:,0]>-1e-4)[0]
    def pick(s,reg,tok):
        v,a,u=tok.split(); a,u=float(a)/100,float(u)/100*BS; d=VD[v]; i=s.left; m=s.m[reg][i]>(.5 if reg!='torso' else .45); i=i[m]; f=s.N0[i]@d; ax=0 if v in 'FB' else 2; e=np.hypot(s.P0[i,ax]-a,s.P0[i,1]-u); dep=s.P0[i]@d; c=e-.0*dep+(f<.05)*.05; k=np.argsort(c)[:40]; near=k[c[k]<c[k[0]]+.012]; b=near[np.argmax(dep[near]-1.2*c[near])]; return i[b]
    def path(s,reg,txt,n=26):
        ids=[s.pick(reg,t) for t in txt.split(',')]; return s.curve(s.P[ids],s.N[ids],n)
    @staticmethod
    def curve(p,nn,n=26):
        if len(p)==1: return p,nn
        t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; t/=t[-1]; u=np.linspace(0,1,n); return PchipInterpolator(t,p)(u),norm(PchipInterpolator(t,nn)(u))
    def near(s,c,cn,rad,mask,facing=.15):
        """for every vertex within reach: distance to the curve and place along it"""
        lo,hi=c.min(0)-rad,c.max(0)+rad; i=np.nonzero(((s.P>lo)&(s.P<hi)).all(1)&mask)[0]; P=s.P[i]
        if len(c)==1: d=np.linalg.norm(P-c[0],axis=1); t=np.full(len(i),.5); k=np.zeros(len(i),int)
        else:
            a,b=c[:-1],c[1:]; ab=b-a; L=(ab**2).sum(1); D=np.full(len(i),9.); t=np.zeros(len(i)); k=np.zeros(len(i),int)
            for j in range(len(a)): q=np.clip((P-a[j])@ab[j]/L[j],0,1); e=np.linalg.norm(P-a[j]-q[:,None]*ab[j],axis=1); m=e<D; D[m]=e[m]; t[m]=(j+q[m])/len(a); k[m]=j
            d=D
        ok=(d<rad)&((s.N[i]*cn[np.minimum(k,len(cn)-1)]).sum(1)>facing); return i[ok],d[ok],t[ok]
def field(st,listing,neck=NECK,face=FACE,k=.0011,gain=1.):
    """soft-max of the bellies, then the grooves cut into them. Returns metres along the normal."""
    n=len(st.P); acc=np.zeros(n); cnt=np.ones(n); cut=np.zeros(n); paths=[]
    jobs=[(r,)+st.path(r,t)+(w,h*gain,kd) for r,t,w,h,kd in listing]
    for t,w,h,kd in neck:
        p=np.array([[float(x)/100 for x in q.split()] for q in t.split(',')]); ii=[np.argmin(((st.P-q)**2).sum(1)) for q in p]; far=np.linalg.norm(st.P[ii]-p,axis=1)>.009; jobs.append(('torso',)+st.curve(np.where(far[:,None],p,st.P[ii]),norm(np.where(far[:,None],p*[1,0,.3],st.N[ii])))+(w,h,kd))
    for t,w,h,kd in (face if hasattr(st,'rest') else []):      # these were read off the head as it is built, not in the relaxed stance
        p=np.array([[float(x)/100 for x in q.split()] for q in t.split(',')]); ii=[np.argmin(((st.rest-q)**2).sum(1)) for q in p]; jobs.append(('torso',)+st.curve(st.P[ii],st.N[ii])+(w,h,kd))
    for reg,c,cn,w,h,kd in jobs:
        if reg=='torso' and kd=='l' and h<0 and c[:,1].max()<1.56: w=max(w,9.5)      # the net is wider meshed there: a narrower furrow would get teeth
        w=w*1e-3; mask=st.m[reg]>.02; i,d,t=st.near(c,cn,w*1.02,mask); soft=smooth(.02,.55,st.m[reg][i]); wt=w*(1 if kd!='b' else (.62+.38*np.sin(np.pi*np.clip(t,.02,.98))**.7)); along=1. if kd=='p' else np.sin(np.pi*np.clip(t,.0,1))**(.75 if kd=='b' else .5); r=np.clip(d/wt,0,1); v=h*1e-3*along*(1-r*r)**(1.5 if h>0 else 2)*soft
        paths.append((reg,c,cn,w,h,kd))
        if kd=='p': v=h*1e-3*(np.exp(-(d/w*2.1)**2)-np.exp(-2.1**2))/(1-np.exp(-2.1**2))*soft
        if h>0: acc[i]+=np.exp(np.maximum(v,0)/k)-1
        else: cut[i]+=v
    for reg,vw,txt,h,rise in AREA:
        o=np.array([[float(x)/100 for x in q.split()] for q in txt.split(',')])*[1,BS]; n_=len(o); u=np.arange(n_+1); from scipy.interpolate import CubicSpline; cs_=CubicSpline(u,np.vstack([o,o[:1]]),bc_type='periodic'); f=np.linspace(0,n_,140,endpoint=False); c=cs_(f); rs=np.interp(f,u,np.r_[rise,rise[0]])*1e-3
        ax=0 if vw in 'FB' else 2; dv=VD[vw]; i=np.nonzero((st.m[reg]>.02)&(st.N0@dv>-.05)&(st.P0[:,ax]>c[:,0].min())&(st.P0[:,ax]<c[:,0].max())&(st.P0[:,1]>c[:,1].min())&(st.P0[:,1]<c[:,1].max()))[0]; p=np.stack([st.P0[i,ax],st.P0[i,1]],1); a_,b_=c,np.roll(c,-1,0); ab=b_-a_; D=np.full(len(i),9.); J=np.zeros(len(i),int); ins=np.zeros(len(i),bool)
        for j in range(len(c)):
            q=np.clip(((p-a_[j])@ab[j])/(ab[j]@ab[j]),0,1); e=np.linalg.norm(p-a_[j]-q[:,None]*ab[j],axis=1); m=e<D; D[m]=e[m]; J[m]=j; cr=(a_[j,1]>p[:,1])!=(b_[j,1]>p[:,1]); ins^=cr&(p[:,0]<ab[j,0]*(p[:,1]-a_[j,1])/(ab[j,1] if ab[j,1]!=0 else 1e-9)+a_[j,0])
        x=np.where(ins,np.clip(D/rs[J],0,1),0); v=h*1e-3*gain*(1-(1-x)**2.1)*smooth(-.05,.35,st.N0[i]@dv)*smooth(.02,.55,st.m[reg][i]); acc[i]+=np.exp(v/k)-1
    return k*np.log1p(acc)+cut,paths
def subdiv2(Y,Qn):
    S1,q1=catmull(len(Y),Qn); S2,q2=catmull(S1.shape[0],q1); return S2@S1,q2
