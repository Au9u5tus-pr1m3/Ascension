"""peek.py OUT.jpg "x,y,z tx,ty,tz fov" ["..." ...] -- model.glb [model2.glb ...]  [--hide part,part] [--move part:dx,dy,dz]   a model may be placed: file.glb@x,y,z[,yaw][,m] (m: mirrored in x)
A quick look at a model without the game: one lamp by the eye, one from above, soft shade. Faces seen from behind are painted red."""
import sys,json,struct,numpy as np,time
from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
from PIL import Image
COL=dict(pale=(.62,.58,.52),graphite=(.20,.20,.21),steel=(.52,.52,.52),dark=(.07,.07,.08),brass=(.55,.40,.18),copper=(.5,.28,.16),amber=(1,.45,.05),rubber=(.05,.05,.05),gun=(.30,.30,.32),hull=(.42,.36,.30),hull_pale=(.62,.55,.46),black=(.01,.01,.01),chrome_in=(.7,.7,.7),deck=(.25,.24,.23),deck_rib=(.3,.29,.28))
ORDER=['pale','graphite','steel','dark','brass','copper','amber','rubber','foil','fibre','ceramic','gun','hull','hull_pale','winding','deck']
def load(f,hide=(),move={}):
    d=open(f,'rb').read(); n=struct.unpack('<I',d[12:16])[0]; j=json.loads(d[20:20+n]); b=d[28+n:]
    def acc(i):
        a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; t={5126:'<f4',5123:'<u2',5125:'<u4',5121:'u1'}[a['componentType']]; c={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride'); sz=np.dtype(t).itemsize*c
        if st and st!=sz: return np.stack([np.frombuffer(b,t,c,o+k*st) for k in range(a['count'])])
        return np.frombuffer(b,t,a['count']*c,o).reshape(-1,c)
    T,C=[],[]
    def walk(i,m):
        nd=j['nodes'][i]; l=np.eye(4); nm=nd.get('name','')
        if nm.endswith('-colonly') or any(nm.startswith(h) for h in hide): return
        if 'matrix' in nd: l=np.array(nd['matrix']).reshape(4,4).T
        else:
            x,y,z,w=nd.get('rotation',[0,0,0,1]); R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]]); l[:3,:3]=R*np.array(nd.get('scale',[1,1,1])); l[:3,3]=np.array(nd.get('translation',[0,0,0]))+np.array(move.get(nm,(0,0,0)))
        m=m@l
        if 'mesh' in nd:
            for p in j['meshes'][nd['mesh']]['primitives']:
                if NOMAT and 'material' in p and j['materials'][p['material']].get('name','').startswith(NOMAT): continue
                v=acc(p['attributes']['POSITION'])@m[:3,:3].T+m[:3,3]; ix=acc(p['indices']).ravel() if 'indices' in p else np.arange(len(v)); T.append(v[ix].reshape(-1,3,3)); mt=j['materials'][p['material']].get('name','') if 'material' in p else ''
                if mt=='multi':
                    c=acc(p['attributes']['COLOR_0']); a=c[:,3]/(255. if c.dtype==np.uint8 else 65535. if c.dtype==np.uint16 else 1.); k=np.clip(np.round(a[ix[::3]]*255).astype(int),0,len(ORDER)-1); L=np.array([COL.get(o,(.4,.4,.4)) for o in ORDER]); C.append(L[k])
                else: C.append(np.repeat([(3,1.8,.7) if mt.startswith('glow') else (.2,.3,.35) if mt.startswith('glass') else COL.get(mt.split('.')[0],(.4,.4,.4))],len(ix)//3,0))
        for c in nd.get('children',[]): walk(c,m)
    for r in j['scenes'][0]['nodes']: walk(r,np.eye(4))
    return np.concatenate(T),np.concatenate(C)
a=sys.argv[1:]; hide=(); move={}; NOMAT=(); CULL='--cull' in a; a=[x for x in a if x!='--cull']
while '--nomat' in a: i=a.index('--nomat'); NOMAT+=tuple(a[i+1].split(',')); del a[i:i+2]
while '--hide' in a: i=a.index('--hide'); hide+=tuple(a[i+1].split(',')); del a[i:i+2]
while '--move' in a: i=a.index('--move'); k,v=a[i+1].split(':'); move[k]=[float(x) for x in v.split(',')]; del a[i:i+2]
out=a[0]; cut=a.index('--'); cams=a[1:cut]; files=a[cut+1:]; 
def placed(f):
    f,_,w=f.partition('@'); T,C=load(f,hide,move)
    if w:
        q=w.split(','); mir='m' in q; q=[float(x) for x in q if x!='m']; at=np.array(q[:3]+[0]*(3-len(q[:3]))); yw=np.radians(q[3]) if len(q)>3 else 0
        if mir: T=T*np.array([-1,1,1]); T=T[:,::-1]
        R=np.array([[np.cos(yw),0,np.sin(yw)],[0,1,0],[-np.sin(yw),0,np.cos(yw)]]); T=T@R.T+at
    return T,C
TT,CC=zip(*[placed(f) for f in files]); T=np.concatenate(TT); C=np.concatenate(CC); t0=time.time(); sc=rs.EmbreeScene(); V=T.reshape(-1,3).astype(np.float32).copy(); TriangleMesh(sc,V,np.arange(len(V),dtype=np.int32).reshape(-1,3)); N=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); N=N/(np.linalg.norm(N,axis=1,keepdims=True)+1e-12)
W,H=1280,720; g=np.random.default_rng(1); ims=[]
def hit(o,d,far=1e9): r=sc.run(o.astype(np.float32),d.astype(np.float32),output=1,dists=np.full(len(o),far,np.float32)) if far<1e9 else sc.run(o.astype(np.float32),d.astype(np.float32),output=1); return r['primID'],r['tfar']
for c in cams:
    p,q,f=c.split(); p=np.array([float(x) for x in p.split(',')]); q=np.array([float(x) for x in q.split(',')]); z=q-p; z/=np.linalg.norm(z); x=np.cross(z,(0,1,0)); x/=np.linalg.norm(x); y=np.cross(x,z); s=np.tan(np.radians(float(f))/2); u,v=np.meshgrid((np.arange(W)+.5)/W*2-1,1-(np.arange(H)+.5)/H*2); d=z+x*(u*s*W/H)[...,None]+y*(v*s)[...,None]; d=(d/np.linalg.norm(d,axis=2,keepdims=True)).reshape(-1,3); o=np.repeat(p[None],len(d),0)
    k,t=hit(o,d)
    if CULL:
        for _ in range(12):
            b=(k>=0)&((N[k]*d).sum(1)>0)
            if not b.any(): break
            i=np.where(b)[0]; adv=t[i]+.002; k2,t2=hit(o[i]+d[i]*adv[:,None],d[i]); k[i]=k2; t[i]=np.where(k2>=0,adv+t2,t2)
    ok=k>=0; im=np.zeros((len(d),3)); P=o+d*t[:,None]; n=N[k]; back=(n*d).sum(1)>0; nn=np.where(back[:,None],-n,n); col=C[k]
    L1=np.clip(-(nn*d).sum(1),0,1); L2=np.clip(nn@(np.array([.3,.85,.35])/np.linalg.norm([.3,.85,.35])),0,1); ao=np.zeros(len(d)); K=6
    for _ in range(K): r=g.normal(size=d.shape); r/=np.linalg.norm(r,axis=1,keepdims=True); r=nn+r*.98; r/=np.linalg.norm(r,axis=1,keepdims=True); kk,tt=hit(P+nn*.004,r); ao+=np.where((kk>=0)&(tt<4),np.clip(tt/4,0,1),1)
    ao/=K; sh=col*(.25*ao+.55*L1*ao+.45*L2*ao)[:,None]; sh=np.where((col.max(1)>1.5)[:,None],col,sh); sh=np.where(back[:,None],np.array([.8,.05,.05])*(.3+.7*L1)[:,None],sh); im=np.where(ok[:,None],sh,(.02,.03,.05)); im=np.clip(im,0,1)**(1/2.2); ims.append(Image.fromarray((im.reshape(H,W,3)*255).astype(np.uint8)))
c=1 if len(ims)==1 else 2; r=(len(ims)+c-1)//c; S=Image.new('RGB',(W*c,H*r)); [S.paste(i,(k%c*W,k//c*H)) for k,i in enumerate(ims)]; S.save(out,quality=88); print(out,S.size,f'{len(T):,} triangles, {time.time()-t0:.1f}s')
