"""
Ground surfaces for the landing sites. land_tex.c works out the shapes, this file colours them and packs them.
    python3 art/land_textures.py living|ice|ember|all [size]
Writes assets/textures/land/<world>_a.jpg (colour) and <world>_n.jpg (red, green: slope; blue: height), each a sheet of square tiles read as a
texture array, and prints the height range of each tile in metres for src/Land/LandLook.cs.
"""
import ctypes, numpy as np, cv2, os, subprocess, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', 'assets', 'textures', 'land'); SO = '/tmp/land_tex.so'
def lib():
    src = os.path.join(HERE, 'land_tex.c')
    if not os.path.exists(SO) or os.path.getmtime(SO) < os.path.getmtime(src): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', '-o', SO, src, '-lm'], check=True)
    return ctypes.CDLL(SO)
L = lib()
def make(name, n):
    a = [np.zeros((n, n), np.float32) for _ in range(4)]; getattr(L, name)(n, *[x.ctypes.data_as(ctypes.POINTER(ctypes.c_float)) for x in a]); return a
def blur(a, r):
    p = int(r * 3) + 2; b = np.pad(a, ((p, p), (p, p)) + ((0, 0),) * (a.ndim - 2), mode='wrap'); return cv2.GaussianBlur(b, (0, 0), r)[p:-p, p:-p]
def rgb(h): h = h.lstrip('#'); c = np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)]) / 255.; return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def mixc(a, b, t): return a + (b - a) * np.clip(t, 0, 1)[..., None]
def step(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
def srgb(a): a = np.clip(a, 0, 1); return np.where(a <= .0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
def tone(n, seed, k=3, oct=5):
    """Broad seamless blotches, 0 to 1."""
    r = np.random.default_rng(seed); s = np.zeros((n, n), np.float32); w = 0
    for o in range(oct): m = k * 2 ** o; g = r.random((m, m)).astype(np.float32); p = cv2.resize(np.pad(g, 2, mode='wrap'), None, fx=n / m, fy=n / m, interpolation=cv2.INTER_CUBIC); e = int(round(2 * n / m)); s += p[e:e + n, e:e + n] * .55 ** o; w += .55 ** o
    s /= w; return np.clip((s - s.mean()) / (s.std() * 4.4) + .5, 0, 1)
def finish(z, col, size, cavity=(2.2, 9.), dark=.55, edge=.30):
    """Shade the hollows, lighten the worn edges, and work out the slopes."""
    n = len(z); px = size / n; c1 = (z - blur(z, cavity[0])) / px; c2 = (z - blur(z, cavity[1])) / px; k = np.clip(c1 * .16 + c2 * .05, -1, 1); col = col * (1 + np.where(k < 0, k * dark, k * edge))[..., None]
    gx = (np.roll(z, -1, 1) - np.roll(z, 1, 1)) / (2 * px); gy = (np.roll(z, -1, 0) - np.roll(z, 1, 0)) / (2 * px); l = np.sqrt(1 + gx * gx + gy * gy); lo, hi = np.percentile(z, [.3, 99.8]); print(f'    height {hi - lo:.4f} m over a tile of {size} m'); return srgb(col), np.stack([-gx / l * .5 + .5, -gy / l * .5 + .5, np.clip((z - lo) / (hi - lo), 0, 1)], -1), float(hi - lo)

# ---------------------------------------------------------------- the living world
def rock(n):
    z, crack, broke, g = make('rock', n); t, t2, t3 = tone(n, 1), tone(n, 2, 5), tone(n, 3, 2); c = mixc(rgb('#3b3937'), rgb('#57524c'), t); c = mixc(c, rgb('#2c2c2e'), step(.5, .9, t2) * .8); c = mixc(c, rgb('#6d4a34'), step(.62, .92, t3 * .7 + crack * .35) * .55); c = mixc(c, rgb('#8b857a'), step(.66, .95, tone(n, 4, 7) * .75 + g * .25) * .45); c = c * (.80 + .40 * g)[..., None]; c = mixc(c, rgb('#151414'), crack * .75); return finish(z, c, 4.)
def cliff(n):
    z, joint, bed, g = make('cliff', n); t = tone(n, 11); c = mixc(rgb('#33312f'), rgb('#615a51'), bed); c = mixc(c, rgb('#7a5238'), step(.70, .95, bed * .6 + t * .4) * .7); c = mixc(c, rgb('#26262a'), step(.75, .2, bed) * .5 * t); c = mixc(c, rgb('#928a7b'), step(.70, .95, tone(n, 12, 4) * .7 + g * .3) * .35); run = blur(tone(n, 13, 24, 2), 1.); run = cv2.resize(np.tile(run.mean(0, keepdims=True), (n, 1)).astype(np.float32), (n, n)); c = c * (.86 + .30 * step(.35, .65, run) * t)[..., None]; c = c * (.80 + .40 * g)[..., None]; c = mixc(c, rgb('#131212'), joint * .7); return finish(z, c, 6.)
def shingle(n):
    z, who, big, g = make('shingle', n); pal = [rgb(x) for x in ('#3a3938', '#4b4846', '#2b2b2d', '#5e5850', '#3f3b38', '#5c4a40', '#7d776c', '#343437')]; k = (who * 7.999).astype(int); c = np.array(pal)[k]; c = c * (.72 + .5 * np.modf(who * 53.7)[0] * .8 + .16 * g)[..., None]; c = mixc(c, rgb('#191817'), step(.12, 0, big) * .6); return finish(z, c, 1.8, (3., 14.), .8, .15)
def sand(n):
    z, chip, who, g = make('sand', n); t = tone(n, 31); c = mixc(rgb('#2b2826'), rgb('#443d36'), t); c = c * (.72 + .56 * g)[..., None]; c = mixc(c, rgb('#5d5043'), step(.55, .9, blur(z, 3.) * 0 + tone(n, 32, 6)) * .35); s = mixc(rgb('#413d3a'), rgb('#8d8475'), step(.70, 1, who)); s = mixc(s, rgb('#1d1c1d'), step(.35, .0, who)); c = c + (s - c) * (step(.3, .7, chip) * .9)[..., None]; return finish(z, c, 2.4, (2., 12.), .5, .2)
def soil(n):
    z, kind, who, w = make('soil', n); th = kind > 1.5; st = np.where(th, kind - 2, kind); t = tone(n, 41); c = mixc(rgb('#35261c'), rgb('#5e4230'), w * .7 + t * .3); c = mixc(c, rgb('#2a211b'), step(.55, .15, w) * .7); c = mixc(c, rgb('#75543b'), step(.72, .95, tone(n, 42, 6)) * .4); s = mixc(rgb('#38332f'), rgb('#7b7063'), who); c = c + (s - c) * step(.3, .7, st)[..., None]; h = mixc(rgb('#6b5236'), rgb('#a08258'), np.modf(who * 9.1 + t)[0]); c = c + (h - c) * (th * .80)[..., None]; return finish(z, c, 2.6, (2.2, 10.), .6, .25)
def mat(n):
    z, seam, who, tip = make('mat', n); t = tone(n, 51); c = mixc(rgb('#414412'), rgb('#74761f'), who); c = mixc(c, rgb('#94842a'), step(.55, .95, t) * .6); c = mixc(c, rgb('#33421a'), step(.5, .1, t) * .5); c = c * (.50 + .75 * tip)[..., None]; c = mixc(c, rgb('#1b1c0b'), (1 - seam) * .75); c = mixc(c, rgb('#a9a848'), step(.80, 1., tip * .6 + who * .4) * .55); return finish(z, c, 1.8, (2.2, 12.), .6, .25)

def sinter(n):
    z, lip, band, t = make('sinter', n); a = tone(n, 61, 3); c = mixc(rgb('#8d7a60'), rgb('#cabda3'), band * .55 + t * .45); c = mixc(c, rgb('#e3dac5'), lip * .75); c = mixc(c, rgb('#96623a'), step(.62, .92, tone(n, 62, 4) * .8 + (1 - t) * .2) * .55); c = mixc(c, rgb('#5c5644'), step(.35, .02, t) * .55); c = c * (.88 + .2 * a)[..., None]; return finish(z, c, 2.2, (2., 9.), .55, .2)
def web(n=1024):
    v, t, h, c = make('web', n); h = cv2.GaussianBlur(h, (0, 0), .9); o = np.stack([np.clip(v, 0, 1), np.clip(t, 0, 1), h], -1); cv2.imwrite(OUT + '/web.png', (o[..., ::-1] * 255 + .5).astype(np.uint8)); print('web.png')

# ---------------------------------------------------------------- the ice moon: blue where it is clear, white where it is broken, rust where the deep has bled through
def ice_clear(n):
    z, near, deep, bub = make('ice_clear', n); t, t2 = tone(n, 201, 2), tone(n, 202, 4); c = mixc(rgb('#06202e'), rgb('#12475c'), t); c = mixc(c, rgb('#2d7f96'), blur(deep, 5.) * .65); c = mixc(c, rgb('#0a2f3a'), step(.55, .9, t2) * .5); c = mixc(c, rgb('#a8d6e0'), near * .80); c = mixc(c, rgb('#e6f4f6'), step(.55, 1, near) * .75); c = mixc(c, rgb('#d4ecf0'), bub * .62); c = mixc(c, rgb('#6e4632'), step(.70, .96, tone(n, 203, 3)) * near * .55); return finish(z, c, 6., (2., 12.), .30, .10)
def ice_wall(n):
    z, clear, band, g = make('ice_wall', n); t = tone(n, 211, 3); c = mixc(rgb('#8fb4c0'), rgb('#dce9ec'), band * .6 + g * .4); c = mixc(c, rgb('#1d6480'), clear * .85); c = mixc(c, rgb('#0b3a50'), clear * step(.5, .9, t) * .6); c = mixc(c, rgb('#7d5238'), step(.72, .95, band * .55 + tone(n, 212, 5) * .45) * .55); return finish(z, c, 6., (2.4, 12.), .65, .35)
def ice_rubble(n):
    z, who, big, g = make('ice_rubble', n); pal = [rgb(x) for x in ('#cfe2e7', '#a9cad4', '#5c9cb0', '#e8f2f4', '#2f7590', '#b7c6c8', '#9db0b4', '#dbe8ea')]; k = (who * 7.999).astype(int); c = np.array(pal)[k]; c = c * (.78 + .22 * np.modf(who * 53.7)[0] + .14 * g)[..., None]; c = mixc(c, rgb('#4d7d8c'), step(.18, 0, big) * .5); return finish(z, c, 2.4, (2.4, 10.), .75, .35)
def ice_frost(n):
    z, tail, glit, g = make('ice_frost', n); t = tone(n, 231, 3); c = mixc(rgb('#a9bcc4'), rgb('#dfe8ea'), t * .6 + g * .4); c = mixc(c, rgb('#8fb3c2'), (1 - tail) * .35); c = mixc(c, rgb('#ffffff'), glit * .12); c = mixc(c, rgb('#a08a78'), step(.74, .97, tone(n, 232, 4)) * .35); return finish(z, c, 2.6, (2., 10.), .45, .15)
def ice_crust(n):
    z, rim, who, dirt = make('ice_crust', n); t = tone(n, 241, 4); c = mixc(rgb('#7ea6b4'), rgb('#c8d9de'), who * .5 + t * .5); c = mixc(c, rgb('#eef5f6'), rim * .7); c = mixc(c, rgb('#5a4436'), dirt * .70); return finish(z, c, 3.2, (2.4, 12.), .75, .35)
def ice_bloom(n):
    z, film, who, bl = make('ice_bloom', n); t = tone(n, 251, 4); c = mixc(rgb('#2f7082'), rgb('#9cc4cd'), who * .6 + t * .4); c = mixc(c, mixc(rgb('#454a10'), rgb('#8c8f22'), bl * .7 + t * .3), film * .92); c = mixc(c, rgb('#c3b84a'), step(.6, 1, bl) * .55); return finish(z, c, 2.2, (2., 10.), .6, .25)
# ---------------------------------------------------------------- the ember world: black glass, rust and ash, and one green thing that keeps to the shade
def ember_glass(n):
    z, shell, rope, crack = make('ember_glass', n); t, t2 = tone(n, 301, 3), tone(n, 302, 5); c = mixc(rgb('#0c0b0e'), rgb('#1b171d'), t); c = mixc(c, rgb('#33282b'), rope * (.35 + .4 * t2)); c = mixc(c, rgb('#100f14'), shell * .55); c = mixc(c, rgb('#3d2a24'), step(.72, .98, tone(n, 303, 4)) * .40); c = mixc(c, rgb('#050505'), crack * .8); return finish(z, c, 5., (2., 12.), .5, .5)
def ember_wall(n):
    z, joint, bed_, g = make('cliff', n); t = tone(n, 311); c = mixc(rgb('#121013'), rgb('#2b2526'), bed_ * .7 + g * .3); c = mixc(c, rgb('#4f2e22'), step(.66, .94, bed_ * .55 + t * .45) * .6); c = mixc(c, rgb('#5a4c44'), step(.74, .96, tone(n, 312, 4)) * .4); c = c * (.75 + .5 * g)[..., None]; c = mixc(c, rgb('#060506'), joint * .8); return finish(z, c, 6., (2.4, 12.), .6, .45)
def ember_clinker(n):
    z, who, big, g = make('ice_rubble', n); pal = [rgb(x) for x in ('#1a1719', '#262023', '#121013', '#32272a', '#3d2a24', '#1d1a1f', '#2a2425', '#151316')]; k = (who * 7.999).astype(int); c = np.array(pal)[k]; c = c * (.7 + .5 * np.modf(who * 53.7)[0] + .2 * g)[..., None]; c = mixc(c, rgb('#0a0809'), step(.18, 0, big) * .6); return finish(z, c, 2.4, (2.4, 10.), .7, .7)
def ember_ash(n):
    z, tail, glit, g = make('ice_frost', n); t = tone(n, 331, 3); c = mixc(rgb('#3a332f'), rgb('#6a5d53'), t * .6 + g * .4); c = mixc(c, rgb('#27221f'), (1 - tail) * .45); c = mixc(c, rgb('#8a7a6a'), step(.70, .95, tone(n, 332, 4)) * .35); return finish(z, c, 2.6, (2., 10.), .5, .15)
def ember_crust(n):
    z, rim, who, dirt = make('ice_crust', n); t = tone(n, 341, 4); c = mixc(rgb('#141114'), rgb('#2a2325'), who * .5 + t * .5); c = mixc(c, rgb('#453532'), rim * .35); c = mixc(c, rgb('#5b3526'), dirt * .55); return finish(z, c, 3.2, (2.4, 12.), .7, .5)
def ember_film(n):
    z, film, who, bl = make('ice_bloom', n); t = tone(n, 351, 4); c = mixc(rgb('#100f12'), rgb('#241f22'), who * .6 + t * .4); c = mixc(c, mixc(rgb('#34380c'), rgb('#73761d'), bl * .7 + t * .3), film * .94); c = mixc(c, rgb('#b3a83e'), step(.6, 1, bl) * .55); return finish(z, c, 2.2, (2., 10.), .6, .25)
WORLDS = {'living': [rock, cliff, shingle, sand, soil, mat, sinter], 'ice': [ice_clear, ice_wall, ice_rubble, ice_frost, ice_crust, ice_bloom], 'ember': [ember_glass, ember_wall, ember_clinker, ember_ash, ember_crust, ember_film]}
def build(world, n):
    fs = WORLDS[world]; cols = 4 if len(fs) > 4 else 2; rows = (len(fs) + cols - 1) // cols; A = np.zeros((rows * n, cols * n, 3), np.uint8); N = np.zeros_like(A); rng = []
    for i, f in enumerate(fs):
        t0 = time.time(); a, b, r = f(n); y, x = i // cols * n, i % cols * n; A[y:y + n, x:x + n] = (a * 255 + .5).astype(np.uint8); N[y:y + n, x:x + n] = (b * 255 + .5).astype(np.uint8); rng.append(round(r, 4)); print(f'  {world} {i} {f.__name__} {time.time() - t0:.1f}s', flush=True)
    for i in range(len(fs), rows * cols): y, x = i // cols * n, i % cols * n; A[y:y + n, x:x + n] = A[:n, :n]; N[y:y + n, x:x + n] = N[:n, :n]
    os.makedirs(OUT, exist_ok=True); cv2.imwrite(f'{OUT}/{world}_a.jpg', A[..., ::-1], [1, 93]); cv2.imwrite(f'{OUT}/{world}_n.jpg', N[..., ::-1], [1, 95, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]); print(world, 'height ranges', rng, 'files', [round(os.path.getsize(f'{OUT}/{world}_{k}.jpg') / 1e6, 1) for k in 'an'], 'MB')
def swimmer(w=512, h=1024):
    """The great swimmer from above: r what hides the light, g its own lights. Head at the top."""
    k = 2; W, H = w * k, h * k; m = np.zeros((H, W), np.uint8); cx = W / 2
    def fill(p): cv2.fillPoly(m, [np.round(np.array(p) * [W, H]).astype(np.int32)], 255, cv2.LINE_AA)
    t = np.linspace(0, 1, 200); body = .062 * np.sin(np.pi * np.clip(t * 1.02 + .02, 0, 1) ** .55) ** .9 * (1 - .55 * t) + .004; y = .07 + t * .66; fill(list(zip(.5 - body, y)) + list(zip(.5 + body, y))[::-1])
    def fin(y0, span, back, wide, tip=.35):
        u = np.linspace(0, 1, 60); lead = np.stack([.5 + span * u, y0 + back * u ** 1.7], 1); trail = np.stack([.5 + span * u, y0 + wide * (1 - u) ** .8 * (1 + .25 * np.sin(u * 9)) + back * u ** 1.7 + .004], 1); q = np.concatenate([lead, trail[::-1]]); fill(q); q = q.copy(); q[:, 0] = 1 - q[:, 0]; fill(q)
    fin(.13, .46, .15, .15); fin(.33, .30, .09, .070); fin(.43, .24, .085, .055); fin(.52, .18, .075, .042); fin(.60, .12, .06, .03)
    for s in (-1, 1): u = np.linspace(0, 1, 90); x = .5 + s * (.008 + .055 * u ** 1.4 + .012 * np.sin(u * 7)); y = .70 + .29 * u; r = .010 * (1 - u) + .0015; fill(list(zip(x - r, y)) + list(zip(x + r, y))[::-1])
    m = cv2.resize(cv2.GaussianBlur(m, (0, 0), 3), (w, h), interpolation=cv2.INTER_AREA); g = np.zeros((h, w), np.float32); r = np.random.default_rng(5)
    def dot(x, y, s, a):
        X, Y = int(x * w), int(y * h); R = int(s * 4) + 2; yy, xx = np.mgrid[max(Y - R, 0):min(Y + R, h), max(X - R, 0):min(X + R, w)]; g[max(Y - R, 0):min(Y + R, h), max(X - R, 0):min(X + R, w)] += a * np.exp(-((xx - x * w) ** 2 + (yy - y * h) ** 2) / (2 * s * s))
    for i in range(46): f = i / 45; dot(.5, .10 + f * .60, 3.2 - 1.4 * f, .9)
    for s in (-1, 1):
        for i in range(34): u = i / 33; dot(.5 + s * .45 * u, .145 + .15 * u ** 1.7 + .012, 2.6 - 1.2 * u, .55 + .4 * r.random())
        for i in range(26): u = i / 25; dot(.5 + s * (.02 + .05 * u ** 1.4 + .012 * np.sin(u * 7)), .71 + .27 * u, 1.8 - .8 * u, .6 * (1 - .5 * u))
        for y0, sp, bk in ((.33, .28, .09), (.43, .22, .085), (.52, .17, .075)):
            for i in range(12): u = i / 11; dot(.5 + s * sp * u, y0 + .012 + bk * u ** 1.7, 1.8, .5)
    o = np.zeros((h, w, 3), np.uint8); o[..., 2] = m; o[..., 1] = np.clip(g * 255, 0, 255); cv2.imwrite(OUT + '/swimmer.png', o); print('swimmer.png')
if __name__ == '__main__':
    w = sys.argv[1] if len(sys.argv) > 1 else 'all'; n = int(sys.argv[2]) if len(sys.argv) > 2 else 2048
    if w in ('web', 'swimmer'): globals()[w](); sys.exit()
    for k in (WORLDS if w == 'all' else [w]): build(k, n)
