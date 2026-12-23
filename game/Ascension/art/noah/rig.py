"""Noah's skeleton: joints from the base mesh, hinge axes that mean something (positive x bends the way the joint bends), and his skin weights."""
from core import *
RJ=json.loads(str(D_['rig'])); RJ=RJ.get('bones',RJ); WJ={b:np.c_[D_['wi'][D_['wj']==i],D_['ww'][D_['wj']==i]] for i,b in enumerate(D_['wb'])}; M=np.array([-1.,1,1])
X_,Y_,Z_=np.eye(3)
def joints(V,G):
    c={k[6:]:V[np.unique(v[0])].mean(0) for k,v in G.items() if k.startswith('joint-')}
    def at(q): return c[q['cube_name'][6:]] if q['strategy']=='CUBE' else V[q['vertex_index']] if q['strategy']=='VERTEX' else V[q['vertex_indices']].mean(0)
    return {n:(at(b['head']),at(b['tail'])) for n,b in RJ.items()},c
# name, parent, MakeHuman bones whose weights it takes, where it starts, where it points
def bones(V,G):
    H,c=joints(V,G); B=[]
    def add(n,p,mh,head,tail,hinge): B.append([n,p,mh,np.array(head,float),np.array(tail,float),np.array(hinge,float)])
    mid=lambda a:np.array([0,a[1],a[2]])
    hipc=(c['l-upper-leg']+c['r-upper-leg'])/2
    add('hips',None,['root','spine05'],mid(hipc)+[0,.03,0],mid(c['spine-4']),X_); add('spine1','hips',['spine04'],mid(c['spine-4']),mid(c['spine-3']),X_); add('spine2','spine1',['spine03'],mid(c['spine-3']),mid(c['spine-2']),X_)
    add('spine3','spine2',['spine02','breast.L','breast.R'],mid(c['spine-2']),mid(c['spine-1']),X_); add('chest','spine3',['spine01'],mid(c['spine-1']),mid(c['neck']),X_); add('neck1','chest',['neck01'],mid(H['neck01'][0]),mid(H['neck02'][0]),X_)
    add('neck2','neck1',['neck02','neck03'],mid(H['neck02'][0]),mid(H['head'][0]),X_); add('head','neck2',None,mid(H['head'][0]),mid(H['head'][1]),X_); add('jaw','head',['jaw','special04','oris01','oris02','oris06.L','oris06.R','oris07.L','oris07.R']+[k for k in RJ if k.startswith('tongue')],mid(H['jaw'][0]),mid(H['jaw'][1]),X_)
    side={}
    for s in 'L':
        ls='l-'; q=lambda n:c[ls+n]; S,E,W=q('shoulder'),q('elbow'),q('hand'); el=norm(np.cross(E-S,W-E)); up=(H['upperarm02.L'][0]); 
        def on(a,b,p): d=norm(b-a); return a+d*((p-a)@d)     # keep twist joints on the straight line
        add('clav','chest',['clavicle.L'],q('clavicle'),q('scapula'),[0,0,0]); add('delt','clav',['shoulder01.L'],q('scapula'),S,[0,0,0]); add('arm1','clav',['upperarm01.L'],S,on(S,E,up),el); add('arm2','arm1',['upperarm02.L'],on(S,E,up),E,el)
        fm=on(E,W,H['lowerarm02.L'][0]); add('fore1','arm2',['lowerarm01.L'],E,fm,el); add('fore2','fore1',['lowerarm02.L'],fm,W,el)
        kn=[q(f'finger-{i}-1') for i in range(2,6)]; hd=norm((kn[0]+kn[1]+kn[2])/3-W); back=norm(np.cross(kn[3]-W,kn[0]-W)); back=back if back@Y_>0 else -back; palm=-norm(back-hd*(back@hd)); add('hand','fore2',['wrist.L'],W,kn[1],np.cross(hd,palm))
        for i in range(4): m=H[f'metacarpal{i+1}.L'][0]; d=norm(kn[i]-m); add(f'meta{i+2}','hand',[f'metacarpal{i+1}.L'],m,kn[i],np.cross(d,palm))
        for f in range(1,6):
            p=[q(f'finger-{f}-{k}') for k in range(1,5)]
            for k in range(3):
                d=norm(p[k+1]-p[k]); 
                if f>1: hx=np.cross(d,palm)
                else: hx=np.cross(p[2]-p[1],p[3]-p[2]); hx=hx if np.linalg.norm(hx)>1e-7 else np.cross(d,palm)
                add(f'f{f}{k+1}',('hand' if f==1 else f'meta{f}') if k==0 else f'f{f}{k}',[f'finger{f}-{k+1}.L'],p[k],p[k+1],hx)
        U,K,A=q('upper-leg'),q('knee'),q('ankle'); add('hip','hips',['pelvis.L'],U,U+[0,-.1,0],-X_); um=on(U,K,H['upperleg02.L'][0]); sm=on(K,A,H['lowerleg02.L'][0]); add('leg1','hips',['upperleg01.L'],U,um,-X_); add('leg2','leg1',['upperleg02.L'],um,K,-X_); add('shin1','leg2',['lowerleg01.L'],K,sm,X_); add('shin2','shin1',['lowerleg02.L'],sm,A,X_)
        ball=(c['l-toe-1-1']*.5+c['l-toe-2-1']*.3+c['l-toe-3-1']*.2); add('foot','shin2',['foot.L'],A,ball,-X_); add('toe1','foot',['toe1-1.L','toe1-2.L'],c['l-toe-1-1'],c['l-toe-1-3'],-X_); add('toes','foot',[f'toe{i}-{k}.L' for i in range(2,6) for k in (1,2,3)],(c['l-toe-2-1']+c['l-toe-3-1']+c['l-toe-4-1'])/3,(c['l-toe-2-4']+c['l-toe-3-4']+c['l-toe-4-4'])/3,-X_)
        eye=q('eye'); add('eye','head',['eye.L'],eye,eye+[0,0,.03],X_); add('lidU','head',['orbicularis03.L'],eye,eye+[0,0,.03],X_); add('lidD','head',['orbicularis04.L'],eye,eye+[0,0,.03],X_)
    # mirror the left side
    out=[]; ctr={b[0] for b in B[:9]}
    for b in B:
        if b[0] in ctr: out.append(b); continue
        n,p,mh,h,t,x=b; pl=p if p in ctr else p+'.L'; out.append([n+'.L',pl,mh,h,t,x])
    for b in B[9:]:
        n,p,mh,h,t,x=b; pr=p if p in ctr else p+'.R'; out.append([n+'.R',pr,[m[:-2]+'.R' for m in mh],h*M,t*M,-x*M])
    names=[b[0] for b in out]; R=[]; P=[]; par=[]
    for n,p,mh,h,t,x in out:
        y=norm(t-h); x=np.array(x,float)
        if np.linalg.norm(x)<1e-6: x=np.cross(y,-Z_) if n.endswith('.L') else np.cross(y,-Z_)
        x=norm(x-y*(x@y)); R.append(np.stack([x,y,np.cross(x,y)],1)); P.append(h); par.append(-1 if p is None else names.index(p))
    return names,np.array(par),np.array(P),np.array(R),[b[2] for b in out],np.array([b[4] for b in out])
def weights(nv,names,mh,extra_head=0):
    W=np.zeros((nv+extra_head,len(names))); own={m:i for i,l in enumerate(mh) if l for m in l}; hd=names.index('head')
    for b,l in WJ.items():
        if not len(l): continue
        a=np.array(l); W[a[:,0].astype(int),own.get(b,hd)]+=a[:,1]
    if extra_head: W[nv:,hd]=1
    s=W.sum(1,keepdims=True); W=np.where(s>1e-6,W/np.maximum(s,1e-9),0); W[s[:,0]<=1e-6,hd]=1; return W
def quat(ax,deg): a=np.radians(deg)/2; ax=norm(np.array(ax,float)); return np.r_[np.cos(a),ax*np.sin(a)]
def rot(ax,deg):
    a=np.radians(deg); x,y,z=norm(np.array(ax,float)); c,s=np.cos(a),np.sin(a); C=1-c; return np.array([[c+x*x*C,x*y*C-z*s,x*z*C+y*s],[y*x*C+z*s,c+y*y*C,y*z*C-x*s],[z*x*C-y*s,z*y*C+x*s,c+z*z*C]])
def turn(a,b):
    """shortest rotation taking direction a to b"""
    a,b=norm(a),norm(b); v=np.cross(a,b); s=np.linalg.norm(v); return np.eye(3) if s<1e-9 else rot(v,np.degrees(np.arctan2(s,a@b)))
class Rig:
    def old(s,p): return s.e0+(np.asarray(p,float)-s.e1)/s.sc      # places on his head as the older tables know them, and back
    def new(s,p): return s.e1+(np.asarray(p,float)-s.e0)*s.sc
    def __init__(s,V,G,extra=0):
        s.n,s.par,s.P,s.R,s.mh,s.tail=bones(V,G); s.i={n:i for i,n in enumerate(s.n)}; s.nv=len(V); s.W=weights(s.nv-extra,s.n,s.mh,extra); s.loc=np.array([s.P[i]-s.P[p] if p>=0 else s.P[i] for i,p in enumerate(s.par)])
        s.Rl=np.array([s.R[p].T@s.R[i] if p>=0 else s.R[i] for i,p in enumerate(s.par)]); s.Tl=np.array([s.R[p].T@(s.P[i]-s.P[p]) if p>=0 else s.P[i] for i,p in enumerate(s.par)])
    def fk(s,q=None,root=None):
        """q: {bone: 3x3 local turn after rest}. Returns world rotations and places."""
        G_=[None]*len(s.n); O=[None]*len(s.n); q=q or {}
        for i,p in enumerate(s.par):
            l=s.Rl[i]@q.get(s.n[i],np.eye(3)); G_[i]=l if p<0 else G_[p]@l; O[i]=(s.Tl[i] if root is None else root) if p<0 else O[p]+G_[p]@s.Tl[i]
        return np.array(G_),np.array(O)
    def skin(s,V,Gw,O,W=None):
        W=s.W if W is None else W; D=np.einsum('bij,bkj->bik',Gw,s.R); Y=np.zeros_like(V)
        for b in range(len(s.n)):
            m=W[:,b]>0
            if m.any(): Y[m]+=W[m,b:b+1]*((V[m]-s.P[b])@D[b].T+O[b])
        return Y
def eul(x=0,y=0,z=0): return rot(X_,x)@rot(Y_,y)@rot(Z_,z)
