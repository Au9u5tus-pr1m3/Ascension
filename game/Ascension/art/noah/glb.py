"""Writes him as a skinned GLB in the game's own axes (he looks along -Z). Parts: head, body, arm_l, arm_r, plus one loose eye."""
import json,struct,numpy as np
C=np.array([-1.,1,-1])      # his front was +Z while he was being built
def write(path,parts,bones,extra):
    """parts: {node: [(material, dict(p,n,t,uv,c,j,w,f)), ...]}   bones: names, parents, world places, world turns.   extra: {node: [(material, dict)]} unskinned"""
    buf=bytearray(); views=[]; acc=[]
    def put(a,kind,comp,target=None,norm_=False,mm=False):
        while len(buf)%4: buf.append(0)
        b=a.tobytes(); v={'buffer':0,'byteOffset':len(buf),'byteLength':len(b)}; 
        if target: v['target']=target
        views.append(v); buf.extend(b); d={'bufferView':len(views)-1,'componentType':comp,'count':len(a),'type':kind}
        if norm_: d['normalized']=True
        if mm: d['min']=[float(x) for x in a.min(0)]; d['max']=[float(x) for x in a.max(0)]
        acc.append(d); return len(acc)-1
    mats=[]; mi={}
    def mat(n):
        if n not in mi: mi[n]=len(mats); mats.append({'name':n,'pbrMetallicRoughness':{'baseColorFactor':[.6,.55,.5,1],'metallicFactor':0,'roughnessFactor':.4}})
        return mi[n]
    def prim(m,d,skin):
        at={'POSITION':put((d['p']*C).astype('<f4'),'VEC3',5126,34962,mm=True),'NORMAL':put((d['n']*C).astype('<f4'),'VEC3',5126,34962),'TANGENT':put(np.c_[d['t']*C,np.ones(len(d['p']))].astype('<f4'),'VEC4',5126,34962),'TEXCOORD_0':put(d['uv'].astype('<f4'),'VEC2',5126,34962)}
        if 'f2' in d and m=='noah_skin_head': at['TEXCOORD_1']=put(d['f2'].astype('<f4'),'VEC2',5126,34962)
        if 'c' in d: at['COLOR_0']=put(np.clip(d['c']*255+.5,0,255).astype('u1'),'VEC4',5121,34962,True)
        if skin: at.update({f'JOINTS_{k}':put(d['j'][:,4*k:4*k+4].astype('u1'),'VEC4',5121,34962) for k in (0,1)}); at.update({f'WEIGHTS_{k}':put(d['w'][:,4*k:4*k+4].astype('<f4'),'VEC4',5126,34962) for k in (0,1)})
        return {'attributes':at,'indices':put(d['f'].astype('<u4').ravel(),'SCALAR',5125,34963),'material':mat(m)}
    names,par,P,R=bones; P=P*C; Rg=np.einsum('i,bij->bij',C,R); nodes=[]; nb=len(names)
    def quat_(m):
        q=np.empty(4); t=np.trace(m)
        if t>0: s=np.sqrt(t+1)*2; q[:]=[(m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4]
        else:
            i=int(np.argmax(np.diag(m))); j,k=(i+1)%3,(i+2)%3; s=np.sqrt(m[i,i]-m[j,j]-m[k,k]+1)*2; q[i]=s/4; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s; q[3]=(m[k,j]-m[j,k])/s
        return q/np.linalg.norm(q)
    for i,n in enumerate(names):
        p=par[i]; l=Rg[i] if p<0 else Rg[p].T@Rg[i]; t=P[i] if p<0 else Rg[p].T@(P[i]-P[p]); nodes.append({'name':n.replace('.','_'),'translation':[float(x) for x in t],'rotation':[float(x) for x in quat_(l)]})
    for i,p in enumerate(par):
        if p>=0: nodes[p].setdefault('children',[]).append(i)
    ib=np.zeros((nb,4,4),np.float32)
    for i in range(nb): m=np.eye(4); m[:3,:3]=Rg[i].T; m[:3,3]=-Rg[i].T@P[i]; ib[i]=m.T
    skin={'name':'noah','joints':list(range(nb)),'skeleton':0,'inverseBindMatrices':put(ib.reshape(-1,16),'MAT4',5126)}; meshes=[]; top=[0]
    for n,pr in parts.items(): meshes.append({'name':n,'primitives':[prim(m,d,True) for m,d in pr]}); nodes.append({'name':n,'mesh':len(meshes)-1,'skin':0}); top.append(len(nodes)-1)
    for n,pr in extra.items(): meshes.append({'name':n,'primitives':[prim(m,d,False) for m,d in pr]}); nodes.append({'name':n,'mesh':len(meshes)-1}); top.append(len(nodes)-1)
    nodes.append({'name':'Noah','children':top}); j={'asset':{'version':'2.0','generator':'prop_noah.py'},'scene':0,'scenes':[{'nodes':[len(nodes)-1]}],'nodes':nodes,'meshes':meshes,'materials':mats,'skins':[skin],'accessors':acc,'bufferViews':views,'buffers':[{'byteLength':len(buf)}]}
    js=json.dumps(j,separators=(',',':')).encode(); js+=b' '*(-len(js)%4); 
    while len(buf)%4: buf.append(0)
    with open(path,'wb') as f: f.write(struct.pack('<III',0x46546C67,2,12+8+len(js)+8+len(buf))); f.write(struct.pack('<II',len(js),0x4E4F534A)); f.write(js); f.write(struct.pack('<II',len(buf),0x004E4942)); f.write(bytes(buf))
