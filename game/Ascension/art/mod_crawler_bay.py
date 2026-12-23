"""The crawler bay: chamfered alcoves where the ship's spider-like helpers fold themselves up to charge, two docks in the ceiling,
a wall of spare legs and a carousel of tools."""
from kit import *; from dress import *; from parts_starboard import *
m = Mod('crawler_bay', 14, 63); g = m.rng; r = Route(m, [(0, 0), (0, .7), (-.30, 2.9), (-.42, 5.6), (.10, 8.6), (.38, 11.0), (.05, 13.3), (0, 14)]); s_ = r.z_to_s; W = F(m)
def on(z, side, x=.06): q = s_(z); return F(m, r.at(q, side * (r.w / 2 + x)), rot=(0, r.yaw(q) + (-90 if side > 0 else 90), 0))
for sd, a, b in ((-1, 1.85, 6.75), (1, 3.35, 5.55), (1, 8.15, 10.35), (-1, 9.4, 12.6), (1, 11.0, 12.7)): r.keepout(sd, s_(a), s_(b))
r.floor(); r.skirt(-1); r.skirt(1); r.wall(-1); r.wall(1); r.frames(4.1, .9); r.overhead(n=8); seal(m, 14); bulkhead(m, 14)

def brass_bend(f, x, y0, y1, z, dx, rr=.030, mat='brass'): f.pipe([(x, y0, z), (x, y1 - .1, z), (x + dx, y1, z), (x + dx, y1 + .5, z)], rr, mat, .10, 3)
WAY = []
def alcove(n, z, side, mat='graphite', frame='steel', tray_y=.96):
    """One dock. +z faces the path; the robot sits on the tray, looking out."""
    f = on(z, side, .10); w, h = 1.24, .84; yc = tray_y + h / 2
    # mouth: a heavy frame with cut upper corners, then a slimmer worn trim, corner braces
    f.add(skin(ring_rect(2.12, 1.62, 96, (0, .10), .50), flat, ring_rect(w, h, 96, (0, .02), .30), .30, 4, .022), mat, (0, yc, .03)); f.add(skin(ring_rect(w + .20, h + .18, 96, (0, .02), .34), flat, ring_rect(w - .04, h - .04, 96, (0, .02), .29), .07, 2, .012), frame, (0, yc, .062)); f.add(skin(ring_rect(w + .02, h + .02, 96, (0, .02), .30), flat, ring_rect(w - .10, h - .10, 96, (0, .02), .27), .06, 1, .010), 'graphite', (0, yc, -.10))
    for sx in (-1, 1):
        f.add(prism([(0, 0), (.30, 0), (.10, .20), (0, .20)], .07, .012, 3), 'pale' if n % 2 else 'steel', (sx * 1.02, yc + .62, .055), scale=(-sx, 1, 1)); f.bolts([(sx * .94, yc + .68, .092), (sx * .82, yc + .66, .092)], r=.013); f.bolts([(sx * .90, v, .034) for v in (yc - .50, yc - .2, yc + .18)], r=.017)
        f.add(rail([(sx * .60, tray_y + .04, -.02), (sx * .60, tray_y + .42, -.02), (sx * .51, tray_y + .62, -.02)], .05, .12, .012, .05), 'steel'); f.add(rail([(sx * .58, tray_y + .10, -.32), (sx * .58, tray_y + .48, -.32), (sx * .44, tray_y + .72, -.32)], .06, .10, .014, .06), 'graphite'); f.panel(.12, .34, (sx * .985, yc - .26, .032), mat='pale' if n % 2 == 0 else 'graphite', t=.012, amber=.4 if sx > 0 else 0)
    # tray: thick, shaped lip, rubber runners, toe clips
    f.add(prism([(.10, -.05), (.10, .0), (.05, .035), (-.92, .035), (-.92, -.11), (.0, -.11)], w - .06, .012, 3), 'pale', (0, tray_y - .035, 0), R=SIDE); f.panel(.62, .045, (-.16, tray_y - .062, .096), mat='steel', t=.008, br=.005); f.add(rbox(.022, .042, .006, .001, 1), 'amber', (.42, tray_y - .06, .102))
    for x in (-.33, .33): f.add(rail([(x, tray_y + .004, -.06), (x, tray_y + .004, -.80)], .10, .014, .005, 0), 'rubber')
    for sx in (-1, 1): f.add(rail([(sx * .47, tray_y, -.06), (sx * .47, tray_y + .07, -.06), (sx * .40, tray_y + .10, -.06)], .06, .026, .008, .03), 'brass'); f.add(disc(.02, .08, 18), 'steel', (sx * .47, tray_y + .012, -.06), R=LZ)
    f.add(prism(octo(.34, .14, .03), .22, .014, 3), 'brass' if n == 1 else 'graphite', (.36, tray_y + .07, -.72)); f.add(rbox(.24, .02, .14, .004), 'steel', (.36, tray_y + .145, -.72))
    # behind: pipes, a control box, a dark back
    f.add(rbox(2.2, 1.9, .06, .01), 'dark', (0, yc, -.98)); f.add(rbox(2.2, .06, 1.0, .01), 'dark', (0, tray_y + h + .16, -.50)); [f.add(rbox(.06, 1.7, 1.0, .01), 'dark', (sx * .98, yc, -.52)) for sx in (-1, 1)]
    brass_bend(f, .52, tray_y, tray_y + .50, -.84, -.12); brass_bend(f, .43, tray_y, tray_y + .42, -.84, -.12, .024, 'steel'); brass_bend(f, -.52, tray_y, tray_y + .40, -.84, .10, .026)
    f.panel(.52, .40, (-.18, tray_y + .42, -.94), mat='graphite', t=.10, inset=.05); f.vent(.40, .12, (-.18, tray_y + .14, -.94), n=3); [f.add(hose([(-.34 + k * .05, tray_y + .22, -.84), (-.42 + k * .04, tray_y + .10, -.70), (-.30 + k * .05, tray_y + .03, -.60)], .011, .011, .14, .06), 'rubber') for k in range(3)]
    # charging head: twin brass contacts on a carriage that comes down onto the robot's back
    f.add(rail([(-.30, tray_y + h - .02, -.42), (.30, tray_y + h - .02, -.42)], .14, .09, .014, 0), 'graphite'); [f.add(lathe([(0, 0), (.05, 0), (.05, .13), (0, .13)], 24, .004), 'gun', (x, tray_y + h - .14, -.42)) for x in (-.12, .12)]
    c = f.mover(f'mv_charge_{n}', (0, tray_y + .585, -.40)); c.add(prism(octo(.42, .11, .025), .14, .014, 3), 'steel', (0, .06, 0)); c.panel(.22, .06, (0, .06, .07), mat='pale', t=.008, amber=.6, br=.005)
    for x in (-.12, .12): c.add(lathe([(.0, .10), (.028, .10), (.028, .36), (0, .36)], 22, .003), 'steel', (x, 0, 0)); c.add(prism(octo(.13, .06, .015), .13, .008), 'brass', (x, .005, 0)); c.add(lathe([(0, -.13), (.018, -.13), (.026, -.11), (.026, -.07), (.038, -.06), (.038, -.02), (0, -.02)], 24, .003), 'brass', (x, 0, 0)); c.add(coil(.032, .005, 3, .017, 6, 14), 'steel', (x, -.065, 0))
    c.add(hose([(.18, .08, -.02), (.32, .16, -.06), (.36, .34, -.12)], .014, .012, .14, .08), 'rubber'); m.mark(f'charge_{n}', c(0, -.13, 0), travel=.135)
    # housing under the tray
    f.add(prism([(.0, .30), (.0, tray_y - .22), (-.06, tray_y - .15), (-.60, tray_y - .15), (-.60, .30)], 1.02, .016, 3), 'graphite', (-.53, 0, 0), R=SIDE); f.add(prism([(.02, .30), (.02, tray_y - .22), (-.05, tray_y - .15), (-.60, tray_y - .15), (-.60, .30)], 1.02, .016, 3), 'pale' if n % 2 else 'graphite', (.53, 0, 0), R=SIDE); f.panel(.72, .30, (-.53, .52, .001), mat='graphite' if n % 2 else 'pale', inset=.04, amber=.35); f.panel(.70, .30, (.53, .52, .021), mat='graphite', t=.014, inset=.05)
    f.add(rail([(-.16, tray_y - .20, .0), (-.16, tray_y - .20, .07), (.16, tray_y - .20, .07), (.16, tray_y - .20, .0)], .05, .05, .014, .03), 'steel'); f.add(rbox(.26, .05, .02, .006), 'rubber', (0, tray_y - .20, .095))
    # hood over the mouth with its lamp
    f.add(prism([(.10, tray_y + h + .20), (.18, tray_y + h + .30), (.14, tray_y + h + .72), (-.06, tray_y + h + .92), (-.70, tray_y + h + .92), (-.70, tray_y + h + .20)], 2.12, .020, 3), 'pale' if n in (1, 4) else 'graphite', R=SIDE); f.panel(.98, .28, (-.38, tray_y + h + .52, .162), rot=(-5, 0, 0), mat='graphite' if n in (1, 4) else 'pale', inset=.05); f.panel(.62, .28, (.60, tray_y + h + .52, .162), rot=(-5, 0, 0), mat='graphite', amber=.5); f.add(rbox(.045, .36, .006, .002, 1), 'amber', (.13, tray_y + h + .51, .168), rot=(-5, 0, 0))
    q = F(m, f(0, tray_y + h - .035, .0), R=f.R, part=f'glow_dock_{n}'); q.add(rbox(.70, .012, .03, .004), 'glow_lamp'); f.add(rbox(.78, .04, .07, .008), 'graphite', (0, tray_y + h - .01, .0)); aim(m, f'spot_dock_{n}', f(.10, tray_y + h - .05, .20), f(0, tray_y + .10, -.30), energy=2.4, range=2.4, angle=66, color='#ffdcb2', fog=.3)
    m.mark(f'perch_{n:02d}', f(0, tray_y + .012, -.36), euler(f.R @ rotm(0, 180, 0)), alcove=n)
    k = len(WAY); fl, fr, ed = f(.30, .02, .38), f(.62, .55, .06), f(.10, tray_y + .012, .02); WAY.append((n, fl, fr, ed, f.R[:, 2]))
alcove(1, 2.95, -1); alcove(2, 5.42, -1, 'graphite', 'graphite'); alcove(3, 4.45, 1, 'graphite', 'steel'); alcove(4, 9.25, 1, 'graphite', 'steel')
for z, sd in ((1.78, -1), (4.18, -1), (6.68, -1), (3.28, 1), (5.62, 1), (8.08, 1), (10.42, 1)):     # posts between
    f = on(z, sd, .04); f.add(prism([(-.10, .30), (.10, .30), (.10, 2.2), (.05, 2.4), (.05, 3.0), (-.10, 3.0)], .5, .022, 3), g.choice(['pale', 'graphite']), (0, 0, -.22)); f.panel(.13, .7, (0, 1.35, .031), mat='graphite', amber=.4, t=.012); f.bolts([(0, v, .031) for v in (.5, .75, 1.95)], r=.014); [flank(f, sx * .101, sx, .33, 2.35, -.44, .0, g.choice(['pale', 'graphite']), lines=False) for sx in (-1, 1)]

# ---- two docks in the ceiling
for i, z in enumerate((7.3, 11.6)):
    q = r.at(s_(z), .05); T = F(m, q, rot=(0, r.yaw(s_(z)), 0)); T.add(lathe([(0, 2.86), (.20, 2.86), (.24, 2.90), (.24, 3.02), (.34, 3.06), (.36, 3.12), (.36, 3.34), (.30, 3.40), (0, 3.40)], 52, .012), 'graphite'); T.add(lathe([(.242, 2.93), (.268, 2.94), (.268, 2.985), (.242, 3.0)], 52, .004), 'brass'); T.add(lathe([(0, 2.66), (.40, 2.66), (.43, 2.69), (.43, 2.73), (.36, 2.77), (.15, 2.80), (0, 2.80)], 56, .010), 'steel'); T.add(lathe([(0, 2.78), (.11, 2.78), (.11, 2.88), (0, 2.88)], 36, .005), 'brass')
    for a in range(3): h = T.sub(rot=(0, a * 120 + 30, 0)); h.add(rail([(0, 2.72, .40), (0, 2.66, .50), (0, 2.50, .52), (0, 2.42, .44)], .07, .05, .014, .06), 'pale'); h.add(disc(.035, .10, 24), 'brass', (0, 2.70, .43), R=LX)
    for a in range(8): h = T.sub(rot=(0, a * 45, 0)); h.add(bolt(.016, .012), 'steel', (0, 3.055, .30), R=look([0, -1, .2])); h.add(rail([(0, 3.05, .355), (0, 3.36, .355)], .03, .05, .008, 0), 'steel')
    for a in (40, 100, 160): h = T.sub(rot=(0, a, 0)); h.add(hose([(0, 3.0, .24), (0, 2.92, .44), (.06, 3.1, .60), (.1, 3.5, .56)], .018, .015, .14, .1), 'rubber')
    qg = F(m, T(0, 2.655, 0), R=T.R, part=f'glow_ceil_{i + 1}'); qg.add(loop_lathe([(.30, -.004), (.335, -.004), (.335, .004), (.30, .004)], 56, .001), 'glow_amber'); m.mark(f'perch_{i + 7:02d}', T(0, 2.655, 0), euler(T.R @ rotm(180, 0, 0)), kind='ceiling'); aim(m, f'spot_ceil_{i + 1}', T(.55, 2.98, -.75), T(0, 2.45, 0), energy=1.6, range=2, angle=44, color='#ffd9ac') if i == 0 else None
# floor garages, under a lifted skirt
for n, z, sd in ((5, 7.55, -1), (6, 1.55, 1)):
    f = on(z, sd, .30); f.add(prism(octo(1.0, .05, .01), .8, .008), 'deck_rib', (0, .0, -.28), rot=(0, 0, 0)); m.mark(f'perch_{n:02d}', f(0, .03, -.05), euler(f.R @ rotm(0, 180, 0)))

# ---- spare back shells, hung over the low lockers: port side
V = on(8.0, -1, .16); V.add(rbox(2.20, 1.95, .06, .01), 'dark', (0, 1.95, -.66)); [V.add(prism([(-.07, .95), (.07, .95), (.07, 2.90), (-.07, 2.90)], .46, .018, 3), 'graphite', (sx * 1.08, 0, -.42)) for sx in (-1, 1)]; [V.panel(.09, .62, (sx * 1.08, 1.62, -.188), mat='pale', t=.010, amber=.4 if sx > 0 else 0, br=.005) for sx in (-1, 1)]
V.add(prism([(-.10, 2.34), (-.04, 2.46), (-.10, 2.92), (-.62, 2.92), (-.62, 2.34)], 2.02, .018, 3), 'pale', R=SIDE); V.panel(.92, .24, (-.42, 2.66, -.072), rot=(-6, 0, 0), mat='graphite', inset=.04); V.panel(.70, .24, (.52, 2.66, -.072), rot=(-6, 0, 0), mat='graphite', amber=.5)
for j, y in enumerate((1.38, 1.99)):
    V.add(rail([(-1.02, y - .02, -.58), (1.02, y - .02, -.58)], .07, .05, .010, 0), 'steel')
    for i in range(4):
        x = -.75 + i * .50
        V.add(rail([(x, y, -.58), (x, y, -.44)], .05, .05, .008, 0), 'graphite')
        if j == 0 and i < 3: continue          # the lockers stand in front of these
        q = V.sub((x, y, -.42), rot=(-10 + g.uniform(-3, 3), g.uniform(-5, 5), g.uniform(-12, 12))); q.add(lathe([(.214, -.015), (.226, -.010), (.226, .02), (.212, .075), (.165, .125), (.095, .150), (.040, .155), (.040, .140), (.09, .134), (.155, .110), (.198, .068), (.212, .02)], 56, .004), 'pale', R=LZ); q.add(lathe([(.228, -.018), (.238, -.014), (.238, .010), (.228, .014)], 56, .003), 'graphite', R=LZ); q.add(lathe([(0, .12), (.038, .12), (.038, .165), (.026, .172), (0, .172)], 28, .003), 'brass' if (i + j) % 3 == 0 else 'steel', R=LZ)
        for a in range(6): t = math.radians(a * 60 + 20); q.add(bolt(.009, .006), 'steel', (math.cos(t) * .188, math.sin(t) * .188, .100), R=look([math.cos(t) * .75, math.sin(t) * .75, .7]))
        if (i + 2 * j) % 3 == 1: q.add(rbox(.030, .075, .004, .001, 1), 'amber', (.0, .118, .143), rot=(-28, 0, 0))
aim(m, 'spot_shells', V(.25, 2.32, .30), V(-.05, 1.55, -.55), energy=3.6, range=3, angle=66, color='#ffdcb4'); ql = F(m, V(0, 2.328, -.28), R=V.R, part='glow_shells'); ql.add(rbox(1.3, .012, .03, .004), 'glow_lamp')

# ---- spare legs, hung in a row, and a bench of tool heads: port side
K = on(11.0, -1, .28); K.add(rbox(3.2, 3.0, .08, .01), 'dark', (0, 1.5, -.66)); 
def leg(f, k=1.0, bend=0):
    """A crawler's leg off the machine: hip, thigh, shin and claw, hanging."""
    f.add(lathe([(0, -.045), (.040, -.045), (.045, -.03), (.045, .03), (.040, .045), (0, .045)], 26, .004), 'graphite', R=LX); [f.add(pinned(.036, .010, 24, b=.001), 'steel', (s * .045, 0, 0), R=look(X * s)) for s in (-1, 1)]
    p = f; prof = ((.175, .044, .036), (.215, .036, .018))
    for i, (L, w0, w1) in enumerate(prof):
        p = p.sub(rot=((10 + bend) if i == 0 else -(26 + bend), 0, 0)); O = [(-w0, -.01), (-w0 * .9, -L * .35), (-w1, -L * .92), (w1 * .7, -L * .96), (w0 * .8, -L * .5), (w0 * .8, -.01)]; [p.add(prism([(a, b) for a, b in O], .012, .004, 2), 'pale', (s * .026, 0, 0), R=SIDE) for s in (-1, 1)]; p.add(prism([(a * .8, b) for a, b in O], .040, .004), 'graphite', R=SIDE); p.add(tube([(0, -.03, w0 * .85), (0, -L * .9, w1 * .9)], .006, 8, 0), 'steel'); p = p.sub((0, -L, 0)); p.add(disc(.026 - i * .008, .066 - i * .016, 22, .002), 'gun', R=LX); [p.add(pinned(.022 - i * .007, .007, 20, b=.001), 'brass' if i else 'steel', (s * (.033 - i * .008), 0, 0), R=look(X * s)) for s in (-1, 1)]
    p.add(vtube([(0, 0, 0), (0, -.045, .004), (0, -.085, -.006)], [.014, .011, .003], 12), 'rubber')
K.add(prism([(.0, 2.02), (.05, 2.10), (.05, 2.24), (-.05, 2.32), (-.55, 2.32), (-.55, 2.02)], 3.1, .016, 3), 'pale', R=SIDE); K.panel(1.2, .10, (-.6, 2.17, .051), mat='graphite', amber=.5, t=.01); K.panel(1.1, .10, (.8, 2.17, .051), mat='graphite', t=.01); K.add(tube([(-1.45, 1.90, -.20), (1.45, 1.90, -.20)], .022, 14, 0), 'steel'); [K.add(rail([(x, 2.03, -.20), (x, 1.90, -.20)], .05, .07, .01, 0), 'graphite') for x in (-1.4, 0, 1.4)]
for i in range(9):
    x = -1.24 + i * .31
    if i == 6: K.add(lathe([(.022, -.02), (.034, -.02), (.034, .02), (.022, .02)], 20, .003), 'brass', (x, 1.90, -.20), R=LX); continue
    K.add(lathe([(.022, -.02), (.034, -.02), (.034, .02), (.022, .02)], 20, .003), 'brass', (x, 1.90, -.20), R=LX); K.add(rail([(x, 1.88, -.20), (x, 1.80, -.20)], .02, .03, .004, 0), 'steel'); leg(K.sub((x, 1.76, -.20), rot=(0, g.uniform(-16, 16), g.uniform(-2, 2))), 1.0, g.uniform(-6, 8))
K.add(prism([(.0, .30), (.0, .80), (-.05, .88), (-.60, .88), (-.60, .30)], 3.1, .016, 3), 'graphite', R=SIDE); [K.panel(.86, .34, (x, .57, .001), mat=mt, inset=.05, amber=a) for x, mt, a in ((-1.0, 'pale', .35), (0, 'graphite', 0), (1.0, 'pale', 0))]; K.add(rbox(3.0, .03, .5, .006), 'steel', (0, .895, -.30)); [K.add(rail([(x - .14, .72, .0), (x - .14, .72, .035), (x + .14, .72, .035), (x + .14, .72, .0)], .018, .018, .005, .02), 'steel') for x in (-1.0, 0, 1.0)]
for i in range(8):      # tool heads standing in sockets
    x = -1.28 + i * .365; q = K.sub((x, .91, -.18 - .12 * (i % 2))); q.add(lathe([(0, 0), (.055, 0), (.055, .02), (.042, .03), (.042, .05), (0, .05)], 26, .003), 'graphite'); kind = i % 4
    if kind == 0: tool(q.sub((0, .05, 0)), .20, .022)
    elif kind == 1: q.add(disc(.030, .06, 24), 'pale', (0, .08, 0)); [q.add(rail([o * .02 + [0, .11, 0], o * .045 + [0, .15, 0], o * .030 + [0, .20, 0]], .016, .012, .003, .02), 'steel') for o in (np.array([math.cos(a), 0, math.sin(a)]) for a in np.linspace(0, tau, 3, endpoint=False))]
    elif kind == 2: q.add(lathe([(0, .05), (.022, .05), (.022, .12), (.038, .13), (.038, .16), (.012, .19), (0, .19)], 24, .003), 'brass'); q.add(ball(.016, 16), 'black', (0, .185, 0))
    else: q.add(lathe([(0, .05), (.028, .05), (.030, .10), (.016, .12), (.016, .17), (.0, .20)], 20, .002), 'steel'); q.add(coil(.024, .004, 5, .011, 6, 12), 'copper', (0, .115, 0))
aim(m, 'spot_legs', K(.3, 2.28, .55), K(0, 1.35, -.25), energy=3.6, range=3.4, angle=62, color='#ffdcb4'); ql = F(m, K(.0, 2.005, -.02), R=K.R, part='glow_legs'); ql.add(rbox(2.2, .012, .03, .004), 'glow_lamp')
for sx in (-1, 1): K.add(prism([(-.11, .28), (.11, .28), (.11, 3.0), (-.11, 3.0)], .56, .02, 3), 'graphite', (sx * 1.62, 0, -.22)); K.panel(.14, .8, (sx * 1.62, 1.4, .061), mat='pale', amber=.3); flank(K, sx * 1.731, sx, .32, 2.9, -.48, .04, 'pale')
K.add(prism([(.0, 2.36), (.06, 2.50), (.0, 2.95), (-.5, 2.95), (-.5, 2.36)], 3.1, .018, 3), 'graphite', R=SIDE)

# ---- tool carousel, starboard
Q = on(11.85, 1, .62); base = Q.sub(); base.add(lathe([(0, .28), (.46, .28), (.50, .33), (.50, .74), (.42, .84), (.20, .86), (0, .86)], 64, .014), 'graphite'); base.add(lathe([(.502, .42), (.525, .43), (.525, .52), (.502, .53)], 64, .004), 'steel'); [base.panel(.22, .20, (math.sin(a) * .502, .63, math.cos(a) * .502), rot=(0, math.degrees(a), 0), mat='pale' if k % 2 else 'graphite', t=.016, seam=False, amber=.5 if k == 3 else 0) for k, a in enumerate(np.radians([-80, -48, -16, 16, 48, 80]))]
c = Q.mover('mv_carousel', (0, .88, 0)); c.add(lathe([(0, 0), (.40, 0), (.42, .02), (.42, .05), (.36, .07), (.12, .08), (.09, .12), (.09, .80), (.12, .84), (.34, .86), (.36, .88), (.36, .91), (0, .93)], 64, .008), 'steel')
for i in range(8):
    h = c.sub(rot=(0, i * 45, 0)); h.add(prism(octo(.12, .10, .02), .07, .008), 'pale' if i % 2 else 'graphite', (0, .50, .32)); h.add(rail([(0, .50, .09), (0, .50, .30)], .05, .05, .008, 0), 'graphite'); t = h.sub((0, .46, .33), rot=(180, 0, 0)); tool(t, .28 + .05 * (i % 3), .024 if i % 2 else .019, 'steel', ('brass', 'steel', 'gun')[i % 3]); h.add(lathe([(0, 0), (.030, 0), (.030, .10), (.018, .12), (0, .12)], 22, .003), 'gun', (0, .55, .33)); h.add(rbox(.018, .06, .003, .001, 1), 'amber', (0, .50, .356)) if i % 4 == 0 else None
for sx in (-1, 1): flank(Q, sx * .749, -sx, .34, 2.3, -.72, .06, 'graphite' if sx > 0 else 'pale', lines=False); flank(Q, sx * .851, sx, .32, 2.8, -.72, .06, 'graphite')
Q.add(prism([(.60, .02), (.60, .20), (.52, .27), (-.7, .27), (-.7, .02)], 1.50, .014, 3), 'graphite', R=SIDE); Q.panel(.9, .11, (-.15, .12, .601), mat='pale', amber=.5, t=.012); Q.add(rail([(-.72, .62, .56), (-.5, .62, .64), (.5, .62, .64), (.72, .62, .56)], .05, .06, .012, .1), 'steel'); [Q.add(rail([(x, .26, .60), (x, .62, .62)], .05, .05, .01, 0), 'graphite') for x in (-.45, .45)]
Q.add(lathe([(0, 1.86), (.46, 1.86), (.50, 1.92), (.50, 2.10), (.36, 2.24), (0, 2.26)], 64, .014), 'pale'); Q.add(lathe([(.38, 1.852), (.42, 1.852), (.42, 1.862), (.38, 1.862)], 56, .001), 'steel'); Q.add(rbox(1.7, 3.0, .06, .01), 'dark', (0, 1.5, -.75)); [Q.add(rbox(.10, 2.9, .9, .02), 'graphite', (sx * .80, 1.5, -.35)) for sx in (-1, 1)]; Q.pipe([(.2, 2.2, 0), (.2, 2.6, -.1), (.6, 2.8, -.3)], .04, 'brass', .12); aim(m, 'spot_tools', Q(.35, 2.26, .62), Q(0, 1.1, .1), energy=4.2, range=2.6, angle=54, color='#ffdab0'); Q.add(prism([(.55, 2.30), (.60, 2.44), (.50, 2.86), (-.4, 2.86), (-.4, 2.30)], 1.7, .018, 3), 'graphite', R=SIDE)

# ---- lamps and markers
r.lamps([(1, s_(1.2)), (-1, s_(4.2)), (1, s_(7.2)), (-1, s_(8.7)), (1, s_(10.6))]); m.mark('probe_a', (-.05, 1.75, 7), size=[7, 4.8, 14]); m.mark('snd_bay', (0, 1.6, 6.5), cue='hum_crawler_bay', db=0, range=14)
m.mark('use_dock', r.at(s_(2.95), -.18), (0, 90, 0)); m.mark('view_dock', r.at(s_(2.95), .45, 1.55), (-12, 90, 0)); hand(m, 'hand_dock', on(2.95, -1, .10)(0, .815, .10), [0, 0, 1], [1, .6, 0])
FL = [r.at(s_(z), .34 * sd, .02) for z, sd in ((.5, 1), (2.2, -1), (3.6, 1), (5.4, -1), (7.2, 1), (9.2, 1), (11.0, -1), (13.4, 1))]; near = {1: 1, 2: 3, 3: 2, 4: 5}; nm = {}
for n, fl, fr, ed, nn in WAY: nm.setdefault(near[n], []).append(f'way_d{n}1'); ways(m, f'd{n}', [fl, fr, ed], ['floor', 'wall', 'floor'], np.array([[0, 1, 0], nn, [0, 1, 0]]), links={0: [f'way_a{near[n] + 1}']})
ways(m, 'a', FL, links={**nm, 4: nm.get(4, []) + ['way_c1']})
q0 = on(7.3, 1, .02); ways(m, 'c', [q0(0, .7, .0), q0(0, 2.2, .0), r.at(s_(7.3), .45, 2.655), r.at(s_(7.3), .05, 2.655)], ['wall', 'wall', 'ceiling', 'ceiling'], np.array([q0.R[:, 2], q0.R[:, 2], [0, -1, 0], [0, -1, 0]])); m.mark('weld_a', on(8.0, -1, .1)(0, .6, .02), euler(on(8.0, -1).R)); m.mark('weld_b', K(-1.2, .93, -.1)); chunk(m); m.save()
