"""His skin, unrolled. For every texel: where blood shows, where it shines, where light comes through, and what is let into it: hairline joints, a weave beside some seams.
And its relief: veins, creases of fingers and palm, the soft edge where it turns down to the silver. Pores and fine lines come from one small tile that repeats all over him."""
from bake import *
SIDE=(('.L',1.),('.R',-1.))
def noise(p,cell,seed):
    """smooth noise in space, -1 to 1, so it runs on across every cut in the sheet"""
    r=np.random.default_rng(seed).random((48,48,48),np.float32)*2-1; q=p/np.float32(cell)+np.float32(100.); f=np.floor(q); q-=f; q=f+q*q*(3-2*q); return ndi.map_coordinates(r,q.T,order=1,mode='grid-wrap')
def lump(p,c,r):
    """1 at c, 0 a little beyond r"""
    r=np.broadcast_to(np.asarray(r,np.float32),3); return np.exp(-(((p-np.asarray(c,np.float32))/r)**2).sum(1))
def hands(g):
    """for either hand: which way the back of it looks, and the joints of its fingers with the way each one points"""
    o={}
    for e,_ in SIDE:
        J={(f,k):g.P[g.i[f'f{f}{k}{e}']] for f in range(1,6) for k in (1,2,3)}; T={f:g.tail[g.i[f'f{f}3{e}']] for f in range(1,6)}; b=norm(sum(norm(J[f,2]+J[f,3]-J[f,1]-T[f]) for f in (2,3,4,5))); a=norm((J[3,1]+J[4,1])/2-g.P[g.i['hand'+e]]); b=norm(b-a*(a@b)); th=norm(J[1,2]+J[1,3]-J[1,1]-T[1]); o[e]=dict(J=J,T=T,back=b,along=a,out=norm(np.cross(a,b)),W=g.P[g.i['hand'+e]],thumb=th)
    return o
def regions(B):
    """per point of the high mesh: arm, hand, leg, foot, finger, how much it looks out of the palm or the sole (-1 back of the hand), and the nails"""
    g,W,R,N=B['g'],B['W'],B['R'],B['N']; s=lambda f:sum(W[:,i] for i,n in enumerate(g.n) if f(n)); fing=s(lambda n:n[0]=='f' and n[1].isdigit()); hand=fing+s(lambda n:n.startswith(('hand','meta'))); arm=s(lambda n:n.startswith(('arm','fore'))); leg=s(lambda n:n.startswith(('leg','shin'))); foot=s(lambda n:n.startswith('foot') or n.startswith('toe')); H=hands(g); palm=np.zeros(len(R))
    for e,k in SIDE:
        m=(hand>.02)&(R[:,0]*k>0); th=s(lambda n:n[:2]=='f1' and n.endswith(e))[m]; b=norm(H[e]['back'][None]*(1-th[:,None])+H[e]['thumb'][None]*th[:,None]); palm[m]=-(N[m]*b).sum(1)*np.clip(hand[m]*1.5,0,1)
    palm=np.where(foot>.3,np.clip(-N[:,1]*1.2,-1,1)*np.clip(foot*1.5,0,1),palm); nail=np.zeros(len(R)); A2=B['A2']; bend=((A2@R-R)*N).sum(1)      # > 0 in a fold
    A=A2.tocsr()
    for e,k in SIDE:
        for f in range(1,6):
            J,T=H[e]['J'][f,3],H[e]['T'][f]; b=H[e]['thumb'] if f==1 else H[e]['back']; a=norm(T-J); b=norm(b-a*(a@b)); L=np.linalg.norm(T-J); near=np.nonzero((np.linalg.norm(R-(J+T)/2,axis=1)<L*.95)&(R[:,0]*k>0))[0]; u=(R[near]-J)@a; seed=near[np.argmax((R[near]-J)@b-1.2*np.abs(u-L*.80)-.8*np.abs((R[near]-J)@np.cross(a,b)))]; b=N[seed]; ok=np.zeros(len(R),bool); ok[near]=(N[near]@b>.66)&(bend[near]<.00004)&(u>L*.38); new=[seed]; got={seed}
            while new:
                v=new.pop()
                for w in A.indices[A.indptr[v]:A.indptr[v+1]]:
                    if ok[w] and w not in got: got.add(w); new.append(w)
            if 12<len(got)<900: nail[list(got)]=1
    return np.stack([arm,hand,leg,foot,fing,palm,nail],1).astype(np.float32)
def veins(B,seed=5):
    """they start between the knuckles and all over the forearm, run up the limb, wander, and join. Left and right are not alike. Returns points with half width (m)"""
    g,W,R,N=B['g'],B['W'],B['R'],B['N']; tr=cKDTree(R); H=hands(g); rng=np.random.default_rng(seed); up=np.zeros((len(g.n),3))
    for i,n in enumerate(g.n):
        if n.startswith(('arm','fore','hand','meta','leg','shin','foot','toe')) or n[0]=='f' and n[1].isdigit(): up[i]=-norm(g.tail[i]-g.P[i])
    U=W@up; out=[]
    def grow(starts,stop,w0,cell=.0085,wild=.55):
        pts=[]; own=[]; lines_=[]
        for p,far in starts:
            i=tr.query(p)[1]; p=R[i].copy(); L=[p]; th=rng.normal(0,.2); n0=len(lines_); join_=None; seen=0
            for k in range(420):
                i=tr.query(p)[1]; n=N[i]; d=U[i];
                if np.linalg.norm(d)<.3 or stop(p,far): break
                d=norm(d-n*(d@n)); th=th*.97+rng.normal(0,.085)*wild*1.6; l=np.cross(n,d); v=d*np.cos(th)+l*np.sin(th)
                if len(pts) and k>7:
                    q=np.array(pts); e=q-p; r=np.linalg.norm(e,axis=1); j=np.argmin(r+(e@d<-.001)*.02)
                    if r[j]<.0024: L.append(q[j]); join_=own[j]; break
                    if r[j]<cell: v=norm(v*(r[j]/cell)+e[j]/r[j]*(1.25-r[j]/cell))
                p=p+v*.002; i=tr.query(p)[1]; p=p-N[i]*((p-R[i])@N[i]); L.append(p)
            if len(L)<9: continue
            pts+=L; own+=[n0]*len(L); lines_.append([np.array(L),1.,join_])
        for q in lines_:
            j=q[2]; s=0
            while j is not None and s<20: lines_[j][1]+=.7; j=lines_[j][2]; s+=1
        for L,load,j in lines_:
            for _ in range(4): L[1:-1]=.5*L[1:-1]+.25*(L[:-2]+L[2:])
            t=np.linspace(0,1,len(L)); q=np.stack([np.interp(np.linspace(0,1,len(L)*4),t,L[:,c]) for c in range(3)],1); w=w0*load**.30*np.interp(np.linspace(0,1,len(q)),[0,.25,1],[.30,.90,1.] if j is not None else [.30,1.,.20]); out.append(np.c_[q,w])
    for e,k in SIDE:
        h=H[e]; el=g.P[g.i['fore1'+e]]; sh=g.P[g.i['arm1'+e]]; ax=norm(h['W']-el); bx=norm(el-sh); st=[]
        for f in (2,3,4): st.append(((h['J'][f,1]+h['J'][f+1,1])/2+h['back']*.009-h['along']*.004,-.02))
        st.append(((h['J'][1,1]*.5+h['J'][2,1]*.5)+h['back']*.010,-.13)); st.append((h['J'][5,1]*.75+h['W']*.25+h['back']*.006,-.01))
        L=np.linalg.norm(h['W']-el); e1=norm(h['back']-ax*(ax@h['back'])); e2=np.cross(ax,e1)
        for i in range(11): a=rng.uniform(-2.7,2.7); st.append((el+ax*L*rng.uniform(.30,.92)+(e1*np.cos(a)+e2*np.sin(a))*.045,[-.015,.02,-.14][i%3]))
        stop=lambda p,far:(p-el)@ax<far if (p-el)@bx>-.02 or far>-.03 else (p-el)@bx<far
        grow(st,stop,.00178); kn=g.P[g.i['shin1'+e]]; an=g.P[g.i['foot'+e]]; lx=norm(an-kn); st=[]
        for x in (-.016,0,.018): st.append((an+np.array([x+.01*k,-.035,.075]),.03))
        for i in range(8): a=rng.uniform(0,6.28); st.append((kn+lx*np.linalg.norm(an-kn)*rng.uniform(.35,.95)+np.array([np.cos(a),0,np.sin(a)])*.06,rng.uniform(.03,.10)))
        grow(st,lambda p,far:(p-kn)@lx<far,.00165)
    return out
def round_limb(p,J,a,e1,u0,steps):
    """how far (m) from a line round a limb, u0 along it. steps: middle angle, half its width (rad), how far the line jumps there, with corners cut at 45 degrees"""
    d=p-J; u=d@a; e2=np.cross(a,e1); x,y=d@e1,d@e2; f=np.arctan2(y,x); r=np.hypot(x,y); z=np.full(len(f),u0); cut_=np.zeros(len(f),bool)
    for fm,fw,h in steps: q=np.abs((f-fm+np.pi)%(2*np.pi)-np.pi)*r; c=abs(h); t=np.clip((fw*r+c/2-q)/c,0,1); z=z+h*t; cut_|=(t>0)&(t<1)
    return (u-z)*np.where(cut_,.7071,1.)
REACH=.004      # as far as this the sheet of joints knows how far the next one is (m)
def dense(c,n=6):
    """a curve with more points on it, so that nothing drawn at a distance from it ripples"""
    t=np.arange(len(c)); u=np.linspace(0,len(c)-1,(len(c)-1)*n+1); return np.stack([np.interp(u,t,c[:,k]) for k in range(c.shape[1])],1)
def joints_(p,x,B):
    """how far (m) every point lies from the nearest groove where two parts of him meet. Every groove is closed, and the side of it a point lies on gives the sign: so the drawing card finds the line between two texels, and it never breaks into dashes"""
    g=B['g']; D=np.full(len(p),.05); 
    for e,k in SIDE:
        s=p[:,0]*k>0; P=lambda n:g.P[g.i[n+e]]; b=hands(g)[e]['back']; ax=norm(P('hand')-P('fore1')); bx=norm(P('fore1')-P('arm1')); e1=norm(b-ax*(ax@b)); b1=norm(np.array([0,0,-1.])-bx*(-bx[2])); dx=norm(P('foot')-P('shin1')); h1=norm(np.array([0,0,1.])-dx*dx[2])
        for m,rings in ((s&(x[:,0]+x[:,1]>.6),((P('hand'),ax,e1,-.021,[(.9,.62,-.020),(-2.2,.42,-.012)]),(P('fore1'),ax,e1,.062,[(0.,.85,-.022),(2.9,.40,.016)]),(P('fore1'),bx,b1,-.070,[(0.,.70,.020)]))),(s&(x[:,2]+x[:,3]>.5)&(p[:,1]<.70),((P('shin1'),dx,h1,.088,[(0.,.42,.034),(3.14,.55,-.018)]),))):
            i=np.nonzero(m)[0]; q=p[i].astype(np.float64); d=np.full(len(i),9.); sg=np.ones(len(i))
            for J,a,r,u0,st in rings: f=round_limb(q,J,a,r,u0,st); sg*=-np.sign(f); d=np.minimum(d,np.abs(f))
            D[i]=sg*d
    # down his back one long slim outline round the silver
    y0,y1=B['port'][-1][1]-.022,B['port'][0][1]+.026; w=np.interp(p[:,1],[y0,1.20,1.36,1.50,y1],[.0125,.0165,.0190,.0160,.0120]); i=np.nonzero((np.abs(p[:,0])<.03)&(p[:,1]>y0-.01)&(p[:,1]<y1+.01)&(p[:,2]<np.interp(p[:,1],B['sc'][-1][::-1,1],B['sc'][-1][::-1,2])+.03))[0]; y,w=p[i,1],w[i]; D[i]=np.hypot(p[i,0],np.maximum(np.maximum(y-(y1-.012),(y0+.012)-y),0))-w; return D
def tile(size=1024,wide=.048):
    """a hand's breadth of skin that repeats: furrows that close into small fields, finer ones inside them, pores where they meet, and a breath of unevenness. Slopes, pits, and a woven cloth for beside the seams"""
    px=wide/size; rng=np.random.default_rng(3); yy,xx=np.mgrid[0:size,0:size].astype(np.float32)*np.float32(px); xy=np.stack([xx.ravel(),yy.ravel()],1)
    def cells(n,sq,seed):
        r=np.random.default_rng(seed); a=(np.stack(np.meshgrid(np.arange(n),np.arange(n)),-1).reshape(-1,2)+r.uniform(.08,.92,(n*n,2)))*wide/n; q=np.vstack([a+[i*wide,j*wide] for i in (-1,0,1) for j in (-1,0,1)]); q=q[((q>-.004)&(q<wide+.004)).all(1)]; d,_=cKDTree(q*[1,sq]).query(xy*np.array([1,sq],np.float32),k=3,workers=-1); return a,d.astype(np.float32)
    a,d=cells(40,1.22,1); _,e=cells(96,1.15,2); edge=np.exp(-((d[:,1]-d[:,0])/.00016)**2); fine=np.exp(-((e[:,1]-e[:,0])/.00009)**2); knot=np.exp(-((d[:,2]-d[:,0])/.00030)**2); keep_=np.repeat(1,1); H=-edge*.000030-fine*.0000105
    pr=(np.stack(np.meshgrid(np.arange(21),np.arange(21)),-1).reshape(-1,2)+rng.uniform(.1,.9,(441,2)))*wide/21; dp=rng.uniform(.35,1.,441); q=np.vstack([pr+[i*wide,j*wide] for i in (-1,0,1) for j in (-1,0,1)]); dist,j=cKDTree(q).query(xy,workers=-1); pore=np.exp(-(dist/.000135)**2)*dp[j%441]; H-=pore*.000062; H=H.reshape(size,size).astype(np.float32)
    f=np.fft.fftfreq(size,px); k=np.hypot(*np.meshgrid(f,f)); w=np.fft.ifft2(np.fft.fft2(rng.normal(size=(size,size)))*np.exp(-((k-330)/170)**2)).real; H+=(w/w.std()*.0000085).astype(np.float32)
    gx=(np.roll(H,-1,1)-np.roll(H,1,1))/(2*px); gy=(np.roll(H,-1,0)-np.roll(H,1,0))/(2*px); pit=np.clip(1-(.42*edge+.16*fine+.75*pore).reshape(size,size),0,1); t=wide/16; i,j=np.floor(xx/t),np.floor(yy/t); over=((i-j)%4)<2; u,v=xx/t-i-.5,yy/t-j-.5; cloth=np.where(over,np.cos(np.pi*u)**2*(.72+.28*np.cos(np.pi*v)),(np.cos(np.pi*v)**2*(.72+.28*np.cos(np.pi*u)))*.62)
    im=np.zeros((size,size,4),np.uint8); im[:,:,2]=np.clip(.5-gx*.5,0,1)*255+.5; im[:,:,1]=np.clip(.5-gy*.5,0,1)*255+.5; im[:,:,0]=pit*255+.5; im[:,:,3]=np.clip(cloth,.004,1)*255+.5; cv2.imwrite(TEX+'pores.png',im); print('   pores: slope typical %.3f, most %.2f'%(np.median(np.hypot(gx,gy)),np.hypot(gx,gy).max()))
def cover(s,wide=.048):
    """how often the tile fits across this sheet: metres a unit, from the middle triangle of each piece"""
    P,U=s.a['p'][s.f].astype(float),s.uv[s.f].astype(float); A=np.linalg.norm(np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]),axis=1); a,b=U[:,1]-U[:,0],U[:,2]-U[:,0]; C=np.abs(a[:,0]*b[:,1]-a[:,1]*b[:,0]); k=C>1e-12; return float(np.sqrt(np.median(A[k]/C[k])))/wide
def flesh(s,B,V,size,name):
    """the slow things at half size: blood, oil, thin places, weave"""
    g=B['g']; p=s.get('p'); x=s.get('x'); n=norm(s.get('n')).astype(np.float32); arm,hand,leg,foot,fing,palm,nail=x.T; ax=np.abs(p[:,0]); y,z=p[:,1],p[:,2]; H=hands(g); M_=np.stack([ax,y,z],1); body=name=='body'; P=lambda q:g.P[g.i[q+'.L']]
    slow=.52*noise(p,.060,11)+.33*noise(p,.023,12)+.25*noise(p,.0095,13); quick=.6*noise(p,.0040,14)+.4*noise(p,.0019,15); back=np.clip(-palm,0,1); front=np.clip(palm,0,1)
    b=.02+.125*slow+.10*quick; o=np.full(len(p),.42,np.float32); th=np.zeros(len(p),np.float32)
    if body:
        for q,r,k,dr in (('fore1',(.040,.040,.040),.50,-1),('shin1',(.050,.052,.055),.42,1)):
            c=P(q); b+=k*lump(M_,c+[0,0,dr*.035],r)*smooth(-.1,.5,n[:,2]*dr)
        b+=.42*lump(M_,P('foot')+[0,-.055,-.045],(.035,.035,.035))+foot*(.10+.30*front)+.30*foot*smooth(.10,.16,z-P('foot')[2]); b+=.10*smooth(1.46,1.56,y)*(z>0)*(arm<.5)+.08*lump(M_,(.045,1.36,.11),(.10,.07,.06)); inner=arm*smooth(.2,.8,-n[:,0]*np.sign(p[:,0])); b-=.12*inner; b-=.05*smooth(1.30,1.16,y)*(1-arm)*(1-leg)
        o+=.20*smooth(1.36,1.50,y)*(1-hand)*(1-smooth(1.555,1.60,y))-.06*arm*smooth(1.32,1.15,y)-.05*leg+.10*leg*lump(M_,P('shin1')+[0,-.16,.05],(.05,.14,.04))-.14*smooth(1.555,1.60,y)*(arm<.5)-.10*foot; o+=.06*lump(M_,(.05,1.36,.12),(.09,.06,.06))
    else:
        head=y>1.45
        for e,k in SIDE:
            h=H[e]; m=np.nonzero(~head&(p[:,0]*k>0))[0]; q=p[m]; v=np.zeros(len(m));
            for f in range(1,6):
                for j,r,a in ((1,.0125,.44),(2,.0088,.46),(3,.0070,.30)):
                    if f==1 and j==1: continue
                    v+=a*lump(q,h['J'][f,j]+(h['thumb'] if f==1 else h['back'])*.006,(r,r,r))
                v+=.34*lump(q,h['T'][f]-norm(h['T'][f]-h['J'][f,3])*.006,(.011,.011,.011))
            b[m]+=v*(.35+.65*back[m])
        b+=hand*(.26*front+.04)+nail*.22; o+=hand*(.04*front-.10*back)+nail*.62; th=np.maximum(th,fing*.34+.10*hand)
        for e,k in SIDE:
            for f in (2,3,4): th=np.maximum(th,.42*lump(p,(H[e]['J'][f,1]+H[e]['J'][f+1,1])/2+H[e]['along']*.014,(.010,.010,.010)))
            for f in range(1,6): th=np.maximum(th,.50*lump(p,H[e]['T'][f],(.012,.012,.012)))
        face=head&(z>.03); rd=np.where(head,cKDTree(B['rim']).query(p,distance_upper_bound=.05)[0],.05); rd=np.minimum(rd,.05); ear=np.exp(-(rd/.0125)**2).astype(np.float32); rim=np.exp(-(rd/.0055)**2).astype(np.float32)
        b+=(.21*lump(M_,(0,1.728,.166),(.0165,.0150,.022))+.30*lump(M_,(.045,1.709,.112),(.023,.018,.034))+.20*lump(M_,(.0165,1.722,.145),(.007,.008,.012))+.12*lump(M_,(0,1.659,.146),(.018,.012,.02))+.12*lump(M_,(.031,1.733,.126),(.013,.006,.02))-.06*lump(M_,(0,1.80,.13),(.05,.03,.05)))*face+.42*ear+.10*smooth(1.66,1.60,y)*head
        o=np.where(head,.40+(.42*lump(M_,(0,1.734,.160),(.011,.026,.022))+.26*lump(M_,(0,1.797,.135),(.045,.022,.05))+.16*lump(M_,(0,1.661,.146),(.014,.010,.02))+.14*lump(M_,(.045,1.739,.124),(.014,.008,.03))-.13*lump(M_,(.046,1.700,.105),(.020,.020,.035)))*face+.12*smooth(1.80,1.84,y)+.05*ear-.12*smooth(1.655,1.625,y),o)
        th=np.maximum(th,np.where(head,.85*rim+.55*lump(M_,(.0125,1.7195,.150),(.0065,.0060,.011))+.28*lump(M_,(.031,1.7475,.127),(.016,.0065,.02))+.22*lump(M_,(0,1.690,.150),(.024,.008,.02)),0))
    o+=.15*slow+.07*quick
    if len(V):
        d,j=cKDTree(V[:,:3]).query(p,distance_upper_bound=.010); f=np.isfinite(d); b[f]-=.38*np.exp(-(d[f]/(V[j[f],3]*1.15))**2)*np.clip((V[j[f],3]/.0021)**1.5,0,1.2)
    cl=np.zeros(len(p),np.float32); C_=np.vstack([np.c_[c,np.full(len(c),i)] for i,c in enumerate([c for n_,c in zip(B['sn'],B['sc']) if n_!='wrist'])]); d,j=cKDTree(C_[:,:3]).query(p,distance_upper_bound=.04); f=np.isfinite(d); r=d[f]-C_[j[f],3]; part=smooth(-.12,.35,noise(p[f],.055,21)+.25); cl[f]=smooth(.002,.0045,r)*smooth(.030,.012,r)*part; cl*=(1-hand)*(th<.02)
    up=lambda v:cv2.resize(s.full(v.astype(np.float32)),(size,size),interpolation=cv2.INTER_LINEAR); print('   blood %.2f..%.2f oil %.2f..%.2f'%(*np.percentile(b,(2,98)),*np.percentile(o,(2,98))),flush=True)
    return [np.clip(q,0,1) for q in (up(b)*.5+.5,up(o),.25+.75*up(np.clip(th,0,1))-.25*up(cl))]
def folds(p,x,n,B,face_lip=None):
    """creases, in metres of depth: over and under the joints of the fingers, and the three lines of the palm"""
    g=B['g']; H=hands(g); h=np.zeros(len(p),np.float32); hand,palm,nail=x[:,1],x[:,5],x[:,6]
    for e,k in SIDE:
        q=H[e]
        for f in range(1,6):
            for j,wide,deep in ((2,.0060,.00020),(3,.0045,.00014)):
                J=q['J'][f,j]; pr=q['J'][f,j-1]; nx=q['J'][f,3] if j==2 else q['T'][f]; a=norm(norm(nx-J)+norm(J-pr)); bk=q['thumb'] if f==1 else q['back']; bk=norm(bk-a*(a@bk)); lt=np.cross(a,bk); i=np.nonzero((np.abs(p-J)<.016).all(1)&(hand>.5))[0]; d=p[i]-J; u,v,w=d@a,d@lt,d@bk; m=np.linalg.norm(d,axis=1)<.0145; bb=smooth(.0,.55,n[i]@bk)*m; pp=smooth(.0,.55,-(n[i]@bk))*m; c=u+22*v*v
                for t,amp in ((-1.,.55),(-.62,.8),(-.24,1.),(.16,1.),(.54,.8),(.95,.5)): h[i]-=(deep*amp*np.exp(-((c-t*wide-.0004*np.sin(v*900+t*9))/.00042)**2)*bb).astype(np.float32)
                for t,amp in (((-.0012,1.),(.0011,.75)) if j==2 else ((0.,1.),)): h[i]-=(.00034*amp*np.exp(-((u-10*v*v-t)/.00050)**2)*pp).astype(np.float32)
            if f>1: J=q['J'][f,1]+q['along']*.017; a=norm(q['J'][f,2]-q['J'][f,1]); i=np.nonzero((np.abs(p-J)<.016).all(1)&(hand>.5))[0]; d=p[i]-J; h[i]-=(.00034*np.exp(-((d@a)/.00055)**2)*smooth(.0,.5,-(n[i]@q['back']))*(np.linalg.norm(d,axis=1)<.014)).astype(np.float32)
        # the palm: 0..1 across from the thumb side to the little finger, 0..1 up from the wrist to the fingers
        i5,i2=q['J'][5,1],q['J'][2,1]; o=q['W']; al=q['along']; ac=norm((i5-i2)-al*((i5-i2)@al)); wd=np.linalg.norm(i5-i2); ln=(q['J'][3,1]-o)@al; org=o+ac*((i2-o)@ac); i=np.nonzero((np.linalg.norm(p-(o+q['J'][3,1])/2,axis=1)<.085)&(palm>.25))[0]; d=p[i]-org; uv=np.stack([(d@ac)/wd*.074,(d@al)/ln*.092],1)
        for pts,amp in (([(1.20,.80),(.95,.80),(.62,.86),(.35,.97),(.18,1.10)],1.),([(-.16,.80),(.12,.77),(.45,.66),(.80,.52),(1.02,.42)],.9),([(-.17,.78),(.10,.70),(.30,.52),(.36,.30),(.30,.08)],1.15)):
            c=np.array(pts)*[.074,.092]; t=np.linspace(0,1,len(c)); c=np.stack([PchipInterpolator(t,c[:,m])(np.linspace(0,1,220)) for m in (0,1)],1); dd,jj=cKDTree(c).query(uv,distance_upper_bound=.004); m=np.isfinite(dd); e_=np.sin(np.pi*np.clip(jj[m]/219,.02,.98))**.5; h[i[m]]-=(.00042*amp*e_*np.exp(-(dd[m]/.00065)**2)*smooth(.25,.6,palm[i[m]])).astype(np.float32)
    # the nails lie a little apart from the skin round them
    return h
def strands(p,w,B):
    """the weave from hip to knee: long strands along the muscles, short ones across them, and broad bundles, each 0..1. w: how far inside it a point lies"""
    X,F,N=B['R'].astype(float),B['flow'].astype(float),B['N'].astype(float); sel=B['inside']>-.02; X,F,N=X[sel],F[sel],N[sel]; q=np.ascontiguousarray(p,np.float64); lo,hi=q.min(0)-.022,q.max(0)+.022; hh=.006; G=lic.grid(X,F,hh,lo,hi); C=lic.grid(X,norm(np.cross(N,F)),hh,lo,hi); L=lambda g,c,l,k,sd:norm01(lic.lic(q,g,lo,1/hh,c,l,k,sd)); return .62*L(G,.00074,.024,16,51)+.38*L(C,.00072,.0042,10,61),L(G,.0058,.10,14,71)
def dress(parts,mat,size,B,name):
    """the two sheets of one skin: masks (blood, oil, thin places and weave) and slopes; for the body a third, small one: how far the next groove is"""
    t=time.time(); body=mat=='noah_skin_body'
    if not body: paint(Face(parts),B,name)
    V=B['veins']; h=Sheet(parts,mat,size//2); im=np.zeros((size,size,4),np.uint8)
    for ch,q in zip((2,1,0),flesh(h,B,V,size,name)): im[:,:,ch]=q*255+.5
    if body: cv2.imwrite(f'{TEX}{name}_l.png',(np.clip(h.full((joints_(h.get('p'),h.get('x'),B)/REACH*.5+.5).astype(np.float32)),0,1)*255+.5).astype(np.uint8))
    im[:,:,3]=255
    del h; print('   flesh %.0f s'%(time.time()-t),flush=True); s=Sheet(parts,mat,size); print(name,'texels',len(s.i),'%.0f%%'%(100*s.ok.mean()),'tile fits %.1f times'%cover(s),flush=True); p,x,n=s.get('p'),s.get('x'),norm(s.get('n')).astype(np.float32)
    H=np.zeros(len(p),np.float32)
    d,j=cKDTree(V[:,:3]).query(p,distance_upper_bound=.009); f=np.isfinite(d); w=V[j[f],3]; lg=x[f,2]+x[f,3]; H[f]+=(.00034*np.clip((w/.0021)**2,0,1.3)*(1-.35*lg)*np.exp(-(d[f]/w)**2)).astype(np.float32)
    C_=np.vstack([dense(c) for c in B['sc']]); d,j=cKDTree(C_[:,:3]).query(p,distance_upper_bound=.016); f=np.isfinite(d); r=np.maximum(d[f]-C_[j[f],3],0); H[f]+=(-.00075*np.exp(-(r/.0017)**2)+.00022*np.exp(-((r-.0046)/.0028)**2)).astype(np.float32)
    if not body: H+=folds(p,x,n,B); H=np.where(x[:,6]>.5,H*.2,H)
    else:
        w=woven(B,p,x[:,0]+x[:,1]); on=smooth(-.0004,.0004,w).astype(np.float32); i=np.nonzero(w>-.0025)[0]; thread,bundle=strands(p[i],w[i],B); H*=1-on; H[i]+=.000060*thread*on[i]; H+=(.0013*smooth(-.0024,.0014,w)).astype(np.float32);
        for ch,q in ((2,thread),(1,bundle),(0,np.ones(len(i),np.float32))): v=im[:,:,ch][s.ok].astype(np.float32); v[i]=v[i]*(1-on[i])+q*255*on[i]; im[:,:,ch]=s.full(v+.5,np.uint8)
        print('   weave %.0f s, %d texels'%(time.time()-t,len(i)),flush=True)
    cv2.imwrite(f'{TEX}{name}_m.png',im); del im; full=s.full(H.astype(np.float32)); T=s.get('t'); T=norm(T-n*(T*n).sum(1,keepdims=True)).astype(np.float32); Bb=np.cross(n,T).astype(np.float32); gt,gb=s.across(full,T,Bb); im=np.full((size,size,3),255,np.uint8); im[:,:,2]=s.full(np.clip(.5-gt/STEEP*.5,0,1)*255+.5,np.uint8); im[:,:,1]=s.full(np.clip(.5-gb/STEEP*.5,0,1)*255+.5,np.uint8); cv2.imwrite(f'{TEX}{name}_s_n.png',im); print('   done %.0f s'%(time.time()-t),flush=True); return s
