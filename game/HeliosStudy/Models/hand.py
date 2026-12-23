"""Extract the articulated right hand for the first-person camera.
Run python Models/hand.py after building Models/Aster.glb. Requires NumPy.
Distances during fitting are millimetres in wrist space. -Z points to the
fingers, +Y is the back of the hand, +X is toward the little finger.
"""
from pathlib import Path
import json, struct
import numpy as np

src=Path(__file__).with_name("Aster.glb")
out=src.with_name("NoahHand.glb")
raw=src.read_bytes()
n=struct.unpack_from('<I',raw,12)[0]
g=json.loads(raw[20:20+n])
data=bytearray(raw[28+n:])

def view(i):
    a=g['accessors'][i]
    b=g['bufferViews'][a['bufferView']]
    typ={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
    return np.frombuffer(data,typ,offset=b.get('byteOffset',0)+a.get('byteOffset',0),count=a['count']*{'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]).reshape(a['count'],-1)

a=g['accessors'][68];b=g['bufferViews'][a['bufferView']]
ibm=np.frombuffer(data,'<f4',offset=b.get('byteOffset',0)+a.get('byteOffset',0),count=61*16).reshape(-1,4,4).transpose(0,2,1).astype(float)
bind=np.linalg.inv(ibm)
def toPalm(q):return (q@ibm[37,:3,:3].T+ibm[37,:3,3])*1000

skin=g['skins'][0]['joints']
names=[g['nodes'][n]['name'] for n in skin]
assert names[36:38]==['Forearm.R','Hand.R'] and names[52]=='Thumb3.R'
# Use the source pivots in a common coordinate system. The fixed forearm
# and the hand pivot share the origin so the camera can steer the wrist.
axes=np.array([[0,0,1],[-1,0,0],[0,-1,0.]])
pivots=toPalm(bind[36:53,:3,3])@axes.T
pivots[:2]=0
bones=[]
for i,p in enumerate(pivots):
    parent=0 if i<=1 else 1 if (i-2)%3==0 else i-1
    bones.append(dict(name=names[i+36],translation=((p-pivots[parent])*.001).tolist()))
    if i: bones[parent].setdefault("children",[]).append(i)
inverse=np.tile(np.eye(4),(len(bones),1,1))
inverse[:,:3,3]=-pivots*.001

def extract(mesh,part):
    prim=g['meshes'][mesh]['primitives'][part]
    attr=prim['attributes']
    p=toPalm(view(attr['POSITION']))@axes.T
    n=view(attr['NORMAL'])@bind[37,:3,:3]@axes.T
    n/=np.linalg.norm(n,axis=1,keepdims=True)
    j=view(attr['JOINTS_0']).astype(int)
    w=view(attr['WEIGHTS_0']).astype(float)
    f=view(prim['indices']).reshape(-1,3)
    keep=(abs(p[:,0])<100)&(abs(p[:,1])<118)&(p[:,2]<282)&(p[:,2]>-231)
    ids,idx=np.unique(f[keep[f].all(1)],return_inverse=True)
    f=idx.reshape(-1,3)
    p,n,j,w=p[ids],n[ids],j[ids],w[ids]
    assert len(f)>0 and (j[w>.001]>=35).all() and (j[w>.001]<=52).all()
    # The shell and the hand overlap at the wrist. Give the seam, the gold
    # trim and both shells the very same smooth transition about that pivot.
    weights=np.zeros((len(p),len(bones)))
    for k in range(4):
        np.add.at(weights,(np.arange(len(p)),np.maximum(0,j[:,k]-36)),w[:,k])
    t=np.clip((p[:,2]+18)/43,0.,1.)
    t=t*t*(3-2*t)
    wt=weights[:,0]+weights[:,1]
    weights[:,0]=wt*t
    weights[:,1]=wt*(1-t)
    return p,n,weights,f

palm=extract(7,0)
forearm=extract(10,0)
border=extract(11,0)
bracelet=extract(11,1)

# Seat tapered gold veins on the actual dorsal triangles and interpolate
# their bone influences. The lines move with the skin as the wrist bends.
def surface_sampler(part):
    p,n,w,f=part
    tri=p[f]
    f=f[tri[:,:,1].max(axis=1)>3]
    a,b,c=p[f].transpose(1,0,2)
    u,v=b-a,c-a
    det=u[:,0]*v[:,2]-u[:,2]*v[:,0]
    det[abs(det)<1.e-9]=np.nan
    def sample(x,z):
        dx,dz=x-a[:,0],z-a[:,2]
        l=(dx*v[:,2]-dz*v[:,0])/det
        m=(dz*u[:,0]-dx*u[:,2])/det
        y=np.where((l>=-1.e-6)&(m>=-1.e-6)&(l+m<=1.000001),
                   a[:,1]+l*u[:,1]+m*v[:,1],-np.inf)
        k=y.argmax()
        assert np.isfinite(y[k]),(x,z)
        mix=np.maximum(0,[1-l[k]-m[k],l[k],m[k]])
        mix/=mix.sum()
        normal=mix@n[f[k]]
        return np.array([x,y[k],z]),normal/np.linalg.norm(normal),mix@w[f[k]]
    return sample

def inlay(surface,path,radius):
    path=np.array(path,dtype=float)
    verts=[];normals=[];weights=[];faces=[]
    # Rounded half-ellipse cross section, embedded a fraction below the shell.
    steps=64
    rings=9
    for i,t in enumerate(np.linspace(0,1,steps+1)):
        a,b,c,d=path
        x,z=(1-t)**3*a+3*t*(1-t)**2*b+3*t*t*(1-t)*c+t**3*d
        pos,n,weight=surface(x,z)
        dx,dz=(1-t)**2*(b-a)+2*t*(1-t)*(c-b)+t*t*(d-c)
        width=np.cross(n,[dx,0,dz])
        width/=np.linalg.norm(width)
        r=1.65*radius*(.075+.925*(1-t**2)**.67)
        for j,s in enumerate(np.linspace(-1.88,1.88,rings)):
            v=width*np.sin(s)+n*.58*np.cos(s)
            normal=n*np.cos(s)+width*.58*np.sin(s)
            verts.append(pos+v*r+n*.07)
            normals.append(normal/np.linalg.norm(normal))
            weights.append(weight)
            if i and j:
                k=len(verts)-1
                faces.extend([[k-rings-1,k-1,k],[k-rings-1,k,k-rings]])
    return tuple(map(np.asarray,[verts,normals,weights,faces]))

back=surface_sampler(palm)
arm=surface_sampler(forearm)
filigree=[
    inlay(back,[(1,-2),(-1,-37),(-28,-50),(-33,-110)],1.16),
    inlay(back,[(-10,-36),(-20,-62),(-4,-73),(-12,-111)],.93),
    inlay(back,[(-12,-55),(-8,-78),(9,-71),(14,-103)],.67),
    inlay(back,[(2,-2),(1,-44),(26,-35),(32,-91)],.96),
    inlay(back,[(15,-44),(19,-63),(12,-58),(11,-70)],.66),
    inlay(arm,[(1,4),(0,70),(-27,76),(-15,195)],1.48),
    inlay(arm,[(-5,49),(-14,85),(8,99),(11,143)],.84),
    inlay(arm,[(4,4),(14,74),(43,49),(43,160)],1.08),
]

def join(parts):
    pos,n,w,idx=zip(*parts)
    off=np.cumsum([0]+[len(p) for p in pos[:-1]])
    return np.vstack(pos),np.vstack(n),np.vstack(w),np.vstack([f+k for k,f in zip(off,idx)])

# A single portable mesh, its wrist and fifteen finger pivots. No clips,
# camera, lights or full-body mesh are loaded by the game.
blob=bytearray()
accessors=[]
views=[]
def write(arr,typ='VEC3',code=5126,bounds=False):
    arr=np.asarray(arr,dtype={5126:'<f4',5121:'u1',5123:'<u2'}[code])
    assert np.isfinite(arr).all()
    blob.extend(bytes(-len(blob)%4))
    views.append(dict(buffer=0,byteOffset=len(blob),byteLength=arr.nbytes))
    blob.extend(arr.tobytes())
    attr=dict(bufferView=len(views)-1,componentType=code,type=typ,count=len(arr))
    if bounds:attr.update(min=arr.min(0).tolist(),max=arr.max(0).tolist())
    accessors.append(attr)
    return len(accessors)-1

def contact_shade(p,n,f):
    # Approximate ambient occlusion from the solid angles of nearby triangles.
    # Keep it very local so opening a finger won't leave a baked-in silhouette.
    t=p[f].astype(np.float32)
    c=t.mean(1)
    a=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])*.5
    a*=np.sign((a*n[f[:,0]]).sum(1))[:,None]
    shade=np.ones(len(p))
    for k in range(0,len(p),64):
        v=p[k:k+64].astype(np.float32)
        b=n[k:k+64].astype(np.float32)
        near=((c>=v.min(0)-22)&(c<=v.max(0)+22)).all(1)
        r=c[near][None,:,:]-v[:,None,:]
        l2=np.einsum('ijk,ijk->ij',r,r)
        front=np.maximum(0,np.einsum('ijk,ik->ij',r,b)-.2)
        solid=np.maximum(0,-np.einsum('ijk,jk->ij',r,a[near]))
        occ=(front*solid*np.maximum(0,1-l2/484)/(l2+2.5)**2).sum(1)/np.pi
        shade[k:k+64]=np.maximum(.44,np.exp(-1.7*occ))
    return np.column_stack((shade,shade,shade,np.ones(len(p))))

parts=[join([palm,forearm]),border,join([bracelet]+filigree)]
materials=[]
prims=[]
for i,(name,rgba,metal,rough) in enumerate([
    ('Pearl',[.92,.895,.84,1],.14,.29),
    ('Recess',[.162,.074,.022,1],.65,.34),
    ('Gold',[.96,.51,.125,1],.87,.23)]):
    p,n,w,f=parts[i]
    assert f.max()<len(p)<65535 and f.min()>=0
    ids=np.argsort(-w,axis=1)[:,:4]
    wt=np.take_along_axis(w,ids,axis=1)
    wt/=wt.sum(1,keepdims=True)
    attributes=dict(POSITION=write(p*.001,bounds=True),NORMAL=write(n),
        TEXCOORD_0=write(p[:,[0,2]]*.005+.5,'VEC2'),
        JOINTS_0=write(ids,'VEC4',5121),WEIGHTS_0=write(wt,'VEC4'))
    if i==0: attributes["COLOR_0"]=write(contact_shade(p,n,f),'VEC4')
    prims.append(dict(attributes=attributes,material=i,indices=write(f.flatten(),'SCALAR',5123)))
    materials.append(dict(name=name,doubleSided=True,pbrMetallicRoughness=dict(
        baseColorFactor=rgba,metallicFactor=metal,roughnessFactor=rough)))
    print(name,len(p),'vertices',len(f),'triangles')

model=dict(asset=dict(version='2.0',generator='Helios / Aster V5'),scene=0,
    scenes=[dict(nodes=[0,len(bones)])],
    nodes=bones+[dict(name='NoahRightHand',mesh=0,skin=0)],
    skins=[dict(skeleton=0,joints=list(range(len(bones))),
        inverseBindMatrices=write(inverse.transpose(0,2,1),'MAT4'))],
    meshes=[dict(name='AsterRight',primitives=prims)],materials=materials,
    accessors=accessors,bufferViews=views,buffers=[dict(byteLength=len(blob))])
js=json.dumps(model,separators=(',',':')).encode()
js+=b' '*(-len(js)%4)
blob.extend(bytes(-len(blob)%4))
out.write_bytes(struct.pack('<4sIIII',b'glTF',2,len(js)+len(blob)+28,len(js),0x4e4f534a)+js+struct.pack('<I4s',len(blob),b'BIN\0')+blob)
print(out,len(blob))
