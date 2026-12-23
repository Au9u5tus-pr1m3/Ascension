"""The glass bow. A faceted lantern of glass and bright steel, floor included, with the chair's rail down the middle."""
from kit import *; from dress import *; from parts_lead import *
m = Mod('glass_bridge', 28, 5); g = m.rng
# stations: z, half floor, half waist, waist height, half roof, roof height
S = [(0, 4.3, 5.7, 2.3, 3.3, 5.0), (-6, 5.1, 6.7, 2.4, 4.0, 5.3), (-12, 5.6, 7.3, 2.45, 4.4, 5.45), (-18, 5.6, 7.3, 2.45, 4.4, 5.45), (-23.5, 4.5, 5.7, 2.3, 3.3, 5.1), (-28, 3.0, 3.7, 2.05, 2.0, 4.25)]
KEEL = [(.80, -1.15), (.82, -1.35), (.84, -1.5), (.84, -1.5), (.80, -1.3), (.70, -.85)]
def ring(i): z, f, w, wy, r, ry = S[i]; k, ky = KEEL[i]; return dict(fl=np.array([-f, 0, z]), fr=np.array([f, 0, z]), wl=np.array([-w, wy, z]), wr=np.array([w, wy, z]), rl=np.array([-r, ry, z]), rr=np.array([r, ry, z]), kl=np.array([-f * k, ky, z]), kr=np.array([f * k, ky, z]))
G = [ring(i) for i in range(6)]
def beam(a, b, r=.055, mat='chrome', cap=True):
    d = unit(b - a); m.add(tube([a, b], r, 16, 0), mat); m.add(tube([a, b], r * .55, 8, 0).moved((0, r * .75, 0)), 'gun') if False else None
def node(p, r=.085): m.add(lathe([(0, -r)] + [(math.sin(t) * r, -math.cos(t) * r) for t in np.linspace(.25, math.pi - .25, 12)] + [(0, r)], 20, 0), 'chrome', p)
E = [('fl', 'wl'), ('wl', 'rl'), ('rl', 'rr'), ('rr', 'wr'), ('wr', 'fr'), ('fl', 'kl'), ('kl', 'kr'), ('kr', 'fr')]
m.part('mv_glass')
for i in range(5):                                    # panes between stations, split in two along the length for the big ones
    a, b = G[i], G[i + 1]
    for p, q in E: m.add(pane([a[p], a[q], b[q], b[p]]), 'glass')
f = G[5]; m.add(pane([f['fl'], f['fr'], f['wr'], f['wl']]), 'glass'); m.add(pane([f['wl'], f['wr'], f['rr'], f['rl']]), 'glass'); m.add(pane([f['kl'], f['kr'], f['fr'], f['fl']]), 'glass')
m.body()
for i in range(6):
    for p, q in E:
        if i in (0,): beam(G[i][p], G[i][q], .09)
        else: beam(G[i][p], G[i][q], .05 if i in (1, 2, 3) else .058)
    [node(G[i][k]) for k in G[i]]
    if i < 5:
        for k, r in (('wl', .062), ('wr', .062), ('rl', .062), ('rr', .062), ('fl', .07), ('fr', .07), ('kl', .05), ('kr', .05)): beam(G[i][k], G[i + 1][k], r)
        for p, q in (('fl', 'wl'), ('wl', 'rl'), ('rr', 'wr'), ('wr', 'fr')):    # a thinner mullion halfway
            t = .5; beam((G[i][p] + G[i + 1][p]) / 2, (G[i][q] + G[i + 1][q]) / 2, .022, 'chrome')
beam((f['fl'] + f['fr']) / 2 + [0, 0, 0], (f['wl'] + f['wr']) / 2, .03, 'gun') if False else None
# glass floor in a bright steel grid
xs = lambda z: np.interp(-z, [-s[0] for s in S], [s[1] for s in S]); zs = np.arange(0, -28.01, -3.5)
for z in zs[1:-1]: x = xs(z); m.add(rail([(-x, -.035, z), (x, -.035, z)], .045, .07, .012, 0), 'chrome'); m.add(rail([(-x, -.09, z), (x, -.09, z)], .03, .05, .008, 0), 'gun')
for x in (-3.4, -.62, .62, 3.4): z1 = next((-z for z in np.arange(28, 0, -.2) if xs(-z) > abs(x) + .05), -28); m.add(rail([(x, -.035, 0), (x, -.035, z1)], .045, .07, .012, 0), 'chrome')
m.part('mv_floor_glass'); fl = [(-xs(z), z) for z in zs] + [(xs(z), z) for z in zs[::-1]]
for z0, z1 in zip(zs, zs[1:]):
    for x0, x1 in ((-9, -3.4), (-3.4, -.62), (-.62, .62), (.62, 3.4), (3.4, 9)): c = lambda x, z: np.array([np.clip(x, -xs(z), xs(z)), -.012, z]); m.add(pane([c(x0, z0), c(x1, z0), c(x1, z1), c(x0, z1)]), 'glass_floor')
m.body(); m.solid(Piece([(-7, 0, 1), (7, 0, 1), (7, 0, -29), (-7, 0, -29)], [(0, 1, 2), (0, 2, 3), (0, 2, 1), (0, 3, 2)]))
for s in (-1, 1):
    for i in range(5): a, b = G[i]['fr'], G[i + 1]['fr']; q = np.array([-.35, 0, 0]); V = [(p[0] * s, y, p[2]) for p in (a + q, b + q) for y in (0, 2.6)]; m.solid(Piece(V, [(0, 1, 3), (0, 3, 2), (0, 3, 1), (0, 2, 3)]))
m.solid(rbox(7, 3, .2, 0), (0, 1.5, -27.4)); [m.solid(rbox(4.6, 3, .3, 0), (x, 1.5, .15)) for x in (-3.25, 3.25)]
# the chair's rail: a machined trough let into the glass
for x in (-.36, .36): m.add(rail([(x, -.045, -1.3), (x, -.045, -25.5)], .15, .09, .016, 0), 'graphite'); m.add(rail([(x, .012, -1.5), (x, .012, -25.3)], .055, .04, .010, 0), 'chrome'); m.add(rail([(x + (.055 if x > 0 else -.055), .003, -1.5), (x + (.055 if x > 0 else -.055), .003, -25.3)], .012, .010, .003, 0), 'glow_amber')
m.add(rail([(0, -.04, -1.3), (0, -.04, -25.5)], .16, .08, .014, 0), 'graphite'); m.add(rail([(0, .0, -1.5), (0, .0, -25.3)], .12, .02, .006, 0), 'dark')
for z in np.arange(-1.8, -25.2, -.30): m.add(rbox(.085, .016, .11, .005, 1), 'gun', (0, .013, z))
for z in np.arange(-2.2, -25, -1.75): m.add(rail([(-.44, -.05, z), (.44, -.05, z)], .07, .06, .012, 0), 'graphite'); m.bolts([(x, .001, z) for x in (-.415, .415)], (0, 1, 0), .011, .005)
for z in (-1.4, -25.45): m.add(plate(1.0, .26, .08, .05, .016), 'pale', (0, .02, z), rot=(-90, 0, 0)); m.add(rail([(-.34, .065, z), (.34, .065, z)], .05, .05, .012, 0), 'amber')

def ringdesk(c, R, h, screens, seed):
    """A round console: banded drum, sloping instrument collar, hollow lit centre, light at its foot."""
    c = np.asarray(c, float); Y = np.array([0, 1, 0]); w = R * .36
    m.add(lathe([(R * 1.16, 0), (R * 1.16, .05), (R * 1.08, .09), (R * 1.02, .12), (R * 1.02, h * .62), (R * 1.05, h * .66), (R * 1.05, h * .84), (R * .98, h * .93), (R - w, h * 1.10), (R - w - .03, h * 1.06), (R - w - .03, h * .4), (R - w, h * .36)], 96, .014), 'graphite', c); m.add(lathe([(R * 1.19, .0), (R * 1.24, .0), (R * 1.24, .035), (R * 1.19, .045)], 96, .008), 'steel', c); m.add(band(R * 1.172, .012, .018, 96, .004), 'glow_amber', c + Y * .062); m.add(band(R * 1.055, .018, .03, 96, .006), 'steel', c + Y * h * .75); m.add(band(R - w + .02, .03, .03, 96, .008), 'steel', c + Y * h * 1.095); m.add(band(R - w - .03, .012, .012, 72, .003), 'glow_amber', c + Y * h * .86)
    m.add(lathe([(0, h * .34), (R - w - .02, h * .34), (R - w - .02, h * .38), (0, h * .38)], 48, .006), 'dark', c); m.add(lathe([(0, h * .38), (R * .16, h * .38), (R * .14, h * .55), (R * .06, h * .6), (R * .06, h * 1.0), (0, h * 1.02)], 32, .01), 'gun', c); m.add(lathe([(.022, 0), (.026, .01), (.026, .16), (.022, .17), (0, .17)], 20, .003), 'glow_amber', c + Y * h * 1.0)
    for i in range(int(R * 18)): a = i / int(R * 18) * tau; q = c + [math.sin(a) * R * 1.025, h * .38, math.cos(a) * R * 1.025]; m.panel(R * .27, h * .38, q, rot=(0, math.degrees(a), 0), t=.014, mat=g.choice(['graphite', 'graphite', 'pale', 'gun']), amber=.3 if g.random() < .15 else 0, c=.02) if i % 2 == 0 else m.bolts([q + [0, d * h * .15, 0] for d in (-1, 1)], (math.sin(a), 0, math.cos(a)), .009, .005)
    sl = math.degrees(math.atan2(h * .17, w * .98)); n = screens
    for i in range(n):
        a = (i + .5) / n * tau + seed; rm = R - w * .52; M = rotm(0, math.degrees(a), 0) @ rotm(sl, 0, 0); p = c + [math.sin(a) * rm, h * 1.035, math.cos(a) * rm]; put = lambda v, M=M, p=p: p + M @ np.asarray(v, float); sw = tau * rm / n * .8
        if i % 3 != 2: m.add(prism(octo(sw, w * .74, .02), .03, .006), 'dark', put((0, .004, 0)), R=M @ rotm(-90, 0, 0)); m.add(quad(sw - .05, w * .60), 'scr_' + ['radar', 'bars', 'wave', 'orbit', 'rows'][(i + int(seed * 10)) % 5], put((0, .0205, 0)), R=M @ rotm(-90, 0, 0))
        else: desk_controls(m, put, M, sw, w * .7, g, 2)
for x, z, R, h, n in ((-4.0, -10.2, 1.25, .92, 9), (4.0, -10.2, 1.25, .92, 9), (-3.5, -19.6, .82, .86, 6), (3.5, -19.6, .82, .86, 6)): ringdesk((x, 0, z), R, h, n, .3 + abs(z) * .1); m.solid(lathe([(0, 0), (R * 1.15, 0), (R * 1.15, 1.2), (0, 1.2)], 16, 0), (x, 0, z))
def post(x, z, h=.95): m.add(lathe([(.09, 0), (.09, .02), (.035, .05), (.026, .1), (.026, h - .2), (.038, h - .17), (.038, h - .14), (0, h - .14)], 24, .004), 'gun', (x, 0, z)); m.add(lathe([(.024, 0), (.027, .01), (.027, .15), (0, .16)], 20, .003), 'glow_amber', (x, h - .14, z)); m.add(lathe([(.030, 0), (.034, .004), (.034, .02), (0, .024)], 20, .002), 'steel', (x, h + .02, z)); m.mark(f'omni_post{len(m.marks)}', (x, h - .05, z), energy=.55, range=3.4, color='#ffb468')
for x, z in ((-5.0, -5.2), (5.0, -5.2), (-5.7, -15.2), (5.7, -15.2), (-3.4, -24.6), (3.4, -24.6)): post(x, z)
def wingdesk(s):
    """The long curved desks either side of the door, thick with instruments."""
    A = np.radians(np.linspace(18, 74, 26)); c = np.array([s * 1.2, 0, -1.2]); P = [c + [s * math.sin(a) * 3.1, 0, -math.cos(a) * 3.1] for a in A]; pr = [(-.34, .02), (-.30, .5), (-.42, .70), (-.40, .84), (.02, 1.02), (.30, 1.05), (.33, .98), (.30, .3), (.26, .02)]; Q, qw = fillet([(x * s, y) for x, y in pr], .018, 3, True); m.add(sweep(Q, P, False, qw), 'graphite')
    for off, y, r in ((.335, 1.0, .02), (-.41, .70, .014)): m.add(tube([p + unit(p - c) * -off * 1 + [0, y, 0] for p in P], r, 12, 0), 'steel' if off > 0 else 'glow_amber') if off < 0 else m.add(tube([p + unit(p - c) * off + [0, y + .02, 0] for p in P], r, 12, 0), 'steel')
    n = 7
    for i in range(n):
        a = math.radians(18 + (i + .5) * 56 / n); q = c + [s * math.sin(a) * 3.1, 0, -math.cos(a) * 3.1]; out = unit(q - c); M = np.column_stack([np.cross([0, 1, 0], -out), [0, 1, 0], -out]); M = M @ rotm(-23, 0, 0); p = q - out * .19 + [0, .938, 0]; put = lambda v, M=M, p=p: p + M @ np.asarray(v, float)
        if i in (1, 3, 5): m.add(prism(octo(.40, .33, .03), .03, .006), 'dark', put((0, .004, 0)), R=M @ rotm(-90, 0, 0)); m.add(quad(.34, .27), 'scr_' + ['radar', 'orbit', 'bars'][i // 2], put((0, .021, 0)), R=M @ rotm(-90, 0, 0))
        else: desk_controls(m, put, M, .40, .32, g, 3)
    for i in range(6): a = math.radians(22 + i * 9.6); q = c + [s * math.sin(a) * 3.1, 0, -math.cos(a) * 3.1]; out = unit(q - c); m.panel(.42, .30, q - out * .325 + [0, .26, 0], R=np.column_stack([np.cross([0, 1, 0], -out), [0, 1, 0], -out]), t=.014, mat=g.choice(['graphite', 'pale', 'gun']), amber=.4 if i == 2 else 0, c=.03)
    [m.solid(rbox(.9, 1.4, .9, 0), (p[0], .7, p[2])) for p in P[::5]]
wingdesk(1); wingdesk(-1)
# the back wall round the door: the ship's metal meeting the glass
for s in (-1, 1):
    m.add(prism([(s * a, b) if s > 0 else (s * a, b) for a, b in ([(1.0, -.1), (4.5, -.1), (5.9, 2.3), (3.4, 5.1), (0, 5.1), (0, 2.5), (.75, 2.5), (1.0, 2.2)] if s > 0 else [(1.0, -.1), (1.0, 2.2), (.75, 2.5), (0, 2.5), (0, 5.1), (3.4, 5.1), (5.9, 2.3), (4.5, -.1)])], .34, .03, 3), 'graphite', (0, 0, .2))
    for y, x, w, h in ((.6, 2.1, .9, .8), (1.7, 2.1, .9, 1.0), (.6, 3.3, 1.1, .8), (1.75, 3.5, 1.3, 1.1), (3.0, 1.5, 1.7, 1.0), (3.1, 3.4, 1.5, 1.0), (4.3, 1.6, 2.2, .9)): m.panel(w, h, (s * x, y, .03), rot=(0, 180, 0), mat=g.choice(['pale', 'graphite', 'pale']), inset=.06, amber=.35 if g.random() < .3 else 0, t=.03)
    m.pipe([(s * 1.25, .05, .0), (s * 1.25, 2.7, .0), (s * .4, 3.6, .0), (s * .4, 4.9, .0)], .035, 'brass', .2, 3); m.pipe([(s * 1.36, .05, .0), (s * 1.36, 2.75, .0), (s * .52, 3.65, .0), (s * .52, 4.9, .0)], .025, 'steel', .2, 3); m.lamp((s * 1.22, .2, -.02), 0)
m.mark('probe_a', (0, 2.2, -14), size=[16, 9, 30], intensity=1.0); m.mark('use_chair', (0, 0, -3.1), (0, 0, 0)); m.mark('chair_home', (0, 0, -3.6)); m.mark('chair_front', (0, 0, -23.6)); m.mark('use_view', (-2.0, 0, -25.4), (0, 0, 0)); m.mark('snd_a', (0, 1, -8), cue='bed_bridge', db=-6, range=40)
aim(m, 'spot_l', (-5.0, 4.9, -2.2), (-3.2, .8, -5.2), energy=3.2, range=8, angle=44, color='#ffd9ac'); aim(m, 'spot_r', (5.0, 4.9, -2.2), (3.2, .8, -5.2), energy=3.2, range=8, angle=44, color='#ffd9ac'); aim(m, 'spot_m', (0, 5.0, -9.5), (0, 0, -3.6), energy=2.6, range=9, angle=34, color='#ffe6c8')
m.save()
