"""The man of muscle fibre (Praj's turnaround, 23 Dec 2026): his bundles, the gold wires in their furrows, the way his strands run, and the game mesh with everything his sheets need."""
from trim import *; from picture import *; import glb,curves,export
from scipy import ndimage as ndi
FACE=.22
def snap(v,pts,W,reach=13,stiff=.045):
    """a smooth line through the points, each place of it moved sideways to the deepest part of the furrow, but never by a jump"""
    p=np.array([spot(v,x,y) for x,y in pts]); t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]; n=max(8,int(t[-1]/6)); u=np.linspace(0,t[-1],n); c=PchipInterpolator(t,p)(u); c=np.stack([ndi.gaussian_filter1d(c[:,k],1.5,mode='nearest') for k in (0,1)],1); c[0],c[-1]=p[0],p[-1]; d=np.gradient(c,axis=0); d/=np.linalg.norm(d,axis=1,keepdims=True)+1e-9; nn=np.stack([-d[:,1],d[:,0]],1); off=np.arange(-reach,reach+1); q=c[:,None]+nn[:,None]*off[None,:,None]; val=cv2.remap(W,q[...,0].astype(np.float32),q[...,1].astype(np.float32),cv2.INTER_LINEAR); e=-val+.0013*off[None]**2; e[0]+=.01*off**2; e[-1]+=.01*off**2; C=e[0].copy(); bk=[]; tr=stiff*(off[:,None]-off[None])**2
    for i in range(1,n): m=C[None]+tr; j=m.argmin(1); bk.append(j); C=m[np.arange(len(off)),j]+e[i]
    j=C.argmin(); s=[j]
    for b in bk[::-1]: j=b[j]; s.append(j)
    s=off[np.array(s[::-1])].astype(float); s=ndi.gaussian_filter1d(s,1.6,mode='nearest'); return c+nn*s[:,None]
def walls(v):
    n=VIEW[v][0]; g=cv2.imread(REF+n+'_groove.png',0).astype(np.float32)/255; au=cv2.imread(REF+n+'_gold.png',0).astype(np.float32)/255; m=cv2.imread(REF+n+'_mask.png',0)>127; a=cv2.imread(REF+n+'.png').astype(np.float32).mean(2)/255; G=lambda x,k:cv2.GaussianBlur(x,(0,0),k); l=np.log(np.maximum(a,.03)); wide=np.clip((G(l,16)-G(l,4))*1.7,0,1)
    for x,y,r in SPOTS[v]: cv2.circle(g,tuple(int(q) for q in spot(v,x,y)),r*3,0.,-1); cv2.circle(wide,tuple(int(q) for q in spot(v,x,y)),r*3,0.,-1)
    return np.clip(np.maximum(.55*G(g,2.)+.75*np.minimum(G(g,2.6)*1.3,1)*np.clip(wide*2.2,0,1),G(au,1.4)*1.3),0,1),m
LINES={}
def lines(v):
    """the traced furrows of one side, lying in the darkest valley of the picture"""
    if v not in LINES: W,m=walls(v); W=cv2.GaussianBlur(W.astype(np.float32),(0,0),1.6); LINES[v]=([(k,snap(v,p,W)) for k,p in curves.read(v)],m)
    return LINES[v]
CALM=(('F',[(311,160),(330,156),(353,153),(372,166),(388,184),(395,200),(384,214),(368,223),(345,227),(322,225),(311,214)]),('F',[(300,303),(345,303),(346,320),(338,365),(330,395),(312,416),(300,416)]),('L',[(616,170),(650,150),(668,150),(666,190),(674,206),(655,222),(632,231),(616,226)]))      # chest and hip shell: only the traced furrows, nothing out of the picture's light
def skullline(v,k,p): return k=='s' and p[:,1].mean()<spot(v,0,122)[1]      # his skull has ridges of its own (ridges); the traced ones only show the strands their way
def backs(v,mm=PX/3):
    """how deep (m) the surface lies under the top of its bundle, seen from one side: round towards the furrow, steep at its edge, flat on the top. A narrow bundle does not reach the height of a broad one"""
    ln,m=lines(v); z=np.zeros(m.shape,np.uint8); z2,z3=z.copy(),z.copy()
    for k,p in ln:
        if skullline(v,k,p): continue
        q=[(p*16).round().astype(np.int32)]; cv2.polylines(z if k not in 'st' else z2,q,False,255,2,cv2.LINE_8,shift=4)
        if k in 'GD': cv2.polylines(z3,q,False,255,2,cv2.LINE_8,shift=4)
    D=lambda z:cv2.GaussianBlur(ndi.distance_transform_edt(z==0).astype(np.float32)*mm,(0,0),1.2) if z.any() else np.full(m.shape,9.,np.float32); d1,d2,d3=D(z),D(np.maximum(z,z2)),D(z3); sk=np.ones(m.shape,np.float32); sk[:int(spot(v,0,112)[1])]=1.7; sk=cv2.GaussianBlur(sk,(0,0),12)
    h=-.0078*np.exp(-d1/.0105)-.0024*sk*np.exp(-d2/.0065)-.0030*np.exp(-(d1/.0017)**2)-.0014*sk*np.exp(-(d2/.0015)**2)-.0060*np.exp(-d3/.013)-.0034*np.exp(-(d3/.0030)**2)
    c=np.zeros(m.shape,np.float32)
    for w,poly in CALM:
        if w==v: cv2.fillPoly(c,[np.array([spot(v,*q) for q in poly]).round().astype(np.int32)],1.)
    return np.maximum(h+relief(v)*.26*(1-cv2.GaussianBlur(c,(0,0),6)),-.023).astype(np.float32)
def darks(v,mm=PX/3):
    """how dark the furrow is, 0 to 1, seen from one side: a narrow soft line in its bottom and a breath of shade beside it; hardly any where gold lies in it"""
    ln,m=lines(v); z=np.zeros(m.shape,np.uint8); z2,z3=z.copy(),z.copy()
    top_=spot(v,0,112)[1]
    for k,p in ln:
        if not skullline(v,k,p): cv2.polylines(z3 if k in 'GgD' else z2 if k in 'st' else z,[(p*16).round().astype(np.int32)],False,255,2,cv2.LINE_8,shift=4)
    D=lambda z:cv2.GaussianBlur(ndi.distance_transform_edt(z==0).astype(np.float32)*mm,(0,0),1.) if z.any() else np.full(m.shape,9.,np.float32); d1,d2,d3=D(z),D(z2),D(z3); e=lambda d,r:np.exp(-(d/r)**2)
    return np.clip(np.maximum.reduce([.70*e(d1,.0014)+.13*np.exp(-d1/.006),.46*e(d2,.0013)+.08*np.exp(-d2/.005),.46*e(d3,.0020)+.12*np.exp(-d3/.006)])*np.interp(np.arange(m.shape[0]),[top_-12,top_+30],[0.,1.])[:,None],0,1).astype(np.float32)
def ridges(V):
    """six broad ridges on either side of his skull, combed back from the middle of his forehead towards the nape, as the meridians of a melon run: how deep (m) the skin lies under their backs"""
    F,K_=np.array([0,1.765,.150]),np.array([0,1.690,-.100]); d=(F-K_)/np.linalg.norm(F-K_); u=np.array([0,1.,0]); u=u-d*(u@d); u/=np.linalg.norm(u); q=V-K_; q=q-(q@d)[:,None]*d; r_=np.linalg.norm(q,axis=1); a=np.degrees(np.arctan2(np.abs(V[:,0]),q@u)); e=np.radians(np.abs(a[:,None]-np.array([8.,23,38.5,54.5,71,88]))).min(1)*r_
    ear=np.clip(1.5*np.exp(-((np.abs(V[:,0])-.085)/.030)**2-((V[:,1]-1.736)/.046)**2-((V[:,2]-.003)/.044)**2),0,1); g=smooth(.040,.092,np.linalg.norm(V-F,axis=1))*smooth(.034,.095,np.linalg.norm(V-K_,axis=1))*(1-ear)*smooth(104,90,a)*np.where(V[:,2]>.02,1-(1-smooth(1.763,1.785,V[:,1]))*smooth(.02,.06,V[:,2]),1.)*smooth(1.672,1.732,V[:,1])*(1-smooth(46,64,a)*smooth(-.015,.045,V[:,2]))
    return (-.0044*(.42*np.exp(-(e/.0028)**2)+.54*np.exp(-e/.0062))*g).astype(np.float32)
def headmask(V): return smooth(1.585,1.65,V[:,1])*smooth(-.01,.03,V[:,2])*(1-smooth(1.788,1.812,V[:,1]))
def gate(V,hand):
    """where the bundles of the picture hold: not on the face, the ears, the hands and the toes, which have forms of their own, and not on the shell of the hips"""
    toes=smooth(.055,.030,V[:,1])*smooth(.06,.10,V[:,2]); ear=np.exp(-((np.abs(V[:,0])-.080)/.022)**2-((V[:,1]-1.736)/.042)**2-((V[:,2]-.003)/.040)**2); hip=np.exp(-(V[:,0]/.050)**4)*smooth(.90,.935,V[:,1])*smooth(1.06,1.00,V[:,1])*smooth(.0,.05,V[:,2]); return (1-headmask(V))*(1-.9*toes)*(1-np.clip(1.8*ear,0,1))*(1-.9*hip)*(1-np.clip(hand*1.3-.15,0,1))
def lay(B,mirror_=True):
    """the depth of the bundles at every point of the mesh, from the three sides, his left half and its mirror"""
    V,NV,A,w=B['V'],B['NV'],B['A2'],B['w']; h=sum(w[v]*Views.read(backs(v),v,B['Ph'])[:,0] for v in 'FBL'); hb=h.copy()
    for _ in range(14): hb=.4*hb+.6*(A@hb)
    s=B['sure']; h=h*s+hb*(1-s); L=V[:,0]>=-1e-4; i,j=np.nonzero(L)[0],np.nonzero(~L)[0]; d,k=cKDTree(V[i]).query(V[j]*M,k=3); ww=1/(d+1e-4)**2; h[j]=(h[i][k]*ww).sum(1)/ww.sum(1)
    for _ in range(4): h=.5*h+.5*(A@h)
    return h*gate(V,B['hand'])+.38*ridges(V)      # his outline stays nearly round, light and shade show the rest
def skull(o): return np.maximum(smooth(1.772,1.800,o[:,1]),smooth(.035,-.005,o[:,2])*smooth(1.668,1.705,o[:,1]))
def round_skull(P,q,g,bar):
    """the outline of the picture was read every two centimetres and left corners in his skull: smoothed over three centimetres, and given back what smoothing takes away"""
    o=g.old(P); A=adjacency(len(P),q); near=np.zeros(len(P)); near[bar]=1
    for _ in range(5): near=np.maximum(near,A@near)
    w=(skull(o)*(1-smooth(.05,.5,near)))[:,None]; N=vnormals(P,tris(q)); X=P.copy()
    for _ in range(60): X+=w*.5*((A@X)-X)
    d=((P-X)*N).sum(1)
    for _ in range(120): d=.5*d+.5*(A@d)
    print('   skull rounded by up to %.1f mm'%(1e3*np.linalg.norm(P-X-N*d[:,None],axis=1).max())); return X+N*(d*w[:,0])[:,None]
def finer(q,q2,U,at,K):
    """the quads in K once more divided; their neighbours take up the new points on the shared edges, so nothing gapes. q: quads kept, at: their number in the whole net. Returns quads, corners in the sheet, and which quad each came from"""
    mids=q2[(at[:,None]*4+np.arange(4)[None]),1]; have=np.zeros(q2.max()+1,bool); have[mids[K]]=True; k=np.nonzero(K)[0]; nb=~K&have[mids].any(1); rest=np.nonzero(~K&~nb)[0]; Q=[q[rest],q2[(at[k][:,None]*4+np.arange(4)).ravel()]]; V=[U[rest],quad_uv_split(U[k])]; O=[rest,np.repeat(k,4)]; a,b,c=[],[],[]
    for i in np.nonzero(nb)[0]:
        p=[];u=[];s0=None
        for z in range(4):
            p.append(q[i,z]); u.append(U[i,z])
            if have[mids[i,z]]: s0=len(p) if s0 is None else s0; p.append(mids[i,z]); u.append((U[i,z]+U[i,(z+1)%4])/2)
        p=p[s0:]+p[:s0]; u=u[s0:]+u[:s0]
        for z in range(1,len(p)-1): a.append((p[0],p[z],p[z+1],p[z+1])); b.append((u[0],u[z],u[z+1],u[z+1])); c.append(i)
    if a: Q.append(np.array(a)); V.append(np.array(b)); O.append(np.array(c))
    return np.vstack(Q),np.vstack(V),np.concatenate(O)
def build():
    t=time.time(); Y,Qn,cs,info,g=man(); nq0=len(QO); isl=islands(); UA,ma=layout(UV[QT],isl); src=np.r_[Kf,EL,ER]; U0,mt0=UA[src],ma[src]
    S1,q1=catmull(len(Y),Qn); P=S1@Y; W=np.asarray(S1@g.W); U1=quad_uv_split(U0); m1=np.repeat(mt0,4); f0=np.repeat(np.arange(len(Qn)),4); bar=np.zeros(len(P),bool); bar[np.unique(q1[f0>=nq0])]=True; bar[np.unique(q1[f0<nq0])]=False
    # the hollow behind the jaw is cut where the older tables know it; narrower than it was, a wedge as in the picture
    P=g.old(P)-[0,.0050,.0085]
    for side in (1,-1):
        P2,q2,keep,mat,loop,K=cut(P,q1,side,bar); add=len(P2)-len(P); W=np.vstack([W,W[np.r_[np.tile(loop,7)][:add]] if add==7*K else W[np.resize(loop,add)]]); nf=len(q2)-len(keep); u=[]; x0=.86 if side>0 else .93
        for i in range(nf): r,k=divmod(i,K); u.append([(x0+.06*((k+1)/K),.17+.012*r),(x0+.06*k/K,.17+.012*r),(x0+.06*k/K,.17+.012*(r+1)),(x0+.06*((k+1)/K),.17+.012*(r+1))] if r<8 else [(x0,.17)]*4)
        U1=np.vstack([U1[keep],np.array(u)]); m1=np.r_[m1[keep],np.where(mat==1,2,0)]; f0=np.r_[f0[keep],np.full(nf,-1)]; P,q1=P2,q2; bar=np.r_[bar,np.zeros(len(P)-len(bar),bool)]
    P=g.new(P+[0,.0050,.0085]); P=round_skull(P,q1,g,bar); S2,q2=catmull(len(P),q1); R=S2@P; W2=export.eight(np.asarray(S2@W)); T2=tris(q2); A2=adjacency(len(R),q2); arm,leg,hand=region(W2,g); hand=np.clip(hand,0,1)
    M_,t_=carry(g,stance(g),W2); V=there(M_,t_,R); lo=V[:,1].min(); t_[:,1]-=lo; V[:,1]-=lo; NV=vnormals(V,T2); vw=Views(V,T2); Ph,w,sure=blend(vw,V,NV,A2)
    B=dict(R=R,q1=q1,q2=q2,W=W2,U1=U1,m1=m1,f0=f0,src=src,n1=len(P),g=g,cs=cs,info=info,Y=Y,Qn=Qn,A2=A2,V=V,NV=NV,Ph=Ph,w=w,sure=sure,arm=arm,leg=leg,hand=hand,M=M_,t=t_); h=lay(B); N=vnormals(R,T2); sl=np.zeros(len(R)); sl[np.unique(q2[np.repeat(m1,4)==2])]=1; h*=1-smooth(0,.5,A2@(A2@sl)); B['h']=h; B['R0'],B['N0']=R,N; R=R+N*h[:,None]; B['R']=R; B['N']=vnormals(R,T2); B['V']=there(M_,t_,R); B['NV']=vnormals(B['V'],T2); print('high mesh',len(R),'points, carved to %.1f mm, %.0f s'%(-h.min()*1e3,time.time()-t),flush=True); return B
def strand_way(B):
    """which way the strands run: read out of the picture where it shows them, and along the bones where it does not. Never kinks, and is alike on both halves"""
    V,NV,A2,g,W,w,Ph=B['V'],B['NV'],B['A2'],B['g'],B['W'],B['w'],B['Ph']; n=len(V); S=np.zeros((n,6)); mr=np.where(V[:,:1]<0,M,1.); Nh=NV*mr
    for v in 'FBL':
        z=np.load(REF+VIEW[v][0]+'_strands.npz'); a=z['angle'].astype(np.float32)*np.float32(np.pi/256); s=z['sure'].astype(np.float32)/255; G=lambda x:cv2.GaussianBlur(x,(0,0),5); c2,s2,ss=G(np.cos(2*a)*s),G(np.sin(2*a)*s),G(s); rd=lambda im:Views.read(im,v,Ph)[:,0]; c2,s2=rd(c2),rd(s2); th=.5*np.arctan2(s2,c2); k=np.clip(np.hypot(c2,s2),0,1); _,_,r,o=VIEW[v]; d=np.cos(th)[:,None]*r-np.sin(th)[:,None]*np.array([0,1.,0]); no=(Nh@o); d=d-o*((d*Nh).sum(1)/np.where(np.abs(no)<.15,.15,no))[:,None]; d=norm(d)*mr; e=(w[v]*k*B['sure'])[:,None]*(1-B['hand'])[:,None]; x,y,z_=d.T; S+=e*np.stack([x*x,y*y,z_*z_,x*y,x*z_,y*z_],1)
    G_,O=g.fk(stance(g)); ax=np.array([G_[i][:,1] for i in range(len(g.n))]); 
    for i,nm in enumerate(g.n):
        if nm in('hips','spine1','spine2','spine3','chest','neck1','neck2'): ax[i]=[0,-1.,0]
        if nm.startswith(('clav','delt')): ax[i]=[.45*(1 if nm.endswith('L') else -1),-.8,0]
        if nm in('head','jaw') or nm.startswith('lid'): ax[i]=[0,.75,-.65]
    F0=W@ax; F0=norm(F0-NV*(F0*NV).sum(1,keepdims=True)); x,y,z=F0.T; S+=.10*np.stack([x*x,y*y,z*z,x*y,x*z,y*z],1); face=headmask(V); S*=(1-.0*face)[:,None]; F=lead(S,F0,NV,A2,26); bad=~np.isfinite(F).all(1)|(np.linalg.norm(F,axis=1)<.5); F[bad]=F0[bad]
    # back into the pose he is built in
    Fb=np.linalg.solve(B['M'],F[...,None])[...,0]; N=B['N']; Fb=norm(Fb-N*(Fb*N).sum(1,keepdims=True)); Fb=one_way(B,Fb); B['FV']=norm(np.einsum('nij,nj->ni',B['M'],Fb)); return Fb
GOLD_W=dict(G=(.90,.75),D=(.90,.75),g=(.80,.68),h=(.65,.58),t=(.55,.50))      # half width and height of a thread, mm
def gold_lines(B,sk):
    """the gold: every traced gold line brought onto his surface, one line where two sides of the picture show the same, joined where they meet; and the branches at both temples"""
    V,R=B['V'],B['R']; vis={}; out=[]; L=V[:,0]>-.002
    for v in 'FBL': i=np.nonzero(L&(B['w'][v]>.12))[0]; vis[v]=(i,cKDTree(onto(v,V[i]*np.where(V[i][:,:1]<0,M,1.))))
    todo=[]
    for v in 'FBL':
        for k,p in lines(v)[0]:
            if k not in 'Gght': continue
            i,tr=vis[v]; d,j=tr.query(p,k=5); ok=d[:,0]<9; ww=1/(d+.8)**2; q=(V[i[j]]*ww[...,None]).sum(1)/ww.sum(1,keepdims=True); wt=(B['w'][v][i[j]]*ww).sum(1)/ww.sum(1); q=q[ok]; wt=wt[ok]
            if len(q)>=6: todo.append((k,v,q,wt))
    todo.sort(key=lambda a:-('Gght'[::-1].index(a[0])*1e3+a[3].mean()*200+len(a[2])*.2)); got=np.zeros((0,3)); gt=np.zeros((0,3)); kept=[]
    for k,v,q,wt in todo:
        s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))]; n=max(5,int(s[-1]/.004)); q=PchipInterpolator(s,q)(np.linspace(0,s[-1],n)); q=ndi.gaussian_filter1d(q,1.5,axis=0,mode='nearest'); t=norm(np.gradient(q,axis=0)); free=np.ones(n,bool)
        if len(got) and k!='t': d,j=cKDTree(got).query(q); free=~((d<.0125)&(np.abs((t*gt[j]).sum(1))>.55))|(d>.0125); free=ndi.binary_opening(free,iterations=2) if n>8 else free
        lab,c=ndi.label(free)
        for r in range(1,c+1):
            i=np.nonzero(lab==r)[0]
            if len(i)<7: continue
            a=q[i]
            for e in (0,-1):      # an end that comes near another line runs into it
                if len(got):
                    d,j=cKDTree(got).query(a[e])
                    if .002<d<(.030 if k!='t' else .007): a=np.vstack([got[j][None],a]) if e==0 else np.vstack([a,got[j][None]])
            kept.append((k,a)); got=np.vstack([got,a]); gt=np.vstack([gt,norm(np.gradient(a,axis=0))])
    # from the stance of the picture back into the pose he is built in, by the skin under each point
    tr=cKDTree(V); res=[]
    for k,a in kept:
        s=np.r_[0,np.cumsum(np.linalg.norm(np.diff(a,axis=0),axis=1))]; n=max(6,int(s[-1]/.0036)); a=PchipInterpolator(s,a)(np.linspace(0,s[-1],n)); a=ndi.gaussian_filter1d(a,1.6,axis=0,mode='nearest'); d,j=tr.query(a,k=8); ww=1/(d+5e-4)**2; ww/=ww.sum(1,keepdims=True); off=a[:,None]-V[j]; b=(R[j]+np.einsum('nkij,nkj->nki',np.linalg.inv(B['M'][j]),off))*ww[...,None]; res.append((k,b.sum(1)))
    return res
def rope(P,n,W,w,h,lift=0.,sides=7):
    """a half-sunk thread along points that already lie on the skin, with their normals and weights. w, h: half width and height in metres, one per point"""
    m=len(P); t=norm(np.gradient(P,axis=0)); b=norm(np.cross(t,n)); n=np.cross(b,t); a=np.radians(np.linspace(-24,204,sides)); w,h,lift=[np.broadcast_to(q,m) for q in (w,h,lift)]; c,s_=np.cos(a),np.sin(a)
    V=(P[:,None]+b[:,None]*(c[None]*w[:,None])[...,None]+n[:,None]*(s_[None]*h[:,None]+lift[:,None])[...,None]).reshape(-1,3); N=norm(b[:,None]*(c[None]*h[:,None])[...,None]+n[:,None]*(s_[None]*w[:,None])[...,None]).reshape(-1,3); i=np.arange(m*sides).reshape(m,sides); q=np.stack([i[:-1,:-1],i[1:,:-1],i[1:,1:],i[:-1,1:]],-1).reshape(-1,4); F=np.vstack([q[:,[0,1,2]],q[:,[0,2,3]]]); f=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
    if (f*N[F[:,0]]).sum()<0: F=F[:,[0,2,1]]
    return V,N,F,np.repeat(W,sides,0),np.repeat(t,sides,0)
def gold_mesh(B,sk):
    import skin; g=B['g']; parts=[]; C=[]; Lm=0; q=B['q1']; R=B['R']; u=(np.arange(5)+.5)/5; a,b=[x.ravel() for x in np.meshgrid(u,u)]; c=np.stack([(1-a)*(1-b),a*(1-b),a*b,(1-a)*b],1); net=np.einsum('kc,ncd->nkd',c,R[q]).reshape(-1,3); tr=cKDTree(net); G=lambda x,k:ndi.gaussian_filter1d(x,k,axis=0,mode='nearest'); long=lambda p:np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
    def lay_(p):
        """a line laid on the skin: an even curve, a point every 2.5 mm, with the skin's normal and weights, and how far it must be raised to lie on the game's own coarser net"""
        s=long(p); n=max(3,int(round(s[-1]/.025))+1); k=np.linspace(0,s[-1],n); f=G(np.stack([np.interp(np.linspace(0,s[-1],400),s,p[:,i]) for i in range(3)],1),6 if s[-1]>.06 else 2); f[0],f[-1]=p[0],p[-1]; p=PchipInterpolator(k,np.stack([np.interp(k,np.linspace(0,s[-1],400),f[:,i]) for i in range(3)],1))(np.linspace(0,s[-1],max(8,int(s[-1]/.0025))))
        P,nn,W=sk.at(p); e=P[[0,-1]].copy(); 
        for _ in range(2):
            pad=np.vstack([2*P[0]-P[8:0:-1],P,2*P[-1]-P[-2:-10:-1]]) if len(P)>9 else P; P=ndi.gaussian_filter1d(pad,3.2,axis=0)[8:-8] if len(P)>9 else P
        nn=norm(G(nn,5)); W=G(W,3); W/=W.sum(1,keepdims=True); t=norm(np.gradient(P,axis=0)); b=norm(np.cross(t,nn)); up=np.full(len(P),-9.)
        j=tr.query_ball_point(P,.0055)
        for i,l in enumerate(j):
            if l: e=net[l]-P[i]; x=e@nn[i]; y=np.linalg.norm(e-x[:,None]*nn[i],axis=1); o=y<.0014; up[i]=x[o].max() if o.any() else x[np.argmin(y)]
        up=np.where(up<-1,0,up); return P,nn,W,G(ndi.maximum_filter1d(np.clip(up,-.0015,.008),7),2.5)+.00015
    LAST=gold_lines(B,sk); H=skin.hands(g)['.L']; J,W0,al,bk=H['J'],H['W'],H['along'],H['back']; ac=norm(np.cross(al,bk)); L=(J[3,1]-W0)@al
    for f in (2,3,4):      # three threads in the seams on the back of his hand
        a0=W0+al*L*.10+ac*(((J[f,1]+J[f+1,1])/2-W0)@ac)*.46; a1=(J[f,1]+J[f+1,1])/2+al*.014; t=np.linspace(.10,.80 if f==3 else .72,24)[:,None]; LAST.append(('t',a0+(a1-a0)*t+bk*.016))
    for k,p in LAST:
        w,h=GOLD_W[k]; mid=np.abs(p[:,0]).max()<.006
        if mid: p=p*[0,1,1]
        P,n,W,up=lay_(p)
        if mid: P=P*[0,1,1]; n=norm(n*[0,1,1])
        s=long(P); e=np.minimum(s,s[-1]-s); tp=np.clip(e/.034,0,1)**.75*.86+.14; Lm+=s[-1]*(1 if mid else 2); pt=rope(P,n,W,w*1e-3*tp,h*1e-3*tp,up+h*2e-4*tp-(1-np.clip(e/.006,0,1))*.0006); parts.append(pt); C.append(np.c_[P+n*up[:,None],w*1e-3*tp])
        if not mid: parts.append(mirrored(pt,g)); C.append(C[-1]*[-1,1,1,1])
    # the knuckles of the spine
    sp=[c for c in C if np.abs(c[:,0]).max()<.002 and np.ptp(c[:,1])>.2]
    if sp:
        c=sp[0]
        for y in np.r_[np.arange(c[:,1].max()-.012,c[:,1].min()+.02,-.0255)]: q=c[np.argmin(np.abs(c[:,1]-y)),:3]; b=bead(sk,q,.0023); parts.append(b)
    print('gold: %d lines, %.1f m, %d triangles'%(len(C),Lm,sum(len(p[2]) for p in parts)),flush=True); return join(parts),C
def assemble(out):
    B=build(); B['flow']=strand_way(B); g=B['g']; R,N,F,W=B['R'],B['N'],B['flow'],B['W']; T2=tris(B['q2']); o=ao(R,T2,N,150,560,.003)[0]
    for e in ('.L','.R'): w=np.exp(-(np.linalg.norm(R-g.P[g.i['fore1'+e]],axis=1)/.055)**2); o+=(1-o)*.7*w
    B['ao']=o; sk=Skin(R,N,W,None); Au,B['sc']=gold_mesh(B,sk); eyes=[eye_of(B['Y'],s) for s in (1,-1)]; B['lids']=eyes; H_=hairs(B,sk,None,eyes); Wt,wc=wet(B,sk,eyes); sv=np.vstack(B['sc']); sd,si=cKDTree(sv[:,:3]).query(R); sd=np.maximum(sd-sv[si,3],0); import skin; X_=skin.regions(B)
    q=B['q1']; f0=B['f0']; isl=islands(); src=np.where(f0<0,-1,B['src'][np.maximum(f0,0)]); fi=np.where(src>=0,isl[src],-1); oq=o[q].max(1); drop=((fi==1)&((oq<.03)|(np.abs(R[q][:,:,0]).max(1)>.034)))|(np.isin(fi,(3,6))&(oq<.05)); ok=~drop; q=q[ok]; U=B['U1'][ok]; m=B['m1'][ok]; print('left out',int(drop.sum()),'hidden faces, kept',len(q),'quads')
    at_=np.nonzero(ok)[0]; fi=fi[ok]
    arms={s:sum(W[:,g.i[b+s]] for b in('arm1','arm2','fore1','fore2','hand'))+sum(W[:,i] for i,n in enumerate(g.n) if n.endswith(s) and n[0]=='f' and n[1].isdigit() or n.endswith(s) and n.startswith('meta'))+.55*W[:,g.i['delt'+s]] for s in('.L','.R')}; Ro=g.old(R); cutline=Ro[:,1]+.10*Ro[:,2]-1.628; node=np.full(len(q),1); node[cutline[q].mean(1)>0]=0
    for k,s in ((2,'.L'),(3,'.R')): node[arms[s][q].mean(1)>.5]=k
    co=g.old(R)[q].mean(1); K_=(node==0)&(m==0)&(fi==0)&(at_<len(f0))&(f0[at_]>=0)&(f0[at_]<len(QO))&(skull(co)>.02); q,U,o_=finer(q,B['q2'],U,at_,K_); node,m=node[o_],m[o_]; print('skull: %d quads made finer'%K_.sum())
    names=['noah_head','noah_body','noah_arm_l','noah_arm_r']; mats=['noah_skin_head','noah_skin_body','noah_glow']; parts={n:[] for n in names}; gl=np.unique(q[m==2]); hot=np.exp(-((Ro[:,1]-1.6705)/.0165)**2); dd,ii=cKDTree(R[gl]).query(R); spill=np.exp(-(dd/.0105)**1.4)*(.25+.75*hot[gl][ii]); n1=B['n1']; hq=B['h']
    def piece(qs,us,glow=False):
        key=np.round(us.reshape(-1,2)*16384).astype(np.int64); sg=np.where(np.einsum('ijk,ik->ij',F[qs],F[qs[:,0]])<0,-1,1); sg=np.where(sg.sum(1,keepdims=True)<0,-sg,sg); k=np.c_[qs.ravel(),key,sg.ravel()]; u,ix,inv=np.unique(k,axis=0,return_index=True,return_inverse=True); v=u[:,0]; j,w=export.bones8(W[v]); inv=inv.reshape(-1,4); ro=Ro[v]
        return dict(p=R[v],n=N[v],p0=B['R0'][v],n0=B['N0'][v],t=F[v]*u[:,3:4],f2=np.stack([np.arctan2(ro[:,0],ro[:,2]-.045)*.105/FACE+.5,(1.835-ro[:,1])/FACE],1),uv=us.reshape(-1,2)[ix],o=ro,v=B['V'][v],y=B['NV'][v],z=B['FV'][v]*u[:,3:4],w3=np.stack([B['w'][a][v] for a in 'FBL']+[B['sure'][v],hq[v]],1),x=X_[v],c=np.stack([np.clip(o[v]*1.08,0,1),hot[v] if glow else np.exp(-(sd[v]/.0040)**2),np.where(R[v,0]>0,across(ro-[0,.0050,.0085],1),across(ro-[0,.0050,.0085],-1)) if glow else headmask(B['V'][v]),1-np.clip(spill[v],0,1)],1),j=j,w=w,f=(lambda f:f[f[:,1]!=f[:,2]])(np.vstack([inv[:,[0,1,2]],inv[:,[0,2,3]]])))
    for k,n in enumerate(names):
        for mi,mn in enumerate(mats):
            s=(node==k)&(m==mi)
            if s.any(): parts[n].append((mn,piece(q[s],U[s],mi==2)))
    def extra(P,mn,pick_,col=None):
        V_,Nn,Ff,Ww,Tt=P; fc=pick_(V_[Ff].mean(1),Ww[Ff].mean(1))
        for k,n in enumerate(names):
            f=Ff[fc==k]
            if not len(f): continue
            v,inv=np.unique(f,return_inverse=True); j,w=export.bones8(Ww[v]); parts[n].append((mn,dict(p=V_[v],n=Nn[v],t=Tt[v],uv=np.zeros((len(v),2)),c=np.ones((len(v),4)) if col is None else col[v],j=j,w=w,f=inv.reshape(-1,3))))
    def where_(c,w):
        r=np.full(len(c),1); co=g.old(c); r[co[:,1]+.10*co[:,2]>1.628]=0
        for k,s in ((2,'.L'),(3,'.R')): a=sum(w[:,i] for i,n in enumerate(g.n) if n.endswith(s) and n.split('.')[0] in('arm1','arm2','fore1','fore2','hand'))+.55*w[:,g.i['delt'+s]]; r[a>.5]=k
        return r
    zero=lambda c,w:np.zeros(len(c),int); extra(Au,'noah_gold',where_); extra(Wt,'noah_wet',zero,wc); extra(H_,'noah_hair',zero); None
    r=EYE; th=np.r_[np.linspace(0,.62,20),np.linspace(.66,2.0,16)]; ph=np.linspace(0,2*np.pi,41)[:-1]; E_=[]
    for a in th: b=.00105*np.clip(1-(a/.60)**2,0,1)**1.3; rr=r+b; E_+=[(np.sin(a)*np.cos(e)*rr,np.sin(a)*np.sin(e)*rr,np.cos(a)*rr) for e in ph]
    E_=np.array(E_); n_=len(ph); f=[]
    for i in range(len(th)-1):
        for j in range(n_): k=(j+1)%n_; f+=[(i*n_+j,(i+1)*n_+j,(i+1)*n_+k),(i*n_+j,(i+1)*n_+k,i*n_+k)]
    f=np.array(f); en=vnormals(E_,f); en[:n_]=[0,0,1]; eye=dict(p=E_,n=en,t=np.tile([1.,0,0],(len(E_),1)),uv=E_[:,:2]/r*.5+.5,f=f); glb.write(out,parts,(g.n,g.par,g.P,g.R),{'noah_eye':[('noah_eye',eye)]}); tot={n:sum(len(d['f']) for _,d in p) for n,p in parts.items()}; print(tot,'sum',sum(tot.values()),'triangles;',os.path.getsize(out)//1024,'KB'); meta=dict(eyes={'L':[float(x) for x in eyes[0][0]*glb.C],'R':[float(x) for x in eyes[1][0]*glb.C]},eye_r=r,tall=1.86,bones=[n.replace('.','_') for n in g.n]); json.dump(meta,open(out.replace('.glb','.json'),'w')); return B,parts

STEEP=.9
def pictone(v):
    """from the picture's own light: the fine strands he drew, and the middling light and dark on every bundle"""
    n=VIEW[v][0]; a=cv2.imread(REF+n+'.png').astype(np.float32)/255; m=(cv2.imread(REF+n+'_mask.png',0)>127); m1=cv2.erode(m.astype(np.uint8),np.ones((7,7),np.uint8)).astype(np.float32); au=np.clip(cv2.GaussianBlur(cv2.imread(REF+n+'_gold.png',0).astype(np.float32)/255,(0,0),2.2)*2.4,0,1); G=lambda x,k:cv2.GaussianBlur(x,(0,0),k); L=np.maximum(a.mean(2),.03); mean=lambda x,k:G(x*m1,k)/np.maximum(G(m1,k),1e-3); L=L*(1-au)+mean(L,14)*.55*au
    for x,y,r in SPOTS[v]: c=np.zeros(L.shape,np.float32); cv2.circle(c,tuple(int(q) for q in spot(v,x,y)),r*3,1.,-1); c=G(c,4); L=L*(1-c)+mean(L,30)*c
    l=np.log(L); return (np.clip((l-mean(l,3.4))/.16,-1,1)*m1).astype(np.float32),(np.clip((mean(l,3.4)-mean(l,46))/.55,-1.2,.8)*m1).astype(np.float32)
def joints(p,n,x,seam,B):
    """the joints of his hands, as signed distances in metres, so that a groove stays one clean line on a coarse sheet: first the rings round every finger and the seam under the cuff of the forearm; second the seams between the plates on the back of the hand, the plate in the palm and the nails; third how deep the second ones are"""
    import skin; g=B['g']; H=skin.hands(g); R_=np.full(len(p),.05); G_=R_.copy(); S_=np.zeros(len(p)); cut=lambda d,t:np.where(np.abs(t)<np.abs(d),np.abs(t),np.abs(d))*np.where(d<0,-1,1)*np.where(t<0,-1,1); st=cKDTree(seam)
    def box(u,v,hu,hv,r): a,b=np.abs(u)-hu+r,np.abs(v)-hv+r; return np.hypot(np.maximum(a,0),np.maximum(b,0))+np.minimum(np.maximum(a,b),0)-r
    for e,k in skin.SIDE:
        h=H[e]; near=np.nonzero((x[:,1]>.3)&(p[:,0]*k>0))[0]; q=p[near].astype(np.float64); m=n[near].astype(np.float64); J,T,W,b=h['J'],h['T'],h['W'],h['back']; al=h['along']; ac=norm(np.cross(al,b)); ac=ac*np.sign((J[1,2]-W)@ac); fing=np.zeros(len(q),int); dd=np.full(len(q),9.)
        for f in range(1,6):      # which finger a point belongs to
            c=[J[f,1],J[f,2],J[f,3],T[f]]
            for a0,b0 in zip(c[:-1],c[1:]): t=np.clip(((q-a0)@(b0-a0))/((b0-a0)@(b0-a0)),0,1); d=np.linalg.norm(q-a0-t[:,None]*(b0-a0),axis=1); o=d<dd; dd[o]=d[o]; fing[o]=f
        r=np.full(len(q),.05); s2=r.copy(); w=np.zeros(len(q)); dors=m@b; along=(q-W)@al; L=(J[3,1]-W)@al
        for f in range(1,6):
            i=np.nonzero(fing==f)[0]; Q=q[i]; c=[J[f,1],J[f,2],J[f,3],T[f]]; up=h['thumb'] if f==1 else b; d=np.full(len(i),.05)
            if f>1: a=norm(norm(c[1]-c[0])+.42*up); d=cut(d,(Q-c[0])@a-.0125)
            for z in (1,2): a=norm(norm(c[z+1]-c[z])+norm(c[z]-c[z-1])); d=cut(d,(Q-c[z])@a+.0012)
            r[i]=d if f>1 else -d      # the hand itself has the same sign for all of them
            # the nail: a small plate let into the back of the tip
            ax=norm(T[f]-J[f,3]); nb=norm(up-ax*(up@ax)); sd=np.cross(ax,nb); Ln=np.linalg.norm(T[f]-J[f,3]); u=(Q-J[f,3])@ax; v=(Q-J[f,3])@sd; hw=.0058 if f==1 else .0040 if f==5 else .0047; dn=box(u-Ln*(.80 if f>1 else .78),v,.0066 if f>1 else .0080,hw,.0034); ok=(m[i]@nb>-.1)&(u>Ln*.3); s2[i]=np.where(ok,dn,s2[i]); w[i]=np.where(ok,smooth(.05,.35,m[i]@nb)+1e-3,w[i])
        r=np.where(np.abs(r)<st.query(q)[0],r,np.where(r<0,-1,1)*st.query(q)[0])
        # the back of the hand: a seam between every two bones of it, from the cuff to the web, and one round the ball of the thumb
        body=(along<L*1.12); d=np.full(len(q),.05)
        for f in (2,3,4):
            a0=W+al*L*.10+ac*(((J[f,1]+J[f+1,1])/2-W)@ac)*.46; a1=(J[f,1]+J[f+1,1])/2+al*.014; t=norm(a1-a0); nn=norm(np.cross(t,b)); d=cut(d,(q-a0)@nn)
        web=(J[1,2]+J[2,1])/2+al*.004; a0=W+al*L*.12+ac*.0150; nn=norm(np.cross(norm(web-a0),b)); th=(q-a0)@nn*np.sign((J[1,2]-a0)@nn); back=smooth(.05,.35,dors)*smooth(L*1.06,L*.98,along); m1=body&(dors>0); d=cut(d,th); s2=np.where(m1&(w==0),d,s2); w=np.where(m1&(w<1),back,w)
        # the palm: one long plate with round corners
        kn=(J[3,1]+J[4,1])/2; mid=W+(kn-W)*.50; t=norm(kn-W); sd=norm(np.cross(t,b)); d=box((q-mid)@t,(q-mid-ac*-.004)@sd,L*.36,.0215,.016); m1=body&(dors<=0); s2=np.where(m1&(w==0),d,s2); w=np.where(m1&(w==0),smooth(-.15,-.45,dors),w)
        R_[near]=r; G_[near]=s2; S_[near]=w
    return R_,G_,S_
def dress(parts,mat,size,B,name):
    """masks (strands, height of the bundle, nearness of gold, how fibrous) and slopes of one skin; for the hands also how far the next joint is"""
    import bake,lic,time; from bake import Sheet,Face,TEX,norm01; t=time.time(); body=mat=='noah_skin_body'; g=B['g']
    if not body: paint(Face(parts),B,name)
    s=Sheet(parts,mat,size,['p','n','t','x','v','z','w3','p0','n0']); M_=len(s.i); print(name,'texels',M_,'%.0f%%'%(100*s.ok.mean()),flush=True)
    V=s.get('v'); w3=s.get('w3'); x=s.get('x'); hand=x[:,1]; arm=x[:,0]+hand; Ph=V*np.where(V[:,:1]<0,M,1.).astype(np.float32); H=np.zeros(M_,np.float32); f0,f1=H.copy(),H.copy(); shell=H.copy()
    dk=H.copy(); chest=H.copy()
    for k,v in enumerate('FBL'):
        w=w3[:,k]*w3[:,3]; a,b=pictone(v)
        for im,o in ((backs(v),H),(a,f0),(b,f1),(darks(v),dk)): o+=w*Views.read(im,v,Ph)[:,0].astype(np.float32)
        if v=='F': c=np.zeros(a.shape,np.float32); cv2.fillPoly(c,[np.array([spot(v,*q) for q in CALM[0][1]]).round().astype(np.int32)],1.); chest+=w*Views.read(cv2.GaussianBlur(c,(0,0),14),v,Ph)[:,0]; c=np.zeros(a.shape,np.float32); cv2.fillPoly(c,[np.array([spot(v,*q) for q in CALM[1][1]]).round().astype(np.int32)],1.); shell+=w*Views.read(cv2.GaussianBlur(c,(0,0),9),v,Ph)[:,0]
    H+=w3[:,4]*0+(1-w3[:,3])*w3[:,4]; q_=gate(V,hand).astype(np.float32); H=H*np.where(w3[:,3]>0,q_,1); f0*=q_; f1*=q_; dk*=q_; H+=ridges(V)*(w3[:,3]>0); print('   picture %.0f s'%(time.time()-t),flush=True)
    F_=s.get('z').astype(np.float64); vR,fR=B['V'].astype(float),B['FV'].astype(float); aR=B['arm']+B['hand']; side=lambda q,k:q[:,0]>0 if k==1 else q[:,0]<=0; out=np.zeros((3,M_),np.float32); layers=[(.00150,.050,18,51),(.00060,.020,14,58),(.0052,.110,14,65)]
    for k in range(3):
        m=((arm<.5) if k==0 else (arm>=.5)&side(V,k)) if body else ((V[:,1]>1.35) if k==0 else (V[:,1]<=1.35)&side(V,k)); sel=((aR<.8) if k==0 else (aR>.2)&side(vR,k)) if body else ((vR[:,1]>1.30)&(aR<.5) if k==0 else (aR>.4)&side(vR,k))
        if not m.any(): continue
        q=np.ascontiguousarray(V[m],np.float64); lo,hi=q.min(0)-.022,q.max(0)+.022; hh=.006 if body or k==0 else .004; sel&=((vR>lo-.02)&(vR<hi+.02)).all(1); G=lic.grid(vR[sel],fR[sel],hh,lo,hi)
        for r,(c,l,K_,sd) in enumerate(layers): out[r][m]=lic.lic(q,G,lo,1/hh,c,l,K_,sd)
    l0,l1,l2=[norm01(o,2.) for o in out]; del out; fc=headmask(V); thr=smooth(1.545,1.575,V[:,1])*smooth(1.665,1.64,V[:,1])*smooth(.030,.055,V[:,2])*np.exp(-(V[:,0]/.040)**4); ear=np.clip(1.8*np.exp(-((np.abs(V[:,0])-.080)/.020)**2-((V[:,1]-1.736)/.040)**2-((V[:,2]-.003)/.034)**2),0,1); sk_=.55*smooth(1.70,1.76,V[:,1]); fib=np.clip(1-.80*np.maximum.reduce([fc,thr,ear,sk_,np.clip(shell*1.1,0,1)*.85,np.clip(chest,0,1)*.55,np.clip(hand*1.2-.1,0,1)*.45]),0,1).astype(np.float32); print('   strands %.0f s'%(time.time()-t),flush=True)
    p=s.get('p'); gd=cKDTree(np.vstack(B['sc'])[:,:3]).query(p,distance_upper_bound=.022,workers=-1)[0]; near=np.where(np.isfinite(gd),np.exp(-(np.minimum(gd,.03)/.0050)**1.4),0).astype(np.float32); top=np.clip(1+H/.0165,0,1); tone=np.clip((.86+.14*top+.10*f1)*(1-dk),0,1); R_=np.clip(.5+((.50*(l0-.5)+.28*(l1-.5)+.22*(l2-.5))*1.5+.16*f0)*fib,0,1)
    im=np.zeros((size,size,3 if body else 4),np.uint8)      # the body's sheet without a fourth channel: half the memory
    for ch,o in ((2,R_),(1,tone),(0,near),(3,np.clip(fib,.01,1)))[:3 if body else 4]: im[:,:,ch]=np.clip(s.full(o.astype(np.float32))*255+.5,0,255)
    cv2.imwrite(f'{TEX}{name}_m.png',im); del im
    if not body:      # the joints of his hands
        h2=Sheet(parts,mat,1024,['p','n','x']); a=np.vstack([d['p'] for l in parts.values() for m,d in l if m=='noah_skin_head' and (d['x'][:,1]>.3).any()]); b=np.vstack([d['p'] for l in parts.values() for m,d in l if m=='noah_skin_body']); a=a[np.abs(a[:,0])>.25]; e=joints(h2.get('p'),norm(h2.get('n')),h2.get('x'),a[cKDTree(b).query(a)[0]<1e-6],B); im=np.zeros((1024,1024,3),np.uint8)
        for ch,o in ((2,e[0]/.008+.5),(1,e[1]/.008+.5),(0,e[2])): im[:,:,ch]=np.clip(h2.full(np.clip(o,0,1).astype(np.float32))*255+.5,0,255)
        cv2.imwrite(f'{TEX}{name}_l.png',im); del h2
    # the true lie of the carved skin, against the smooth one the game's net has: so a furrow is one clean valley, however the net runs under it
    n=norm(s.get('n')).astype(np.float32); T=s.get('t'); T=norm(T-n*(T*n).sum(1,keepdims=True)).astype(np.float32); Bb=np.cross(n,T).astype(np.float32); n0=norm(s.get('n0')).astype(np.float32); T0=norm(T-n0*(T*n0).sum(1,keepdims=True)).astype(np.float32); B0=np.cross(n0,T0).astype(np.float32); p_=s.a['p']; s.a['p']=s.a['p0']; gt,gb=s.across(cv2.GaussianBlur(s.full(H.astype(np.float32)),(0,0),1.0*size/2048),T0,B0); s.a['p']=p_
    nt=norm(n0-gt[:,None]*T0-gb[:,None]*B0); a=(smooth(.35,.9,w3[:,3])*np.clip(np.maximum(q_*4,smooth(1.762,1.775,V[:,1])),0,1))[:,None]; nt=norm(n*(1-a)+nt*a); up=np.maximum((nt*n).sum(1),.35); gx,gy=-(nt*T).sum(1)/up,-(nt*Bb).sum(1)/up; del nt,n0,T0,B0; Hs=(.00017*(l0-.5)*2+.00007*(l1-.5)*2+.00008*f0)*fib; gt,gb=s.across(s.full(Hs.astype(np.float32)),T,Bb); gt+=gx; gb+=gy; im=np.full((size,size,3),255,np.uint8); im[:,:,2]=s.full(np.clip(.5-gt/STEEP*.5,0,1)*255+.5,np.uint8); im[:,:,1]=s.full(np.clip(.5-gb/STEEP*.5,0,1)*255+.5,np.uint8); cv2.imwrite(f'{TEX}{name}_s_n.png',im); print('   done %.0f s, slope typical %.2f'%(time.time()-t,np.median(np.hypot(gt,gb))),flush=True)
def paint(s,B,name):
    """his face, drawn on through the old cameras: brows as one dark shape, lips hardly different, dark round the eyes. The paint is bake.paint, given his face where it used to be"""
    import bake; g=B['g']; o=s.a['p'].copy(); s.a['p']=g.old(o).astype(np.float32); C=dict(B); C['Y']=g.old(B['Y']); C['lids']=[(g.old(c),m) for c,m in B['lids']]; bake.paint(s,C,name); s.a['p']=o
