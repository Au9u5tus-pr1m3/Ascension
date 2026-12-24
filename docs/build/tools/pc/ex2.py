"""Exports the Windows game straight into a folder under Claude Build, so the Linux shell's small disk is not used: python3 ex2.py "Folder name" """
import subprocess,os,sys,time,fcntl
H=os.path.expanduser('~'); W=H+'/w'; P=W+'/proj'; B=H+'/mnt/Ascension/Claude Build/'+sys.argv[1]; G=W+'/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64'; t=time.time()
env=dict(os.environ,DOTNET_ROOT=W+'/dotnet',PATH=W+'/dotnet:'+os.environ['PATH'],DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1',DOTNET_CLI_HOME=W,TMPDIR=W+'/tmpx'); os.makedirs(B,exist_ok=True); os.makedirs(W+'/tmpx',exist_ok=True)
lk=open(W+'/up.lock','w'); fcntl.flock(lk,fcntl.LOCK_EX)
try: r=subprocess.run([G,'--headless','--path',P,'--export-release','Windows',B+'/Ascension.exe'],env=env,capture_output=True,text=True,timeout=172); L=(r.stdout+r.stderr).splitlines(); print('exit',r.returncode,f'{time.time()-t:.0f}s')
except subprocess.TimeoutExpired as e: L=((e.stdout or b'').decode()+(e.stderr or b'').decode()).splitlines(); print('TIMED OUT')
print('\n'.join(x[:200] for x in L if 'ERROR' in x or 'rror:' in x)[:1800]); print('\n'.join(x[:160] for x in L[-5:])); os.system(f'du -sh "{B}"; ls -la "{B}" | head -8')
