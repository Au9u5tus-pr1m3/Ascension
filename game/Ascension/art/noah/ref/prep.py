"""Takes Praj's turnaround apart: four views at one scale, outlines, gold lines, grooves. Writes PNGs and views.json here."""
import numpy as np, json
from PIL import Image
from scipy import ndimage as nd
im=Image.open('/home/claude/ascension/concepts/noah/noah_turnaround.png').convert('RGB'); A=np.asarray(im).astype(np.float32)/255; H,W,_=A.shape
hsv=np.asarray(im.convert('HSV')).astype(np.float32)/255
bg=np.median(A[:, :60].reshape(-1,3),axis=0); d=np.abs(A-bg).max(2); L=A.mean(2)
m=(L>0.175)|((hsv[...,1]>.35)&(hsv[...,2]>.2)); m[:8]=0; m[int(.945*H):]=0; m=nd.binary_opening(m,iterations=1); m=nd.binary_closing(m,iterations=2); m=nd.binary_fill_holes(m); lab,n=nd.label(m); sz=nd.sum(m,lab,range(1,n+1)); keep=[i+1 for i in np.argsort(-sz)[:4]]; ob=nd.find_objects(lab)
v=sorted([(ob[k-1][1].start,k) for k in keep]); names=['front','left','back','right']; out={}
for (x0,k),nm in zip(v,names):
    s=ob[k-1]; M=lab==k; y0,y1=s[0].start,s[0].stop; xa,xb=s[1].start,s[1].stop; print(nm,'x',xa,xb,'y',y0,y1,'tall',y1-y0)
    out[nm]=dict(x0=xa,x1=xb,y0=y0,y1=y1)
tall=np.mean([o['y1']-o['y0'] for o in out.values()]); S=1.86/tall; print('metres a pixel',S)
UP=3
for (x0,k),nm in zip(v,names):
    o=out[nm]; pad=12; xa,xb,y0,y1=o['x0']-pad,o['x1']+pad,o['y0']-8,o['y1']+8; c=im.crop((xa,y0,xb,y1)); big=c.resize((c.width*UP,c.height*UP),Image.LANCZOS); big.save(f'{nm}.png'); a=np.asarray(big).astype(np.float32)/255; h=np.asarray(big.convert('HSV')).astype(np.float32)/255
    M=np.asarray(Image.fromarray(((lab==k)*255).astype(np.uint8)).crop((xa,y0,xb,y1)).resize(big.size,Image.BICUBIC))>127; Image.fromarray((M*255).astype(np.uint8)).save(f'{nm}_mask.png')
    l=a.mean(2); inner=nd.binary_erosion(M,iterations=7)
    # gold: much more saturated and warmer than the grey-brown round it
    sat=(a.max(2)-a.min(2)); warm=a[...,0]-a[...,2]; g=nd.gaussian_filter(warm,1.2)-nd.gaussian_filter(warm,14); gold=np.clip((g-.035)/.10,0,1)*M; gold[~inner]*=.35; Image.fromarray((gold*255).astype(np.uint8)).save(f'{nm}_gold.png')
    # grooves: dark ridges, strongest answer over three widths
    best=np.zeros_like(l)
    for sg in (1.6,2.8,4.6):
        Hxx=nd.gaussian_filter(l,sg,(0,2)); Hyy=nd.gaussian_filter(l,sg,(2,0)); Hxy=nd.gaussian_filter(l,sg,(1,1)); t=np.sqrt(((Hxx-Hyy)/2)**2+Hxy**2); e=(Hxx+Hyy)/2+t; best=np.maximum(best,np.clip(e,0,None)*sg**2)
    gr=np.clip(best/.09,0,1)*inner; Image.fromarray((gr*255).astype(np.uint8)).save(f'{nm}_groove.png')
    # strands: which way they run (angle of least change), smoothed
    gx,gy=nd.gaussian_filter(l,1.0,(0,1)),nd.gaussian_filter(l,1.0,(1,0)); J11,J22,J12=[nd.gaussian_filter(q,9) for q in (gx*gx,gy*gy,gx*gy)]; th=.5*np.arctan2(2*J12,J11-J22)+np.pi/2; coh=np.sqrt((J11-J22)**2+4*J12**2)/(J11+J22+1e-6); np.savez_compressed(f'{nm}_strands.npz',angle=th.astype(np.float16),sure=(coh*M).astype(np.float16))
    # half widths by height
    rows=[]; hh=M.shape[0]
    for q in np.linspace(0,1,94)[:-1]:
        y=int(8*UP+q*(hh-16*UP)); r=np.where(M[y])[0]
        if len(r)==0: continue
        cuts=np.where(np.diff(r)>3)[0]; runs=[(int(a_),int(b_)) for a_,b_ in zip(np.r_[r[0],r[cuts+1]],np.r_[r[cuts],r[-1]])]; rows.append((round(1.86*(1-q),3),[(round((a_/UP-pad-(o['x1']-o['x0'])/2)*S,4),round((b_/UP-pad-(o['x1']-o['x0'])/2)*S,4)) for a_,b_ in runs]))
    o.update(metres_per_pixel=S/UP,scale=UP,pad=pad,top=8,outline=rows)
json.dump(out,open('views.json','w'))
