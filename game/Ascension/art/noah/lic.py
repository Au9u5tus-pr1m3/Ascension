"""Strands of pearl: noise in space, smeared along the way the pearl runs. Done in three dimensions, so nothing breaks at the edges of the texture."""
from mesh import _c; import numpy as np, ctypes
A=lambda t:np.ctypeslib.ndpointer(t,flags='C'); i_,d_=ctypes.c_int,ctypes.c_double; _c.lic.argtypes=[i_,A(np.float64),A(np.float32),i_,i_,i_,A(np.float64),d_,d_,d_,i_,i_,A(np.float32)]
def lic(P,G,lo,ih,cell,length,K,seed): o=np.zeros(len(P),np.float32); _c.lic(len(P),np.ascontiguousarray(P,np.float64),np.ascontiguousarray(G,np.float32),*G.shape[:3],np.ascontiguousarray(lo,np.float64),ih,cell,length,K,seed,o); return o
def grid(R,F,h,lo,hi):
    """the direction field on a lattice, a finger's width around the skin"""
    from scipy.spatial import cKDTree
    n=np.ceil((hi-lo)/h).astype(int)+1; G=np.zeros((*n,3),np.float32); tr=cKDTree(R); ax=[np.arange(k)*h for k in n]; c=np.stack(np.meshgrid(*ax,indexing='ij'),-1).reshape(-1,3)+lo; d,i=tr.query(c,k=1,distance_upper_bound=.013,workers=-1); m=np.isfinite(d); d,i=tr.query(c[m],k=5,workers=-1); w=1/(d+h*.3)**2; f=F[i]; f=f*np.where((f*f[:,:1]).sum(2,keepdims=True)<0,-1,1); v=(f*w[...,None]).sum(1); v/=np.maximum(np.linalg.norm(v,axis=1,keepdims=True),1e-9); G.reshape(-1,3)[np.nonzero(m)[0]]=v; return G
