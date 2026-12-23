"""fit.py: his bones and his outline from Praj's picture. Writes art2/noah/fit.npz: the body in the pose he is built in, and his joints"""
import sys,pickle,time; sys.path.insert(0,'/home/claude/look/noah/art2/noah')
from picture import *; from scipy import ndimage as ndi
O3='/home/claude/look/noah/p3/'; t0=time.time(); Y,Qn,cs,info,g=man0(); W=g.W/np.maximum(g.W.sum(1,keepdims=True),1e-9); used=np.unique(Qn); q=stance(g); G_,O=g.fk(q); M_,t=carry(g,q,W); V=there(M_,t,Y); lo=V[used,1].min(); O=O-[0,lo,0]; V[:,1]-=lo
near=lambda p:used[np.argmin(((Y[used]-p)**2).sum(1))]; fr_=used[(np.abs(Y[used,0])<.004)&(Y[used,1]>1.695)&(Y[used,1]<1.745)]; tip=fr_[np.argmax(Y[fr_,2])]; eye,nose,chin=V[near((.031,1.7475,.127))],V[tip],V[near((0,1.650,.146))]; top=V[used,1].max(); print('mine in px: top %.0f eye %.0f nose tip %.0f (side %.0f) chin %.0f'%(833-top/PX,833-eye[1]/PX,833-nose[1]/PX,701-nose[2]/PX,833-chin[1]/PX))
px=lambda fx,sx,y:np.array([(fx-308.2)*PX,(833-y)*PX,(701-sx)*PX]); O2=O.copy(); I=g.i
# the joints of the picture: front, side, height, in its own pixels
J={'leg1':(351,702,372),'shin1':(363,707,567),'foot':(374,716,789),'arm1':(402,703,181),'fore1':(446,715,288),'hand':(491,669,395),'clav':(322,697,159)}
SC=1.075; shift=np.array([0,(833-61.5)*PX-eye[1],(701-633.5)*PX-(eye[2]+(nose[2]-eye[2])*SC)]); print('nose tip was at height %.3f in the building pose'%Y[tip,1]); ys=[(O[I['hips']][1],None),]
hy=lambda n:O[I[n]][1]; a_=np.array([[833-O[I['leg1.L']][1]/PX,372],[833-O[I['arm1.L']][1]/PX,181]]); neckb=833-hy('neck1')/PX
f=lambda y:np.interp(833-y/PX,[-10,62,neckb,a_[1,0],a_[0,0],600],[62+(-10-62)+shift[1]/-PX,62+shift[1]/-PX,neckb+shift[1]/-PX,181,372,600])     # heights of trunk and head
for i,n in enumerate(g.n):
    b,e=(n.split('.')+[''])[:2]
    if not e or b in('lidU','lidD'): y=(833-f(O[i][1]))*PX; k=smooth(1.50,1.66,O[i][1]); O2[i]=[O[i][0],y if not(b.startswith('lid') or b in('head','jaw')) else O[i][1]+shift[1],O[i][2]+shift[2]*k]
for e,k in (('.L',1),('.R',-1)):
    P=lambda n:px(*J[n])*[k,1,1]
    for n in J: O2[I[n+e]]=P(n)
    lerp=lambda n,a,b:O2[I[a+e]]+(O2[I[b+e]]-O2[I[a+e]])*np.linalg.norm(O[I[n+e]]-O[I[a+e]])/np.linalg.norm(O[I[b+e]]-O[I[a+e]])
    O2[I['delt'+e]]=O2[I['arm1'+e]]+(O[I['delt'+e]]-O[I['arm1'+e]])*[.95,1,1]; O2[I['arm2'+e]]=lerp('arm2','arm1','fore1'); O2[I['fore2'+e]]=lerp('fore2','fore1','hand'); O2[I['leg2'+e]]=lerp('leg2','leg1','shin1'); O2[I['shin2'+e]]=lerp('shin2','shin1','foot'); O2[I['hip'+e]]=O2[I['leg1'+e]]+(O[I['hip'+e]]-O[I['leg1'+e]])
    for i,n in enumerate(g.n):
        if n.endswith(e) and (n.startswith('meta') or n[0]=='f' and n[1].isdigit()): O2[i]=O2[I['hand'+e]]+(O[i]-O[I['hand'+e]])*1.05
        if n.endswith(e) and n.startswith('toe'): O2[i]=O2[I['foot'+e]]+(O[i]-O[I['foot'+e]])*[1,1,1.0]
# stretch along every bone that got longer or shorter, and set the points on the new joints
end={}
for i,p in enumerate(g.par):
    if p>=0 and np.linalg.norm(O[i]-O[p])>.03 and abs(norm(O[i]-O[p])@G_[p][:,1])>.8: end.setdefault(p,i)
V1=np.zeros_like(V); tail2=np.zeros_like(O)
for b in range(len(g.n)):
    c=end.get(b); s=np.linalg.norm(O2[c]-O2[b])/np.linalg.norm(O[c]-O[b]) if c is not None else 1.; s=float(np.clip(s,.75,1.25)); A=G_[b]@np.diag([1,s,1])@g.R[b].T; w=W[:,b]; m=w>0; V1[m]+=w[m,None]*((Y[m]-g.P[b])@A.T+O2[b]); tail2[b]=A@(g.tail[b]-g.P[b])+O2[b]
    if abs(s-1)>.02: print('  %s x%.2f'%(g.n[b],s),end='')
print()
headw=np.clip(sum(W[:,i] for i,n in enumerate(g.n) if n in('head','jaw') or n.startswith('lid')),0,1); e0=np.array([0,eye[1]+shift[1],eye[2]+shift[2]]); V1+=(SC-1)*(V1-e0)*headw[:,None]
nt=V1[tip].copy(); wn=np.exp(-(((V1-nt)/np.array([.016,.014,.020]))**2).sum(1)); V1[:,2]-=.0048*wn; V1[:,1]+=.0012*wn      # a short nose
# the ears: as in the picture, close to the head, larger, and three centimetres further back; the corner of the jaw goes along
for k,ring,inner in ((1,np.array(R1),inL),(-1,mir[np.array(R1)],inR)):
    c0=V1[ring].mean(0); want=np.array([k*.074,(833-67.5)*PX,(701-698.5)*PX]); mv=(want-c0)*[0,1,1]; d=(V1-c0)/np.array([.060,.070,.052]); fall=np.exp(-(d**2).sum(1)**1.2)*(V1[:,0]*k>0)*smooth(.090,.050,V1[:,2]); V1+=mv*fall[:,None]
    ids=np.r_[ring,inner]; c0=V1[ring].mean(0); f0=V1[ring][np.argsort(-V1[ring][:,2])[:5]].mean(0); w_=np.r_[np.full(len(ring),.25),np.ones(len(inner))][:,None]; th=np.radians(21*k); Ry=np.array([[np.cos(th),0,np.sin(th)],[0,1,0],[-np.sin(th),0,np.cos(th)]]); p_=V1[ids]; q_=(p_-f0)@Ry.T+f0; q_=(q_-c0)*[1.02,1.17,1.14]+c0; V1[ids]=p_*(1-w_)+q_*w_
S1,q1=catmull(len(Y),Qn); S2,q2=catmull(S1.shape[0],q1); S=(S2@S1).tocsr();
# the old fold under the chest and the old creases of the belly go: the picture says where they run
trunk_=sum(W[:,g.i[n]] for n in('hips','spine1','spine2','spine3','chest')); As=adjacency(len(Y),Qn); cm=np.clip(trunk_*1.2,0,1)*smooth(1.12,1.20,V1[:,1])*smooth(1.475,1.43,V1[:,1])*smooth(.0,.05,V1[:,2])*(np.abs(V1[:,0])<.24)
for _ in range(45): V1+=(.6*cm)[:,None]*((As@V1)-V1)
ST=S.T.tocsr(); T2=tris(q2); part=np.asarray(S@W); limb=lambda f:sum(part[:,i] for i,n in enumerate(g.n) if f(n)); armS={e:limb(lambda n:n.endswith(e) and (n.startswith(('arm','fore','hand','meta','delt')) or n[0]=='f' and n[1].isdigit())) for e in('.L','.R')}
# the outlines wanted, on one canvas: 0.7536 mm a pixel, x -0.62..0.62, height -0.02..1.90
mm=PX/3; CW,CH=int(1.24/mm),int(1.92/mm); cx,cy=CW/2,1.90/mm
# where the picture is as dark as its ground: under the arms and between the thighs, filled by hand
DARK={'F':[[(280,380),(330,380),(319,408),(312,413),(305,413),(298,408)],[(311,411),(313,440),(321,480),(327,522),(345,522),(345,400),(318,400)],[(306,411),(304,440),(298,480),(293,522),(275,522),(275,400),(299,400)],[(224,196),(233,196),(240,235),(240,262),(232,250),(226,228)],[(397,196),(388,196),(381,235),(381,262),(389,250),(395,228)]],'L':[[(642,99),(645,108),(655,111),(667,108.5),(671,116),(692,116),(692,94),(660,94)]],'R':[[(2208-x,y) for x,y in ((642,99),(645,108),(655,111),(667,108.5),(671,116),(692,116),(692,94),(660,94))]],'B':[[(1095,380),(1142,380),(1128,404),(1121,412),(1117,412),(1109,404)],[(1121,411),(1123,440),(1128,480),(1131,512),(1150,512),(1150,400),(1128,400)],[(1117,411),(1116,440),(1111,480),(1108,512),(1090,512),(1090,400),(1110,400)],[(1034,196),(1042,196),(1046,240),(1038,226)],[(1206,196),(1198,196),(1194,240),(1202,226)]]}
def canvas(v):
    n,x0,r,o=VIEW[v]; m=(cv2.imread(REF+n+'_mask.png',0)>127).astype(np.uint8); u,w=spot(v,x0,FLOOR)
    for poly in DARK.get(v,()): cv2.fillPoly(m,[np.array([spot(v,*p) for p in poly]).round().astype(np.int32)],1)
    return cv2.warpAffine(m,np.float32([[1,0,cx-u],[0,1,cy-w]]),(CW,CH),flags=cv2.INTER_NEAREST)
    n=0; return cv2.warpAffine(m,np.float32([[1,0,cx-u],[0,1,cy-w]]),(CW,CH),flags=cv2.INTER_NEAREST)
F_,B_,L_,R_=[canvas(v) for v in 'FBLR']; fb=np.maximum(F_,B_); lr=np.maximum(L_,R_[:,::-1]); hole=lambda m:cv2.morphologyEx(m,cv2.MORPH_CLOSE,cv2.getStructuringElement(2,(15,15))); fb,lr=hole(fb),hole(lr); am=np.zeros((CH,CW),np.uint8); cv2.fillPoly(am,[np.array([(cx+(x-701)*3,cy-(FLOOR-y)*3) for x,y in ARM]).round().astype(np.int32)],1)
sdf=lambda m:cv2.GaussianBlur((ndi.distance_transform_edt(m==0)-ndi.distance_transform_edt(m)).astype(np.float32),(0,0),2.); sy=lambda q:.5*(q+q[:,::-1]); D_={'fb':sy(sdf(fb)),'lr':sdf(lr),'arm':sdf(am)}
from mesh import _c
def edge(P,F,r,o,d):
    """the outline of these faces in one view, where it is and how far it has to go (m, outwards) to lie on the one wanted"""
    p=np.stack([cx+(P@r)/mm,cy-P[:,1]/mm,5-(P@o)],1).astype(np.float32); z=np.zeros(CW*CH,np.float32); i=np.full(CW*CH,-1,np.int32); b=np.zeros(CW*CH*2,np.float32); _c.raster(CW,CH,len(F),np.ascontiguousarray(F.astype(np.int32)),np.ascontiguousarray(p),0,0,z,i,b); i=i.reshape(CH,CW); m=(i>=0).astype(np.uint8); g_=cv2.GaussianBlur(m.astype(np.float32),(0,0),5); gx,gy=cv2.Sobel(g_,cv2.CV_32F,1,0),cv2.Sobel(g_,cv2.CV_32F,0,1); e=(m>0)&(cv2.erode(m,np.ones((3,3),np.uint8))==0); yy,xx=np.nonzero(e); n=-np.stack([gx[yy,xx],gy[yy,xx]],1); n/=np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9); far=D_[d][yy,xx]*mm; return i[yy,xx],n,-far
A0=adjacency(len(Y),Qn); keep=np.zeros(len(Y)); 
# his face stays: nothing in front of the ears and above the throat moves by itself
yy_,zz_=V1[:,1],V1[:,2]; noseV=V1[tip]; face=smooth(noseV[2]-.125,noseV[2]-.080,zz_)*smooth(noseV[1]-.125,noseV[1]-.090,yy_)*(np.abs(V1[:,0])<.11)*(1-smooth(eye[1]+shift[1]+.040,eye[1]+shift[1]+.085,yy_)); lug=np.exp(-((np.abs(V1[:,0])-.078)/.022)**2-((V1[:,1]-1.742)/.045)**2-((V1[:,2]-.005)/.05)**2); face=np.maximum(face,np.clip(lug*1.6,0,1))
P0=V1.copy(); wrist={e:np.linalg.norm(V1-O2[I['hand'+e]],axis=1) for e in('.L','.R')}; handv=sum(W[:,i] for i,n in enumerate(g.n) if n.startswith(('hand','meta')) or n[0]=='f' and n[1].isdigit()); fingv=sum(W[:,i] for i,n in enumerate(g.n) if n[0]=='f' and n[1].isdigit()); footv=sum(W[:,i] for i,n in enumerate(g.n) if n.startswith(('foot','toe')))
toev=sum(W[:,i] for i,n in enumerate(g.n) if n.startswith('toe')); headv=smooth(1.605,1.665,V1[:,1]); lug=np.exp(-((np.abs(V1[:,0])-.080)/.024)**2-((V1[:,1]-1.744)/.036)**4-((V1[:,2]-.005)/.055)**2); jl=V1[:,1]+.10*V1[:,2]-(eye[1]+shift[1]-(1.7475-1.628)*SC); face=smooth(-.012,.014,jl)*smooth(-.030,.022,V1[:,2])*(1-smooth(eye[1]+shift[1]+.055,eye[1]+shift[1]+.100,V1[:,1])); still=np.clip(face+np.clip(handv*1.15,0,1)+np.clip(toev*2,0,1)+.6*footv,0,1)
for _ in range(6): still=np.maximum(still,.5*still+.5*(A0@still))
stillS=np.asarray(S@still); headS=np.asarray(S@headv); lugS=np.asarray(S@lug)
Fa={e:T2[armS[e][T2].min(1)>.35] for e in armS}
for it in range(30):
    Pf=S@P0; num=np.zeros((len(Pf),3)); den=np.zeros(len(Pf)); err=[]
    def add(F,r,o,d,ok=None,w=1.,lim=.75):
        i,n,far=edge(Pf,F,r,o,d); v=F[i]; m=np.abs(far)<.075
        if ok is not None: m&=ok[v].min(1)>lim
        i,n,far,v=i[m],n[m],far[m],v[m]; err.append(np.abs(far).mean()*1e3 if len(far) else 0); vec=(n[:,:1]*r[None]+n[:,1:2]*np.array([[0,-1.,0]]))*far[:,None]
        for c in range(3): np.add.at(num,v[:,c],vec*w); np.add.at(den,v[:,c],w)
    x_=np.array([1.,0,0]); z_=np.array([0,0,1.]); free=1-stillS; hy_=Pf[:,1]; nohead=free*np.where((hy_>1.706)&(hy_<1.776),0.,1.)*np.where((hy_>1.60)&(Pf[:,2]>.055),0.,1.)*(1-np.clip(lugS*1.5,0,1)); free=free*(1-np.clip(lugS*1.2,0,1)); add(T2,-x_,z_,'fb',nohead,lim=.55); add(T2,x_,-z_,'fb',nohead,lim=.55); add(T2,-z_,x_,'lr',free,lim=.45)
    add(Fa['.L'],-z_,x_,'arm',np.minimum(armS['.L'],free)); add(Fa['.R'],-z_,-x_,'arm',np.minimum(armS['.R'],free))
    nb=ST@num; db=ST@den; a,b=nb.copy(),db.copy()[:,None]; its=(60 if it<12 else 18)
    for _ in range(its): a=.35*a+.65*(A0@a); b=.35*b+.65*(A0@b)
    U=a/np.maximum(b,db.max()*2e-7); U*=smooth(0,db.max()*2e-6,b)*(1-still)[:,None]; P0=P0+U*.85
    if it in(0,6,12,20,29): print('round %d: off by mm front/back %.1f side %.1f arm %.1f  (%.0f s)'%(it,(err[0]+err[1])/2,err[2],(err[3]+err[4])/2,time.time()-t0),flush=True)
# the ears last, when the head round them lies where it should: as tall and as far out as in the picture
for k,ring,inner in ((1,np.array(R1),inL),(-1,mir[np.array(R1)],inR)):
    p_=P0[inner]; lo_,hi_=p_.min(0),p_.max(0); out_=np.abs(p_[:,0]).max(); q_=p_.copy(); q_[:,1]=(833-67.3)*PX+(p_[:,1]-(lo_[1]+hi_[1])/2)*(30.5*PX/(hi_[1]-lo_[1])); q_[:,2]=(701-698.)*PX+(p_[:,2]-(lo_[2]+hi_[2])/2)*(19.5*PX/(hi_[2]-lo_[2])); q_[:,0]=p_[:,0]+k*(.0815-out_); c_=P0[ring]; w_=np.clip(np.min(np.linalg.norm(p_[:,None]-c_[None],axis=2),1)/.010,.35,1)[:,None]; P0[inner]=p_*(1-w_)+q_*w_; P0[ring]+=.4*(q_-p_).mean(0)
# the knots of the base mesh where a man has nipples: the skin closes over them
nip0=int(np.load(HERE+'/data.npz')['nip'])
for ni in (nip0,int(mir[nip0])):
    dn_=np.linalg.norm(P0-P0[ni],axis=1); w_=smooth(.034,.018,dn_)*np.clip(trunk_*1.5,0,1)
    for _ in range(260): P0+=(.75*w_)[:,None]*((As@P0)-P0)
# left and right alike
P0=.5*(P0+P0[mir[:len(P0)]]*[-1,1,1])
# back into the pose he is built in, on his new bones
g2P=np.zeros_like(O2)
for i,p in enumerate(g.par): g2P[i]=g.P[i] if p<0 else g2P[p]+g.R[p]@(G_[p].T@(O2[i]-O2[p]))
M2=np.zeros((len(Y),3,3)); t2=np.zeros((len(Y),3)); tail3=np.zeros_like(O2)
for b in range(len(g.n)):
    A=G_[b]@g.R[b].T; w=W[:,b]; m=w>0; M2[m]+=w[m,None,None]*A; t2[m]+=w[m,None]*(O2[b]-A@g2P[b]); tail3[b]=g2P[b]+A.T@(tail2[b]-O2[b])
bare=W.sum(1)<.5; M2[bare]=np.eye(3); Yn=back(M2,t2,P0); Yn[bare]=Y[bare]; dy=Yn[used,1].min(); print('lowest in the building pose %.3f, tallest %.3f'%(dy,Yn[used,1].max())); np.savez_compressed('/home/claude/look/noah/art2/noah/fit.npz',Y=(Yn-[0,dy,0]).astype(np.float32),P=g2P-[0,dy,0],tail=tail3-[0,dy,0],eye0=np.array([0,Y[near((.031,1.7475,.127)),1],Y[near((.031,1.7475,.127)),2]]),eye1=np.array([0,Yn[near((.031,1.7475,.127)),1]-dy,Yn[near((.031,1.7475,.127)),2]]),scale=SC); pickle.dump(dict(P0=P0,Pf=S@P0,T2=T2,O2=O2),open(O3+'fit.pkl','wb'))
from pose import draw
draw(S@P0,T2,O3+'fit.jpg')
