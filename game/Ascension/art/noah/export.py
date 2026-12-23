from trim import *; import glb
FACE=.22      # his face has a sheet of its own, unrolled round a line inside the head: so many metres wide and high
def face_uv(p): return np.stack([np.arctan2(p[:,0],p[:,2]-.045)*.105/FACE+.5,(1.835-p[:,1])/FACE],1)
def bones8(W):
    """eight bones a point. With four, neighbours at the shoulder lose different bones and the skin breaks into facets there. The ninth is taken off the others, so nothing jumps"""
    i=np.argsort(-W,1)[:,:9]; w=np.take_along_axis(W,i,1); w=np.maximum(w[:,:8]-w[:,8:9],0); w/=np.maximum(w.sum(1,keepdims=True),1e-9); return i[:,:8],w
def eight(W): i,w=bones8(W); o=np.zeros_like(W); np.put_along_axis(o,i,w,1); return o
def assemble(out):
    # 'down' is how he stands, arms by his sides: the strands are drawn on him like that, so nothing kinks at the shoulders
    B=build_all(); clothe(B); B['flow']=flow(B); cs=B['cs']; B['W']=eight(B['W']); q_=relaxed(B['g']); fk_=B['g'].fk(q_); B['down']=B['g'].skin(B['R'],*fk_,W=B['W']); B['down_f']=norm(B['g'].skin(B['R']+B['flow']*1e-3,*fk_,W=B['W'])-B['down']); B['ao']=o=ao(B['R'],tris(B['q2']),B['N'],200,560,.003)[0]
    # the bowl of the ear lies deeper in shade than so shallow a shape makes for itself; the hollows beside the windpipe less, or they look like bruises
    r=B['f0']-len(QO); ring=np.where(r>=0,(r%B['info']['qL'])//24,-1); o[np.unique(B['q1'][ring>=3])]*=.55; o[np.setdiff1d(np.unique(B['q1'][ring==2]),np.unique(B['q1'][ring>=3]))]*=.78; X=B['R']; w=np.exp(-((X[:,1]-1.592)/.032)**2)*smooth(.02,.05,X[:,2])*(np.abs(X[:,0])<.09); o+=(1-o)*.6*w; w=np.exp(-((np.abs(X[:,0])-.022)/.017)**2-((X[:,1]-1.762)/.011)**2)*(X[:,2]>.09); o+=(1-o)*.5*w; w=np.exp(-((np.abs(X[:,0])-.0265)/.0045)**2-((X[:,1]-1.6885)/.005)**2)*(X[:,2]>.09); o+=(1-o)*.6*w
    B['rim']=X[np.unique(B['q1'][(ring>=0)&(ring<=1)])]      # the edge of the ears, where light comes through
    # the crook of the arm is no bruise, though it lies in shade in the pose he is built in. And the furrows between his muscles hold a little shade of their own, so belly and back read in flat light too
    for e in ('.L','.R'): w=np.exp(-(np.linalg.norm(X-B['g'].P[B['g'].i['fore1'+e]],axis=1)/.060)**2); o+=(1-o)*.85*w
    S_=X.copy()
    for _ in range(34): S_=.4*S_+.6*(B['A2']@S_)
    dip=((S_-X)*B['N']).sum(1); limb_=sum(B['W'][:,i] for i,n in enumerate(B['g'].n) if n.startswith(('hand','meta','foot','toe')) or n[0]=='f' and n[1].isdigit()); w=smooth(1.60,1.54,X[:,1])*(1-np.clip(limb_*2,0,1)); print('furrows, mm',np.round(np.percentile(dip[w>.5],(2,10,50,90,98))*1e3,2)); o*=1-w*.13*smooth(.0002,.0022,dip); np.clip(o,0,1,out=o); o1=o.copy()
    for _ in range(9): o1=.5*o1+.5*(B['A2']@o1)
    o+=w*(o1-o)
    g=B['g']; R,N,F,W,o=B['R'],B['N'],B['flow'],B['W'],B['ao']; sk=Skin(R,N,W,None); S_,sc=silver(B,sk); B['sc']=sc; Pt,B['port']=ports(B,sk,sc[-1]); G_,gc=gold(B,sk,cs[0]); eyes=[eye_of(B['Y'],s) for s in (1,-1)]; H_=hairs(B,sk,cs[0],eyes); B['lids']=eyes
    sv=np.vstack(sc); sd,si=cKDTree(sv[:,:3]).query(R); sd=np.maximum(sd-sv[si,3],0); gd=cKDTree(np.vstack(gc)).query(R)[0]
    # the game mesh: the once-subdivided net, lying on the finished sculpt
    q=B['q1']; f0=B['f0']; isl=islands(); src=np.where(f0<0,-1,np.where(f0<len(Kf),np.r_[Kf,[0]][np.minimum(f0,len(Kf))],-1)); fi=np.where(src>=0,isl[src],-1); oq=o[q].max(1); drop=((fi==1)&(oq<.03))|(np.isin(fi,(3,6))&(oq<.05)); ok=~drop; q=q[ok]; U=B['U1'][ok]; m=B['m1'][ok]; fi=fi[ok]; print('left out',int(drop.sum()),'hidden faces, kept',len(q),'quads')
    arms={s:sum(W[:,g.i[b+s]] for b in('arm1','arm2','fore1','fore2','hand'))+sum(W[:,i] for i,n in enumerate(g.n) if n.endswith(s) and n[0]=='f' and n[1].isdigit() or n.endswith(s) and n.startswith('meta'))+.55*W[:,g.i['delt'+s]] for s in('.L','.R')}
    # the head comes off at the throat: a slanted ring under the jaw
    cutline=R[:,1]+.10*R[:,2]-1.628; node=np.full(len(q),1); node[cutline[q].mean(1)>0]=0; 
    for k,s in ((2,'.L'),(3,'.R')): node[arms[s][q].mean(1)>.5]=k
    names=['noah_head','noah_body','noah_arm_l','noah_arm_r']; mats=['noah_skin_head','noah_skin_body','noah_glow']; parts={n:[] for n in names}
    gl=np.unique(q[m==2]); hot=np.exp(-((R[:,1]-1.6705)/.0165)**2); dd,ii=cKDTree(R[gl]).query(R); spill=np.exp(-(dd/.0085)**1.5)*(.25+.75*hot[gl][ii]); sd=sd.copy()
    big=(1-smooth(1.47,1.60,R[:,1]))*smooth(.035,.095,np.minimum(*[np.linalg.norm(R-g.P[g.i['hand'+e]],axis=1) for e in ('.L','.R')]))*(1-smooth(.05,.7,sum(W[:,i] for i,n in enumerate(g.n) if n.startswith(('hand','meta')) or n[0]=='f' and n[1].isdigit())))
    import skin; X_=skin.regions(B); B['veins']=np.vstack(skin.veins(B)); print('nails',int(X_[:,6].sum()),'points; veins',len(B['veins']))
    def piece(qs,us,glow=False):
        key=np.round(us.reshape(-1,2)*16384).astype(np.int64); sg=np.where(np.einsum('ijk,ik->ij',F[qs],F[qs[:,0]])<0,-1,1); sg=np.where(sg.sum(1,keepdims=True)<0,-sg,sg); k=np.c_[qs.ravel(),key,sg.ravel()]; u,ix,inv=np.unique(k,axis=0,return_index=True,return_inverse=True); v=u[:,0]; j,w=bones8(W[v]); inv=inv.reshape(-1,4); return dict(p=R[v],n=N[v],t=F[v]*u[:,3:4],e=np.clip(B['turn'][v]/.006,0,1)[:,None],f2=face_uv(R[v]),q=B['down'][v],s=B['down_f'][v]*u[:,3:4],x=X_[v],uv=us.reshape(-1,2)[ix],c=np.stack([np.clip(o[v]*1.08,0,1),hot[v] if glow else np.exp(-(sd[v]/.0022)**2),np.where(R[v,0]>0,across(R[v],1),across(R[v],-1)) if glow else np.clip(X_[v,5],0,1),1-np.clip(spill[v],0,1)],1),j=j,w=w,f=np.vstack([inv[:,[0,1,2]],inv[:,[0,2,3]]]))
    for k,n in enumerate(names):
        for mi,mn in enumerate(mats):
            s=(node==k)&(m==mi)
            if s.any(): parts[n].append((mn,piece(q[s],U[s],mi==2)))
    def extra(P,mn,pick_,col=None):
        V_,Nn,Ff,Ww,Tt=P; fc=pick_(V_[Ff].mean(1),Ww[Ff].mean(1)); 
        for k,n in enumerate(names):
            f=Ff[fc==k]
            if not len(f): continue
            v,inv=np.unique(f,return_inverse=True); j,w=bones8(Ww[v]); parts[n].append((mn,dict(p=V_[v],n=Nn[v],t=Tt[v],uv=np.zeros((len(v),2)),c=np.ones((len(v),4)) if col is None else col[v],j=j,w=w,f=inv.reshape(-1,3))))
    def where_(c,w):
        r=np.full(len(c),1); r[c[:,1]+.10*c[:,2]>1.628]=0
        for k,s in ((2,'.L'),(3,'.R')): a=sum(w[:,i] for i,n in enumerate(g.n) if n.endswith(s) and n.split('.')[0] in('arm1','arm2','fore1','fore2','hand')); r[a>.5]=k
        return r
    extra(S_,'noah_silver',where_); extra(Pt,'noah_port',where_); Wt,wc=wet(B,sk,eyes); extra(Wt,'noah_wet',lambda c,w:np.zeros(len(c),int),wc); extra(G_,'noah_gold',lambda c,w:np.zeros(len(c),int)); extra(H_,'noah_hair',lambda c,w:np.zeros(len(c),int))
    # one eye, round its own middle, looking along +Z here: a ball with the bulge of the cornea
    r=EYE; th=np.r_[np.linspace(0,.62,20),np.linspace(.66,2.0,16)]; ph=np.linspace(0,2*np.pi,41)[:-1]; E_=[]; 
    for a in th: b=.00105*np.clip(1-(a/.60)**2,0,1)**1.3; rr=r+b; E_+=[(np.sin(a)*np.cos(e)*rr,np.sin(a)*np.sin(e)*rr,np.cos(a)*rr) for e in ph]
    E_=np.array(E_); n_=len(ph); f=[]
    for i in range(len(th)-1):
        for j in range(n_): k=(j+1)%n_; f+=[(i*n_+j,(i+1)*n_+j,(i+1)*n_+k),(i*n_+j,(i+1)*n_+k,i*n_+k)]
    f=np.array(f); en=vnormals(E_,f); en[:n_]=[0,0,1]; eye=dict(p=E_,n=en,t=np.tile([1.,0,0],(len(E_),1)),uv=E_[:,:2]/r*.5+.5,f=f)
    glb.write(out,parts,(g.n,g.par,g.P,g.R),{'noah_eye':[('noah_eye',eye)]})
    tot={n:sum(len(d['f']) for _,d in p) for n,p in parts.items()}; print(tot,'sum',sum(tot.values()),'triangles;',os.path.getsize(out)//1024,'KB')
    meta=dict(eyes={'L':[float(x) for x in eyes[0][0]*glb.C],'R':[float(x) for x in eyes[1][0]*glb.C]},eye_r=r,tall=1.86,bones=[n.replace('.','_') for n in g.n]); json.dump(meta,open(out.replace('.glb','.json'),'w')); return B,parts
