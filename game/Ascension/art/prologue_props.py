"""Props and buildings for the prologue. Run: bl.sh prologue_props.py [names]"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prologue_lib import *
ONLY = sys.argv[1:]; MODELS = {}
def model(fn): MODELS[fn.__name__] = fn; return fn
def bolts(m, pts, r=.012, mat='steel', rr=None, obj='main', h=.008):
    b = lathe([(r * .9, 0), (r, h * .3), (r, h * .7), (r * .7, h)], 6, wear=[0, 0, 1, 1])
    for p in pts: m.add(b.at(*p, r=rr), mat, obj)
def ellip(r, n=20, sq=0): a = np.linspace(0, np.pi, n // 2 + 1); return P(lathe([(max(np.sin(q), 1e-4), -np.cos(q)) for q in a], n, cap=False).v * r, lathe([(max(np.sin(q), 1e-4), -np.cos(q)) for q in a], n, cap=False).f)

@model
def room():
    m = Model('room'); W, y0, y1 = 1.95, .18, 3.55
    for s in (-1, 1):
        m.add(box(2.6, 4.3, .26, .012).at(s * (W + 1.36), 2.15, -.02), 'plaster'); m.add(box(.13, y1 - y0 + .25, .20, .018, 3).at(s * (W + .01), (y0 + y1) / 2, .03), 'wood'); m.add(box(.055, y1 - y0, .28, .012).at(s * (W - .09), (y0 + y1) / 2, -.02), 'wood')
        m.add(box(.03, 2.2, .02, .006).at(s * (W + .42), 2.5, .118), 'plaster'); m.add(box(2.4, .16, .035, .012).at(s * (W + 1.3), .08, .125), 'wood')
    m.add(box(8, .75, .26, .012).at(0, y1 + .47, -.02), 'plaster'); m.add(box(2 * W + .35, .16, .24, .02, 3).at(0, y1 + .06, .04), 'wood'); m.add(box(2 * W + .30, .07, .38, .016, 3).at(0, y0 - .02, .06), 'wood'); m.add(box(2 * W + .1, .3, .22, .01).at(0, .0, -.02), 'plaster')
    for x in (-.66, .66): m.add(box(.085, y1 - y0, .11, .014, 3).at(x, (y0 + y1) / 2, 0), 'wood')
    m.add(box(2 * W, .075, .10, .014, 3).at(0, 2.72, 0), 'wood')
    for x in (-1.3, 0, 1.3):
        m.add(box(.030, 2.72 - y0, .045, .008).at(x, (2.72 + y0) / 2, 0), 'wood')
        for y in (.98, 1.85): m.add(box(1.24, .028, .045, .008).at(x, y, 0), 'wood')
        for a in (-1, 1): m.add(cyl(.014, .10, 12).at(x + a * .56, 1.32, .06), 'brass')
    m.add(tube([(-2.5, 3.66, .22), (0, 3.665, .22), (2.5, 3.66, .22)], .016, 12, .3), 'brass'); [m.add(ellip([.035] * 3).at(s * 2.52, 3.66, .22), 'brass') for s in (-1, 1)]
    m.save()
@model
def tea():
    m = Model('tea'); o = [(.0, 0), (.021, 0), (.0238, .0025), (.0238, .006), (.0222, .013), (.0262, .025), (.0302, .037), (.0304, .045), (.0268, .057), (.0236, .067), (.0236, .075), (.0268, .087), (.0308, .0985)]; o = curve(o, .002)[:, :2] if False else o
    import itertools
    def sm(p): q = curve([(a, b, 0) for a, b in p], .0022); return [(max(a, 0), b) for a, b, _ in q]
    out = sm(o); inn = sm([(.0296, .0985), (.0256, .087), (.0224, .075), (.0224, .067), (.0256, .057), (.0291, .045), (.0289, .037), (.0248, .025), (.0192, .0145), (.010, .0115), (.0, .0112)]); m.add(lathe(out + [(.0308, .0992), (.0302, .0996), (.0296, .0992)] + inn, 72, cap=False), 'teaglass')
    liq = [p for p in reversed(inn) if p[1] < .0785]; liq = [(max(a - .0003, 0), b) for a, b in liq]; m.add(lathe(liq + [(liq[-1][0] * .97, liq[-1][1] + .0002), (liq[-1][0] * .5, liq[-1][1]), (0, liq[-1][1])], 72, cap=False), 'tealiquid', 'liquid')
    m.add(lathe(sm([(0, -.004), (.026, -.0045), (.030, -.006), (.034, -.003), (.052, .003), (.064, .010), (.0655, .0112), (.064, .0116), (.052, .0055), (.036, .000), (.030, -.001), (0, -.001)]), 72, cap=False), 'porcelain')
    m.add(tube([(.045, .008, .02), (.02, .0135, .038), (-.03, .017, .052), (-.062, .0225, .060)], [.0016] * 40 if False else .0017, 8, .006), 'silver'); m.add(ellip([.013, .0028, .0088]).at(.052, .0075, .016, r=(0, 35, 0)), 'silver')
    t = 'table'; m.add(lathe([(0, -.012), (.33, -.012), (.345, -.016), (.352, -.024), (.348, -.034), (.335, -.040), (0, -.040)], 72, wear=[0, 0, .5, 1, .6, 0, 0], cap=False), 'wood', t); m.add(cyl(.032, .56, 20).at(0, -.60, 0), 'wood', t)
    for a in range(3): c, s = np.cos(a * TAU / 3), np.sin(a * TAU / 3); m.add(tube([(0, -.50, 0), (c * .12, -.53, s * .12), (c * .27, -.66, s * .27), (c * .31, -.70, s * .31)], .017, 10, .03), 'wood', t)
    m.save()
@model
def chair():
    m = Model('chair'); m.add(lathe([(0, .455), (.19, .455), (.208, .452), (.214, .443), (.208, .434), (.19, .430), (0, .430)], 40, wear=[0, 0, .5, 1, .5, 0, 0], cap=False), 'wood')
    for x, z in ((-.15, -.13), (.15, -.13)): m.add(tube([(x, .44, z), (x * 1.18, .2, z * 1.25), (x * 1.32, 0, z * 1.5)], .0145, 10), 'wood')
    b = [(-.20, 0, .24), (-.175, .43, .165), (-.18, .72, .20), (-.13, .93, .235), (0, .99, .245), (.13, .93, .235), (.18, .72, .20), (.175, .43, .165), (.20, 0, .24)]; m.add(tube(b, .0145, 12), 'wood'); m.add(tube([(-.10, .44, .175), (-.10, .70, .205), (-.05, .83, .22), (0, .855, .222), (.05, .83, .22), (.10, .70, .205), (.10, .44, .175)], .011, 10), 'wood')
    m.add(ring(.165, .009, 40).at(0, .24, 0), 'wood'); m.save()
@model
def plant():
    m = Model('plant'); m.add(lathe([(0, 0), (.13, 0), (.14, .006), (.175, .30), (.185, .31), (.185, .34), (.17, .345), (.16, .31), (0, .30)], 40, wear=[0, 0, 1, 0, 1, 1, 1, 0, 0], cap=False), 'terracotta'); r = np.random.default_rng(4)
    for k in range(9):
        a = r.uniform(0, TAU); L = r.uniform(.7, 1.35); lean = r.uniform(.12, .45); p = np.array([(np.cos(a) * (.03 + lean * t ** 1.6), .3 + L * t, np.sin(a) * (.03 + lean * t ** 1.6)) for t in np.linspace(0, 1, 7)]); m.add(tube(p, .006, 6), 'stem')
        for t in np.linspace(.3, 1, 7):
            c = p[min(int(t * 6), 6)]; w, l = r.uniform(.035, .055), r.uniform(.15, .24); g = grid(1, 1, 6, 10); u, v = g.v[:, 0] * 2, g.v[:, 2] + .5; x = u * w * np.sin(np.pi * np.clip(v, .02, 1) ** .75) ; y = -.35 * l * v ** 2 + .25 * np.abs(x); q = P(np.stack([x, y, v * l], 1), g.f, None, g.uv); m.add(q.at(*c, r=(r.uniform(-50, 10), r.uniform(0, 360), r.uniform(-20, 20))), 'leaf')
    m.save()
@model
def mic():
    m = Model('mic'); m.add(lathe([(.0, 0), (.055, 0), (.06, .006), (.058, .014), (.02, .022), (0, .022)], 32, wear=[0, 0, 1, 1, 0, 0], cap=False), 'dark'); m.add(tube([(0, .02, 0), (.0, .14, .01), (.02, .26, .06), (.03, .33, .14)], .0055, 10, .012), 'dark')
    g = rot(-38, 12, 0); m.add(lathe([(.009, 0), (.011, .004), (.0115, .07), (.016, .082), (.0165, .095)], 20, wear=[0, 1, 0, 1, 0]).at(.03, .33, .14, r=rot(58, 14, 0)), 'dark'); m.add(ellip([.024, .034, .024], 28).at(.045, .392, .245), 'foam'); m.add(ring(.0205, .0022, 28, 8).at(.0395, .374, .215, r=rot(58, 14, 0)), 'steel')
    m.add(ellip([.036, .046, .036], 30).at(.0, .36, -.0), 'foam', 'big'); m.add(lathe([(.012, 0), (.017, .01), (.019, .15), (.026, .19), (.027, .20)], 24, wear=[0, 1, 0, 1, 0]).at(0, .13, 0), 'graphite', 'big'); m.add(cyl(.032, .026, 24).at(0, .215, 0), 'amber', 'big'); m.add(tube([(0, .14, 0), (0, .06, .01), (.01, 0, .02)], .006, 8, .02), 'dark', 'big')
    m.save()
@model
def lectern():
    m = Model('lectern'); m.add(box(.92, .035, .52, .010, 3).at(0, 1.12, 0, r=(-12, 0, 0)), 'graphite'); m.add(box(.74, 1.08, .06, .012, 3).at(0, .55, .10), 'graphite'); m.add(box(.66, .92, .02, .006).at(0, .58, .138), 'steel')
    for s in (-1, 1): m.add(box(.035, 1.08, .40, .010).at(s * .40, .55, -.02), 'steel'); m.add(box(.012, .98, .012, .003).at(s * .405, .56, .185), 'glow_white')
    m.add(box(.98, .05, .62, .016, 3).at(0, .025, 0), 'dark'); m.save()
@model
def lens():
    m = Model('lens'); p, w = [(.040, -.02), (.044, 0), (.046, .003), (.046, .03)], [0, 0, 1, 0]
    def rib(z0, z1, r, n):
        for i in range(n): a = z0 + (z1 - z0) * i / n; d = (z1 - z0) / n; p.extend([(r, a), (r + .0022, a + d * .25), (r + .0022, a + d * .7), (r, a + d * .95)]); w.extend([0, 1, 1, 0])
    p += [(.050, .036), (.050, .05)]; w += [1, 0]; rib(.052, .085, .050, 9); p += [(.049, .088), (.049, .105), (.056, .115), (.056, .125)]; w += [0, 0, 1, 0]; rib(.127, .185, .057, 16); p += [(.056, .19), (.060, .20), (.062, .235), (.0635, .24), (.0655, .25), (.0655, .31), (.0645, .312), (.0625, .311), (.0615, .30), (.0605, .25), (.052, .235), (.050, .225), (.050, .215)]; w += [0, 1, 0, 1, 1, 0, 1, 1, 0, 0, 1, 0, 0]
    m.add(lathe(p, 72, wear=w, cap=False), 'dark'); a = np.linspace(0, .62, 12); m.add(lathe([(max(np.sin(q) * .086, 1e-5), .188 + np.cos(q) * .036) for q in a][::-1], 64, cap=False), 'lensglass', 'glass'); m.add(ring(.049, .0014, 72, 8).at(0, .2215, 0), 'steel')
    for r, y in ((.046, .206), (.040, .19), (.033, .17), (.025, .15)): m.add(ring(r, .0024, 64, 8).at(0, y, 0), 'graphite')
    m.add(lathe([(0, .14), (.012, .14), (.024, .146)], 40, cap=False), 'lensglass', 'glass'); m.add(ring(.0605, .0012, 72, 8).at(0, .212, 0), 'steel'); m.save()
@model
def press_cam():
    m = Model('press_cam'); m.add(box(.145, .105, .075, .016, 3), 'dark'); m.add(prism([(-.035, -.03), (.035, -.03), (.022, .035), (-.022, .035)], .035, .008).at(0, .05, 0), 'dark'); m.add(cyl(.036, .10, 28).at(0, -.005, .035, r=(90, 0, 0)), 'graphite'); m.add(cyl(.041, .05, 28).at(0, -.005, .12, r=(90, 0, 0)), 'rubber'); m.add(box(.07, .05, .10, .012, 3).at(0, .135, .01, r=(-14, 0, 0)), 'dark'); m.add(box(.058, .036, .006, .004).at(0, .147, .063, r=(-14, 0, 0)), 'lensglass'); m.save()
@model
def tv_cam():
    m = Model('tv_cam'); m.add(box(.26, .30, .52, .03, 3).at(0, 1.55, 0), 'graphite'); m.add(box(.30, .24, .20, .025, 3).at(0, 1.55, -.33), 'dark'); m.add(box(.24, .22, .34, .02, 3).at(0, 1.55, .42), 'dark'); m.add(box(.31, .26, .16, .02, 3).at(0, 1.55, .64), 'dark'); m.add(cyl(.085, .02, 32).at(0, 1.55, .715, r=(90, 0, 0)), 'lensglass')
    m.add(box(.25, .17, .16, .02, 3).at(-.05, 1.83, -.14, r=(8, 0, 0)), 'dark'); m.add(box(.20, .12, .01, .004).at(-.05, 1.835, -.225, r=(8, 0, 0)), 'screenglow'); m.add(box(.05, .035, .05, .008).at(.06, 1.735, .14), 'glow_red')
    for s in (-1, 1): m.add(tube([(s * .10, 1.40, -.10), (s * .22, 1.36, -.35), (s * .26, 1.34, -.62)], .014, 10), 'steel'); m.add(tube([(s * .26, 1.34, -.62), (s * .262, 1.338, -.74)], .021, 12, .02), 'rubber')
    m.add(cyl(.11, .10, 28).at(0, 1.30, 0), 'steel'); m.add(cyl(.075, .55, 28).at(0, .76, 0), 'steel'); m.add(cyl(.12, .62, 32).at(0, .16, 0), 'graphite'); m.add(ring(.27, .014, 40).at(0, .92, 0), 'steel')
    for a in range(3): c, s = np.cos(a * TAU / 3 + .5), np.sin(a * TAU / 3 + .5); m.add(box(.42, .10, .13, .02, 3).at(c * .28, .12, s * .28, r=(0, -np.degrees(a * TAU / 3 + .5), 0)), 'graphite'); m.add(cyl(.06, .05, 20).at(c * .46, .06, s * .46 - .02, r=(90, 0, 0)), 'rubber')
    m.add(tube([(0, 1.45, -.35), (.12, 1.0, -.55), (.25, .3, -.6), (.5, .02, -.9), (1.6, .015, -1.4)], .012, 8, .06), 'rubber'); m.save()
@model
def truss():
    m = Model('truss'); L = 3; h = .15
    for x in (-h, h):
        for y in (-h, h): m.add(tube([(-L / 2, y, x), (L / 2, y, x)], .024, 10, 1, False), 'steel')
    n = 8
    for i in range(n):
        a, b = -L / 2 + L * i / n, -L / 2 + L * (i + 1) / n; s = 1 if i % 2 else -1
        for x in (-h, h): m.add(tube([(a, -h * s, x), (b, h * s, x)], .010, 6, 1, False), 'steel'); m.add(tube([(a, x, -h * s), (b, x, h * s)], .010, 6, 1, False), 'steel')
    m.save()
@model
def blinder():
    m = Model('blinder'); m.add(box(.62, .62, .16, .02, 3).at(0, 0, -.10), 'dark')
    for x in (-.15, .15):
        for y in (-.15, .15): m.add(lathe([(.02, -.07), (.06, -.055), (.10, -.02), (.128, .0), (.134, .004), (.138, 0), (.138, -.03)], 32, wear=[0, 0, 0, 1, 1, 1, 0], cap=False).at(x, y, 0, r=(90, 0, 0)), 'steel'); m.add(lathe([(1e-4, .012), (.06, .009), (.126, -.004)], 32, cap=False).at(x, y, 0, r=(90, 0, 0)), 'lamp', 'lamp')
    for s in (-1, 1): m.add(box(.012, .26, .05, .004).at(s * .325, .1, -.08), 'steel')
    m.add(box(.67, .014, .05, .004).at(0, .235, -.08), 'steel'); m.save()
@model
def shield():
    m = Model('shield'); a = np.linspace(-.52, .52, 15); ys = np.linspace(-.54, .54, 21); R = .56; v, f, w = [], [], []
    for s, r in ((0, R), (1, R - .005)):
        for y in ys:
            for q in a: c = max(0, abs(y) - .46) ** 2 * 2.2 + max(0, abs(q) - .46) ** 2 * 3; v.append((np.sin(q) * r * (1 - max(0, abs(y) - .47) * .6), y, np.cos(q) * r - R - c)); w.append(1.0 if abs(y) > .52 or abs(q) > .5 else 0.0)
    n = len(a); k = n * len(ys)
    for s in (0, 1):
        for j in range(len(ys) - 1):
            for i in range(n - 1): q = (s * k + j * n + i, s * k + j * n + i + 1, s * k + (j + 1) * n + i + 1, s * k + (j + 1) * n + i); f.append(q if s == 0 else q[::-1])
    uv = [((i % n) / (n - 1), (i // n % len(ys)) / (len(ys) - 1)) for i in range(2 * k)]; m.add(P(v, f, w, uv), 'poly')
    e = [v[i] for i in range(n)] + [v[j * n + n - 1] for j in range(1, len(ys))] + [v[(len(ys) - 1) * n + i] for i in range(n - 2, -1, -1)] + [v[j * n] for j in range(len(ys) - 2, 0, -1)]; m.add(tube(e + [e[0]], .0075, 6, 1, False), 'rubber')
    m.add(tube([(-.16, .05, -.06), (-.14, .05, -.12), (.14, .05, -.12), (.16, .05, -.06)], .014, 8, .04), 'rubber'); m.add(box(.40, .10, .012, .004).at(0, -.06, -.055), 'rubber'); m.save()
@model
def barrier():
    m = Model('barrier'); w, h = 2.2, 1.05; p = [(-w / 2, .15, 0), (-w / 2, h - .08, 0), (-w / 2 + .08, h, 0), (w / 2 - .08, h, 0), (w / 2, h - .08, 0), (w / 2, .15, 0)]; m.add(tube(p, .021, 10, .08), 'steel'); m.add(tube([(-w / 2, .2, 0), (w / 2, .2, 0)], .016, 8, 1, False), 'steel')
    for i in range(1, 18): x = -w / 2 + w * i / 18; m.add(tube([(x, .2, 0), (x, h - .01, 0)], .0075, 6, 1, False), 'steel')
    for s in (-1, 1): m.add(tube([(s * w * .36, .2, 0), (s * w * .36, .05, 0), (s * w * .36, .015, .30)], .016, 8, .05), 'steel'); m.add(tube([(s * w * .36, .05, 0), (s * w * .36, .015, -.30)], .016, 8, .05), 'steel')
    m.save()
@model
def umbrella():
    m = Model('umbrella'); n = 8; R = .52; v, f = [], []; K = 7
    for i in range(K + 1):
        for j in range(n * 4): t = i / K; a = j / (n * 4) * TAU; sc = 1 - .075 * (1 - abs(np.cos(a * n / 2))) * t; v.append((np.cos(a) * R * np.sin(t * 1.25) / np.sin(1.25) * sc, .20 * np.cos(t * 1.5) - .012 * (1 - abs(np.cos(a * n / 2))) * t, np.sin(a) * R * np.sin(t * 1.25) / np.sin(1.25) * sc))
    for i in range(K):
        for j in range(n * 4): f.append((i * n * 4 + j, i * n * 4 + (j + 1) % (n * 4), (i + 1) * n * 4 + (j + 1) % (n * 4), (i + 1) * n * 4 + j))
    m.add(P(v, f), 'umb'); m.add(tube([(0, .24, 0), (0, -.60, 0), (0, -.66, .02), (0, -.65, .055), (0, -.61, .065)], .0065, 6, .1), 'dark')
    for j in range(n): a = j / n * TAU; m.add(tube([(np.cos(a) * R * np.sin(t * 1.25) / np.sin(1.25), .197 * np.cos(t * 1.5), np.sin(a) * R * np.sin(t * 1.25) / np.sin(1.25)) for t in np.linspace(0, 1.02, 7)], .003, 4, 1, False), 'dark')
    m.save()
@model
def megaphone():
    m = Model('megaphone'); m.add(lathe([(.028, -.16), (.036, -.155), (.038, -.05), (.045, -.03), (.055, .06), (.085, .15), (.118, .20), (.124, .203), (.124, .209), (.118, .209), (.082, .155), (.05, .06), (.0, .02)], 40, wear=[0, 1, 0, 1, 0, 0, 1, 1, 1, 1, 0, 0, 0], cap=False).at(r=(90, 0, 0)), 'pale'); m.add(tube([(0, -.03, -.08), (0, -.10, -.075), (0, -.15, -.05)], .015, 10, .02), 'dark'); m.add(cyl(.045, .03, 28).at(0, 0, -.185, r=(90, 0, 0)), 'dark'); m.save()
@model
def lamp_post():
    m = Model('lamp_post'); m.add(lathe([(.16, 0), (.17, .02), (.15, .35), (.10, .5), (.085, .6), (.055, 7.6), (.05, 7.7)], 16, wear=[0, 1, 1, 0, 0, 0, 0]), 'graphite'); m.add(tube([(0, 7.4, 0), (.1, 8.1, 0), (.55, 8.55, 0), (1.5, 8.7, 0)], .045, 10, .15), 'graphite'); m.add(P(ellip([.42, .10, .17], 20).v, ellip([1, 1, 1], 20).f).at(1.75, 8.68, 0), 'graphite'); m.add(box(.50, .02, .22, .008).at(1.75, 8.60, 0), 'lampface', 'lamp'); m.save()
def ringsec(w, l, k, n=28):
    a = np.linspace(0, TAU, n, endpoint=False); c, s = np.cos(a), np.sin(a); return np.stack([np.sign(c) * np.abs(c) ** (2 / k) * w, np.sign(s) * np.abs(s) ** (2 / k) * l], 1)
@model
def car():
    m = Model('car'); N = 40; zs = np.linspace(-2.28, 2.28, N); v, f = [], []; K = 24
    top = lambda z: np.interp(z, [-2.28, -2.2, -1.9, -1.1, -.9, 1.5, 1.7, 2.1, 2.2, 2.28], [.62, .72, .80, .92, .95, .97, .97, .93, .85, .66]); bot = lambda z: np.interp(z, [-2.28, -2.1, 2.1, 2.28], [.34, .22, .22, .36]); wd = lambda z: .90 * (1 - np.clip(abs(z) / 2.36, 0, 1) ** 7) ** .5 + .02
    for z in zs:
        a = np.linspace(0, TAU, K, endpoint=False); c, s = np.cos(a), np.sin(a); h = (top(z) - bot(z)) / 2; y = (top(z) + bot(z)) / 2 + np.sign(s) * np.abs(s) ** (2 / 4.5) * h; x = np.sign(c) * np.abs(c) ** (2 / 5) * wd(z) * (1 - .06 * np.clip((y - .6) / .4, 0, 1)); v += [(p, q, z) for p, q in zip(x, y)]
    f = [(i * K + j, i * K + (j + 1) % K, (i + 1) * K + (j + 1) % K, (i + 1) * K + j) for i in range(N - 1) for j in range(K)] + [tuple(reversed(range(K))), tuple((N - 1) * K + j for j in range(K))]; m.add(P(v, f), 'paint')
    n = 40; lev = [(.93, .80, -1.02, 1.62), (1.0, .785, -.90, 1.52), (1.30, .67, -.36, 1.10), (1.40, .62, -.20, .98), (1.445, .52, -.05, .86), (1.46, .30, .15, .7)]; V = []; 
    for y, w, a, b in lev: r = ringsec(w, (b - a) / 2, 5, n); V += [(p, y, q + (a + b) / 2) for p, q in r]
    gl, pt = [], []
    for i in range(len(lev) - 1):
        for j in range(n): q = (i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j); ang = (j + .5) / n * 360; pil = any(abs((ang - c + 180) % 360 - 180) < 7 for c in (40, 140, 220, 320)) or abs((ang + 180) % 360 - 180) < 5 or abs(ang - 180) < 5; (gl if i == 1 and not pil else pt).append(q)
    pt.append(tuple((len(lev) - 1) * n + j for j in range(n))); m.add(P(V, [q[::-1] for q in gl]), 'carglass'); m.add(P(V, [q[::-1] for q in pt]), 'paint')
    for s in (-1, 1):
        for z in (-1.42, 1.38): m.add(lathe([(.20, -.10), (.305, -.10), (.33, -.08), (.335, -.03), (.335, .03), (.33, .08), (.305, .10), (.21, .10), (.19, .07), (.05, .05), (0, .06)], 36, wear=[0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 0], cap=False).at(s * .83, .335, z, r=(0, 0, -90 * s)), 'rubber'); m.add(ring(.375, .035, 36, 8).at(s * .87, .36, z, r=(0, 0, 90)), 'dark')
        m.add(P(ellip([.16, .07, .06], 16).v, ellip([1, 1, 1], 16).f).at(s * .66, .70, -2.14), 'lensglass'); m.add(box(.26, .09, .05, .015).at(s * .66, .80, 2.18), 'glow_red'); m.add(P(ellip([.09, .06, .05], 14).v, ellip([1, 1, 1], 14).f).at(s * 1.0, 1.0, -.72), 'paint')
    m.add(box(1.1, .12, .05, .012).at(0, .52, -2.27), 'dark'); m.save()
def glassp(w, h): g = grid(w, h, 1, 1); return P(np.stack([g.v[:, 0], -g.v[:, 2], np.zeros(4)], 1), g.f, None, g.uv)
@model
def facades():
    m = Model('facades'); w, h = 3.6, 3.4
    for o in 'abc':
        if o == 'a':
            for s in (-1, 1): m.add(box(.40, h, .75, .03).at(s * w / 2, h / 2, .10), 'concrete', 'fac_a')
            m.add(prism([(-1.7, .55), (1.7, .55), (1.7, -.1), (-1.7, -.1)], .95, .03), 'concrete', 'fac_a'); m.add(box(w, .16, .62, .025).at(0, h - .08, .12), 'concrete', 'fac_a'); m.add(box(3.25, .10, .24, .015).at(0, 1.0, .1), 'concrete', 'fac_a')
        elif o == 'b':
            for i in range(5): m.add(box(.14, h, .62, .02).at(-1.6 + i * .8, h / 2, .16), 'concrete', 'fac_b')
            m.add(box(w, .55, .30, .02).at(0, .275, .0), 'concrete', 'fac_b'); m.add(box(w, .10, .72, .02).at(0, h - .05, .14), 'concrete', 'fac_b')
        else:
            m.add(box(w, .20, 1.25, .025).at(0, .10, .42), 'concrete', 'fac_c'); m.add(box(w - .1, .82, .10, .02).at(0, .62, .98), 'concrete', 'fac_c'); m.add(tube([(-w / 2, 1.13, .98), (w / 2, 1.13, .98)], .022, 8, 1, False), 'steel', 'fac_c')
            for s in (-1, 1): m.add(box(.18, h, .95, .02).at(s * w / 2, h / 2, .30), 'concrete', 'fac_c')
        n = 'fac_' + o; y0 = {'a': 1.0, 'b': .55, 'c': .22}[o]; H = h - y0 - .14; m.add(glassp(w, H).at(0, y0 + H / 2, -.16), 'window', n)
        for x in (-.85, .0, .85): m.add(box(.055, H, .07, .008).at(x, y0 + H / 2, -.14), 'dark', n)
        m.add(box(w, .055, .07, .008).at(0, y0 + H * .72, -.14), 'dark', n)
        if o != 'b': m.add(box(.78, .55, .32, .03, 3).at(1.15, y0 + .3, .12), 'pale', n); m.add(ring(.19, .012, 24, 6).at(1.05, y0 + .3, .285, r=(90, 0, 0)), 'dark', n)
    m.save()
@model
def towers():
    r = np.random.default_rng(12)
    m = Model('towers')
    for k in range(6):
        o = f'tw_{k}'; w, d, h = r.uniform(16, 30), r.uniform(16, 26), r.uniform(45, 130); y = 0; tiers = r.integers(2, 5)
        for t in range(tiers):
            hh = h * (.55 if t == 0 else .45 / (tiers - 1)); m.add(box(w, hh, d, .5).at(0, y + hh / 2, 0), 'facade', o); n = max(3, int(w / 3.2))
            for i in range(n + 1): [m.add(box(.5, hh + .8, .6, .08).at(-w / 2 + w * i / n, y + hh / 2 + .4, s * d / 2), 'facade_rib', o) for s in (-1, 1)]
            for i in range(1, int(d / 3.2)): [m.add(box(.6, hh + .8, .5, .08).at(s * w / 2, y + hh / 2 + .4, -d / 2 + 3.2 * i), 'facade_rib', o) for s in (-1, 1)]
            m.add(box(w + .8, .9, d + .8, .12).at(0, y + hh, 0), 'facade_rib', o); y += hh; w *= r.uniform(.62, .86); d *= r.uniform(.62, .86)
        for _ in range(7): a, b, c = r.uniform(1.5, 5), r.uniform(1, 4), r.uniform(1.5, 5); m.add(box(a, b, c, .15).at(r.uniform(-w, w) * .4, y + b / 2, r.uniform(-d, d) * .4), 'facade_rib', o)
        m.add(cyl(1.6, 3.6, 16).at(w * .2, y + 1.5, 0), 'facade_rib', o); m.add(tube([(0, y, 0), (0, y + r.uniform(10, 26), 0)], .16, 6, 9, False), 'facade_rib', o)
    m.save()
@model
def monolith():
    m = Model('monolith'); L = 92
    def slab(x0, x1, zb, zt, h, d, mat='concrete', o='main'):
        v = [(x0, 0, zb), (x1, 0, zb), (x1, h, zt), (x0, h, zt), (x0, 0, zb - d), (x1, 0, zb - d), (x1, h, zt - d), (x0, h, zt - d)]; bm = bmesh.new(); q = [bm.verts.new(p) for p in v]; [bm.faces.new([q[i] for i in t]) for t in ((0, 1, 2, 3), (5, 4, 7, 6), (4, 0, 3, 7), (1, 5, 6, 2), (3, 2, 6, 7), (4, 5, 1, 0))]; bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces)); b = bmesh.ops.bevel(bm, geom=list(bm.edges), offset=.14, segments=2, profile=.5, affect='EDGES'); new = set(b['faces']); bm.verts.index_update(); m.add(P([p.co[:] for p in bm.verts], [tuple(p.index for p in f.verts) for f in bm.faces], [1. if all(f in new for f in p.link_faces) else 0. for p in bm.verts]), mat, o); bm.free()
    slab(-L / 2, -3.2, 0, -6.5, 30, 14); slab(3.2, L / 2, 0, -6.5, 30, 14); slab(-3.3, 3.3, -1.0 - 11 * .2167, -6.6, 30, 12); m.obj['main'].pop(); slab(-3.2, 3.2, -3.0, -6.5, 30, 10); m.obj['main'].pop()
    v0 = 11.0; slab(-3.25, 3.25, -v0 * .2167, -6.5, 30 , 10); m.obj['main'][-1] = (P(m.obj['main'][-1][0].v * [1, (30 - v0) / 30, 1] + [0, v0, 0], m.obj['main'][-1][0].f, m.obj['main'][-1][0].w), 'concrete', 1.0, .5)
    for i, x in enumerate([-42, -33, -24, -15, -6.2, 6.2, 15, 24, 33, 42]): slab(x - .75, x + .75, 5.4, -4.8, 33.5, 9)
    slab(-L / 2 - 2, L / 2 + 2, -3.2, -2.4, 7, 14); m.obj['main'][-1] = (P(m.obj['main'][-1][0].v + [0, 30.5, 0], m.obj['main'][-1][0].f, m.obj['main'][-1][0].w), 'concrete', 1.0, .3)
    for i in range(9):
        x = -37.5 + i * 9
        if abs(x) < 4: continue
        for k in range(3):
            q = x - 1.9 + k * 1.9; h = (15, 19, 12)[(i + k) % 3]; y = 5 + h / 2 + (i * 7 + k * 5) % 4; m.add(box(.95, h + .9, .8, .08).at(q, y, -y * .2167 - .22, r=(-12.23, 0, 0)), 'concrete'); m.add(box(.34, h, .5, .03).at(q, y, -y * .2167 + .02, r=(-12.23, 0, 0)), 'slit')
    for s in (-1, 1): m.add(box(.55, 11.6, 3.4, .06).at(s * 3.0, 5.8, -.2), 'concrete')
    m.add(box(6.6, .7, 3.8, .08).at(0, 11.5, -.3), 'concrete'); m.add(glassp(5.4, 11.2).at(0, 5.6, -2.6), 'doorlight', 'door'); [m.add(box(15 - i * 1.0, .16, 7 - i * 1.1, .03).at(0, .08 + i * .16, 2.6 - i * .3), 'concrete') for i in range(3)]
    m.save()
@model
def rack():
    m = Model('rack'); W, H, D = .60, 2.15, 1.05; r = np.random.default_rng(7)
    for o in ('closed', 'open'):
        for x in (-1, 1):
            for z in (-1, 1): m.add(box(.045, H, .05, .006).at(x * (W / 2 - .0225), H / 2, z * (D / 2 - .025)), 'dark', o)
            m.add(box(.012, H - .06, D - .10, .004).at(x * (W / 2 - .01), H / 2, 0), 'graphite', o)
            for y in (.5, 1.1, 1.7): m.add(box(.008, .03, D - .14, .003).at(x * (W / 2 - .001), y, 0), 'graphite', o)
        m.add(box(W, .05, D, .008).at(0, H - .025, 0), 'dark', o); m.add(box(W, .06, D, .008).at(0, .03, 0), 'dark', o); m.add(box(W - .16, .02, .4, .006).at(0, H + .006, -.1), 'graphite', o)
        if o == 'closed':
            zf = D / 2 + .012; [m.add(box(.045, H - .08, .028, .006).at(x * (W / 2 - .025), H / 2, zf), 'graphite', o) for x in (-1, 1)]; [m.add(box(W - .01, .06, .028, .006).at(0, y, zf), 'graphite', o) for y in (.07, H - .05, H * .52)]; p = glassp(W - .08, H - .14); p.uv = p.uv * [26, 100]; m.add(p.at(0, H / 2, zf - .004), 'perf', o); m.add(box(.022, .20, .03, .006).at(W / 2 - .028, 1.10, zf + .02), 'steel', o); m.add(cyl(.009, .012, 12).at(W / 2 - .028, 1.24, zf + .012, r=(90, 0, 0)), 'steel', o)
            for _ in range(34): m.add(glassp(.012, .0055).at(r.choice([-.19, -.13, .02, .10, .17]) + r.normal(0, .004), .2 + .0445 * r.integers(0, 40), zf + .004), 'led', o)
        else:
            y = .10
            while y < H - .14:
                u = r.choice([1, 2, 2, 4]); h = .0445 * u; zf = D / 2 - .03; m.add(box(W - .11, h - .004, .06, .004).at(0, y + h / 2, zf), r.choice(['graphite', 'dark', 'dark', 'steel']), o); n = 12 if u > 1 else 4
                for i in range(n):
                    if u > 1: m.add(box(.032, h - .018, .012, .003, 1).at(-.205 + i * .0345, y + h / 2, zf + .034), 'graphite', o); m.add(glassp(.006, .004).at(-.205 + i * .0345, y + h - .014, zf + .0412), 'led', o)
                    else: m.add(glassp(.007, .004).at(.09 + i * .02, y + h / 2, zf + .0312), 'led', o)
                for s in (-1, 1): m.add(tube([(s * .232, y + .008, zf + .03), (s * .232, y + .008, zf + .052), (s * .232, y + h - .012, zf + .052), (s * .232, y + h - .012, zf + .03)], .0035, 6, 1, False), 'steel', o)
                y += h
            for k in range(11): a = r.uniform(.2, 2.0); b = r.uniform(.2, 2.0); x = r.choice([-1, 1]); m.add(tube([(x * r.uniform(.05, .2), a, D / 2 + .01), (x * .20, a - .03, D / 2 + .07), (x * .255, (a + b) / 2, D / 2 + .075), (x * .20, b - .03, D / 2 + .07), (x * r.uniform(.05, .2), b, D / 2 + .01)], .0042, 6, .04), r.choice(['cable_a', 'cable_b', 'rubber']), o)
    m.save()
@model
def tray():
    m = Model('tray'); L = 2.4; r = np.random.default_rng(3)
    for s in (-1, 1): m.add(box(.012, .09, L, .003).at(s * .22, .03, 0), 'steel')
    for i in range(8): m.add(box(.44, .014, .03, .004).at(0, -.008, -L / 2 + (i + .5) * L / 8), 'steel')
    for k in range(17): x = -.18 + .36 * r.random(); y = .012 + .05 * r.random(); a = r.uniform(-.03, .03, 4); m.add(tube([(x, y, -L / 2), (x + a[0], y + .012, -L / 4), (x + a[1], y + .006, 0), (x + a[2], y + .012, L / 4), (x, y, L / 2)], r.uniform(.006, .013), 7, .12), r.choice(['cable_a', 'cable_b', 'rubber', 'rubber']))
    for s in (-1, 1): m.add(tube([(s * .22, .05, 0), (s * .22, 1.2, 0)], .006, 6, 1, False), 'steel')
    m.save()
@model
def pipes():
    m = Model('pipes'); L = 4.8
    def fl(x, y, z, r, a): m.add(lathe([(r * .9, -.03), (r * 1.32, -.03), (r * 1.36, -.022), (r * 1.36, .022), (r * 1.32, .03), (r * .9, .03)], 28, wear=[0, 0, 1, 1, 0, 0], cap=False).at(x, y, z, r=a), 'steel'); bolts(m, [tuple(np.array([np.cos(q) * r * 1.2, .03, np.sin(q) * r * 1.2]) @ rot(*a).T + [x, y, z]) for q in np.linspace(0, TAU, 10, endpoint=False)], .012, rr=a, h=.014)
    for x, y, r, mt in ((-.55, 0, .20, 'pale'), (.0, .06, .13, 'steel'), (.38, -.05, .10, 'copper'), (.66, .02, .07, 'graphite')):
        m.add(tube([(x, y, -L / 2), (x, y, L / 2)], r, 24, 1, False, False), mt); [fl(x, y, z, r, (90, 0, 0)) for z in (-L / 2, 0)]
        for z in (-1.2, 1.2): m.add(ring(r * 1.02, .012, 28, 8).at(x, y, z, r=(90, 0, 0)), 'dark')
    for z in (-1.8, .6): m.add(box(1.7, .05, .06, .008).at(0, -.26, z), 'graphite'); [m.add(tube([(s * .8, -.26, z), (s * .8, 1.4, z)], .009, 6, 1, False), 'steel') for s in (-1, 1)]
    m.add(cyl(.05, .22, 16).at(-.55, .18, .9), 'steel'); m.add(ring(.15, .013, 32, 8).at(-.55, .42, .9), 'amber'); [m.add(tube([(-.55, .42, .9), (-.55 + np.cos(a) * .15, .42, .9 + np.sin(a) * .15)], .008, 6, 1, False), 'amber') for a in np.linspace(0, TAU, 5, endpoint=False)]
    m.save()
@model
def fan():
    m = Model('fan'); R = .60
    m.add(lathe([(R + .10, -.20), (R + .10, .16), (R + .085, .19), (R + .04, .195), (R + .015, .17), (R, .10), (R, -.20)], 96, wear=[0, 0, 1, 1, 1, 0, 0], cap=False).at(r=(90, 0, 0)), 'graphite')
    for s in (-1, 1): m.add(box(1.9, .30, .30, .02, 3).at(0, s * .85, -.02), 'dark'); m.add(box(.30, 1.5, .28, .02, 3).at(s * .85, 0, -.02), 'dark')
    for x in (-.8, .8):
        for y in (-.8, .8): m.add(prism([(0, 0), (.32, 0), (0, .32)], .2, .012).at(-x * .75 / .8 * 1.0, -y * .75 / .8, .0, r=rot(90, 0, 0) if x < 0 and y > 0 else rot(90, 0, 0)), 'dark') if False else None
    bolts(m, [(np.cos(a) * (R + .068), np.sin(a) * (R + .068), .19) for a in np.linspace(0, TAU, 24, endpoint=False)], .016, rr=(90, 0, 0), h=.014)
    for k in range(7):
        n, c = 14, 12; v = []
        for i in range(n):
            t = i / (n - 1); r = .13 + t * (R - .15); ch = .22 + .12 * np.sin(t * 2.4); pit = np.radians(52 - 30 * t); sw = -.35 * t ** 1.5
            for j in range(c * 2):
                u = j / c if j < c else 2 - (j + .0) / c; u = min(u, 1); th = .012 * np.sqrt(max(u, 0)) * (1 - u) * 3.2 * (1 if j < c else -1); x = (u - .5) * ch; z = .06 * (1 - (2 * u - 1) ** 2) * .55 + th; a = sw + x * np.cos(pit) / r; zz = -x * np.sin(pit) + z * np.cos(pit); v.append((np.sin(a) * r, np.cos(a) * r, zz))
        q = c * 2; f = [(i * q + j, i * q + (j + 1) % q, (i + 1) * q + (j + 1) % q, (i + 1) * q + j) for i in range(n - 1) for j in range(q)] + [tuple(range(q))[::-1], tuple((n - 1) * q + j for j in range(q))]; m.add(P(v, f).at(r=(0, 0, k * 360 / 7)), 'steel', 'blades')
    m.add(lathe([(1e-4, .12), (.05, .115), (.10, .09), (.135, .04), (.145, -.02), (.145, -.10)], 48, wear=[0, 0, .3, 1, 0, 0], cap=False).at(r=(90, 0, 0)), 'graphite', 'blades'); bolts(m, [(np.cos(a) * .09, np.sin(a) * .09, .095) for a in np.linspace(0, TAU, 6, endpoint=False)], .012, rr=(90, 0, 0), obj='blades')
    m.add(lathe([(R + .08, -.12), (R + .08, .02), (R + .10, .04), (1.36, .04), (1.36, -.12)], 72, wear=[0, 0, 1, 0, 0], cap=False).at(r=(90, 0, 0)), 'graphite')
    for a in range(8): q = a / 8 * TAU + .39; m.add(box(.20, .05, .05, .008).at(np.cos(q) * (R + .17), np.sin(q) * (R + .17), .06, r=(0, 0, np.degrees(q))), 'steel')
    for r in np.linspace(.10, R + .04, 10): m.add(ring(r, .0042, 72, 6).at(0, 0, .235, r=(90, 0, 0)), 'steel', 'grill')
    for a in np.linspace(0, TAU, 12, endpoint=False): m.add(tube([(np.cos(a) * .08, np.sin(a) * .08, .245), (np.cos(a) * (R + .05), np.sin(a) * (R + .05), .245)], .0055, 6, 1, False), 'steel', 'grill')
    for a in (30, 150, 270): m.add(box(.05, R, .035, .006).at(np.cos(np.radians(a)) * R / 2, np.sin(np.radians(a)) * R / 2, -.24, r=(0, 0, a - 90)), 'graphite', 'grill')
    m.add(cyl(.11, .20, 32).at(0, 0, -.42, r=(90, 0, 0)), 'graphite', 'grill'); m.save()
@model
def cables():
    m = Model('cables'); r = np.random.default_rng(21); mt = ['rubber', 'rubber', 'cable_a', 'cable_b', 'rubber']
    for k in range(4):
        o = f'droop_{k}'; S = 5.0
        for i in range(26): z, y = r.normal(0, .10), r.normal(0, .06); sag = r.uniform(.5, 1.0) * (1.0 + k * .6); q = r.normal(0, .10); m.add(tube([(-S / 2, y, z), (-S / 4, y - sag * .72, z + q), (0, y - sag + r.normal(0, .05), z + q * 1.4), (S / 4, y - sag * .72, z + q), (S / 2, y, z)], r.choice([.008, .011, .016, .026]), 7, .12), mt[r.integers(5)], o)
    for k in range(2):
        o = f'hang_{k}'; H = 14
        for i in range(34):
            a, d = r.uniform(0, TAU), .16 * np.sqrt(r.random()); tw = r.uniform(.12, .3) * r.choice([-1, 1]); p = [(np.cos(a + y * tw) * d * (1 + .25 * np.sin(y * .8)) + .10 * np.sin(y * .35), -y, np.sin(a + y * tw) * d * (1 + .25 * np.sin(y * .8))) for y in np.linspace(0, H, 15)]; m.add(tube(p, r.choice([.010, .014, .022, .034]), 7, .25), mt[r.integers(5)], o)
        for y in np.arange(.8, H, 1.3): m.add(ring(.185 * (1 + .25 * np.sin(y * .8)), .012, 24, 6).at(.10 * np.sin(y * .35), -y, 0), 'graphite', o)
    m.save()
@model
def datahall():
    m = Model('datahall'); W, H, D = 150, 17, 62; m.add(box(W, H, D, .5).at(0, H / 2, 0), 'clad')
    for i in range(38): x = -W / 2 + W * (i + .5) / 38; [m.add(box(.5, H - 2.4, .7, .1).at(x, H / 2 - .4, s * (D / 2 + .2)), 'clad_rib') for s in (-1, 1)]
    for i in range(15): z = -D / 2 + D * (i + .5) / 15; [m.add(box(.7, H - 2.4, .5, .1).at(s * (W / 2 + .2), H / 2 - .4, z), 'clad_rib') for s in (-1, 1)]
    m.add(box(W + 1.2, 1.5, D + 1.2, .2).at(0, H + .2, 0), 'clad_rib'); [m.add(box(W - 8, 2.2, .6, .1).at(0, 4.2, s * (D / 2 + .5)), 'louver') for s in (-1, 1)]; [m.add(box(.35, .5, 1.2, .05).at(-W / 2 + 6 + i * 9.2, 7.2, s * (D / 2 + .8)), 'lampface') for i in range(16) for s in (-1, 1)]
    for x in (-52, 0, 52): m.add(box(14, 5, 12, .3).at(x, H + 2.5, -18), 'clad'); m.add(cyl(1.2, 9, 14, .1).at(x + 5, H, 12), 'steel')
    for x in (-68, 68): m.add(box(9, H + 6, 9, .3).at(x, (H + 6) / 2, D / 2 + 3), 'clad')
    o = 'chiller'; m.add(box(11, 2.3, 2.6, .12).at(0, 1.7, 0), 'pale', o); [m.add(box(.25, .6, 2.4, .05).at(x, .3, 0), 'dark', o) for x in (-5, -1.7, 1.7, 5)]; [m.add(lathe([(1.02, 0), (1.05, .35), (.98, .38), (.95, .05)], 18, wear=[0, 1, 1, 0], cap=False).at(-4.4 + i * 2.2, 2.85, 0), 'dark', o) for i in range(5)]; [m.add(lathe([(1e-3, .1), (.92, .06)], 18, cap=False).at(-4.4 + i * 2.2, 2.85, 0), 'louver', o) for i in range(5)]; m.add(box(10.6, 1.5, .1, .03).at(0, 1.6, 1.32), 'louver', o); m.add(box(10.6, 1.5, .1, .03).at(0, 1.6, -1.32), 'louver', o)
    m.save()
@model
def cooling_tower():
    m = Model('cooling_tower'); f = lambda y: 25.5 * np.sqrt(1 + ((y - 92) / 62) ** 2); ys = np.linspace(9, 122, 34); m.add(lathe([(f(y), y) for y in ys] + [(f(122) + .9, 122.4), (f(122) + .9, 123.6), (f(122) - 1.1, 123.6)] + [(f(y) - .9, y) for y in ys[::-1]] + [(f(9), 9)], 96, wear=[0] * 34 + [1, 1, 1] + [0] * 35, cap=False), 'tower_shell')
    for i in range(44): a, b = i / 44 * TAU, (i + 1) / 44 * TAU; r0, r1 = f(9) - .4, f(0) - 1.5; [m.add(tube([(np.cos(p) * r1, 0, np.sin(p) * r1), (np.cos(q) * r0, 9.4, np.sin(q) * r0)], .5, 6, 99, False), 'tower_shell') for p, q in ((a, b), (b, a))]
    m.add(lathe([(f(0) + 1, 0), (f(0) + 1, 1.6), (f(0) - 1, 1.8), (0, 1.8)], 96, wear=[0, 1, 0, 0], cap=False), 'tower_shell'); m.save()
@model
def pylon():
    m = Model('pylon'); S = lambda a, b, r=.07: m.add(tube([a, b], r, 4, 1e9, False), 'lattice'); lv = [(0, 4.6), (7, 3.75), (13.5, 3.0), (19.5, 2.35), (25, 1.8), (29.5, 1.42), (33, 1.25), (37, 1.12), (41, 1.0), (45, .75)]; C = lambda y, w: [(-w, y, -w), (w, y, -w), (w, y, w), (-w, y, w)]
    for (y0, w0), (y1, w1) in zip(lv[:-1], lv[1:]):
        a, b = C(y0, w0), C(y1, w1); th = .15 if y0 < 20 else .11
        for i in range(4):
            j = (i + 1) % 4; S(a[i], b[i], th); S(a[i], b[j], .055); S(a[j], b[i], .055); S(b[i], b[j], .06)
            if y0 < 20: c = tuple((np.array(a[i]) + np.array(b[j]) + np.array(a[j]) + np.array(b[i])) / 4); S(tuple((np.array(a[i]) + b[i]) / 2), c, .04); S(tuple((np.array(a[j]) + b[j]) / 2), c, .04)
    for y, L in ((31, 8.5), (36, 11), (41, 7.5)):
        for s in (-1, 1):
            w = 1.2
            for z in (-w, w): S((s * w, y, z), (s * L, y + .5, 0), .08); S((s * w, y + 2.2, z), (s * L, y + .5, 0), .07); 
            for t in (.25, .5, .75): p = np.array([s * (w + (L - w) * t), y + .5 * t, w * (1 - t)]); q = np.array([s * (w + (L - w) * t), y + 2.2 + (.5 - 2.2) * t, w * (1 - t)]); [S(tuple(p * [1, 1, k]), tuple(q * [1, 1, k]), .04) for k in (-1, 1)]; S(tuple(p), tuple(p * [1, 1, -1]), .04)
            for i in range(9): m.add(lathe([(.03, 0), (.17, .03), (.17, .07), (.03, .12)], 10, wear=[0, 1, 1, 0]).at(s * L, y + .3 - i * .24, 0), 'insul')
    for x in (-4.6, 4.6): [m.add(cyl(.8, .9, 12, .1).at(x, -.2, z), 'concrete') for z in (-4.6, 4.6)]
    m.save()
def icos(n, seed, sc, amp, fr=1.4, ridge=0):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=n, radius=1); v = np.array([q.co[:] for q in bm.verts]); f = [tuple(q.index for q in c.verts) for c in bm.faces]; bm.free(); q = v * fr + seed * 3.1; d = (fbm(q[:, 0] + 50, q[:, 1] + 50, 5, seed) + fbm(q[:, 1] + 50, q[:, 2] + 50, 5, seed + 1) + fbm(q[:, 2] + 50, q[:, 0] + 50, 5, seed + 2)) / 1.5 - 1
    if ridge: d = d + ridge * (.5 - np.abs(np.sin((q[:, 0] + d * 2) * 4) * np.cos((q[:, 2] - d * 2) * 4)))
    return P(v * (1 + amp * d)[:, None] * sc, f, np.clip(d * 2 + .3, 0, 1))
@model
def rocks():
    m = Model('rocks'); [m.add(icos(4, 3 + i * 5, [1.2, .75, 1.0], .75, 1.3), 'rock', f'rock_{i}') for i in range(4)]; [m.add(icos(5, 23 + i * 7, [2.6, .62, 1.05], .95, 2.1, .42), 'rock', f'cliff_{i}') for i in range(3)]; m.save()
@model
def outfall():
    m = Model('outfall'); m.add(lathe([(1.62, -7), (1.62, .9), (1.70, .96), (1.92, 1.0), (1.98, .94), (1.98, .55), (1.88, .5), (1.86, -7)], 80, wear=[0, 0, 1, 1, 1, 0, 0, 0], cap=False).at(0, 0, 0, r=(90, 0, 0)), 'rust')
    for z in (-1.6, -3.6): m.add(ring(1.90, .07, 80, 10).at(0, 0, z, r=(90, 0, 0)), 'rust')
    bolts(m, [(np.cos(a) * 1.84, np.sin(a) * 1.84, 1.0) for a in np.linspace(0, TAU, 28, endpoint=False)], .055, 'rust', (90, 0, 0), h=.05)
    m.add(prism([(-7, -1.2), (7, -1.2), (7, -3.4), (-7, -3.4)], 3.1, .06).at(0, -5.0, 0), 'concrete'); [m.add(prism([(s * 2.0, -1.2), (s * 7.2, -1.2), (s * 7.2, -3.4), (s * 2.0, -3.4)][::s], 7.2, .06).at(0, -4.8, 0), 'concrete') for s in (-1, 1)]; m.add(box(14.8, .9, 3.0, .07).at(0, 2.75, -2.2), 'concrete'); [m.add(prism([(s * 6.6, -1.3), (s * 11.5, 2.6), (s * 11.8, 1.8), (s * 7.2, -2.2)][::s], 5.4, .06).at(0, -5, 0), 'concrete') for s in (-1, 1)]
    m.add(lathe([(1.88, -2.2), (1.88, -1.32), (1.94, -1.26), (3.2, -1.26), (3.2, -2.2)], 72, wear=[0, 0, 1, 0, 0], cap=False).at(r=(90, 0, 0)), 'concrete'); m.add(box(4.4, 3.0, .7, .05).at(0, -3.4, -1.75), 'concrete')
    for x in np.linspace(-7, 7, 8): m.add(tube([(x, 3.2, -1.1), (x, 4.25, -1.1)], .035, 8, 1, False), 'rust')
    for y in (3.7, 4.25): m.add(tube([(-7, y, -1.1), (-2, y, -1.12), (2.4, y - .03, -1.05), (7, y, -1.1)], .03, 8, .4), 'rust')
    m.save()
@model
def coral():
    m = Model('coral'); r = np.random.default_rng(8)
    def grow(o, p, d, L, rad, lv):
        d = norm(d); q = p + d * L * .5 + r.normal(0, .05 * L, 3); e = p + norm(d + [0, .35, 0]) * L; n = 5; m.add(tube([p, q, e], np.interp(np.linspace(0, 1, 7), [0, .85, 1], [rad, rad * .72, rad * .30]) if False else rad * .85, 7, L / 3), 'coral', o); m.add(ellip([rad * .84] * 3, 8).at(*e), 'coral', o)
        if lv:
            for _ in range(r.integers(2, 5)): t = r.uniform(.35, 1); grow(o, p + (e - p) * t, d + r.normal(0, .62, 3) + [0, .22, 0], L * r.uniform(.55, .85), rad * .80, lv - 1)
    for k in range(4):
        for _ in range(7): a = r.uniform(0, TAU); grow(f'stag_{k}', np.array([np.cos(a) * .12, -.04, np.sin(a) * .12]), np.array([np.cos(a) * r.uniform(.3, 1.1), .8, np.sin(a) * r.uniform(.3, 1.1)]), .26, .024, 3)
    for k in range(2):
        o = f'table_{k}'; g = lathe([(.05, 0), (.07, .16), (.22, .26), (.62, .33), (.66, .345), (.60, .36), (.2, .30), (0, .27)], 48, cap=False); g.v[:, 1] += .05 * fbm(g.v[:, 0] * 3 + 9, g.v[:, 2] * 3 + 9, 3, 5 + k); g.v[:, [0, 2]] *= (1 + .3 * (fbm(np.arctan2(g.v[:, 0], g.v[:, 2]) * 2 + 9, g.v[:, 1] * 0 + k, 3, 9) - .5))[:, None]; m.add(g, 'coral', o)
        for _ in range(260): a, d = r.uniform(0, TAU), .60 * np.sqrt(r.random()); m.add(tube([(0, 0, 0), (r.normal(0, .012), r.uniform(.03, .07), r.normal(0, .012))], .009, 5, 1, False), 'coral', o) if False else m.add(P(ellip([.011, .038, .011], 6).v, ellip([1, 1, 1], 6).f).at(np.cos(a) * d, .355 + .02 * r.random(), np.sin(a) * d), 'coral', o)
    m.add(icos(5, 4, [.5, .36, .5], .25, 1.3, .16), 'coral', 'brain_0'); m.add(icos(5, 9, [.8, .42, .7], .4, 1.6, .10), 'coral', 'brain_1')
    a = grid(1, 1, 8, 2); m.add(P([(-.5, 0, 0), (-.18, .10, .025), (.25, .085, .022), (.42, .02, .008), (.62, .13, 0), (.62, -.13, 0), (.42, -.02, .008), (.25, -.085, .022), (-.18, -.10, .025), (-.18, .10, -.025), (.25, .085, -.022), (.42, .02, -.008), (.42, -.02, -.008), (.25, -.085, -.022), (-.18, -.10, -.025)], [(0, 8, 1), (1, 8, 7, 2), (2, 7, 6, 3), (3, 6, 5, 4), (0, 9, 14), (9, 10, 13, 14), (10, 11, 12, 13), (11, 4, 5, 12), (0, 1, 9), (1, 2, 10, 9), (2, 3, 11, 10), (3, 4, 11), (0, 14, 8), (8, 14, 13, 7), (7, 13, 12, 6), (6, 12, 5)]), 'fish', 'fish')
    m.save()
@model
def ship():
    m = Model('ship'); L = 44; N, K = 60, 22; v = []; dk = lambda t: 5.4 + 3.2 * max(0, (t - .62) / .38) ** 2 + 1.0 * max(0, (.2 - t) / .2) ** 1.5
    for i in range(N):
        t = i / (N - 1); z = -L / 2 + L * t; b = 4.7 * (np.sin(np.pi * min(t / .5, 1) / 2) ** .42 if t < .5 else (1 - ((t - .5) / .5) ** 2.6) ** .85); b = max(b, .06); fl = .55 + .45 * (1 - max(0, (t - .55) / .45)); kl = .0 + 2.8 * max(0, (t - .86) / .14) ** 2 + 2.0 * max(0, (.12 - t) / .12) ** 1.4
        for j in range(K):
            u = j / (K - 1); y = kl + (dk(t) - kl) * u ** 1.05; w = b * (1 - (1 - min(u * 1.45, 1)) ** (2.6 * fl)) ** (.55) * (fl + (1 - fl) * u ** 1.4); v.append((w, y, z + 3.0 * max(0, (t - .7) / .3) ** 2 * (u - .5)))
    n0 = len(v); v += [(-x, y, z) for x, y, z in v]; f = []
    for i in range(N - 1):
        for j in range(K - 1): q = (i * K + j, i * K + j + 1, (i + 1) * K + j + 1, (i + 1) * K + j); f += [q, tuple(n0 + a for a in q[::-1])]
    for j in range(K - 1): f += [(j, n0 + j, n0 + j + 1, j + 1)]
    m.add(P(v, f, None, [(p[2] / 10, p[1] / 10) for p in v]), 'hullrust'); top = [v[i * K + K - 1] for i in range(N)]; d = []; 
    for p in top: d += [(p[0] * .985, p[1] - .95, p[2]), (-p[0] * .985, p[1] - .95, p[2])]
    m.add(P(d, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(N - 1)]), 'rust'); [m.add(tube([(s * p[0], p[1], p[2]) for p in top], .10, 8, 9, False), 'rust') for s in (-1, 1)]
    for y in (1.9, 3.9): [m.add(tube([(s * (v[i * K + int(K * y / 6.2)][0] + .03), v[i * K + int(K * y / 6.2)][1], v[i * K + int(K * y / 6.2)][2]) for i in range(4, N - 6)], .07, 6, 9, False), 'hullrust') for s in (-1, 1)]
    def wins(x, y, z, n, w, sp, ax): [m.add(box(*((w, .75, .08) if ax == 'z' else (.08, .75, w)), .03).at(*((x + (i - (n - 1) / 2) * sp, y, z) if ax == 'z' else (x, y, z + (i - (n - 1) / 2) * sp))), 'black') for i in range(n)]
    for (w, h, dd, y, z) in ((7.0, 2.7, 9.5, 6.1, -11), (6.2, 2.5, 7.0, 8.6, -10.4), (5.2, 2.4, 4.6, 11.0, -9.8)): m.add(box(w, h, dd, .14, 3).at(0, y, z), 'shippaint'); m.add(box(w + .7, .14, dd + .7, .04).at(0, y + h / 2, z), 'rust'); wins(0, y + .35, z + dd / 2 + .02, 5, .8, w / 5.6, 'z'); [wins(s * w / 2, y + .35, z, 4, .8, dd / 5, 'x') for s in (-1, 1)]
    m.add(cyl(.9, 4.2, 24, .08, .75).at(0, 9.6, -14), 'rust'); m.add(tube([(0, 12.2, -9.8), (0, 20.5, -10.2)], .13, 8, 4), 'rust'); m.add(tube([(-2.2, 17.2, -10), (2.2, 17.2, -10)], .07, 6, 9, False), 'rust'); [m.add(tube([(0, 20, -10.2), (s * 3.2, 12, -13)], .025, 4, 9, False), 'dark') for s in (-1, 1)]
    for s in (-1, 1): m.add(tube([(s * 2.4, 4.6, 6), (s * 1.7, 13.5, 6.2)], .20, 10, 3), 'rust')
    m.add(tube([(-1.8, 13.4, 6.2), (1.8, 13.4, 6.2)], .20, 10, 9, False), 'rust'); m.add(tube([(0, 6.0, 5.6), (0, 11.5, -1.5), (0, 14.8, -5.5)], .16, 8, 3), 'rust'); m.add(tube([(0, 6.2, 6.6), (.4, 11.0, 13.5), (.7, 14.5, 18.5)], .16, 8, 3), 'rust'); m.add(tube([(0, 13.4, 6.2), (.4, 14.6, 12), (.7, 14.5, 18.5)], .03, 5, 2), 'dark'); m.add(tube([(.7, 14.5, 18.5), (.75, 9.5, 18.7)], .025, 5, 9, False), 'dark'); m.add(tube([(0, 13.4, 6.2), (0, 14.4, 0), (0, 14.8, -5.5)], .03, 5, 2), 'dark')
    for i in range(9): m.add(box(2.6, .9, 2.2, .08).at(0, 5.1, -3.2 + i * 0) if i == 0 else cyl(.35, .9, 14, .04).at(rng.uniform(-3, 3), 4.45, rng.uniform(-4, 14)), 'rust')
    m.add(box(3.4, 1.1, 5.0, .10).at(0, 5.0, 11.5), 'rust')
    for i in range(16): t = .74 + i * .016; p = top[int(t * (N - 1))]; [m.add(tube([(s * p[0], p[1], p[2]), (s * p[0], p[1] + 1.0, p[2])], .03, 5, 9, False), 'rust') for s in (-1, 1)]
    [m.add(tube([(s * top[int(t * (N - 1))][0], top[int(t * (N - 1))][1] + 1.0, top[int(t * (N - 1))][2]) for t in np.linspace(.74, .985, 12)], .03, 5, 9, False), 'rust') for s in (-1, 1)]; m.save()
@model
def recliner():
    m = Model('recliner'); prof = [(-1.02, .52), (-.78, .55), (-.45, .60), (-.18, .56), (.0, .50), (.16, .54), (.42, .72), (.68, .90), (.88, 1.02)]; c = curve([(0, y, z) for z, y in prof], .035); W = lambda t: .30 + .035 * np.sin(np.pi * t) - .05 * max(0, (t - .82) / .18); n = len(c); t = norm(np.gradient(c, axis=0)); nn = np.stack([np.zeros(n), t[:, 2], -t[:, 1]], 1); K = 16
    def shell(off, th, k, mat, wd=1.0, dish=.05):
        v = []
        for i in range(n):
            a = np.linspace(0, TAU, K * 2, endpoint=False); x = np.sign(np.cos(a)) * np.abs(np.cos(a)) ** (2 / k) * W(i / (n - 1)) * wd; h = np.sign(np.sin(a)) * np.abs(np.sin(a)) ** (2 / 2.6) * th; e = min(1, min(i, n - 1 - i) / 3.0) ** .5; v.append(c[i] + nn[i] * (off + (h * (.35 + .65 * e)) + dish * (x / .33) ** 2)[:, None] + np.stack([x * (.9 + .1 * e), 0 * x, 0 * x], 1))
        q = K * 2; m.add(P(np.vstack(v), [(i * q + j, i * q + (j + 1) % q, (i + 1) * q + (j + 1) % q, (i + 1) * q + j) for i in range(n - 1) for j in range(q)] + [tuple(range(q))[::-1], tuple((n - 1) * q + j for j in range(q))]), mat)
    shell(-.055, .040, 4, 'ceramic', 1.12); shell(.0, .038, 3.4, 'leather')
    for i in range(6, n - 4, 7): m.add(tube([c[i] + nn[i] * (.036 + .05 * (x / .33) ** 2) + [x, 0, 0] for x in np.linspace(-.28, .28, 9)], .005, 6, 1, False), 'dark')
    m.add(lathe([(.30, 0), (.31, .012), (.30, .05), (.16, .08), (.10, .12), (.09, .40), (.13, .46)], 40, wear=[0, 1, 1, 0, 0, 0, 0]).at(0, 0, -.05), 'steel')
    for s in (-1, 1): m.add(tube([(s * .36, .50, .12), (s * .42, .66, .16), (s * .43, .70, .0), (s * .42, .69, -.35), (s * .40, .64, -.45)], .022, 12, .03), 'steel'); m.add(box(.075, .035, .36, .014, 3).at(s * .43, .725, -.14), 'leather')
    hd = np.array([0, 1.16, .80]); a = np.linspace(-.1, np.pi + .1, 25); m.add(tube([hd + [np.cos(q) * .215, np.sin(q) * .215 * .55 + .02, -np.sin(q) * .17] for q in a], .014, 10, 1, False), 'steel'); m.add(tube([hd + [np.cos(q) * .198, np.sin(q) * .198 * .55 + .02, -np.sin(q) * .155] for q in a], .005, 8, 1, False), 'halo', 'halo')
    for q in np.linspace(.2, np.pi - .2, 9): p = hd + [np.cos(q) * .222, np.sin(q) * .222 * .55 + .025, -np.sin(q) * .17]; m.add(tube([p, p + [np.cos(q) * .05, .10, .05], [np.cos(q) * .05, 1.75, 1.12], [np.cos(q) * .03, 2.6, 1.16], [np.cos(q) * .03, 3.6, 1.16]], .0065, 6, .08), 'rubber')
    m.add(cyl(.055, .9, 20).at(0, 2.75, 1.16), 'steel'); m.add(tube([(.38, .1, .5), (.45, .9, .62), (.52, 1.25, .45)], .016, 10, .05), 'steel'); m.add(box(.30, .19, .02, .008).at(.52, 1.32, .42, r=(-12, -32, 0)), 'dark'); p = glassp(.26, .15); m.add(p.at(.5145, 1.323, .431, r=(-12, -32, 0)), 'vitals', 'halo'); m.save()
@model
def bank():
    """Twelve metres of racks as one light piece, for halls that never end."""
    m = Model('bank'); L, H, D = 12.0, 2.25, 1.15; r = np.random.default_rng(17); m.add(box(D, H, L - .10, .02).at(0, H / 2, 0), 'graphite')
    for i in range(20):
        z = -L / 2 + .3 + i * .6
        for s in (-1, 1):
            m.add(box(.02, H - .14, .55, .006, 1).at(s * (D / 2 + .008), H / 2, z), 'dark'); m.add(box(.03, .16, .02, .004, 1).at(s * (D / 2 + .028), 1.1, z + .23), 'steel')
            for _ in range(9): g = glassp(.034, .013); m.add(g.at(s * (D / 2 + .0205), .2 + .0445 * r.integers(0, 42), z + r.uniform(-.2, .2), r=(0, 90 * s, 0)), 'led')
    m.add(box(.44, .07, L - .06, .01).at(0, H + .40, 0), 'steel'); [m.add(tube([(x, H + .47, -L / 2), (x + .02, H + .455, 0), (x, H + .47, L / 2)], .028, 6, 3), r_) for x, r_ in ((-.14, 'rubber'), (-.06, 'cable_a'), (.03, 'rubber'), (.12, 'cable_b'))]; m.save()
@model
def bank_far():
    """The same twelve metres, for far away."""
    m = Model('bank_far'); L, H, D = 12.0, 2.25, 1.15; r = np.random.default_rng(18); m.add(box(D, H, L - .10, .03, 1).at(0, H / 2, 0), 'graphite'); m.add(box(.44, .12, L - .06, .02, 1).at(0, H + .43, 0), 'rubber')
    for i in range(20):
        for s in (-1, 1):
            for _ in range(3): m.add(glassp(.060, .022).at(s * (D / 2 + .012), .2 + .0445 * r.integers(0, 42), -L / 2 + .3 + i * .6 + r.uniform(-.2, .2), r=(0, 90 * s, 0)), 'led')
    m.save()
@model
def patient():
    """A body on the couch under a sheet: the sheet is a height field dropped over the posed figure."""
    import bpy as B
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector as Ve, Matrix as Mx
    m = Model('patient'); P0 = os.path.join(OUT, 'p_puff.glb'); B.ops.wm.read_factory_settings(use_empty=True); B.ops.import_scene.gltf(filepath=os.path.join(OUT, 'p_coat.glb')); o = [q for q in B.data.objects if q.type == 'MESH' and q.vertex_groups][0]; arm = [q for q in B.data.objects if q.type == 'ARMATURE'][0]
    N = ['hips', 'spine', 'chest', 'neck', 'head'] + [f'{b}_{s}' for s in 'LR' for b in ('clav', 'arm', 'fore', 'hand', 'thigh', 'shin', 'foot', 'toe')]; par = [-1, 0, 1, 2, 3, 2, 5, 6, 7, 0, 9, 10, 11, 2, 13, 14, 15, 0, 17, 18, 19]
    g2y = lambda p: np.array([p[0], p[2], -p[1]]); J = np.array([g2y(arm.data.bones[n].head_local) for n in N]); V = np.array([g2y(o.matrix_world @ v.co) for v in o.data.vertices]); W = np.zeros((len(V), 21)); gn = {g.index: N.index(g.name) for g in o.vertex_groups}
    for v in o.data.vertices:
        for g in v.groups: W[v.index, gn[g.group]] = g.weight
    ca = o.data.color_attributes[0]; part = np.array([ca.data[i].color[1] for i in range(len(ca.data))]) if len(ca.data) == len(V) else np.zeros(len(V)); F = [tuple(p.vertices) for p in o.data.polygons]
    pose = {'hips': (-90, 0, 0), 'spine': (9, 0, 0), 'chest': (19, 0, 0), 'neck': (8, 0, 0), 'head': (4, 4, 0), 'arm_L': (-6, 0, -30), 'fore_L': (10, 0, 0), 'arm_R': (-6, 0, 30), 'fore_R': (10, 0, 0), 'thigh_L': (-8, 0, -4), 'shin_L': (14, 0, 0), 'thigh_R': (-6, 0, 4), 'shin_R': (11, 0, 0), 'foot_L': (30, 0, 0), 'foot_R': (30, 0, 0)}
    A, T = [], []
    for i, n in enumerate(N): R = rot(*pose.get(n, (0, 0, 0))); q = par[i]; a = R if q < 0 else A[q] @ R; p = J[i] if q < 0 else A[q] @ J[i] + T[q]; A.append(a); T.append(p - a @ J[i])
    X = sum(W[:, i:i + 1] * (V @ A[i].T + T[i]) for i in range(21)); X = X @ rot(0, 180, 0).T; X -= X[W[:, 0] > .5].mean(0); X += [0, .78, .02]
    KEEP = [f for f in F if max(X[i][2] for i in f) > .345]; m.add(P(X, KEEP, part), 'body', 'person'); hd = X[part > .7].mean(0) if (part > .7).any() else X[:, 1].max(); print('head at', hd)
    prof = curve([(0, y, z) for z, y in [(-1.02, .52), (-.78, .55), (-.45, .60), (-.18, .56), (.0, .50), (.16, .54), (.42, .72), (.68, .90), (.88, 1.02)]], .035); bv = BVHTree.FromPolygons([Ve(x) for x in X], F); nx, nz = 64, 128; xs = np.linspace(-.52, .52, nx); zs = np.linspace(-1.24, .40, nz); H = np.zeros((nz, nx))
    for j, z in enumerate(zs):
        for i, x in enumerate(xs):
            h = np.interp(z, prof[:, 2], prof[:, 1]) + .05 if abs(x) < .33 else .30 - .5 * (abs(x) - .33); hit = bv.ray_cast(Ve((x, 2.2, z)), Ve((0, -1, 0))); H[j, i] = max(h, (hit[0].y + .012) if hit[0] and z > -1.13 else -9)
    # cloth does not follow a body into its hollows: it spans them, from toe to toe, from toe to shin, from hip to the edge of the couch
    def span(h, at, lo, hi, sag):
        k = [i for i in range(len(at)) if lo <= at[i] <= hi]; hull = []
        for i in k:
            q = (at[i], h[i])
            while len(hull) > 1 and (hull[-1][1] - hull[-2][1]) * (q[0] - hull[-2][0]) <= (q[1] - hull[-2][1]) * (hull[-1][0] - hull[-2][0]): hull.pop()
            hull.append(q)
        out = h.copy(); hx, hy = [q[0] for q in hull], [q[1] for q in hull]
        for i in k: c = np.interp(at[i], hx, hy); out[i] = max(h[i], c - sag * min(1, max(0, c - h[i]) / (sag * 1.35)))
        return out
    pd = np.pad(H, 1, mode='edge'); H = np.maximum(H, np.maximum.reduce([pd[1 + a:nz + 1 + a, 1 + c:nx + 1 + c] for a in (-1, 0, 1) for c in (-1, 0, 1)]) - .012); base = H.copy()
    for j in range(nz): H[j] = span(H[j], xs, -.36, .36, .060)
    for i in range(nx): H[:, i] = span(H[:, i], zs, -1.14, -.10, .115)
    base = np.maximum(base, H - .012)
    for _ in range(16): B2 = (np.roll(H, 1, 0) + np.roll(H, -1, 0) + np.roll(H, 1, 1) + np.roll(H, -1, 1)) / 4; B2[0], B2[-1], B2[:, 0], B2[:, -1] = H[1], H[-2], H[:, 1], H[:, -2]; H = np.maximum(base, B2)
    zz, xx = np.meshgrid(zs, xs, indexing='ij'); fall = np.clip((-1.05 - zz) / .17, 0, 1); H -= .62 * fall ** 1.6; H += .010 * (1 - 2 * np.abs(fbm(xx * 7 + 9, zz * 3 + 9, 4, 77) - .5)) + .006 * fbm(xx * 22, zz * 9, 3, 78); edge = np.clip((np.abs(xx) - .36) / .16, 0, 1); H -= .20 * edge ** 1.3 * (1 + .22 * fbm(zz * 2.2 + 5, xx * 0 + 3, 3, 79)); v = np.stack([xx * (1 - .16 * edge) + .010 * np.sin(zz * 13 + 1.5 * np.sin(zz * 5)) * edge, np.maximum(H, .16 + .05 * fbm(xx * 5 + 3, zz * 5 + 1, 3, 80)), zz], -1).reshape(-1, 3); m.add(P(v, [(j * nx + i, (j + 1) * nx + i, (j + 1) * nx + i + 1, j * nx + i + 1) for j in range(nz - 1) for i in range(nx - 1)], None, np.stack([xx + .5, zz], -1).reshape(-1, 2)), 'sheet', 'sheet'); m.save()
for n, fn in MODELS.items():
    if not ONLY or n in ONLY:
        try: fn()
        except Exception as e: import traceback; traceback.print_exc(); print('FAILED', n, e, flush=True)
