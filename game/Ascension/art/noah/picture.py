"""Praj's turnaround (concepts/noah/noah_turnaround.png): four clean views of one stance. Here is where each view lies, how he stands in it, and how the mesh is brought to its outlines.
The fit is made in the stance of the picture and carried back into the pose he is built in, so his skeleton and every clip stay as they are."""
from make import *
REF=os.path.join(os.path.dirname(os.path.abspath(__file__)),'ref','');      # Praj's turnaround, cut into its views three times enlarged, with its furrows, its gold and the run of its strands (ref/prep.py)
VJ=json.load(open(REF+'views.json')); PX=1.86/820.; FLOOR=833.
# (the back is read mirrored, so that his left half lies on the right there too: the two halves are alike)
# view: the file, the middle of the figure in the picture, which way is right and which way it is looked at from (model axes)
VIEW={'F':('front',308.2,np.array([1.,0,0]),np.array([0,0,1.])),'B':('back',1118.6,np.array([1.,0,0]),np.array([0,0,-1.])),'L':('left',701.,np.array([0,0,-1.]),np.array([1.,0,0])),'R':('right',1507.,np.array([0,0,1.]),np.array([-1.,0,0]))}
def onto(v,P):
    """places on the enlarged picture of that view"""
    n,x0,r,o=VIEW[v]; c=VJ[n]; k=c['scale']; x=(P@r)/PX; y=FLOOR-P[:,1]/PX
    if v=='F': x=x+np.interp(y,[0,60,110,160,310,410,450],[2.3,2.3,3.0,3.6,3.7,1.6,0])*np.exp(-(x/46.)**2)      # the drawn man's chest and belly stand a little beside the middle of his legs
    return np.stack([(x0+x-c['x0']+c['pad'])*k,(y-c['y0']+c['top'])*k],1)
def spot(v,x,y): n=VIEW[v][0]; c=VJ[n]; return ((x-c['x0']+c['pad'])*c['scale'],(y-c['y0']+c['top'])*c['scale'])
# the arm as it lies before his body in the side view (his left), read off by hand
ARM=[(700,141),(682,144),(669,154),(664,170),(666,186),(672,200),(677,211),(674,224),(673,240),(676,260),(682,275),(686,286),(682,298),(677,311),(673,326),(671,341),(666,356),(660,372),(655,388),(652,402),(644,417),(638,430),(634,441),(631,455),(633,470),(637,483),(642,486),(648,489),(654,489),(659,484),(665,483),(667,474),(675,475),(679,470),(678,440),(683,425),(684,404),(690,392),(700,378),(708,364),(715,350),(721,336),(727,322),(731,308),(736,293),(735,278),(738,262),(744,248),(748,230),(748,214),(744,200),(743,192),(747,184),(748,174),(744,162),(735,151),(719,143)]
def stance(g):
    """he stands as in the picture: arms a hand's breadth out, forearms a little forward, feet a little out"""
    q=relaxed(g); I3=np.eye(3)
    for e,k in (('.L',1),('.R',-1)):
        d=lambda x,y,z:np.array([x*k,y,z],float)
        for n in ('clav','delt','arm1','arm2','fore1','fore2','hand','leg1','leg2','shin1','shin2','foot'): q[n+e]=I3
        aim(g,q,'clav'+e,g.R[g.i['clav'+e]][:,1]+np.array([0,-.06,0])); aim(g,q,'delt'+e,g.R[g.i['delt'+e]][:,1]+np.array([0,-.25,0])); aim(g,q,'arm1'+e,d(43,-106,-13)); aim(g,q,'fore1'+e,d(45,-105,47)); aim(g,q,'hand'+e,d(2,-47,17))
        aim(g,q,'leg1'+e,d(17,-185,-3)); aim(g,q,'shin1'+e,d(10,-225,-9)); aim(g,q,'foot'+e,d(.26,-.44,1))
        for f in '2345':
            for j,b in (('1',0),('2',5),('3',9)): q[f'f{f}{j}'+e]=I3; aim(g,q,f'f{f}{j}'+e,d(1-.55*b-.4*(int(f)-3),-47,15-2.4*(int(f)-2)-.5*b))
        for j,v in (('1',(-9,-38,24)),('2',(-7,-42,12)),('3',(-4,-44,6))): q[f'f1{j}'+e]=I3; aim(g,q,f'f1{j}'+e,d(*v))
    return q
def carry(g,q,W):
    """the affine turn of every point from the pose he is built in to the stance q"""
    G_,O=g.fk(q); M_=np.zeros((len(W),3,3)); t=np.zeros((len(W),3))
    for b in range(len(g.n)):
        w=W[:,b]; m=w>0
        if m.any(): A=G_[b]@g.R[b].T; M_[m]+=w[m,None,None]*A; t[m]+=w[m,None]*(O[b]-A@g.P[b])
    return M_,t
def there(M_,t,P): return np.einsum('nij,nj->ni',M_,P)+t
def back(M_,t,V): return np.linalg.solve(M_,(V-t)[...,None])[...,0]

class Views:
    """what each of the four sides sees of him, and what the picture shows there"""
    def __init__(s,P,F,size=1.):
        from mesh import _c
        s.P=P; s.see={}; s.dim={}
        for v in 'FBLR':
            n,x0,r,o=VIEW[v]; h,w=cv2.imread(REF+n+'.png',0).shape; p=onto(v,P); q=np.c_[p,5-(P@o)].astype(np.float32); z=np.zeros(w*h,np.float32); i=np.full(w*h,-1,np.int32); b=np.zeros(w*h*2,np.float32); _c.raster(w,h,len(F),np.ascontiguousarray(F.astype(np.int32)),np.ascontiguousarray(q),0,0,z,i,b); s.see[v]=(z.reshape(h,w),i.reshape(h,w)>=0); s.dim[v]=(h,w)
    def weigh(s,P,N,sharp=3.,skin=.006):
        """for every point how much each side counts: how squarely it looks that way, and nothing where something lies before it"""
        out={}
        for v in 'FBLR':
            n,x0,r,o=VIEW[v]; z,m=s.see[v]; p=onto(v,P); h,w=s.dim[v]; x,y=np.clip(p[:,0].round().astype(int),0,w-1),np.clip(p[:,1].round().astype(int),0,h-1); front=(5-(P@o)<=z[y,x]+skin+.02*(1-np.clip(N@o,0,1)))|~m[y,x]; out[v]=np.clip(N@o-.12,0,1)**sharp*front
        t=sum(out.values()); return {v:q/np.maximum(t,1e-6) for v,q in out.items()},t
    @staticmethod
    def read(im,v,P): p=onto(v,P).astype(np.float32); return cv2.remap(im,p[:,0],p[:,1],cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE).reshape(len(P),-1) if len(P)<32000 else np.vstack([cv2.remap(im,p[i:i+30000,0],p[i:i+30000,1],cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE).reshape(len(p[i:i+30000]),-1) for i in range(0,len(p),30000)])
# places in the groove pictures that are not furrows: the picture has nipples there, he has none
SPOTS={'F':[(257,212,9),(366,212,9)],'L':[(632,212,9)],'R':[(1577,212,9)],'B':[]}
def furrows(v,strong=.62,weak=.34,size=1100):
    """the furrows between his muscles as clean lines, out of the groove picture of one side; the fine strands on a muscle are left out"""
    from scipy import ndimage as ndi
    n=VIEW[v][0]; g=cv2.imread(REF+n+'_groove.png',0).astype(np.float32)/255; au=cv2.imread(REF+n+'_gold.png',0).astype(np.float32)/255; m=cv2.imread(REF+n+'_mask.png',0)>127
    for x,y,r in SPOTS[v]: cv2.circle(g,tuple(int(q) for q in spot(v,x,y)),r*3,0.,-1)
    s=cv2.GaussianBlur(g,(0,0),2.2)*1.12; au=cv2.GaussianBlur(au,(0,0),1.5); s=np.maximum(s,np.clip(au*1.6,0,.95)); l,k=ndi.label(s>weak,np.ones((3,3))); ok=np.zeros(k+1,bool); ok[np.unique(l[s>strong])]=True; sz=np.bincount(l.ravel(),minlength=k+1); ok&=sz>size; ok[0]=False; return ok[l]&m,s
def relief(v,soft=True):
    """height (m, about 0) out of the light of the picture: it falls on him softly from the front, so what is bright stands high and what is dark lies deep. The great light and shade over the whole body is taken out, gold counts as furrow"""
    n=VIEW[v][0]; a=cv2.imread(REF+n+'.png').astype(np.float32)/255; m=(cv2.imread(REF+n+'_mask.png',0)>127); au=cv2.GaussianBlur(cv2.imread(REF+n+'_gold.png',0).astype(np.float32)/255,(0,0),1.6); gr=cv2.imread(REF+n+'_groove.png',0).astype(np.float32)/255
    L=np.maximum(a.mean(2),.03); m1=cv2.erode(m.astype(np.uint8),np.ones((5,5),np.uint8)).astype(np.float32); G=lambda x,k:cv2.GaussianBlur(x,(0,0),k); mean=lambda x,k:G(x*m1,k)/np.maximum(G(m1,k),1e-3); low=mean(L,14); g=np.clip(au*2.2,0,1); L=L*(1-g)+np.minimum(L,low*.42)*g
    for x,y,r in SPOTS[v]: c=np.zeros(L.shape,np.float32); cv2.circle(c,tuple(int(q) for q in spot(v,x,y)),r*3,1.,-1); c=G(c,4); L=L*(1-c)+mean(L,30)*c
    l=np.log(L); f1=mean(l,3.2)-mean(l,13); f2=mean(l,13)-mean(l,42); f3=mean(l,42)-mean(l,95); h=.0024*np.clip(f1,-.60,.25)/.30+.0050*np.clip(f2,-.60,.30)/.35-.0010*np.clip(G(gr,2.),0,1); return (h*m1).astype(np.float32)
def half(P): return P*np.where(P[:,:1]<0,[-1.,1,1],1.)
def blend(V,P,N,A,sides='FBL',sharp=5.,shrink=5,soft=26):
    """how much every side counts at every point, for his left half and its mirror. Where one part of him covers another the edge is drawn back and then made soft, so nothing breaks there"""
    Ph,Nh=half(P),N*np.where(P[:,:1]<0,[-1.,1,1],1.); out={}
    for v in sides:
        n,x0,r,o=VIEW[v]; w,_=V.weigh(Ph,Nh,1.); z,m=V.see[v]; p=onto(v,Ph); h,wd=V.dim[v]; x,y=np.clip(p[:,0].round().astype(int),0,wd-1),np.clip(p[:,1].round().astype(int),0,h-1); see=((5-(Ph@o)<=z[y,x]+.012+.03*(1-np.clip(Nh@o,0,1)))|~m[y,x]).astype(np.float32)
        for _ in range(10): see=.4*see+.6*(A@see)
        see=(see>.55).astype(np.float32); s_=see.copy()
        for _ in range(shrink): s_=np.minimum(s_,(A@s_>.999).astype(np.float32))
        for _ in range(soft): s_=.4*s_+.6*(A@s_)
        out[v]=(np.clip(Nh@o-.10,0,1)**sharp*s_*see).astype(np.float32)
    t=sum(out.values()); t=np.maximum(t,0); return Ph,{v:q/np.maximum(t,1e-5) for v,q in out.items()},smooth(.0,.07,t)
