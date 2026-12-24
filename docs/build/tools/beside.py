"""His picture beside the same place now (his first one was cut out of the full picture, 1.3 times larger: measured on the round map, so ours is cut the same way): python3 beside.py OUT.jpg"""
import sys
from PIL import Image,ImageDraw,ImageFont
B='/home/claude/ascension/concepts/feedback/2026-12-24/'; A='/mnt/user-data/uploads/Ascension/Claude Build/project_lead/captures/after_v4/'
R=[('Camera inside the ship','1_camera_inside_the_ship.jpg','a1_c.jpg',None,(133,185,1723,1016)),('Hangar doors, coming home','2_hangar_doors.jpg','g63.jpg',None,None),('Lander and its sign','3_lander_marker.jpg','a3_a.jpg',None,(470,330,1430,870)),
('Hands in the chair','4_hands_in_the_chair.jpg','a4_a.jpg',None,(40,60,1560,915)),('Looking out of the lab','5_hollow_hull_through_window.jpg','a5_a.jpg',None,None),('Cover of the launch switch','6_launch_cover.jpg','a6_a.jpg',None,(420,380,1380,920))]
W,H,T=960,540,64; F='/home/claude/ascension/game/Ascension/assets/fonts/'; import glob; ff=[f for f in glob.glob(F+'*') if 'SemiBold' in f or 'Bold' in f] or glob.glob(F+'*.ttf'); f=ImageFont.truetype(sorted(ff)[0],36)
def fit(p,c):
    im=Image.open(p).convert('RGB'); im=im.crop(c) if c else im; k=max(W/im.width,H/im.height) if im.width/im.height>1.35 else min(W/im.width,H/im.height); im=im.resize((round(im.width*k),round(im.height*k)),Image.LANCZOS); o=Image.new('RGB',(W,H),(10,9,8)); o.paste(im,((W-im.width)//2,(H-im.height)//2)); return o
S=Image.new('RGB',(W*2+12,(H+T)*len(R)+T),(16,14,12)); d=ImageDraw.Draw(S); d.text((24,12),'Your picture',fill=(200,190,175),font=f); d.text((W+36,12),'Now',fill=(255,190,90),font=f)
for i,(t,b,a,cb,ca) in enumerate(R):
    y=T+i*(H+T); S.paste(fit(B+b,cb),(0,y)); S.paste(fit(A+a,ca),(W+12,y)); d.text((24,y+H+10),t,fill=(235,228,215),font=f)
S.save(sys.argv[1],quality=88); print(S.size)
