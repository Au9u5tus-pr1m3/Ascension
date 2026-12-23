"""Recorded movement on Noah's skeleton. Source: CMU motion capture (mocap.cs.cmu.edu, funded by NSF EIA-0196217; free to use), read by bvh.py.
Limb directions and hinges come from the recording, lengths from him: his ankles go where the recorded ankles went, scaled to his legs, and
stay put while a foot carries weight. All clips look along +Z here and are turned to the game's -Z when they are packed."""
import sys,base64; from shape import *; from scipy.spatial import cKDTree
MOCAP=os.environ.get('MOCAP','/home/claude/mocap'); sys.path.insert(0,MOCAP)
CG=np.diag([-1.,1,-1]); T=lambda m:np.swapaxes(m,-1,-2)
def quats(m):
    """(...,3,3) to (...,4) xyzw"""
    m=np.asarray(m,float); t=np.trace(m,axis1=-2,axis2=-1); c=np.stack([m[...,0,0],m[...,1,1],m[...,2,2],t],-1); k=c.argmax(-1); q=np.empty(m.shape[:-2]+(4,))
    s=np.sqrt(np.maximum(1+t,1e-12))*2; a=np.stack([(m[...,2,1]-m[...,1,2])/s,(m[...,0,2]-m[...,2,0])/s,(m[...,1,0]-m[...,0,1])/s,s/4],-1); q=a
    for i in range(3):
        j,l=(i+1)%3,(i+2)%3; s=np.sqrt(np.maximum(1+m[...,i,i]-m[...,j,j]-m[...,l,l],1e-12))*2; b=np.empty_like(a); b[...,i]=s/4; b[...,j]=(m[...,j,i]+m[...,i,j])/s; b[...,l]=(m[...,l,i]+m[...,i,l])/s; b[...,3]=(m[...,l,j]-m[...,j,l])/s; q=np.where((k==i)[...,None],b,q)
    return q/np.linalg.norm(q,axis=-1,keepdims=True)
def mats(q):
    x,y,z,w=np.moveaxis(q/np.linalg.norm(q,axis=-1,keepdims=True),-1,0); return np.stack([np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],-1),np.stack([2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],-1),np.stack([2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],-1)],-2)
def mix(a,b,k): qa,qb=quats(a),quats(b); qb=np.where((qa*qb).sum(-1,keepdims=True)<0,-qb,qb); k=np.asarray(k)[...,None]; return mats(qa*(1-k)+qb*k)
def axis(a,rad): a=norm(np.asarray(a,float)); h=np.asarray(rad)/2; return mats(np.concatenate([a*np.sin(h)[...,None],np.cos(h)[...,None]],-1))
def arc(a,b): a,b=norm(a),norm(b); q=np.concatenate([np.cross(a,b),1+(a*b).sum(-1,keepdims=True)],-1); return mats(q)
def frame(d,h): d=norm(d); h=norm(h-d*(h*d).sum(-1,keepdims=True)); return np.stack([h,d,np.cross(h,d)],-1)
def split(R):
    """swing and twist about Y: R = swing @ twist. Returns swing and the angle"""
    q=quats(R); n=np.hypot(q[...,1],q[...,3]); a=2*np.arctan2(q[...,1],q[...,3]); a=(a+np.pi)%(2*np.pi)-np.pi; return R@T(axis(np.broadcast_to([0,1.,0],q.shape[:-1]+(3,)),a)),a
def ry(a): return axis(np.broadcast_to([0,1.,0],np.shape(a)+(3,)),np.asarray(a,float))
def part(R,k): return mix(np.broadcast_to(np.eye(3),R.shape),R,np.full(R.shape[:-2],k))
def low(x,sec,fps):
    n=max(1,int(round(sec*fps))|1); w=np.hanning(n+2)[1:-1]; w/=w.sum(); return np.apply_along_axis(lambda v:np.convolve(np.pad(v,n//2,'edge'),w,'valid'),0,x)
HAND0={'.L':np.array([[0,0,1.],[0,1,0],[-1,0,0]]),'.R':np.array([[0,0,-1.],[0,1,0],[1,0,0]])}       # a hand on its forearm, palm to his side, thumb forward
class Man:
    """his skeleton, and the rules that spread a turn over the helper bones"""
    def __init__(s): s.Y,s.Qn,_,_,s.g=man(); g=s.g; s.i=g.i; used=np.unique(s.Qn); s.Y=s.Y.copy(); s.Y[np.setdiff1d(np.arange(len(s.Y)),used)]=[0,1,0]; P=g.P; s.L={k:np.linalg.norm(P[s.i[b]]-P[s.i[a]]) for k,a,b in (('arm','arm1.L','fore1.L'),('fore','fore1.L','hand.L'),('leg','leg1.L','shin1.L'),('shin','shin1.L','foot.L'))}; s.ankle=P[s.i['foot.L']][1]; print('lengths',{k:round(v,3) for k,v in s.L.items()},'ankle %.3f'%s.ankle)
    def rl(s,n): return s.g.Rl[s.i[n]]
    def q(s,G,n):
        """turn after rest of a bone from world turns"""
        p=s.g.par[s.i[n]]; pr=G[s.g.n[p]] if p>=0 else None; return T(s.rl(n))@(G[n] if pr is None else T(pr)@G[n])
    def calm(s,e,flex=((11,25,14),(14,29,16),(17,32,17),(21,34,18)),fan=(-1,.5,2.5,5),thumb=((-.50,.74,.45),(-.20,.93,.31),(-.02,.96,.27))):
        """a hand that hangs and does nothing: the fingers side by side, each a little more bent than the one before, the thumb lying along the forefinger. Directions are in the axes of the hand: towards the little finger, along the fingers, out of the palm"""
        g=s.g; k=1 if e=='.L' else -1; H=g.R[s.i['hand'+e]]; A=lambda n:H.T@g.R[s.i[n+e]]; o={}
        for f in range(4):
            a=A(f'f{f+2}1'); t=axis(np.array([0,0,1.]),np.arctan2(a[0,1]*k,a[1,1])*k-np.radians(fan[f])*k); o[f'f{f+2}1'+e]=a.T@t@a@eul(flex[f][0]); o[f'f{f+2}2'+e]=eul(flex[f][1]); o[f'f{f+2}3'+e]=eul(flex[f][2])
        now=np.eye(3); was=np.eye(3)
        for j in range(3): a=A(f'f1{j+1}'); c=now@was.T@a; t=turn(c[:,1],norm(np.array(thumb[j])*[k,1,1]))@c; o[f'f1{j+1}'+e]=c.T@t; now,was=t,a
        return o
    def spread(s,G,F):
        """fill in every bone from the main ones: hips spine1-3 chest neck1-2 head clav arm fore hand leg shin foot toes"""
        Q={n:np.broadcast_to(np.eye(3),(F,3,3)).copy() for n in s.g.n}; W={'hips':G['hips']}
        for n in ('hips','spine1','spine2','spine3','chest','neck1','neck2','head'): Q[n]=s.q(G,n)
        for e in ('.L','.R'):
            Q['clav'+e]=s.q(G,'clav'+e); C=G['clav'+e]; full=T(s.rl('arm1'+e))@T(C)@G['arm'+e]; sw,tw=split(full); Q['arm1'+e]=sw@ry(tw*.45); Q['arm2'+e]=T(s.rl('arm2'+e))@ry(tw*.55); W_=s.rl('arm1'+e)@sw@T(s.rl('arm1'+e)); Q['delt'+e]=T(s.rl('delt'+e))@part(W_,.5)@s.rl('delt'+e)
            A=G['arm'+e]; Q['fore1'+e]=T(s.rl('fore1'+e))@T(A)@G['fore'+e]; h=T(s.rl('hand'+e))@T(G['fore'+e])@G['hand'+e]; f=T(G['fore'+e])@G['hand'+e]; r=f@T(s.rl('hand'+e)); sw,tw=split(r); Q['fore1'+e]=Q['fore1'+e]@ry(tw*.25); Q['fore2'+e]=T(s.rl('fore2'+e))@ry(tw*.60); Q['hand'+e]=T(s.rl('hand'+e))@T(ry(tw*.85))@f
            H=G['hips']; full=T(s.rl('leg1'+e))@T(H)@G['leg'+e]; sw,tw=split(full); Q['leg1'+e]=sw@ry(tw*.5); Q['leg2'+e]=T(s.rl('leg2'+e))@ry(tw*.5); W_=s.rl('leg1'+e)@sw@T(s.rl('leg1'+e)); Q['hip'+e]=T(s.rl('hip'+e))@part(W_,.5)@s.rl('hip'+e)
            Q['shin1'+e]=T(s.rl('shin1'+e))@T(G['leg'+e])@G['shin'+e]; f=T(G['shin'+e])@G['foot'+e]; r=f@T(s.rl('foot'+e)); sw,tw=split(r); Q['shin2'+e]=T(s.rl('shin2'+e))@ry(tw*.6); Q['foot'+e]=T(s.rl('foot'+e))@T(ry(tw*.6))@f; b=np.radians(G['toe'+e]); x=np.broadcast_to([1.,0,0],(F,3)); Q['toe1'+e]=axis(x,-b); Q['toes'+e]=axis(x,-b)
            for n,q_ in s.calm(e).items(): Q[n][:]=q_
            Q['lidU'+e][:]=eul(7); Q['lidD'+e][:]=eul(-2)
        return Q
    def fk(s,Q,root):
        G,P={},{}
        for i,n in enumerate(s.g.n):
            p=s.g.par[i]; l=s.g.Rl[i]@Q[n]
            if p<0: G[n]=l; P[n]=root
            else: pn=s.g.n[p]; G[n]=G[pn]@l; P[n]=P[pn]+G[pn]@s.g.Tl[i]
        return G,P
class Room:
    """his skin, for measuring: how far an arm must hang out to clear his side, and whether a hand lies on his thigh or in it"""
    def __init__(s,m):
        from mesh import catmull,tris
        S1,q1=catmull(len(m.Y),m.Qn); g=m.g; s.m=m; s.Y=S1@m.Y; s.W=np.asarray(S1@g.W); sh=lambda f:sum(s.W[:,i] for i,n in enumerate(g.n) if f(n)); limb=lambda n:n.startswith(('arm','fore','hand','meta')) or n[0]=='f' and n[1].isdigit(); used=np.zeros(len(s.Y),bool); used[np.unique(q1)]=True
        s.trunk=np.nonzero((sh(lambda n:n in('hips','spine1','spine2','spine3','chest') or n.startswith(('leg','hip')))>.9)&(s.Y[:,1]<1.47)&used)[0]; s.arm={}; s.hand={}
        for e in ('.L','.R'): a=sh(lambda n:limb(n) and n.endswith(e)); h=sh(lambda n:limb(n) and n.endswith(e) and not n.startswith(('arm','fore'))); s.arm[e]=np.nonzero((a>.9)&(np.linalg.norm(s.Y-g.P[m.i['arm1'+e]],axis=1)>.12)&used)[0]; s.hand[e]=np.nonzero(((h>.9)|(a>.9)&(np.linalg.norm(s.Y-g.P[m.i['hand'+e]],axis=1)<.12))&used)[0]
        k=np.full(len(s.Y),-1); k[s.trunk]=np.arange(len(s.trunk)); t=k[tris(q1)]; s.T=t[(t>=0).all(1)]
    def skin(s,G,P,f,idx):
        g=s.m.g; v=np.zeros((len(idx),3)); w=s.W[idx]
        for b,n in enumerate(g.n):
            c=w[:,b]; u=np.nonzero(c>1e-4)[0]
            if len(u): v[u]+=c[u,None]*((s.Y[idx[u]]-g.P[b])@(G[n][f]@g.R[b].T).T+P[n][f])
        return v
    def side(s,G,P,f):
        v=s.skin(G,P,f,s.trunk); n=np.zeros_like(v); c=np.cross(v[s.T[:,1]]-v[s.T[:,0]],v[s.T[:,2]]-v[s.T[:,0]]); [np.add.at(n,s.T[:,k],c) for k in range(3)]; return v,norm(n),cKDTree(v)
    @staticmethod
    def gap(side,v):
        """the smallest way from these points to his side: below 0 they are in it"""
        t,n,tr=side; d,j=tr.query(v,distance_upper_bound=.06); m=np.isfinite(d); return ((v[m]-t[j[m]])*n[j[m]]).sum(1).min() if m.any() else .06
    def need(s,Q,root,air=.007,every=2):
        """degrees further out, for every frame, the turn being about the line his chest looks along. air: what the muscles stand proud of this simpler skin"""
        G,P=s.m.fk(Q,root); F=len(root); fr=np.unique(np.r_[np.arange(0,F,every),F-1]); o={e:[] for e in s.arm}
        for f in fr:
            sd=s.side(G,P,f); z=G['chest'][f]@s.m.g.R[s.m.i['chest']].T@np.array([0,0,1.])
            for e,k in (('.L',1),('.R',-1)):
                v=s.skin(G,P,f,s.arm[e]); c=P['arm1'+e][f]; a=0.
                while a<26 and s.gap(sd,(v-c)@axis(z,np.radians(a*k)).T+c)<air: a+=1.
                o[e].append(a)
        out={}
        for e in o: x=np.interp(np.arange(F),fr,o[e]); x=np.max([np.roll(np.pad(x,2,'edge'),q)[2:-2] for q in (-1,0,1)],0) if F>4 else x; out[e]=low(x,.22,30)*1.04 if F>8 else x
        return out
def bend(H,A,h,l1,l2):
    """two bones from H to A with hinge near h: knee, and how much too far A was"""
    v=A-H; d=np.linalg.norm(v,axis=-1,keepdims=True); m=(l1+l2)*.9985; over=np.maximum(d-m,0); u=v/d; d=np.minimum(d,m); c=(l1*l1+d*d-l2*l2)/(2*l1*d); h=norm(h-u*(h*u).sum(-1,keepdims=True)); side=np.cross(u,h); k=H+u*(l1*c)+side*(l1*np.sqrt(np.maximum(1-c*c,0))); return k,h,H+u*d,over
def level(c):
    """height of the ankles when a foot stands, frame by frame: a line through the lowest places of both feet"""
    y=np.minimum(c.pos[:,c.i['LeftFoot'],1],c.pos[:,c.i['RightFoot'],1]); n=max(4,len(y)//24); b=[(i+np.argmin(y[i:i+n]),y[i:i+n].min()) for i in range(0,len(y)-n+1,n)]; b=np.array(b,float); a=np.polyfit(b[:,0],b[:,1],1); r=b[:,1]-np.polyval(a,b[:,0]); g=r<np.median(r)+.012; a=np.polyfit(b[g,0],b[g,1],1); return np.polyval(a,np.arange(len(y)))
def take(man_,c,**o):
    """one recorded clip as world turns and hip places on his skeleton. c faces +Z on average."""
    g=man_.g; I_=man_.i; f=c.fps; F=len(c); R=lambda n:c.rot[:,c.i[n]]; X=lambda n:c.pos[:,c.i[n]]; G={}; E3=np.broadcast_to(np.eye(3),(F,3,3)); up=o.get('upright',.7); arms=o.get('arms',5.); calm=o.get('calm',1.)
    # hips and back: turns against standing straight, spread over his longer chain; a stoop is taken out, the way he leans stays
    def body(n,k=1.): return part(R(n),k) if k!=1 else R(n)
    pit=lambda M_:np.degrees(np.arctan2((M_@[0,1.,0])[:,2],(M_@[0,1.,0])[:,1])).mean(); base={}
    for n in ('Hips','LowerBack','Spine','Spine1','Neck','Neck1','Head'): base[n]=pit(R(n))
    want=dict(Hips=o.get('tilt',2.),LowerBack=o.get('lean',2.),Spine=o.get('lean',2.),Spine1=o.get('lean',2.),Neck=o.get('lean',2.)+3,Neck1=o.get('lean',2.)*.5+3,Head=o.get('head',0.))
    fix={n:R(n)@np.broadcast_to(axis([1.,0,0],np.radians((want[n]-base[n])*up)),(F,3,3)) for n in base}
    if calm!=1:
        for n in fix: m=mats(quats(fix[n]).mean(0)); fix[n]=m@part(T(np.broadcast_to(m,(F,3,3)))@fix[n],calm)
    r=lambda n:g.R[I_[n]]; G['hips']=fix['Hips']@r('hips'); G['spine1']=fix['LowerBack']@r('spine1'); G['spine2']=mix(fix['LowerBack'],fix['Spine'],np.full(F,.6))@r('spine2'); G['spine3']=mix(fix['Spine'],fix['Spine1'],np.full(F,.5))@r('spine3'); ch=fix['Spine1']; G['chest']=ch@r('chest'); G['neck1']=fix['Neck']@r('neck1'); G['neck2']=mix(fix['Neck1'],fix['Head'],np.full(F,.4))@r('neck2'); G['head']=fix['Head']@r('head')
    for e,S_,k in (('.L','Left',1),('.R','Right',-1)):
        sh=T(R('Spine1'))@R(S_+'Shoulder'); drop=axis([0,0,1.],np.radians(-o.get('drop',8.)*k)); G['clav'+e]=ch@part(sh,.5*calm)@drop@r('clav'+e)
        # the arm: its line and the plane it bends in
        a,b,w=X(S_+'Arm'),X(S_+'ForeArm'),X(S_+'Hand'); u,l=norm(b-a),norm(w-b); fr=T(R('Spine1')); u,l=[np.einsum('fab,fbc,fc->fa',ch,fr,v) for v in (u,l)]; hT=np.einsum('fab,fbc,c->fa',ch,fr@R(S_+'Arm'),np.array([0,-1.*k,0])); x=np.cross(u,l); s_=np.linalg.norm(x,axis=1); kk=smooth(.10,.32,s_)[:,None]; h=norm(norm(x)*kk+norm(hT)*(1-kk)); h=norm(low(h,.12,f))
        # the upper arm goes out as far as his side asks for, the forearm only a third of that way: it hangs, and he does not carry barrels
        zc=np.einsum('fab,b->fa',ch,np.array([0,0,1.])); extra=np.interp(np.linspace(0,1,F),np.linspace(0,1,len(o['room'][e])),o['room'][e]) if 'room' in o else np.zeros(F); go=lambda a,v:np.einsum('fab,fb->fa',axis(zc,np.radians(a*k)),v); u,h=go(arms+extra,u),go(arms+extra,h); l=go(arms+extra*.30,l); x=np.cross(u,l); q_=smooth(.10,.30,np.linalg.norm(x,axis=1))[:,None]; h=norm(h-u*(h*u).sum(1,keepdims=True)); h=norm(norm(x)*q_+h*(1-q_))
        if 'hang' in o:      # standing at ease the arms hang: turned back about the shoulders until they are so many degrees before the plumb line, the elbows so much bent, and what the man of the recording moved stays
            uc=np.einsum('fba,fb->fa',ch,u); pt=np.degrees(np.arctan2(uc[:,2],-uc[:,1])).mean(); tn=np.einsum('fab,bc,fdc->fad',ch,axis([1.,0,0],np.radians(pt-o['hang'])),ch); u,l,h=[np.einsum('fab,fb->fa',tn,v) for v in (u,l,h)]
        fl=np.arccos(np.clip((u*l).sum(1),-1,1)); fl=(fl-fl.mean())*.6+np.radians(o['bent']) if 'bent' in o else fl; more=np.radians(o.get('elbow',6.)); h=norm(h-u*(h*u).sum(1,keepdims=True)); l=np.einsum('fab,fb->fa',axis(h,np.maximum(fl,0)+more),u) if o.get('elbow',6.) is not None else l; G['arm'+e]=frame(u,h); G['fore'+e]=frame(l,h); pr=o.get('palm',28.); G['hand'+e]=G['fore'+e]@HAND0[e]@eul(0,pr*k,0)@eul(6,0,0)
    # legs: his ankle follows the recorded one on the scale of his legs
    src=np.linalg.norm(c.offset[c.i['LeftLeg']])+np.linalg.norm(c.offset[c.i['LeftFoot']]); L=man_.L; k=(L['leg']+L['shin'])/src; hc=(X('LeftUpLeg')+X('RightUpLeg'))/2; low_a=level(c); hc=hc.copy(); hipm=(g.P[I_['leg1.L']]+g.P[I_['leg1.R']])/2-g.P[I_['hips']]; hipm=g.R[I_['hips']].T@hipm; C=hc*k; C[:,1]=(hc[:,1]-low_a)*k+man_.ankle+o.get('high',0.); con=[]; ank=[]; yaw=[]
    for e,S_ in (('.L','Left'),('.R','Right')):
        a,t=X(S_+'Foot'),X(S_+'ToeBase'); v=np.linalg.norm(np.gradient(low(a,.04,f),axis=0),axis=1)*f; vt=np.linalg.norm(np.gradient(low(t,.04,f),axis=0),axis=1)*f; hh=a[:,1]-low_a; con.append(smooth(o.get('vmax',.75),.25,np.minimum(v,vt*1.2))*smooth(.09,.03,hh)); A=a*k; A[:,1]=hh*k+man_.ankle; ank.append(A)
    # a foot that carries weight does not move: its whole stand is held at the place it had in the middle of it
    for j in range(2):
        m=con[j]>.5; idx=np.nonzero(m)[0]; A=ank[j]; off=np.zeros((F,3)); w=np.zeros(F)
        for run in np.split(idx,np.nonzero(np.diff(idx)>1)[0]+1) if len(idx) else []:
            if len(run)<3: continue
            mid=A[run[len(run)//4:max(len(run)*3//4,len(run)//4+1)]].mean(0); off[run]=(mid-A[run])*[1,0,1]; w[run]=1
        full=w>0; ii=np.arange(F)
        if full.any(): off=np.stack([np.interp(ii,ii[full],off[full,q_]) for q_ in range(3)],1); ww=low(np.maximum(w,low(w,.18,f)),.10,f)[:,None]; ank[j]=A+low(off,.05,f)*np.clip(ww,0,1)
    Hp=C-np.einsum('fab,b->fa',G['hips'],hipm); over=np.zeros(F); Hp[:,2]-=o.get('back',0.); Hp[:,1]+=o.get('tall',0.)
    for _ in range(3):
        need=np.zeros(F)
        for j,e in enumerate(('.L','.R')):
            hj=Hp+np.einsum('fab,b->fa',G['hips'],g.Tl[I_['leg1'+e]]); d=np.linalg.norm(ank[j]-hj,axis=1); need=np.maximum(need,d-(L['leg']+L['shin'])*.997)
        Hp[:,1]-=low(np.maximum(need,0),.10,f)*1.02
    for j,(e,S_,kk_) in enumerate((('.L','Left',1),('.R','Right',-1))):
        hj=Hp+np.einsum('fab,b->fa',G['hips'],g.Tl[I_['leg1'+e]]); a,b,w=X(S_+'UpLeg'),X(S_+'Leg'),X(S_+'Foot'); x=np.cross(norm(b-a),norm(w-b)); s_=np.linalg.norm(x,axis=1); hT=np.einsum('fab,b->fa',R(S_+'UpLeg'),np.array([1.,0,0])); q_=smooth(.10,.35,s_)[:,None]; h=norm(norm(x)*q_+hT*(1-q_)); h=norm(low(h,.12,f)); kn,h,A,ov=bend(hj,ank[j],h,L['leg'],L['shin']); G['leg'+e]=frame(kn-hj,-h); G['shin'+e]=frame(A-kn,h)
        rf=g.R[I_['foot'+e]]; d=rf[:,1]; toe=np.degrees(np.arctan2(d[0],d[2])); sy=np.degrees(np.arctan2(c.offset[c.i[S_+'ToeBase']][0],c.offset[c.i[S_+'ToeBase']][2])); FT=axis([0,1.,0],np.radians(-toe+sy*.5+o.get('toeout',5.)*kk_))@rf; G['foot'+e]=R(S_+'Foot')@FT
        # flat on the floor while it carries weight
        flat=np.einsum('fab,b->fa',R(S_+'Foot'),np.array([0,0,1.])); yw=np.arctan2(flat[:,0],flat[:,2]); lay=ry(yw)@FT; hl=X(S_+'Foot')[:,1]-low_a; kf=con[j]*smooth(.035,.008,hl); G['foot'+e]=mix(G['foot'+e],lay,low(kf,.06,f)); tb=T(R(S_+'Foot'))@R(S_+'ToeBase'); G['toe'+e]=np.clip(-np.degrees(np.arctan2((tb@[0,0,1.])[:,1],(tb@[0,0,1.])[:,2])),-10,45)*0; con[j]=np.clip(con[j],0,1)
    Q=man_.spread(G,F); return dict(Q=Q,root=Hp,con=np.stack(con,1),fps=f,k=k,G=G,speed=0.)
def settle(m,d,floor=0.):
    """toes bend so that the ball stays on the floor when the heel lifts, and nothing goes through it"""
    g=m.g; Q=d['Q']
    for _ in range(2):
        G,P=m.fk(Q,d['root'])
        for e in ('.L','.R'):
            for t in ('toe1','toes'):
                i=m.i[t+e]; tip=g.tail[i]-g.P[i]; ln=np.linalg.norm(tip); y=P[t+e][:,1]; dirn=G[t+e][...,:,1]; low_=y+dirn[:,1]*ln-g.tail[i][1]*1.0; F_=G['foot'+e]; bendy=np.clip(np.degrees(np.arcsin(np.clip(-low_/ln,-1,1))),0,60); Q[t+e]=Q[t+e]@axis(np.broadcast_to([1.,0,0],(len(y),3)),np.radians(bendy))
    return d
def resample(d,fps):
    F=len(d['root']); n=max(2,int(round((F-1)*fps/d['fps']))+1); t=np.linspace(0,F-1,n); a=np.minimum(t.astype(int),F-2); k=t-a; o=dict(d); o['Q']={b:mix(q[a],q[a+1],k) for b,q in d['Q'].items()}; o['root']=d['root'][a]*(1-k)[:,None]+d['root'][a+1]*k[:,None]; o['con']=d['con'][a]*(1-k)[:,None]+d['con'][a+1]*k[:,None]; o['fps']=fps; o.pop('G',None); return o
def cut(d,a,b): o=dict(d); o['Q']={k:q[a:b] for k,q in d['Q'].items()}; o['root']=d['root'][a:b]; o['con']=d['con'][a:b]; return o
def loop(d,a,n,blend):
    """frames a..a+n as a loop: the last ones run into the frames that came before a"""
    b=min(blend,a); w=np.zeros(n); w[n-b:]=smooth(0,1,(np.arange(b)+1)/(b+1)); i=np.arange(a,a+n); j=np.maximum(i-n,0); o=dict(d); o['Q']={k:mix(q[i],q[j],w) for k,q in d['Q'].items()}; r=d['root']; v=(r[a+n-1]-r[a-1])/n if a>0 else (r[a+n-1]-r[a])/(n-1); v=v*[1,0,1]; flat=lambda x:r[x]-(x-a)[:,None]*v; o['root']=flat(i)*(1-w)[:,None]+flat(j)*w[:,None]; o['con']=d['con'][i]*(1-w)[:,None]+d['con'][j]*w[:,None]; o['v']=v*d['fps']; return o
def packed(m,d,loop_,**kw):
    g=m.g; F=len(d['root']); q=np.stack([quats((CG@g.R[i] if g.par[i]<0 else g.Rl[i])@d['Q'][n]) for i,n in enumerate(g.n)],1); o=dict(frames=F,fps=d['fps'],loop=loop_,turn=base64.b64encode((q*32767).round().astype('<i2').tobytes()).decode(),root=base64.b64encode((d['root']*[-1,1,-1]).astype('<f4').tobytes()).decode(),extra=base64.b64encode(d['con'].astype('<f4').tobytes()).decode()); o.update(kw); return o
# ------------------------------------------------------------------ stances: built by hand, measured against his own skin
Xa=np.array([1.,0,0]); one=lambda m:np.asarray(m,float)[None]
def stance(m,hip,tilt=0,back=(0,0,0,0),neck=(0,0,0),feet=None,knees=None,hands=None,elbows=None,drop=8.,fingers=None,arm=(12.,4.,14.)):
    """hip: place of the hips bone. tilt: degrees the hips lean forward; back, neck: degrees added by spine1-3 and chest, neck1-2 and head.
    feet: {'.L':(ankle, yaw out, pitch: heel up is positive)}, knees: way the knee points, hands: {'.L':(wrist, along the fingers, out of the palm)}, arm: hanging arm (out, forward, elbow)"""
    g=m.g; i=m.i; G={}; a=tilt; r=lambda n:g.R[i[n]]; Rx=lambda d:axis(Xa,np.radians(float(d))); G['hips']=one(Rx(a)@r('hips'))
    for n,d in zip(('spine1','spine2','spine3','chest','neck1','neck2','head'),tuple(back)+tuple(neck)): a+=d; G[n]=one(Rx(a)@r(n)); 
    ch=G['chest'][0]@r('chest').T; hip=np.array(hip,float)
    for e,k in (('.L',1),('.R',-1)):
        G['clav'+e]=one(ch@axis([0,0,1.],np.radians(-drop*k))@r('clav'+e)); o,f,b=np.radians(arm); d=norm(np.array([np.sin(o)*k,-np.cos(o)*np.cos(f),np.sin(f)])); d=ch@d; h=norm(ch@np.array([-1.,0,.0])); h=norm(h-d*(h@d)); G['arm'+e]=one(frame(d,h)); G['fore'+e]=one(frame(axis(h,b)@d,h)); G['hand'+e]=G['fore'+e]@HAND0[e]@eul(0,28*k,0)@eul(6,0,0)
        H=hip+G['hips'][0]@g.Tl[i['leg1'+e]]; A,yaw,pit=feet[e][:3]; A=np.array(A,float); kd=np.array((knees or {}).get(e,(.12*k,.35,1.)),float); v=norm(A-H); hg=norm(np.cross(kd,v)); kn,hg,A2,ov=bend(H[None],A[None],hg[None],m.L['leg'],m.L['shin']); 
        if ov.max()>.004: print('   leg too short by mm',(ov.max()*1000).round())
        G['leg'+e]=frame(kn-H,-hg); G['shin'+e]=frame(A2-kn,hg); rf=r('foot'+e); toe=np.degrees(np.arctan2(rf[0,1],rf[2,1])); base=np.eye(3) if len(feet[e])<4 or feet[e][3] is None else feet[e][3]; G['foot'+e]=one(base@axis([0,1.,0],np.radians(yaw*k))@Rx(pit)@axis([0,1.,0],np.radians(-toe))@rf); G['toe'+e]=np.array([feet[e][4] if len(feet[e])>4 else 0.])
    if hands:
        Q=m.spread(G,1); _,P=m.fk(Q,hip[None])
        for e,(w,fd,palm) in hands.items():
            k=1 if e=='.L' else -1; S=P['arm1'+e][0]; W=np.array(w,float); el=np.array((elbows or {}).get(e,(.5*k,-1,-.35)),float); v=norm(W-S); h=norm(np.cross(el,v)); kn,h2,W2,ov=bend(S[None],W[None],h[None],m.L['arm'],m.L['fore']); 
            if ov.max()>.004: print('   arm too short by mm',(ov.max()*1000).round())
            u,l=norm(kn[0]-S),norm(W2[0]-kn[0]); hh=norm(np.cross(u,l)); G['arm'+e]=one(frame(u,hh)); G['fore'+e]=one(frame(l,hh)); fd=norm(np.array(fd,float)); pl=np.array(palm,float); pl=norm(pl-fd*(pl@fd)); G['hand'+e]=one(np.stack([np.cross(fd,pl),fd,pl],-1))
    Q=m.spread(G,1); 
    for e in ('.L','.R'):
        for n,(b,mid,end) in (fingers or {}).items(): Q[f'f{n}1'+e][:]=eul(b); Q[f'f{n}2'+e][:]=eul(mid); Q[f'f{n}3'+e][:]=eul(end)
    return dict(Q=Q,root=hip[None],con=np.array([[1.,1.]]),fps=30.)
FLAT={n:(4,8,6) for n in '2345'}
def wide(m,make,out,sides=('.L','.R')):
    """a stance whose arms hang: as far out as his side asks for"""
    d=make(out); n=m.room.need(d['Q'],d['root']); more=max(float(n[e][0]) for e in sides); print('   hanging arms: %.0f and %.0f more'%(out,more)); return make(out+more) if more>0 else d
def lay_on(m,make,at):
    """at: {'.L': [wrist, along the fingers, out of the palm]}. Lifts each wrist against its palm until the hand lies on his thigh, and swings the elbow out until the arm is clear of his side"""
    at={e:[np.array(v[0],float),*v[1:]] for e,v in at.items()}; out={e:.7 for e in at}
    for r in range(14):
        d=make(at,{e:(out[e]*(1 if e=='.L' else -1),-.55,-.5) for e in at}); G,P=m.fk(d['Q'],d['root']); sd=m.room.side(G,P,0); done=True
        for e in at:
            g_=m.room.gap(sd,m.room.skin(G,P,0,m.room.hand[e])); a_=m.room.gap(sd,m.room.skin(G,P,0,np.setdiff1d(m.room.arm[e],m.room.hand[e])))
            if g_<.0035: at[e][0]=at[e][0]-norm(np.array(at[e][2],float))*min(.0045-g_,.03); done=False
            elif a_<.008 and out[e]<3.: out[e]+=.25; done=False
        if done: break
    print('   laid on:',{e:(np.round(v[0],3).tolist(),round(out[e],2)) for e,v in at.items()},'hand %.1f mm, arm %.1f mm'%(g_*1e3,a_*1e3)); return d
def stances(m):
    d={}; an=m.ankle; two=lambda f:{'.L':f(1),'.R':f(-1)}; seat=lambda fy,fz,yaw=7,pit=0:two(lambda k:((.115*k,fy+an,fz),yaw,pit))
    d['sit']=lay_on(m,lambda h,el:stance(m,(0,.108,.0),-14,(2,3,3,2),(4,4,0),seat(-.455,.455),two(lambda k:(.10*k,1,.8)),h,el,fingers=FLAT),two(lambda k:((.155*k,.165,.300),(-.22*k,-.28,1),(-.12*k,-1,-.2))))
    d['ride']=lay_on(m,lambda h,el:stance(m,(0,.110,-.015),-24,(3,3,3,2),(6,6,3),two(lambda k:((.115*k,-.255,.655),6,-10)),two(lambda k:(.09*k,1,.6)),h,el,fingers=FLAT),two(lambda k:((.165*k,.175,.285),(-.20*k,-.20,1),(-.12*k,-1,-.2))))      # laid back in the bridge chair, heels on its plate
    d['sit_edge']=stance(m,(0,.108,.05),4,(4,4,3,1),(-4,-5,-6),seat(-.54,.47,6),two(lambda k:(.10*k,1,.8)),two(lambda k:((.285*k,.055,.02),(.15*k,-.10,1),(-.05*k,-1,-.05))),two(lambda k:(.6*k,-.1,-1)),fingers=FLAT)
    # asleep: leant against the pillow, which stands up behind him like a wedge (18 cm at his shoulder blades, 28 under his head), back and head two centimetres into it, hips and heels on the bed. Measured against the bed in cabin.glb
    lay=axis(Xa,np.radians(-90.)); d['lie']=stance(m,(0,.106,-.012),-81.3,(4.2,3.8,1.9,2.3),(6.3,4.9,4.3),two(lambda k:((.125*k,.099,.893),18,26,lay)),two(lambda k:(.15*k,1,.1)),two(lambda k:((.325*k,.062,-.042),(.03*k,-.03,1),(.12*k,-1,0))),two(lambda k:(1*k,-.15,.1)),fingers={n:(14,20,10) for n in '2345'})
    d['table']=stance(m,(0,1.015,-.10),17,(5,5,4,3),(3,4,6),two(lambda k:((.135*k,an,-.02-.05*k),7,0)),two(lambda k:(.1*k,0,1)),two(lambda k:((.30*k,.965,.395),(-.10*k,-.05,1),(0,-1,0))),two(lambda k:(.8*k,-.5,-.6)),fingers=FLAT)
    d['crouch']=stance(m,(0,.400,-.10),18,(8,8,6,4),(-8,-8,-10),{'.L':((.135,an,.13),10,0),'.R':((-.135,an+.050,-.13),12,24,None,24)},two(lambda k:(.32*k,.9,1)),two(lambda k:((.17*k,.50,.40),(-.3*k,-.45,1),(-.4*k,-1,-.3))),two(lambda k:(1*k,-.6,-.1)))
    kn=lambda out:lay_on(m,lambda h,el:stance(m,(0,.560,-.06),5,(4,5,4,2),(-3,-4,-6),{'.L':((.13,an,.34),8,0),'.R':((-.115,.150,-.470),4,76,None,62)},{'.L':(.14,1,.9),'.R':(-.06,-.1,1)},h,el,arm=(out,6.,24.)),{'.L':((.15,.595,.36),(-.25,-.35,1),(0,-1,-.3))}); d['kneel']=wide(m,kn,12.,('.R',))
    d['pod']=wide(m,lambda out:stance(m,(0,1.046,.0),-3,(1,1,1,0),(0,0,0),two(lambda k:((.105*k,an,.0),7,0)),two(lambda k:(.08*k,0,1)),arm=(out,2.,18.)),10.); return d
def lowest(m,d,sel=None):
    g=m.g; q={n:d['Q'][n][0] for n in g.n}; Gw,O=g.fk(q,root=d['root'][0]); Z=g.skin(m.Y,Gw,O); return Z

def bvh(n):
    from bvh import load
    p=f'{MOCAP}/bvh/{n}.bvh'
    if not os.path.exists(p):
        q=f'/home/claude/look/noah/bvh/{n}.bvh'
        if not os.path.exists(q): import urllib.request; os.makedirs(MOCAP+'/bvh',exist_ok=True); urllib.request.urlretrieve(f"https://raw.githubusercontent.com/una-dinosauria/cmu-mocap/master/data/{int(n.split('_')[0]):03d}/{n}.bvh",p); q=p
        p=q
    return load(p)
def strikes(d,side):
    """frames where a foot comes down"""
    c=d['con'][:,side]>.5; i=np.nonzero(c[1:]&~c[:-1])[0]+1; return [k for k in i if c[k:k+3].all()]
def gait(m,n,a=.02,b=None,**o):
    """one whole stride, from left foot down to left foot down, as a loop on the spot; plus how fast it goes"""
    c=bvh(n).cut(a,b).turned(); d=resample(take(m,c,**o),30); o=dict(o,room=m.room.need(d["Q"],d["root"])); print("   arms out by at most",{e:round(float(x.max()),1) for e,x in o["room"].items()}); d=settle(m,resample(take(m,c,**o),30)); s=strikes(d,0); mid=len(d['root'])/2; z=strikes(d,1); pairs=[(x,y) for x in s for y in s if y>x and .5<(y-x)/30<1.8 and sum(x<k<y for k in z)==1]; x,y=min(pairs,key=lambda p:abs((p[0]+p[1])/2-mid)); l=loop(d,x,y-x,o.get('blend',7)); v=l['v']; yw=np.arctan2(v[0],v[2]); R=ry(-yw); r=l['root']@R.T; r-=r[:1]*[1,0,1]; r-=(r.mean(0))*[1,0,1]; l['root']=r; l['Q']=dict(l['Q']); l['Q']['hips']=T(m.rl('hips'))@R@m.rl('hips')@l['Q']['hips']; sp=float(np.hypot(v[0],v[2])); k=strikes(cut(d,x,y+1),1); print(f"{n}: {y-x} frames, {sp:.2f} m/s, other foot down at {k[0]/(y-x) if k else -1:.2f}"); return l,sp
def main():
    m=Man(); m.room=Room(m); c={}
    for name,n,o in (('slow','08_04',dict(lean=1.,head=2.,arms=7.)),('walk','08_01',dict(lean=1.5,head=1.,arms=7.)),('brisk','07_12',dict(lean=2.,head=0.,arms=8.)),('jog','35_17',dict(lean=3.,head=0.,drop=6.,upright=.55,blend=5,arms=9.))): d,sp=gait(m,n,**o); c[name]=packed(m,d,True,speed=sp)
    # standing: a man shifting his weight, a third as much, on feet that never move
    k=bvh('77_02').cut(.5,7.2).turned(); o=dict(calm=.45,vmax=9.,lean=-1.,head=0.,arms=6.,elbow=0.,hang=1.,bent=19.,back=.072,tall=.026); d=resample(take(m,k,**o),30); r=m.room.need(d['Q'],d['root'],every=6); r={e:np.full(len(x),np.percentile(x,85)) for e,x in r.items()}; print('   standing: arms out by',{e:round(float(x[0]),1) for e,x in r.items()}); d=resample(take(m,k,room=r,**o),30); F=len(d['root']); d=loop(d,24,F-26,24); c['idle']=packed(m,d,True,speed=0.)
    for n,d in stances(m).items(): c[n]=packed(m,d,False)
    g=m.g; Y=m.Y; q=portrait(g); one_={k:np.asarray(v)[None] for k,v in {n:q.get(n,np.eye(3)) for n in g.n}.items()}; c['portrait']=packed(m,dict(Q=one_,root=still(g,q,Y)[None],con=np.ones((1,2)),fps=30.),False)
    out=os.path.join(os.environ.get('GAME',os.path.join(HERE,'..','..')),'assets/models/props/noah_moves.json'); json.dump({'credit':'Movement: CMU Graphics Lab Motion Capture Database, mocap.cs.cmu.edu, funded by NSF EIA-0196217','bones':[n.replace('.','_') for n in g.n],'clips':c},open(out,'w')); print(out,os.path.getsize(out)//1024,'KB',{k:v['frames'] for k,v in c.items()})
def still(g,q,Y): Gw,O=g.fk(q); Z=g.skin(Y,Gw,O); return g.P[0]-[0,Z[:,1].min(),0]
def portrait(g):
    q=relaxed(g); q['neck2']=eul(8*.45); q['head']=eul(8*.55)
    for s in ('.L','.R'): q['lidU'+s]=eul(10.5); q['lidD'+s]=eul(-1)
    return q
