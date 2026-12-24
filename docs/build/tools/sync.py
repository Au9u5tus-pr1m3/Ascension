"""Packs what changed since the last sync into zips for Praj's PC. Prints the zip names."""
import os,hashlib,json,zipfile,sys,glob
G='/home/claude/ascension/game/Ascension'; OUT='/mnt/user-data/outputs/sync'; ST='/home/claude/tools/sync_state.json'
os.makedirs(OUT,exist_ok=True); old=json.load(open(ST)) if os.path.exists(ST) and '--all' not in sys.argv else {}
files=[]
for base,dirs,fs in os.walk(G):
    rel=os.path.relpath(base,G); top=rel.split('/')[0]
    if top in('art','out','bin','obj','tests') or '/obj' in '/'+rel or rel.startswith('.godot/editor') or rel.startswith('.godot/mono/metadata') or '.godot/shader_cache' in rel or '__pycache__' in rel: continue
    for f in fs:
        p=os.path.join(base,f); r=os.path.relpath(p,G)
        if r.startswith('.godot/') and not (r.startswith('.godot/imported/') or r.startswith('.godot/mono/temp/bin/') or r in('.godot/uid_cache.bin','.godot/global_script_class_cache.cfg','.godot/extension_list.cfg')): continue
        if r.endswith(('.md5','.pdb','.csproj','.slnx')) : continue
        if os.path.exists(p+'.import') and not r.startswith('assets/fonts'): continue   # the imported copy is used
        files.append((r,p))
new={}; ch=[]
for r,p in files:
    st=os.stat(p); k=f'{st.st_size}:{int(st.st_mtime)}'
    if old.get(r,{}).get('k')==k: new[r]=old[r]; continue
    h=hashlib.md5(open(p,'rb').read()).hexdigest(); new[r]={'k':k,'h':h}
    if old.get(r,{}).get('h')!=h: ch.append((r,p,st.st_size))
ch.sort(key=lambda x:-x[2]); n=int(open(OUT+'/.n').read()) if os.path.exists(OUT+'/.n') else 0; zs=[]; cur=None; size=0
for r,p,s in ch:
    if s>22_000_000:   # split big files
        d=open(p,'rb').read()
        for i in range(0,len(d),20_000_000):
            n+=1; z=f'{OUT}/s{n:04d}.zip'; zf=zipfile.ZipFile(z,'w',zipfile.ZIP_STORED); zf.writestr(f'{r}.part{i//20_000_000:03d}of{(len(d)-1)//20_000_000+1:03d}',d[i:i+20_000_000]); zf.close(); zs.append(z)
        continue
    if cur is None or size+s>19_000_000: 
        if cur: cur.close()
        n+=1; z=f'{OUT}/s{n:04d}.zip'; cur=zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED,compresslevel=1); zs.append(z); size=0
    cur.write(p,r); size+=s
if cur: cur.close()
open(OUT+'/.n','w').write(str(n)); json.dump(new,open(ST,'w')); tot=sum(os.path.getsize(z) for z in zs)
print(len(ch),'files,',len(zs),'zips,',round(tot/1e6,1),'MB'); print(' '.join(os.path.basename(z) for z in zs))
