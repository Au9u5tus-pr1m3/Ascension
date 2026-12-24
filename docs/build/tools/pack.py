"""Packs changed source files (code, scenes, models, sounds, pictures) into zips for the PC, which imports and compiles them there. Prints the zip names."""
import os,hashlib,json,zipfile,sys,fcntl,subprocess
G='/home/claude/ascension/game/Ascension'; OUT='/mnt/user-data/outputs/sync'; ST='/home/claude/tools/pack_state.json'
lk=open('/tmp/ascension-pack.lock','w'); fcntl.flock(lk,fcntl.LOCK_EX); subprocess.run(['python3','/home/claude/tools/imports.py'],check=False)
os.makedirs(OUT,exist_ok=True); old=json.load(open(ST)) if os.path.exists(ST) and '--all' not in sys.argv else {}; new={}; ch=[]
for base,dirs,fs in os.walk(G):
    dirs[:]=[d for d in dirs if d not in('.godot','art','out','bin','obj','tests','__pycache__')]
    for f in fs:
        p=os.path.join(base,f); r=os.path.relpath(p,G)
        if r.endswith(('.md5','.pdb','.uid.tmp','.blend','.blend1','.tmp')): continue
        st=os.stat(p); k=f'{st.st_size}:{int(st.st_mtime)}'
        if old.get(r,{}).get('k')==k: new[r]=old[r]; continue
        h=hashlib.md5(open(p,'rb').read()).hexdigest(); new[r]={'k':k,'h':h}
        if old.get(r,{}).get('h')!=h: ch.append((r,p,st.st_size))
gone=[r for r in old if r not in new]
ch.sort(key=lambda x:-x[2]); n=int(open(OUT+'/.n').read()) if os.path.exists(OUT+'/.n') else 0; zs=[]; cur=None; size=0
for r,p,s in ch:
    if s>22_000_000:
        d=open(p,'rb').read()
        for i in range(0,len(d),20_000_000): n+=1; z=f'{OUT}/p{n:04d}.zip'; zf=zipfile.ZipFile(z,'w',zipfile.ZIP_STORED); zf.writestr(f'{r}.part{i//20_000_000:03d}of{(len(d)-1)//20_000_000+1:03d}',d[i:i+20_000_000]); zf.close(); zs.append(z)
        continue
    if cur is None or size+s>21_000_000:
        if cur: cur.close()
        n+=1; z=f'{OUT}/p{n:04d}.zip'; cur=zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED,compresslevel=1); zs.append(z); size=0
    cur.write(p,r); size+=s
if gone and cur is None: n+=1; z=f'{OUT}/p{n:04d}.zip'; cur=zipfile.ZipFile(z,'w'); zs.append(z)
if gone: cur.writestr('.gone','\n'.join(gone))
if cur: cur.close()
open(OUT+'/.n','w').write(str(n)); json.dump(new,open(ST,'w')); print(len(ch),'files,',round(sum(os.path.getsize(z) for z in zs)/1e6,1),'MB'); print(' '.join(os.path.basename(z) for z in zs) or 'nothing to send')
