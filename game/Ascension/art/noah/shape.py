"""Slims and lengthens him bone by bone, then lets the skeleton follow."""
from body import *; from rig import *
from scipy.interpolate import PchipInterpolator
# girth across (x), girth deep (z), length, per bone
LEAN={'hips':(.89,.93,1),'spine1':(.87,.94,1),'spine2':(.875,.95,1),'spine3':(.89,.98,1),'chest':(.88,1.0,1),'clav':(.98,.98,.86),'delt':(.90,.92,.80),'arm1':(.90,.90,1.03),'arm2':(.92,.92,1.03),'fore1':(.94,.94,1.0),'fore2':(.96,.96,1.0),'hand':(.90,.90,.88),
 'leg1':(.90,.90,1.0),'leg2':(.92,.92,1.0),'shin1':(.96,.96,1.0),'shin2':(.96,.96,1.0),'hip':(.92,.93,1),'foot':(.93,.95,1.0),'neck1':(1.13,1.03,1),'neck2':(1.16,1.05,1),'toe1':(.93,.95,1.),'toes':(.93,.95,1.)}
for f in range(1,6):
    for k in range(1,4): LEAN[f'f{f}{k}']=(.88,.88,.90)
for f in range(2,6): LEAN[f'meta{f}']=(.90,.90,.88)
# the strong man: broad above, narrow at the waist. LEAN is the slim one he was first; the muscle lines were read off him, so he is still built once to find their places
SHAPE=dict(LEAN); SHAPE.update({'hips':(.90,.95,1),'spine1':(.88,.95,1),'spine2':(.91,.98,1),'spine3':(.98,1.02,1),'chest':(.99,1.00,1),'clav':(1.03,1.05,.92),'delt':(1.0,1.03,.82),'arm1':(1.03,1.05,1.03),'arm2':(1.02,1.04,1.03),'fore1':(1.07,1.07,1.),'fore2':(1.12,1.12,1.),
 'leg1':(.99,.99,1.),'leg2':(.99,.99,1.),'shin1':(1.02,1.02,1.),'shin2':(.98,.98,1.),'hip':(.96,.97,1),'neck1':(1.36,1.24,1),'neck2':(1.25,1.14,1),'hand':(1.07,1.09,1)})
def slim(Y,g,SHAPE=SHAPE):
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
        m=np.array([v for v in np.unique(Q[isl==k]) if v in hv]); s=np.sign(Y[m][:,0].mean()); c0=Y[np.unique(G['joint-l-eye' if s>0 else 'joint-r-eye'][0])].mean(0); c=ball(Y,m,c0,s,r)
        for _ in range(3):
            v=Y[m]-c; d=norm(v)*(r+.0003+.0026*smooth(-.0065,-.0110,v[:,0]*s))[:,None]-v; near=np.nonzero(np.linalg.norm(Y-c,axis=1)<.03)[0]; K=np.exp(-((Y[m][:,None]-Y[m][None])**2).sum(2)/(2*.0032**2)); w=np.linalg.solve(K+.05*np.eye(len(m)),d); Y[near]+=np.exp(-((Y[near][:,None]-Y[m][None])**2).sum(2)/(2*.0032**2))@w
    return Y
EYE=.0144      # the ball of the eye: a little larger than life, as in the portrait
def margin(Y):
    """the points of each lid margin, and the middle of the ball they lie on"""
    from scipy.optimize import least_squares
    from scipy.sparse.csgraph import connected_components
    n=len(UV); a=np.repeat(QT[:,:1],3,1).ravel(); b=QT[:,1:].ravel(); isl=connected_components(sparse.csr_matrix((np.ones(len(a)),(a,b)),(n,n)),directed=False)[1][QT[:,0]]; hv=set(Q[isl==0].ravel()); out={}
    for k in (3,6):
        m=np.array([v for v in np.unique(Q[isl==k]) if v in hv]); s=1 if Y[m][:,0].mean()>0 else -1; c0=Y[np.unique(G['joint-l-eye' if s>0 else 'joint-r-eye'][0])].mean(0); out[s]=(m,c0,np.unique(Q[isl==k]))
    return out
def ball(Y,m,c0,s,r):
    """the middle of the eyeball, from the points of the margin that lie on it: all but those at the inner corner"""
    from scipy.optimize import least_squares
    f=lambda k:least_squares(lambda c:np.linalg.norm(Y[k]-c,axis=1)-r-.0003,c0).x
    c=f(m); return f(m[(Y[m]-c)[:,0]*s>-.0060])
def almond(Y,r=.0126):
    """longer eyes, a little further apart: the portrait has them half as long again as they are open three times over"""
    from scipy.optimize import least_squares
    Y=Y.copy()
    for s,(m,c0,_) in margin(Y).items():
        c=ball(Y,m,c0,s,r); d=Y-c; w=np.exp(-((d[:,0]/.024)**2+(d[:,1]/.017)**2)**2)*smooth(-.014,-.002,d[:,2])*(np.abs(d[:,2])<.04)*smooth(.001,.014,np.abs(Y[:,0])); u=d[:,0]*s; du=-.0002+u*(.07+.44*smooth(.003,-.005,u)); a,b=u[m].argmin(),u[m].argmax(); a,b=d[m[a]],d[m[b]]; mid=np.interp(u,[a[0]*s,b[0]*s],[a[1],b[1]]); dy=.02*d[:,1]-(d[:,1]-mid)*.46*smooth(.0045,.0125,u)*smooth(.022,.013,u); Y+=w[:,None]*np.stack([du*s,dy+.0034,d[:,2]*.07],1)
    return Y
def lids(g,Y,r=EYE):
    """the lids turn about the middle of the ball: all of the margin goes along, less and less up to the fold, nothing at the corners"""
    from scipy.optimize import least_squares
    for s,(m,c0,sock) in margin(Y).items():
        c=ball(Y,m,c0,s,r); e='.L' if s>0 else '.R'; iu,il=g.i['lidU'+e],g.i['lidD'+e]
        for i in (iu,il): g.tail[i]+=c-g.P[i]; g.P[i]=c
        P=(Y[m]-c)*[s,1,1]; a,b=P[np.argmin(P[:,0])],P[np.argmax(P[:,0])]; mid=lambda x:np.interp(x,[a[0],b[0]],[a[1],b[1]]); order=lambda q:q[np.argsort(q[:,0])]; up=order(np.vstack([P[P[:,1]>mid(P[:,0])],a[None],b[None]])); lo=order(np.vstack([P[P[:,1]<mid(P[:,0])],a[None],b[None]]))
        # how far the upper margin must turn at every place to come down on the lower one: that, against the widest place, is its share of the lid's turn. So a closed eye closes from corner to corner
        xs=np.linspace(a[0],b[0],200); el=lambda q:np.degrees(np.arctan2(np.interp(xs,q[:,0],q[:,1]),np.interp(xs,q[:,0],q[:,2]))); gap=np.maximum(el(up)-el(lo),0); gap=np.convolve(np.pad(gap,8,mode='edge'),np.ones(17)/17,'valid'); g.lid_turn=float(gap.max()); part=gap/gap.max()
        i=np.nonzero(np.linalg.norm(Y-c,axis=1)<.036)[0]; d=(Y[i]-c)*[s,1,1]; f=d[:,2]>-.004; i,d=i[f],d[f]; x=d[:,0]; yu=np.interp(x,up[:,0],up[:,1]); yl=np.interp(x,lo[:,0],lo[:,1]); w=np.interp(x,xs,part,left=0,right=0)
        wu=np.where(d[:,1]>=mid(x),1-smooth(.0002,.0088,d[:,1]-yu),0)*w; wl=np.where(d[:,1]<mid(x),1-smooth(.0002,.0080,yl-d[:,1]),0)*w; g.W[i,iu]=0; g.W[i,il]=0; rest=g.W[i].sum(1); k=np.where(rest>1e-6,1/np.maximum(rest,1e-6),0); g.W[i]*=k[:,None]; g.W[i[k==0],g.i['head']]=1; g.W[i]*=(1-wu-wl)[:,None]; g.W[i,iu]=wu; g.W[i,il]=wl
LIFT=np.array([(1.500,0),(1.545,.0),(1.632,.0140),(1.6383,.0135),(1.6592,.0095),(1.675,.0040),(1.6875,.0014),(1.700,0),(1.90,0)])
JAW=np.array([(1.500,0),(1.545,0),(1.632,.0140),(1.6436,.0143),(1.6506,.0150),(1.6578,.0152),(1.6668,.0132),(1.6754,.0075),(1.690,.0020),(1.700,0),(1.90,0)])      # the same at the corner of the jaw
def likeness(Y):
    """traced from the portrait: a shorter chin with a flatter, squarer jaw line, and a neck as wide as the jaw under the ears"""
    Y=Y.copy(); f=smooth(.045,.085,Y[:,2])*(np.abs(Y[:,0])<.10); h=np.clip(Y[:,1],1.5,1.9); s=smooth(.026,.042,np.abs(Y[:,0])); Y[:,1]+=f*(PchipInterpolator(LIFT[:,0],LIFT[:,1])(h)*(1-s)+PchipInterpolator(JAW[:,0],JAW[:,1])(h)*s); y,z=Y[:,1],Y[:,2]; w=smooth(.058,.030,z)*smooth(1.585,1.645,y)*smooth(1.722,1.698,y)*(np.abs(Y[:,0])<.10); Y[:,0]*=1+.075*w; x,y,z=np.abs(Y[:,0]),Y[:,1],Y[:,2]; sg=np.sign(Y[:,0])
    j=smooth(1.625,1.650,y)*smooth(1.705,1.680,y)*smooth(.015,.045,z)*smooth(.025,.045,x)*(x<.10); Y[:,0]*=1-.035*j                                    # a jaw a little narrower
    c=np.exp(-((x-.049)/.016)**2-((y-1.694)/.019)**2-((z-.092)/.032)**2); Y[:,0]-=sg*.0016*c; Y[:,2]-=.0009*c
    a=np.degrees(np.arctan2(np.abs(Y[:,0]),Y[:,2]-.026)); r=np.hypot(Y[:,0],Y[:,2]-.026); b=.0*smooth(58,84,a)*smooth(142,112,a)*smooth(1.638,1.668,Y[:,1])*smooth(1.731,1.704,Y[:,1])*(r<.10); Y[:,0]+=Y[:,0]/np.maximum(r,1e-6)*b; Y[:,2]+=(Y[:,2]-.026)/np.maximum(r,1e-6)*b      # the neck is fuller below the ear, so pale skin runs behind the slot
    Y[:,1]+=.0011*np.exp(-((np.abs(Y[:,0])-.0245)/.008)**2-((Y[:,1]-1.6872)/.006)**2)*(Y[:,2]>.09); return Y      # the corners of the mouth a breath higher: he is calm, not cross      # and hollow under the cheekbone
# half the width of the trunk at every height (m), from the side round to the back: the lats, one sweep from the armpit to the waist
SWEEP=np.array([(1.06,.1420),(1.10,.1400),(1.14,.1375),(1.18,.1390),(1.22,.1480),(1.26,.1620),(1.30,.1775),(1.34,.1920),(1.38,.2040),(1.42,.2110),(1.46,.2110),(1.50,.2050)])
def wings(Y,g,Qn):
    """measured on the smooth skin, not on the net that carries it, and brought to the table in a few rounds. Only from the side round to the back: his ribs and belly keep their width"""
    Y=Y.copy(); T=g.W[:,[g.i[k] for k in('hips','spine1','spine2','spine3','chest')]].sum(1); C=g.W[:,[g.i['clav'+e] for e in('.L','.R')]].sum(1); D=g.W[:,[g.i['delt'+e] for e in('.L','.R')]].sum(1); leg=g.W[:,[g.i[k+e] for k in('leg1','leg2') for e in('.L','.R')]].sum(1); arm=1-np.clip(T+C+.4*D+leg,0,1)
    S1,q1=catmull(len(Y),Qn); S2,_=catmull(S1.shape[0],q1); S=(S2@S1).tocsr(); used=np.asarray(S.sum(1)).ravel()>.5; t=(np.asarray(S@arm)<.30)&(np.asarray(S@leg)<.4)&used; hs=np.arange(1.06,1.505,.02); want=PchipInterpolator(SWEEP[:,0],SWEEP[:,1])(hs)
    for r in range(6):
        F=S@Y; half=np.array([np.abs(F[t&(np.abs(F[:,1]-h)<.007),0]).max() for h in hs]); k=want/half; k=np.convolve(np.pad(k,1,mode='edge'),np.array([1,2,1])/4,'valid')
        if r==0: first=half
        y=Y[:,1]; f=PchipInterpolator(hs,k)(np.clip(y,hs[0],hs[-1])); an=np.degrees(np.arctan2(np.abs(Y[:,0]),Y[:,2]+.012)); lobe=smooth(50,84,an)*smooth(1.04,1.09,y)*smooth(1.535,1.47,y)*(1-smooth(.15,.75,arm))*(1-smooth(.2,.8,leg)); m=(y>1.04)&(y<1.54); Y[m,0]*=(1+(f-1)*lobe)[m]
    print('sweep, cm',' '.join('%.2f:%.1f>%.1f'%(h,200*a,200*b) for h,a,b in list(zip(hs,first,half))[::3])); return Y
OUT=np.array([(1.08,.1430),(1.12,.1395),(1.16,.1390),(1.20,.1435),(1.24,.1555),(1.28,.1720),(1.32,.1865),(1.36,.1975),(1.40,.2065),(1.44,.2120),(1.48,.2130),(1.52,.2080)])      # half the width as he stands (m): the V Praj asked for
def sweep(R,W,g,rise):
    """the last word on the lats, measured on the finished skin with all its muscles. rise: how much higher he stands than the pose he is built in"""
    R=R.copy(); T=W[:,[g.i[k] for k in('hips','spine1','spine2','spine3','chest')]].sum(1); C=W[:,[g.i['clav'+e] for e in('.L','.R')]].sum(1); D=W[:,[g.i['delt'+e] for e in('.L','.R')]].sum(1); leg=W[:,[g.i[k+e] for k in('leg1','leg2') for e in('.L','.R')]].sum(1); arm=1-np.clip(T+C+.4*D+leg,0,1); t=(arm<.30)&(leg<.4); hs=np.arange(1.08,1.525,.01); want=PchipInterpolator(OUT[:,0],OUT[:,1])(hs)
    for r in range(4):
        y=R[:,1]+rise; half=np.array([np.abs(R[t&(np.abs(y-h)<.004),0]).max() for h in hs]); k=want/half; k=np.convolve(np.pad(k,4,mode='edge'),np.array([1,2,3,4,5,4,3,2,1])/25,'valid')
        if r==0: first=half
        f=PchipInterpolator(hs,k)(np.clip(y,hs[0],hs[-1])); an=np.degrees(np.arctan2(np.abs(R[:,0]),R[:,2]+.012)); lobe=smooth(56,88,an)*smooth(1.05,1.10,y)*smooth(1.56,1.49,y)*(1-smooth(.15,.75,arm))*(1-smooth(.2,.8,leg)); m=(y>1.05)&(y<1.57); R[m,0]*=(1+(f-1)*lobe)[m]
    print('V, cm    ',' '.join('%.2f:%.1f>%.1f'%(h,200*a,200*b) for h,a,b in list(zip(hs,first,half))[::4])); return R
def man():
    """the man of Praj's turnaround: the strong body, brought to the bones and outlines of the picture by fit.py. g.old turns places on his new head into the ones the older tables know (slot, face paint, cameras), g.new turns them back"""
    Y,Qn,cs,info,g=man0(); f=np.load(HERE+'/fit.npz'); g.P=f['P'].copy(); g.tail=f['tail'].copy(); g.Tl=np.array([g.R[p].T@(g.P[i]-g.P[p]) if p>=0 else g.P[i] for i,p in enumerate(g.par)]); e0,e1,sc=f['eye0'],f['eye1'],float(f['scale']); g.e0,g.e1,g.sc=e0,e1,sc; Z=f['Y'].astype(float)
    # an ear is two skins three millimetres apart: drawn to an outline it turns inside out. So it is the old ear in one piece, and only its root follows the new skull
    q=Qn[len(QO):]; own=np.setdiff1d(q,Qn[:len(QO)]); root=np.setdiff1d(q,own); X=g.new(Y); d=np.zeros_like(X); d[root]=Z[root]-X[root]; import scipy.sparse as sp; e=np.vstack([q[:,[0,1]],q[:,[1,2]],q[:,[2,3]],q[:,[3,0]]]); e=np.vstack([e,e[:,::-1]]); n=len(X); A=sp.csr_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(n,n)); A.data[:]=1; A=sp.diags(1/np.maximum(np.asarray(A.sum(1)).ravel(),1))@A
    for _ in range(900): d[own]=(A@d)[own]
    Z[own]=X[own]+d[own]; return Z,Qn,cs,info,g
def man0(lean=False):
    Y,Qn,cs,info=whole(lean); extra=len(Y)-info['nv']; g=Rig.__new__(Rig); g.n,g.par,g.P,g.R,g.mh,g.tail=bones(Y,G); g.i={n:i for i,n in enumerate(g.n)}; g.W=weights(info['nv'],g.n,g.mh,extra); g.Rl=np.array([g.R[p].T@g.R[i] if p>=0 else g.R[i] for i,p in enumerate(g.par)]); h0=g.P[g.i['head']].copy(); Y=slim(Y,g,LEAN if lean else SHAPE)
    Y=seat_lids(almond(Y),EYE)
    c=np.array([0,g.P[g.i['neck1']][1],0]); u=Y[:,1]-c[1]; w=smooth(.075,.0,u)*smooth(-.145,-.015,u)*np.exp(-(Y[:,0]/.078)**2)*smooth(-.01,.035,Y[:,2]); Y[:,1]-=.014*w      # the notch lies lower than the shoulders
    u=np.unique(Qn); lo=Y[u,1].min(); s=TALL/(Y[u,1].max()-lo); mv=lambda p:(p-[0,lo,0])*s; dh=g.P[g.i['head']]-h0
    for c in cs: c.eye=mv(c.eye+dh)
    Y=likeness(mv(Y)); Y=Y if lean else wings(Y,g,Qn); g.P=mv(g.P); g.tail=mv(g.tail); lids(g,Y); g.Tl=np.array([g.R[p].T@(g.P[i]-g.P[p]) if p>=0 else g.P[i] for i,p in enumerate(g.par)]); return Y,Qn,cs,info,g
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
