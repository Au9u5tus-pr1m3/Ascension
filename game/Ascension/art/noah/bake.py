"""Textures: strands (fine, broad), their slope, shade, and the colour of the face. Works on covered texels only, so a 4096 sheet fits in 2 GB."""
from trim import *; import lic, mesh, time
from scipy import ndimage as ndi
TEX=os.environ.get('GAME',HERE+'/../..')+'/assets/textures/noah/'; os.makedirs(TEX,exist_ok=True)
def norm01(x,k=2.2): x=(x-x.mean())/(x.std()+1e-9); return np.clip(x/(2*k)+.5,0,1).astype(np.float32)
class Sheet:
    """one skin unrolled: for every covered texel its triangle and place in it"""
    def __init__(s,parts,mat,size):
        s.size=size; ds=[d for l in parts.values() for m,d in l if m==mat]; o=np.r_[0,np.cumsum([len(d['p']) for d in ds])]; s.f=np.vstack([d['f']+k for d,k in zip(ds,o)]).astype(np.int32); s.a={k:np.vstack([d[k] for d in ds]).astype(np.float32) for k in 'pntc'}; s.uv=np.vstack([d['uv'] for d in ds]); p=np.c_[s.uv*size,np.ones(len(s.uv))].astype(np.float32)
        z=np.zeros(size*size,np.float32); i=np.zeros(size*size,np.int32); b=np.zeros(size*size*2,np.float32); mesh._c.raster(size,size,len(s.f),np.ascontiguousarray(s.f),np.ascontiguousarray(p),0,0,z,i,b); del z; s.ok=(i>=0).reshape(size,size); s.i=i[i>=0]; s.b=b.reshape(-1,2)[i>=0]; del i,b
        s.pad=ndi.distance_transform_edt(~s.ok,return_distances=False,return_indices=True).astype(np.int16)
    def get(s,k): t=s.f[s.i]; a=s.a[k]; u,v=s.b[:,:1],s.b[:,1:]; return a[t[:,0]]*u+a[t[:,1]]*v+a[t[:,2]]*(1-u-v)
    def full(s,v,dtype=np.float32): o=np.zeros((s.size,s.size),dtype); o[s.ok]=v; return o[s.pad[0],s.pad[1]]
    def across(s,H,T,B):
        """slope of a height sheet along T and B (metres a metre), from each triangle's own unrolling"""
        P,U=s.a['p'][s.f].astype(np.float64),s.uv[s.f]*s.size; e1,e2=P[:,1]-P[:,0],P[:,2]-P[:,0]; d1,d2=U[:,1]-U[:,0],U[:,2]-U[:,0]; det=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1]; det=np.where(np.abs(det)<1e-9,1e-9,det)[:,None]; Pu=((e1*d2[:,1:2]-e2*d1[:,1:2])/det).astype(np.float32); Pv=((e2*d1[:,:1]-e1*d2[:,:1])/det).astype(np.float32)
        y,x=np.nonzero(s.ok); n=s.size-1; hu=(H[y,np.minimum(x+1,n)]-H[y,np.maximum(x-1,0)])*.5; hv=(H[np.minimum(y+1,n),x]-H[np.maximum(y-1,0),x])*.5; del y,x; pu,pv=Pu[s.i],Pv[s.i]; a,b=(pu*T).sum(1),(pu*B).sum(1); del pu; c,d=(pv*T).sum(1),(pv*B).sum(1); del pv; q=a*d-b*c; q=np.where(np.abs(q)<1e-14,1e-14,q); return (hu*d-hv*b)/q,(a*hv-c*hu)/q
def skin(parts,mat,size,B,name,tag=''):
    t=time.time(); s=Sheet(parts,mat,size); body=mat=='noah_skin_body'; R,Fl=B['R'],B['flow']; print(name,'texels',len(s.i),'%.0f%%'%(100*s.ok.mean()),flush=True); p=s.get('p').astype(np.float64); out=np.zeros((3,len(p)),np.float32)
    # hands sit far from the head on the same sheet: each gets its own lattice
    for g in ([np.ones(len(p),bool)] if body else [p[:,1]>1.45,(p[:,1]<=1.45)&(p[:,0]>0),(p[:,1]<=1.45)&(p[:,0]<=0)]):
        if not g.any(): continue
        q=p[g]; lo,hi=q.min(0)-.022,q.max(0)+.022; sel=((R>lo-.02)&(R<hi+.02)).all(1); h=.0065 if body else .0028; Gd=lic.grid(R[sel],Fl[sel],h,lo,hi)
        for k,(c,L,K) in enumerate(((.00095,.022,16),(.0030,.060,16),(.0100,.130,14)) if body else ((.00040,.0095,16),(.0013,.030,16),(.0055,.070,14))): out[k][g]=lic.lic(q,Gd,lo,1/h,c,L,K,11+k*7+(0 if body else 40))
        del Gd,q
    del p; f,m,b=[norm01(x) for x in out]; del out; print('   strands %.0f s'%(time.time()-t),flush=True)
    N=s.get('n'); N=norm(N).astype(np.float32); T=s.get('t'); T=norm(T-N*(T*N).sum(1,keepdims=True)).astype(np.float32); Bb=np.cross(N,T).astype(np.float32); del N; H=s.full(f*.42+m*.58); gt,gb=s.across(H,T,Bb); del H,T,Bb; amp=.00022 if body else .000085; edge=ndi.binary_erosion(s.ok,iterations=2)[s.ok]; gt=np.where(edge,gt*amp,0); gb=np.where(edge,gb*amp,0); print('   slope across, typical %.3f, along %.3f'%(gb.std(),gt.std())); k=.5/max(gb.std()*4.,1e-6); print('   stored times %.2f'%(k*2))
    im=np.full((size,size,3),255,np.uint8); im[:,:,2]=s.full(np.clip(.5-gt*k,0,1)*255+.5,np.uint8); im[:,:,1]=s.full(np.clip(.5-gb*k,0,1)*255+.5,np.uint8); cv2.imwrite(f'{TEX}{name}_s_n.png',im); del im,gt,gb
    c=s.get('c'); im=np.zeros((size,size,4),np.uint8)
    for ch,v in ((2,f*.4+m*.6),(1,b),(0,c[:,0]),(3,c[:,1])): im[:,:,ch]=s.full(np.clip(v,0,1)*255+.5,np.uint8)
    cv2.imwrite(f'{TEX}{name}_m.png',im); print('   done %.0f s'%(time.time()-t),flush=True); return s
