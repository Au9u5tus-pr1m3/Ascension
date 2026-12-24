"""
Measures the stops for the crawlers in the Linux shell on Praj's PC, in its own folder, and packs what came out. See docs/build/MODULES.md.

    cd "$HOME/mnt/Ascension/Claude Build"; python3 crawl_pc.py [stops]        again and again until it says ALL MEASURED

It takes art/ from sync/art_crawl.zip and the stops from the shared project (~/w/proj), which it only reads. Results: sync/crawl.zip, for art/crawl_home.py.
"""
import os, sys, json, hashlib, zipfile, subprocess, time
H = os.path.expanduser('~'); P = H + '/w/proj/assets/models'; B = H + '/mnt/Ascension/Claude Build'; G = H + '/w/crawl/game'; A = G + '/assets/models'; t0 = time.time(); md = lambda f: hashlib.md5(open(f, 'rb').read()).hexdigest()
for d in (G + '/art', A + '/ark', A + '/props'): os.makedirs(d, exist_ok=True)
z = B + '/sync/art_crawl.zip'
if os.path.exists(z): zipfile.ZipFile(z).extractall(G + '/art')
# the stops are links into the shared project until one is drilled; a drilled one is kept only while the one it was made from is still the newest
for f in sorted(os.listdir(P + '/ark')):
    if not f.endswith(('.glb', '.json')): continue
    d, src = f'{A}/ark/{f}', f'{P}/ark/{f}'; j = d.rsplit('.', 1)[0] + '.json'; g = src.rsplit('.', 1)[0] + '.glb'
    if os.path.lexists(d) and not os.path.islink(d):
        if os.path.exists(g) and os.path.exists(j) and not os.path.islink(j) and md(g) in json.load(open(j)).get('bored_from', []): continue
        os.unlink(d)
    if os.path.lexists(d): os.unlink(d)
    os.symlink(src, d)
for f in ('crawler.glb', 'crawler_port.glb', 'carrier.glb'):
    d = f'{A}/props/{f}'; os.path.lexists(d) and os.unlink(d); os.symlink(f'{P}/props/{f}', d)
w = A + '/props/crawler_ways.json'
if not os.path.exists(w) and os.path.exists(P + '/props/crawler_ways.json'): open(w, 'wb').write(open(P + '/props/crawler_ways.json', 'rb').read())
r = subprocess.run(['python3', 'ext_crawl_fit.py', *(sys.argv[1:] or ['--changed']), '--minutes', '2.55'], cwd=G + '/art', env=dict(os.environ, PYTHONWARNINGS='ignore'), capture_output=True, text=True); print('\n'.join(l[:230] for l in (r.stdout + r.stderr[-900:]).splitlines()))
with zipfile.ZipFile(B + '/sync/crawl.zip', 'w', zipfile.ZIP_DEFLATED, compresslevel=1) as q:
    n = 0
    for f in sorted(os.listdir(A + '/ark')):
        if not os.path.islink(f'{A}/ark/{f}'): q.write(f'{A}/ark/{f}', 'ark/' + f); n += 1
    q.write(w, 'crawler_ways.json')
print(f'exit {r.returncode}, {n // 2} drilled stops, {os.path.getsize(B + "/sync/crawl.zip") / 1e6:.0f} MB in sync/crawl.zip, {time.time() - t0:.0f}s')
