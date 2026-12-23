"""Pictures for what happens on the ground: soft lumps of dust and steam, cracks, scorched ground, crawling sparks. python3 art/land_fx.py"""
import numpy as np, os
from PIL import Image
from scipy.ndimage import gaussian_filter, distance_transform_edt, map_coordinates
O=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','assets','textures','land'); os.makedirs(O,exist_ok=True); R=np.random.default_rng(11)
def noise(n,o=5,k=2.0,seed=0):
    r=np.random.default_rng(seed); a=np.zeros((n,n)); w=1; t=0
    for i in range(o):
        c=int(4*2**i); g=r.random((c+3,c+3)); y=np.linspace(0,c,n,endpoint=False)+1; gy,gx=np.meshgrid(y,y,indexing='ij'); a+=w*map_coordinates(g,[gy,gx],order=3,mode='nearest'); t+=w; w/=k
    return a/t
def save(n,a): Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).save(os.path.join(O,n)); print(n,a.shape)
def puffs(S=256):
    out=np.zeros((S*2,S*2,4))
    for k in range(4):
        y,x=np.mgrid[0:S,0:S]; u=(x+.5)/S*2-1; v=(y+.5)/S*2-1; d=np.zeros((S,S)); r=np.random.default_rng(40+k); wx=(noise(S,4,2,60+k)-.5)*.55; wy=(noise(S,4,2,70+k)-.5)*.55
        for i in range(26):
            a=r.uniform(0,6.28); q=r.uniform(0,.46)**.8*.62; cx=np.cos(a)*q; cy=np.sin(a)*q; R0=r.uniform(.20,.42)*(1-.35*q); h=np.clip(1-((u+wx-cx)**2+(v+wy-cy)**2)/R0**2,0,1); d=np.maximum(d,np.sqrt(h)*R0*1.6+.0*q)
        d=gaussian_filter(d,2.5); g=noise(S,6,1.7,80+k); d=d*(0.72+.56*g); fade=np.clip(1.06-np.hypot(u,v),0,1); fade=np.clip(fade*2.2,0,1)**1.4; a=np.clip((d-.10)*2.1,0,1)*fade; a=gaussian_filter(a,1.2); gy,gx=np.gradient(gaussian_filter(d*fade,2)*S*.5); l=np.sqrt(gx*gx+gy*gy+1.2); 
        c=out[(k//2)*S:(k//2+1)*S,(k%2)*S:(k%2+1)*S]; c[...,0]=.5-gx/l*.5; c[...,1]=.5-gy/l*.5; c[...,2]=g; c[...,3]=a*.92
    save('puff.png',out)
def cracks(S=1024):
    # walls between cells, thick near the middle, thinner and fewer outwards
    r=np.random.default_rng(5); n=150; a=r.uniform(0,6.283,n); q=np.sqrt(r.uniform(0,1,n))*.62; p=np.stack([np.cos(a)*q,np.sin(a)*q],1); y,x=np.mgrid[0:S,0:S]; u=(x+.5)/S-.5; v=(y+.5)/S-.5; w=(noise(S,6,1.8,3)-.5)*.10; w2=(noise(S,6,1.8,4)-.5)*.10; U=u+w; V=v+w2; d1=np.full((S,S),9.); d2=np.full((S,S),9.)
    for c in p: d=np.hypot(U-c[0],V-c[1]); d2=np.where(d<d1,d1,np.minimum(d2,d)); d1=np.minimum(d1,d)
    e=d2-d1; rad=np.hypot(u,v)*2; wide=np.clip(1-rad,0,1); keep=noise(S,4,2,8); line=np.clip((0.0055+0.016*wide**1.5)-e,0,1)/(0.004+0.010*wide**1.5); line=np.clip(line,0,1)*np.clip((keep-.34+.5*wide)*6,0,1)*np.clip((1-rad)*5,0,1); soft=gaussian_filter(line,7)
    al=np.dstack([np.full((S,S),.03)]*3+[np.clip(line+soft*.5,0,1)]); save('crack.png',al); em=np.clip(line*1.0+soft*1.5,0,1)*np.clip(1-rad*.9,0,1); save('crack_e.png',np.dstack([em,em,em])); h=1-np.clip(line+soft,0,1); gy,gx=np.gradient(gaussian_filter(h,1.5)*18); l=np.sqrt(gx*gx+gy*gy+1); save('crack_n.png',np.dstack([.5-gx/l*.5,.5+gy/l*.5,1/l]))
def scorch(S=512):
    y,x=np.mgrid[0:S,0:S]; u=(x+.5)/S*2-1; v=(y+.5)/S*2-1; r=np.hypot(u,v); a=np.arctan2(v,u); n=noise(S,6,1.6,21); ray=np.zeros((S,S)); rr=np.random.default_rng(4)
    for i in range(46): b=rr.uniform(-3.14,3.14); l=rr.uniform(.35,1); w=rr.uniform(.02,.09); da=np.angle(np.exp(1j*(a-b))); ray=np.maximum(ray,np.exp(-(da/w)**2)*np.clip(1-r/l,0,1)**.7)
    al=np.clip(np.clip(1.05-r*1.9,0,1)*1.3+ray*.8,0,1)*(.35+.9*n)*np.clip((1-r)*4,0,1); save('scorch.png',np.dstack([np.full((S,S),.025),np.full((S,S),.021),np.full((S,S),.018),np.clip(al,0,1)]))
def arcs(S=512,F=4):
    # sparks that crawl over the ground: four pictures side by side
    out=np.zeros((S,S*F)); r=np.random.default_rng(9)
    for f in range(F):
        im=np.zeros((S,S))
        for i in range(17):
            a=r.uniform(0,6.283); p=np.array([S/2,S/2])+np.array([np.cos(a),np.sin(a)])*r.uniform(0,.12)*S; h=a+r.uniform(-.5,.5); s=r.uniform(.4,1)
            for k in range(int(r.uniform(40,150))):
                h+=r.normal(0,.55); h+=.10*np.angle(np.exp(1j*(np.arctan2(p[1]-S/2,p[0]-S/2)-h))); q=p+np.array([np.cos(h),np.sin(h)])*2.6
                for t in (0,.5): x,y=(p*(1-t)+q*t).astype(int); 
                if not (3<q[0]<S-3 and 3<q[1]<S-3): break
                im[int(q[1]),int(q[0])]=max(im[int(q[1]),int(q[0])],s); im[int((p[1]+q[1])/2),int((p[0]+q[0])/2)]=max(im[int((p[1]+q[1])/2),int((p[0]+q[0])/2)],s); p=q; s*=.992
        g=np.clip(gaussian_filter(im,1.0)*5,0,1)+gaussian_filter(im,5)*7; y,x=np.mgrid[0:S,0:S]; g*=np.clip((1-np.hypot(x-S/2,y-S/2)/(S/2))*3,0,1); out[:,f*S:(f+1)*S]=np.clip(g,0,1)
    save('arcs.png',np.dstack([out]*3))
def ring(S=512):
    y,x=np.mgrid[0:S,0:S]; r=np.hypot((x+.5)/S*2-1,(y+.5)/S*2-1); a=np.exp(-((r-.93)/.018)**2)+.35*np.clip((r-.55)/.38,0,1)**3*(r<.93); save('ring.png',np.dstack([np.ones((S,S))]*3+[np.clip(a,0,1)]))
puffs(); cracks(); scorch(); arcs(); ring()
