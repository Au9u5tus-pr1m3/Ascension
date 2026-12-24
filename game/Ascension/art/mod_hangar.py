"""The hangar: a sealed gallery of thick glass above the launch bay. Descenders wait in sliding cradles, more are racked above and below,
and a great shutter opens onto space."""
from kit import *; from dress import *; from parts_starboard import *
import parts_bay as B; D_border = B.D.border
m = Mod('hangar', 16, 41); g = m.rng; r = Route(m, [(0, 0), (0, .7), (.35, 2.6), (.35, 13.4), (0, 15.3), (0, 16)]); s_ = r.z_to_s; W = F(m)
r.keepout(1, s_(2.3), s_(13.7)); r.floor(); r.skirt(-1); r.skirt(1, 0, s_(2.4)); r.skirt(1, s_(13.6)); r.wall(-1); r.wall(1, 0, s_(2.3)); r.wall(1, s_(13.7)); r.frames(3.4, 1.4); r.overhead(n=9)
seal(m, 16, open_=[(1, 1.0, 15.0, 2.35)]); bulkhead(m, 16)
X0, X1, YF, YC, Z0_, Z1_ = 2.35, 15.6, -6.4, 4.45, 1.0, 15.0

# ================================================================ the gallery glass
G = F(m, (1.42, 0, 8.0), rot=(0, -90, 0)); LEAN = -15.0; P = G.sub((0, .99, 0), rot=(LEAN, 0, 0)); N, PW, PH = 5, 2.20, 1.76
for i in range(N):
    x = (i - (N - 1) / 2) * PW; f = P.sub((x, PH / 2, 0)); f.add(skin(ring_rect(PW - .012, PH, 88), flat, ring_rect(PW - .26, PH - .30, 88, cut=.27), .24, 3, .018), 'graphite', (0, 0, .04)); f.add(skin(ring_rect(PW - .19, PH - .23, 88, cut=.285), flat, ring_rect(PW - .29, PH - .33, 88, cut=.262), .05, 2, .010), 'steel', (0, 0, .062)); f.add(skin(ring_rect(PW - .27, PH - .31, 88, cut=.27), flat, ring_rect(PW - .33, PH - .37, 88, cut=.255), .05, 1, .010), 'rubber', (0, 0, .020))
    o = ring_rect(PW - .24, PH - .28, 88, cut=.27); [f.add(bolt(.013, .009), 'steel', (o[k][0], o[k][1], .062), R=LZ) for k in range(2, 88, 4)]
    q = F(m, f.p, R=f.R, part=f'glass_pane_{i + 1}'); q.add(prism(octo(PW - .28, PH - .32, .26), .022, .003, 1), 'glass', (0, 0, -.03)); q.add(prism(octo(PW - .28, PH - .32, .26), .022, .003, 1), 'glass', (0, 0, -.14))
    for sx in (-1, 1): f.add(prism([(0, 0), (.20, 0), (0, .20)], .05, .008), 'pale', (sx * (PW / 2 - .02), -PH / 2 + .02, .055), scale=(-sx, 1, 1)); f.bolts([(sx * (PW / 2 - .075), -PH / 2 + .075, .08)], r=.012)
for i in range(N + 1):     # mullions, each a heavy ram-shaped post
    x = (i - N / 2) * PW; f = P.sub((x, 0, 0)); f.add(prism([(-.085, -.02), (.085, -.02), (.085, PH + .02), (-.085, PH + .02)], .20, .020, 3), 'pale' if i in (0, N) else 'graphite', (0, 0, .07)); f.add(rail([(0, .10, .19), (0, PH - .10, .19)], .05, .035, .010), 'steel'); f.panel(.11, .30, (0, .34, .171), mat='pale' if i not in (0, N) else 'graphite', t=.010, amber=.45 if i % 2 else 0, br=.006); f.bolts([(0, v, .208) for v in (.16, .8, 1.2, PH - .16)], r=.012)
# the sill: a sloped desk with a rail to lean on
for i in range(N):
    x = (i - (N - 1) / 2) * PW; mt = ('pale', 'graphite', 'graphite', 'pale', 'graphite')[i]
    G.add(prism([(.02, -.06), (.02, .60), (-.03, .76), (-.02, .92), (-.10, 1.0), (-.34, 1.0), (-.34, -.06)], PW - .014, .016, 3), mt, (x, 0, 0), R=SIDE)
    if i != 2: G.panel(1.5, .40, (x, .36, .021), mat='graphite' if mt == 'pale' else 'pale', inset=.05, amber=.35 if i in (1, 3) else 0); G.vent(.30, .20, (x + .90, .34, .022))
    G.panel(PW * .8, .10, (x, .685, -.004), rot=(-17, 0, 0), mat='steel', t=.010, br=.006)
G.add(rail([(-5.3, .30, .03), (5.3, .30, .03)], .03, .05, .008), 'steel')
for x in np.arange(-5.1, 5.2, 1.7): G.add(rail([(x, .86, -.03), (x, .87, .075), (x, .915, .105)], .035, .04, .010, .04), 'graphite'); G.add(disc(.03, .05, 20), 'brass', (x, .93, .105), R=LX)
G.add(tube([(-5.25, .93, .105), (5.25, .93, .105)], .019, 16, 0), 'steel')
# headwall over the glass
top = P(0, PH, 0); tz = (G.R.T @ (top - G.p))[2]
for i in range(N): x = (i - (N - 1) / 2) * PW; mt = ('graphite', 'pale', 'graphite', 'pale', 'graphite')[i]; G.add(prism([(tz + .16, 2.66), (tz + .26, 2.78), (tz + .22, 3.12), (tz + .02, 3.34), (tz - .5, 3.34), (tz - .5, 2.66)], PW - .014, .018, 3), mt, (x, 0, 0), R=SIDE); G.panel(PW * .66, .22, (x - .1, 2.95, tz + .242), rot=(-7, 0, 0), mat='pale' if mt != 'pale' else 'graphite', inset=.03, amber=.45 if i % 2 == 0 else 0)
G.add(rbox(11.4, 1.7, .10, .01), 'dark', (0, 4.1, tz - .42)); G.add(rbox(11.4, .62, .3, .01), 'dark', (0, .20, -.50)); gl = F(m, G(0, 2.645, tz + .06), rot=(0, -90, 0), part='glow_gallery'); [gl.add(rbox(.62, .012, .035, .004), 'glow_lamp', ((i - 2) * PW, 0, 0)) for i in range(N)]; [G.add(rbox(.70, .05, .10, .010), 'steel', ((i - 2) * PW, 2.675, tz + .06)) for i in range(N)]
for s in (-1, 1): G.add(prism([(-.16, -.05), (.20, -.05), (.20, 3.0), (-.16, 3.0)], .66, .024, 3), 'graphite', (s * (N * PW / 2 + .20), 0, -.20)); G.panel(.22, .9, (s * (N * PW / 2 + .22), 1.5, .131), mat='pale', inset=.04, amber=.3); G.panel(.22, .3, (s * (N * PW / 2 + .22), .5, .131), mat='graphite'); flank(G, s * (N * PW / 2 + .40), s, .32, 2.9, -.52, .11, 'pale' if s < 0 else 'graphite')
# the fitting desk in the middle: four levers, one per cradle, a dark glass and lamps
D = G.sub((0, .80, .02), rot=(-52, 0, 0)); D.add(prism(octo(1.50, .46, .05), .10, .014, 3), 'graphite', (0, .06, .0)); D.panel(.52, .30, (-.42, .06, .05), mat='pale', t=.02, c=.03); D.add(prism(octo(.44, .23, .02), .012, .003), 'screen', (-.42, .06, .074)); D.mark('screen_hangar', (-.42, .06, .082), rot=(0, 0, 0), w=.42, h=.21)
gc = F(m, D.p, R=D.R, part='glow_craft')
for i in range(4):
    x = .04 + i * .165; D.add(prism(octo(.13, .34, .02), .02, .005), 'pale' if i % 2 else 'steel', (x, .06, .055)); D.add(rbox(.022, .20, .012, .003, 1), 'black', (x, .035, .062)); L = D.mover(f'mv_lever_{i + 1}', (x, .03, .03)); L.add(rail([(0, 0, 0), (0, .012, .10)], .018, .018, .004), 'steel'); L.add(lathe([(0, 0), (.017, 0), (.022, .012), (.022, .045), (.014, .058), (0, .06)], 20, .003), 'amber' if i == 0 else 'rubber', (0, .012, .09), R=LZ); L.add(disc(.02, .03, 18), 'brass', R=LX); D.add(lathe([(.010, 0), (.016, 0), (.016, .008), (.010, .008)], 18, .001), 'steel', (x, .185, .065), R=LZ)
    q = F(m, D(x, .185, .067), R=D.R, part=f'glow_craft_{i + 1}'); q.add(disc(.010, .006, 16, .001), 'glow_amber', R=LZ)

# ================================================================ the launch bay
def bwall(x0, x1, z, face, mats=('dark', 'graphite', 'dark')):
    """An end wall of the bay: big stiffened plates, portal ribs, long pipes."""
    k = 5; w = (x1 - x0) / k
    for i in range(k):
        x = x0 + (i + .5) * w
        for y0, y1 in ((YF, -3.0), (-2.96, .5), (.54, YC)): m.add(prism(octo(w - .06, y1 - y0 - .04, .14), .12, .022, 2), g.choice(mats), (x, (y0 + y1) / 2, z)); m.panel(w * .6, (y1 - y0) * .5, (x, (y0 + y1) / 2 + g.uniform(-.2, .2), z + face * .06), rot=(0, 0 if face > 0 else 180, 0), t=.05, mat=g.choice(['graphite', 'dark', 'graphite', 'pale']), inset=.12, amber=.12 if g.random() < .3 else 0, br=.02)
    for i in range(k + 1): x = x0 + i * w; m.add(rail([(x, YF, z + face * .20), (x, YC - .5, z + face * .20), (x, YC - .1, z + face * .7)], .24, .34, .03, .3), 'graphite'); m.add(rail([(x, YF, z + face * .39), (x, YC - .6, z + face * .39)], .10, .05, .012, 0), 'steel')
    for y in (-4.6, -.9, 2.9): 
        for d, rr in ((0, .09), (.24, .055), (.40, .055)): m.add(tube([(x0, y + d, z + face * .50), (x1, y + d, z + face * .50)], rr, 16, 0), g.choice(['steel', 'graphite', 'brass', 'foil']))
bwall(X0, X1, Z0_ + .1, 1); bwall(X0, X1, Z1_ - .1, -1)
for i in range(7):       # floor and ceiling plates
    for j in range(7): x = X0 + (i + .5) * (X1 - X0) / 7; z = Z0_ + (j + .5) * 2.0; m.add(prism(octo((X1 - X0) / 7 - .03, 1.97, .12), .08, .012), 'deck' if (i + j) % 3 else 'deck_rib', (x, YF - .04, z), rot=(-90, 0, 0)); m.add(prism(octo((X1 - X0) / 7 - .05, 1.95, .12), .10, .015), 'dark', (x, YC + .05, z), rot=(90, 0, 0))
m.add(rbox(X1 - X0 + .3, .05, 14.1, .01, 1), 'black', ((X0 + X1) / 2, YF - .3, 8)); m.add(rbox(X1 - X0 + .3, .05, 14.1, .01, 1), 'black', ((X0 + X1) / 2, YC + .3, 8)); m.add(rbox(.08, 6.5, 14.0, .01, 1), 'dark', (X0 - .02, -3.35, 8)); m.add(rbox(1.2, .06, 14.0, .01, 1), 'dark', (1.80, -.12, 8)); m.add(rbox(.08, 1.6, 14.0, .01, 1), 'dark', (X0 - .02, 4.0, 8))
for z in (3.7, 8.0, 12.3): m.add(rail([(X0, YC - .22, z), (X1, YC - .22, z)], .26, .42, .03, 0), 'graphite'); m.add(rail([(X0, YC - .45, z), (X1, YC - .45, z)], .36, .05, .012, 0), 'steel')
for x in (4.4, 8.4, 12.6): m.add(rail([(x, YC - .12, Z0_), (x, YC - .12, Z1_)], .30, .22, .025, 0), 'graphite')
# the door: a mouth with cut corners and the two leaves of parts_bay.py. Their other face, the throat and the armour round it are ext_bay.py
OY, MW, MH, MC = B.OY, B.W, B.H, B.CUT; M = F(m, (X1, OY, 8), rot=(0, -90, 0)); M.add(skin(ring_rect(14.2, 11.6, 160, (0, -.10)), flat, ring_rect(MW + .30, MH + .30, 160, cut=MC + .08), .55, 6, .05), 'graphite', (0, 0, .05)); M.add(skin(ring_rect(MW + 1.1, MH + 1.1, 160, cut=MC + .34), flat, ring_rect(MW + .25, MH + .25, 160, cut=MC + .07), .22, 3, .035), 'pale', (0, 0, .20)); M.add(skin(ring_rect(MW + .32, MH + .32, 160, cut=MC + .09), flat, ring_rect(MW, MH, 160, cut=MC), .62, 2, .03), 'steel', (0, 0, .02))
o = ring_rect(MW + .70, MH + .70, 160, cut=MC + .20)
for k in range(0, 160, 4): M.add(bolt(.045, .03), 'steel', (o[k][0], o[k][1], .20), R=LZ)
for k in range(6, 160, 16): a = math.degrees(math.atan2(o[k][1] - o[k - 1][1], o[k][0] - o[k - 1][0])); M.add(rbox(.55, .10, .012, .002, 1), 'amber', (o[k][0], o[k][1], .206), rot=(0, 0, a))
DP = M(0, 0, -1.10)      # the leaves stand behind the frame and run past it on both sides
for s in (-1, 1): n_ = 'lr'[s > 0]; q = F(m).mover('mv_bay_' + n_, DP, R=M.R); B.leaf(q, s); l_ = F(m, DP, R=M.R); l_.k = 'line_bay_' + n_; m.parts[l_.k] = Part(DP, euler(M.R), 'mv_bay_' + n_); B.lines(l_, s)
pn = F(m, DP, R=M.R); pn.k = 'mv_bay_pins'; m.parts[pn.k] = Part(DP, euler(M.R), 'mv_bay_l'); B.pins(pn)
# the shelf over the mouth: the drive of the leaves, two lamps that turn when it is about to open, and a bar of light that says so
M.add(prism([(-5.4, -.34), (5.4, -.34), (5.8, -.05), (5.8, .30), (5.4, .46), (-5.4, .46), (-5.8, .30), (-5.8, -.05)], .72, .05, 3), 'graphite', (0, MH / 2 + .93, .36)); [M.panel(1.5, .44, (x, MH / 2 + .95, .72), mat='gun' if i % 2 else 'graphite', t=.04, inset=.08, amber=.3 if i in (0, 5) else 0, br=.02) for i, x in enumerate(np.linspace(-4.4, 4.4, 6))]; M.add(rail([(-5.2, MH / 2 + .52, .66), (5.2, MH / 2 + .52, .66)], .16, .12, .03, 0), 'steel')
gs = F(m, M(0, MH / 2 + .455, .60), R=M.R); gs.k = 'glow_bay_bar'; m.parts[gs.k] = Part(gs.p, euler(gs.R)); [gs.add(rbox(.62, .022, .10, .004, 1), 'glow_amber', (x, 0, 0)) for x in np.linspace(-4.7, 4.7, 11)]
for i, s in enumerate((-1, 1)):
    b = M.sub((s * 6.05, MH / 2 + .42, .50)); b.add(lathe([(0, -.05), (.24, -.05), (.26, 0), (.26, .10), (.19, .14), (0, .14)], 36, .012), 'graphite'); [b.add(tube([(math.cos(a) * .215, .10, math.sin(a) * .215), (math.cos(a) * .215, .40, math.sin(a) * .215), (0, .52, 0)], .013, 8, .06), 'steel') for a in np.linspace(0, tau, 4, endpoint=False)]
    gb = F(m, b(0, .28, 0), R=b.R); gb.k = f'glow_bay_beacon_{i + 1}'; m.parts[gb.k] = Part(gb.p, euler(gb.R)); gb.add(lathe([(0, -.14), (.13, -.14), (.145, -.10), (.145, .06), (.10, .15), (0, .17)], 28, .01), 'glow_amber'); m.mark(f'beacon_{i + 1}', b(0, .30, 0), (0, 0, 0))
# ladders and conduits either side of it
for s in (-1, 1):
    M.piston((s * 6.72, -3.9, .42), (s * 6.72, -.4, .42), .13); M.piston((s * 6.72, 3.4, .42), (s * 6.72, .1, .42), .13); M.add(prism(octo(.62, .9, .12), .36, .04, 3), 'gun', (s * 6.72, -.15, .34))

# the wall his own craft comes home to: big plates between ribs, a line of light under the gallery, and a mark to steer by
K = F(m, (X0 + .03, 0, 8), rot=(0, 90, 0)); xs = np.linspace(-6.0, 6.0, 7)
for i, x in enumerate(xs):
    for y, h in ((-4.72, 2.75), (-1.84, 2.60)): K.panel(1.62, h, (x, y, .01), mat=('graphite', 'pale', 'graphite', 'gun', 'graphite', 'pale', 'graphite')[i] if y > -3 else ('gun', 'graphite', 'graphite', 'dark', 'graphite', 'graphite', 'gun')[i], t=.09, inset=.17, amber=.14 if i in (1, 5) else 0, br=.030)
    if i in (0, 2, 4, 6): K.vent(.86, .34, (x, -5.55, .115), n=5)
for x in np.linspace(-7.0, 7.0, 8): K.add(rail([(x, -6.35, .12), (x, -.42, .12)], .26, .28, .035, 0), 'graphite'); K.add(rail([(x, -6.2, .28), (x, -.6, .28)], .09, .05, .012, 0), 'steel'); [K.add(bolt(.032, .022), 'steel', (x + d, y, .262), R=look((0, 0, 1))) for d in (-.085, .085) for y in (-5.9, -4.7, -3.5, -2.3, -1.1)]
K.add(rail([(-7.0, -3.28, .16), (7.0, -3.28, .16)], .30, .30, .04, 0), 'steel'); K.add(prism(octo(14.0, .30, .06), .40, .04, 2), 'graphite', (0, -.38, .20)); [K.add(tube([(-7.0, y, .46), (7.0, y, .46)], rr, 16, 0), mt) for y, rr, mt in ((-3.62, .055, 'brass'), (-3.78, .055, 'copper'), (-3.95, .075, 'steel'))]
gk = F(m, K(0, -.39, .405), R=K.R); gk.k = 'glow_back_bar'; m.parts[gk.k] = Part(gk.p, euler(gk.R)); [gk.add(rbox(.95, .055, .012, .004, 1), 'glow_lamp', (x, 0, 0)) for x in np.linspace(-6.2, 6.2, 11)]
q = K.sub((0, -1.90, .30)); q.add(prism(octo(2.9, 2.3, .5), .12, .03, 3), 'dark'); q.add(D_border(octo(2.9, 2.3, .5), octo(2.62, 2.02, .44), .09, .02), 'gun', (0, 0, .04)); [q.add(band(r_, .035, .02, 90, .006), 'pale', (0, 0, .072), R=LZ) for r_ in (.82, .48)]; [q.add(rbox(w_, h_, .014, .004, 1), 'pale', (x, y, .070)) for w_, h_, x, y in ((.55, .035, -.92, 0), (.55, .035, .92, 0), (.035, .30, 0, .76), (.035, .30, 0, -.76))]
gm = F(m, q.p, R=q.R); gm.k = 'glow_back_mark'; m.parts[gm.k] = Part(gm.p, euler(gm.R)); [gm.add(rbox(.07, 1.7, .03, .008, 1), 'glow_amber', (s * 1.18, 0, .085)) for s in (-1, 1)]; gm.add(lathe([(0, 0), (.085, 0), (.085, .02), (0, .025)], 30, .004), 'glow_amber', (0, 0, .066), R=LZ); [aim(m, f'spot_back_{i + 1}', (7.9, 3.9, z), (2.3, -2.4, 8 + (z - 8) * .62), energy=9, range=12, angle=45, color='#ffdcb0', fog=.08, shadow=0) for i, z in enumerate((4.8, 11.2))]

# cradles, their rails and trestles. A craft is 4.3 m long here, 2.5 wide at the belt, its belly 0.28 over its feet
ZC = (3.05, 6.35, 9.65, 12.95); YR = -2.80; XC = 8.2
def saddle(f, mat='pale', t=.15):
    """A wide U across the craft's belly; +x is along the hull, y = 0 is where the belly rests."""
    P_ = [(0, .80, -1.37), (0, .50, -1.35), (0, .13, -1.12), (0, .0, -.66), (0, .0, .66), (0, .13, 1.12), (0, .50, 1.35), (0, .80, 1.37)]; f.add(rail(P_, .20, t, .022, .14), mat, (0, -t / 2 - .02, 0))
    for s in (-1, 1): f.add(prism(octo(.24, .34, .05), .05, .012), 'rubber', (0, .0, s * .42), rot=(90, 0, 0)); f.add(prism(octo(.24, .30, .05), .05, .012), 'rubber', (0, .27, s * 1.21), R=look([0, .85, -s * 1.0]) @ rotm(-90, 0, 0)); f.add(disc(.075, .26, 24), 'brass', (0, .78, s * 1.42), R=LX); f.add(rail([(0, .78, s * 1.42), (0, 1.02, s * 1.40), (0, 1.12, s * 1.22)], .12, .09, .018, .10), 'steel'); f.add(prism(octo(.16, .14, .03), .06, .012), 'rubber', (0, 1.10, s * 1.20)); f.bolts([(d, .40, s * 1.40) for d in (-.06, .06)], (0, 0, s), r=.018)
for x in (3.4, 8.6, 14.1):       # portal frames that carry the rails; posts stand between the craft below
    m.add(rail([(x, YR - .52, Z0_ + .2), (x, YR - .52, Z1_ - .2)], .30, .26, .028, 0), 'graphite'); m.add(rail([(x, YR - .37, Z0_ + .2), (x, YR - .37, Z1_ - .2)], .38, .05, .012, 0), 'steel')
    for z in (1.40, 4.70, 8.0, 11.3, 14.60): m.add(rail([(x, YF, z), (x, YR - .60, z)], .24, .26, .028, 0), 'graphite'); m.add(prism(octo(.46, .46, .10), .10, .014), 'steel', (x, YF + .05, z), rot=(-90, 0, 0)); m.panel(.15, .7, (x - .131, YF + 1.0, z), rot=(0, -90, 0), mat='pale', t=.012, amber=.35); [m.add(rail([(x, YR - 1.2, z + s * .12), (x, YR - .62, z + s * .55)], .12, .10, .016, 0), 'graphite') for s in (-1, 1) if 1.5 < z + s < 14.5]
for i, zc in enumerate(ZC):
    for s in (-1, 1): m.add(rail([(X0 + .3, YR, zc + s * .66), (15.35, YR, zc + s * .66)], .13, .10, .016, 0), 'steel'); m.add(rail([(X0 + .3, YR - .16, zc + s * .66), (15.35, YR - .16, zc + s * .66)], .07, .26, .012, 0), 'graphite'); m.add(rail([(X0 + .3, YR - .31, zc + s * .66), (15.35, YR - .31, zc + s * .66)], .20, .05, .012, 0), 'graphite')
    m.add(rail([(X0 + .4, YR - .10, zc), (15.2, YR - .10, zc)], .16, .07, .012, 0), 'dark'); [m.add(rbox(.05, .05, .22, .008, 1), 'gun', (x, YR - .06, zc)) for x in np.arange(X0 + .6, 15.1, .30)]
    C = W.mover(f'mv_cradle_{i + 1}', (XC, YR + .05, zc))
    for s in (-1, 1): C.add(rail([(-3.0, .20, s * .66), (1.7, .20, s * .66), (2.0, .12, s * .58)], .20, .24, .024, .1), 'pale'); C.panel(1.1, .13, (-.3, .20, s * .761), rot=(0, 0 if s > 0 else 180, 0), mat='graphite', t=.012, amber=.6 if s < 0 else 0, br=.012); [C.add(disc(.095, .12, 28), 'steel', (x, .055, s * .66), R=LZ) for x in (-2.6, -1.4, -.2, 1.4)]; [C.add(pinned(.07, .03, 24), 'brass', (x, .055, s * .73), R=look(Z * s)) for x in (-2.6, 1.4)]
    for x in (-2.7, -1.5, 0, 1.5): C.add(rbox(.24, .20, 1.36, .024), 'graphite', (x, .20, 0))
    for x in (-.62, .36): saddle(C.sub((x, .60, 0))); C.piston((x, .24, -.50), (x, .54, -.95), .055); C.piston((x, .24, .50), (x, .54, .95), .055); C.add(rbox(.18, .26, .5, .02), 'graphite', (x, .42, 0))
    C.add(prism([(-.30, .30), (.06, .30), (.20, .62), (.20, 1.30), (.04, 1.50), (-.30, 1.50)], .90, .03, 3), 'graphite', (-2.86, 0, 0)); C.panel(.60, .46, (-2.655, .96, 0), rot=(0, 90, 0), mat='pale', amber=.35, t=.03)
    for k in range(4): z = -.27 + k * .18; C.add(hose([(-2.66, 1.28, z), (-2.42, 1.42, z * 1.1), (-2.26, 1.22, z * .9)], .034, .03, .13, .10), 'rubber'); C.add(lathe([(0, 0), (.055, 0), (.055, .05), (.04, .06), (.04, .12), (0, .12)], 20, .005), 'brass', (-2.26, 1.22, z * .9), R=look([.8, -.4, 0]))
    m.mark(f'craft_{i + 1}', (XC, YR + .05 + .60 - .28, zc), (0, -90, 0), scale=.58, size=[2.9, 1.95, 4.3], part=f'mv_cradle_{i + 1}'); m.mark(f'view_craft_{i + 1}', (XC + 3.4, YR + 2.5, zc - 2.0), (-20, 62, 0))
# racked craft: four hung under the roof, eight standing on the deck below
n = 0
def slot(x, y, z, hung=False):
    global n
    n += 1; m.mark(f'craft_rack_{n:02d}', (x, y, z), (0, -90, 0), scale=.58, size=[2.9, 1.95, 4.3], hung=hung)
for zc in ZC:
    slot(8.6, 1.98, zc, True)
    for x in (7.75, 8.95): m.piston((x, YC - .3, zc), (x, 3.56, zc), .075); m.add(prism([(-.34, 0), (.34, 0), (.28, .12), (-.28, .12)], .22, .02), 'graphite', (x, 3.48, zc), rot=(0, 90, 0)); [m.add(rail([(x, 3.52, zc + s * .30), (x, 3.40, zc + s * .40), (x, 3.28, zc + s * .32)], .14, .06, .014, .06), 'steel') for s in (-1, 1)]
    for x in (5.6, 11.4):
        slot(x, YF + .10, zc); m.add(prism(octo(3.4, 2.7, .5), .10, .018), 'graphite', (x, YF + .04, zc), rot=(-90, 0, 0)); [m.add(rbox(.5, .012, .07, .003), 'amber', (x + a * 1.2, YF + .092, zc + b * 1.12), rot=(0, a * b * 32, 0)) for a in (-1, 1) for b in (-1, 1)]; m.add(hose([(x - 2.0, YF + .1, zc + .5), (x - 2.1, YF + .45, zc + .4), (x - 2.0, YF + .75, zc + .15)], .045, .035, .13, .12), 'rubber'); m.add(prism(octo(.4, .5, .06), .3, .02), 'pale', (x - 2.15, YF + .26, zc + .62), rot=(0, 90, 0))
# a travelling bridge with a trolley and two hanging hands, working over the ready craft
GY = 1.05; m.add(rail([(X0 + .4, GY - .16, Z0_ + .62), (13.2, GY - .16, Z0_ + .62)], .20, .24, .022, 0), 'graphite'); m.add(rail([(X0 + .4, GY - .16, Z1_ - .62), (13.2, GY - .16, Z1_ - .62)], .20, .24, .022, 0), 'graphite'); m.add(rail([(X0 + .4, GY - .02, Z0_ + .62), (13.2, GY - .02, Z0_ + .62)], .09, .06, .01, 0), 'steel'); m.add(rail([(X0 + .4, GY - .02, Z1_ - .62), (13.2, GY - .02, Z1_ - .62)], .09, .06, .01, 0), 'steel')
B = W.mover('mv_gantry', (8.4, GY, 8)); 
for dx in (-.34, .34): B.add(rail([(dx, .30, -6.35), (dx, .30, 6.35)], .16, .36, .026, 0), 'pale' if dx < 0 else 'graphite'); [B.add(prism(octo(.9, .16, .06), .012, .004), 'black', (dx + (-.085 if dx < 0 else .085), .30, z), rot=(0, 90, 0)) for z in np.arange(-5.6, 5.7, 1.12)]
for s in (-1, 1): B.add(prism(octo(1.15, .46, .08), .34, .03, 3), 'graphite', (0, .22, s * 6.38)); [B.add(disc(.13, .10, 28), 'steel', (x, .05, s * 6.38), R=LZ) for x in (-.38, .38)]; B.panel(.6, .24, (0, .24, -s * -6.21 if False else s * 6.21), rot=(0, 180 if s > 0 else 0, 0), mat='pale', amber=.5, t=.02)
T = B.mover('mv_trolley', (0, .30, -1.6), parent='mv_gantry'); T.add(prism(octo(1.0, .62, .10), .7, .035, 3), 'graphite', (0, .34, 0)); T.panel(.5, .36, (-.501, .36, 0), rot=(0, -90, 0), mat='pale', amber=.5, t=.03); T.add(lathe([(0, 0), (.20, 0), (.20, .30), (.12, .40), (0, .40)], 32, .02), 'steel', (0, -.36, 0)); T.add(disc(.13, .8, 32, .012), 'steel', (0, -.72, 0)); T.add(disc(.095, .7, 30, .010), 'gun', (0, -1.30, 0)); T.add(lathe([(0, 0), (.16, 0), (.18, .03), (.18, .16), (.12, .20), (0, .20)], 32, .01), 'brass', (0, -1.72, 0)); T.add(hose([(.24, -.02, .1), (.30, -.7, .16), (.22, -1.3, .12), (.12, -1.62, .06)], .03, .028, .13, .2), 'rubber')
for s in (-1, 1): T.add(rail([(0, -1.62, s * .12), (0, -1.70, s * .42), (0, -2.02, s * .36)], .10, .12, .018, .1), 'pale'); T.add(disc(.07, .14, 24), 'brass', (0, -1.70, s * .42), R=LX); T.add(rail([(0, -2.02, s * .36), (0, -2.18, s * .20)], .08, .08, .014), 'steel')
gg = F(m, T.p, part='glow_trolley'); m.parts['glow_trolley'] = Part(T.p, parent='mv_trolley'); gg.add(disc(.10, .02, 30), 'glow_white', (-.30, -.02, 0)); T.add(lathe([(.10, -.03), (.15, -.05), (.15, .10), (0, .12), (0, .02)], 30, .008), 'graphite', (-.30, 0, 0))
# flood lamps on the roof beams
for i, zc in enumerate(ZC):
    p = np.array([4.4, 3.72, zc]); fl = F(m, p, R=look(np.array([XC + .4, YR + 1, zc]) - p)); fl.add(lathe([(0, -.26), (.16, -.26), (.26, -.10), (.29, .06), (.29, .12), (.25, .12), (.23, .02), (0, -.04)], 40, .010), 'graphite'); [fl.add(rbox(.02, .16, .20, .005), 'steel', (math.cos(a) * .25, -.12, math.sin(a) * .25), rot=(0, 90 - math.degrees(a), 0)) for a in np.linspace(0, tau, 10, endpoint=False)]; gf = F(m, p, R=fl.R, part=f'glow_flood_{i + 1}'); gf.add(disc(.225, .02, 36), 'glow_white', (0, .02, 0)); m.add(rail([p + [0, .28, 0], p + [0, .6, 0]], .10, .10, .014), 'graphite')
    aim(m, f'spot_bay_{i + 1}', p + fl.R @ [0, .14, 0], (XC + .3, YR + .8, zc), energy=26 if i in (1, 2) else 20, range=17, angle=33, color='#ffe4c2', fog=.22)
[aim(m, f'spot_door_{i + 1}', (8.6, 3.9, z), (16.4, -.6, 8 + (z - 8) * 1.1), energy=17, range=13, angle=41, color='#ffe2bd', fog=.10, shadow=0) for i, z in enumerate((5.0, 11.0))]; m.mark('omni_throat', (18.6, OY + .4, 8), energy=1.8, range=8.5, color='#ffcf9a', fog=0)
m.mark('omni_bay', (10.5, -1.4, 8), energy=1.1, range=13, color='#c9b59c', fog=0); m.mark('omni_low', (7.5, -5.2, 8), energy=.8, range=9, color='#ffc68c', fog=0)
for i, zc in enumerate((4.7, 8.0, 11.3)):     # deck lamps down in the bay
    q = W.sub((13.3, YF + .06, zc)); q.add(prism(octo(.5, .30, .05), .10, .014), 'graphite', (0, .02, 0), rot=(-90, 0, 0)); gq = F(m, q(0, .08, 0), part=f'glow_deck_{i + 1}'); gq.add(rbox(.34, .012, .14, .004), 'glow_lamp')

# ---- gallery lamps, lights and markers
r.lamps([(-1, s_(2.0)), (-1, s_(5.6)), (-1, s_(9.4)), (-1, s_(13.2)), (1, s_(1.5))])
aim(m, 'spot_desk', G(0, 2.62, tz + .08), D(0, .06, .05), energy=2.6, range=3.2, angle=48, color='#ffd9ac')
m.mark('probe_a', (.1, 1.7, 8), size=[4.6, 4.4, 16]); m.mark('probe_bay', (9.0, -1.2, 8), size=[14, 11.6, 14.4], intensity=1.2); m.mark('snd_hangar', (6, -1, 8), cue='hum_hangar', db=2, range=20)
m.mark('use_hangar', (.62, 0, 8.0), (0, -90, 0)); m.mark('view_hangar', (.98, 1.80, 8.0), (-24, -90, 0)); hand(m, 'hand_hangar', D(.12, -.02, .13), (1, -.35, 0), (-.2, 1, 0))
ways(m, 'a', [(-.55, .02, .4), (-.25, .02, 2.6), (-.25, .02, 6), (-.25, .02, 10), (-.25, .02, 13.4), (-.55, .02, 15.6)]); ways(m, 'b', [(4, YF, 4.7), (8.5, YF, 4.7), (13.6, YF, 4.7), (13.6, YF, 11.3), (8.5, YF, 11.3), (4, YF, 11.3)], loop=True); ways(m, 'c', [(3.2, -2.4, Z0_ + .5), (6.5, -2.4, Z0_ + .5), (10, -1.6, Z0_ + .5), (14, -1.6, Z0_ + .5)], 'wall', (0, 0, 1))
for i, zc in enumerate(ZC): m.mark(f'weld_{i + 1}', (XC + .6, YR + 1.5, zc + 1.0))
m.mark('perch_01', (13.2, YF, 7.0), (0, 90, 0)); m.mark('perch_02', (13.2, YF, 9.0), (0, 90, 0)); chunk(m, 4.0, zones=[('bay', lambda c: c[0] > 2.6 or c[1] < -2.6)]); m.save()
