"""What is set into him: silver seams, the gold at his temple, brows and lashes, and the eyes. Every piece takes its weights from the skin under it."""
from flow import *; from lines import *
SEAMS={'shoulder':('F 15.3 159.4,F 14.8 157.2,F 16.0 154.6,F 18.2 151.3,F 20.5 147.2,F 22.3 142.8,L 3.0 139.0,L .6 136.9,L -1.9 139.2,B 24.1 143.6,B 22 148.2,B 19.2 152,B 16.8 155.4,B 15.7 158.4',True,1.45,.95),
 'hip':('B 1.6 111.5,B 4.6 115.4,B 9 117.4,B 12.6 117.0,L -.5 116.6,L 3.6 115.6,F 13.7 114.4,F 12.2 111.8,F 10.4 107.8,F 8.5 103.8,F 6.4 100.0,F 4.6 97.4',False,1.35,.9),
 'knee':('F 4.9 57.3,F 5.5 56.3,F 6.2 58.4,F 7.4 61.2,F 9.4 62.7,F 11.4 61.9,F 12.9 59.1,F 13.6 55.8,F 14.4 56.7',False,1.25,.85)}
def any_pick(st,tok,skip=None):
    v,a,u=tok.split(); a,u=float(a)/100,float(u)/100*BS; d=VD[v]; i=st.left; ax=0 if v in 'FB' else 2; e=np.hypot(st.P[i,ax]-a,st.P[i,1]-u); f=st.N[i]@d; m=(e<.012)&(f>.1)
    if skip is not None: m&=skip[i]<.4
    i=i[m]; e=e[m]; dep=st.P[i]@d; return i[np.argmax(dep-1.5*e)]
def smooth_curve(P,n,closed=False,s=0):
    """evenly spaced points on a smooth curve through P"""
    if closed: P=np.vstack([P,P[:1]])
    t=np.r_[0,np.cumsum(np.sqrt(np.linalg.norm(np.diff(P,axis=0),axis=1)))]; c=CubicSpline(t,P,bc_type='periodic' if closed else 'natural'); f=np.linspace(0,t[-1],1200); q=c(f); L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; g=np.interp(np.linspace(0,L[-1],n+1 if closed else n),L,f); r=c(g); return (r[:-1] if closed else r),L[-1]
class Skin:
    """nearest place on the high mesh, with normal and weights"""
    def __init__(s,R,N,W,T_): s.R,s.N,s.W=R,N,W; s.t=cKDTree(R)
    def at(s,p,k=6):
        d,i=s.t.query(p,k=k); w=np.maximum(1-d/(d[:,-1:]*1.05+1e-9),0)**2/(d+2e-4)**2; w/=w.sum(1,keepdims=True); n=norm((s.N[i]*w[...,None]).sum(1)); c=(s.R[i]*w[...,None]).sum(1); q=p-n*((p-c)*n).sum(1,keepdims=True); return q,n,(s.W[i]*w[...,None]).sum(1)
def wire(sk,P,wd,ht,closed=False,sides=7,sink=.35,round_ends=True):
    """a half-sunk wire along points on the skin. wd, ht: half width and height in metres, one per point"""
    P,n,W=sk.at(P); m=len(P)
    for _ in range(3): n=norm(n+.5*(np.roll(n,1,0)+np.roll(n,-1,0)) if closed else np.vstack([n[:1],n[1:-1]+.5*(n[:-2]+n[2:]),n[-1:]]))
    t=norm(np.roll(P,-1,0)-np.roll(P,1,0)) if closed else norm(np.gradient(P,axis=0)); b=norm(np.cross(t,n)); a=np.radians(np.linspace(-24,204,sides)); wd=np.broadcast_to(wd,m); ht=np.broadcast_to(ht,m); V_=[];N_=[]
    for k in a: V_.append(P+b*(np.cos(k)*wd)[:,None]+n*((np.sin(k)*(1)-sink*0)*ht)[:,None]); N_.append(norm(b*(np.cos(k)*ht)[:,None]+n*(np.sin(k)*wd)[:,None]))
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
    R,g=B['R'],B['g']; st=Strokes(B['Z'],B['ZN'],B['arm'],B['leg']); parts=[]; curves=[]
    for nm,(txt,closed,w,h) in SEAMS.items():
        ids=[any_pick(st,t,B['arm'] if nm!='shoulder' else None) for t in txt.split(',')]; P=R[ids]*np.where(R[ids][:,:1]<0,M,1.); P,L=smooth_curve(P,int(sum(np.linalg.norm(np.diff(P,axis=0),axis=1))/.0042),closed); m=len(P); k=np.arange(m)/(m-1); tp=np.ones(m) if closed else np.clip(np.minimum(k,1-k)*L/.012,.18,1)**.6
        pt=wire(sk,P,w*1e-3*tp,h*1e-3*tp,closed); parts+=[pt,mirrored(pt,g)]; curves+=[np.c_[sk.at(P)[0],np.broadcast_to(w*1e-3*tp,m)],np.c_[sk.at(P)[0]*M,np.broadcast_to(w*1e-3*tp,m)]]
    for s in ('.L','.R'):      # round the wrist, a little aslant
        i=g.i['hand'+s]; j=g.i['fore2'+s]; ax=g.R[j][:,1]; c=g.P[i]-ax*.012; x=norm(np.cross(ax,[0,1,.2])); y=np.cross(ax,x); th=np.linspace(0,2*np.pi,61)[:-1]; near=np.nonzero(np.linalg.norm(R-c,axis=1)<.055)[0]; near=near[(B['W'][near][:,[k for k,n_ in enumerate(g.n) if n_.endswith(s)]].sum(1)>.5)]; q=R[near]-c; P=[]
        for a in th: d=x*np.cos(a)+y*np.sin(a)+ax*.22*np.cos(a+.6); d=norm(d); perp=np.linalg.norm(q-np.outer(q@d,d),axis=1); ok=(q@d>0); P.append(R[near[ok][np.argmin(perp[ok])]])
        P=np.array(P); 
        for _ in range(8): P=.5*P+.25*np.roll(P,1,0)+.25*np.roll(P,-1,0); P=sk.at(P)[0]
        P,_=smooth_curve(P,44,True); parts.append(wire(sk,P,.00125,.0009,True)); curves.append(np.c_[P,np.full(len(P),.00125)])
    ids=[any_pick(st,t) for t in 'B .05 160.6,B .05 152,B .05 142,B .05 132,B .05 122,B .05 116,B .05 112.4'.split(',')]; P=R[ids]*[0,1,1]; P,L=smooth_curve(P,120); u=np.linspace(0,1,120); w=np.interp(u,[0,.08,.22,.45,.8,.95,1],[.7,1.5,3.4,4.5,4.3,2.4,.6])*1e-3; parts.append(wire(sk,P,w,w*.36,sides=9)); curves.append(np.c_[sk.at(P)[0],w])
    return join(parts),curves
def gold(B,sk,cam):
    T2=tris(B['q2']); R=B['R']; sel=T2[(R[T2].mean(1)[:,1]>1.66)&(R[T2].mean(1)[:,0]<.01)]; parts=[]; pxm=None; curves=[]
    def throw(p): o_,d_=ray(cam,0,EC(*p)); h_,_=hit(o_,d_,R,sel); return h_
    fpx=1402/2/np.tan(np.radians(cam.fov)/2)
    for pts,(a,b,c) in GOLD:
        p=np.array(pts,float); q=np.array([throw(x) for x in smooth_curve(np.c_[p,np.zeros(len(p))],max(len(p)*4,8))[0][:,:2]]); L=np.linalg.norm(np.diff(q,axis=0),axis=1).sum(); n=max(6,int(L/.0011)); q,_=smooth_curve(q[::2] if len(q)>12 else q,n); d=np.linalg.norm(q-cam.eye,axis=1)/fpx/2.6; u=np.linspace(0,1,n); w=np.interp(u,[0,.5,1],[a,b,c])*d*.5*1.05; w*=1.45*np.clip(np.minimum(u,1-u)*L/.0016,.35,1)**.5; parts.append(wire(sk,q,w,w*.80,sides=6)); curves.append(sk.at(q)[0])
    for x,y,r in BEADS: p=throw((x,y)); parts.append(bead(sk,p,r*np.linalg.norm(p-cam.eye)/fpx/2.6*.78))
    return join(parts),curves

def eye_of(Y,s,r=.0126):
    """centre of an eyeball that rests inside the lids"""
    isl=islands(); hv=set(Q[isl==0].ravel()); k=[k for k in (3,6) if np.sign(Y[np.unique(Q[isl==k])][:,0].mean())==s][0]; m=np.array([v for v in np.unique(Q[isl==k]) if v in hv]); from scipy.optimize import least_squares; c0=Y[np.unique(G['joint-l-eye' if s>0 else 'joint-r-eye'][0])].mean(0); return least_squares(lambda c:np.linalg.norm(Y[m]-c,axis=1)-r-.0003,c0).x,m
def hairs(B,sk,cam,eyes):
    """brows and lashes: fine tapered ribbons, three bends each"""
    rng=np.random.default_rng(4); R=B['R']; T2=tris(B['q2']); sel=T2[(R[T2].mean(1)[:,1]>1.72)]; parts=[]; V_,N_,F_,W_,Tn=[],[],[],[],[]
    def strand(p0,d0,d1,L,w,n0,W0,lift):
        k=len(V_)*0+sum(len(x) for x in V_); t=np.linspace(0,1,5)[:,None]; q=p0+(d0*(t-t*t*.5)+d1*(t*t*.5))*L+n0*(lift*np.sin(t*np.pi*.8)*L+.00012); tg=norm(np.gradient(q,axis=0)); b=norm(np.cross(tg,n0)); ww=w*(1-t**1.6*.92); v=np.stack([q-b*ww,q+b*ww],1).reshape(-1,3); f=[]
        for i in range(4): a=k+2*i; f+=[(a,a+1,a+3),(a,a+3,a+2)]
        V_.append(v); N_.append(np.repeat(norm(n0+.35*b*0)[None],10,0)); F_.extend(f); W_.append(np.repeat(W0[None],10,0)); Tn.append(np.repeat(tg,2,0))
    line=[]; 
    for x,y in BROW: o_,d_=ray(cam,0,(x,y)); h_,_=hit(o_,d_,R,sel); line.append(h_*M)
    for x,y in BROWL: o_,d_=ray(cam,0,(x,y)); h_,_=hit(o_,d_,R,sel); line.append(h_) if False else None
    c,L=smooth_curve(np.array(line),60)
    for s in (1,-1):
        cc=c*[s,1,1]; tg=norm(np.gradient(cc,axis=0)); q,n,W=sk.at(cc); up=norm(np.cross(n,tg)); up*=np.sign(up[:,1:2])
        for i in range(640):
            u=rng.beta(1.05,1.15); a=u*59; j=int(a); wd=np.interp(u,[0,.12,.45,.75,1],[.0024,.0031,.0032,.0022,.0006]); v=rng.uniform(-1,1); v=np.sign(v)*abs(v)**.8; p=cc[j]+(cc[min(j+1,59)]-cc[j])*(a-j)+up[j]*v*wd; rise=np.interp(u,[0,.10,.3,.6,1],[1.35,.95,.55,.22,.0])-.38*v*np.interp(u,[0,.4,1],[.4,1,1]); d=norm(tg[j]*np.cos(rise)+up[j]*np.sin(rise)+rng.normal(0,.10,3)); e=norm(tg[j]*np.cos(rise*.35)+up[j]*np.sin(rise*.35)-up[j]*max(v,0)*.25); p_,n_,w_=sk.at(p[None]); strand(p_[0],d,e,rng.uniform(.0052,.0088)*np.interp(u,[0,.15,1],[.75,1,.85]),rng.uniform(.00007,.000115),n_[0],w_[0],.10)
    g=B['g']
    for s,(ce,mg) in zip((1,-1),eyes):
        P=B['Y'][mg]; up_=P[P[:,1]>np.interp(P[:,0]*s,[.018,.042],[1.7455,1.7505])]; lo_=P[P[:,1]<=np.interp(P[:,0]*s,[.018,.042],[1.7455,1.7505])]
        for part,cnt,Ln,sg in ((up_,150,.0066,1),(lo_,70,.0036,-1)):
            part=part[np.argsort(part[:,0]*s)]; cv,_=smooth_curve(part,80)
            for i in range(cnt):
                u=.10+.88*(i+rng.uniform(-.4,.4))/cnt; p=cv[int(np.clip(u,0,1)*79)]; n=norm(p-ce); out=np.array([s*np.interp(u,[0,.5,1],[-.35,.12,.75]),0,0]); d0=norm(n*.9+np.array([0,-.15*sg,0])+out*.5); d1=norm(n*.35+np.array([0,1.0*sg,0])+out); w=np.zeros(len(g.n)); nm=('lidU' if sg>0 else 'lidD')+('.L' if s>0 else '.R'); w[g.i[nm]]=1; b=norm(np.cross(d1,n)); strand(p+n*.0004,d0,d1,Ln*np.interp(u,[0,.55,.85,1],[.45,.9,1.05,.8])*rng.uniform(.8,1.12),rng.uniform(.00008,.00012),norm(np.cross(b,d1)+n*.2),w,0)
    return np.vstack(V_),np.vstack(N_),np.array(F_),np.vstack(W_),np.vstack(Tn)
