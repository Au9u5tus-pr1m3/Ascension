"""Runs in the Linux shell on Praj's PC. Applies every new source zip in order, compiles, imports, and copies the result to your own runnable project.
   python3 up2.py NAME [--build]        NAME is your prefix, e.g. sb; the project is project_NAME"""
import zipfile,os,sys,re,subprocess,time,json,fcntl,glob
H=os.path.expanduser('~'); W=H+'/w'; P=W+'/proj'; B=H+'/mnt/Ascension/Claude Build'; name=[a for a in sys.argv[1:] if not a.startswith('-')][0]; Q=f'{B}/project_{name}'; t0=time.time(); env=dict(os.environ,DOTNET_ROOT=W+'/dotnet',PATH=W+'/dotnet:'+os.environ['PATH'],DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1',DOTNET_CLI_HOME=W); G=W+'/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64'
os.makedirs(P,exist_ok=True); os.makedirs(Q+'/captures',exist_ok=True); lk=open(W+'/up.lock','w'); fcntl.flock(lk,fcntl.LOCK_EX); w=time.time()-t0
sf=W+'/applied.json'; st=json.load(open(sf)) if os.path.exists(sf) else {'zips':[],'top':{},'dirty':False,'imp':False}; done=set(st['zips']); top=st['top']; n=0; cs=st.get('dirty',False) or '--build' in sys.argv; imp=st.get('imp',False); parts={}
allz=sorted(z for z in os.listdir(B+'/sync') if re.match(r'p\d+\.zip$',z)); new=[z for z in allz if z not in done and int(z[1:5])>=st.get('from',0)]
def put(i,d,k):
    global n,cs,imp
    if top.get(i,0)>k: return
    p=os.path.join(P,i); os.makedirs(os.path.dirname(p),exist_ok=True); open(p,'wb').write(d); top[i]=k; n+=1; cs|=i.endswith(('.cs','.csproj')); imp|=i.endswith(('.glb','.png','.jpg','.ogg','.wav','.ttf','.import','.tscn','.tres','.gdshader','.gdshaderinc'))
for z in new:
    k=int(z[1:5])
    try: zf=zipfile.ZipFile(os.path.join(B,'sync',z))
    except Exception as e: print('bad zip',z,e); continue
    for i in zf.namelist():
        m=re.match(r'(.*)\.part(\d+)of(\d+)$',i); d=zf.read(i)
        if i=='.gone':
            for g in d.decode().split('\n'):
                if g and top.get(g,0)<=k and os.path.isfile(os.path.join(P,g)): os.remove(os.path.join(P,g)); cs=True
            continue
        if m: parts.setdefault((m[1],int(m[3])),{})[int(m[2])]=(d,k); continue
        put(i,d,k)
    done.add(z)
for (r,c),v in parts.items():
    if len(v)==c: put(r,b''.join(v[k][0] for k in sorted(v)),max(x[1] for x in v.values()))
    else: print('incomplete',r); [done.discard(z) for z in new if any(r in i for i in zipfile.ZipFile(os.path.join(B,'sync',z)).namelist())]
print(f'waited {w:.0f}s; new zips: {len(new)}; files in: {n}'); bad=False; st.update(zips=sorted(done),top=top,dirty=cs,imp=imp); json.dump(st,open(sf,'w'))
nums=sorted(int(z[1:5]) for z in allz if int(z[1:5])>=st.get('from',0)); gaps=[i for i in range(nums[0],nums[-1]) if i not in nums] if nums else []
if gaps: print('NOT SENT YET (whoever packed these should send them):',' '.join(f'p{i:04d}.zip' for i in gaps[-12:]))
if cs:
    r=subprocess.run(['dotnet','build','Ascension.csproj','-v','q','-clp:NoSummary','-p:UseSharedCompilation=false'],cwd=P,env=env,capture_output=True,text=True); e=sorted({l.replace(P+'/','') for l in r.stdout.splitlines() if ': error' in l}); bad=r.returncode!=0; print('compile:','FAILED, so the last good code stays in use' if bad else 'ok',f'{time.time()-t0:.0f}s'); print('\n'.join(x[:230] for x in e[:20])); st['dirty']=bad; json.dump(st,open(sf,'w'))
if imp:
    r=subprocess.run([G,'--headless','--path',P,'--import'],env=env,capture_output=True,text=True,timeout=160); e=[l for l in (r.stdout+r.stderr).splitlines() if re.match(r'(ERROR|SCRIPT ERROR|SHADER ERROR)',l)]; print('import:',f'{time.time()-t0:.0f}s',f'{len(e)} errors'); print('\n'.join(x[:200] for x in e[:8])); st['imp']=False; json.dump(st,open(sf,'w'))
ps=f'{W}/push_{name}.json'; old=json.load(open(ps)) if os.path.exists(ps) else {}; nw={}; m=0
for base,dirs,fs in os.walk(P):
    rel=os.path.relpath(base,P); dirs[:]=[d for d in dirs if not (rel=='.' and d in('obj','bin','out')) and not (rel=='.godot' and d in('editor','shader_cache')) and not (rel=='.godot/mono' and d=='metadata') and d!='obj']
    for f in fs:
        p=os.path.join(base,f); r=os.path.relpath(p,P)
        if r.endswith(('.md5','.pdb')) or (os.path.exists(p+'.import') and not r.endswith('.ttf')): continue
        s=os.stat(p); k=f'{s.st_size}:{s.st_mtime_ns}'
        if old.get(r)==k: nw[r]=k; continue
        t=os.path.join(Q,r); os.makedirs(os.path.dirname(t),exist_ok=True)
        try:
            with open(p,'rb') as a: d=a.read()
            with open(t,'wb') as b_: b_.write(d)
            nw[r]=k; m+=1
        except OSError as x: print('could not write',r,x)
json.dump(nw,open(ps,'w')); print(f'copied to project_{name}:',m,f'{time.time()-t0:.0f}s in all'); sys.exit(1 if bad else 0)
