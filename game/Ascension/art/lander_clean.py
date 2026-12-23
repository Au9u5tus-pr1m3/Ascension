"""
What he sees through the lander's window. The backs of the nose plates are not drawn, so from his seat only their thin edges were left, hanging before the glass like splinters.
They are taken out here (from outside they lie in the gaps between the plates), and the two steel rails that ended in the air are drawn on to the bar of the nose.
    python3 art/land_gear.py lander        then
    $BPY art/lander_clean.py assets/models/land/lander.glb assets/models/land/lander.glb
"""
import sys,json,struct,numpy as np
from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
F=1.15; EYE=np.array([0,F+1.27,-1.80]); f=sys.argv[1]; out=sys.argv[2]
b=bytearray(open(f,'rb').read()); n=struct.unpack('<I',b[12:16])[0]; g=json.loads(bytes(b[20:20+n])); o0=20+n+8
CT={5126:np.float32,5125:np.uint32,5123:np.uint16}; CN={'VEC3':3,'SCALAR':1,'VEC2':2,'VEC4':4}
def view(k):
    a=g['accessors'][k]; v=g['bufferViews'][a['bufferView']]; o=o0+v.get('byteOffset',0)+a.get('byteOffset',0); c=CN[a['type']]; assert not v.get('byteStride') or v['byteStride']==c*np.dtype(CT[a['componentType']]).itemsize; return np.frombuffer(b,CT[a['componentType']],a['count']*c,o).reshape(-1,c) if c>1 else np.frombuffer(b,CT[a['componentType']],a['count'],o)
nodes={x['name']:x for x in g['nodes'] if 'mesh' in x}
def tris(name):
    nd=nodes[name]; t=np.array(nd.get('translation',[0,0,0]),float); r=[]
    for p in g['meshes'][nd['mesh']]['primitives']: V=view(p['attributes']['POSITION'])+t; I=view(p['indices']).astype(np.int64).reshape(-1,3); r.append((p,g['materials'][p['material']]['name'],V,I))
    return r
gl=np.concatenate([V[I] for _,_,V,I in tris('glass_canopy')]).astype(np.float32); s=rs.EmbreeScene(); TriangleMesh(s,gl)
def comps(V,I):
    _,w=np.unique(np.round(V,4),axis=0,return_inverse=True); w=w.reshape(-1); par=np.arange(w.max()+1)
    def find(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    J=w[I]
    for a,b_,c in J:
        ra,rb,rc=find(a),find(b_),find(c); m=min(ra,rb,rc); par[ra]=par[rb]=par[rc]=m
    root=np.array([find(a) for a in range(len(par))]); return root[J[:,0]]
W=lambda z:float(np.interp(z,[-4.35,-3.6,-2.5],[.72,1.22,1.62])); cut=0
for p,mt,V,I in tris('body'):
    T=V[I]; c=T.mean(1); nn=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); front=((EYE-T[:,0])*nn).sum(1)>0; near=c[:,2]<-2.45
    if mt=='steel' and '-n' not in sys.argv:
        P=view(p['attributes']['POSITION']); q=(P[:,2]<-4.15)&(np.abs(P[:,0])>.62)&(np.abs(P[:,0])<.86)&(P[:,1]<1.16); print('rail ends moved',q.sum()); P[q]=P[q]+np.where(P[q][:,:1]>0,1,-1)*np.array([[-.057,0,0]],np.float32)+np.array([[0,.014,-.095]],np.float32); V=P.astype(float).copy()
    if not near.any(): continue
    K=comps(V,I); D=(c-EYE); d=np.linalg.norm(D,axis=1); h=s.run(np.repeat(EYE[None].astype(np.float32),len(c),0),(D/d[:,None]).astype(np.float32),output=1); beyond=(h['primID']>=0)&(h['tfar']<d-.02)
    kill=np.zeros(len(I),bool)
    for k in np.unique(K[near&front&beyond]):
        q=K==k; lo,hi=V[I[q]].reshape(-1,3).min(0),V[I[q]].reshape(-1,3).max(0); sz=hi-lo
        slab=q.sum()<=24 and hi[2]<-2.2
        if '-v' in sys.argv and (q&near&front&beyond).sum()>2: print(mt,'n',q.sum(),'lo',lo.round(2),'hi',hi.round(2),'seen',(q&near&front&beyond).sum(),'slab',slab)
        if slab: kill|=q&front&near
    cut+=kill.sum()
    if '-n' not in sys.argv and kill.any():
        a=g['accessors'][p['indices']]; J=view(p['indices']); keep=I[~kill].reshape(-1); o=o0+g['bufferViews'][a['bufferView']].get('byteOffset',0)+a.get('byteOffset',0); raw=keep.astype(CT[a['componentType']]).tobytes(); del J; b[o:o+len(raw)]=raw; a['count']=len(keep); a.pop('min',None); a.pop('max',None)
print('faces taken out',cut)
if '-n' not in sys.argv:
    js=json.dumps(g,separators=(',',':')).encode(); js+=b' '*((4-len(js)%4)%4); body=bytes(b[20+n:]); r=b'glTF'+struct.pack('<II',2,12+8+len(js)+len(body))+struct.pack('<I',len(js))+b'JSON'+js+body; open(out,'wb').write(r); print(out,len(r))
