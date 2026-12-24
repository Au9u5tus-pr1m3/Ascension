"""Collects what must be put into the exported game on the PC: plain files that changed (data, shaders, markers, settings). Models, sounds and pictures are left as the PC has them, and named if their source changed."""
import json,zipfile,sys,subprocess
src=open('/home/claude/tools/pckd.py').read().split("m=sys.argv[1]")[0]; exec(src)
old=json.load(open('/home/claude/xport/pc_index.json')); P='/home/claude/xport/out/Ascension.pck'; new=parse(P); by={f[0]:f for f in old['files']}; f=open(P,'rb'); z=zipfile.ZipFile('/mnt/user-data/outputs/sync/repl.zip','w',zipfile.ZIP_DEFLATED); got=[]
for n,o,s,md,fl in new['files']:
    q=by.get(n)
    if n.startswith('.godot/') or n.endswith(('.import','.cs')) or (q and q[2]==s and q[3]==md): continue
    f.seek(o); z.writestr(n,f.read(s)); got.append(n)
z.close(); print('to replace:',got)
r=subprocess.run(['git','-C','/home/claude/ascension','log','-1','--format=%h %cd','--date=format:%H:%M'],capture_output=True,text=True).stdout; print('last commit',r.strip())
print('models, sounds or scenes changed since that commit:',[l for l in subprocess.run(['git','-C','/home/claude/ascension','status','--short'],capture_output=True,text=True).stdout.splitlines() if l.endswith(('.glb','.ogg','.wav','.png','.jpg','.tscn','.ttf','.tres'))])
