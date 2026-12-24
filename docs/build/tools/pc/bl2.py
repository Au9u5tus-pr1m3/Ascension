"""Runs a model script in the Linux shell on Praj's PC (4 cores, nobody queues there). One call may take at most 170 seconds.
   python3 bl2.py NAME mod_stacks.py [args]      NAME is your prefix. Takes art/ from sync/art_NAME.zip, puts every file the script wrote into sync/built_NAME.zip"""
import os,sys,zipfile,subprocess,time,glob
H=os.path.expanduser('~'); W=H+'/w'; B=H+'/mnt/Ascension/Claude Build'; name=sys.argv[1]; P=f'{W}/bl_{name}'; t0=time.time(); G=P+'/game'; os.makedirs(G,exist_ok=True)
os.makedirs(G+'/art',exist_ok=True)
z=f'{B}/sync/art_{name}.zip'
if os.path.exists(z): zipfile.ZipFile(z).extractall(G+'/art')
os.makedirs(P+'/site',exist_ok=True); open(P+'/site/sitecustomize.py','w').write('''import builtins,os
_o=builtins.open
def open(f,mode='r',*a,**k):
    if isinstance(f,(str,bytes,os.PathLike)) and any(c in mode for c in 'wxa+') and os.path.islink(f):
        d=_o(f,'rb').read() if ('a' in mode or '+' in mode) and 'w' not in mode else None; os.unlink(f)      # never write through a link into the shared project
        if d is not None: _o(f,'wb').write(d)
    return _o(f,mode,*a,**k)
builtins.open=open
''')
# the script sees the project's own assets, read through links, and writes beside them
A=G+'/assets'
if not os.path.exists(A):
    for base,dirs,fs in os.walk(W+'/proj/assets'):
        r=os.path.relpath(base,W+'/proj/assets'); os.makedirs(os.path.join(A,r),exist_ok=True)
        for f in fs:
            if not f.endswith('.import'): os.symlink(os.path.join(base,f),os.path.join(A,r,f))
before={p:os.stat(p).st_mtime for p in glob.glob(A+'/**/*',recursive=True) if os.path.isfile(p) and not os.path.islink(p)}
env=dict(os.environ,PYTHONPATH=P+'/site:'+G+'/art',GAME=G); r=subprocess.run([W+'/bpyenv/bin/python']+sys.argv[2:],cwd=G+'/art',env=env,timeout=168); n=0; o=f'{B}/sync/built_{name}.zip'
with zipfile.ZipFile(o,'w',zipfile.ZIP_DEFLATED,compresslevel=1) as zf:
    for p in glob.glob(A+'/**/*',recursive=True):
        if os.path.isfile(p) and not os.path.islink(p) and before.get(p)!=os.stat(p).st_mtime: zf.write(p,os.path.relpath(p,G)); n+=1
print(f'exit {r.returncode}, {n} files written, {time.time()-t0:.0f}s, {os.path.getsize(o)/1e6:.1f} MB in built_{name}.zip')
