"""The whole man at base level: the fitted head on a longer neck, a lean strong body, 1.86 m."""
from core import *
SH,SB,GAP,TALL=.860,1.075,.124,1.86
def place(P,ref):
    """Model frame to metres on the floor: the head small, the body large, the neck between."""
    s0,yn,h0,h1,b0=ref; P=np.asarray(P,float); B_=P*SB+[0,b0,0]; Hh=(P-h0)*SH+h1; u=P[...,1]+.45*np.clip(P[...,2],-.07,.15)    # the band leans with the jaw: the chin is all head, the nape is neck
    w=smooth(top-.306,top-.196,u)[...,None]; return B_*(1-w)+Hh*w
def whole(lean=False):
    X,Qn,cs,info=build(); nv=info['nv']; D=D_['bodyshift_lean' if lean else 'bodyshift'].astype(float); keep=smooth(top-.30,top-.36,X[:nv,1])[:,None]; X=X.copy(); X[:nv]+=D*keep
    # no nipples, no navel: let the skin close over them
    a=adjacency(len(X),Qn); nip=np.array([int(D_['nip']),mir[int(D_['nip'])]]); nav=int(D_['nav'])
    used=np.unique(Qn); cen=np.vstack([X[nip],X[[nav]]]); dd=np.linalg.norm(X[:,None]-cen[None],axis=2)/np.array([.030,.030,.034]); m=np.zeros(len(X)); m[used]=smooth(1.,.45,dd[used].min(1))
    for _ in range(160): X+=(.5*m)[:,None]*((a@X)-X)
    sole=X[used,1].min(); f=[i for i in used if i<nv and abs(X[i,0])<.003 and X[i,2]>0 and top-.40<X[i,1]<top-.26]; yn=top-.330; chin=X[pick(800,1600)]; b0=-sole*SB; notch=yn*SB+b0; h0=X[np.unique(G['joint-head'][0])].mean(0); h1=np.array([0,0,h0[2]*SB+.004]); h1[1]=notch+GAP-(chin[1]-h0[1])*SH
    ref=(1,yn,h0,h1,b0); Y=place(X,ref); s=TALL/(Y[used,1].max()); Y*=s
    # the same moves for the cameras, so the pictures still lie over the head
    c2=[]
    for c in cs:
        n=object.__new__(Cam); n.__dict__.update(c.__dict__); n.eye=((c.eye-h0)*SH+h1)*s; c2.append(n)
    return Y,Qn,c2,dict(info,scale=s,ref=ref,keepcs=cs)
