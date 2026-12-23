"""Which way the pearl runs: a smooth direction on every point of the skin, led by the muscles, and on the head by lines that rise from the nose bridge and sweep back."""
from make import *
GUIDE=[(T_,'F 16.2 149.8,F 9 153.8,F 1.2 154.8',13),(T_,'F 16.4 147.2,F 9 150.2,F 1.2 150.8',13),(T_,'F 16 144.8,F 9 146,F 1.2 146.6',13),(T_,'F 15.2 142.6,F 8.8 141.8,F 1.2 142.6',13),(T_,'F 13.8 141,F 8.2 138.8,F 2 139.4',11),
 (T_,'B 2 146,B 7 152,B 14 155.4',16),(T_,'B 2 138,B 7 146,B 14 151.4',16),(T_,'B 2 128,B 8 136.5,B 14.6 145',17),(T_,'B 2 119.5,B 7.5 128,B 13.4 138',17),(T_,'B 2 109.5,B 8 107,B 14 102',16),(T_,'B 2 105,B 7 102,B 12.6 98.6',14),
 (L_,'F 14.6 104,F 11.2 92,F 8.4 79,F 7.4 67',19),(L_,'F 16 97,F 14.4 84,F 12.2 71,F 11 63',19),(L_,'L 3.4 100,L 2.6 86,L 1.6 72',18)]      # where a muscle is broad its fibres fan out: these shape nothing, they only lead the pearl
def lead(S,F,N,A2,n=90):
    """smooth a field of directions without minding which way each one points, so it never kinks where two streams meet"""
    a=np.where(np.abs(N[:,:1])<.8,[[1.,0,0]],[[0,1.,0]]); e1=norm(np.cross(N,a)); e2=np.cross(N,e1)
    for _ in range(n): S=.3*S+.7*(A2@S)
    xx,yy,zz,xy,xz,yz=S.T; q=lambda u,v:u[:,0]*(xx*v[:,0]+xy*v[:,1]+xz*v[:,2])+u[:,1]*(xy*v[:,0]+yy*v[:,1]+yz*v[:,2])+u[:,2]*(xz*v[:,0]+yz*v[:,1]+zz*v[:,2]); t=.5*np.arctan2(2*q(e1,e2),q(e1,e1)-q(e2,e2)); D=e1*np.cos(t)[:,None]+e2*np.sin(t)[:,None]; s=np.sign((D*F).sum(1)); s[s==0]=1; D*=s[:,None]
    for _ in range(60): s=np.sign((D*(A2@D)).sum(1)); s[s==0]=1; D*=s[:,None]
    return D
def flow(B):
    R,N,Z,g,W=B['R'],B['N'],B['Z'],B['g'],B['W']; n=len(R); q2=B['q2']; T2=tris(q2); A2=B['A2']; Zm=Z*np.where(Z[:,:1]<0,M,1.); left=np.nonzero(Z[:,0]>-1e-4)[0]
    # to start with: along the bones (fingers, toes and limbs), then guided
    ax=np.array([g.R[i][:,1] for i in range(len(g.n))]); base=W@ax; 
    for i,nm in enumerate(g.n):
        if nm in('hips','spine1','spine2','spine3','chest'): base+=W[:,i:i+1]*(np.array([0,-1.,0])-ax[i])
        if nm.startswith(('clav','delt')): base+=W[:,i:i+1]*(np.array([.75 if nm.endswith('L') else -.75,-.45,0])-ax[i])
    F0=norm(base-N*(base*N).sum(1,keepdims=True)); num=np.zeros((n,3)); den=np.zeros(n); tr=cKDTree(Zm[left])
    # the dipole of the head: out of the nose bridge, over the skull and down the cheeks, into the nape and the slot
    src=np.array([0,1.757,.150]); y=R[:,1]; hd=smooth(1.655,1.697,y+.28*np.clip(R[:,2],-.05,.12)); Rm=R*np.where(R[:,:1]<0,M,1.)
    def pull(p,c,k): v=p-c; return v/np.maximum((v**2).sum(1,keepdims=True),1e-5)**(k/2)
    H=pull(R,src,2.6)*.02-pull(R,np.array([0,1.70,-.075]),2)*.010; sd=np.sign(R[:,:1]+1e-9)
    H=norm(H-N*(H*N).sum(1,keepdims=True))
    chin=np.exp(-(((Rm-np.array([0,1.655,.142]))/np.array([.022,.018,.02]))**2).sum(1)); v=np.stack([np.zeros(n),-np.ones(n),np.zeros(n)],1); H=norm(H*(1-chin[:,None])+v*chin[:,None])
    F=norm(F0*(1-hd[:,None])+H*hd[:,None])
    st=Strokes(Z,B['ZN'],B['arm'],B['leg'],B['ref']); lines_=[p for p in B['paths'] if len(p[1])>1]+[(r,)+st.path(r,t)+(w*1e-3,18.,'g') for r,t,w in GUIDE]
    for reg,c,cn,w,h,kd in lines_:
        dd,ii=tr.query(c); ii=left[ii]; P=R[ii]; t=np.gradient(P,axis=0); wt=max(w,.008)*1.15
        for s in (1,-1):
            Q_=P*[s,1,1]; tt=norm(t*[s,1,1]); trq=cKDTree(Q_); lo,hi=Q_.min(0)-wt*2.4,Q_.max(0)+wt*2.4; i=np.nonzero(((R>lo)&(R<hi)).all(1))[0]
            if not len(i): continue
            d,k=trq.query(R[i]); m=d<wt*2.4; i,d,k=i[m],d[m],k[m]; o=np.exp(-(d/wt)**2*1.6)*(.4+min(abs(h),7)/7)*np.clip((N[i]*N[cKDTree(R).query(Q_)[1]][k]).sum(1),0,1) if False else np.exp(-(d/wt)**2*1.6)*(.4+min(abs(h),18)/7); v=tt[k]; sg=np.sign((v*F[i]).sum(1)); sg[sg==0]=1; num[i]+=v*(sg*o)[:,None]; den[i]+=o
    hh=1-.75*hd; a=np.clip(den*1.4,0,1)*hh; F=norm(F*(1-a)[:,None]+num/np.maximum(den,1e-6)[:,None]*a[:,None]); F=norm(F-N*(F*N).sum(1,keepdims=True))
    x,y_,z=F.T; F2=F.copy()
    for _ in range(40): G=A2@F2; F2=norm(.45*F2+.55*G); F2=norm(F2-N*(F2*N).sum(1,keepdims=True))
    F=lead(np.stack([x*x,y_*y_,z*z,x*y_,x*z,y_*z],1)*(.35+np.clip(den,0,2))[:,None],F2,N,A2)
    bad=~np.isfinite(F).all(1)|(np.linalg.norm(F,axis=1)<.5); F[bad]=norm(np.cross(N[bad],[.3,.2,.9])); return one_way(B,F)
def one_way(B,F):
    """a strand has no front and no back, but the picture card wants one: each half of him is turned until neighbours agree, and the other half is its mirror. Keeps in B['turn'] how far it is to the few lines where the way still turns round"""
    from scipy.sparse.csgraph import minimum_spanning_tree,breadth_first_order,connected_components
    R,q=B['R'],B['q2']; n=len(R); E=np.vstack([q[:,[0,1]],q[:,[1,2]],q[:,[2,3]],q[:,[3,0]]]); E=np.unique(np.sort(E,1),axis=0); L=R[:,0]>-1e-5; e=E[L[E].all(1)]; w=1.0001-np.abs((F[e[:,0]]*F[e[:,1]]).sum(1)); T_=minimum_spanning_tree(sparse.csr_matrix((w,(e[:,0],e[:,1])),(n,n))); T_=T_+T_.T; k,l=connected_components(T_,directed=False); s=np.ones(n); cnt=np.bincount(l)
    for c in np.nonzero(cnt>1)[0]:
        o,p=breadth_first_order(T_,np.nonzero(l==c)[0][0],directed=False)
        for v in o[1:]: s[v]=s[p[v]]*(1 if F[v]@F[p[v]]>=0 else -1)
    F=F*s[:,None]; i=np.nonzero(L)[0]; r=np.nonzero(~L)[0]; F[r]=F[i[cKDTree(R[i]).query(R[r]*M)[1]]]*M; b=(F[E[:,0]]*F[E[:,1]]).sum(1)<0; B['turn']=cKDTree((R[E[b,0]]+R[E[b,1]])/2).query(R)[0] if b.any() else np.ones(n); print('the way turns round at',int(b.sum()),'edges'); return F
