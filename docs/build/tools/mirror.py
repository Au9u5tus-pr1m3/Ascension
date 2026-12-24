#!/usr/bin/env python3
# mirror.py DEST : bring a copy of the game up to date by content, not by date (cp -u kept old files when their date was newer)
import sys, os, shutil, filecmp
src='/home/claude/ascension/game/Ascension'; dst=sys.argv[1]; n=0
for top in ['assets','data','materials','scenes','shaders','src','project.godot','Ascension.csproj']:
    a=os.path.join(src,top)
    files=[a] if os.path.isfile(a) else [os.path.join(r,f) for r,_,fs in os.walk(a) for f in fs]
    for f in files:
        t=os.path.join(dst,os.path.relpath(f,src))
        try: s=os.stat(f)
        except FileNotFoundError: continue
        if f.endswith('.import') and os.path.exists(t) and set(l for l in open(f).read().split('[params]')[-1].split('\n') if '=' in l) <= set(l for l in open(t).read().split('[params]')[-1].split('\n') if '=' in l): continue
        try:
            q=os.stat(t)
            if q.st_size==s.st_size and (int(q.st_mtime)==int(s.st_mtime) or filecmp.cmp(f,t,False)): continue
        except FileNotFoundError: os.makedirs(os.path.dirname(t),exist_ok=True)
        try: shutil.copy2(f,t); n+=1
        except FileNotFoundError: pass
print('mirrored',n)
