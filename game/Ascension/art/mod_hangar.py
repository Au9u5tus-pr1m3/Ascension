"""The hangar: a sealed gallery of thick glass above the launch bay. Descenders wait in sliding cradles, more are racked above and below,
and a great shutter opens onto space."""
from kit import *; from dress import *; from parts_starboard import *
m = Mod('hangar', 16, 41); g = m.rng; r = Route(m, [(0, 0), (0, .7), (.35, 2.6), (.35, 13.4), (0, 15.3), (0, 16)]); s_ = r.z_to_s; W = F(m)
r.keepout(1, s_(2.3), s_(13.7)); r.floor(); r.skirt(-1); r.skirt(1, 0, s_(2.4)); r.skirt(1, s_(13.6)); r.wall(-1); r.wall(1, 0, s_(2.3)); r.wall(1, s_(13.7)); r.frames(3.4, 1.4); r.overhead(n=9)
seal(m, 16, open_=[(1, 1.0, 15.0, 2.35)])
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
G.add(rbox(11.4, 1.7, .10, .01), 'dark', (0, 4.1, tz - .42)); G.add(rbox(11.4, .5, .4, .01), 'dark', (0, .72, -.5)); gl = F(m, G(0, 2.645, tz + .06), rot=(0, -90, 0), part='glow_gallery'); [gl.add(rbox(.62, .012, .035, .004), 'glow_lamp', ((i - 2) * PW, 0, 0)) for i in range(N)]; [G.add(rbox(.70, .05, .10, .010), 'steel', ((i - 2) * PW, 2.675, tz + .06)) for i in range(N)]
for s in (-1, 1): G.add(prism([(-.16, -.05), (.20, -.05), (.20, 3.0), (-.16, 3.0)], .66, .024, 3), 'graphite', (s * (N * PW / 2 + .20), 0, -.20)); G.panel(.22, .9, (s * (N * PW / 2 + .22), 1.5, .131), mat='pale', inset=.04, amber=.3); G.panel(.22, .3, (s * (N * PW / 2 + .22), .5, .131), mat='graphite')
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
m.add(rbox(X1 - X0 + .3, .05, 14.1, .01, 1), 'black', ((X0 + X1) / 2, YF - .3, 8)); m.add(rbox(X1 - X0 + .3, .05, 14.1, .01, 1), 'black', ((X0 + X1) / 2, YC + .3, 8)); m.add(rbox(.08, 7.4, 14.0, .01, 1), 'dark', (X0 - .02, -2.75, 8)); m.add(rbox(.08, 1.6, 14.0, .01, 1), 'dark', (X0 - .02, 4.0, 8))
for z in (3.7, 8.0, 12.3): m.add(rail([(X0, YC - .22, z), (X1, YC - .22, z)], .26, .42, .03, 0), 'graphite'); m.add(rail([(X0, YC - .45, z), (X1, YC - .45, z)], .36, .05, .012, 0), 'steel')
for x in (4.4, 8.4, 12.6): m.add(rail([(x, YC - .12, Z0_), (x, YC - .12, Z1_)], .30, .22, .025, 0), 'graphite')
# the door: an octagonal mouth and one great shutter
OY = -1.25; M = F(m, (X1, OY, 8), rot=(0, -90, 0)); M.add(skin(ring_rect(14.2, 11.6, 160, (0, .25)), flat, ring_rect(11.4, 6.5, 160, cut=1.5), .55, 6, .05), 'graphite', (0, 0, .05)); M.add(skin(ring_rect(12.3, 7.4, 160, cut=1.85), flat, ring_rect(11.35, 6.45, 160, cut=1.5), .22, 3, .035), 'pale', (0, 0, .20)); M.add(skin(ring_rect(11.42, 6.52, 160, cut=1.51), flat, ring_rect(11.1, 6.2, 160, cut=1.42), .30, 2, .03), 'steel', (0, 0, .02))
o = ring_rect(11.85, 6.95, 160, cut=1.68)
for k in range(0, 160, 4): M.add(bolt(.045, .03), 'steel', (o[k][0], o[k][1], .20), R=LZ)
for k in range(6, 160, 16): a = math.degrees(math.atan2(o[k][1] - o[k - 1][1], o[k][0] - o[k - 1][0])); M.add(rbox(.55, .10, .012, .002, 1), 'amber', (o[k][0], o[k][1], .206), rot=(0, 0, a))
DR = F(m).mover('mv_bay_door', M(0, 0, -.40), R=M.R)
for i in range(6): y = -3.25 + (i + .5) * 6.7 / 6; w = 11.9 if 0 < i < 5 else 10.2; DR.add(prism(octo(w, 1.10, (.10 if 0 < i < 5 else .5)), .30, .04, 3), 'graphite' if i % 2 else 'pale', (0, y, 0)); [DR.panel(2.1, .56, ((j - 2) * 2.2, y, .15), mat='graphite' if (i + j) % 3 else 'dark', t=.05, inset=.12, br=.02) for j in range(5)]
for x in (-4.4, -1.5, 1.5, 4.4): DR.add(rail([(x, -3.1, .24), (x, 3.3, .24)], .24, .16, .025, 0), 'steel')
DR.add(rbox(9.6, .10, .02, .004), 'amber', (0, -2.95, .165)); [DR.add(rail([(s * 6.0, -2.6, .02), (s * 6.0, 2.9, .02)], .16, .22, .02, 0), 'gun') for s in (-1, 1)]

# cradles, their rails and trestles
ZC = (3.05, 6.35, 9.65, 12.95); YR = -3.95; XC = 6.3
def saddle(f, w=.95, h=.72, mat='pale', t=.16, pads=True):
    """A U-shaped rest across the craft; +x is along the hull."""
    P_ = [(0, h + .22, -w - .06), (0, h, -w), (0, .22, -w * .66), (0, .0, -w * .28), (0, .0, w * .28), (0, .22, w * .66), (0, h, w), (0, h + .22, w + .06)]; f.add(rail(P_, .20, t, .022, .22), mat, (0, -t / 2, 0))
    if pads:
        for s in (-1, 1): f.add(prism(octo(.26, .26, .05), .07, .014), 'rubber', (0, .16, s * w * .52), R=look([0, .86, -s * .5]) @ rotm(-90, 0, 0)); f.add(disc(.075, .26, 24), 'brass', (0, h + .16, s * (w + .03)), R=LX); f.add(rail([(0, h + .16, s * (w + .03)), (0, h + .42, s * (w - .06)), (0, h + .50, s * (w - .26))], .12, .10, .018, .12), 'steel'); f.add(prism(octo(.16, .14, .03), .06, .012), 'rubber', (0, h + .50, s * (w - .30)), rot=(0, 0, 0))
for i, zc in enumerate(ZC):
    for s in (-1, 1): m.add(rail([(X0 + .3, YR, zc + s * .66), (15.35, YR, zc + s * .66)], .13, .10, .016, 0), 'steel'); m.add(rail([(X0 + .3, YR - .16, zc + s * .66), (15.35, YR - .16, zc + s * .66)], .07, .26, .012, 0), 'graphite'); m.add(rail([(X0 + .3, YR - .31, zc + s * .66), (15.35, YR - .31, zc + s * .66)], .20, .05, .012, 0), 'graphite')
    m.add(rail([(X0 + .4, YR - .10, zc), (15.2, YR - .10, zc)], .16, .07, .012, 0), 'dark'); [m.add(rbox(.05, .05, .22, .008, 1), 'gun', (x, YR - .06, zc)) for x in np.arange(X0 + .6, 15.1, .30)]
    for x in (3.6, 7.2, 10.8, 14.4): m.add(rail([(x, YF, zc - .95), (x, YR - .5, zc - .72), (x, YR - .38, zc - .66), (x, YR - .38, zc + .66), (x, YR - .5, zc + .72), (x, YF, zc + .95)], .20, .18, .024, .1), 'graphite')
    C = W.mover(f'mv_cradle_{i + 1}', (XC, YR + .05, zc))
    for s in (-1, 1): C.add(rail([(-1.75, .20, s * .66), (1.55, .20, s * .66), (1.85, .12, s * .60)], .20, .24, .024, .1), 'pale'); C.panel(1.1, .13, (-.3, .20, s * .761), rot=(0, 0 if s > 0 else 180, 0), mat='graphite', t=.012, amber=.6 if s < 0 else 0, br=.012); [C.add(disc(.095, .12, 28), 'steel', (x, .055, s * .66), R=LZ) for x in (-1.4, -.5, .5, 1.4)]; [C.add(pinned(.07, .03, 24), 'brass', (x, .055, s * .73), R=look(Z * s)) for x in (-1.4, 1.4)]
    for x in (-1.55, 0, 1.40): C.add(rbox(.24, .20, 1.36, .024), 'graphite', (x, .20, 0))
    for x in (-1.05, .95): saddle(C.sub((x, .52, 0)), .98, .74); C.piston((x, .22, -.40), (x, .52, -.62), .055); C.piston((x, .22, .40), (x, .52, .62), .055)
    C.add(prism([(-.32, .30), (.10, .30), (.22, .62), (.22, 1.42), (.02, 1.62), (-.32, 1.62)], .86, .03, 3), 'graphite', (-1.92, 0, 0)); C.panel(.60, .50, (-1.70, 1.02, 0), rot=(0, 90, 0), mat='pale', amber=.35, t=.03)
    for k in range(4): z = -.27 + k * .18; C.add(hose([(-1.70, 1.38, z), (-1.40, 1.50, z * 1.1), (-1.22, 1.30, z * .8)], .034, .03, .13, .14), 'rubber'); C.add(lathe([(0, 0), (.055, 0), (.055, .05), (.04, .06), (.04, .12), (0, .12)], 20, .005), 'brass', (-1.22, 1.32, z * .8), R=look([.4, -.9, 0]))
    m.mark(f'craft_{i + 1}', (XC, YR + .60, zc), (0, -90, 0), size=[2.7, 2.0, 4.3], part=f'mv_cradle_{i + 1}'); m.mark(f'view_craft_{i + 1}', (XC + 3.3, YR + 2.3, zc - 1.9), (-19, 62, 0))
# racked craft: four hung under the roof, eight on the deck below
n = 0
def slot(x, y, z, hung=False):
    global n
    n += 1; m.mark(f'craft_rack_{n:02d}', (x, y, z), (0, -90, 0), size=[2.7, 2.0, 4.3], hung=hung)
for zc in ZC:
    slot(8.6, 1.95, zc, True)
    for x in (7.55, 9.55):
        for s in (-1, 1): m.add(rail([(x, YC - .3, zc + s * .62), (x, 3.7, zc + s * 1.12), (x, 2.55, zc + s * 1.16), (x, 2.02, zc + s * .80), (x, 1.92, zc + s * .42)], .18, .14, .022, .16), 'graphite' if x < 8 else 'pale'); m.add(prism(octo(.24, .22, .04), .06, .012), 'rubber', (x, 2.0, zc + s * .48), rot=(90, 0, 0)); m.add(disc(.07, .24, 22), 'brass', (x, 3.7, zc + s * 1.12), R=LX)
        m.piston((x, YC - .3, zc), (x, 3.92, zc), .07)
    for x in (5.6, 11.4):
        slot(x, YF + .52, zc)
        for dx in (-1.0, 1.0): q = W.sub((x + dx, YF + .46, zc)); saddle(q, .92, .44, 'graphite', .14, False); [q.add(prism(octo(.24, .24, .05), .06, .012), 'rubber', (0, .10, s * .46), R=look([0, .86, -s * .5]) @ rotm(-90, 0, 0)) for s in (-1, 1)]; q.add(rbox(.26, .34, 1.1, .03), 'graphite', (0, -.28, 0))
        m.add(rail([(x - 1.6, YF + .10, zc), (x + 1.6, YF + .10, zc)], .5, .16, .02, 0), 'dark')
# a travelling bridge with a trolley and two hanging hands, working over the ready craft
GY = .20; m.add(rail([(X0 + .4, GY - .16, Z0_ + .62), (13.2, GY - .16, Z0_ + .62)], .20, .24, .022, 0), 'graphite'); m.add(rail([(X0 + .4, GY - .16, Z1_ - .62), (13.2, GY - .16, Z1_ - .62)], .20, .24, .022, 0), 'graphite'); m.add(rail([(X0 + .4, GY - .02, Z0_ + .62), (13.2, GY - .02, Z0_ + .62)], .09, .06, .01, 0), 'steel'); m.add(rail([(X0 + .4, GY - .02, Z1_ - .62), (13.2, GY - .02, Z1_ - .62)], .09, .06, .01, 0), 'steel')
B = W.mover('mv_gantry', (8.4, GY, 8)); 
for dx in (-.34, .34): B.add(rail([(dx, .30, -6.35), (dx, .30, 6.35)], .16, .36, .026, 0), 'pale' if dx < 0 else 'graphite'); [B.add(prism(octo(.9, .16, .06), .012, .004), 'black', (dx + (-.085 if dx < 0 else .085), .30, z), rot=(0, 90, 0)) for z in np.arange(-5.6, 5.7, 1.12)]
for s in (-1, 1): B.add(prism(octo(1.15, .46, .08), .34, .03, 3), 'graphite', (0, .22, s * 6.38)); [B.add(disc(.13, .10, 28), 'steel', (x, .05, s * 6.38), R=LZ) for x in (-.38, .38)]; B.panel(.6, .24, (0, .24, -s * -6.21 if False else s * 6.21), rot=(0, 180 if s > 0 else 0, 0), mat='pale', amber=.5, t=.02)
T = B.mover('mv_trolley', (0, .30, -1.6), parent='mv_gantry'); T.add(prism(octo(1.0, .62, .10), .7, .035, 3), 'graphite', (0, .34, 0)); T.panel(.5, .36, (-.501, .36, 0), rot=(0, -90, 0), mat='pale', amber=.5, t=.03); T.add(lathe([(0, 0), (.20, 0), (.20, .30), (.12, .40), (0, .40)], 32, .02), 'steel', (0, -.36, 0))
for s in (-1, 1): T.add(rail([(0, -.32, s * .12), (0, -.55, s * .40), (0, -.95, s * .34)], .10, .12, .018, .1), 'pale'); T.add(disc(.07, .14, 24), 'brass', (0, -.58, s * .40), R=LX); T.add(rail([(0, -.95, s * .34), (0, -1.12, s * .20)], .08, .08, .014), 'steel')
gg = F(m, T.p, part='glow_trolley'); m.parts['glow_trolley'] = Part(T.p, parent='mv_trolley'); gg.add(disc(.10, .02, 30), 'glow_white', (-.30, -.02, 0)); T.add(lathe([(.10, -.03), (.15, -.05), (.15, .10), (0, .12), (0, .02)], 30, .008), 'graphite', (-.30, 0, 0))
# flood lamps on the roof beams
for i, zc in enumerate(ZC):
    p = np.array([4.6, 3.78, zc]); fl = F(m, p, R=look(np.array([XC + .4, YR + 1, zc]) - p)); fl.add(lathe([(0, -.26), (.16, -.26), (.26, -.10), (.29, .06), (.29, .12), (.25, .12), (.23, .02), (0, -.04)], 40, .010), 'graphite'); [fl.add(rbox(.02, .16, .20, .005), 'steel', (math.cos(a) * .25, -.12, math.sin(a) * .25), rot=(0, 90 - math.degrees(a), 0)) for a in np.linspace(0, tau, 10, endpoint=False)]; gf = F(m, p, R=fl.R, part=f'glow_flood_{i + 1}'); gf.add(disc(.225, .02, 36), 'glow_white', (0, .02, 0)); m.add(rail([p + [0, .28, 0], p + [0, .6, 0]], .10, .10, .014), 'graphite')
    aim(m, f'spot_bay_{i + 1}', p + fl.R @ [0, .14, 0], (XC + .3, YR + .8, zc), energy=26 if i in (1, 2) else 20, range=17, angle=33, color='#ffe4c2', fog=.9)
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
m.mark('perch_01', (13.2, YF, 7.0), (0, 90, 0)); m.mark('perch_02', (13.2, YF, 9.0), (0, 90, 0)); m.save()
