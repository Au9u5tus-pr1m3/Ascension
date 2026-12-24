"""python3 headless.py NAME args... : plays project_NAME here in the PC's Linux shell, without a picture, about ten times faster than a clock. Keep it under 170 s.
One run at a time for everybody (this little machine has 4 GB of memory): if it says BUSY, call it again."""
import subprocess,os,sys,time,fcntl,collections
H=os.path.expanduser('~');W=H+'/w';B=H+'/mnt/Ascension/Claude Build';P=f'{B}/project_{sys.argv[1]}';G=W+'/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64'
t0=time.time();lk=open(W+'/headless.lock','w')
while True:
    try: fcntl.flock(lk,fcntl.LOCK_EX|fcntl.LOCK_NB);break
    except OSError:
        if time.time()-t0>75: print('BUSY: somebody else plays headless. Call again.');sys.exit(2)
        time.sleep(1)
D=f'{B}/test_head_{sys.argv[1]}';os.makedirs(D,exist_ok=True);env=dict(os.environ,DOTNET_ROOT=W+'/dotnet',XDG_DATA_HOME=D,DOTNET_CLI_TELEMETRY_OPTOUT='1');t=time.time()
for f in('live.log','play.log'): open(f'{P}/captures/{f}','w').close()
try: r=subprocess.run([G,'--headless','--audio-driver','Dummy','--fixed-fps','60','--path',P,'--']+sys.argv[2:],env=env,capture_output=True,text=True,errors='replace',timeout=172-(t-t0)-2);o=r.stdout+r.stderr;print('exit',r.returncode,f'{time.time()-t:.0f}s, waited {t-t0:.0f}s')
except subprocess.TimeoutExpired as e: o=((e.stdout or b'').decode(errors='replace')+(e.stderr or b'').decode(errors='replace'));print('TIMED OUT')
open(f'{P}/captures/headless.log','w').write(o)
c=collections.Counter(l.strip()[:170] for l in o.splitlines() if l.startswith(('ERROR','SCRIPT ERROR')) or 'xception' in l and 'Interop' not in l)
for l in open(f'{P}/captures/live.log').read().splitlines()[-24:]:
    if 'save ok' not in l: print(l[:190])
for l,n in c.most_common(8): print(n,l)
