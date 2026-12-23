"""Slims and lengthens him bone by bone, then lets the skeleton follow."""
from body import *; from rig import *
from scipy.interpolate import PchipInterpolator
# girth across (x), girth deep (z), length, per bone
SHAPE={'hips':(.89,.93,1),'spine1':(.87,.94,1),'spine2':(.875,.95,1),'spine3':(.89,.98,1),'chest':(.88,1.0,1),'clav':(.98,.98,.86),'delt':(.90,.92,.80),'arm1':(.90,.90,1.03),'arm2':(.92,.92,1.03),'fore1':(.94,.94,1.0),'fore2':(.96,.96,1.0),'hand':(.90,.90,.88),
 'leg1':(.90,.90,1.0),'leg2':(.92,.92,1.0),'shin1':(.96,.96,1.0),'shin2':(.96,.96,1.0),'hip':(.92,.93,1),'foot':(.93,.95,1.0),'neck1':(1.13,1.03,1),'neck2':(1.16,1.05,1),'toe1':(.93,.95,1.),'toes':(.93,.95,1.)}
for f in range(1,6):
    for k in range(1,4): SHAPE[f'f{f}{k}']=(.88,.88,.90)
for f in range(2,6): SHAPE[f'meta{f}']=(.90,.90,.88)
def slim(Y,g):
    S=[]; PN=np.zeros_like(g.P)
    for i,(n,p) in enumerate(zip(g.n,g.par)):
        s=SHAPE.get(n.split('.')[0],(1,1,1)); S.append(g.R[i]@np.diag([s[0],s[2],s[1]])@g.R[i].T); PN[i]=g.P[i]*[1,1,1] if p<0 else PN[p]+S[p]@(g.P[i]-g.P[p])
    Z=np.zeros_like(Y)
    for b in range(len(g.n)):
        m=g.W[:,b]>0
        if m.any(): Z[m]+=g.W[m,b:b+1]*((Y[m]-g.P[b])@S[b].T+PN[b])
    lost=g.W.sum(1)<.5; Z[lost]=Y[lost]; g.tail=np.array([PN[i]+S[i]@(g.tail[i]-g.P[i]) for i in range(len(g.n))]); g.P=PN; g.Tl=np.array([g.R[p].T@(g.P[i]-g.P[p]) if p>=0 else g.P[i] for i,p in enumerate(g.par)]); return Z
def seat_lids(Y,r=.0126):
    """the lid margins lie on the eyeball, all the way round"""
    from scipy.optimize import least_squares
    from scipy.sparse.csgraph import connected_components
    n=len(UV); a=np.repeat(QT[:,:1],3,1).ravel(); b=QT[:,1:].ravel(); isl=connected_components(sparse.csr_matrix((np.ones(len(a)),(a,b)),(n,n)),directed=False)[1][QT[:,0]]; hv=set(Q[isl==0].ravel()); Y=Y.copy()
    for k in (3,6):
        m=np.array([v for v in np.unique(Q[isl==k]) if v in hv]); s=np.sign(Y[m][:,0].mean()); c0=Y[np.unique(G['joint-l-eye' if s>0 else 'joint-r-eye'][0])].mean(0); c=least_squares(lambda c:np.linalg.norm(Y[m]-c,axis=1)-r-.0003,c0).x
        for _ in range(3):
            v=Y[m]-c; d=norm(v)*(r+.0003)-v; near=np.nonzero(np.linalg.norm(Y-c,axis=1)<.03)[0]; K=np.exp(-((Y[m][:,None]-Y[m][None])**2).sum(2)/(2*.0032**2)); w=np.linalg.solve(K+.05*np.eye(len(m)),d); Y[near]+=np.exp(-((Y[near][:,None]-Y[m][None])**2).sum(2)/(2*.0032**2))@w
    return Y
LIFT=np.array([(1.500,0),(1.545,.0),(1.632,.0140),(1.6383,.0135),(1.6592,.0095),(1.675,.0040),(1.6875,.0014),(1.700,0),(1.90,0)])
JAW=np.array([(1.500,0),(1.545,0),(1.632,.0140),(1.6436,.0143),(1.6506,.0150),(1.6578,.0152),(1.6668,.0132),(1.6754,.0075),(1.690,.0020),(1.700,0),(1.90,0)])      # the same at the corner of the jaw
def likeness(Y):
    """traced from the portrait: a shorter chin with a flatter, squarer jaw line, and a neck as wide as the jaw under the ears"""
    Y=Y.copy(); f=smooth(.045,.085,Y[:,2])*(np.abs(Y[:,0])<.10); h=np.clip(Y[:,1],1.5,1.9); s=smooth(.026,.042,np.abs(Y[:,0])); Y[:,1]+=f*(PchipInterpolator(LIFT[:,0],LIFT[:,1])(h)*(1-s)+PchipInterpolator(JAW[:,0],JAW[:,1])(h)*s); y,z=Y[:,1],Y[:,2]; w=smooth(.058,.030,z)*smooth(1.585,1.645,y)*smooth(1.722,1.698,y)*(np.abs(Y[:,0])<.10); Y[:,0]*=1+.075*w; return Y
def man():
    Y,Qn,cs,info=whole(); extra=len(Y)-info['nv']; g=Rig.__new__(Rig); g.n,g.par,g.P,g.R,g.mh,g.tail=bones(Y,G); g.i={n:i for i,n in enumerate(g.n)}; g.W=weights(info['nv'],g.n,g.mh,extra); g.Rl=np.array([g.R[p].T@g.R[i] if p>=0 else g.R[i] for i,p in enumerate(g.par)]); h0=g.P[g.i['head']].copy(); Y=slim(Y,g)
    Y=seat_lids(Y)
    c=np.array([0,g.P[g.i['neck1']][1],0]); u=Y[:,1]-c[1]; w=smooth(.075,.0,u)*smooth(-.145,-.015,u)*np.exp(-(Y[:,0]/.078)**2)*smooth(-.01,.035,Y[:,2]); Y[:,1]-=.014*w      # the notch lies lower than the shoulders
    u=np.unique(Qn); lo=Y[u,1].min(); s=TALL/(Y[u,1].max()-lo); mv=lambda p:(p-[0,lo,0])*s; dh=g.P[g.i['head']]-h0
    for c in cs: c.eye=mv(c.eye+dh)
    Y=likeness(mv(Y)); g.P=mv(g.P); g.tail=mv(g.tail); g.Tl=np.array([g.R[p].T@(g.P[i]-g.P[p]) if p>=0 else g.P[i] for i,p in enumerate(g.par)]); return Y,Qn,cs,info,g
def aim(g,q,name,d):
    Gw,O=g.fk(q); i=g.i[name]; p=g.par[i]; T_=turn(Gw[i][:,1],np.array(d,float)); q[name]=(Gw[p]@g.Rl[i]).T@T_@Gw[i]
def settle(q):
    """helpers that follow: half of the shoulder and hip turn"""
    for s in ('.L','.R'):
        pass
    return q
def relaxed(g):
    q={}
    for s,k in (('.L',1),('.R',-1)):
        aim(g,q,'clav'+s,g.R[g.i['clav'+s]][:,1]+np.array([0,-.10,0])); aim(g,q,'delt'+s,g.R[g.i['delt'+s]][:,1]+np.array([-.05*k,-.42,0])); aim(g,q,'arm1'+s,[.13*k,-1,-.05]); q['fore1'+s]=eul(-26); q['fore2'+s]=eul(0,10*k,0); q['hand'+s]=eul(-4,18*k,0)
        aim(g,q,'leg1'+s,[.02*k,-1,.0]); aim(g,q,'shin1'+s,[.02*k,-1,-.04]); aim(g,q,'foot'+s,[.2*k,-.42,1])
        for f in '2345': q[f'f{f}1'+s]=eul(10+4*int(f)); q[f'f{f}2'+s]=eul(20+2*int(f)); q[f'f{f}3'+s]=eul(12)
    return q
def walking(g):
    q=relaxed(g); 
    aim(g,q,'leg1.R',[-.02,-1,.20]); aim(g,q,'shin1.R',[.10,-1,.10]); aim(g,q,'foot.R',[-.02,-.42,1]); aim(g,q,'leg1.L',[.02,-1,-.10]); aim(g,q,'shin1.L',[-.02,-1,-.42]); aim(g,q,'foot.L',[.1,-1,.75])
    aim(g,q,'arm1.R',[-.22,-1,-.06]); aim(g,q,'fore1.R',[-.10,-1,.10]); aim(g,q,'arm1.L',[.20,-1,.05]); aim(g,q,'fore1.L',[-.08,-1,.32]); return q
class Pic(Cam):
    def __init__(s,h=.872,d=3.73,x=0.,fov=30,wh=(1122,1402),k=1.): Cam.__init__(s,(x,h,d),(x,h,0),fov,wh)
def finish(Z,Qn): Sm,qs=catmull(len(Z),Qn); Z=Sm@Z; T_=tris(qs); return Z,T_,vnormals(Z,T_)
