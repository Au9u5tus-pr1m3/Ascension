"""sheet.py out.jpg cols width img..."""
import cv2,sys,numpy as np
frm='project'
if '--from' in sys.argv: i=sys.argv.index('--from'); frm='project_'+sys.argv[i+1]; del sys.argv[i:i+2]
o,c,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); C=f"/mnt/user-data/uploads/Ascension/Claude Build/{frm}/captures/"
im=[]
for p in sys.argv[4:]:
    a=cv2.imread(p if '/' in p else C+p+'.jpg')
    if a is None: a=np.zeros((9*w//16,w,3),np.uint8)
    im.append(cv2.resize(a,(w,int(a.shape[0]*w/a.shape[1])),interpolation=cv2.INTER_AREA))
h=max(a.shape[0] for a in im); im=[cv2.copyMakeBorder(a,0,h-a.shape[0],0,0,cv2.BORDER_CONSTANT) for a in im]
while len(im)%c: im.append(np.zeros_like(im[0]))
cv2.imwrite(o,cv2.vconcat([cv2.hconcat(im[i:i+c]) for i in range(0,len(im),c)]),[1,90])
