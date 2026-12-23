from trim import *; import glb
def top4(W):
    i=np.argsort(-W,1)[:,:4]; w=np.take_along_axis(W,i,1); w[w<.004]=0; w/=w.sum(1,keepdims=True); return i,w
def assemble(out):
    B=build_all(); B['flow']=flow(B); cs=B['cs']; B['ao']=ao(B['R'],tris(B['q2']),B['N'],200,560,.003)[0]
    g=B['g']; R,N,F,W,o=B['R'],B['N'],B['flow'],B['W'],B['ao']; sk=Skin(R,N,W,None); S_,sc=silver(B,sk); G_,gc=gold(B,sk,cs[0]); eyes=[eye_of(B['Y'],s) for s in (1,-1)]; H_=hairs(B,sk,cs[0],eyes); B['lids']=eyes
    sv=np.vstack(sc); sd,si=cKDTree(sv[:,:3]).query(R); sd=np.maximum(sd-sv[si,3],0); gd=cKDTree(np.vstack(gc)).query(R)[0]
    # the game mesh: the once-subdivided net, lying on the finished sculpt
    q=B['q1']; f0=B['f0']; isl=islands(); src=np.where(f0<0,-1,np.where(f0<len(Kf),np.r_[Kf,[0]][np.minimum(f0,len(Kf))],-1)); fi=np.where(src>=0,isl[src],-1); oq=o[q].max(1); drop=((fi==1)&(oq<.03))|(np.isin(fi,(3,6))&(oq<.05)); ok=~drop; q=q[ok]; U=B['U1'][ok]; m=B['m1'][ok]; fi=fi[ok]; print('left out',int(drop.sum()),'hidden faces, kept',len(q),'quads')
    arms={s:sum(W[:,g.i[b+s]] for b in('arm1','arm2','fore1','fore2','hand'))+sum(W[:,i] for i,n in enumerate(g.n) if n.endswith(s) and n[0]=='f' and n[1].isdigit() or n.endswith(s) and n.startswith('meta'))+.55*W[:,g.i['delt'+s]] for s in('.L','.R')}
    # the head comes off at the throat: a slanted ring under the jaw
    cutline=R[:,1]+.10*R[:,2]-1.628; node=np.full(len(q),1); node[cutline[q].mean(1)>0]=0; 
    for k,s in ((2,'.L'),(3,'.R')): node[arms[s][q].mean(1)>.5]=k
    names=['noah_head','noah_body','noah_arm_l','noah_arm_r']; mats=['noah_skin_head','noah_skin_body','noah_glow']; parts={n:[] for n in names}
    gl=np.unique(q[m==2]); hot=np.exp(-((R[:,1]-1.6705)/.0165)**2); dd,ii=cKDTree(R[gl]).query(R); spill=np.exp(-(dd/.0085)**1.5)*(.25+.75*hot[gl][ii]); sd=sd.copy()
    def piece(qs,us,glow=False):
        key=np.round(us.reshape(-1,2)*16384).astype(np.int64); k=np.c_[qs.ravel(),key]; u,ix,inv=np.unique(k,axis=0,return_index=True,return_inverse=True); v=u[:,0]; j,w=top4(W[v]); inv=inv.reshape(-1,4); return dict(p=R[v],n=N[v],t=F[v],uv=us.reshape(-1,2)[ix],c=np.stack([np.clip(o[v]*1.08,0,1),hot[v] if glow else np.exp(-(sd[v]/.0022)**2),np.exp(-(gd[v]/.003)**2),1-np.clip(spill[v],0,1)],1),j=j,w=w,f=np.vstack([inv[:,[0,1,2]],inv[:,[0,2,3]]]))
    for k,n in enumerate(names):
        for mi,mn in enumerate(mats):
            s=(node==k)&(m==mi)
            if s.any(): parts[n].append((mn,piece(q[s],U[s],mi==2)))
    def extra(P,mn,pick_):
        V_,Nn,Ff,Ww,Tt=P; fc=pick_(V_[Ff].mean(1),Ww[Ff].mean(1)); 
        for k,n in enumerate(names):
            f=Ff[fc==k]
            if not len(f): continue
            v,inv=np.unique(f,return_inverse=True); j,w=top4(Ww[v]); parts[n].append((mn,dict(p=V_[v],n=Nn[v],t=Tt[v],uv=np.zeros((len(v),2)),c=np.ones((len(v),4)),j=j,w=w,f=inv.reshape(-1,3))))
    def where_(c,w):
        r=np.full(len(c),1); r[c[:,1]+.10*c[:,2]>1.628]=0
        for k,s in ((2,'.L'),(3,'.R')): a=sum(w[:,i] for i,n in enumerate(g.n) if n.endswith(s) and n.split('.')[0] in('arm1','arm2','fore1','fore2','hand')); r[a>.5]=k
        return r
    extra(S_,'noah_silver',where_); extra(G_,'noah_gold',lambda c,w:np.zeros(len(c),int)); extra(H_,'noah_hair',lambda c,w:np.zeros(len(c),int))
    # one eye, round its own middle, looking along +Z here: a ball with the bulge of the cornea
    r=.0126; th=np.r_[np.linspace(0,.62,20),np.linspace(.66,2.0,16)]; ph=np.linspace(0,2*np.pi,41)[:-1]; E_=[]; 
    for a in th: b=.00105*np.clip(1-(a/.60)**2,0,1)**1.3; rr=r+b; E_+=[(np.sin(a)*np.cos(e)*rr,np.sin(a)*np.sin(e)*rr,np.cos(a)*rr) for e in ph]
    E_=np.array(E_); n_=len(ph); f=[]
    for i in range(len(th)-1):
        for j in range(n_): k=(j+1)%n_; f+=[(i*n_+j,(i+1)*n_+j,(i+1)*n_+k),(i*n_+j,(i+1)*n_+k,i*n_+k)]
    f=np.array(f); en=vnormals(E_,f); en[:n_]=[0,0,1]; eye=dict(p=E_,n=en,t=np.tile([1.,0,0],(len(E_),1)),uv=E_[:,:2]/r*.5+.5,f=f)
    glb.write(out,parts,(g.n,g.par,g.P,g.R),{'noah_eye':[('noah_eye',eye)]})
    tot={n:sum(len(d['f']) for _,d in p) for n,p in parts.items()}; print(tot,'sum',sum(tot.values()),'triangles;',os.path.getsize(out)//1024,'KB')
    meta=dict(eyes={'L':[float(x) for x in eyes[0][0]*glb.C],'R':[float(x) for x in eyes[1][0]*glb.C]},eye_r=r,tall=1.86,bones=[n.replace('.','_') for n in g.n]); json.dump(meta,open(out.replace('.glb','.json'),'w')); return B,parts
