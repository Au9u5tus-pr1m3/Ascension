"""Noah, part one: the base mesh (MakeHuman, CC0) with the head that was fitted to Praj's three pictures (art/noah/fit), the swept skull and the shell ears."""
from mesh import *; import json
from scipy.sparse.linalg import splu
D_=np.load(HERE+'/data.npz'); V0=D_['V0'].astype(float); V=D_['V'].astype(float); Q=D_['Q'].astype(int); QT=D_['QT'].astype(int); UV=D_['UV'].astype(float); G={k:(np.array([int(x) for x in v.split(',')]),) for k,v in zip(D_['gn'],D_['gv'])}; T=tris(Q); top=V[np.unique(Q),1].max(); H,W_=1402,1122
c=view('front',(0,top-.12,0),.27,(800,900)); P=c(V)[:,:2]*2; z,_,_=raster(c,V,T); d=c(V)[:,2]; body=np.unique(Q); xi=np.clip((P[:,0]/2).astype(int),0,799); yi=np.clip((P[:,1]/2).astype(int),0,899); vis=np.zeros(len(V),bool); vis[body]=d[body]<z[yi[body],xi[body]]+.003
def pick(x,y): i=np.nonzero(vis)[0]; return i[np.argmin(((P[i]-[x,y])**2).sum(1))]
mirror={}; key={tuple(np.round(p,4)):i for i,p in enumerate(V0)}
for i,p in enumerate(V0):
    j=key.get(tuple(np.round(p*[-1,1,1],4)))
    if j is None: j=int(np.argmin(((V0-p*[-1,1,1])**2).sum(1)))
    mirror[i]=j
eyeR=G['helper-r-eye'][0]; eyeL=G['helper-l-eye'][0]; HV=np.array([i for i in np.unique(Q) if V[i,1]>top-.32]+list(eyeR)+list(eyeL))
def cams():
    out=[]
    for k in range(3): c=Cam((0,0,1),(0,0,0),float(D_['cam_fov'][k]),(1122,1402)); c.eye=D_['cam_eye'][k].copy(); c.R=D_['cam_R'][k].copy(); c.off=D_['cam_off'][k].copy(); out.append(c)
    return out
def proj(c,X,k=0): p=c(X); return p[:,:2]+c.off,p[:,2]
R1=[12002,7577,7570,7578,11973,7579,11983,7581,7580,12007,12162,12008,12009,12006,12005,7634,7571,11712,7564,12010,12001,12161,12004,12003]
mir=np.array([mirror[i] for i in range(len(V))]); M=np.array([-1,1,1])
def inside(loop):
    """faces enclosed by a vertex loop, found from the ear canal outwards"""
    E_,fe,cnt=edges(Q); key={tuple(e):i for i,e in enumerate(E_)}; wall={key[tuple(sorted((loop[i],loop[(i+1)%len(loop)])))] for i in range(len(loop))}
    ef=[[] for _ in E_]
    for f,es in enumerate(fe):
        for e in es: ef[e].append(f)
    start=np.nonzero((Q==12353).any(1))[0][0]; seen={start}; st=[start]
    while st:
        f=st.pop()
        for e in fe[f]:
            if e in wall: continue
            for g in ef[e]:
                if g not in seen: seen.add(g); st.append(g)
    return np.array(sorted(seen))
EL=inside(R1); fm={tuple(sorted(q)):i for i,q in enumerate(Q)}; ER=np.array([fm[tuple(sorted(mir[q]))] for q in Q[EL]])
Kf=np.setdiff1d(np.arange(len(Q)),np.r_[EL,ER]); QO=Q[Kf]; TO=tris(QO); EO,_,_=edges(QO); inL=np.setdiff1d(np.unique(Q[EL]),R1); inR=mir[inL]
def deform(X,ids,to,fixed,free,stiff=0.):
    """Smoothest displacement field that takes ids to their places and leaves fixed alone (bi-Laplacian over the surface)."""
    act=np.unique(np.r_[ids,fixed,free]); g=np.full(len(X),-1); g[act]=np.arange(len(act)); q=Q[(g[Q]>=0).all(1)]; A_=adjacency(len(act),g[q]); L=sparse.identity(len(act))-A_; K2=(L.T@L)+stiff*1e-6*sparse.identity(len(act)); d=np.zeros((len(act),3)); d[g[ids]]=to-X[ids]; con=np.zeros(len(act),bool); con[g[ids]]=True; con[g[fixed]]=True; f=~con; lu=splu(K2[f][:,f].tocsc()); r=-(K2[f][:,con]@d[con]); d[f]=lu.solve(np.asarray(r)); Y=X.copy(); Y[act]+=d; return Y
o2=lambda x,y:(440+x/5,y/5)      # the walking picture, five times enlarged
# the rim of the shell ear (his right one), point by point in the portrait and in the walking picture
RIMF=[((200,297),(186,320)),((222,301),(213,308)),((245,312),(245,304)),((262,328),(280,307)),((277,347),(310,320)),((291,368),(337,342)),((303,389),(360,372)),((312,412),(378,405)),((318,434),(392,440)),((325,460),(402,480)),((331,489),(408,516))]
RIMB=[((200,297),(186,320)),((203,322),(187,350)),((210,355),(195,385)),((221,392),(207,420)),((235,430),(222,455)),((250,466),(241,487)),((268,494),(265,515)),((285,513),(290,537)),((303,520),(330,552)),((322,514),(372,552)),((331,489),(408,516))]
def ray(c,k,p):
    q=np.array(p,float)-(c.off if hasattr(c,'off') else 0); w,h=c.wh; f=h/2/np.tan(np.radians(c.fov)/2); d=(q[0]-w/2)/f*c.R[0]-(q[1]-h/2)/f*c.R[1]+c.R[2]; return c.eye,norm(d)
def meet(cs,a,b,wb=.35):
    A=np.zeros((3,3)); y=np.zeros(3)
    for (o,d),w in ((ray(cs[0],0,a),1.),(ray(cs[1],1,o2(*b)),wb)): P_=np.eye(3)-np.outer(d,d); A+=w*P_; y+=w*P_@o
    return np.linalg.solve(A,y)
def resample(p,n,smooth_=2):
    from scipy.interpolate import splprep,splev
    s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; tck,u=splprep(p.T,s=len(p)*(smooth_*1e-3)**2,k=3); f=np.linspace(0,1,400); q=np.array(splev(f,tck)).T; s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; t=np.interp(np.linspace(0,s[-1],n),s,f); return np.array(splev(t,tck)).T
def dome(X,top_=.012,back=.031,wide=.012,full=.095,crown=.09):
    """Sweep the skull up and back, more behind than in front, less towards the sides."""
    b=pick(570,716); yb,zb=X[b,1],X[b,2]; c=np.array([0,yb+.012,zb-.098]); v=X[HV]-c; ph=np.degrees(np.arctan2(v[:,1],v[:,2])); ph=np.where(ph<-90,ph+360,ph); r=np.hypot(v[:,1],v[:,2])
    a=np.interp(ph,[-90,8,25,45,65,90,115,140,165,185,205,225,245,270],[0,0,.004,.011,.0165,top_+.002,top_+.006,back*.84,back*.98,back,back*.74,back*.36,.004,0]); w=(1-.42*np.clip(np.abs(v[:,0])/.078,0,1.1)**2)*smooth(.02,.055,r)
    Y=X.copy(); d=np.stack([np.zeros(len(v)),np.sin(np.radians(ph))*.92,np.cos(np.radians(ph))],1); Y[HV]+=d*(a*w)[:,None]; k=smooth(yb-.01,yb+.05,X[HV][:,1])*smooth(zb-.02,zb-.07,X[HV][:,2]); Y[HV,0]*=1+wide*k; h=X[HV][:,1]; k=smooth(yb-.012,yb+.016,h)*smooth(top-.004,top-.045,h)*smooth(zb-.035,zb-.085,X[HV][:,2]); Y[HV,0]*=(1+full*k)*(1-crown*smooth(top-.062,top+.004,h)); return Y
def relax(X,ids,n=8,lam=.5):
    a=adjacency(len(X),QO); Y=X.copy(); m=np.zeros(len(X)); m[ids]=1
    for _ in range(n): Y+=lam*m[:,None]*((a@Y)-Y)
    return Y
def ears(X,cs):
    f=resample(np.array([meet(cs,*p) for p in RIMF]),13); b=resample(np.array([meet(cs,*p) for p in RIMB]),13); f[0]=b[0]=(f[0]+b[0])/2; f[-1]=b[-1]=(f[-1]+b[-1])/2
    rim=np.zeros((24,3))
    for i in range(13): rim[(4-i)%24]=f[i]
    for i in range(1,12): rim[4+i]=b[i]
    rimR=rim; rimL=rim*M; ids=np.r_[R1,mir[R1]]; to=np.vstack([rimL,rimR])
    eo=X[pick(503,838)]; fixed=np.array([i for i in np.unique(QO) if (X[i,2]>eo[2]-.006) or X[i,1]<top-.33 or (X[i,1]<eo[1]-.075 and X[i,2]>eo[2]-.05)]); fixed=np.setdiff1d(fixed,ids); free=np.setdiff1d(np.unique(QO),np.r_[ids,fixed]); return deform(X,ids,to,fixed,free),rimL

FOLD=np.array([(1.0,0,0),(.968,.4,0),(.925,2.0,0),(.875,5.2,0),(.80,9.4,-.4),(.725,12.2,.0),(.665,13.0,1.6),(.62,13.4,3.0),(.575,14.2,2.2),(.52,16.2,.2),(.46,18.6,-.4),(.41,20.0,1.4),(.37,21.0,2.4),(.33,22.8,1.4),(.27,27.,0),(.20,33.,0),(.12,37.,0),(.05,38.5,0)])
def shell(X,Qs,loop,side):
    """Rings of quads from the rim inwards. Returns new verts, new quads (indices follow X), uv-ish (ring, angle) per vertex."""
    P=X[loop]; C0=P.mean(0); u,s_,vt=np.linalg.svd(P-C0); a=vt[2]; a=a*np.sign(a[0]*side)      # out of the hollow
    fr=P[np.array([18,19,20,21])].mean(0)-C0; Cc=.52*fr+np.array([0,-.006,0]); Cc-=a*(Cc@a); new=[]; n=len(loop); base=len(X); pl=((P-C0)@a)
    rad=norm(P-C0); bw=.5-.5*(rad@norm(fr)); bw=smooth(.12,.75,bw)
    for k,d,h in FOLD[1:]:
        c=C0+(1-k)**1.15*Cc; q=c+k*(P-C0)-np.outer((d-h*bw)*1e-3,a)-np.outer(pl*(1-k)*k,a); new.append(q)
    new=np.array(new); idx=np.vstack([loop,base+np.arange(len(new)*n).reshape(-1,n)]); quads=[]
    for r in range(len(new)):
        for i in range(n): j=(i+1)%n; quads.append((idx[r,i],idx[r,j],idx[r+1,j],idx[r+1,i]))
    # close the bottom with a small grid: 24 = 4 sides of 6
    L=idx[-1]; m=6; g=np.zeros((m+1,m+1),int); g[0,:]=L[0:7]; g[:,m]=L[6:13]; g[m,::-1]=L[12:19]; g[::-1,0]=np.r_[L[18:24],L[0]]; ext=[]; p0=base+len(new)*n; Z=np.vstack([X,new.reshape(-1,3)])
    for r in range(1,m):
        for c in range(1,m):
            g[r,c]=p0+len(ext); w=r/m; h=c/m; ext.append(((1-w)*Z[g[0,c]]+w*Z[g[m,c]]+(1-h)*Z[g[r,0]]+h*Z[g[r,m]])/2 if c<m else 0)
    for r in range(m):
        for c in range(m): quads.append((g[r,c],g[r,c+1],g[r+1,c+1],g[r+1,c]))
    quads=np.array(quads); V2=np.vstack([X,new.reshape(-1,3),np.array(ext)])
    # wind like the rest: compare with a neighbour quad across the rim
    e={(q[i],q[(i+1)%4]) for q in Qs if len(set(q)&set(loop))>=2 for i in range(4)}
    if (loop[0],loop[1]) in e: quads=quads[:,::-1]
    rings=np.r_[np.repeat(np.arange(1,len(new)+1),n),np.full(len(ext),len(new)+1)]; ang=np.r_[np.tile(np.arange(n)/n,len(new)),np.zeros(len(ext))]
    return V2,quads,rings,ang
def build():
    # human ears (Praj, 23 Dec): the faces inside the ear loop come back, no shells
    X,cs=dome(D_['head'].astype(float),top_=.012,back=.031,wide=.012,full=.090,crown=.085),cams(); return X,np.vstack([QO,Q[EL],Q[ER]]),cs,dict(nv=len(X),n1=len(X),qL=len(EL),qR=len(ER))
def build_shell():
    X,cs=D_['head'].astype(float),cams(); X=dome(X); X,rim=ears(X,cs); nv=len(X); X1,q1,r1,a1=shell(X,QO,np.array(R1),1); lR=mir[np.array(R1)]; X2,q2,r2,a2=shell(X1,QO,lR,-1); return X2,np.vstack([QO,q1,q2]),cs,dict(nv=nv,n1=len(X1),ringL=r1,ringR=r2,qL=len(q1),qR=len(q2))
