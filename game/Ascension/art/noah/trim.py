"""What is set into him: silver seams, the gold at his temple, brows and lashes, and the eyes. Every piece takes its weights from the skin under it."""
from flow import *; from lines import *
SEAMS={'shoulder':('F 15.3 159.4,F 14.8 157.2,F 16.0 154.6,F 18.2 151.3,F 20.5 147.2,F 22.3 142.8,L 3.0 139.0,L .6 136.9,L -1.9 139.2,B 24.1 143.6,B 22 148.2,B 19.2 152,B 16.8 155.4,B 15.7 158.4',True,2.1,.62),
}
# from the hips to the knees he is woven: dark strands instead of skin. The upper edge is the hip line of the picture, closed low in front and low at the back (his left half, from the middle of the back round to the middle in front); the lower one a ring over the kneecap
HIP='B .05 110.6,B 2.4 111.4,B 5.4 113.8,B 9 116.2,B 12.4 116.8,L -.6 116.4,L 3.4 115.2,F 13.5 113.6,F 11.6 110.8,F 9.0 108.2,F 5.8 106.2,F 2.6 105.1,F .05 104.8'
KNEE='F 9.6 63.6,F 12.2 62.6,F 14.3 60.6,L .6 59.6,L -3.2 60.6,B 12.9 62.0,B 10.4 62.6,B 7.8 62.0,I -3.2 60.6,I .6 59.6,F 5.4 60.8,F 7.2 62.8'
def any_pick(st,tok,skip=None):
    v,a,u=tok.split(); a,u=float(a)/100,float(u)/100*BS; d=VD[v]; i=st.left; ax=0 if v in 'FB' else 2; e=np.hypot(st.P0[i,ax]-a,st.P0[i,1]-u); f=st.N0[i]@d; m=(e<.012)&(f>.1)
    if skip is not None: m&=skip[i]<.4
    i=i[m]; e=e[m]; dep=st.P0[i]@d; return i[np.argmax(dep-1.5*e)]
def smooth_curve(P,n,closed=False,s=0):
    """evenly spaced points on a smooth curve through P"""
    if closed: P=np.vstack([P,P[:1]])
    t=np.r_[0,np.cumsum(np.sqrt(np.linalg.norm(np.diff(P,axis=0),axis=1)))]; c=CubicSpline(t,P,bc_type='periodic' if closed else 'natural'); f=np.linspace(0,t[-1],1200); q=c(f); L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; g=np.interp(np.linspace(0,L[-1],n+1 if closed else n),L,f); r=c(g); return (r[:-1] if closed else r),L[-1]
class Skin:
    """nearest place on the high mesh, with normal and weights"""
    def __init__(s,R,N,W,T_): s.R,s.N,s.W=R,N,W; s.t=cKDTree(R)
    def at(s,p,k=6):
        d,i=s.t.query(p,k=k); w=np.maximum(1-d/(d[:,-1:]*1.05+1e-9),0)**2/(d+2e-4)**2; w/=w.sum(1,keepdims=True); n=norm((s.N[i]*w[...,None]).sum(1)); c=(s.R[i]*w[...,None]).sum(1); q=p-n*((p-c)*n).sum(1,keepdims=True); return q,n,(s.W[i]*w[...,None]).sum(1)
def wire(sk,P,wd,ht,closed=False,sides=7,lift=0.):
    """a half-sunk wire along points on the skin. wd, ht: half width and height in metres, one per point. lift: how far it is raised, where the plain net of the game lies a little off the fine one"""
    P,n,W=sk.at(P); m=len(P)
    for _ in range(3): n=norm(n+.5*(np.roll(n,1,0)+np.roll(n,-1,0)) if closed else np.vstack([n[:1],n[1:-1]+.5*(n[:-2]+n[2:]),n[-1:]]))
    t=norm(np.roll(P,-1,0)-np.roll(P,1,0)) if closed else norm(np.gradient(P,axis=0)); b=norm(np.cross(t,n)); a=np.radians(np.linspace(-24,204,sides)); wd=np.broadcast_to(wd,m); ht=np.broadcast_to(ht,m); V_=[];N_=[]
    for k in a: V_.append(P+b*(np.cos(k)*wd)[:,None]+n*(np.sin(k)*ht+lift)[:,None]); N_.append(norm(b*(np.cos(k)*ht)[:,None]+n*(np.sin(k)*wd)[:,None]))
    V_=np.stack(V_,1); N_=np.stack(N_,1); idx=np.arange(m*sides).reshape(m,sides); F_=[]
    for i in range(m if closed else m-1):
        j=(i+1)%m
        for k in range(sides-1): F_+=[(idx[i,k],idx[j,k],idx[j,k+1]),(idx[i,k],idx[j,k+1],idx[i,k+1])]
    F_=np.array(F_); Vv=V_.reshape(-1,3); Nn=N_.reshape(-1,3); f=np.cross(Vv[F_[:,1]]-Vv[F_[:,0]],Vv[F_[:,2]]-Vv[F_[:,0]]); 
    if (f*Nn[F_[:,0]]).sum()<0: F_=F_[:,[0,2,1]]
    return Vv,Nn,F_,np.repeat(W,sides,0),np.repeat(t,sides,0)
def bead(sk,p,r):
    q,n,W=sk.at(p[None]); u=np.linspace(0,np.pi*.62,6); v=np.linspace(0,2*np.pi,11)[:-1]; b=norm(np.cross(n[0],[.2,.9,.3])); c=np.cross(n[0],b); V_=[];F_=[]
    for a in u:
        for e in v: V_.append(n[0]*np.cos(a)+(b*np.cos(e)+c*np.sin(e))*np.sin(a))
    V_=np.array(V_); m=len(v)
    for i in range(len(u)-1):
        for j in range(m): k=(j+1)%m; F_+=[(i*m+j,(i+1)*m+j,(i+1)*m+k),(i*m+j,(i+1)*m+k,i*m+k)]
    return q[0]+n[0]*r*.25+V_*r,V_,np.array(F_),np.repeat(W,len(V_),0),np.repeat(b[None],len(V_),0)
def join(parts):
    o=0; V_,N_,F_,W_,T__=[],[],[],[],[]
    for v,n,f,w,t in parts: V_.append(v);N_.append(n);F_.append(f+o);W_.append(w);T__.append(t);o+=len(v)
    return np.vstack(V_),np.vstack(N_),np.vstack(F_),np.vstack(W_),np.vstack(T__)
def mirrored(part,g):
    v,n,f,w,t=part; sw=[g.i[a[:-2]+('.R' if a.endswith('.L') else '.L')] if a[-2:] in('.L','.R') else i for i,a in enumerate(g.n)]; return v*M,n*M,f[:,[0,2,1]],w[:,sw],t*M
def silver(B,sk):
    R,g=B['R'],B['g']; st=Strokes(B['Z'],B['ZN'],B['arm'],B['leg'],B['ref']); parts=[]; curves=[]; B['sn']=names=[]
    for nm,(txt,closed,w,h) in SEAMS.items():
        ids=[any_pick(st,t,B['arm'] if nm!='shoulder' else None) for t in txt.split(',')]; P=R[ids]*np.where(R[ids][:,:1]<0,M,1.); P,L=smooth_curve(P,int(sum(np.linalg.norm(np.diff(P,axis=0),axis=1))/.0042),closed); m=len(P); k=np.arange(m)/(m-1); tp=np.ones(m) if closed else np.clip(np.minimum(k,1-k)*L/.012,.18,1)**.6
        pt=wire(sk,P,w*1e-3*tp,h*1e-3*tp,closed,lift=.0010); parts+=[pt,mirrored(pt,g)]; curves+=[np.c_[sk.at(P)[0],np.broadcast_to(w*1e-3*tp,m)],np.c_[sk.at(P)[0]*M,np.broadcast_to(w*1e-3*tp,m)]]
        names+=[nm,nm]
    for nm,P in B['loops']: w,h=(.0021,.00085) if nm=='hip' else (.0018,.00080); parts.append(wire(sk,P,w,h,True,lift=.0007)); curves.append(np.c_[sk.at(P)[0],np.full(len(P),w)]); names.append(nm)
    q,m1=B['q1'],B['m1']; side=lambda f:{tuple(sorted((int(x),int(y)))) for r in f for x,y in zip(r,np.roll(r,-1))}; E=np.array(sorted(side(q[m1==0])&side(q[m1==1]))); wr=E[R[E].mean(1)[:,1]<1.4]
    for s in ('.L','.R'):      # round the wrist, just where the sheet of the hand meets the sheet of the arm: it covers the join
        j=g.i['fore2'+s]; ax=g.R[j][:,1]; v=np.unique(wr[(R[wr].mean(1)[:,0]>0)==(s=='.L')]); P=R[v]; c=P.mean(0); x=norm(np.cross(ax,[0,1,.2])); y=np.cross(ax,x); P=P[np.argsort(np.arctan2((P-c)@y,(P-c)@x))]
        for _ in range(2): P=.6*P+.2*np.roll(P,1,0)+.2*np.roll(P,-1,0)
        P,_=smooth_curve(P,64,True); parts.append(wire(sk,P,.0020,.00058,True)); curves.append(np.c_[P,np.full(len(P),.0017)]); names.append('wrist')
    ids=[any_pick(st,t) for t in 'B .05 160.6,B .05 152,B .05 142,B .05 132,B .05 122,B .05 116,B .05 112.4'.split(',')]; P=R[ids]*[0,1,1]; P,L=smooth_curve(P,120); u=np.linspace(0,1,120); w=np.interp(u,[0,.08,.22,.45,.8,.95,1],[.7,1.5,3.4,4.5,4.3,2.4,.6])*1e-3; parts.append(wire(sk,P,w,w*.17,sides=9,lift=.0014)); curves.append(np.c_[sk.at(P)[0],w]); names.append('spine')
    return join(parts),curves
def woven(B,p,arm):
    """how far (m) each point lies inside the woven part of him: above 0 in it, below 0 on his skin"""
    p=np.asarray(p,float); L=B['loops']; h=L[0][1]; t=lambda q:np.arctan2(np.abs(q[:,0]),q[:,2]+.012); o=np.argsort(t(h)); y=p[:,1]; into=y<np.interp(t(p),t(h)[o],h[o,1])
    for nm,k in L[1:]:
        c=k.mean(0); f=lambda q:np.arctan2(q[:,0]-c[0],q[:,2]-c[2]); o=np.argsort(f(k)); a,b=f(k)[o],k[o,1]; m=p[:,0]*c[0]>0; into[m]&=y[m]>np.interp(f(p[m]),np.r_[a[-1]-2*np.pi,a,a[0]+2*np.pi],np.r_[b[-1],b,b[0]])
    into&=(np.asarray(arm)<.5)&(y>.45); d=cKDTree(np.vstack([q for _,q in L])).query(p,distance_upper_bound=.03)[0]; return np.where(into,1,-1)*np.minimum(d,.03)
def clothe(B):
    """draws the two edges, and lays the weave over him like tight cloth: it spans where the body folds in, is smooth and closed in front, and stands a millimetre and a half proud of his skin"""
    R,g,A2,W=B['R'],B['g'],B['A2'],B['W']; st=Strokes(B['Z'],B['ZN'],B['arm'],B['leg'],B['ref']); pick=lambda txt:R[[any_pick(st,t,B['arm']) for t in txt.split(',')]]*np.array([1,1,1.])
    P=pick(HIP); P=P*np.where(P[:,:1]<0,M,1.); P[[0,-1],0]=0; full=np.vstack([P,P[-2:0:-1]*M]); hip,_=smooth_curve(full,300,True); K=pick(KNEE); K=K*np.where(K[:,:1]<0,M,1.); K,_=smooth_curve(K,130,True); B['loops']=[('hip',hip),('knee',K),('knee',K*M)]; arm=B['arm']+B['hand']
    s=woven(B,R,arm); inn=s>0; x,y,z=np.abs(R[:,0]),R[:,1],R[:,2]; low=y[inn&(x<.004)&(y>.80)].min(); print('woven: %d points, crotch at %.3f m'%(inn.sum(),low)); V=R.copy()
    def relax(m,n,wts=False):
        i=np.nonzero(m)[0]; A=A2.tocsr()[i]
        for _ in range(n): V[i]=.3*V[i]+.7*(A@V)
        if wts:
            for _ in range(min(n,160)): W[i]=.3*W[i]+.7*(A@W)
    back=inn&(z<np.interp(y,[low,1.12],[.004,-.030])); relax(back&(x<.074)&(y>low+.004)&(s>.004),900,True); relax(back&(y>low-.05)&(s>.006),24)      # the cleft is spanned, the seat one mass
    relax(inn&(x<.060)&(z>-.02)&(y>low-.012)&(s>.005),220); relax(inn&(s>.006),7)      # smooth and closed in front, and the muscles under it a little softer
    N=vnormals(V,tris(B['q2'])); V+=N*(.0015*smooth(.0,.007,s))[:,None]; B['R']=V; B['N']=vnormals(V,tris(B['q2'])); B['inside']=s.astype(np.float32); return s
def ports(B,sk,c):
    """small round sockets of matt metal down the spine, one on every other vertebra, set into the silver"""
    parts=[]; at=[]; prof=np.array([(0,-.0003),(.0014,-.0003),(.0014,-.0003),(.0017,.0010),(.0017,.0010),(.0021,.00145),(.0021,.00145),(.0041,.00145),(.0041,.00145),(.0049,.00095),(.0049,.00095),(.0057,-.0009)]); nn=[(0,1),(0,1),(-1,.15),(-1,.15),(-.7,.7),(-.7,.7),(0,1),(0,1),(.5,.86),(.5,.86),(.94,.34),(.94,.34)]; a=np.linspace(0,2*np.pi,25)[:-1]; k=len(a)
    for y in np.arange(1.500,1.120,-.0445):
        p=c[np.argmin(np.abs(c[:,1]-y)),:3]*[0,1,1]; q,n,W=sk.at(p[None]); n=norm(n[0]*[0,1,1]); x=np.array([1.,0,0]); u=np.cross(n,x); s=1.-.12*abs(y-1.32)/.19; ring=x*np.cos(a)[:,None]+u*np.sin(a)[:,None]; V_=np.vstack([q[0]+n*(h+.0016)*s+ring*r*s for r,h in prof]); N_=norm(np.vstack([ring*b+n*d for b,d in nn])); F_=[]
        for i in range(len(prof)-1):
            for j in range(k): m=(j+1)%k; F_+=[(i*k+j,(i+1)*k+j,(i+1)*k+m),(i*k+j,(i+1)*k+m,i*k+m)]
        F_=np.array(F_); f=np.cross(V_[F_[:,1]]-V_[F_[:,0]],V_[F_[:,2]]-V_[F_[:,0]]); F_=F_ if (f*N_[F_[:,0]]).sum()>0 else F_[:,[0,2,1]]; parts.append((V_,N_,F_,np.repeat(W,len(V_),0),np.repeat(x[None],len(V_),0))); at.append(q[0])
    return join(parts),at
def gold(B,sk,cam):
    T2=tris(B['q2']); R=B['R']; sel=T2[(R[T2].mean(1)[:,1]>1.66)&(R[T2].mean(1)[:,0]<.01)]; parts=[]; pxm=None; curves=[]
    vs_=np.unique(sel)
    def throw(p):
        o_,d_=ray(cam,0,EC(*p)); h_,_=hit(o_,d_,R,sel)
        if h_ is None: r_=R[vs_]-o_; a_=r_@d_; h_=R[vs_[np.argmin(np.linalg.norm(r_-a_[:,None]*d_,axis=1)+.02*(a_-a_.min()))]]      # past the edge of the head: the nearest skin
        return h_
    fpx=1402/2/np.tan(np.radians(cam.fov)/2)
    for pts,(a,b,c) in GOLD:
        p=np.array(pts,float); q=np.array([throw(x) for x in smooth_curve(np.c_[p,np.zeros(len(p))],max(len(p)*4,8))[0][:,:2]]); L=np.linalg.norm(np.diff(q,axis=0),axis=1).sum(); n=max(6,int(L/.0011)); q,_=smooth_curve(q[::2] if len(q)>12 else q,n); d=np.linalg.norm(q-cam.eye,axis=1)/fpx/2.6; u=np.linspace(0,1,n); w=np.interp(u,[0,.5,1],[a,b,c])*d*.5*1.05; w*=1.80*np.clip(np.minimum(u,1-u)*L/.0016,.35,1)**.5; parts.append(wire(sk,q,w,w*.80,sides=6)); curves.append(sk.at(q)[0])
    for x,y,r in BEADS: p=throw((x,y)); parts.append(bead(sk,p,r*np.linalg.norm(p-cam.eye)/fpx/2.6*.78))
    return join(parts),curves

def eye_of(Y,s,r=EYE):
    """centre of an eyeball that rests inside the lids"""
    isl=islands(); hv=set(Q[isl==0].ravel()); k=[k for k in (3,6) if np.sign(Y[np.unique(Q[isl==k])][:,0].mean())==s][0]; m=np.array([v for v in np.unique(Q[isl==k]) if v in hv]); from scipy.optimize import least_squares; c0=Y[np.unique(G['joint-l-eye' if s>0 else 'joint-r-eye'][0])].mean(0); return ball(Y,m,c0,s,r),m
def wet(B,sk,eyes):
    """what is wet about an eye: the light edge of the lower lid. With its colour"""
    parts=[]; cols=[]
    for s,(ce,mg) in zip((1,-1),eyes):
        P=B['Y'][mg]; x=P[:,0]*s; a,b=P[np.argmin(x)],P[np.argmax(x)]; mid=np.interp(x,[a[0]*s,b[0]*s],[a[1],b[1]]); lo=P[P[:,1]<=mid+1e-6]; lo=lo[np.argsort(lo[:,0]*s)]; cv,L=smooth_curve(lo,90); cv=cv[7:84]; d=cv-ce; cv=ce+norm(d)*np.maximum(np.linalg.norm(d,axis=1)-.0001,EYE+.00025)[:,None]; k=np.linspace(0,1,len(cv)); tp=np.clip(np.minimum(k,1-k)*7,.25,1)**.7; w=wire(sk,cv,.00040*tp,.00036*tp); parts.append(w); cols.append(np.tile([.50,.37,.325,1.],(len(w[0]),1)))
    return join(parts),np.vstack(cols)
def hairs(B,sk,cam,eyes):
    """the lashes: fine tapered ribbons, three bends each. The brows are drawn on his face sheet, hair by hair"""
    rng=np.random.default_rng(4); R=B['R']; T2=tris(B['q2']); sel=T2[(R[T2].mean(1)[:,1]>1.72)]; parts=[]; V_,N_,F_,W_,Tn=[],[],[],[],[]
    def strand(p0,d0,d1,L,w,n0,W0,lift):
        k=len(V_)*0+sum(len(x) for x in V_); t=np.linspace(0,1,5)[:,None]; q=p0+(d0*(t-t*t*.5)+d1*(t*t*.5))*L+n0*(lift*np.sin(t*np.pi*.8)*L+.00012); tg=norm(np.gradient(q,axis=0)); b=norm(np.cross(tg,n0)); ww=w*(1-t**1.6*.92); v=np.stack([q-b*ww,q+b*ww],1).reshape(-1,3); f=[]
        for i in range(4): a=k+2*i; f+=[(a,a+1,a+3),(a,a+3,a+2)]
        V_.append(v); N_.append(np.repeat(norm(n0)[None],10,0)); F_.extend(f); W_.append(np.repeat(W0[None],10,0)); Tn.append(np.repeat(tg,2,0))
    g=B['g']
    for s,(ce,mg) in zip((1,-1),eyes):
        P=B['Y'][mg]; x=P[:,0]*s; a,b=P[np.argmin(x)],P[np.argmax(x)]; mid=np.interp(x,[a[0]*s,b[0]*s],[a[1],b[1]]); up_=P[P[:,1]>=mid]; lo_=P[P[:,1]<=mid]      # upper and lower lid meet where the corners are
        for part,cnt,Ln,sg in ((up_,170,.0044,1),(lo_,74,.0025,-1)):
            part=part[np.argsort(part[:,0]*s)]; cv,_=smooth_curve(part,80)
            for i in range(cnt):
                u=.10+.88*(i+rng.uniform(-.4,.4))/cnt; p=cv[int(np.clip(u,0,1)*79)]; n=norm(p-ce); out=np.array([s*np.interp(u,[0,.5,1],[-.35,.12,.75]),0,0]); d0=norm(n+np.array([0,-.05*sg,0])+out*.6); d1=norm(n*.55+np.array([0,.66*sg,0])+out*1.25); w=sk.at(p[None])[2][0]; b=norm(np.cross(d1,n)); strand(p+n*.0004,d0,d1,Ln*np.interp(u,[0,.40,.75,.93,1],[.35,.62,.86,1.22,.9])*rng.uniform(.75,1.15),rng.uniform(.000032,.000055),norm(np.cross(b,d1)+n*.2),w,0)
    return np.vstack(V_),np.vstack(N_),np.array(F_),np.vstack(W_),np.vstack(Tn)
