"""Scrap recovery: torn hull rides a slatted belt into two drums of hooked teeth. What comes out is pressed into cubes and racked.
Nothing is thrown away on a ship this far from anywhere."""
from kit import *; from dress import *; from parts_starboard import *
m = Mod('scrap_recovery', 22, 77); g = m.rng; r = Route(m, [(0, 0), (0, .62), (-.64, 1.95), (-.64, 10.15), (.28, 13.4), (.30, 17.2), (0, 20.8), (0, 22)]); s_ = r.z_to_s; W = F(m)
r.keepout(1, s_(1.75), s_(11.35)); r.keepout(1, s_(16.9), s_(19.5)); r.keepout(1, s_(11.9), s_(16.2)); r.keepout(-1, s_(1.7), s_(13.9))
r.floor(); r.skirt(-1); r.skirt(1); r.wall(-1); r.wall(1); r.frames(3.9, .8); r.overhead(n=8); seal(m, 22, open_=[(1, 16.92, 19.48, 1.45)]); bulkhead(m, 22)

# ================================================================ the belt
XC, BW, YB, ZA, ZB, PITCH = 1.52, 1.94, .82, 2.15, 8.75, .135; ZD = 9.02
lb = np.array([.62, 2.82, 4.7]); fb = F(m, lb, R=look(np.array([XC + .1, YB, 5.4]) - lb)); fb.add(lathe([(0, -.16), (.08, -.16), (.12, -.05), (.14, .06), (.115, .06), (.09, .0), (0, -.02)], 30, .005), 'graphite'); F(m, lb, R=fb.R, part='glow_belt').add(disc(.09, .01, 28), 'glow_lamp'); m.add(tube([lb - fb.R @ [0, .15, 0], lb + [0, .6, 0]], .018, 8, 0), 'steel'); aim(m, 'spot_belt', lb + fb.R @ [0, .07, 0], (XC + .1, YB, 5.5), energy=6.5, range=5.2, angle=58, color='#ffe0ba', fog=.35)
bt = W.mover('mv_belt', (XC, YB, 0)); n = int((ZB - ZA) / PITCH) + 1
slat = prism([(-.057, -.030), (.057, -.030), (.057, -.004), (.048, .004), (.030, .0), (-.030, .0), (-.048, .004), (-.057, -.004)], BW, .004, 2)
for i in range(n): bt.add(slat, 'gun' if i % 7 else 'steel', (0, 0, ZA + i * PITCH), R=SIDE @ np.eye(3))
for i in range(0, n, 2): [bt.add(bolt(.011, .005), 'steel', (sx * (BW / 2 - .06), .002, ZA + i * PITCH), R=np.eye(3)) for sx in (-1, 1)]
m.mark('belt', (XC, YB, 0), pitch=PITCH, z0=ZA, z1=ZD - .18, w=BW)
m.add(rbox(BW + .1, .06, ZB - ZA, .01), 'dark', (XC, YB - .11, (ZA + ZB) / 2)); [m.add(disc(.05, BW + .08, 20), 'steel', (XC, YB - .075, z), R=LX) for z in np.arange(ZA + .2, ZB, .62)]
# side beams: a thick worn lip each side, pale covers towards the path
Lb = ZB - ZA - .15; zc = ZA + .06 + Lb / 2
for sx in (-1, 1):
    x = XC + sx * (BW / 2 + .10); m.add(rail([(x, YB + .10, ZA + .05), (x, YB + .10, ZB - .2)], .16, .22, .020, 0), 'graphite'); m.add(rail([(x, YB + .225, ZA + .05), (x, YB + .225, ZB - .2)], .19, .045, .012, 0), 'steel'); m.add(rail([(x - sx * .085, YB + .06, ZA + .05), (x - sx * .085, YB + .06, ZB - .2)], .02, .12, .005, 0), 'gun'); m.bolts([(x, YB + .248, z) for z in np.arange(ZA + .3, ZB - .3, .42)], Y, .013, .006)
f = F(m, (XC - BW / 2 - .19, 0, zc), rot=(0, -90, 0)); q = -Lb / 2
for i, (w, mt) in enumerate(((1.15, 'graphite'), (1.05, 'pale'), (1.25, 'graphite'), (.95, 'graphite'), (1.35, 'pale'), (.9, 'graphite'))):
    w = min(w, Lb / 2 - q); x = q + w / 2; q += w
    f.add(prism([(-.0, .28), (.0, YB - .16), (-.05, YB - .02), (-.05, YB + .14), (-.22, YB + .14), (-.22, .28)], w - .014, .014, 3), mt, (x, 0, 0), R=SIDE); f.panel(w * .74, .24, (x, .47, .001), mat='graphite' if mt == 'pale' else ('steel' if i == 2 else 'pale'), inset=.03 if i % 2 else 0, amber=.45 if i in (0, 4) else 0)
    if i in (1, 4): f.add(prism(octo(.17, .05, .02), .014, .004), 'black', (x, YB + .06, -.045)); f.bolts([(x + a * .3, YB + .06, -.05) for a in (-1, 1)], r=.018)
    if i in (2, 5): f.add(rail([(x - .15, .72, .0), (x - .15, .72, .05), (x + .15, .72, .05), (x + .15, .72, .0)], .03, .03, .008, .02), 'steel')
for k in range(2): f.pipe([(-Lb / 2 + 1.4, YB + .03 - k * .055, .012), (-Lb / 2 + 3.6, YB + .03 - k * .055, .012)], .016, 'brass' if k else 'steel', clamps=4)
# intake hood with a rubber curtain, where the scrap comes from
H = F(m, (XC, 0, ZA + .30)); H.add(prism([(-1.3, .3), (1.3, .3), (1.3, 1.75), (.95, 2.12), (-.95, 2.12), (-1.3, 1.75)], .75, .026, 3), 'graphite', (0, 0, -.32)); H.add(skin(ring_rect(2.55, 1.35, 96, (0, .02), .42), flat, ring_rect(2.0, .86, 96, (0, -.02), .24), .14, 3, .016), 'pale', (0, 1.42, .16)); H.bolts([(x, y, .162) for x in (-1.12, 1.12) for y in (1.0, 1.4, 1.75)], r=.017)
HB = H.sub((0, 0, -.695), rot=(0, 180, 0)); HB.panel(1.30, .62, (-.42, .82, 0), mat='pale', t=.03, inset=.09, amber=.22, c=.10); HB.panel(.84, .62, (.80, .82, 0), mat='graphite', t=.02, inset=.06); HB.panel(.70, .42, (-.30, 1.66, 0), mat='graphite', t=.05, inset=.05, amber=.3, c=.08); HB.vent(.46, .30, (.78, 1.52, .0)); HB.bolts([(x, y, .0) for x in (-1.2, 1.2) for y in (.42, 1.24, 1.68)], r=.02)
HB.add(rail([(-.05, .50, .03), (-.05, .50, .10), (-.78, .50, .10), (-.78, .50, .03)], .035, .035, .009, .03), 'steel'); [HB.pipe([(1.18 - k * .07, .32, .05), (1.18 - k * .07, 1.30 + k * .05, .05), (.98 - k * .05, 1.94 + k * .05, .05), (.40, 2.06 + k * .06, .02)], .024, 'brass' if k != 1 else 'steel', .10, 5) for k in range(3)]; HB.piston((-1.12, .34, .09), (-1.02, 1.92, .07), .055)
f2 = HB.sub((-.86, 1.62, .0)); f2.add(loop_lathe([(.10, 0), (.17, 0), (.17, .05), (.14, .07), (.10, .05)], 48, .006), 'steel', R=LZ); f2.add(disc(.11, .02, 40), 'screen', (0, 0, .025), R=LZ); f2.bolts([(math.cos(a) * .15, math.sin(a) * .15, .058) for a in np.linspace(0, tau, 10, endpoint=False)], r=.009)
HP = H.sub((-1.3, 0, -.32), rot=(0, -90, 0)); HP.panel(.52, .66, (0, .80, 0), mat='pale', t=.02, inset=.05, amber=.3); HP.panel(.52, .30, (0, 1.38, 0), mat='graphite', t=.03, inset=.04); HP.bolts([(x, y, 0) for x in (-.32, .32) for y in (.40, 1.16, 1.62)], r=.015)
for i in range(13): x = -.92 + i * .153; H.add(vtube(resample([(x, 1.84, .02), (x + g.uniform(-.01, .01), 1.35, .05 + g.uniform(-.01, .02)), (x + g.uniform(-.02, .02), .90, .10 + g.uniform(-.03, .04))], .08), np.array([.075]), 8, True, .10), 'rubber')
H.add(rbox(.9, .05, .01, .002), 'amber', (0, 1.985, .165))
duct(W, [(XC + .3, 2.1, ZA - .02), (XC + .3, 2.7, ZA + .02), (XC + .9, 3.2, ZA + .5), (XC + 1.0, 3.3, ZA + 2.4), (XC + 1.0, 3.3, 8.0)], .22, bend=.5, dent=.010, bands=1.6, ties=.4, sides=28)
# far side of the belt: machinery in the dark
for z, w, h, mt in ((2.5, 1.2, 1.5, 'graphite'), (3.7, 1.4, 1.1, 'dark'), (5.2, 1.3, 1.7, 'graphite'), (6.7, 1.4, 1.25, 'pale')): b = F(m, (XC + BW / 2 + .42, 0, z), rot=(0, -90, 0)); b.add(prism(octo(w, h, .12), .4, .022, 3), mt, (0, .55 + h / 2, -.15)); b.panel(w * .68, h * .55, (0, .6 + h / 2, .05), mat='graphite' if mt != 'graphite' else 'pale', inset=.06, amber=.2); b.pipe([(-w * .3, .55 + h, -.1), (-w * .3, .9 + h, -.1), (w * .3, 1.1 + h, -.2), (w * .3, 2.9, -.2)], .04, 'brass', .14, 2)
for z in np.arange(1.5, 11.6, 1.02): m.add(plate(1.0, 5.2, .1, .06, .012), 'dark', (3.95, 1.4, z), rot=(0, -90, 0))
for k in range(6): m.add(tube([(g.uniform(3.2, 3.7), y := g.uniform(.4, 3.4), 1.3), (g.uniform(3.2, 3.7), y, 11.5)], g.choice([.04, .06, .09]), 14, 0), g.choice(['steel', 'graphite', 'brass', 'foil']))

# ================================================================ the shredder
YA, YL, RT, XP = 1.80, 1.17, .435, .172        # upper and lower drum, tooth radius, disc spacing
def disc_tooth(rt=RT, r0=.292, k=5):
    """A cutter disc: long convex backs that end in hooked points."""
    P = []; w = tau / k
    for i in range(k):
        a = i * w; [P.append((math.cos(a + d * w) * q, math.sin(a + d * w) * q)) for d, q in ((.0, r0), (.10, r0 * 1.02), (.20, r0 * 1.07), (.30, r0 * 1.15), (.40, r0 * 1.255), (.49, r0 * 1.36), (.565, rt * .985), (.60, rt), (.635, rt * .995), (.632, rt * .93), (.612, rt * .84), (.622, r0 * 1.09), (.665, r0 * 1.02), (.75, r0), (.875, r0 * .995))]
    return prism(P, .084, .010, 2)
DT = disc_tooth()
def gear(rm=.315, k=26, w=.07):
    P = []
    for i in range(k): a = i / k * tau; t = tau / k; [P.append((math.cos(a + d * t) * q, math.sin(a + d * t) * q)) for d, q in ((-.30, rm - .024), (-.15, rm + .022), (.15, rm + .022), (.30, rm - .024))]
    return prism(P, w, .004, 1)
for nme, y, sg, off in (('mv_drum_a', YA, 1, 0), ('mv_drum_b', YL, -1, .5)):
    d = W.mover(nme, (XC, y, ZD)); d.add(disc(.150, BW + .5, 40), 'gun', R=LX)
    for i in range(11 if off == 0 else 10):
        x = -XP * 5 + (i + off) * XP; d.add(DT, 'steel' if (i + int(off * 2)) % 3 else 'gun', (x, 0, 0), R=rotm(0, -90, 0) @ rotm(0, 0, i * 27) if sg > 0 else rotm(0, 90, 0) @ rotm(0, 0, i * 27 + 36)); d.add(lathe([(.14, -.042), (.178, -.042), (.186, -.03), (.186, .03), (.178, .042), (.14, .042)], 32, .004), 'brass' if i % 3 == 1 else 'gun', (x + XP / 2, 0, 0), R=LX)
        for a in np.linspace(0, tau, 3, endpoint=False): d.add(bolt(.017, .010), 'steel', (x + .041, math.cos(a) * .235, math.sin(a) * .235), R=LX)
    gr = d.sub((-BW / 2 - .315, 0, 0)); gr.add(gear(), 'brass' if sg > 0 else 'steel', R=rotm(0, 90, 0) @ rotm(0, 0, 0 if sg > 0 else 360 / 52)); gr.add(lathe([(0, -.06), (.10, -.06), (.12, -.045), (.12, .05), (.0, .05)], 36, .006), 'steel', (-.0, 0, 0), R=look(-X)); [gr.add(disc(.034, .078, 20), 'black', (0, math.cos(a) * .205, math.sin(a) * .205), R=LX) for a in np.linspace(0, tau, 6, endpoint=False)]; gr.add(hexa(.045, .03), 'steel', (-.072, 0, 0), R=rotm(0, 90, 0))
S = F(m, (XC, 0, ZD))
# the arch: chamfered hood, side cheeks, wear plates, combs that clean the teeth
for z, t, dw, mt in ((-.62, .34, 0, 'steel'), (-.30, .42, .06, 'graphite'), (.62, .60, .06, 'graphite')): S.add(skin(ring_rect(BW + .72 + dw, 2.42, 120, (0, .13), .56), flat, ring_rect(BW + .10, 1.56, 120, (0, -.12), .40), t, 4, .024), mt, (0, 1.42, z))
S.bolts([(x, y, -.625) for x, y in ((-1.02, 2.40), (1.02, 2.40), (-.55, 2.50), (.55, 2.50), (-1.18, 2.0), (1.18, 2.0), (-1.18, 1.2), (1.18, 1.2))], (0, 0, -1), .022, .014); S.add(rbox(.012, .30, .02, .002), 'black', (.02, 2.40, -.618)); S.add(rbox(.05, .26, .012, .002), 'amber', (.78, 2.42, -.625))
for x in (-.55, .42): S.add(prism(octo(.20, .16, .03), .14, .014, 3), 'graphite', (x, 2.13, -.66)); S.bolts([(x, 2.14, -.73)], (0, 0, -1), .015)
S.add(prism([(-.62, 2.62), (-.50, 2.80), (-.2, 2.94), (.7, 2.94), (.9, 2.70), (.9, 2.60), (-.62, 2.60)], BW + .7, .022, 3), 'pale', R=SIDE)
for sx in (-1, 1): S.add(prism([(-.66, .30), (.95, .30), (.95, 2.4), (.7, 2.62), (-.40, 2.62), (-.66, 2.36)], .10, .022, 3), 'graphite', (sx * (BW / 2 + .17), 0, 0), R=SIDE)
S.add(rbox(BW + .2, 1.9, .06, .01), 'dark', (0, 1.45, .60)); plating(m, -BW / 2 - .04, BW / 2 + .04, .52, 2.08, S((0, 0, .63)), S.R, seed=41, size=(.55, .75), t=(.03, .06), mats=(('graphite', .6), ('gun', .4)))
for k_, (x_, r_, mt_) in enumerate(((-BW * .30, .035, 'copper'), (-BW * .22, .022, 'steel'), (BW * .33, .05, 'gun'))): m.add(tube([S((x_, .40, .70)), S((x_, .52, .80)), S((x_, 2.02, .80)), S((x_, 2.20, .66))], r_, 14, .08), mt_, rnd=.3); [m.add(prism(octo(r_ * 2 + .05, r_ * 2 + .03, .012), .05, .005, 1), 'gun', S((x_, y_, .80)), R=S.R @ rotm(90, 0, 0), rnd=.5) for y_ in (.72, 1.30, 1.88)]
S.add(prism([(-.62, .30), (-.62, .74), (-.42, .80), (.4, .62), (.4, .30)], BW + .1, .02), 'graphite', R=SIDE)
for i in range(10): x = -XP * 4.5 + i * XP; S.add(prism([(0, 0), (.24, .05), (.26, .10), (.0, .14)], .06, .008), 'gun', (x, 2.02, .20), R=SIDE @ rotm(0, 180, 0)); S.add(prism([(0, 0), (.20, -.03), (.22, .04), (.0, .10)], .06, .008), 'gun', (x + XP / 2, .80, .22), R=SIDE @ rotm(0, 180, 0)) if i < 9 else None
# the cheek towards the path: gear window, brass cooling lines, a motor on top
P = F(m, (XC - BW / 2 - .40, 0, ZD), rot=(0, -90, 0)); P.add(skin(ring_rect(1.62, 2.34, 110, (0, -.02), .30), flat, ring_rect(.80, 1.44, 110, (.0, .015), .24), .12, 4, .016), 'pale', (0, 1.47, .02)); P.add(skin(ring_rect(.92, 1.56, 110, cut=.27), flat, ring_rect(.77, 1.41, 110, cut=.23), .05, 2, .010), 'steel', (0, 1.485, .045)); P.bolts([(sx * .70, y, .022) for sx in (-1, 1) for y in (.5, .95, 1.5, 2.05, 2.45)], r=.018)
P.add(prism([(0, .28), (0, .52), (-.06, .62), (-.06, .66), (-.16, .66), (-.16, .28)], 1.62, .014, 3), 'graphite', (0, 0, .06), R=SIDE); P.panel(.8, .15, (.2, .41, .061), mat='pale', amber=.5)
for x in (-.36, .36): P.add(rail([(x, .80, -.02), (x, 2.17, -.02)], .03, .05, .008, 0), 'gun')
for k in range(2): P.pipe([(.93 + k * .085, -2.42, -.14), (.93 + k * .085, 1.5, -.14), (.93 + k * .085, 2.1, -.14), (.72 + k * .075, 2.62, -.20), (.72 + k * .075, 3.2, -.36)], .034, 'brass', .13, 5)
P.add(lathe([(0, 0), (.13, 0), (.15, .03), (.15, .34), (.10, .40), (0, .40)], 36, .010), 'graphite', (.97, .9, -.17)); P.add(band(.158, .02, .05, 40, .005), 'brass', (.97, 1.2, -.17))
mt_ = S.sub((.0, 3.02, .15)); mt_.add(lathe([(0, -.62), (.16, -.62), (.20, -.56), (.20, .30), (.16, .36), (.09, .38), (.09, .60), (0, .60)], 44, .012), 'gun', R=LX); [mt_.add(rbox(.72, .012, .05, .003, 1), 'graphite', (-.14, math.cos(a) * .21, math.sin(a) * .21), rot=(math.degrees(a) + 90, 0, 0)) for a in np.linspace(0, tau, 22, endpoint=False)]; mt_.pipe([(-.5, .1, 0), (-.9, .16, 0), (-1.15, .05, .1), (-1.15, -.5, .2)], .045, 'brass', .12, 1)
aim(m, 'spot_drums', S(-.15, 2.28, -1.55), S(0, 1.50, -.15), energy=9, range=4.2, angle=50, color='#ffdcb4'); hd = F(m, S(-.15, 2.36, -1.62), rot=(-24, 180, 0)); hd.add(prism(octo(.52, .16, .03), .16, .014, 3), 'graphite', (0, 0, -.08)); gh = F(m, hd.p, R=hd.R, part='glow_shred'); gh.add(rbox(.44, .012, .09, .003), 'glow_lamp', (0, -.082, -.06)); m.add(rail([S(-.15, 2.40, -1.60), S(-.15, 2.62, -1.3), S(-.15, 2.70, -.5)], .06, .05, .012, .1), 'graphite')
# teeth marks: sparks fly here
m.mark('fx_bite', S(0, 1.49, -.30), kind='sparks'); m.mark('fx_dust', S(0, 1.2, -.7), kind='dust')

# ---- what rides the belt: each group is one moving part, resting on y = 0 of its own frame
def tilt(): return (g.uniform(-9, 9), g.uniform(0, 360), g.uniform(-9, 9))
def lay(p): return (g.uniform(-104, -78), g.uniform(0, 360), g.uniform(-10, 10))
for i in range(10):
    z = ZA + .1 + i * .66; q = W.mover(f'mv_scrap_{i + 1:02d}', (XC, YB, z)); x = g.uniform(-.45, .45); k = i % 5
    def T_(w, h, b, hole=False, at=(0, 0, 0), up=None, mt='steel', rg=.16, n=88): pc = torn(w, h, b, i * 13 + int(at[0] * 40) + 3, rg, .009, hole, n); R_ = rotm(0, g.uniform(0, 360), 0) @ (rotm(-90 + g.uniform(-8, 8), 0, 0) if up is None else rotm(*up)); v = pc.V @ R_.T; q.add(pc, mt, (at[0], at[1] - v[:, 1].min(), at[2]), R=R_)
    if k == 0: T_(1.08, .74, .95, True, (x, 0, 0), mt='pale' if i else 'steel'); T_(.34, .26, .5, at=(x + (.55 if x < 0 else -.55), 0, .12), mt='gun', n=56)
    elif k == 1: rr = .235; q.add(loop_lathe([(rr - .035, -.10), (rr, -.10), (rr + .03, -.085), (rr + .03, -.06), (rr, -.05), (rr, .06), (rr + .03, .07), (rr + .03, .095), (rr - .035, .10)], 56, .006), 'steel', (x, rr + .03, 0), R=rotm(0, g.uniform(0, 180), 0) @ rotm(90, 0, 0)); T_(.46, .34, .8, at=(x + (.46 if x < 0 else -.46), 0, -.06), n=64); T_(.26, .22, .2, at=(x, 0, .24), mt='gun', n=48)
    elif k == 2: T_(.98, .66, .75, False, (x, 0, 0), mt='steel'); T_(.30, .42, 1.1, at=(x * .2 + .1, .05, -.2), mt='pale', n=56)
    elif k == 3: T_(.80, .84, 1.25, True, (x, 0, 0), mt='pale'); T_(.40, .28, .3, at=(-x * 1.1, 0, .14), mt='steel', n=56)
    else: T_(.5, .4, .4, at=(x, 0, .05), mt='gun', n=64); T_(.36, .30, 1.0, at=(x - .3 if x > 0 else x + .4, 0, -.1), mt='steel', n=56); q.add(crumple(rbox(.16, .10, .30, .01), .02, 9, i), 'gun', (x * .3, .05, .22), rot=(0, 40, 8))

# ================================================================ racks of pressed cubes, port side
R0 = F(m, (-.64 - .725 - .15, 0, 5.65), rot=(0, 90, 0)); LR = 7.7; cs = .64        # +x towards the bow
for x, w, mt in ((-3.1, 1.4, 'pale'), (-1.55, 1.5, 'graphite'), (.05, 1.5, 'pale'), (1.6, 1.4, 'graphite'), (3.1, 1.4, 'pale')):
    R0.add(prism([(.0, .28), (.0, .62), (-.06, .72), (-.30, .72), (-.30, .28)], w - .02, .014, 3), mt, (x, 0, 0), R=SIDE); R0.panel(w * .66, .22, (x, .46, .001), mat='graphite' if mt == 'pale' else 'pale', amber=.45 if x > 2 or x == .05 else 0, inset=.03)
for y in (.84, 1.62): 
    R0.add(rail([(-LR / 2, y, -.05), (LR / 2, y, -.05)], .10, .13, .016, 0), 'steel'); R0.add(rail([(-LR / 2, y, -.70), (LR / 2, y, -.70)], .10, .13, .016, 0), 'graphite'); [R0.add(rail([(x, y + .02, -.02), (x, y + .02, -.74)], .07, .06, .010, 0), 'graphite') for x in np.arange(-LR / 2 + .2, LR / 2, .37)]; [R0.add(rbox(.02, .11, .004, .001, 1), 'amber', (x, y, .003)) for x in (-2.7, .5, 2.2)]
R0.add(rail([(-LR / 2, 2.42, -.10), (LR / 2, 2.42, -.10)], .16, .16, .018, 0), 'graphite')
for i in range(6):      # posts: chamfered, with a brass ram beside each second one
    x = -LR / 2 + i * LR / 5; R0.add(prism([(-.09, .28), (.09, .28), (.09, 2.35), (.03, 2.55), (.03, 2.9), (-.09, 2.9)], .22, .018, 3), 'pale' if i % 2 else 'graphite', (x, 0, .0), scale=(1 if i < 3 else -1, 1, 1)); R0.add(rail([(x, .84, -.78), (x, 2.9, -.78)], .12, .12, .014, 0), 'graphite'); (flank(R0, x + (.091 if i == 5 else -.091), 1 if i == 5 else -1, .30, 2.5, -.10, .10, 'graphite', lines=False) if i in (0, 5) else None); R0.panel(.11, .55, (x, 1.3, .111), mat='graphite' if i % 2 else 'pale', t=.010, br=.006); R0.bolts([(x, v, .111) for v in (.42, .84, 1.62, 2.2)], r=.015)
    if i % 2 == 0 and i < 5: R0.piston((x + .17, .30, .0), (x + .17, .80, .0), .04, rod='brass'); R0.pipe([(x + .3, .765, -.01), (x + 1.2, .765, -.01)], .026, 'brass', clamps=2)
R0.add(rbox(LR + .3, 3.2, .06, .01), 'dark', (0, 1.5, -.95)); R0.add(prism([(.05, 2.62), (.10, 2.74), (.02, 3.05), (-.6, 3.05), (-.6, 2.62)], LR + .1, .018, 3), 'graphite', R=SIDE); [R0.panel(1.1, .18, (x, 2.84, .068), rot=(-10, 0, 0), mat='pale' if i % 2 else 'graphite', amber=.5 if i == 1 else 0) for i, x in enumerate((-2.8, -1.2, .6, 2.4))]
k = 0
for y in (.84 + .08, 1.62 + .08):
    x = -LR / 2 + .50
    while x < LR / 2 - .4:
        s = cs * g.uniform(.93, 1.05); k += 1
        if not (k in (6, 15)): scrap_cube(R0, s, 100 + k * 7, (x, y + s * .50, -.40 + g.uniform(-.03, .03)), (0, g.uniform(-6, 6), 0))
        x += cs + g.uniform(.05, .10); x += .12 if any(abs(x - (-LR / 2 + i * LR / 5)) < .40 for i in range(1, 5)) else 0
aim(m, 'spot_cubes', R0(1.4, 2.60, 1.05), R0(.9, 1.2, -.2), energy=3.4, range=5, angle=62, color='#ffe0bc'); aim(m, 'spot_cubes2', R0(-2.0, 2.60, .95), R0(-1.9, 1.2, -.3), energy=3.5, range=4, angle=56, color='#ffd6a4'); ql = F(m, R0(0, 2.60, .02), R=R0.R, part='glow_rack'); [ql.add(rbox(.6, .012, .04, .004), 'glow_lamp', (x, 0, 0)) for x in (-1.9, 1.4)]

# ================================================================ the press's own pump set, between the racks and the press
P = F(m, r.at(s_(10.42), -(r.w / 2 + .15)), rot=(0, r.yaw(s_(10.42)) + 90, 0)); P.add(prism([(.0, .02), (.0, .60), (-.07, .71), (-.86, .71), (-.86, .02)], 1.36, .018, 3), 'pale', R=SIDE); P.panel(.70, .36, (.26, .34, .001), mat='graphite', inset=.05, amber=.4); P.vent(.36, .34, (-.40, .34, .001)); P.add(rbox(1.24, .03, .62, .006), 'steel', (0, .722, -.42))
for x, rr, h, mt in ((.44, .155, 1.50, 'graphite'), (.08, .155, 1.50, 'steel')):      # two pressure bottles, strapped to the frame
    P.add(lathe([(0, .74), (rr * .55, .75), (rr * .9, .80), (rr, .90), (rr, h + .42), (rr * .9, h + .54), (rr * .5, h + .61), (.045, h + .63), (.045, h + .70), (0, h + .70)], 56, .010), mt, (x, 0, -.44))
    for y in (1.02, 1.72): P.add(lathe([(rr + .001, y - .035), (rr + .014, y - .030), (rr + .014, y + .030), (rr + .001, y + .035)], 56, .003), 'brass', (x, 0, -.44)); P.add(rail([(x, y, -.44 - rr), (x, y, -.86)], .06, .05, .010, 0), 'graphite')
    P.add(hexa(.062, .06, .008), 'brass', (x, h + .72, -.44), rot=(90, 0, 0)); P.pipe([(x, h + .74, -.44), (x, 2.62 - (x < .3) * .10, -.44), (-1.05, 2.62 - (x < .3) * .10, -.52)], .026, 'brass' if x < .3 else 'steel', .10, 2)
mt_ = P.sub((-.40, .93, -.36)); barrel(mt_, .165, .40, 'graphite'); [mt_.add(lathe([(.166, x), (.186, x + .004), (.186, x + .012), (.166, x + .016)], 48, .002), 'gun', R=LX) for x in np.linspace(-.13, .12, 9)]; mt_.pipe([(.0, .15, 0), (.0, .46, 0), (.20, .56, -.08), (.34, .56, -.08)], .030, 'brass', .08); mt_.add(prism([(-.17, -.20), (.17, -.20), (.10, -.10), (-.10, -.10)], .30, .010), 'pale', rot=(0, 90, 0))
gd = P.sub((-.40, 1.56, -.16)); gd.add(prism(octo(.40, .36, .06), .10, .012, 3), 'pale', (0, 0, -.06)); gauge(gd.sub((0, .02, .03)), .115, 'mv_pack_needle'); gd.add(rail([(0, -.18, -.08), (0, -.44, -.14)], .07, .05, .010, 0), 'graphite'); gd.add(rail([(0, .10, -.10), (0, .10, -.66)], .07, .07, .010, 0), 'graphite')
P.add(rbox(1.60, 3.2, .06, .01), 'dark', (0, 1.5, -.94)); [P.panel(.62, .84, (x, 1.62, -.905), mat='graphite', inset=.05, amber=.3 if x > 0 else 0) for x in (-.36, .36)]; P.add(prism([(-.04, 2.36), (.02, 2.48), (-.04, 2.95), (-.86, 2.95), (-.86, 2.36)], 1.36, .018, 3), 'graphite', R=SIDE); P.panel(.80, .22, (.12, 2.70, -.010), rot=(-6, 0, 0), mat='pale', inset=.03, amber=.5)
for x, z, rr, mt in ((.655, -.22, .030, 'brass'), (.66, -.33, .022, 'steel'), (.655, -.43, .026, 'brass')): P.pipe([(x, .02, z), (x, 2.38, z)], rr, mt, clamps=3)
P.add(prism([(-.03, .02), (.03, .02), (.03, 2.95), (-.03, 2.95)], .84, .012, 3), 'graphite', (.755, 0, -.50)); P.panel(.44, .80, (.722, 1.55, -.60), rot=(0, -90, 0), mat='pale', inset=.03)
aim(m, 'spot_pack', P(-.30, 2.30, .34), P(.06, 1.15, -.46), energy=4.2, range=3, angle=60, color='#ffdcb4'); ql = F(m, P(0, 2.345, -.22), R=P.R, part='glow_pack'); ql.add(rbox(.70, .012, .04, .004), 'glow_lamp')

# ================================================================ the press, port side
K = F(m, r.at(s_(12.3), -(r.w / 2 + .10)), rot=(0, r.yaw(s_(12.3)) + 90, 0)); K.add(prism([(.0, .02), (.0, .56), (-.08, .68), (-1.3, .68), (-1.3, .02)], 2.1, .020, 3), 'graphite', R=SIDE); K.panel(1.1, .34, (-.2, .33, .001), mat='pale', inset=.05, amber=.35); K.vent(.42, .30, (.72, .33, .001)); K.add(prism(octo(1.02, .92, .06), .06, .012), 'steel', (0, .71, -.66), rot=(-90, 0, 0))
for sx in (-1, 1):
    for z in (-.14, -1.16): K.add(disc(.062, 2.2, 28), 'steel', (sx * .66, 1.76, z)); K.add(hexa(.105, .10, .010), 'brass', (sx * .66, .74, z), rot=(90, 0, 0)); K.add(hexa(.105, .09, .010), 'brass', (sx * .66, 2.30, z), rot=(90, 0, 0)); K.add(lathe([(.062, 0), (.095, 0), (.095, .10), (.062, .12)], 28, .006), 'graphite', (sx * .66, .79, z))
    K.add(prism([(-.10, .5), (.10, .5), (.10, 2.9), (-.10, 2.9)], 1.25, .022, 3), 'graphite', (sx * .96, 0, -.64)); K.panel(.13, 1.0, (sx * .96, 1.5, -.013), mat='pale', amber=.25); flank(K, sx * 1.061, sx, .52, 2.85, -1.22, -.05, 'pale' if sx < 0 else 'graphite')
K.add(prism([(.02, 2.34), (.06, 2.46), (.02, 2.86), (-.12, 3.02), (-1.32, 3.02), (-1.32, 2.34)], 1.86, .024, 3), 'pale', R=SIDE); K.panel(1.1, .28, (-.12, 2.66, .046), rot=(-6, 0, 0), mat='graphite', inset=.05); K.add(rbox(.05, .28, .008, .002), 'amber', (.62, 2.66, .05), rot=(-6, 0, 0)); [K.add(lathe([(0, 0), (.12, 0), (.14, .03), (.14, .24), (0, .24)], 36, .010), 'gun', (x, 2.12, -.66)) for x in (-.24, .24)]
rm = K.mover('mv_press', (0, 1.72, -.66)); rm.add(prism(octo(1.12, .98, .08), .15, .020, 3), 'graphite', (0, .075, 0), rot=(-90, 0, 0)); rm.add(prism(octo(.92, .80, .06), .05, .012), 'steel', (0, -.01, 0), rot=(-90, 0, 0)); [rm.add(disc(.070, .95, 28), 'steel', (x, .62, 0)) for x in (-.24, .24)]; [rm.add(rbox(.05, .10, .8, .012), 'gun', (x, .19, 0)) for x in (-.44, 0, .44)]; [rm.add(lathe([(.064, -.03), (.10, -.03), (.10, .14), (.064, .14)], 28, .006), 'brass', (sx * .66, .06, z)) for sx in (-1, 1) for z in (-.50, .52)]; [rm.add(rbox(.12, .08, .12, .014), 'graphite', (sx * .60, .08, z)) for sx in (-1, 1) for z in (-.47, .47)]; rm.add(rbox(.6, .03, .006, .002), 'amber', (0, .08, .495))
pc = K.mover('mv_press_cube', (0, .74, -.66)); scrap_cube(pc, .66, 911, (0, .33, 0)); K.add(rbox(2.1, 3.2, .06, .01), 'dark', (0, 1.5, -1.42)); m.mark('press', rm.p, top=0.0, bottom=-.34); aim(m, 'spot_press', K(.35, 2.38, .55), K(0, 1.1, -.5), energy=3.6, range=3, angle=52, color='#ffd6a6')
K.pipe([(.24, 3.0, -.66), (.24, 3.3, -.66), (1.1, 3.4, -.5)], .06, 'brass', .16); K.pipe([(-.24, 3.0, -.66), (-.24, 3.25, -.66), (-1.1, 3.35, -.5)], .06, 'steel', .16)

# ---- bins of what the drums made, starboard
for i, (z, mt) in enumerate(((12.75, 'steel'), (14.05, 'copper'), (15.35, 'gun'))):
    b = F(m, r.at(s_(z), r.w / 2 + .10), rot=(0, r.yaw(s_(z)) - 90, 0)); b.add(prism([(.0, .02), (.0, .62), (.07, .92), (-.02, .95), (-.10, .66), (-.10, .02)], 1.24, .014, 3), 'pale' if i != 1 else 'graphite', R=SIDE); [b.add(prism([(.0, .02), (.05, .90), (-1.0, 1.2), (-1.0, .02)], .07, .014), 'graphite', (sx * .60, 0, 0), R=SIDE) for sx in (-1, 1)]; b.panel(.76, .34, (0, .36, .001), mat='graphite' if i != 1 else 'pale', amber=.5 if i == 1 else 0, inset=.05); b.add(rail([(-.52, .97, .02), (.52, .97, .02)], .05, .05, .012), 'steel')
    def mound(u, v): return np.stack([u, .78 + .34 * np.exp(-(u * u / .16 + (v + .1) ** 2 / .12)), -v - .5], -1)
    b.add(crumple(skin(ring_rect(1.12, .86, 60), mound, None, .02, 12), .035, 11, i), 'gun')
    for _ in range(84): u, v = g.uniform(-.5, .5), g.uniform(-.40, .40); p = mound(np.float64(u), np.float64(v)); a = g.uniform(0, tau, 3); L_ = g.uniform(.05, .11); t = np.linspace(0, 1, 6); b.add(Piece(*(lambda V, T: (V, oriented(V, T)))(*(lambda c, d: (np.vstack([c, c + d, c + d + [0, .004, 0], c + [0, .004, 0]]), np.vstack([np.vstack([[k * 6 + j, k * 6 + j + 1, ((k + 1) % 4) * 6 + j + 1], [k * 6 + j, ((k + 1) % 4) * 6 + j + 1, ((k + 1) % 4) * 6 + j]]) for k in range(4) for j in range(5)])))(np.stack([np.cos(t * 3.2) * L_ * .4, np.sin(t * 3.2) * L_ * .4, t * L_ * .8], 1), np.array([0, 0, .022])))), mt if g.random() < .8 else 'steel', p + [0, .02, 0], rot=tuple(np.degrees(a)), wear=1)
    b.add(prism([(-.1, 1.50), (.10, 1.58), (.10, 1.80), (-.2, 2.2), (-1.0, 2.2), (-1.0, 1.50)], 1.0, .018, 3), 'graphite', R=SIDE); b.panel(.6, .16, (0, 1.69, .101), mat='pale' if i % 2 == 0 else 'steel', amber=.5 if i == 2 else 0); b.add(rbox(.62, .06, .5, .01), 'black', (0, 1.50, -.45)); b.pipe([(.3, 2.2, -.5), (.3, 2.9, -.5)], .07, 'steel', clamps=1); b.add(rbox(1.3, 3, .06, .01), 'dark', (0, 1.5, -1.05))
aim(m, 'spot_bins', r.at(s_(14.0), .2, 2.7), r.at(s_(14.05), 1.4, .9), energy=5.0, range=3.6, angle=60, color='#ffd9ae')
window_bay(m, r, 18.2, 1, 2.5, .43, 1.6)

# ---- lamps and markers
r.lamps([(1, s_(3.2)), (1, s_(6.1)), (-1, s_(1.3)), (-1, s_(10.2)), (1, s_(16.55))]); m.mark('probe_a', (.4, 1.8, 6), size=[8, 5, 12]); m.mark('probe_b', (.2, 1.8, 16.8), size=[6, 5, 11]); m.mark('snd_shred', S(0, 1.5, -.2), cue='hum_shredder', db=1, range=17); m.mark('snd_belt', (XC, YB, 4), cue='hum_crawler_bay', db=-9, range=7)
m.mark('use_belt', r.at(s_(5.4), .32), (0, -90, 0)); m.mark('view_belt', (-.62, 1.66, 5.7), (-13, 212, 0)); hand(m, 'hand_belt', (XC - BW / 2 - .10, YB + .262, 5.7), (.35, 0, .94), (0, 1, 0))
m.mark('weld_a', K(.62, 1.1, -.02), euler(K.R)); m.mark('weld_b', R0(-2.2, .84, .02), euler(R0.R)); m.mark('perch_01', r.at(s_(20.4), -1.15, 1.04)); 
ways(m, 'a', [r.at(s_(z), x, .02) for z, x in ((.4, .45), (2.0, -.45), (4.4, -.5), (6.9, -.5), (9.3, -.45), (11.6, .45), (14, .5), (16.8, .45), (19.2, .5), (21.6, .45))], links={2: ['way_b1']}); ways(m, 'b', [R0(1.2, .6, .02), R0(1.2, 1.55, .13), R0(-1.6, 2.42, .0), R0(-3.4, 2.42, .0)], 'wall', R0.R[:, 2], links={0: ['way_a3']}); chunk(m); m.save()
