"""python3 sheet.py OUT COLS WIDTH [--gain g] name name ... : pictures from project_lead/captures on one sheet, brightened when asked"""
import sys,os
from PIL import Image,ImageDraw
a=sys.argv[1:]; g=0
if '--gain' in a: i=a.index('--gain'); g=float(a[i+1]); del a[i:i+2]
out,c,w=a[0],int(a[1]),int(a[2]); n=a[3:]; D=os.path.expanduser('~')+'/mnt/Ascension/Claude Build/project_lead/captures/'; I=[]
for x in n:
    p=D+x+('' if x.endswith(('.jpg','.png')) else '.jpg')
    if not os.path.exists(p): print('missing',x); continue
    im=Image.open(p).convert('RGB'); im=im.resize((w,w*im.height//im.width),Image.LANCZOS)
    if g: im=im.point([min(255,int(255*((i/255)*g)**.62)) for i in range(256)]*3)
    ImageDraw.Draw(im).text((8,6),x,fill=(255,230,80)); I.append(im)
h=max(i.height for i in I); r=(len(I)+c-1)//c; S=Image.new('RGB',(w*c,h*r))
for k,i in enumerate(I): S.paste(i,(k%c*w,k//c*h))
S.save(D+out+'.jpg',quality=90); print(out,S.size)
