"""Rebuild Noah's articulated sleeve from the supplied AsterV5/Aster.glb.
Usage: python refine.py path/to/original/Aster.glb (NumPy required).
Preserves bind transforms, UVs, clips, skin weights and embedded maps.
"""
from pathlib import Path
import struct, json, sys
import numpy as np
src=Path(sys.argv[1])
out=Path(__file__).with_name("Aster.glb")
assert out.resolve()!=src.resolve()
raw=src.read_bytes()
n=struct.unpack_from('<I',raw,12)[0]
g=json.loads(raw[20:20+n])
data=bytearray(raw[28+n:])

def view(i):
    a=g['accessors'][i]
    b=g['bufferViews'][a['bufferView']]
    typ={5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
    return np.frombuffer(data,typ,offset=b.get('byteOffset',0)+a.get('byteOffset',0),count=a['count']*{'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]).reshape(a['count'],-1)

assert [m['name'] for m in g['meshes']][-2:]==['Shell','Trim'] and len(g['animations'])==22

def bell(x,c,r):
    return np.exp(-((x-c)/r)**2)

def smooth(x,lo,hi):
    t=np.clip((x-lo)/(hi-lo),0.,1.)
    return t*t*(3-2*t)

def auricular_mask(x,y,z):
    # Transition from the original recessed sensors into the temporal bone.
    return smooth(abs(x),.040,.061)*smooth(z,-.085,-.044)*smooth(z,.048,.018)*smooth(y,1.894,1.921)*smooth(y,2.025,1.986)

def sculpt(p):
    # Apply one field to the skull, facial surfaces, eyelids and gold inlay.
    # The character faces +Z in bind space. Dimensions are in metres.
    x,y,z=p.T
    w=abs(x)
    front=bell(z,.088,.055)
    rear=bell(z,-.115,.080)
    shoulder=bell(y,1.709,.107)*bell(w,.235,.088)
    back=bell(y,1.624,.137)*bell(w,.103,.071)*rear
    dx=x*(.032*shoulder-.043*bell(y,1.306,.118)*bell(w,0,.204)
          +.042*bell(y,1.860,.05)*bell(z,-.023,.062))
    dy=-.0035*shoulder
    dz=-.006*back+.004*bell(y,1.61,.08)*bell(z,.16,.04)*bell(w,.088,.08)

    # Round the occiput, restore height above the brow and take the flare
    # out of the parietal ridge without moving the eyeballs apart.
    crown=smooth(y,1.971,2.060)
    dz+=.021*smooth(z,-.005,-.128)*smooth(y,1.887,1.969)+.006*crown
    dy+=.008*crown-.003*bell(y,1.978,.049)*rear
    dx-=x*bell(y,1.980,.043)*(.145*bell(z,-.029,.073)+.050*bell(z,.051,.045))
    dx+=.059*x*bell(y,2.033,.033)
    dz-=.002*bell(y,1.972,.022)*front
    ear=auricular_mask(x,y,z)
    bed=.074+.005*np.tanh((y-1.958)/.031)-2.25*(y-1.965)**2-2.8*(z+.016)**2
    dx+=.968*ear*(np.sign(x)*bed-x-dx)

    # Human brow ridge and flatter temples. Let the infraorbital pads roll
    # into the cheek instead of cutting a shelf immediately under the eyes.
    brow=bell(y,1.966,.010)*bell(w,.031,.022)*front
    sockets=bell(y,1.953,.009)*bell(w,.031,.021)*front
    dy+=.0011*brow+.0002*sockets*np.sin((y-1.953)*141)
    # Relax the cant of the eyes and lift the inner ends of the brows.
    dy+=front*bell(y,1.957,.022)*(.0026*bell(w,.017,.012)-.0018*bell(w,.047,.011))
    dx-=x*.037*bell(w,.05,.009)*bell(y,1.954,.014)*front
    dz+=.0016*brow+.0013*sockets
    dz-=.002*bell(y,1.953,.009)*bell(w,0,.012)*front
    dz+=.002*bell(y,1.932,.018)*bell(w,.048,.021)*front
    dx+=x*front*(.042*bell(y,1.929,.019)+.077*bell(y,1.889,.023))
    # Widen the mandibular angle and give the chin a squarer lower edge.
    dx+=x*.121*bell(y,1.861,.019)*front
    dy-=.004*bell(y,1.866,.025)*bell(w,.037,.024)*front
    dz+=.0022*bell(y,1.862,.015)*bell(w,0,.027)*front
    # Softer nasal tip, alar fold and philtrum, less pronounced vermilion.
    nose=bell(y,1.916,.015)*bell(w,0,.018)*front
    dx+=x*.06*nose
    dz-=.0013*nose+.0003*bell(y,1.887,.012)*bell(w,0,.022)*front
    dz+=.0013*bell(y,1.896,.025)*bell(w,.007,.025)*front
    dy+=-.0004*nose-.0007*bell(y,1.887,.009)*bell(w,.024,.007)*front
    dy-=.0016*bell(y,1.887,.014)*bell(w,0,.025)*np.sin((y-1.887)*123)*front
    return p+np.stack([dx,dy,dz],axis=1)

def bounds(i,p):
    g['accessors'][i].update(min=p.min(0).tolist(),max=p.max(0).tolist())

for mesh in g['meshes']:
    for prim in mesh['primitives']:
        d=prim['attributes']
        p=view(d['POSITION'])
        q=p.astype('f8')
        n=view(d['NORMAL'])
        # Inverse transpose of the local Jacobian keeps the smooth source
        # normals continuous even at duplicated vertices along texture seams.
        eps=np.eye(3)*.00001
        J=np.stack([(sculpt(q+e)-sculpt(q-e))/.00002 for e in eps],axis=1)
        normals=np.linalg.solve(J,n[...,None])[...,0]
        n[:]=normals/np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1e-9)
        p[:]=sculpt(q)
        bounds(d['POSITION'],p)
        del n,p
        name=g['materials'][prim['material']]['name']
        if name=='Nacre':
            c=view(d['COLOR_0'])
            x,y,z=q.T
            mask=auricular_mask(x,y,z)[:,None]
            ceramic=np.array([.933,.877,.83])
            c[:,:3]=c[:,:3]*(1-mask)+ceramic*mask
            lip=bell(y,1.887,.012)*bell(x,0,.021)*bell(z,.106,.014)
            c[:,:3]+=(ceramic-c[:,:3])*.35*lip[:,None]
            shadow=bell(y,1.953,.012)*bell(abs(x),.031,.020)*bell(z,.087,.026)
            c[:,:3]+=(ceramic-c[:,:3])*.114*shadow[:,None]
            del c
        if name=='Iris':
            c=view(d['COLOR_0'])
            c[:,:3]=np.minimum(1,c[:,:3]*[1.35,1.12,.83])
            del c

# Fit a recessed brass collar with a tapered luminous ceramic centre at the
# back of the neck. Interpolate skin weights from the exact triangle under
# each point, so the inlaid petals can bend with both neck and chest.
shell=g['meshes'][-2]['primitives'][0]
p=view(168).copy()
j=view(171).copy()
w=view(172).copy()
inds=view(173).copy().reshape(-1,3)
tri=p[inds]
keep=(tri[:,:,2].max(1)<0)&(tri[:,:,1].min(1)<1.906)&(tri[:,:,1].max(1)>1.57)&(np.abs(tri[:,:,0]).min(1)<.10)
inds=inds[keep]
a,b,c=p[inds].transpose(1,0,2).astype(float)
u,v=b-a,c-a
det=u[:,0]*v[:,1]-u[:,1]*v[:,0]
det[abs(det)<1e-11]=np.nan
def conform(x,y,d):
    dx=x-a[:,0]
    dy=y-a[:,1]
    k=(dx*v[:,1]-dy*v[:,0])/det
    l=(dy*u[:,0]-dx*u[:,1])/det
    z=np.where((k>=-.0001)&(l>=-.0001)&(k+l<1.0001),a[:,2]+k*u[:,2]+l*v[:,2],np.inf)
    t=z.argmin()
    assert np.isfinite(z[t])
    weights=np.bincount(j[inds[t]].flatten(),weights=(w[inds[t]]*np.array([1-k[t]-l[t],k[t],l[t]])[:,None]).flatten(),minlength=61)
    bones=np.argsort(weights)[-4:]
    wt=np.maximum(weights[bones],0)
    return [x,y,z[t]-d],bones,wt/wt.sum()

def accessor(arr,typ,code,kind):
    data.extend(bytes(-len(data)%4))
    chunk=np.asarray(arr,dtype=typ).tobytes()
    i=len(g['bufferViews'])
    g['bufferViews'].append(dict(buffer=0,byteOffset=len(data),byteLength=len(chunk),target=34963 if kind=='SCALAR' else 34962))
    data.extend(chunk)
    g['accessors'].append(dict(bufferView=i,componentType=code,count=len(arr),type=kind))
    return len(g['accessors'])-1

def blade(mat,lo,hi,spread,offset,bow=0):
    verts=[]; bones=[]; weights=[]; faces=[]
    for i,t in enumerate(np.linspace(0,1,73)):
        radius=.00024+spread*np.sin(np.pi*t)**.73*(.39+.93*t)
        for h,s in enumerate(np.linspace(-1,1,11)):
            pos,skin,wt=conform(bow*(t**2)+radius*s,lo+(hi-lo)*t,offset+.0017*(1-s*s))
            verts.append(pos);bones.append(skin);weights.append(wt)
            if i and h:
                k=len(verts)-1
                faces.extend([k-12,k-1,k,k-12,k,k-11])
    xyz=np.array(verts)
    A,B,C=xyz[np.array(faces).reshape(-1,3)].transpose(1,0,2)
    norms=np.zeros_like(xyz)
    np.add.at(norms,faces,np.repeat(np.cross(B-A,C-A),3,axis=0))
    norms/=np.maximum(np.linalg.norm(norms,axis=1,keepdims=True),1e-10)
    loc=accessor(xyz,'<f4',5126,'VEC3')
    bounds(loc,xyz.astype('f4'))
    attrib=dict(POSITION=loc,NORMAL=accessor(norms,'<f4',5126,'VEC3'),
        JOINTS_0=accessor(bones,'<u2',5123,'VEC4'),WEIGHTS_0=accessor(weights,'<f4',5126,'VEC4'))
    g['meshes'][-1]['primitives'].append(dict(attributes=attrib,indices=accessor(faces,'<u2',5123,'SCALAR'),material=mat))

def pinna():
    # Local millimetres. The lower lobe is narrower and farther forward.
    # Build the rolled helix and the two branches of the antihelix around
    # a shallow concha. Return the back edge into the side of the head.
    rows,cols=105,77
    v,u=np.mgrid[-1.06:1.06:complex(rows),-1.08:1.08:complex(cols)]
    r=np.hypot(u,v)
    width=15.5+3.2*np.tanh(2.6*(v+.45))
    z=-4.8+u*width-5.9*v-2.3*bell(v,-.32,.37)*smooth(u,.19,.9)
    y=1943+v*32.8
    helix=bell(r,.837,.132)*(.25+.75*smooth(v,-.82,-.2))*(1-.93*smooth(u,.52,.94)*smooth(.41-v,0,.38))
    bowl=bell(u,.17,.405)*bell(v,-.10,.34)
    canal=bell(u,.32,.2)*bell(v,-.189,.155)
    tragus=bell(u,.644,.196)*bell(v,-.18,.159)
    lobe=bell(v,-.693,.241)*bell(u,.035,.46)
    ridge=bell(u,-.415+1.87*(v+.012)**2,.16)*bell(v,-.12,.388)
    fork=bell(v,.302+.154*u,.093)*bell(u,-.033,.416)
    crus=bell(u,-.26-.29*(v-.26),.134)*bell(v,.405,.241)
    root=bell(v,.062+.5*(u-.255)**2,.093)*bell(u,.363,.324)
    lip=bell(v,-.47,.106)*bell(u,.027,.25)
    relief=4.9*helix+3.9*ridge+2.5*fork+2.9*crus+3.62*root+3.25*lip
    x=77.5-7.2*u+3.5*v-5.3*v*v-2.9*bowl-1.37*canal+6.35*tragus+4.1*lobe+relief
    x-=23*smooth(r,.867,1.044)
    z-=.57*(x-78)-1.6
    y-=smooth(r,.91,1.05)*v*5.3
    shade=np.clip(.88-.354*bowl-.41*canal+.041*relief-.26*bell(r,.664,.1)-.115*bell(v,-.33,.08)*bell(u,.45,.24),.26,1.)
    part=np.stack([x,y,z],axis=-1)
    colors=shade.reshape(-1,1)*[.933,.877,.83]
    index=np.arange(u.size).reshape(u.shape)[:-1,:-1][r[:-1,:-1]<1.04]
    f=index[:,None]+np.array([[0,cols,1,1,cols,cols+1]])
    pos=[];norm=[];faces=[]
    for side in (1,-1):
        pin=part*[side,1,1]
        normal=np.cross(*np.gradient(pin,axis=(0,1)))*side
        normal/=np.linalg.norm(normal,axis=2,keepdims=True)
        pos.extend(pin.reshape(-1,3)/1000.)
        norm.extend(normal.reshape(-1,3))
        if side>0: faces.extend(f.flatten())
        else: faces.extend(f.flatten()[::-1]+u.size)
    bone=next(i for i,b in enumerate(g['skins'][0]['joints']) if g['nodes'][b]['name']=='Head')
    loc=accessor(pos,'<f4',5126,'VEC3')
    bounds(loc,np.asarray(pos,dtype='f4'))
    attrib=dict(POSITION=loc,NORMAL=accessor(norm,'<f4',5126,'VEC3'),
        TEXCOORD_0=accessor(np.tile([.51,.42],(len(pos),1)),'<f4',5126,'VEC2'),
        COLOR_0=accessor(np.tile(colors,(2,1)),'<f4',5126,'VEC3'),
        JOINTS_0=accessor(np.tile([bone,0,0,0],(len(pos),1)),'<u2',5123,'VEC4'),
        WEIGHTS_0=accessor(np.tile([1,0,0,0],(len(pos),1)),'<f4',5126,'VEC4'))
    head=next(m for m in g['meshes'] if m['name']=='Face')
    head['primitives'].append(dict(attributes=attrib,indices=accessor(faces,'<u2',5123,'SCALAR'),material=head['primitives'][0]['material']))

pinna()
blade(1,1.741,1.901,.023,.0029)
blade(9,1.753,1.898,.0205,.0044)
blade(1,1.763,1.896,.018,.005)
blade(3,1.786,1.891,.0135,.006)
blade(4,1.804,1.878,.006,.0073)
for s in [-1,1]:
    blade(9,1.618,1.79,.0016,.002,.086*s)
g['buffers'][0]['byteLength']=len(data)
g['asset']['generator']='Aster V5 / Helios - Noah'
js=json.dumps(g,separators=(',',':')).encode()
js+=b' '*(-len(js)%4)
data.extend(bytes(-len(data)%4))
out.write_bytes(struct.pack('<4sIIII',b'glTF',2,len(js)+len(data)+28,len(js),0x4e4f534a)+js+struct.pack('<I4s',len(data),b'BIN\0')+data)
print('Wrote',out,len(data))
