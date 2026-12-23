"""The amber slot behind each jaw: a real opening with a lip, walls and a glowing floor, cut into the once-subdivided mesh.
Drawn as angle round the neck (0 in front, 90 at his side) and height, because that is how a neck unrolls."""
from muscle import *
from scipy.spatial import cKDTree
from scipy.interpolate import CubicSpline
OUT=np.array([(103,170.4),(94,171.2),(86,171.3),(78.5,170.7),(74,169.5),(71.6,168.0),(71.4,166.7),(72.4,165.4),(74.0,164.1),(75.6,163.0),(78,163.9),(83,165.3),(90,166.7),(98,167.8),(104,169.0)]); OUT=np.stack([88+(OUT[:,0]-88)*.52-(170.5-OUT[:,1])*1.45,OUT[:,1]],1)      # a wedge that leans forward as it runs down
RAD=.062
def unroll(p,side): zc=.026+(p[:,1]-1.67)*.06; return np.stack([np.arctan2(p[:,0]*side,p[:,2]-zc)*RAD,p[:,1]],1)
def across(p,side):
    """0 at the front edge of the slot, 1 at its back edge, by height"""
    o=np.stack([np.radians(OUT[:,0])*RAD,OUT[:,1]/100],1); n=len(o); c=CubicSpline(np.arange(n+1),np.vstack([o,o[:1]]),bc_type='periodic')(np.linspace(0,n,1200,endpoint=False)); a=unroll(p,side); ys=np.linspace(c[:,1].min()+.0006,c[:,1].max()-.0006,80); lo,hi=np.array([[c[np.abs(c[:,1]-y)<.0012,0].min(),c[np.abs(c[:,1]-y)<.0012,0].max()] for y in ys]).T; x0,x1=np.interp(a[:,1],ys,lo),np.interp(a[:,1],ys,hi); return np.clip((a[:,0]-x0)/np.maximum(x1-x0,1e-4),0,1)
def cut(P,Q1,side,bar=None):
    bar=np.zeros(len(P),bool) if bar is None else np.r_[bar,np.zeros(len(P)-len(bar),bool)]
    o=np.stack([np.radians(OUT[:,0])*RAD,OUT[:,1]/100],1); n=len(o); u=np.arange(n+1); c=CubicSpline(u,np.vstack([o,o[:1]]),bc_type='periodic')(np.linspace(0,n,400,endpoint=False)); N=vnormals(P,tris(Q1)); A=unroll(P,side)
    fc=P[Q1].mean(1); fa=A[Q1].mean(1); cand=(fc[:,0]*side>.01)&(np.abs(fc[:,1]-1.67)<.075)&(np.linalg.norm(fc[:,[0,2]]-[0,.026],axis=1)<.10)&(np.linalg.norm(fc[:,[0,2]]-[0,.026],axis=1)>.035)&~bar[Q1].any(1)&((norm(N[Q1].sum(1))*norm((fc-[0,0,.026])*[1,0,1])).sum(1)>.12)
    def inside(p):
        a,b=c,np.roll(c,-1,0); r=np.zeros(len(p),bool)
        for j in range(len(c)): m=(a[j,1]>p[:,1])!=(b[j,1]>p[:,1]); r^=m&(p[:,0]<(b[j,0]-a[j,0])*(p[:,1]-a[j,1])/(b[j,1]-a[j,1]+1e-12)+a[j,0])
        return r
    f=np.nonzero(cand)[0]; f=f[inside(fa[f])]; E_,fe,cn=edges(Q1); ef=[[] for _ in E_]
    for i,es in enumerate(fe):
        for e in es: ef[e].append(i)
    S=set(f.tolist())
    for _ in range(8):      # one clean patch: drop faces hanging on by a side, fill notches
        drop={i for i in S if sum(any(j in S for j in ef[e] if j!=i) for e in fe[i])<=1}; S-=drop; ring={j for i in S for e in fe[i] for j in ef[e]}-S; add={i for i in ring if sum(any(j in S for j in ef[e] if j!=i) for e in fe[i])>=3}; S|=add
        if not add and not drop: break
    f=np.array(sorted(S)); keep=np.setdiff1d(np.arange(len(Q1)),f); nxt={(a,b) for i in f for a,b in zip(Q1[i],np.roll(Q1[i],-1))}; bd={a:b for a,b in nxt if (b,a) not in nxt}; s0=next(iter(bd)); loop=[s0]
    while bd[loop[-1]]!=s0: loop.append(bd[loop[-1]])
    loop=np.array(loop); assert len(loop)==len(bd),(len(loop),len(bd)); K=len(loop); p=A[loop]
    area=lambda v:(v[:,0]*np.roll(v[:,1],-1)-v[:,1]*np.roll(v[:,0],-1)).sum(); d=int(np.sign(area(c-c.mean(0))*area(p-p.mean(0)))); s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(np.vstack([c,c[:1]]),axis=0),axis=1))]; L=s[-1]; best=None
    for k in range(0,400,2):
        t=np.interp((s[k]+d*np.arange(K)/K*L)%L,s,np.arange(401)); q=np.stack([np.interp(t,np.arange(401),np.r_[c[:,i],c[0,i]]) for i in (0,1)],1); e=((q-p)**2).sum(); best=(e,q) if best is None or e<best[0] else best
    q=best[1]; vs=np.unique(Q1[cand]); tr=cKDTree(A[vs]); P0,N0=P.copy(),N.copy()
    def skin(a,k=8):        # the original skin at an unrolled place
        dd,ii=tr.query(a,k=k); w=np.maximum(1-dd/(dd[:,-1:]*1.02+1e-9),0)**2/(dd+4e-4)**2; w/=w.sum(1,keepdims=True); ii=vs[ii]; X=(P0[ii]*w[...,None]).sum(1); nn=norm((N0[ii]*w[...,None]).sum(1)); aa=(A[ii]*w[...,None]).sum(1); J=a-aa; ang=a[:,0]/RAD; tang=np.stack([np.cos(ang)*side,np.zeros(len(a)),-np.sin(ang)],1); up=np.array([0,1.,0]); r=np.linalg.norm(X[:,[0,2]]-[0,.026],axis=1); X=X+tang*(J[:,:1]*r[:,None]/RAD)+up*J[:,1:]; return X-nn*0,nn
    P=P.copy(); X_=skin(q,14)[0]
    for _ in range(5): X_=.5*X_+.25*np.roll(X_,1,0)+.25*np.roll(X_,-1,0)
    P[loop]=X_
    # the skin around follows, sliding on the surface it came from
    Ad=adjacency(len(P),Q1[keep]); used=np.zeros(len(P),bool); used[np.unique(Q1[keep])]=True; dist=np.linalg.norm(A[:,None]-q[None,::2],axis=2).min(1); reg=used&(P[:,0]*side>.01)&(np.abs(P[:,1]-1.67)<.09)&(np.linalg.norm(P[:,[0,2]]-[0,.026],axis=1)<.12)&~bar; m=np.where(reg,smooth(.030,.008,dist),0); m[loop]=0; ids=np.nonzero(m>0)[0]; B=A.copy(); B[loop]=q
    for k in range(160): B[ids]+=(.7*m[ids])[:,None]*((Ad@B)[ids]-B[ids])
    X_,_=skin(B[ids]); w_=smooth(0,.12,m[ids])[:,None]; P[ids]=P[ids]*(1-w_)+X_*w_
    cen=q.mean(0)+[0,.002]; rings=[(.985,.0006),(.955,.0026),(.93,.0058),(.90,.0092),(.82,.0116),(.62,.0128),(.36,.0134)]; new=[]
    for sc,dp in rings: X_,nn=skin(cen+(q-cen)*sc,14); new.append(X_-nn*dp)
    base=len(P); idx=np.vstack([loop,base+np.arange(len(rings)*K).reshape(-1,K)]); quads=[]; mat=[]
    for r in range(len(rings)):
        for i in range(K): j=(i+1)%K; quads.append((idx[r,j],idx[r,i],idx[r+1,i],idx[r+1,j])); mat.append(0 if r<1 else 1)
    r2=idx[-1]; G2=new[-1]; o_=np.roll(np.arange(K),-int(np.argmax(G2[:,1]))); a_,b_=0,K-1
    while b_-a_>=3: quads.append((r2[o_[a_+1]],r2[o_[a_]],r2[o_[b_]],r2[o_[b_-1]])); mat.append(1); a_+=1; b_-=1
    Q3=np.array(quads)
    # wound the same way as the skin beside it
    ed={(x,y) for qd in Q1[keep] if len(set(qd)&set(loop))>=2 for x,y in zip(qd,np.roll(qd,-1))}; 
    if (Q3[0][0],Q3[0][1]) in ed: Q3=Q3[:,::-1]
    return np.vstack([P]+new),np.vstack([Q1[keep],Q3]),keep,np.array(mat),loop,K
