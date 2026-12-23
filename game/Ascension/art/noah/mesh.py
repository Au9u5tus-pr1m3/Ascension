"""Tools for building Noah: the MakeHuman base mesh (CC0), its shape targets, subdivision, strokes, and a quick renderer to judge him by."""
import numpy as np, os, ctypes, pickle
try: import cv2
except ImportError: cv2=None
from scipy import sparse
import subprocess,tempfile,hashlib
HERE=os.path.dirname(os.path.abspath(__file__)); _src=open(HERE+'/raster.c','rb').read(); _so=os.path.join(tempfile.gettempdir(),'noah_raster_'+hashlib.md5(_src).hexdigest()[:10]+'.so')
if not os.path.exists(_so): subprocess.run(['gcc','-O3','-march=native','-ffast-math','-fopenmp','-fPIC','-shared',HERE+'/raster.c','-o',_so+'.t','-lm'],check=True); os.replace(_so+'.t',_so)
_c=ctypes.CDLL(_so); F=np.ctypeslib.ndpointer(np.float32,flags='C'); I=np.ctypeslib.ndpointer(np.int32,flags='C')
_c.raster.argtypes=[ctypes.c_int]*3+[I,F,ctypes.c_int,ctypes.c_int,F,I,F]; _c.ao.argtypes=[ctypes.c_int,F,F,ctypes.c_int,I,ctypes.c_int,F,ctypes.c_int,ctypes.c_float,F,F]
def norm(v,ax=-1): return v/np.maximum(np.linalg.norm(v,axis=ax,keepdims=True),1e-12)
def smooth(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)

def tris(Q): Q=np.asarray(Q); return np.vstack([Q[:,[0,1,2]],Q[:,[0,2,3]]]) if Q.shape[1]==4 else Q
def vnormals(V,T):
    n=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); o=np.zeros_like(V)
    for k in range(3): np.add.at(o,T[:,k],n)
    return norm(o)
def edges(Q):
    e=np.vstack([Q[:,[i,(i+1)%Q.shape[1]]] for i in range(Q.shape[1])]); s=np.sort(e,1); u,inv,cnt=np.unique(s,axis=0,return_inverse=True,return_counts=True); return u,inv.reshape(Q.shape[1],-1).T,cnt
def catmull(nv,Q):
    """One Catmull-Clark step. Returns the sparse matrix (new verts from old) and the new quads. Boundary edges stay crisp curves."""
    E,fe,cnt=edges(Q); nf,ne=len(Q),len(E); k=Q.shape[1]
    Fm=sparse.csr_matrix((np.full(nf*k,1/k),(np.repeat(np.arange(nf),k),Q.ravel())),(nf,nv))
    ef=sparse.csr_matrix((np.ones(nf*k),(fe.ravel(),np.repeat(np.arange(nf),k))),(ne,nf)); inner=(cnt==2)
    mid=sparse.csr_matrix((np.full(ne*2,.5),(np.repeat(np.arange(ne),2),E.ravel())),(ne,nv))
    Em=sparse.diags(np.where(inner,.5,1.))@mid+sparse.diags(np.where(inner,.25,0.))@(ef@Fm)
    vf=sparse.csr_matrix((np.ones(nf*k),(Q.ravel(),np.repeat(np.arange(nf),k))),(nv,nf)); ve=sparse.csr_matrix((np.ones(ne*2),(E.ravel(),np.repeat(np.arange(ne),2))),(nv,ne)); n=np.asarray(ve.sum(1)).ravel(); nfv=np.maximum(np.asarray(vf.sum(1)).ravel(),1)
    bd=np.zeros(nv,bool); bd[E[~inner].ravel()]=True; used=n>0; nn=np.maximum(n,1)
    I_=sparse.identity(nv,format='csr'); Vin=sparse.diags(1/(nfv*nn))@(vf@Fm)+sparse.diags(2/(nn*nn))@(ve@mid)+sparse.diags((nn-3)/nn)@I_
    be=sparse.csr_matrix((np.ones((~inner).sum()*2),(E[~inner].ravel(),np.repeat(np.nonzero(~inner)[0],2))),(nv,ne))
    Vb=.5*I_+.25*(be@mid)   # 1/8, 3/4, 1/8 along the border
    Vm=sparse.diags(np.where(bd|~used,0.,1.))@Vin+sparse.diags(np.where(bd,1.,0.))@Vb+sparse.diags(np.where(used,0.,1.))@I_
    S=sparse.vstack([Vm,Em,Fm]).tocsr(); f=np.arange(nf); q=[]
    for i in range(k): q.append(np.stack([Q[:,i],nv+fe[:,i],nv+ne+f,nv+fe[:,(i-1)%k]],1))
    return S,np.stack(q,1).reshape(-1,4)
def linear_sub(nt,Q):
    """The same split with straight lines: for uv maps and masks."""
    E,fe,cnt=edges(Q); nf,ne=len(Q),len(E); k=Q.shape[1]
    Fm=sparse.csr_matrix((np.full(nf*k,1/k),(np.repeat(np.arange(nf),k),Q.ravel())),(nf,nt)); mid=sparse.csr_matrix((np.full(ne*2,.5),(np.repeat(np.arange(ne),2),E.ravel())),(ne,nt)); f=np.arange(nf)
    q=[np.stack([Q[:,i],nt+fe[:,i],nt+ne+f,nt+fe[:,(i-1)%k]],1) for i in range(k)]; return sparse.vstack([sparse.identity(nt),mid,Fm]).tocsr(),np.stack(q,1).reshape(-1,4)
def adjacency(nv,Q):
    E,_,_=edges(Q); a=sparse.csr_matrix((np.ones(len(E)*2),(np.r_[E[:,0],E[:,1]],np.r_[E[:,1],E[:,0]])),(nv,nv)); d=np.maximum(np.asarray(a.sum(1)).ravel(),1); return sparse.diags(1/d)@a

# ------------------------------------------------------------------ looking
class Cam:
    """Looks from eye to at. fov is vertical, degrees. ortho: height in metres instead."""
    def __init__(s,eye,at,fov=30,wh=(600,800),ortho=None,roll=0,up=(0,1,0)):
        s.eye=np.array(eye,float); s.wh=wh; s.fov=fov; s.ortho=ortho; f=norm(np.array(at,float)-s.eye); r=norm(np.cross(f,np.array(up,float))); u=np.cross(r,f); c,q=np.cos(roll),np.sin(roll); s.R=np.stack([r*c+u*q,-r*q+u*c,f])
    def __call__(s,V):
        q=(V-s.eye)@s.R.T; w,h=s.wh; k=h/2/np.tan(np.radians(s.fov)/2) if s.ortho is None else h/s.ortho; d=q[:,2:3] if s.ortho is None else np.ones((len(q),1)); return np.concatenate([w/2+q[:,:1]/d*k,h/2-q[:,1:2]/d*k,q[:,2:3]],1)
def view(name,c,size,wh=(600,800)):
    """Straight views: front, back, left (his left), right, top. c: centre, size: height shown in metres."""
    d={'front':(0,0,1),'back':(0,0,-1),'left':(1,0,0),'right':(-1,0,0),'top':(0,1,0.001),'under':(0,-1,0.001),'fl':(.7,0.1,.7),'fr':(-.7,.1,.7),'bl':(.7,.1,-.7),'br':(-.7,.1,-.7)}[name]; c=np.array(c,float); return Cam(c+norm(np.array(d,float))*10,c,wh=wh,ortho=size)
def fib(n): i=np.arange(n)+.5; ph=np.arccos(1-2*i/n); th=np.pi*(1+5**.5)*i; return np.stack([np.cos(th)*np.sin(ph),np.cos(ph),np.sin(th)*np.sin(ph)],1)
def ao(V,T,N,nd=160,res=420,bias=.004):
    o=np.zeros(len(V),np.float32); b=np.zeros((len(V),3),np.float32); _c.ao(len(V),V.astype(np.float32).copy(),N.astype(np.float32).copy(),len(T),T.astype(np.int32).copy(),nd,fib(nd).astype(np.float32).copy(),res,bias,o,b); return o,norm(b)
def raster(cam,V,T,ss=1,cull=0):
    w,h=cam.wh; p=cam(V)*[ss,ss,1]; w*=ss; h*=ss; z=np.zeros(w*h,np.float32); i=np.zeros(w*h,np.int32); b=np.zeros(w*h*2,np.float32); _c.raster(w,h,len(T),T.astype(np.int32).copy(),p.astype(np.float32).copy(),0 if cam.ortho else 1,cull,z,i,b); return z.reshape(h,w),i.reshape(h,w),b.reshape(h,w,2)
def interp(A,T,i,b):
    m=i>=0; t=T[i[m]]; u,v=b[m][:,:1],b[m][:,1:]; o=np.zeros(i.shape+(A.shape[1],),np.float32); o[m]=A[t[:,0]]*u+A[t[:,1]]*v+A[t[:,2]]*(1-u-v); return o
def shade(cam,V,T,N=None,col=None,occ=None,ss=2,lights=None,bg=(.03,.03,.035),gloss=42,spec=.55):
    """A clay-to-pearl look: warm key from one side, cool fill, rim, soft occlusion."""
    N=vnormals(V,T) if N is None else N; z,i,b=raster(cam,V,T,ss); m=i>=0; n=norm(interp(N,T,i,b)[m]); P=interp(V,T,i,b)[m]; vd=norm(cam.eye-P) if cam.ortho is None else np.broadcast_to(-cam.R[2],P.shape); fl=(n*vd).sum(1,keepdims=True)<0; n=np.where(fl,-n,n)
    c=interp(col,T,i,b)[m] if col is not None else np.array([[.60,.55,.51]]); o=interp(occ[:,None],T,i,b)[m] if occ is not None else 1.
    L=lights or [((.55,.75,.9),(1.0,.93,.86),.95),((-.9,.25,.5),(.62,.72,.95),.35),((-.6,.5,-.9),(1,.86,.7),.8),((.9,.2,-.6),(1,.8,.6),.35)]; r=c*np.array([.16,.155,.16])*o; R=cam.R
    for d,k,e in L:
        l=norm(np.array(d)); l=l[0]*R[0]+l[1]*R[1]-l[2]*R[2]; nl=(n@l)[:,None]; r=r+c*np.array(k)*e*np.clip((nl+.18)/1.18,0,1)*o; hv=norm(l+vd); r=r+np.array(k)*e*spec*np.clip((n*hv).sum(1,keepdims=True),0,1)**gloss*(nl>0)*o
    im=np.ones(i.shape+(3,),np.float32)*np.array(bg,np.float32); im[m]=r; im=im/(1+im*.35); im=np.clip(im,0,1)**(1/2.2); w,h=cam.wh; im=cv2.resize(im,(w,h),interpolation=cv2.INTER_AREA) if ss>1 else im; return (im[:,:,::-1]*255).astype(np.uint8)
def sheet(ims,cols,path,q=92):
    h=max(a.shape[0] for a in ims); ims=[cv2.copyMakeBorder(a,0,h-a.shape[0],0,0,cv2.BORDER_CONSTANT) for a in ims]
    while len(ims)%cols: ims.append(np.zeros_like(ims[0]))
    cv2.imwrite(path,cv2.vconcat([cv2.hconcat(ims[i:i+cols]) for i in range(0,len(ims),cols)]),[1,q])
