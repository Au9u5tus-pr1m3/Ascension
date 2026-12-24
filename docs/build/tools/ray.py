"""ray.py model.glb x,y,z dx,dy,dz [more pairs]: where a ray meets a model, in the model's own space."""
import sys,json,struct,numpy as np
def load(f):
    d=open(f,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; j=json.loads(d[20:20+n]); b=d[28+n:]
    def acc(i):
        a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; t={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}[a['componentType']]; c={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride',0); sz=np.dtype(t).itemsize*c
        if st and st!=sz: return np.stack([np.frombuffer(b,t,c,o+k*st) for k in range(a['count'])])
        return np.frombuffer(b,t,a['count']*c,o).reshape(-1,c)
    W={}
    def walk(i,m):
        nd=j['nodes'][i]; l=np.eye(4)
        if 'matrix' in nd: l=np.array(nd['matrix']).reshape(4,4).T
        else:
            x,y,z,w=nd.get('rotation',[0,0,0,1]); R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]); l[:3,:3]=R*np.array(nd.get('scale',[1,1,1])); l[:3,3]=nd.get('translation',[0,0,0])
        W[i]=m@l
        for c in nd.get('children',[]): walk(c,W[i])
    for r in j['scenes'][0]['nodes']: walk(r,np.eye(4))
    T=[];N=[]
    for i,m in W.items():
        nd=j['nodes'][i]
        if 'mesh' not in nd: continue
        for p in j['meshes'][nd['mesh']]['primitives']:
            v=acc(p['attributes']['POSITION'])@m[:3,:3].T+m[:3,3]; ix=acc(p['indices']).ravel() if 'indices' in p else np.arange(len(v)); T.append(v[ix].reshape(-1,3,3)); N+= [nd.get('name','')]*(len(ix)//3)
    return np.concatenate(T),np.array(N)
def ray(T,o,d):
    d=d/np.linalg.norm(d); a,b,c=T[:,0],T[:,1],T[:,2]; e1=b-a; e2=c-a; h=np.cross(d,e2); det=(e1*h).sum(1); ok=abs(det)>1e-12; f=np.where(ok,1/np.where(ok,det,1),0); s=o-a; u=f*(s*h).sum(1); q=np.cross(s,e1); v=f*(q@d); t=f*(e2*q).sum(1); hit=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-4); 
    if not hit.any(): return None,None
    k=np.where(hit,t,1e18).argmin(); return t[k],k
if __name__=='__main__':
    T,N=load(sys.argv[1]); a=sys.argv[2:]
    for i in range(0,len(a),2):
        o=np.array([float(x) for x in a[i].split(',')]); d=np.array([float(x) for x in a[i+1].split(',')]); t,k=ray(T,o,d); print(a[i],a[i+1],'miss' if t is None else (np.round(o+d/np.linalg.norm(d)*t,2).tolist(),round(float(t),2),N[k]))
