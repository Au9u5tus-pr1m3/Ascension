"""survey_sites.py: finds real places on the finished world maps for the survey's landing sites, and writes them into data/survey_rules.json.
Run it again whenever space_maps.py or the vantages in src/Space/SpaceMap.cs change:  python3 art/survey_sites.py [--check out.png]
A coast site is on a coast in the picture, a delta on a delta, a vent field on glowing rock (PLN-05). Every place is chosen where it can be
seen from the survey chair, clear of the captions and the edges of the screen."""
import json,re,math,sys,os
import numpy as np, cv2
G=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); T=G+'/assets/textures/space/'; RULES=G+'/data/survey_rules.json'
ORBIT,FOV=2.12,50.0; F=540/math.tan(math.radians(FOV/2)); W2,TOP,LOW=560,400,318; GAP=118       # screen pixels at 1080 lines
D=lambda az,el:np.array([math.sin(math.radians(az))*math.cos(math.radians(el)),math.sin(math.radians(el)),-math.cos(math.radians(az))*math.cos(math.radians(el))])
unit=lambda v:v/np.linalg.norm(v)
def globe(pole,facing,lon):
    pole=unit(pole); z=unit(facing-pole*facing.dot(pole)); a=-math.radians(lon); return np.stack([np.cross(pole,z),pole,z],1)@np.array([[math.cos(a),0,math.sin(a)],[0,1,0],[-math.sin(a),0,math.cos(a)]])
def vantages():
    s=open(G+'/src/Space/SpaceMap.cs').read(); s=s[s.index('Vantages ='):]; s=s[:s.index('\n    };')]; out=[]
    for l in s.split('new() {')[1:4]:
        n=lambda t:[float(x.strip().rstrip('f')) for x in t.split(',')]; d=lambda k:D(*n(re.search(k+r' = Dir\(([^)]*)\)',l)[1])); p=re.search(r'Pole = new\(([^)]*)\)',l); out.append((d('ToWorld'),d('ToStar'),np.array(n(p[1])) if p else d('Pole'),float(re.search(r'FacingLon = ([-\d.]+)',l)[1])))
    return out
LAT,LON=np.meshgrid(np.arange(88,-88.1,-.5),np.arange(-180,180,.5),indexing='ij'); N=np.stack([np.cos(np.radians(LAT))*np.sin(np.radians(LON)),np.sin(np.radians(LAT)),np.cos(np.radians(LAT))*np.cos(np.radians(LON))],-1)
def look(name,blur=0):
    a=cv2.imread(T+name+'.jpg').astype(np.float32)[...,::-1]/255; a=cv2.GaussianBlur(a,(0,0),blur) if blur else a; h,w=a.shape[:2]; y=((90-LAT)/180*h).astype(int).clip(0,h-1); x=((LON+180)/360*w).astype(int)%w; return a[y,x]
def far(mask):      # degrees to the nearest True, on the half-degree grid
    m=np.concatenate([mask[:,-60:],mask,mask[:,:60]],1); return cv2.distanceTransform((~m).astype(np.uint8),cv2.DIST_L2,5)[:,60:-60]*.5
def near(x,c,w): return np.exp(-((x-c)/w)**2)
def grounds(i,b,star):
    sun=N@(b.T@star)
    if i==0:
        d=look('living_data',3); c=look('living',4); sea=d[...,1]>.6; h,life=d[...,0],d[...,2]; ds,dl=far(sea),far(~sea); snow=c.mean(-1)>.62; coast=near(ds,.7,.6)*~sea; teal=np.clip((c[...,1]-c[...,0])*6,0,1)*sea; steep=cv2.dilate(h,np.ones((5,5)))-h; snowless=1-snow
        ps=[(p['lat'],p['lon']) for p in json.load(open(T+'living_places.json')) if p['kind']=='delta']; delta=np.zeros_like(h)
        for la,lo in ps: delta=np.maximum(delta,near(np.hypot(LAT-la,(LON-lo)*np.cos(np.radians(la))),0,.6))
        river=look('living_data',1.5)[...,1]; delta=np.maximum(delta,np.clip(river*2.2,0,1)*(~sea)*near(ds,.9,.6)*(cv2.erode(river,np.ones((3,3)))<.5)*.8)
        return {'tidal_flat':coast*(.4+life)*(1-h)*snowless,'reef_shelf':near(dl,1.0,.7)*sea*(.25+teal),'black_coast':coast*(1.1-life)*snowless,'reed_marsh':np.clip(life*1.4,0,1)*(1-h)*(ds>1.4)*~sea,'river_mouth':delta*1.2,'warm_shallows':teal*near(dl,1.6,1.2)*near(LAT,8,26),'high_moor':np.clip(h*1.3,0,1)*~sea*(ds>2)*snowless,'drifting_mat':(dl>3.4)*sea*near(dl,6,4),'sea_cave':coast*np.clip(steep*5,0,1)*snowless}
    if i==1:
        c=look('ice',3); h=look('ice_height',5)[...,0]; blue=c[...,2]-c[...,0]; brown=c[...,0]-c[...,2]; rough=np.abs(look('ice_height')[...,0]-h); lim=np.sort(blue.ravel())[-int(blue.size*.04)]; b2=np.sort(brown.ravel())[-int(brown.size*.05)]; wide=cv2.GaussianBlur((brown>b2*.75).astype(np.float32),(0,0),4)
        s=open(G+'/src/Space/SpaceMap.cs').read(); vents=np.zeros_like(h); vl=[(16.3,30.7),(22.2,24.6),(26.8,17.0),(29.6,8.2),(30.3,3.4)]
        for la,lo in vl: vents=np.maximum(vents,near(np.hypot(LAT-la+3,(LON-lo)*.9+1.5),0,4))
        return {'broken_ice':wide,'blue_crevasse':np.clip(blue/lim,0,1)**2,'pressure_ridge':np.clip(brown/b2,0,1)*(1-wide),'brine_pool':(1-np.clip(rough*14,0,1))*near(h,h.min()+.18,.14),'plume_field':vents,'polar_shadow':near(LAT,30,9)*near(sun,.05,.35)+near(LAT,-42,7)*.7}
    c=look('ember',3); d=look('ember_data',2); h,heat,haze=d[...,0],d[...,1],d[...,2]; lum=c.mean(-1); red=c[...,0]-c[...,1]; yel=(c[...,1]-c[...,2])*2-red; q=lambda x,p:np.quantile(x,p); hot=np.clip(heat/q(heat,.995),0,1); line=far(hot>.5)
    return {'vent_field':hot**1.5,'lava_tube':near(line,2,1.2)*np.clip(h*1.4,0,1),'acid_shore':np.clip(yel/q(yel,.985),0,1),'ash_plain':(1-np.clip(lum/q(lum,.6),0,1))*(line>4)+near(lum,q(lum,.2),.03)*.4,'salt_pan':np.clip(lum/q(lum,.985),0,1)*(red<q(red,.7)),'glass_desert':np.clip(red/q(red,.985),0,1),'twilight_ridge':near(sun,.02,.10)*np.clip(h*1.5,0,1)}
def main():
    rules=json.load(open(RULES)); need=[list(dict.fromkeys(t['id'] for t in rules['terrains'] if t['world']==w)) for w in range(3)]; faces=[]; spots=[]; pics=[]
    for i,(to,star,pole,lon) in enumerate(vantages()):
        b=globe(pole,-to,lon); q=b.T@-to; faces.append([round(math.degrees(math.asin(q[1])),1),round(math.degrees(math.atan2(q[0],q[2])),1)]); right=unit(np.cross(to,[0,1,0])); up=np.cross(right,to); P=to*ORBIT+N@b.T; dep=P@to; x,y=P@right/dep*F,P@up/dep*F; facing=((-P*(N@b.T)).sum(-1)/np.linalg.norm(P,axis=-1)); ok=(facing>.46)&(np.abs(x)<W2)&(y<TOP)&(y>-LOW); score=grounds(i,b,star); got=[]; rng=np.random.default_rng(5+i)
        for turn in range(3):          # each kind of ground gets its best place first, then a second and a third
            for g in sorted(need[i],key=lambda g:np.where(ok,score[g]>.3,0).sum()):      # the rarest first
                s=np.where(ok,score[g],0)*(.94+.06*rng.random(LAT.shape))
                for (_,_,px,py,_) in got: s=s*((x-px)**2+(y-py)**2>GAP**2)
                k=np.unravel_index(s.argmax(),s.shape)
                if s[k]>.16: got.append((float(LAT[k]),float(LON[k]),float(x[k]),float(y[k]),g))
        spots.append([{'lat':a,'lon':o,'grounds':[g]} for a,o,_,_,g in got]); print(i,'faces',faces[-1],len(got),'places',{g:sum(1 for t in got if t[4]==g) for g in need[i]}); pics.append((x,y,ok|(facing>0),got,i))
    faces.append(rules['faces'][3] if len(rules.get('faces',[]))>3 else [0,0]); spots.append([]); rules['faces']=faces; rules['spots']=spots
    txt=json.dumps(rules,indent=1,ensure_ascii=False); txt=re.sub(r'\[\s+([^\[\]{}]*?)\s+\]',lambda m:'[ '+re.sub(r'\s*\n\s*',' ',m[1])+' ]',txt); txt=re.sub(r'\{\s+([^{}]*?)\s+\}',lambda m:'{ '+re.sub(r'\s*\n\s*',' ',m[1])+' }' if len(m[1])<170 else m[0],txt); open(RULES,'w').write(txt+'\n')
    if '--check' in sys.argv:
        out=[]
        for x,y,vis,got,i in pics:
            pic=np.zeros((720,1280,3),np.float32); c=look(('living','ice','ember')[i]); X=(640+x*2/3).round().astype(int); Y=(360-y*2/3).round().astype(int); m=vis&(X>=1)&(X<1279)&(Y>=1)&(Y<719)
            for dx in (-1,0,1):
                for dy in (-1,0,1): pic[Y[m]+dy,X[m]+dx]=c[m][:,::-1]*(1.9 if i==2 else 1)
            pic=(np.clip(cv2.GaussianBlur(pic,(3,3),0),0,1)*255).astype(np.uint8)
            for a,o,px,py,g in got: q=(int(640+px*2/3),int(360-py*2/3)); cv2.circle(pic,q,20,(80,190,255),2,cv2.LINE_AA); cv2.putText(pic,g,(q[0]-28,q[1]+36),cv2.FONT_HERSHEY_SIMPLEX,.45,(230,240,255),1,cv2.LINE_AA)
            out.append(pic)
        cv2.imwrite(sys.argv[sys.argv.index('--check')+1],cv2.vconcat(out))
main()
