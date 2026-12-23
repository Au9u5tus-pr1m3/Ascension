"""Fabrication: a bench bay where a jointed arm finishes a mechanical hand, racks of curved shells waiting to be worn,
and a ring printer laying down a hull bell one hot line at a time."""
from kit import *; from dress import *; from parts_starboard import *
m = Mod('fabrication', 22, 23); g = m.rng; r = Route(m, [(0, 0), (0, .7), (-.42, 2.7), (-.42, 7.2), (.1, 10), (.42, 12.5), (.42, 16), (0, 20.6), (0, 22)]); s_ = r.z_to_s
r.keepout(1, s_(2.3), s_(7.1)); r.keepout(1, s_(10.9), s_(15.9)); r.keepout(1, s_(17.6), s_(20.2)); r.keepout(-1, s_(2.9), s_(10.7))
r.floor(); r.skirt(-1); r.skirt(1); r.wall(-1); r.wall(1); r.frames(3.7, 1.5); r.overhead(n=9)
seal(m, 22, open_=[(1, 17.66, 20.14, 1.36)]); bulkhead(m, 22)

# ================================================================ the bench bay
B = F(m, (.45, 0, 4.7), rot=(0, -90, 0)); L = 4.5       # +x runs along the path, +z faces it
B.add(prism([(0, .36), (0, .54), (-.27, .90), (-.40, .90), (-.40, .36)], L * .56 - .01, .016, 3), 'pale', (-L * .22, 0, 0), R=SIDE); B.add(prism([(-.02, .36), (-.02, .56), (-.27, .90), (-.40, .90), (-.40, .36)], L * .44 - .01, .016, 3), 'graphite', (L * .28, 0, 0), R=SIDE)
Rs = rotm(-math.degrees(math.atan2(.27, .36)), 0, 0)
B.panel(1.5, .30, (-1.25, .725, -.138), R=Rs, mat='pale', t=.012, inset=.0, bolts=True, c=.04); B.panel(.62, .30, (-.05, .725, -.138), R=Rs, mat='pale', t=.012, amber=.55, c=.04); B.panel(1.0, .30, (1.05, .735, -.142), R=Rs, mat='graphite', t=.014, inset=.05); B.panel(.60, .3, (1.92, .735, -.142), R=Rs, mat='graphite', t=.014, amber=.4)
B.add(rail([(-L / 2 + .1, .905, -.285), (L / 2 - .1, .905, -.285)], .045, .022, .007), 'steel')
[flank(B, sx * (L / 2 + .191), sx, .34, 2.85, -.37, .02, 'pale' if sx < 0 else 'graphite') for sx in (-1, 1)]
# bench top: three ground slabs with slots
for x0, x1 in ((-2.22, -1.02), (-1.0, .66), (.68, 2.22)): B.add(rbox(x1 - x0, .07, 1.62, .010), 'steel', ((x0 + x1) / 2, .885, -1.12)); B.bolts([(x, .92, z) for x in (x0 + .07, x1 - .07) for z in (-.38, -1.86)], Y, .014, .004)
for z in (-.62, -1.02, -1.42): B.add(rbox(1.58, .006, .022, .002, 1), 'black', (-.17, .921, z)); B.add(rail([(-.95, .919, z - .02), (.61, .919, z - .02)], .006, .008, .002), 'gun')
B.add(rbox(L, .5, 1.6, .02), 'dark', (0, .60, -1.12)); B.add(rbox(L + .4, 3.6, .08, .01), 'dark', (0, 1.6, -2.46)); [B.add(rbox(.08, 3.6, 2.5, .01), 'dark', (s * (L / 2 + .12), 1.6, -1.2)) for s in (-1, 1)]; B.add(rbox(L + .4, .08, 2.6, .01), 'dark', (0, 3.4, -1.2))
# the bay's frame: cut-cornered columns, a sill and a canopy
for s in (-1, 1):
    B.add(prism([(-.17, .30), (.17, .30), (.17, 1.0), (.09, 1.22), (.09, 1.95), (.17, 2.16), (.17, 2.9), (-.17, 2.9)], .42, .024, 3), 'graphite' if s < 0 else 'pale', (s * (L / 2 + .02), 0, -.18), scale=(-s, 1, 1)); B.add(rail([(s * (L / 2 - .15), .92, -.05), (s * (L / 2 - .30), 1.16, -.05), (s * (L / 2 - .30), 1.92, -.05), (s * (L / 2 - .52), 2.20, -.05)], .10, .16, .018, .06), 'steel' if s > 0 else 'graphite'); B.add(rail([(s * (L / 2 - .36), .92, -.22), (s * (L / 2 - .50), 1.20, -.22), (s * (L / 2 - .50), 1.80, -.22), (s * (L / 2 - .74), 2.16, -.22)], .07, .12, .014, .06), 'graphite')
    B.panel(.20, .52, (s * (L / 2 + .02), 1.58, .032), mat='graphite' if s > 0 else 'pale', amber=.3); B.panel(.24, .30, (s * (L / 2 + .02), 2.5, .032), mat='pale' if s < 0 else 'graphite'); B.bolts([(s * (L / 2 + .02) + d, v, .032) for d in (-.1, .1) for v in (.42, .86, 2.24)], r=.015)
B.add(prism([(.10, 2.20), (.16, 2.30), (.02, 2.74), (-.20, 2.90), (-1.0, 2.90), (-1.0, 2.34), (-.30, 2.20)], L - .30, .02, 3), 'pale', (0, 0, 0), R=SIDE); Rh = rotm(-17.6, 0, 0)
for x, w, mt in ((-1.35, 1.2, 'pale'), (.02, 1.3, 'pale'), (1.38, 1.1, 'graphite')): B.panel(w, .30, (x, 2.52, .095), R=Rh, mat=mt, t=.014, amber=.45 if x > 1 else 0, c=.05)
B.add(rail([(-L / 2 + .3, 2.195, .02), (L / 2 - .3, 2.195, .02)], .06, .05, .012), 'steel'); B.add(prism(octo(2.5, .20, .04), .05, .010), 'graphite', (-.35, 2.18, -.34), rot=(90, 0, 0)); gl = F(m, B(-.35, 2.15, -.34), part='glow_bench'); gl.add(rbox(.10, .012, 2.3, .004), 'glow_lamp'); [B.add(rbox(.02, .03, .14, .004), 'steel', (-1.45 + i * .275, 2.150, -.34)) for i in range(9)]
# back wall of the bay: covers, valves and bent brass
B.panel(.84, .64, (.62, 1.50, -2.28), mat='pale', t=.16, inset=.10, c=.09, b=.018); B.panel(.60, .46, (-1.72, 1.86, -2.36), mat='graphite', t=.12, inset=.06); B.panel(.55, .8, (1.72, 1.7, -2.36), mat='graphite', t=.10, inset=.05, amber=.3); B.vent(.7, .22, (.62, 1.02, -2.36)); B.panel(1.1, .5, (-.7, 1.28, -2.40), mat='dark', t=.05, inset=.05); B.panel(.9, .45, (-.65, 2.02, -2.40), mat='dark', t=.05)
for i in range(4): y = 2.62 - i * .05; x = .02 - i * .085; B.pipe([(x - 1.3 + i * .1, y, -2.18), (x + .05, y, -2.18), (x + .05, 1.55 - i * .06, -2.18), (x + .05, .94, -2.18)], .024 if i % 2 else .030, 'brass' if i < 3 else 'steel', .11, 4)
for i in range(3): x = 1.16 + i * .085; B.pipe([(x, .94, -2.12), (x, 1.75 + i * .06, -2.12), (x + .22, 2.02 + i * .05, -2.12), (x + .22, 2.9, -2.12)], .028, ('brass', 'steel', 'brass')[i], .10, 4)
B.pipe([(-2.2, 2.42, -1.7), (-1.6, 2.42, -1.7), (-1.6, 2.42, -2.3)], .055, 'brass', .14, 2); B.pipe([(-2.1, 2.1, -2.0), (-1.4, 2.1, -2.0), (-1.4, 1.2, -2.0), (-1.4, .94, -2.0)], .035, 'steel', .12, 3)
for i in range(3): B.add(hose([(.35 + i * .12, 1.2, -2.12), (.2 + i * .1, 1.02, -1.95), (-.1 + i * .06, .95, -1.90), (-.5, .95, -1.86)], .015, .014, .14, .12), 'rubber')
# bits and collets in a block; small vices; bins of finger parts
q = B.sub((-1.62, .92, -.95), rot=(0, 14, 0)); q.add(prism(octo(.52, .16, .02), .30, .012, 3), 'pale', (0, .08, 0)); q.panel(.40, .09, (0, .08, .15), mat='steel', t=.01)
for i in range(5):
    x = -.19 + i * .095; h = (.16, .21, .13, .19, .15)[i]
    for z in (-.07, .06): q.add(lathe([(0, 0), (.022, 0), (.022, .03), (.014, .04), (.014, h * .55), (.007, h * .62), (.005, h), (0, h + .008)], 16, .002), 'steel' if (i + (z > 0)) % 3 else 'brass', (x, .16, z))
q = B.sub((-1.72, .92, -1.62)); q.add(prism(octo(.42, .62, .05), .26, .016, 3), 'graphite', (0, .31, 0)); q.panel(.30, .22, (0, .42, .13), mat='pale', amber=.5); q.vent(.28, .14, (0, .16, .132), n=4); q.add(rail([(-.1, .62, 0), (-.1, .70, 0), (.1, .70, 0), (.1, .62, 0)], .025, .025, .007, .03), 'brass')
for k in range(3): x = 1.05 + k * .40; q = B.sub((x, .92, -.72 - .12 * (k % 2)), rot=(0, g.uniform(-9, 9), 0)); q.add(skin(ring_rect(.32, .24, 60, cut=.02), flat, ring_rect(.285, .205, 60, cut=.02), .10, 2, .004), 'graphite', (0, .10, 0), rot=(-90, 0, 0)); q.add(rbox(.30, .012, .22, .003), 'dark', (0, .006, 0)); [q.add((lathe([(0, 0), (.022, 0), (.026, .02), (.022, .075), (0, .08)], 14, .003) if g.random() < .6 else disc(.028, .02, 18)), g.choice(['pale', 'steel', 'brass', 'pale']), (g.uniform(-.11, .11), g.uniform(.02, .07), g.uniform(-.07, .07)), rot=(g.uniform(0, 90), g.uniform(0, 360), g.uniform(-60, 60))) for _ in range(12)]
q = B.sub((1.55, .92, -1.45)); q.add(prism(octo(.95, .74, .07), .5, .02, 3), 'pale', (0, .37, 0)); q.panel(.60, .46, (-.10, .42, .25), mat='graphite', inset=.05); q.panel(.18, .46, (.34, .42, .25), mat='steel', amber=.4); wheel(q.sub((-.10, .42, .30)), .11, 'steel')

# ---- the hand in its jig
J = B.sub((-.28, .92, -.86), rot=(0, 20, 0)); J.add(prism(octo(.86, .40, .04), .05, .010, 3), 'steel', (0, .025, 0), rot=(-90, 0, 0)); J.bolts([(x, .05, z) for x in (-.38, .38) for z in (-.15, .15)], Y, .014, .006)
for z in (-.075, .075): J.add(rbox(.70, .035, .030, .005), 'gun', (.04, .062, z))
for s in (-1, 1):       # wrist clamp: two jaws, brass posts, knurled screw
    J.add(prism([(-.05, 0), (.05, 0), (.05, .13), (.02, .17), (-.05, .17)], .075, .008, 3), 'steel', (-.22, .05, s * .098), rot=(0, -90 * s, 0)); J.add(lathe([(0, 0), (.018, 0), (.018, .10), (.026, .105), (.026, .125), (0, .125)], 20, .002), 'brass', (-.30, .05, s * .10)); J.add(disc(.013, .10, 16), 'steel', (-.22, .155, s * .16), R=LZ); J.add(disc(.030, .022, 24, .004), 'brass', (-.22, .155, s * .20), R=LZ); J.add(rbox(.05, .05, .02, .004), 'rubber', (-.22, .145, s * .052))
J.add(rbox(.14, .05, .30, .010), 'graphite', (-.30, .07, 0)); J.add(prism([(-.04, 0), (.04, 0), (.04, .055), (.015, .085), (-.04, .085)], .30, .006), 'graphite', (.235, .05, 0)); J.add(rbox(.04, .012, .28, .004), 'rubber', (.222, .137, 0))
for s in (-1, 1): J.add(prism(octo(.09, .17, .02), .07, .008, 3), 'steel', (.36, .135, s * .10)); J.add(lathe([(0, 0), (.016, 0), (.016, .06), (.010, .066), (.010, .09), (0, .09)], 16, .002), 'brass', (.36, .22, s * .10)); J.bolts([(.36, .165, s * .10 + .036)], r=.01)
d = np.array([1., 0, 0]); HR = np.column_stack([np.cross(d, Y), d, Y]); HF = J.sub((-.175, .160, 0), R=HR); mech_hand(HF, 'mv_fab_finger', 2.0)
for i in range(4): J.add(tube(resample([(-.30, .165, -.03 + i * .02), (-.42, .15, -.05 + i * .035), (-.50, .06, -.08 + i * .05), (-.62, .02, -.10 + i * .07)], .02, .06), .0055, 7, 0), ('rubber', 'copper', 'rubber', 'brass')[i])
J.add(prism(octo(.18, .24, .02), .07, .010), 'graphite', (-.68, .035, .0), rot=(-90, 0, 0)); [J.add(disc(.012, .03, 14), 'brass', (-.62, .02, -.10 + i * .07), R=LX) for i in range(4)]

# ---- the arm
SHO = B(-1.02, 1.30, -1.62); T0 = J(.0, .235, .0); L1, L2, TL = .80, .74, .40; WRI = T0 + [0, TL, 0]; yaw, a1, a2 = ik(SHO, WRI, L1, L2)
b0 = B.sub((-1.02, .92, -1.62)); b0.add(lathe([(0, 0), (.27, 0), (.27, .05), (.23, .08), (.20, .09), (.20, .14), (0, .14)], 52, .010), 'graphite'); b0.add(lathe([(.202, .095), (.222, .10), (.222, .13), (.202, .135)], 52, .004), 'brass'); b0.bolts([(math.cos(a) * .245, .062, math.sin(a) * .245) for a in np.linspace(0, tau, 12, endpoint=False)], Y, .014, .01)
f1 = F(m).mover('mv_fab_1', B(-1.02, 1.06, -1.62), rot=(0, yaw, 0)); f1.add(lathe([(0, 0), (.19, 0), (.19, .06), (.165, .09), (.15, .10), (0, .10)], 48, .010), 'gun'); [f1.add(prism([(-.12, .06), (.12, .06), (.13, .20), (.09, .33), (0, .36), (-.09, .33), (-.13, .20)], .055, .014, 3), 'graphite', (x, 0, 0), R=SIDE) for x in (-.135, .135)]; f1.panel(.16, .10, (0, .10, .13), rot=(0, 0, 0), mat='pale', t=.02); f1.add(hose([(.0, .08, -.16), (.02, .3, -.24), (.02, .55, -.2)], .022, .016, .13, .12), 'rubber')
f2 = F(m).mover('mv_fab_2', SHO, R=rotm(0, yaw, 0) @ rotm(a1, 0, 0), parent='mv_fab_1'); barrel(f2, .135, .20, 'graphite', 'steel'); girder(f2, L1 - .03, .155, .22, .17, 'graphite', .06, 'pale'); f2.pipe([(.04, .12, -.13), (.04, .4, -.135), (.04, .70, -.12)], .014, 'brass', clamps=3); f2.pipe([(-.03, .12, -.13), (-.03, .4, -.135), (-.03, .70, -.12)], .014, 'steel', clamps=3); f2.piston((0, .16, .145), (0, .62, .115), .034)
f3 = f2.mover('mv_fab_3', (0, L1, 0), rot=(a2, 0, 0), parent='mv_fab_2'); barrel(f3, .125, .21, 'graphite', 'pale', 'brass', 10); girder(f3, L2 - .10, .135, .19, .12, 'pale', .07, 'graphite', .0)
for s in (-1, 1): f3.add(rbox(.012, .24, .035, .004), 'amber' if s > 0 else 'steel', (s * .078, .50, .0))
f3.add(hose([(.0, .02, -.12), (0, .22, -.19), (0, .46, -.16), (0, .62, -.09)], .017, .014, .13, .12), 'rubber'); f3.add(lathe([(0, L2 - .14), (.062, L2 - .14), (.062, L2 - .05), (0, L2 - .05)], 32, .006), 'steel')
f4 = f3.mover('mv_fab_4', (0, L2, 0), rot=(180 - a1 - a2, 0, 0), parent='mv_fab_3'); barrel(f4, .056, .16, 'steel', 'steel', 'brass', 6); f4.add(prism(octo(.17, .15, .03), .12, .012, 3), 'pale', (0, .075, 0), rot=(-90, 0, 0)); f4.add(lathe([(0, .12), (.075, .12), (.080, .13), (.080, .165), (.07, .175), (0, .175)], 40, .005), 'graphite'); f4.add(lathe([(.078, .135), (.088, .138), (.088, .155), (.078, .158)], 40, .003), 'brass')
tool(f4.sub((0, .165, 0)), TL - .165, .021); [tool(f4.sub((math.cos(a) * .056, .165, math.sin(a) * .056)), l, .014, 'steel', b) for a, l, b in ((.5, .13, 'steel'), (2.2, .16, 'brass'), (3.8, .11, 'steel'), (5.3, .15, 'gun'))]; f4.add(prism(octo(.05, .12, .012), .05, .006), 'graphite', (.0, .20, -.10)); f4.add(disc(.017, .03, 20), 'gun', (0, .255, -.10)); f4.add(disc(.013, .004, 20, .001), 'black', (0, .272, -.10))
B.m.mark('fab_pose', SHO, yaw=yaw, a1=a1, a2=a2, l1=L1, l2=L2, tool=TL)
for i, (x, y, z) in enumerate(((-.05, .222, .0), (.040, .200, -.061), (.046, .202, -.020), (.044, .201, .021), (.030, .196, .062), (.14, .186, -.020), (-.085, .222, .03))): m.mark(f'tap_{i + 1}', J(x, y, z))

# ================================================================ racks of shells, port side
def arch(W, H, D, sag=.30):
    def S(u, v): p = 1 - sag * np.clip((v + D * .12) / (D * .62), -1, 1) ** 2; return np.stack([W / 2 * np.sin(u) * (1 - .10 * (v / D * 2) ** 2), H * np.cos(u) * p, -v], -1)
    return S
def shin(W, H, D):
    def S(u, v): w = .80 + .30 * np.sin((v / H) * 2.4 + .3); return np.stack([W / 2 * np.sin(u) * w, v, D * (np.cos(u) - .1) * w], -1)
    return S
def shell(f, kind, k=1.0, mat='pale'):
    """One curved cover: thick, notched, with seams and fasteners."""
    if kind == 0: S, O = arch(.40 * k, .25 * k, .42 * k), ell(2.75, .42 * k, 7, 60, even=(.24 * k, 1)); O[:, 0] *= 1 - .24 * np.exp(-(O[:, 1] / (.085 * k)) ** 4); lines = ([(-1.25, .10 * k), (1.25, .10 * k)], [(-.45, -.18 * k), (-.38, .10 * k)], [(.45, -.18 * k), (.38, .10 * k)]); dots = ((-1.0, .15), (1.0, .15), (-1.05, -.15), (1.05, -.15), (0, .16)); hole = None
    elif kind == 1: S, O = shin(.24 * k, .40 * k, .15 * k), ell(2.9, .40 * k, 6, 60, (0, .20 * k), even=(.13 * k, 1)); O[:, 1] += .05 * k * np.exp(-(O[:, 0] / .5) ** 2) * (O[:, 1] < .05 * k); lines = ([(-1.2, .28 * k), (0, .25 * k), (1.2, .28 * k)], [(-1.1, .10 * k), (1.1, .10 * k)]); dots = ((-1.1, .34), (1.1, .34), (-1.15, .05), (1.15, .05)); hole = None
    else: S, O = arch(.46 * k, .30 * k, .36 * k, .55), ell(2.9, .36 * k, 5, 60, even=(.27 * k, 1)); O[:, 0] *= np.where(O[:, 1] > .10 * k, .72, 1); lines = ([(-1.2, -.05 * k), (1.2, -.05 * k)], [(0, -.16 * k), (0, .15 * k)]); dots = ((-1.15, -.10), (1.15, -.10), (-.6, .13), (.6, .13)); hole = ell(.5, .07 * k, 4, 60, (0, .06 * k), even=(.27 * k, 1))
    f.add(skin(O, S, hole, .011 * k, 6, .003), mat); [f.add(seam(l, S, .006, .0016), 'black') for l in lines]
    for u, v in dots: q, n = spot_on(S, u, v * k); f.add(pin(.0085, .005), 'steel', q, R=look(n))
SX = -.42 - .725 - .07; R0 = F(m, (SX, 0, 5.05), rot=(0, 90, 0))     # +x runs towards the bow
def upright(f, h=2.75, mat='pale', w=.15): f.add(prism([(-w / 2, .30), (w / 2, .30), (w / 2, h - .1), (w / 2 - .05, h), (-w / 2, h)], .50, .016, 3), mat, (0, 0, -.24)); f.panel(w * .62, .42, (0, 1.45, .011), mat='graphite' if mat == 'pale' else 'pale', t=.010, br=.006); f.bolts([(0, y, .012) for y in (.5, 1.0, 1.9, 2.4)], r=.013)
hs = (.50, .93, 1.34, 1.74, 2.13); cw = 1.22
for c in range(3):
    for i, y in enumerate(hs):
        f = R0.sub(((c - 1) * cw, y, 0)); f.add(prism([(.0, -.045), (.0, .0), (-.56, .0), (-.56, -.045), (-.05, -.075)], cw - .13, .008, 2), 'graphite', R=SIDE); f.add(rbox(cw - .16, .035, .014, .004), 'steel', (0, .008, -.004)); f.add(rail([(-cw / 2 + .1, .0, -.52), (cw / 2 - .1, .0, -.52)], .03, .05, .006), 'gun')
        if g.random() < .5: f.add(rbox(.02, .035, .004, .001, 1), 'amber', (g.uniform(-.4, .4), -.022, .003))
        n = 2 if (i + c) % 3 else 3
        for j in range(n):
            x = (j - (n - 1) / 2) * (cw - .16) / n + g.uniform(-.02, .02); k = g.uniform(.86, 1.04) * (.82 if n == 3 else 1.0); kd = [0, 2, 0, 0, 1][int(g.integers(5))] if n == 3 or i < 4 else 0
            if g.random() < .05: continue
            shell(f.sub((x, .008, -.27 + g.uniform(-.02, .02)), rot=(0, g.uniform(-24, 24) + (0 if kd != 1 else 0), g.uniform(-3, 3))), kd, k, 'pale' if g.random() < .86 else g.choice(['graphite', 'steel']))
for c in range(4): upright(R0.sub(((c - 1.5) * cw, 0, 0)), mat='pale' if c % 2 else 'graphite')
R0.add(prism([(.02, 2.58), (.05, 2.70), (-.02, 2.94), (-.58, 2.94), (-.58, 2.58)], cw * 3 + .2, .018, 3), 'graphite', R=SIDE); [R0.panel(1.0, .16, ((c - 1) * cw, 2.75, .032), rot=(-12, 0, 0), mat='pale' if c != 1 else 'graphite', amber=.5 if c == 0 else 0) for c in range(3)]; R0.add(rbox(cw * 3 + .3, 2.9, .06, .01), 'dark', (0, 1.5, -.62)); gs = F(m, R0(0, 2.555, -.06), rot=(0, 90, 0), part='glow_shelf'); [gs.add(rbox(.5, .012, .03, .004), 'glow_lamp', ((c - 1) * cw, 0, 0)) for c in range(3)]

[flank(R0, sx * (1.5 * cw + .076), sx, .34, 2.62, -.47, -.02, 'graphite' if sx > 0 else 'pale') for sx in (-1, 1)]
# motor rack beyond the shells: drums, unions, dampers
M = F(m, (SX + .05, 0, 8.85), rot=(0, 82, 0))
for x in (-.98, .98): upright(M.sub((x, 0, 0)), 2.6, 'pale', .17)
for i, y in enumerate((.50, 1.12, 1.74, 2.36)):
    M.add(prism([(.03, -.05), (.03, .05), (-.02, .09), (-.55, .09), (-.55, -.05)], 1.82, .014, 3), 'graphite', (0, y, 0), R=SIDE); M.add(rbox(.02, .08, .004, .001, 1), 'amber', (-.5 + i * .32, y, .032)); M.panel(.5, .075, (.35 - i * .2, y, .032), mat='graphite', t=.008, br=.006)
    if i == 3: break
    q = M.sub((0, y + .32, -.24)); rr = (.155, .13, .16)[i]; q.add(lathe([(0, -.62), (rr * .8, -.62), (rr, -.58), (rr, -.18), (rr * 1.12, -.16), (rr * 1.12, -.06), (rr * .8, -.04), (rr * .55, .02), (rr * .55, .30), (rr * .85, .32), (rr * .85, .52), (rr * .3, .56), (rr * .3, .68), (0, .68)], 44, .010), 'graphite' if i != 1 else 'gun', R=LX)
    for a, w, mt in ((-.52, .03, 'steel'), (-.24, .045, 'brass'), (.36, .05, 'brass'), (.46, .025, 'steel')): q.add(lathe([(rr * .7, -w / 2), (rr * (1.05 if a < 0 else .92), -w / 2), (rr * (1.05 if a < 0 else .92), w / 2), (rr * .7, w / 2)], 44, .005), mt, (a, 0, 0), R=LX)
    q.add(pinned(rr * .62, .03, 32), 'steel', (-.625, 0, 0), R=look(-X)); [q.add(prism(octo(.09, .16, .02), .22, .010), 'steel', (x, -rr * .9, 0)) for x in (-.40, .42)]; q.pipe([(.10, .0, .08), (.10, .12, .14), (.45, .16, .14), (.62, .16, .0)], .018, 'brass', .06, 1); q.panel(.26, .10, (-.38, .02, rr * .98), mat='pale' if i % 2 == 0 else 'graphite', t=.012, amber=.6 if i == 2 else 0)
M.add(rbox(2.1, 2.7, .06, .01), 'dark', (0, 1.4, -.6)); M.add(prism([(.0, 2.45), (.03, 2.8), (-.5, 2.9), (-.5, 2.45)], 2.1, .016), 'dark', R=SIDE)

# ================================================================ the ring printer, starboard
Q = F(m, (2.62, 0, 13.4)); f = F(m, (1.24, 0, 13.4), rot=(0, -90, 0))
for x0, x1, mt in ((-2.42, -1.2, 'pale'), (-1.18, .3, 'graphite'), (.32, 1.4, 'pale'), (1.42, 2.42, 'graphite')): f.add(prism([(0, .36), (0, .50), (-.10, .64), (-.34, .64), (-.34, .36)], x1 - x0 - .012, .014, 3), mt, ((x0 + x1) / 2, 0, 0), R=SIDE); f.panel((x1 - x0) * .7, .10, ((x0 + x1) / 2, .435, .001), mat='graphite' if mt == 'pale' else 'pale', t=.012, amber=.5 if x0 < -2 else 0, seam=False)
f.add(rail([(-2.4, .67, -.16), (2.4, .67, -.16)], .10, .05, .012), 'steel')
Q.add(lathe([(0, .05), (1.22, .05), (1.26, .10), (1.26, .34), (1.16, .44), (.98, .46), (.96, .52), (0, .52)], 96, .014), 'graphite'); Q.add(lathe([(1.262, .16), (1.29, .17), (1.29, .27), (1.262, .28)], 96, .004), 'steel'); [Q.add(bolt(.017, .012), 'steel', (math.cos(a) * 1.07, .455, math.sin(a) * 1.07), R=np.eye(3)) for a in np.linspace(0, tau, 24, endpoint=False)]
for i in range(9): a = math.radians(-90 + (i - 4) * 20); Q.panel(.30, .13, (math.sin(a) * 1.262, .225, math.cos(a) * 1.262), rot=(0, math.degrees(a), 0), mat='pale' if i % 3 == 0 else 'graphite', t=.02, seam=False, amber=.5 if i == 5 else 0)
Z0 = 1.44; tt = Q.mover('mv_print_bell', (0, .52, 0)); tt.add(lathe([(0, 0), (.90, 0), (.90, .035), (.86, .05), (0, .05)], 80, .006), 'steel'); [tt.add(rbox(.34, .012, .018, .003), 'gun', (math.cos(a) * .66, .055, math.sin(a) * .66), rot=(0, -math.degrees(a), 0)) for a in np.linspace(0, tau, 16, endpoint=False)]
bell = [(.80, .05), (.80, .10), (.765, .20), (.735, .34), (.70, .55), (.655, .76), (.62, .92)]; tt.add(lathe(bell + [(.585, .92), (.62, .76), (.665, .55), (.70, .34), (.73, .20), (.76, .06)], 112, .004), 'pale'); [tt.add(lathe([(float(np.interp(y, [p[1] for p in bell], [p[0] for p in bell])) - .002, y - .003), (float(np.interp(y, [p[1] for p in bell], [p[0] for p in bell])) + .0035, y), (float(np.interp(y, [p[1] for p in bell], [p[0] for p in bell])) - .002, y + .003)], 112, 0), 'graphite' if k % 6 == 0 else 'pale') for k, y in enumerate(np.arange(.14, .915, .024))]
for i in range(8): a = i / 8 * tau; c, s = math.cos(a), math.sin(a); tt.add(rail([(c * .79, .11, s * .79), (c * .725, .40, s * .725), (c * .665, .74, s * .665), (c * .628, .90, s * .628)], .035, .02, .006, .2), 'pale')
gh = F(m, tt.p, part='glow_print'); m.parts['glow_print'] = Part(tt.p, parent='mv_print_bell'); gh.add(loop_lathe([(.584, .918), (.622, .918), (.622, .927), (.584, .927)], 112, .001), 'glow_amber')
rg = Q.mover('mv_print_ring', (0, Z0, 0)); rg.add(loop_lathe([(.98, .10), (1.12, .10), (1.12, .22), (1.08, .26), (1.02, .26), (.98, .22)], 112, .010, n=3), 'steel'); rg.add(band(1.128, .012, .05, 112, .003), 'brass', (0, .17, 0)); [rg.add(rbox(.02, .03, .012, .002, 1), 'gun', (math.cos(a) * 1.124, .115, math.sin(a) * 1.124), rot=(0, 90 - math.degrees(a), 0)) for a in np.linspace(0, tau, 120, endpoint=False)]
gn = F(m, rg.p, part='glow_nozzle'); m.parts['glow_nozzle'] = Part(rg.p, parent='mv_print_ring')
for i in range(3):
    a = i / 3 * tau; h = rg.sub((0, 0, 0), rot=(0, math.degrees(a), 0)); h.add(prism(octo(.20, .20, .035), .16, .012, 3), 'pale', (0, .18, .96)); h.add(rail([(0, .20, .90), (0, .24, .76), (0, .16, .64)], .07, .06, .012, .06), 'graphite'); h.add(disc(.045, .09, 26), 'brass', (0, .22, .78), R=LX); h.add(lathe([(0, 0), (.014, .0), (.034, .05), (.034, .12), (.044, .13), (.044, .16), (0, .16)], 24, .003), 'steel', (0, .012, .604)); h.add(hose([(.0, .30, .94), (.0, .44, .86), (.05, .42, .70), (.0, .20, .62)], .014, .012, .14, .08), 'rubber'); h.panel(.12, .10, (0, .18, 1.04), mat='graphite', t=.012, amber=.6)
    gn.add(ball(.011, 14), 'glow_white', rg.sub((0, 0, 0), rot=(0, math.degrees(a), 0))(0, .006, .604) - rg.p)
for a in (35, 155, 275):          # lead screws that lift the ring a hair at a time
    c, s = math.sin(math.radians(a)), math.cos(math.radians(a)); p = np.array([c * 1.24, 0, s * 1.24]); Q.add(disc(.030, 2.45, 22, .003), 'steel', p + Y * 1.68); Q.add(coil(.033, .006, 58, .0205, 6, 14), 'brass', p + Y * 1.02); Q.add(prism(octo(.20, .16, .03), .16, .014, 3), 'graphite', p + Y * .53, rot=(0, a, 0)); Q.add(prism(octo(.19, .14, .03), .17, .012, 3), 'pale', p * .955 + Y * (Z0 + .18), rot=(0, a, 0)); Q.add(prism(octo(.24, .16, .03), .2, .014, 3), 'graphite', p + Y * 2.86, rot=(0, a, 0))
Q.add(loop_lathe([(1.12, 2.90), (1.38, 2.90), (1.38, 3.08), (1.12, 3.08)], 80, .02), 'graphite'); Q.add(lathe([(0, 3.05), (.4, 3.02), (.42, 3.1), (1.2, 3.2), (0, 3.2)], 48, .01), 'dark'); Q.add(lathe([(.0, 2.74), (.13, 2.74), (.17, 2.86), (.17, 3.05), (0, 3.05)], 40, .008), 'pale'); gz = F(m, Q(0, 2.735, 0), part='glow_print_lamp'); gz.add(disc(.10, .01, 36), 'glow_lamp')
for i in range(5): a = math.radians(40 + i * 22); Q.add(hose([(math.sin(a) * .3, 3.0, math.cos(a) * .3), (math.sin(a) * .8, 2.7 - .05 * i, math.cos(a) * .8), (math.sin(a) * 1.5, 2.95, math.cos(a) * 1.5)], .022, .018, .13, .2), 'rubber')
for s in (-1, 1): f.add(prism([(-.15, .30), (.15, .30), (.15, 2.3), (.05, 2.55), (.05, 3.0), (-.15, 3.0)], .40, .02, 3), 'pale' if s > 0 else 'graphite', (s * 2.44, 0, -.16), scale=(-s, 1, 1)); f.panel(.18, .8, (s * 2.44, 1.3, .041), mat='graphite' if s > 0 else 'pale', amber=.3); flank(f, s * 2.592, s, .34, 2.9, -.34, .03, 'graphite' if s > 0 else 'pale'); f.add(rbox(.06, 3.2, 2.8, .01), 'dark', (s * 2.52, 1.6, -1.6))
f.add(prism([(.04, 2.62), (.08, 2.76), (-.02, 3.05), (-.6, 3.05), (-.6, 2.62)], 4.7, .018, 3), 'graphite', R=SIDE); [f.panel(.9, .2, (x, 2.84, .056), rot=(-14, 0, 0), mat=mt, amber=a) for x, mt, a in ((-1.6, 'pale', .5), (-.4, 'graphite', 0), (.9, 'pale', 0))]
for z in np.arange(11.2, 15.8, .92): m.add(plate(.92, 3.6, .08, .05, .012), 'dark', (4.3, 1.6, z + .4), rot=(0, -90, 0))
for k in range(7): x, y, rr = g.uniform(3.6, 4.1), g.uniform(.3, 3.2), g.choice([.03, .05, .08]); m.add(tube([(x, y, 11.1), (x, y, 15.8)], rr, 14, 0), g.choice(['graphite', 'steel', 'foil', 'brass']))
for x in (3.2, 3.8): F(m, (x, 0, 11.6)).add(prism(octo(.5, 1.5, .08), .4, .02, 3), 'graphite', (0, .8, 0)); F(m, (x, 0, 15.2)).add(prism(octo(.5, 1.9, .08), .4, .02, 3), 'pale' if x < 3.5 else 'dark', (0, 1.0, 0))

window_bay(m, r, 18.9, 1, 2.5, .43, 1.6)

# ---- lamps, lights, markers
r.lamps([(1, s_(3.3)), (1, s_(6.4)), (-1, s_(1.4)), (-1, s_(11.8)), (1, s_(16.6))])
aim(m, 'spot_bench', B(-.35, 2.12, -.30), B(-.30, .95, -.95), energy=6.5, range=3.6, angle=52, color='#ffdcb0'); aim(m, 'spot_arm', B(.9, 2.10, -.5), SHO + [0, .25, 0], energy=2.6, range=4, angle=36, color='#ffd3a0'); aim(m, 'spot_shelf', R0(-.6, 2.52, .55), R0(-.2, 1.2, -.2), energy=3.0, range=4, angle=58, color='#ffdcb8'); aim(m, 'spot_print', Q(0, 2.70, 0), Q(0, 1.0, 0), energy=4.0, range=3.5, angle=44, color='#ffd8a8'); m.mark('omni_print', Q(0, 1.56, 0), energy=.55, range=1.8, color='#ff8a3a')
m.mark('probe_a', (.6, 1.8, 5.5), size=[7, 5, 11]); m.mark('probe_b', (1.2, 1.8, 16), size=[9, 5, 12]); m.mark('snd_fab', B(-.6, 1.2, -1.2), cue='hum_fab', db=0, range=15); m.mark('snd_print', Q(0, 1.4, 0), cue='hum_lamp', db=-8, range=6)
m.mark('use_bench', (-.62, 0, 4.4), (0, -90, 0)); m.mark('view_bench', (-.35, 1.62, 4.25), (-22, -92, 0)); hand(m, 'hand_bench', B(-.35, .935, -.26), (1, 0, .1), (0, 1, 0)); m.mark('fx_spark', T0, kind='sparks'); m.mark('fx_print', Q(0, 1.47, 0), kind='steam')
m.mark('weld_a', J(.05, .24, 0)); m.mark('weld_b', Q(.6, 1.46, 0)); m.mark('perch_01', B(1.9, .93, -.9), (0, 180, 0)); m.mark('perch_02', (-1.5, 2.95, 9.6), (0, 90, 0))
ways(m, 'a', [(.55, .02, .4), (.18, .02, 2.2), (.18, .02, 5), (.18, .02, 7.4), (.55, .02, 9.6), (.95, .02, 11.4), (1.0, .02, 15), (.7, .02, 17.6), (.55, .02, 21.6)], links={3: ['way_b1']}); ways(m, 'b', [(.5, 1.0, 7.5), (.75, 2.6, 7.6), (.3, 3.3, 8.2), (-.6, 3.3, 9.4), (-1.0, 3.3, 12)], ['wall', 'wall', 'ceiling', 'ceiling', 'ceiling'], [(-1, 0, 0), (-1, 0, 0), (0, -1, 0), (0, -1, 0), (0, -1, 0)], links={0: ['way_a4']})
chunk(m); m.save()
