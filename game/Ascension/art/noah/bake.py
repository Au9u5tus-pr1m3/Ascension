"""Textures: strands (fine, broad), their slope, shade, and the colour of the face. Works on covered texels only, so a 4096 sheet fits in 2 GB."""
from trim import *; import lic, mesh, time
from scipy import ndimage as ndi
TEX=os.environ.get('GAME',HERE+'/../..')+'/assets/textures/noah/'; os.makedirs(TEX,exist_ok=True)
def norm01(x,k=2.2): x=(x-x.mean())/(x.std()+1e-9); return np.clip(x/(2*k)+.5,0,1).astype(np.float32)
class Sheet:
    """one skin unrolled: for every covered texel its triangle and place in it"""
    def __init__(s,parts,mat,size):
        s.size=size; ds=[d for l in parts.values() for m,d in l if m==mat]; o=np.r_[0,np.cumsum([len(d['p']) for d in ds])]; s.f=np.vstack([d['f']+k for d,k in zip(ds,o)]).astype(np.int32); s.a={k:np.vstack([d[k] for d in ds]).astype(np.float32) for k in 'pntx'}; s.uv=np.vstack([d['uv'] for d in ds]); p=np.c_[s.uv*size,np.ones(len(s.uv))].astype(np.float32)
        z=np.zeros(size*size,np.float32); i=np.zeros(size*size,np.int32); b=np.zeros(size*size*2,np.float32); mesh._c.raster(size,size,len(s.f),np.ascontiguousarray(s.f),np.ascontiguousarray(p),0,0,z,i,b); del z; s.ok=(i>=0).reshape(size,size); s.i=i[i>=0]; s.b=b.reshape(-1,2)[i>=0]; del i,b
        s.pad=ndi.distance_transform_edt(~s.ok,return_distances=False,return_indices=True).astype(np.int16)
    def get(s,k): t=s.f[s.i]; a=s.a[k]; u,v=s.b[:,:1],s.b[:,1:]; return a[t[:,0]]*u+a[t[:,1]]*v+a[t[:,2]]*(1-u-v)
    def full(s,v,dtype=np.float32): o=np.zeros((s.size,s.size),dtype); o[s.ok]=v; return o[s.pad[0],s.pad[1]]
    def across(s,H,T,B):
        """slope of a height sheet along T and B (metres a metre), from each triangle's own unrolling"""
        P,U=s.a['p'][s.f].astype(np.float64),s.uv[s.f]*s.size; e1,e2=P[:,1]-P[:,0],P[:,2]-P[:,0]; d1,d2=U[:,1]-U[:,0],U[:,2]-U[:,0]; det=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1]; det=np.where(np.abs(det)<1e-9,1e-9,det)[:,None]; Pu=((e1*d2[:,1:2]-e2*d1[:,1:2])/det).astype(np.float32); Pv=((e2*d1[:,:1]-e1*d2[:,:1])/det).astype(np.float32)
        y,x=np.nonzero(s.ok); n=s.size-1; hu=(H[y,np.minimum(x+1,n)]-H[y,np.maximum(x-1,0)])*.5; hv=(H[np.minimum(y+1,n),x]-H[np.maximum(y-1,0),x])*.5; del y,x; pu,pv=Pu[s.i],Pv[s.i]; a,b=(pu*T).sum(1),(pu*B).sum(1); del pu; c,d=(pv*T).sum(1),(pv*B).sum(1); del pv; q=a*d-b*c; q=np.where(np.abs(q)<1e-14,1e-14,q); return (hu*d-hv*b)/q,(a*hv-c*hu)/q
class Face(Sheet):
    """the front of his head unrolled by itself, a tenth of a millimetre a texel"""
    def __init__(s,parts,size=2048):
        s.size=size; ds=[d for m,d in parts['noah_head'] if m=='noah_skin_head']; o=np.r_[0,np.cumsum([len(d['p']) for d in ds])]; f=np.vstack([d['f']+k for d,k in zip(ds,o)]).astype(np.int32); s.a={k:np.vstack([d[k] for d in ds]).astype(np.float32) for k in 'pn'}; s.uv=np.vstack([d['f2'] for d in ds]); s.f=f[(np.abs(s.uv[f][:,:,0]-.5)<.62).all(1)]; q=s.a['p']; p=np.c_[s.uv*size,1-np.hypot(q[:,0],q[:,2]-.045)].astype(np.float32)      # the outermost skin wins over what lies behind it
        z=np.zeros(size*size,np.float32); i=np.zeros(size*size,np.int32); b=np.zeros(size*size*2,np.float32); mesh._c.raster(size,size,len(s.f),np.ascontiguousarray(s.f),np.ascontiguousarray(p),0,0,z,i,b); s.ok=(i>=0).reshape(size,size); s.i=i[i>=0]; s.b=b.reshape(-1,2)[i>=0]; s.pad=ndi.distance_transform_edt(~s.ok,return_distances=False,return_indices=True).astype(np.int16)
def paint(s,B,name):
    """the colour of his face over the pearl: rose on the lips, a shadow under the brow hairs, dark lash lines, warm eye hollows. Drawn in the portrait, thrown on through its camera"""
    k=3; w,h=1122*k,1402*k; blank=lambda:np.zeros((h,w),np.float32); P=lambda pts:np.round(np.array(pts)*k*16).astype(np.int32); cam=B['cs'][0]; p=s.get('p').astype(np.float64); q=p*np.where(p[:,:1]>0,mesh_mirror,1.); px,_=proj(cam,q); px=(px*k).astype(np.float32); at=lambda im:ndi.map_coordinates(im,[px[:,1],px[:,0]],order=1,mode='constant')
    face=(p[:,1]>1.62)&(p[:,2]>.075); near=lambda y0,y1:np.where(face,np.clip(np.minimum(p[:,1]-y0,y1-p[:,1])/.003,0,1),0)[:,None]; col=np.ones((len(p),3),np.float32)
    # own: how far a colour is its own (hair) and not a shade on the skin (0). The tints were mixed on a white ground and he is no longer white
    def lay(m,tint,a=1.,own=.4): nonlocal col; m=np.clip(m,0,1)[:,None]*a; col=col*(1-m)+col*np.minimum(np.array(tint,np.float32)/GROUND**own,1)*m
    lip=blank(); cv2.fillPoly(lip,[P(LIPS)],1.,shift=4); lip=cv2.GaussianBlur(lip,(0,0),1.9*k); up=blank(); cv2.fillPoly(up,[P(LIPLINE+[(670,560),(528,560)])],1.,shift=4); up=cv2.GaussianBlur(up,(0,0),.8*k); L_=at(lip)*near(1.655,1.712)[:,0]; U_=at(up); lay(L_*U_,(.62,.415,.385),own=.8); lay(L_*(1-U_),(.88,.62,.64),own=.8); ln=blank(); cv2.polylines(ln,[P(LIPLINE)],False,1.,int(1.6*k),shift=4); ln=cv2.GaussianBlur(ln,(0,0),1.1*k); ln*=np.interp(np.arange(w)/k,[537,566],[0,1]).astype(np.float32)[None]; lay(at(ln)*1.5*near(1.655,1.712)[:,0],(.36,.22,.19),own=.8)
    # the brows: soft shade first, then every hair drawn as a stroke, so they stay soft from near and far
    br=np.array(BROW,float); u=np.linspace(0,1,120); t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(br,axis=0),axis=1))]; t/=t[-1]; from scipy.interpolate import PchipInterpolator as PI_; bx,by=PI_(t,br[:,0])(u),PI_(t,br[:,1])(u); tx,ty=np.gradient(bx),np.gradient(by); tl=np.hypot(tx,ty); tx/=tl; ty/=tl; wd=np.interp(u,[0,.10,.40,.75,.93,1],[6.8,10.2,10.6,8.4,4.2,.9]); b=blank()
    for x,y,r in zip(bx,by,wd): cv2.circle(b,(int(x*k),int(y*k)),int(r*.60*k),1.,-1)
    b=cv2.GaussianBlur(b,(0,0),3.2*k)*np.float32(.80); hs=np.zeros((h,w),np.uint8); hl=hs.copy(); rng=np.random.default_rng(7)
    for n_ in range(5200):
        a=rng.beta(1.05,1.2); n=int(a*119); v=rng.uniform(-1,1); v=np.sign(v)*abs(v)**.80*1.06; x,y=bx[n]+ty[n]*v*wd[n],by[n]-tx[n]*v*wd[n]; rise=np.interp(a,[0,.10,.3,.6,1],[1.25,.85,.50,.22,.02])-.35*v*np.interp(a,[0,.4,1],[.4,1,1])+rng.normal(0,.09); L=rng.uniform(17,30)*np.interp(a,[0,.15,1],[.65,1,.7]); h=np.linspace(0,1,7); g=rise*(1-.65*h); dx=np.cumsum(np.cos(g)*tx[n]+np.sin(g)*ty[n])*L/7; dy=np.cumsum(np.cos(g)*ty[n]-np.sin(g)*tx[n])*L/7
        cv2.polylines(hs if n_<4100 else hl,[P(np.stack([x+dx,y+dy],1))],False,float(255*rng.uniform(.35,1.)*np.interp(a,[0,.08,.9,1],[.45,1,1,.6])),2 if rng.random()<.6 else 1,cv2.LINE_AA,shift=4)
    b=1-(1-np.clip(b,0,1))*(1-cv2.GaussianBlur(hs.astype(np.float32)/255,(0,0),.30*k)*.85); b*=np.interp(np.arange(w)/k,[543,599],[1,.20]).astype(np.float32)[None]; lay(at(b)*near(1.735,1.80)[:,0],(.150,.115,.090),.92,1.); lay(at(cv2.GaussianBlur(hl.astype(np.float32)/255,(0,0),.30*k))*at(b)*near(1.735,1.80)[:,0],(.33,.26,.21),.75,1.)
    # the eyes: measured from the lid margins, so it goes along when the lids move. Distances in millimetres
    for sd,(ce,mg) in zip((1,-1),B['lids']):
        M_=(B['Y'][mg]-ce)*[sd,1,1]*1e3; a_,b_=M_[np.argmin(M_[:,0])],M_[np.argmax(M_[:,0])]; mid=lambda x:np.interp(x,[a_[0],b_[0]],[a_[1],b_[1]]); up_=M_[M_[:,1]>=mid(M_[:,0])]; lo_=M_[M_[:,1]<=mid(M_[:,0])]; up_=up_[np.argsort(up_[:,0])]; lo_=lo_[np.argsort(lo_[:,0])]
        i=np.nonzero(np.linalg.norm(p-ce,axis=1)<.045)[0]; d=(p[i]-ce)*[sd,1,1]*1e3; f=d[:,2]>-6; i,d=i[f],d[f]; x,y=d[:,0],d[:,1]; g=lambda q,r:np.exp(-(q/r)**2); S_=lambda a,b,q:smooth(a,b,q); m=np.zeros(len(p),np.float32); c_=lambda P_:P_[:,0:2][np.r_[0,np.nonzero(np.diff(P_[:,0])>.05)[0]+1]]
        # how far each point lies from the lid margin, all the way round, and whether it belongs to the upper or the lower lid: so nothing ends in a straight edge
        xs=np.linspace(a_[0],b_[0],400); U_,D_=c_(up_),c_(lo_); lu,ll=np.interp(xs,U_[:,0],U_[:,1]),np.interp(xs,D_[:,0],D_[:,1]); lu,ll=[ndi.gaussian_filter1d(l,14,mode='nearest') for l in (lu,ll)]; yu,yl=np.interp(x,xs,lu),np.interp(x,xs,ll); inn=(x>a_[0])&(x<b_[0])&(y<yu)&(y>yl); D=cKDTree(np.r_[np.c_[xs,lu],np.c_[xs,ll]]).query(np.c_[x,y])[0]; D[inn]=0
        U=S_(-1.6,1.6,y-mid(x)-np.clip(x-b_[0],0,8)*.12); mx=S_(a_[0]-1,a_[0]+6,x); W_=S_(a_[0]-7,a_[0]+2,x)
        def put(q,tint,a=1.,own=.5): m[:]=0; m[i]=np.clip(q,0,1); lay(m,tint,a,own)
        put(S_(13,2,D)*U*W_,(.80,.70,.635)); put(S_(7.0,2.0,D)*U*W_*S_(b_[0]+8,b_[0]-1,x),(.68,.575,.51)); put(g(D-6.4,.8)*U*mx*S_(b_[0]+4,b_[0]-3,x),(.64,.52,.45))
        put(S_(11,1,D)*(1-U)*W_,(.70,.565,.50)); put(g(D-1.6,.7)*(1-U)*mx,(.50,.38,.33),.8); put((D<.7)*(1-U)*(y<mid(x))*mx,(1.,.80,.755))
        put(g(np.maximum(D-.28,0),.42)*U*S_(a_[0]-.5,a_[0]+4,x)*S_(b_[0]+6,b_[0]+1,x),(.070,.047,.037),.97,1.); put(g(np.hypot(x-a_[0]-.2,y-a_[1]),3.4),(.42,.27,.23)); put(g(np.hypot((x-b_[0]-1.2)/1.7,y-b_[1]-.5),2.4),(.45,.34,.29))
    # the hollows of the face, faint: under the cheekbone, beside the nose, under the lip and the chin
    ax=np.abs(p[:,0]); h=lambda x,y,z,rx,ry,rz:np.exp(-((ax-x)/rx)**2-((p[:,1]-y)/ry)**2-((p[:,2]-z)/rz)**2); lay(h(.050,1.692,.090,.017,.019,.035),(.955,.93,.91)); lay(h(.0150,1.724,.143,.0055,.022,.024),(.92,.875,.85)); lay(h(.0,1.6755,.146,.015,.0036,.02),(.88,.82,.79)); lay(h(.031,1.752,.128,.007,.012,.02)*0,(1,1,1))
    # and all of it fades before the sheet ends, or its edge would show as a line on his cheek
    fu=np.arctan2(p[:,0],p[:,2]-.045)*.105/.22+.5; fv=(1.835-p[:,1])/.22; edge_=(smooth(.01,.13,fu)*smooth(.99,.87,fu)*smooth(.0,.06,fv)*smooth(1.,.94,fv)).astype(np.float32)[:,None]; col=1-(1-col)*edge_
    im=np.zeros((s.size,s.size,3),np.uint8)
    for ch in range(3): im[:,:,2-ch]=s.full(np.clip(col[:,ch],0,1)**(1/2.2)*255+.5,np.uint8)
    im[:6]=im[-6:]=255; im[:,:6]=im[:,-6:]=255; cv2.imwrite(f'{TEX}{name}_c.png',im); print('   painted',flush=True)      # white all round: everything that is not his face reads the border
mesh_mirror=np.array([-1.,1,1]); GROUND=np.array([1.20,1.05,.96],np.float32)
STEEP=.4      # the steepest slope the slope sheet can hold
class Norm:
    """brings a layer to 0..1 about its own middle, and remembers how, so that the sheet next door can do exactly the same"""
    def __init__(s,use=None): s.d=dict(use.d) if use else {}; s.fixed=use is not None
    def __call__(s,n,x,k=2.2):
        if not s.fixed: s.d[n]=(float(x.mean()),float(x.std())+1e-9)
        m,v=s.d[n]; return np.clip((x-m)/(v*2*k)+.5,0,1).astype(np.float32)
SMALL=((.0110,.036),(.0048,.027),(.0060,.070),(.013,.050)); LARGE=((.0250,.150),(.0105,.070),(.0160,.17),(.030,.140)); FINE=((.00034,.0100),(.00085,.024)); COARSE=((.00075,.014),(.00170,.036))
def threads(o,n): return n('f',n('f0',o[0])+n('f1',o[1]))
def patches(o,T,n): return n('b',o[0]),n('u',o[1]),sum((n(f't{i}',.60*n(f'c{i}',o[2+2*i])+.40*n(f'd{i}',o[3+2*i]),1.9)-.5)*T[:,i] for i in range(3))
tlay=lambda t:[(*t[0],16,51),(*t[1],16,58)]
play=lambda t:[(*t[2],14,65),(*t[3],12,91)]+[x for i in range(3) for x in ((*t[0],12,77+i),(*t[1],12,87+i))]
def skin(parts,mat,size,B,name,tag=''):
    """four sheets in one picture: threads, broad bands, colour, and how far the fibres tip up or down along the strand. And the slopes of threads and bands."""
    t=time.time(); s=Sheet(parts,mat,size); h=Sheet(parts,mat,size//2); body=mat=='noah_skin_body'; R,Fl,g,W=B['R'],B['flow'],B['g'],B['W']; print(name,'texels',len(s.i),'%.0f%%'%(100*s.ok.mean()),flush=True)
    if not body: paint(Face(parts),B,name)
    hand=sum(W[:,i] for i,n in enumerate(g.n) if n[0]=='f' and n[1].isdigit() or n.startswith(('hand','meta'))); arm=hand+sum(W[:,i] for i,n in enumerate(g.n) if n.startswith(('arm','fore'))); wrist=lambda p:np.minimum(*[np.linalg.norm(p-g.P[g.i['hand'+e]],axis=1) for e in ('.L','.R')])
    def draw(x,X,Y_,mine,hh,layers):
        lo,hi=x.min(0)-.022,x.max(0)+.022; sel=mine&((X>lo-.02)&(X<hi+.02)).all(1); Gd=lic.grid(X[sel],Y_[sel],hh,lo,hi); return [lic.lic(x,Gd,lo,1/hh,c,L,K,sd) for c,L,K,sd in layers]
    side=lambda q,k:q[:,0]>0 if k==1 else q[:,0]<=0
    def run(sh,layers):
        """draws strands on every texel: skull, trunk, arms and legs as he stands, the hands with their fingers spread. Each piece has its own lattice, so an arm never leads the strands of the ribs beside it"""
        p=sh.get('p').astype(np.float64); q=sh.get('q').astype(np.float64); out=np.zeros((len(layers),len(p)),np.float32); a=arm[cKDTree(R).query(p,workers=-1)[1]] if body else None
        for k in range(3):
            m=((a<.5) if k==0 else (a>=.5)&side(p,k)) if body else ((p[:,1]>1.45) if k==0 else (p[:,1]<=1.45)&side(p,k))
            if not m.any(): continue
            if body: r=draw(q[m],B['down'],B['down_f'],(arm<.8) if k==0 else (arm>.2)&side(R,k),.0060,layers)
            elif k==0: r=draw(q[m],B['down'],B['down_f'],(R[:,1]>1.40)&(arm<.5),.0030,layers)
            else: r=draw(p[m],R,Fl,(arm>.5)&(R[:,1]<1.30)&side(R,k),.0030,layers)
            for n in range(len(layers)): out[n][m]=r[n]
        return out,p
    def cuff(sh,p,layers):
        """the last of the forearm and the throat once more, exactly as the sheet of head and hands draws them: so the strands run on where the two sheets meet"""
        d=np.where(p[:,1]>1.45,np.maximum(1.625-p[:,1],0)*.6+.035,wrist(p)); near=np.nonzero(d<.10)[0]; out=np.zeros((len(layers),len(near)),np.float32); x=p[near]; m=x[:,1]>1.45
        if m.any():
            for n,v in enumerate(draw(sh.get('q')[near][m].astype(np.float64),B['down'],B['down_f'],(R[:,1]>1.40)&(arm<.5),.0030,layers)): out[n][m]=v
        for k in (1,2):
            m=side(x,k)&(x[:,1]<=1.45)
            if m.any():
                for n,v in enumerate(draw(x[m],R,Fl,(arm>.5)&(R[:,1]<1.30)&side(R,k),.0030,layers)): out[n][m]=v
        return near,out,(1-smooth(.040,.095,d[near])).astype(np.float32)
    n_=Norm(); o,p=run(s,tlay(COARSE if body else FINE)); f=threads(o,n_); del o; amp=np.float32(.00002 if body else .000010)
    if body: near,o,ww=cuff(s,p,tlay(FINE)); f[near]=f[near]*(1-ww)+threads(o,Norm(B['norm']))*ww; amp=np.full(len(f),amp,np.float32); amp[near]=.00002*(1-ww)+.000010*ww; del o
    else: calm=lambda q:(smooth(1.22,.74,np.hypot(q[:,0]/.062,(q[:,1]-1.704)/.062))*smooth(.030,.060,q[:,2])).astype(np.float32); f=.5+(f-.5)*(1-.72*calm(p))
    del p; print('   threads %.0f s'%(time.time()-t),flush=True)
    o,ph=run(h,play(SMALL)); Tr,Td=[norm(h.get(k)).astype(np.float32) for k in 'ts']; e_=h.get('e')[:,0]; b,u,tip=patches(o,Td if body else np.where(ph[:,1:2]<1.45,Tr,Td),n_)
    if body:
        n2=Norm(); o,_=run(h,play(LARGE)); w=smooth(1.47,1.60,ph[:,1]).astype(np.float32); b,u,tip=[x*w+y*(1-w) for x,y in zip((b,u,tip),patches(o,Td,n2))]
        near,o,ww=cuff(h,ph,play(SMALL)); b_,u_,t_=patches(o,np.where(ph[near][:,1:2]>1.45,Td[near],Tr[near]),Norm(B['norm'])); b[near],u[near],tip[near]=[x[near]*(1-ww)+y*ww for x,y in ((b,b_),(u,u_),(tip,t_))]
    else: B['norm']=n_
    del o; tip=tip*e_
    # his face is calm: the glitter lies on skull, neck and body, and never runs together at the bridge of the nose
    if not body:
        tip*=1-.80*calm(ph); b0=b.copy(); ear=smooth(.066,.076,np.abs(ph[:,0]))*smooth(1.675,1.695,ph[:,1])*smooth(1.815,1.795,ph[:,1])*smooth(-.055,-.035,ph[:,2])*smooth(.05,.03,ph[:,2]); b*=((1-.985*smooth(1.22,.74,np.hypot(ph[:,0]/.062,(ph[:,1]-1.704)/.062))*smooth(.030,.060,ph[:,2]))**(1/3)*(1-.45*ear)*(1-.8*np.exp(-((ph[:,0]/.026)**2+((ph[:,1]-1.772)/.024)**2))*(ph[:,2]>.09))).astype(np.float32)
        # but where the picture has a breath of light on it, it stays: along the ridge of the nose, on both cheekbones, over the brows and in two spots on the chin
        ax=np.abs(ph[:,0]); g_=lambda x,y,z,rx,ry,rz:np.exp(-((ax-x)/rx)**2-((ph[:,1]-y)/ry)**2-((ph[:,2]-z)/rz)**2); isle=np.maximum.reduce([.80*g_(0,1.733,.162,.0042,.016,.03),.72*g_(.0440,1.7415,.127,.011,.0065,.03),.58*g_(.0068,1.6660,.144,.0056,.0062,.03),.70*g_(.0165,1.7745,.1456,.006,.007,.03)]).astype(np.float32); b=np.maximum(b,isle*(.55+.75*b0))
    up=lambda v:cv2.resize(h.full(v),(size,size),interpolation=cv2.INTER_LINEAR); print('   bands %.0f s'%(time.time()-t),flush=True)
    im=np.zeros((size,size,4),np.uint8); H=up(b); im[:,:,1]=np.clip(H,0,1)*255+.5; im[:,:,0]=np.clip(up(u),0,1)*255+.5; im[:,:,3]=np.clip(.5+up(tip)*.8,0,1)*255+.5; im[:,:,2]=s.full(f)*255+.5; cv2.imwrite(f'{TEX}{name}_m.png',im); del im
    H=H*.0003+s.full(f*amp); N=norm(s.get('n')).astype(np.float32); T=s.get('t'); T=norm(T-N*(T*N).sum(1,keepdims=True)).astype(np.float32); Bb=np.cross(N,T).astype(np.float32); del N; gt,gb=s.across(H,T,Bb); print('   slope across, typical %.3f, along %.3f'%(np.median(np.abs(gb)),np.median(np.abs(gt))))
    im=np.full((size,size,3),255,np.uint8); im[:,:,2]=s.full(np.clip(.5-gt/STEEP*.5,0,1)*255+.5,np.uint8); im[:,:,1]=s.full(np.clip(.5-gb/STEEP*.5,0,1)*255+.5,np.uint8); cv2.imwrite(f'{TEX}{name}_s_n.png',im); print('   done %.0f s'%(time.time()-t),flush=True); return s
