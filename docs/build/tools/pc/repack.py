"""Makes a new data file of the game out of an old one, without the engine: python3 repack.py OLD.pck NEW.pck [-DROP_PREFIX ...] [PATH_IN_GAME=FILE ...]
For a build in which only code (Ascension.dll) and a few loose files changed. Imported things go in as .godot/imported/NAME-HASH.EXT beside their .import file. Format: Godot 4.8, version 2 to 4."""
import sys, os, re, struct, hashlib
old, new, rest = sys.argv[1], sys.argv[2], sys.argv[3:]; drop = [a[1:] for a in rest if a.startswith('-')]; add = dict(a.split('=', 1) for a in rest if not a.startswith('-'))
f = open(old, 'rb'); U = lambda s: struct.unpack('<' + s, f.read(struct.calcsize('<' + s))); magic, ver, ma, mi, pa, flags, base = *U('6I'), *U('Q'); assert magic == 0x43504447 and ver in (2, 3, 4) and not flags & 1, (hex(magic), ver, flags); do = U('Q')[0] if ver >= 3 else None; hdr = f.tell(); res = f.read(64); f.seek(do if do is not None else hdr + 64); n = U('I')[0]; F = []
for _ in range(n): l = U('I')[0]; raw = f.read(l); p = raw.rstrip(b'\0').decode(); o, s = U('2Q'); m = f.read(16); fl = U('I')[0]; F.append([p, o, s, m, fl])
print(f'version {ver}, made by {ma}.{mi}.{pa}, flags {flags}, {n} files, first names: {[x[0] for x in F[:2]]}'); bare = lambda p: p.removeprefix('res://'); pre = 'res://' if F[0][0].startswith('res://') else ''
names = {bare(x[0]) for x in F}; gone = [x for x in F if any(bare(x[0]).startswith(d) for d in drop)]
# what was imported from a dropped file goes too
def text(x): f.seek(base + x[1]); return f.read(x[2]).decode('utf8', 'ignore')
more = {bare(q) for x in gone if x[0].endswith('.import') for q in re.findall(r'"(res://\.godot/imported/[^"]+)"', text(x))}; gone += [x for x in F if bare(x[0]) in more and x not in gone]; out = {x[0] for x in gone}; keep = [x for x in F if x[0] not in out and bare(x[0]) not in add]
print('dropped', len(gone), f'{sum(x[2] for x in gone) / 1e6:.1f} MB; replaced', [a for a in add if a in names], 'new', [a for a in add if a not in names])
if new == '-': [print(f'{x[2]:>10} {x[0]}') for x in gone]; sys.exit()
g = open(new, 'wb'); g.write(struct.pack('<6IQ', magic, ver, ma, mi, pa, flags | 2, 0)); pd = g.tell()
if ver >= 3: g.write(struct.pack('<Q', 0))
g.write(res); D = []
def align():
    k = -g.tell() % 32; g.write(b'\0' * k)
if ver == 2: sys.exit('version 2 keeps its list in front: not written here')
align(); b0 = g.tell(); base0 = base        # with a relative base every offset counts from file_base
for p, o, s, m, fl in keep:
    align(); at = g.tell() - b0; f.seek(base0 + o); left = s
    while left: b = f.read(min(left, 1 << 24)); assert b, p; g.write(b); left -= len(b)
    D.append((p, at, s, m, fl))
for p, src in add.items(): align(); at = g.tell() - b0; b = open(src, 'rb').read(); g.write(b); D.append((pre + p, at, len(b), hashlib.md5(b).digest(), 0))
align(); dpos = g.tell(); g.write(struct.pack('<I', len(D)))
for p, at, s, m, fl in D: q = p.encode(); q += b'\0' * (-len(q) % 4); g.write(struct.pack('<I', len(q)) + q + struct.pack('<2Q', at, s) + m + struct.pack('<I', fl))
g.seek(24); g.write(struct.pack('<Q', b0)); g.seek(pd); g.write(struct.pack('<Q', dpos)); g.close(); print('written', len(D), 'files', f'{os.path.getsize(new) / 1e6:.0f} MB')
