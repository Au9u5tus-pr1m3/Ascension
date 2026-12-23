"""Writes docs/story/05_first_expedition_lines.md from the line files, so Praj can record from it. Run it again after changing a line."""
import json,os
H=os.path.dirname(os.path.abspath(__file__)); G=os.path.join(H,'..','..','data'); O=os.path.join(H,'..','..','..','..','docs','story','05_first_expedition_lines.md')
heads={'wk':'Waking in the pod','fw':'First walk to the bridge','br':'On the bridge','ls':'The ear in the crown','pl':'Choosing the gate and the burn','la':'Launch','cr':'Under way','cb':'The cabin','sl':'Sleep','bk':'Braking at the gate','cx':'The crossing','ar':'Arrival on the far side','rc':'Calling everyone back','rx':'The crossing home','hw':'The way home','hm':'Neptune again','gr':'The Grove','fr':'After it all','jb':'Jobs on the way','ld':'Going down to a world','sv':'The survey'}
join={'gl':'fw'}
L=[l for f in ('lines.json','lines_jobs.json','lines_survey.json','lines_land.json') for l in json.load(open(os.path.join(G,f)))]; by={}
for l in L: k=l['id'].split('_')[0]; by.setdefault(join.get(k,k),[]).append(l)
o=['# Lines of the first expedition','',f'{len(L)} lines: {sum(l["who"]=="ATLAS" for l in L)} for Atlas, {sum(l["who"]=="NOAH" for l in L)} for Noah. Until a line is recorded the game shows it as a caption.','',
'**To hear a recording in the game:** name the file after the line (`wk_1.mp3`, or `.ogg` or `.wav`) and put it in a folder called `voice` beside `Ascension.exe`. It plays the next time the line comes up. Nothing has to be rebuilt, and you can add them one at a time.','',
'Numbers and names are never spoken; the game shows them. The prologue has its own finished sound file and is not in this list.','','Made from the game\'s line files by `art/story/lines_doc.py`; change a line there, not here.','']
for k,v in by.items():
    o+=[f'## {heads.get(k,k)}','','| File | Who | Line | How |','|---|---|---|---|']
    for l in v: o.append(f'| `{l["id"]}` | {l["who"].title()} | {l["text"].replace("|","/")} | {l.get("note","").replace("|","/")} |')
    o.append('')
open(O,'w').write('\n'.join(o)); print(O,len(L))
