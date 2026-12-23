"""
Puts what art/crawl_pc.py brought back (sync/crawl.zip, staged) into the project here:   python3 art/crawl_home.py [zip]
A stop is only replaced when the model here is the very one that was measured; its .json only gets the notes about the holes. Otherwise it is named as STALE: pack it, and measure again.
"""
import zipfile, json, hashlib, os, sys
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'models'); z = zipfile.ZipFile(sys.argv[1] if len(sys.argv) > 1 else '/mnt/user-data/uploads/Ascension/Claude Build/sync/crawl.zip'); md = lambda b: hashlib.md5(b).hexdigest(); W = json.loads(z.read('crawler_ways.json')); done, same, stale = [], [], []; have = set(z.namelist())
for id, s in W['stops'].items():
    g = f'{A}/ark/{id}.glb'
    if not os.path.exists(g): continue
    here = md(open(g, 'rb').read())
    if here == s.get('m', '')[:32]: same.append(id); continue
    J = json.loads(z.read(f'ark/{id}.json')) if f'ark/{id}.json' in have else {}
    if here not in J.get('bored_from', []): stale.append(id); continue
    open(g + '.new', 'wb').write(z.read(f'ark/{id}.glb')); os.replace(g + '.new', g); j = g[:-4] + '.json'; H = json.load(open(j)); H['bored'], H['bored_from'] = J['bored'], J['bored_from']; json.dump(H, open(j + '.new', 'w')); os.replace(j + '.new', j); done.append(id)
p = f'{A}/props/crawler_ways.json'; open(p + '.new', 'wb').write(z.read('crawler_ways.json')); os.replace(p + '.new', p); print('drilled now:', ' '.join(done) or '-', '\nthe same already:', ' '.join(same) or '-', '\nSTALE, built again since:', ' '.join(stale) or '-')
