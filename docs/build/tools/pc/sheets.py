"""python3 sync/sheets.py PREFIX FROM TO COLS ROWS WIDTH OUT : pictures pt_NNN_* from captures on several sheets, with their names"""
import sys,os,glob
from PIL import Image,ImageDraw
pre,a,b,c,r,w,out=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4]),int(sys.argv[5]),int(sys.argv[6]),sys.argv[7]
D=os.path.expanduser('~')+'/mnt/Ascension/Claude Build/project_lead/captures/'; F=sorted(glob.glob(D+pre+'*.jpg')); F=[f for f in F if a<=int(os.path.basename(f).split('_')[1])<=b]; k=0
while F:
    P,F=F[:c*r],F[c*r:]; I=[]
    for p in P:
        im=Image.open(p).convert('RGB'); im=im.resize((w,w*im.height//im.width),Image.LANCZOS); ImageDraw.Draw(im).text((6,im.height-14),os.path.basename(p)[3:-4],fill=(90,255,120)); I.append(im)
    h=max(i.height for i in I); S=Image.new('RGB',(w*c,h*((len(I)+c-1)//c)))
    for n,i in enumerate(I): S.paste(i,(n%c*w,n//c*h))
    S.save(D+f'{out}_{k}.jpg',quality=88); print(f'{out}_{k}.jpg',S.size); k+=1
