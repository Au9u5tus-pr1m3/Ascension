import json, urllib.request, urllib.parse, sys
def get(u): return json.load(urllib.request.urlopen(urllib.request.Request('https://api.phylopic.org' + u, headers={'Accept': 'application/vnd.phylopic.v2+json', 'User-Agent': 'ascension-game-prologue/1.0'}), timeout=30))
b = get('/')['build']; print('build', b)
for name in sys.argv[1:]:
    try:
        n = get(f'/nodes?build={b}&filter_name={urllib.parse.quote(name.lower())}&page=0&embed_items=true'); it = n['_embedded']['items']
        if not it: print('--', name, 'no node'); continue
        u = it[0]['uuid']; r = get(f'/images?build={b}&filter_clade={u}&filter_license_by=false&filter_license_nc=false&filter_license_sa=false&page=0&embed_items=true')
        for i in r['_embedded']['items'][:24]:
            l = i['_links']; ras = l['rasterFiles']; vec = l.get('vectorFile'); print(name, '|', i['uuid'], '|', l['license']['href'], '|', i.get('attribution'), '|', l['specificNode'].get('title') if l.get('specificNode') else '', '|', ras[0]['sizes'], '|', ras[0]['href'], '|', vec['href'] if vec else '')
    except Exception as e: print('--', name, e)
