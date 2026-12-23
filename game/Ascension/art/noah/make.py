"""Builds him from the ground up and keeps every part of the result: high mesh, game mesh, texture places, weights, the way the pearl runs."""
from slot import *; import time
def hit(o,d,P,T_):
    """first triangle a ray meets"""
    a,b,c=P[T_[:,0]],P[T_[:,1]],P[T_[:,2]]; e1,e2=b-a,c-a; h=np.cross(d,e2); det=(e1*h).sum(1); ok=np.abs(det)>1e-14; f=np.where(ok,1/np.where(ok,det,1),0); s=o-a; u=f*(s*h).sum(1); q=np.cross(s,e1); v=f*(q@d); t=f*(e2*q).sum(1); m=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>.01); i=np.nonzero(m)[0]; return (o+d*t[i].min(),i[np.argmin(t[i])]) if len(i) else (None,-1)
def quad_uv_split(U):
    """(faces, 4, 2) corners through one subdivision, children in the order catmull makes them"""
    c=U.mean(1); out=[]
    for i in range(4): out.append(np.stack([U[:,i],(U[:,i]+U[:,(i+1)%4])/2,c,(U[:,i]+U[:,(i-1)%4])/2],1))
    return np.stack(out,1).reshape(-1,4,2)
def islands():
    n=len(UV); from scipy.sparse.csgraph import connected_components; r=np.repeat(QT[:,:1],3,1).ravel(); c=QT[:,1:].ravel(); k,l=connected_components(sparse.csr_matrix((np.ones(len(r)),(r,c)),(n,n)),directed=False); return l[QT[:,0]]
# where each piece goes: material (0 head and hands, 1 body and feet), turn, scale, place.   Pieces: body, head, hands, feet, mouth, eye sockets
def layout(U,isl):
    U=U.copy(); mat=np.ones(len(U),int)
    def put(ids,m,s,x,y):
        f=np.isin(isl,ids); u=U[f]; lo=u.reshape(-1,2).min(0); U[f]=(u-lo)*s+[x,y]; mat[f]=m; return (u.reshape(-1,2).max(0)-lo)*s
    put([2],1,1.165,.005,.008); put([5],1,.92,.78,.010); put([8],1,.92,.78,.17)      # body, feet
    put([0],0,1.19,.006,.196); put([4],0,1.93,.435,.62); put([7],0,1.93,.435,.24); put([1],0,.60,.86,.005); put([3],0,.9,.86,.10); put([6],0,.9,.93,.10); return U,mat
GAIN=1.35      # how high the muscles stand: 1 was the lean man
def build_all():
    t=time.time(); Y,Qn,cs,info,g=man(); Yl,_,_,_,gl=man(True); nq0=len(QO); isl=islands(); U0,mt0=layout(UV[QT],isl); U0=U0[Kf]; mt0=mt0[Kf]
    # texture places for the shells: a strip each, rim along the top
    def strip(nr,x,y,w,h,flip):
        u=[]
        for r in range(17):
            for i in range(24): a,b=i/24,(i+1)/24; c=[(a,r/20),(b,r/20),(b,(r+1)/20),(a,(r+1)/20)]; u.append(c[::-1] if flip else c)
        for r in range(6):
            for c_ in range(6): p=[(.86+c_*.022,.86+r*.022),(.86+(c_+1)*.022,.86+r*.022),(.86+(c_+1)*.022,.86+(r+1)*.022),(.86+c_*.022,.86+(r+1)*.022)]; u.append(p[::-1] if flip else p)
        return np.array(u)*[w,h]+[x,y]
    e1=np.array([(R1[0],R1[1])]); q1L=Qn[nq0:nq0+info['qL']]; q1R=Qn[nq0+info['qL']:]; fL=(q1L[0][0]!=R1[0]); fR=(q1R[0][0]!=mir[R1[0]])
    U0=np.vstack([U0,strip(17,.435,.010,.20,.20,fL),strip(17,.645,.010,.20,.20,fR)]); mt0=np.r_[mt0,np.zeros(len(Qn)-nq0,int)]; src=np.r_[Kf,np.full(len(Qn)-nq0,-1)]
    S1,q1=catmull(len(Y),Qn); P=S1@Y; Pl=S1@Yl; W=np.asarray(S1@g.W); U1=quad_uv_split(U0); m1=np.repeat(mt0,4); f0=np.repeat(np.arange(len(Qn)),4)
    bar=np.zeros(len(P),bool); bar[np.unique(q1[f0>=nq0])]=True; bar0=bar.copy(); bar[np.unique(q1[f0<nq0])]=False
    for side in (1,-1):
        P2,q2,keep,mat,loop,K=cut(P,q1,side,bar); add=len(P2)-len(P); Pl=np.vstack([Pl,P2[len(P):]]); W=np.vstack([W,W[np.r_[np.tile(loop,7)][:add]] if add==7*K else W[np.resize(loop,add)]]); nf=len(q2)-len(keep); u=[]; x0=.86 if side>0 else .93
        for i in range(nf):
            r,k=divmod(i,K); u.append([(x0+.06*((k+1)/K),.17+.012*r),(x0+.06*k/K,.17+.012*r),(x0+.06*k/K,.17+.012*(r+1)),(x0+.06*((k+1)/K),.17+.012*(r+1))] if r<8 else [(x0,.17)]*4)
        U1=np.vstack([U1[keep],np.array(u)]); m1=np.r_[m1[keep],np.where(mat==1,2,0)]; f0=np.r_[f0[keep],np.full(nf,-1)]; P,q1=P2,q2
    S2,q2=catmull(len(P),q1); R=S2@P; W2=np.asarray(S2@W); T2=tris(q2); q_=relaxed(g); Z=g.skin(R,*g.fk(q_),W=W2); lo=Z[:,1].min(); Z[:,1]-=lo; N=vnormals(Z,T2); arm,leg,hand=region(W2,g); Rl=S2@Pl; Zl=gl.skin(Rl,*gl.fk(relaxed(gl)),W=W2); Zl[:,1]-=Zl[:,1].min(); ref=(Zl,vnormals(Zl,T2)); st=Strokes(Z,N,arm,leg,ref); st.rest=R*np.where(R[:,:1]<0,M,1.); d,paths=field(st,MUS,gain=GAIN); A2=adjacency(len(Z),q2); sl=np.zeros(len(R)); sl[np.unique(q2[np.repeat(m1,4)==2])]=1
    for _ in range(5): d=.5*d+.5*(A2@d)
    NR=vnormals(R,T2); R=R+NR*(d*(1-smooth(0,.5,A2@(A2@sl))))[:,None]; R=sweep(R,W2,g,-lo); NR=vnormals(R,T2); print('high mesh',len(R),'verts',len(q2),'quads  %.0f s'%(time.time()-t))
    return dict(R=R,N=NR,q1=q1,q2=q2,W=W2,U1=U1,m1=m1,f0=f0,n1=len(P),g=g,cs=cs,info=info,Z=Z,ZN=N,paths=paths,arm=arm,leg=leg,hand=hand,A2=A2,Y=Y,Qn=Qn,lo=lo,ref=ref)
