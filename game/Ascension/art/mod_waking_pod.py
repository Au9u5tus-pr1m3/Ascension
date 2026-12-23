"""The waking pod: a small round room with one standing pod, shaped like a seed husk, and mounts for bodies that were never human.
The room runs from its door at z = 0 to the pod in the far wall at z = -5.5."""
from kit import *; from dress import *; from parts_starboard import *
m = Mod('waking_pod', 5.5, 7); g = m.rng; W = F(m)
C = np.array([0, 0, -2.95]); RW = 1.95
def az(p, r, y=0): a = math.radians(p); return C + [math.sin(a) * r, y, math.cos(a) * r]
def seg(p, r=RW, y=0, part=None): return F(m, az(p, r, y), rot=(0, p + 180, 0), part=part)
def sector(r0, r1, a0, a1, n=12): A = np.radians(np.linspace(a0, a1, n)); return [(C[0] + math.sin(a) * r1, -(C[2] + math.cos(a) * r1)) for a in A] + [(C[0] + math.sin(a) * r0, -(C[2] + math.cos(a) * r0)) for a in A[::-1]]
def deck(poly, mat='deck', y=0, t=.036): m.add(prism(poly, t, .005, 2), mat, (0, y - t / 2, 0), rot=(-90, 0, 0))

# ---- floor: a turned deck, ring by ring
deck([(math.cos(a) * .84, -C[2] + math.sin(a) * .84) for a in np.linspace(0, tau, 56, endpoint=False)], 'deck_rib'); m.add(band(.90, .045, .05, 72, .006), 'steel', C + [0, -.018, 0]); m.add(band(.955, .03, .03, 72, .004), 'dark', C + [0, -.02, 0])
cuts = [16, 58, 96, 131, 160, 200, 229, 264, 302, 344]
for a, b in zip(cuts, cuts[1:] + [cuts[0] + 360]):
    deck(sector(.965, 1.515, a + .35, b - .35)); m.bolts([az(q, r, 0) for q in (a + 4, b - 4) for r in (1.03, 1.45)], Y, .011, .003)
deck([(-.72, 0), (.72, 0)] + [(math.sin(math.radians(q)) * 1.525, -(C[2] + math.cos(math.radians(q)) * 1.525)) for q in np.linspace(28, -28, 14)]); m.bolts([(x, 0, z) for x in (-.64, .64) for z in (-.1, -1.3)], Y, .012, .003); m.add(rbox(.035, .003, .17, .001, 1), 'amber', (.5, .0015, -.72), rot=(0, 4, 0)); m.add(rbox(.03, .003, .13, .001, 1), 'amber', az(214, 1.24, .0015), rot=(0, 214, 0))
m.add(disc(2.75, .05, 48, 0), 'dark', C - [0, .42, 0])
m.add(prism(sector(1.532, 2.50, 151.4, 208.6, 16), .036, .005, 2), 'deck_rib', (0, -.024, 0), rot=(-90, 0, 0), rnd=.4); [m.add(bolt(.012, .004), 'steel', az(q, 1.60, -.006), R=look(Y), rnd=.5) for q in (156, 168, 192, 204)]
for a0, a1 in ((31, 152), (208, 329)):   # kick wall
    K = rotm(0, a0, 0); L = a1 - a0; m.add(loop_lathe([(1.53, -.05), (1.86, -.05), (1.86, .30), (1.66, .30), (1.55, .20)], 60, .012, L), 'graphite', C, R=K); m.add(loop_lathe([(1.522, .03), (1.545, .03), (1.545, .075), (1.522, .075)], 60, .004, L), 'steel', C, R=K); m.add(loop_lathe([(1.60, .235), (1.70, .305), (1.70, .325), (1.585, .245)], 60, .004, L), 'gun', C, R=K)
    for q in np.arange(a0 + 7, a1 - 4, 15): s = seg(q, 1.545); s.panel(.27, .105, (0, .135, .003), t=.012, mat=g.choice(['pale', 'graphite', 'pale']), amber=.5 if g.random() < .3 else 0, seam=False, br=.007)

# ---- ribs, dome and the sealed shell behind them
prof = [(1.99, -.05), (1.99, 2.28), (1.80, 2.82), (1.22, 3.20), (.62, 3.34)]; PR = resample([(r, y, 0) for r, y in prof], .055, .5); PL = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(PR, axis=0), axis=1))])
for p in (35, 75, 105, 137, 223, 255, 285, 325):
    R = rotm(0, p - 90, 0); m.add(rail(PR, .13, .17, .02, 0), 'graphite', C, R=R); m.add(rail(PR * [1, 1, 1] - [.088, 0, 0], .05, .03, .008, 0), 'steel', C, R=R)
    for v in (.5, 1.2, 1.9, 2.9, 3.4): q, d = np.array([np.interp(v, PL, PR[:, i]) for i in range(3)]), 0; m.add(bolt(.014, .01), 'steel', C + R @ (q - [.1, 0, 0]), R=look(R @ [-1, .2 if v > 2.5 else 0, 0]))
def dome(p):
    c = math.radians(p)
    def S(u, v): r, y = np.interp(v, PL, PR[:, 0]) + .05, np.interp(v, PL, PR[:, 1]) + .02; return np.stack([C[0] + np.sin(c - u) * r, y, C[2] + np.cos(c - u) * r], -1)
    return S
for i, p in enumerate((0, 20, 55, 90, 121, 152, 180, 208, 239, 270, 305, 340)):
    S = dome(p); hw = .255 if p in (20, 340, 152, 208) else .285
    m.add(skin(ring_rect(hw * 2, 1.40, 56, (0, 3.29)), S, None, .03, 6, .008), ('pale', 'graphite', 'pale', 'graphite', 'dark')[i % 5]); m.add(seam([(-hw * .72, 2.72), (hw * .72, 2.72), (hw * .72, 3.42), (-hw * .72, 3.42), (-hw * .72, 2.72)], S, .008, .003), 'black'); [m.add(bolt(.012, .008), 'steel', *(lambda q: (q[0],))(spot_on(S, u, v)), R=look(spot_on(S, u, v)[1])) for u in (-hw * .86, hw * .86) for v in (2.66, 3.5)]
for p in range(0, 360, 30):
    if p not in (0, 90): s = seg(p, 2.52); s.add(rbox(1.42, 4.2, .06, .01, 1), 'dark', (0, 1.55, 0))
m.add(disc(2.8, .06, 48, .005), 'dark', C + [0, 3.62, 0]); m.add(skin(ring_rect(5.3, 4.5, 120, (0, .62)), flat, ring_rect(1.52, 2.90, 120, (0, -.33), .34), .10, 5, .012), 'graphite', (0, 1.08, -.012)); m.add(rbox(1.6, .5, .05, .01), 'graphite', (0, -.30, -.10))
# ceiling boss: the hub the arm's rail hangs from
m.add(lathe([(0, 3.05), (.16, 3.05), (.20, 3.09), (.20, 3.17), (.34, 3.20), (.62, 3.27), (.64, 3.34), (.62, 3.45), (0, 3.45)], 64, .012), 'graphite', C); m.add(lathe([(.205, 3.10), (.235, 3.11), (.235, 3.15), (.205, 3.16)], 48, .004), 'brass', C)
for i in range(12): a = i / 12 * tau; m.add(bolt(.013, .01), 'steel', C + [math.cos(a) * .47, 3.225, math.sin(a) * .47], R=look([math.cos(a) * .2, -1, math.sin(a) * .2]))
m.part('glow_boss', C); m.add(lathe([(0, 3.035), (.10, 3.035), (.115, 3.052)], 40, 0), 'glow_lamp', C); m.body(); m.add(band(.145, .03, .03, 48, .006), 'steel', C + [0, 3.045, 0])
RR = 1.20; m.add(loop_lathe([(RR - .05, 3.02), (RR + .05, 3.02), (RR + .05, 3.045), (RR + .018, 3.06), (RR + .018, 3.12), (RR + .05, 3.135), (RR + .05, 3.16), (RR - .05, 3.16), (RR - .05, 3.135), (RR - .018, 3.12), (RR - .018, 3.06), (RR - .05, 3.045)], 96, .005), 'steel', C)
for i in range(10): a = i / 10 * tau + .2; m.add(rail([C + [math.sin(a) * RR, 3.15, math.cos(a) * RR], C + [math.sin(a) * RR, 3.32, math.cos(a) * RR]], .05, .05, .008), 'graphite'); 

# ---- doorway and its two halves
def half(s, part):
    f = F(m, (0, 0, -.30), part=part); P = [(.075, .012), (.76, .012), (.76, 1.80), (.44, 2.16), (-.075, 2.16), (-.075, 1.22), (.075, 1.02)] if s > 0 else [(-.075, 2.16), (-.44, 2.16), (-.76, 1.80), (-.76, .012), (.075, .012), (.075, 1.02), (-.075, 1.22)]
    f.add(prism(P, .085, .012, 3), 'pale'); f.add(prism([(x * .9 + s * .055, y * .955 + .05) for x, y in P], .105, .008, 2), 'graphite')
    for z, r in ((.056, 0), (-.056, 180)):
        q = f.sub((0, 0, z), rot=(0, r, 0)); d = s if r == 0 else -s; q.panel(.40, .62, (d * .44, .46, 0), mat='pale', inset=.05, amber=.3); q.panel(.36, .44, (d * .46, 1.28, 0), mat='steel', c=.05); q.vent(.26, .12, (d * .43, 1.72, 0), n=4); q.add(rail([(d * .16, .82, 0), (d * .16, .82, .035), (d * .16, 1.0 if d > 0 else .98, .035), (d * .16, 1.0 if d > 0 else .98, 0)], .022, .022, .006, .02), 'brass'); q.bolts([(d * .7, v, .0) for v in (.12, .9, 1.7)], r=.014)
for s, n in ((1, 'mv_room_door_l'), (-1, 'mv_room_door_r')): F(m).mover(n, (s * .38, 1.1, -.30)); half(s, n); m.parts.pop(n)          # the ship's own door stands here now (art/mod_doors.py)
LI = [(-.828, -.02, -.30), (-.828, 1.852, -.30), (-.472, 2.238, -.30), (.472, 2.238, -.30), (.828, 1.852, -.30), (.828, -.02, -.30)]; m.add(rail(LI, .30, .05, .010, .03, 3), 'graphite', rnd=.35)          # and the slot they ran in is lined
for s in (-1, 1): [m.add(bolt(.011, .007), 'steel', (s * .803, y, -.30), R=look((-s, 0, 0)), rnd=.5) for y in np.arange(.16, 1.8, .27)]
for s in (-1, 1): m.add(rbox(.15, .036, .52, .005), 'steel', (s * .793, -.020, -.31), rnd=.45)          # the floor runs up to the lining
for x in (-.32, 0, .32): m.add(bolt(.011, .007), 'steel', (x, 2.213, -.30), R=look((0, -1, 0)), rnd=.5)
for z in (-.18, -.42): m.add(rail([(-.80, -.02, z), (-.80, 1.84, z), (-.46, 2.21, z), (.46, 2.21, z), (.80, 1.84, z), (.80, -.02, z)], .06, .10, .014, .03, 3), 'steel')
for s in (-1, 1):   # pockets, passage walls and header
    m.add(rbox(.86, 2.7, .04, .01), 'graphite', (s * 1.20, 1.2, -.20)); m.add(rbox(.86, 2.7, .04, .01), 'graphite', (s * 1.20, 1.2, -.40)); burn(m, 1)
    f = F(m, (s * .74, 0, -.95), rot=(0, -90 * s, 0)); f.add(prism([(0, 0), (0, .34), (-.04, .42), (-.04, 1.86), (-.30, 2.24), (-.75, 2.24), (-.75, 0)], .98, .016, 3), 'graphite', R=SIDE); f.panel(.62, .84, (0, .92, -.04), mat='pale', inset=.05, amber=.3); f.panel(.62, .24, (0, .19, 0), mat='graphite'); f.vent(.5, .16, (0, 1.56, -.036), n=5); f.bolts([(x, v, -.04) for x in (-.42, .42) for v in (.5, 1.1, 1.8)], r=.013); flank(f, s * -.491, -s, .06, 2.15, -.70, -.06, 'pale')
m.add(prism([(-1.5, 2.22), (1.5, 2.22), (1.5, 3.3), (-1.5, 3.3)], .92, .02), 'dark', (0, 0, -.95)); m.add(prism(octo(1.3, .30, .07), .06, .012, 3), 'pale', (0, 2.42, -1.44)); m.panel(.7, .16, (0, 2.42, -1.47), rot=(0, 180, 0), mat='graphite', amber=.6)

# ---- wall housings
LOW = [(0, .24), (0, .50), (-.09, .76), (-.56, .82), (-.56, .24)]
def low(p, w=.98, mat='graphite', amber=.4):
    s = seg(p); s.add(prism(LOW, w, .016, 3), mat, R=SIDE); s.panel(w * .8, .19, (0, .40, .001), mat='pale' if mat != 'pale' else 'graphite', amber=amber, t=.018); s.panel(w * .7, .2, (0, .635, -.042), rot=(-19, 0, 0), mat=mat, t=.014, inset=.03); return s
def back(s, w=1.0, y0=.8, y1=2.3, mat='dark'):
    s.add(rbox(w + .15, y1 - y0 + .1, .05, .01), mat, (0, (y0 + y1) / 2, -.50))
    for k in range(4): x = g.uniform(-.42, .42); s.add(tube([(x, y0, -.44), (x, (y0 + y1) / 2, -.44), (x + g.uniform(-.1, .1), y1, -.46)], g.choice([.014, .02, .03]), 10, .1), g.choice(['steel', 'brass', 'graphite', 'copper']))
def header(s, w=.98, mat='graphite'): s.add(prism([(.02, 2.12), (.05, 2.24), (.02, 2.46), (-.18, 2.62), (-.56, 2.62), (-.56, 2.12)], w, .018, 3), mat, R=SIDE); s.panel(w * .66, .15, (0, 2.31, .046), mat='pale', amber=.5, t=.014); s.vent(w * .5, .05, (0, 2.115, -.2), rot=(90, 0, 0), n=2)
s = low(20, .62, 'pale'); back(s, .7); header(s, .62); s = low(-20, .62, 'graphite'); back(s, .7); header(s, .62)
for p, mt in ((55, 'graphite'), (90, 'pale'), (121, 'graphite'), (-55, 'graphite'), (-90, 'pale'), (-121, 'graphite')): low(p, .98 if abs(p) != 90 else .96, mt)
for p in (20, -20):
    s = seg(p); s.add(prism(octo(.40, 1.16, .07), .16, .018, 3), 'pale' if p < 0 else 'graphite', (0, 1.46, -.18)); s.panel(.28, .44, (0, 1.70, -.10), mat='graphite' if p < 0 else 'pale', inset=.04); s.vent(.24, .18, (0, 1.22, -.10), n=5); [s.pipe([(x, .84, -.2), (x, .95, -.12), (x, 2.12, -.12)], .017, 'brass' if x > 0 else 'steel', clamps=3) for x in (-.255, .255)]

# window onto space, starboard
s = seg(90); header(s); s.add(skin(ring_rect(1.46, 4.2, 96, (0, -.10)), flat, circle(.41, 96), .07, 4, .008), 'graphite', (0, 1.62, -.50)); port(s.sub((0, 1.62, -.40)), .37, .5, 'pale', False, 'port'); s.add(rail([(-.36, .85, -.12), (.36, .85, -.12)], .028, .028, .008), 'steel')
for x in (-.42, .42): s.pipe([(x, .84, -.30), (x, 1.0, -.26), (x, 2.14, -.26)], .022, 'steel', clamps=3)

# ---- empty mounts, each for a different kind of body
def pad(f, at, R=None, w=.12, h=.07): f.add(prism(octo(w, h, .018), .045, .01, 3), 'rubber', at, R=R); f.add(prism(octo(w * 1.2, h * 1.25, .018), .02, .006), 'steel', np.asarray(at, float) - (np.eye(3) if R is None else R) @ [0, 0, .03], R=R)
s = seg(55); back(s); header(s)      # three hoops for something long and thin
for y, r in ((1.02, .30), (1.42, .25), (1.80, .19)):
    s.add(band(r + .04, .045, .055, 56, .009, 292), 'steel', (0, y, -.24), rot=(0, 34, 0)); s.add(band(r + .046, .008, .03, 56, .002, 292), 'brass', (0, y, -.24), rot=(0, 34, 0)); s.add(rail([(0, y, -.24 - r), (0, y, -.5)], .10, .06, .012), 'graphite')
    for a in (-120, 180, 120, -62, 62): q = math.radians(a); d = np.array([math.sin(q), 0, math.cos(q)]); pad(s, np.array([0, y, -.24]) + d * (r - .02), rotm(0, a + 180, 0), .085, .06)
s.piston((.0, .84, -.42), (0, 2.12, -.42), .035)
s = seg(121); back(s); header(s)     # a socket for one round core
s.add(lathe([(0, 0), (.30, 0), (.33, .04), (.33, .10), (.25, .16), (.21, .16), (.17, .10), (0, .07)], 56, .012), 'graphite', (0, 1.40, -.50), R=LZ); s.add(loop_lathe([(.26, .13), (.31, .13), (.31, .19), (.26, .17)], 56, .008), 'brass', (0, 1.40, -.50), R=LZ)
for i in range(8): a = i / 8 * tau + .2; o = np.array([math.cos(a), math.sin(a), 0]); s.add(rail([o * .37 + [0, 1.40, -.44], o * .40 + [0, 1.40, -.26], o * .26 + [0, 1.40, -.15]], .05, .04, .01, .05), 'pale' if i % 2 else 'steel'); s.add(lathe([(0, 0), (.018, 0), (.018, .03), (.008, .05), (.008, .085), (0, .09)], 14, .002), 'brass', o * .26 + [0, 1.40, -.15], R=look(-o * .7 + [0, 0, -.5]))
s = seg(-121); back(s); header(s)    # a wide saddle for something low with many legs
s.add(rail([(-.42, 1.12, -.34), (-.36, 1.0, -.16), (.36, 1.0, -.16), (.42, 1.12, -.34)], .10, .07, .016, .12), 'pale'); s.add(rail([(-.40, 1.72, -.36), (-.30, 1.80, -.20), (.30, 1.80, -.20), (.40, 1.72, -.36)], .07, .06, .014, .10), 'steel')
for i in range(5): x = -.32 + i * .16; pad(s, (x, 1.05, -.16), rotm(-90, 0, 0) @ rotm(0, x * 60, 0), .10, .10); s.add(rail([(x, 1.72, -.20), (x, 1.56, -.16), (x, 1.48, -.22)], .03, .03, .008, .05), 'graphite'); s.add(disc(.024, .05, 18), 'brass', (x, 1.72, -.20), R=LX)
s.piston((-.3, .84, -.32), (-.3, 1.04, -.24), .035); s.piston((.3, .84, -.32), (.3, 1.04, -.24), .035)

s = seg(-90); back(s); header(s, .96)      # a tray of small ones: eggs with one eye each, some still here
s.add(prism(octo(.80, .98, .08), .10, .016, 3), 'graphite', (0, 1.44, -.40)); s.panel(.70, .10, (0, 1.88, -.35), mat='pale', amber=.5, t=.012)
for i in range(9):
    x, y = (i % 3 - 1) * .235, 1.14 + (i // 3) * .26; o = (x, y, -.345); s.add(lathe([(.070, .0), (.098, .0), (.104, .012), (.098, .030), (.076, .034), (.066, .020), (.060, -.03), (0, -.05)], 36, .003), 'steel' if i % 2 else 'pale', o, R=LZ); s.add(rbox(.012, .035, .006, .001, 1), 'brass', (x + .088, y + .075, -.345))
    if i in (1, 3, 8, 6):
        e = s.sub((x, y, -.315), rot=(g.uniform(-18, 6), g.uniform(-22, 22), 0)); e.add(ball(.066, 30, 1.22), 'fibre' if i != 3 else 'gun', R=LZ); e.add(lathe([(.030, .060), (.040, .058), (.040, .068), (.030, .072)], 26, .002), 'brass', R=LZ); e.add(ball(.029, 20, .6), 'black', (0, 0, .062)); e.add(torus(.0655, .0035, 40, 6), 'steel')
        if i != 8: s.add(tube(resample([(x, y - .062, -.30), (x + .02, y - .10, -.25), (x + .06, y - .12, -.30)], .01, .02), .0035, 6, 0), 'copper')
s.piston((-.34, .84, -.34), (-.34, 1.02, -.36), .03); s.piston((.34, .84, -.34), (.34, 1.02, -.36), .03)

# ---- the half-built body: a hanging trefoil thing, two of its three legs fitted, half its husk still off
s = seg(-55); back(s, 1.0, .8, 2.3); header(s); s.add(rail([(-.34, 2.16, -.22), (-.34, 1.98, -.22), (.34, 1.98, -.22), (.34, 2.16, -.22)], .06, .06, .012, .08), 'graphite'); H = s.mover('mv_body', (0, 1.97, -.20))
H.add(lathe([(0, .02), (.05, .02), (.05, -.03), (.10, -.05), (.115, -.09), (0, -.09)], 36, .006), 'steel'); H.add(band(.12, .03, .03, 40, .006), 'brass', (0, -.075, 0))
def husk(a, y0=-.12, y1=-.74):
    def S(u, v): t = (v - y1) / (y0 - y1); r = .062 + .125 * np.sin(np.clip(t, 0, 1) ** .72 * math.pi) ** .8; q = math.radians(a) + u; return np.stack([np.sin(q) * r, v, np.cos(q) * r], -1)
    return S
for i, a in enumerate(range(0, 360, 45)):
    if i in (0, 1, 7): continue
    S = husk(a); H.add(skin(ell(.74, .56, 3.2, 56, (0, -.43)), S, None, .010, 8, .003), 'pale'); H.add(seam([(-.2, -.30), (.2, -.30)], S, .005, .002), 'black')
H.add(vtube([(0, -.09, 0), (0, -.2, 0), (0, -.43, 0), (0, -.66, 0), (0, -.76, 0)], [.05, .06, .075, .06, .07], 20), 'dark')
for i in range(6): y = -.17 - i * .092; r = .062 + .118 * math.sin((1 - (i + .5) / 6.4) ** .72 * math.pi) ** .8; H.add(torus(r * .93, .0075, 44, 8), 'steel', (0, y, 0), R=LZ)
for a in (-38, -12, 16, 42): q = math.radians(a); H.add(vtube([(math.sin(q) * .085, -.16, math.cos(q) * .085), (math.sin(q) * .12, -.40, math.cos(q) * .12), (math.sin(q) * .08, -.68, math.cos(q) * .08)], [.012, .017, .012], 10), ('brass', 'copper', 'winding', 'brass')[(a + 38) // 26 % 4])
H.add(lathe([(0, -.05), (.055, -.05), (.06, -.03), (.06, .03), (.055, .05), (0, .05)], 30, .006), 'winding', (0, -.42, .055)); H.add(ball(.034, 24), 'black', (.055, -.25, .135)); H.add(torus(.036, .007, 32, 8), 'steel', (.055, -.25, .150), rot=(0, 20, 0))
for k, (a, y, r) in enumerate(((-30, -.22, .016), (-14, -.185, .011), (62, -.20, .013), (100, -.23, .010))): q = math.radians(a); n = np.array([math.sin(q), .15, math.cos(q)]); H.add(lathe([(0, 0), (r * 1.4, 0), (r * 1.4, r), (r, r * 1.2), (r * .9, r * .7), (0, r * .6)], 20, .001), 'gun', n * [.165, 1, .165] * [1, 0, 1] + [0, y, 0], R=look(n))
H.add(ball(.075, 30, .8), 'graphite', (0, -.79, 0)); H.add(band(.082, .02, .03, 36, .005), 'brass', (0, -.79, 0))
for a in (-105, 15, 135):
    q = H.sub((0, -.80, 0), rot=(0, a, 0)); q.add(lathe([(0, 0), (.036, 0), (.040, .02), (.040, .06), (0, .06)], 24, .004), 'graphite', (0, 0, .055), R=LZ)
    if a == 15:      # the missing leg: bare socket and loose leads
        q.add(torus(.028, .006, 28, 8), 'copper', (0, 0, .118)); [q.add(tube(resample([(x, -.01, .11), (x * 1.6, -.06, .17), (x * 2.2, -.22 - .06 * k, .15), (x * 1.8, -.30 - .05 * k, .17)], .02, .06), .0045, 6, 0), ('rubber', 'copper', 'brass', 'rubber')[k]) for k, x in enumerate((-.022, -.008, .008, .022))]; continue
    J = [(0, 0, .11), (0, .14, .25), (0, -.34, .30), (0, -.58, .20), (0, -.70, .235)]
    for i, (p, e, r0, r1) in enumerate(zip(J, J[1:], (.026, .030, .022, .013), (.030, .024, .014, .006))): p, e = np.array(p), np.array(e); n = 9; t = np.linspace(0, 1, n)[:, None]; q.add(vtube(p + (e - p) * t + [0, 0, 1] * np.sin(t * math.pi) * .018, r0 + (r1 - r0) * t[:, 0] + .008 * np.sin(t[:, 0] * math.pi), 16), 'pale' if i in (1, 2) else 'gun'); q.add(disc(r0 * 1.12, .058 - i * .008, 26, .003), 'graphite', p, R=LX); [q.add(pinned(r0 * .9, .008, 24, b=.001), 'steel', p + [w * (.029 - i * .004), 0, 0], R=look(X * w)) for w in (-1, 1)]
q = s.sub((.31, .835, -.16), rot=(0, 12, 0)); q.add(rbox(.30, .03, .22, .008), 'steel'); [q.add(prism(octo(.05, .07, .012), .16, .008), 'graphite', (x, .04, 0)) for x in (-.09, .09)]; q.add(vtube([(-.17, .10, 0), (-.05, .115, .01), (.10, .10, 0), (.16, .10, 0)], [.024, .032, .026, .016], 16), 'pale'); q.add(disc(.03, .055, 24), 'graphite', (-.175, .10, 0), R=LZ)    # the leg waiting beside it
for x in (-.06, .04): s.add(hose([(x, 2.12, -.3), (x * 2, 1.95, -.36), (x * 2.4, 1.7, -.34), (x * .8, 1.52, -.24)], .013, .014, .14, .1), 'rubber')
s.mark('weld_a', (.02, 1.52, -.08)); s.mark('perch_01', (-.30, .84, -.2), kind='floor')

# ---- the pod
P = F(m, (0, 0, -4.86)); D = F(m, P.p, part='mv_pod_door'); CR = F(m, P.p, part='cold_rim'); CL = F(m, P.p, part='cold_lines'); YC = 1.17
def S(x, y, k=0.0): return np.stack([x, y, k - .06 + .34 * np.sqrt(np.maximum(0, 1 - (x / .66) ** 2)) + .16 * np.sqrt(np.maximum(0, 1 - ((y - YC) / 1.34) ** 4))], -1)
def So(k): return lambda x, y: S(x, y, k)
def ol(d, n=132): return ell(.92 + 2 * d, 2.0 + 2 * d, 2.6, n, (0, YC), .10)
def win(d, n=132): return ell(.56 + 2 * d, .50 + 2 * d, 2.7, n, (0, 1.63), .08)
def loop3(d, z, rel=True, n=132): o = ol(d, n); p = S(o[:, 0], o[:, 1], z) if rel else np.column_stack([o, np.full(n, z)]); return p
HINGE = (0, 2.36, -.02); W.mover('mv_pod_door', P(HINGE)); W.mover('mv_pod_glass', P(0, 1.63, .40), parent='mv_pod_door'); GL = F(m, P.p, part='mv_pod_glass')
D.add(skin(ol(-.004), S, win(.014), .048, 14, .011), 'pale'); D.add(skin(win(.085), So(.020), win(.006), .036, 5, .010), 'steel'); D.add(skin(win(.115), So(.006), win(.080), .02, 2, .006), 'graphite')
for i in range(22): a = (i + .5) / 22 * tau; o = win(.052, 176)[i * 8 + 4]; q, n = spot_on(So(.020), o[0], o[1]); D.add(bolt(.010, .007), 'steel', q, R=look(n))
GL.add(skin(win(.016), So(-.018), None, .013, 10, .004), 'glass_frost')
# ribs of the husk, drawn from crown to foot
for k in (-.80, -.42, 0, .42, .80):
    o = ol(0, 400); yy = np.linspace(2.10, .24, 60); hw = np.array([np.interp(v, o[100:300, 1][::-1], np.abs(o[100:300, 0])[::-1]) for v in yy]); pts = np.column_stack([hw * k, yy]); w = win(.13, 200); inside = np.array([((p[0] / (.41)) ** 2 + ((p[1] - 1.63) / .37) ** 2) < 1 for p in pts])
    for a, b in ((0, 60),): 
        run = [p for p, i in zip(pts, inside) if not i]; brk = [i for i in range(1, len(run)) if np.linalg.norm(run[i] - run[i - 1]) > .08]; parts = np.split(np.array(run), brk) if brk else [np.array(run)]
        for q in parts:
            if len(q) > 3: D.add(seam(q, S, .034, .013), 'graphite'); D.add(seam(q, So(.012), .010, .004), 'steel'); [D.add(bolt(.008, .006), 'steel', *(spot_on(So(.013), *q[j])[:1]), R=look(spot_on(S, *q[j])[1])) for j in (1, len(q) - 2)]
D.add(seam([(-.40, .92), (-.2, .86), (.2, .86), (.40, .92)], S, .012, .004), 'black'); D.add(seam([(-.36, .50), (-.2, .46), (.2, .46), (.36, .50)], S, .010, .004), 'black'); q, n = spot_on(So(.002), .21, .70); D.add(rbox(.03, .20, .004, .001, 1), 'amber', q, R=np.column_stack([np.cross(Y, n), Y, n])); q, n = spot_on(So(.004), 0, .98); D.add(prism(octo(.17, .10, .02), .02, .006), 'steel', q, R=np.column_stack([np.cross(Y, n), np.cross(n, np.cross(Y, n)), n]))
# inside of the door: lining, bezel, heater wires, a handhold
D.add(skin(ol(-.055), So(-.062), win(.10), .022, 10, .008), 'dark'); D.add(skin(win(.10), So(-.050), win(-.002), .040, 4, .010), 'gun'); D.add(skin(win(.022), So(-.044), win(-.010), .058, 2, .010), 'rubber')
for i in range(18): o = win(.066, 180)[i * 10 + 5]; q, n = spot_on(So(-.090), o[0], o[1]); D.add(bolt(.008, .006), 'steel', q, R=look(-n))
# the heater wires of the lining. At the sides the lining is no wider than the bezel, so they run above and below the window only, and end in terminals
def within(q, O): a, b = O, np.roll(O, -1, 0); c = (a[:, 1] > q[1]) != (b[:, 1] > q[1]); return bool(np.sum(c & (q[0] < (b[:, 0] - a[:, 0]) * (q[1] - a[:, 1]) / np.where(np.abs(b[:, 1] - a[:, 1]) < 1e-9, 1e-9, b[:, 1] - a[:, 1]) + a[:, 0])) % 2)
for k in range(3):
    o = win(.125 + k * .022, 360); ok = np.array([within(q, ol(-.078 - .010 * (2 - k), 264)) for q in o]); n0 = int(np.flatnonzero(~ok)[0]) if (~ok).any() else 0; o, ok = np.roll(o, -n0, 0), np.roll(ok, -n0); run = []
    for q, w in list(zip(o, ok)) + [(None, False)]:
        if w: run.append(q); continue
        if len(run) > 12:
            W3 = [spot_on(So(-.062), u, v) for u, v in run[::4] + ([run[-1]] if (len(run) - 1) % 4 else [])]; T3 = np.array([c - m_ * .0262 for c, m_ in W3]); D.add(tube(T3, .0042, 8, 0), 'copper')
            for e, f in ((0, 1), (-1, -2)): t_ = unit(T3[f] - T3[e]); n_ = W3[e][1]; D.add(lathe([(0, -.010), (.0072, -.010), (.0072, .010), (.0055, .013), (0, .013)], 14, .0008), 'brass', T3[e], R=look(t_)); D.add(prism(octo(.026, .020, .004), .010, .002), 'gun', T3[e] + n_ * .0015 - t_ * .012, R=np.column_stack([t_, np.cross(-n_, t_), -n_]))
        run = []
for y in (1.18, 1.02, .86, .70, .54, .38): x = np.linspace(-.33, .33, 24) * (1 - .25 * max(0, .8 - y)); D.add(rail(S(x, np.full(24, y), -.098), .10, .034, .014, 0), 'rubber')
for sx in (-1, 1): D.add(rail(S(np.full(10, sx * .375), np.linspace(1.30, 1.92, 10), -.092), .03, .03, .008, 0), 'steel')
D.add(rail([S(np.float64(x), np.float64(1.245), k) for x, k in ((-.19, -.09), (-.17, -.145), (.17, -.145), (.19, -.09))], .026, .026, .008, .03), 'brass')
gd = F(m, P.p, part='glow_door'); m.parts['glow_door'] = Part(P(HINGE), parent='mv_pod_door')
for x, y, w in ((-.365, 1.52, .018), (-.365, 1.58, .018), (.365, 1.60, .05)): q, n = spot_on(So(-.090), x, y); gd.add(rbox(.010, w, .006, .002, 1), 'glow_amber', q, R=np.column_stack([np.cross(Y, -n), Y, -n]))
# hinge arms: two horns that follow the door's shoulders
for sx in (-1, 1):
    A = [np.array(HINGE) + [sx * .20, 0, 0], np.array(HINGE) + [sx * .26, .06, .16]] + [S(np.float64(sx * x), np.float64(y), .045) for x, y in ((.30, 2.06), (.40, 1.86), (.445, 1.62), (.45, 1.42))]; D.add(rail(A, .055, .045, .012, .12), 'steel'); D.add(rail([np.asarray(q) + [0, 0, .026] for q in A[2:]], .02, .012, .004, .1), 'brass'); q, n = spot_on(So(.03), sx * .447, 1.44); D.add(prism(octo(.10, .13, .02), .05, .01, 3), 'graphite', q, R=np.column_stack([np.cross(Y, n), Y, n]))
D.add(lathe([(0, -.30), (.042, -.30), (.042, .30), (0, .30)], 28, .006), 'steel', HINGE, R=LX); [P.add(prism([(-.10, -.16), (.10, -.16), (.075, .05), (.0, .085), (-.075, .05)], .07, .012, 3), 'graphite', (x, HINGE[1], HINGE[2]), rot=(0, 90, 0)) for x in (-.33, .33)]; [P.add(pinned(.05, .02, 28), 'brass', (sx * .37, HINGE[1], HINGE[2]), R=look(X * sx)) for sx in (-1, 1)]
# rim, foil bulge, hoops and casing
CR.add(skin(ol(.115), S, ol(.006), .10, 4, .016), 'graphite'); CR.add(skin(ol(.030), So(.010), ol(.004), .03, 2, .006), 'rubber'); CR.add(skin(ol(.098), So(.014), ol(.050), .03, 2, .008), 'steel')
for i in range(28): o = ol(.074, 224)[i * 8 + 4]; q, n = spot_on(So(.014), o[0], o[1]); CR.add(bolt(.011, .008), 'steel', q, R=look(n))
P.add(crumple(loft([loop3(.09, -.06), loop3(.17, -.10), loop3(.215, -.18), loop3(.225, -.26), loop3(.20, -.36), loop3(.17, -.44)]), .020, 5, 3), 'foil')
for d, k, r in ((.225, -.15, .017), (.245, -.25, .021), (.225, -.36, .017)): CL.add(tube(loop3(d, k), r, 12, 0, closed=True), 'steel')
for a in range(0, 132, 11): o = ol(.235)[a]; q = S(o[0], o[1], -.25); u = unit(np.array([o[0], (o[1] - YC) * .5, 0])); CL.add(rbox(.05, .035, .30, .008), 'graphite', q + u * .012, R=np.column_stack([np.cross(u, Z), u, Z]))
# wall round the pod
P.add(skin(ring_rect(2.30, 3.0, 132, (0, 1.36), .30), flat, ol(.20), .14, 6, .016), 'graphite', (0, 0, -.20)); P.add(skin(ol(.335), flat, ol(.245), .05, 2, .012), 'pale', (0, 0, -.165))
for i in range(16): o = ol(.29, 128)[i * 8 + 4]; P.add(bolt(.015, .011), 'steel', (o[0], o[1], -.165), R=LZ)
P.add(rbox(5.4, 4.6, .05, .01, 1), 'dark', (0, 1.45, -.61)); m.add(rbox(1.7, .05, 1.6, .01, 1), 'dark', (0, -.32, -.75))
for sx in (-1, 1):
    P.panel(.26, .62, (sx * .93, .62, -.20), mat='pale', amber=.35, inset=.04); P.panel(.24, .40, (sx * .95, 1.95, -.20), mat='graphite')
    for k in range(3): x = sx * (.80 + k * .055); CL.pipe([(x, .02, -.12), (x, .34 + k * .05, -.12), (x + sx * .12, .55 + k * .05, -.10), (x + sx * .12, 1.55 - k * .04, -.10), (x, 1.72 - k * .04, -.10), (sx * (.60 + k * .03), 2.02 + k * .10, -.06), (sx * (.30 + k * .05), 2.36 + k * .05, -.10), (sx * (.30 + k * .05), 2.75, -.2)], .015 + .003 * (k == 1), 'steel' if k != 1 else 'copper', .07, 5)
    P.add(hose([(sx * .72, .10, .02), (sx * .86, .16, .22), (sx * 1.02, .40, .18), (sx * 1.06, .9, .0), (sx * 1.04, 1.4, -.12)], .032, .02, .12, .16), 'rubber'); union(P, (sx * .72, .10, .02), (sx * .7, .3, .75), .032)
# inside: the hollow the body stood in
P.add(loft([loop3(-.002, -.09), loop3(-.012, -.18), loop3(-.03, -.30), loop3(-.075, -.42), loop3(-.16, -.52), loop3(-.34, -.58), loop3(-.455, -.585)], True), 'dark'); P.add(rbox(.72, .05, .50, .012), 'deck_rib', (0, .165, -.02)); P.add(rail([(-.38, .19, .24), (.38, .19, .24)], .05, .05, .012), 'steel')
for y in np.arange(.36, 1.52, .115): hw = .33 - .10 * max(0, .7 - y); x = np.linspace(-hw, hw, 26); P.add(rail(np.column_stack([x, np.full(26, y), -.285 + .22 * (np.abs(x) / hw) ** 2.6]), .088, .05, .018, 0), 'rubber'); P.add(lathe([(0, 0), (.017, 0), (.017, .012), (.008, .018), (0, .018)], 18, .002), 'brass', (0, y, -.258), R=LZ)
P.add(loop_lathe([(.135, -.02), (.175, -.02), (.175, .02), (.135, .02)], 48, .008), 'steel', (0, 1.72, -.27), R=LZ)
for i in range(9): a = i / 9 * tau + .17; o = np.array([math.cos(a), math.sin(a), 0]); P.add(lathe([(0, 0), (.013, 0), (.013, .03), (.006, .04), (.006, .07), (0, .072)], 12, .001), 'brass', o * .155 + [0, 1.72, -.25], R=look(-o * .5 + [0, 0, 1]))
for sx in (-1, 1): P.add(rail([(sx * .30, 1.50, -.22), (sx * .33, 1.52, -.08), (sx * .27, 1.50, .02)], .06, .045, .014, .06), 'steel'); pad(P, (sx * .26, 1.49, .02), rotm(0, -sx * 50, 0), .09, .07); P.add(hose([(sx * .12, 1.86, -.27), (sx * .2, 2.0, -.24), (sx * .1, 2.12, -.2)], .014, .012, .14, .05), 'rubber')
P.add(rbox(.07, .26, .10, .014), 'graphite', (-.375, 1.16, -.02)); P.add(rbox(.02, .16, .012, .003), 'amber', (-.340, 1.16, .036)); HD = P.mover('mv_pod_handle', (-.335, 1.12, -.01)); HD.add(disc(.024, .06, 24), 'brass', R=LX); HD.add(rail([(0, 0, 0), (.02, .02, .075), (.035, .035, .13)], .024, .03, .008, .03), 'steel'); HD.add(rail([(-.035, .035, .135), (.105, .035, .135)], .032, .032, .012), 'amber')
# four claws that hold the door shut
for i, (x, y) in enumerate(((-.5, 1.80), (.5, 1.80), (-.47, .60), (.47, .60))):
    o = ol(.10, 600); o = o[np.argmin(np.abs(o[:, 1] - y) + 10 * (np.sign(o[:, 0]) != np.sign(x)))]; q, n = spot_on(So(.02), o[0], o[1]); inn = np.array([-math.copysign(1, x), 0, 0]); xa = unit(inn - n * (inn @ n)); R = np.column_stack([xa, np.cross(n, xa), n]); L = F(m, P(q), R=R)
    L.add(prism(octo(.13, .20, .03), .07, .012, 3), 'graphite', (-.03, 0, .012)); L.bolts([(-.07, v, .047) for v in (-.07, .07)], r=.011); [L.add(prism(octo(.09, .035, .008), .10, .008), 'pale', (-.02, v, .06), rot=(0, 0, 0)) for v in (-.078, .078)]
    K = L.mover(f'mv_pod_latch_{i + 1}', (-.03, 0, .075)); K.add(disc(.034, .118, 28), 'brass'); K.add(rail([(-.02, 0, 0), (.045, 0, .028), (.105, 0, .012), (.128, 0, -.040)], .085, .036, .012, .05), 'steel'); K.add(prism(octo(.10, .036, .01), .034, .008), 'rubber', (.128, 0, -.050), rot=(0, 90, 90)); K.add(rail([(.0, 0, .024), (.05, 0, .047), (.098, 0, .034)], .03, .012, .004, .05), 'amber'); K.add(coil(.022, .004, 5, .010, 6, 14), 'steel', (0, .061, 0))

# ---- the maintenance arm on its ring rail
A0 = 128.0; SH = az(A0, RR, 2.80); WR = P(.02, 1.66, .84); L1, L2 = .86, .80; yaw, a1, a2 = ik(SH, WR, L1, L2)
B = W.mover('mv_arm', C + [0, 3.02, 0]); b = F(m, SH, rot=(0, A0, 0), part='mv_arm'); b.add(prism(octo(.24, .17, .035), .15, .014, 3), 'graphite', (0, .24, 0)); b.panel(.16, .10, (0, .24, .075), mat='pale', amber=.5); [b.add(disc(.03, .04, 20), 'steel', (x, .30, z), R=LX) for x in (-.09, .09) for z in (-.05, .05)]
b.add(lathe([(0, .05), (.075, .05), (.085, .07), (.085, .15), (0, .16)], 32, .008), 'steel'); b.add(band(.092, .02, .03, 36, .005), 'brass', (0, .11, 0)); [b.add(rbox(.022, .16, .11, .008), 'graphite', rotm(0, yaw - A0, 0) @ [x, .02, 0], rot=(0, yaw - A0, 0)) for x in (-.085, .085)]
j1 = W.mover('mv_arm_1', SH, R=rotm(0, yaw, 0) @ rotm(a1, 0, 0), parent='mv_arm'); barrel(j1, .062, .13); girder(j1, L1 - .02, .082, .12, .085, 'pale', .05); j1.pipe([(.0, .08, -.072), (0, .4, -.075), (0, .74, -.06)], .011, 'brass', clamps=3); j1.piston((.0, .12, .075), (0, .62, .062), .020)
j2 = j1.mover('mv_arm_2', (0, L1, 0), rot=(a2, 0, 0), parent='mv_arm_1'); barrel(j2, .052, .115); girder(j2, L2 - .06, .064, .09, .06, 'graphite', .04, 'pale'); j2.add(hose([(.0, .06, -.055), (0, .3, -.075), (0, .55, -.06), (0, .74, -.03)], .010, .010, .14, .1), 'rubber')
j3 = W.mover('mv_arm_3', WR, R=look(P(0, 1.64, .42) - WR), parent='mv_arm_2'); j3.add(ball(.046, 30), 'steel'); j3.add(band(.048, .012, .02, 32, .003), 'brass'); j3.add(lathe([(0, .03), (.045, .03), (.055, .05), (.055, .10), (.085, .13), (.085, .155), (0, .155)], 40, .006), 'pale')
j3.add(loop_lathe([(.088, .14), (.142, .14), (.150, .155), (.150, .185), (.136, .20), (.100, .20), (.088, .19)], 64, .006), 'steel'); j3.add(loop_lathe([(.150, .150), (.160, .152), (.160, .178), (.150, .18)], 64, .003), 'brass')
for i in range(3): a = i / 3 * tau; o = np.array([math.cos(a), 0, math.sin(a)]); j3.add(rail([o * .06 + [0, .12, 0], o * .175 + [0, .13, 0], o * .185 + [0, .20, 0]], .02, .016, .005, .03), 'graphite'); j3.add(lathe([(0, 0), (.020, 0), (.022, .012), (.012, .026), (0, .028)], 18, .003), 'rubber', o * .185 + [0, .20, 0])
ga = F(m, j3.p, R=j3.R, part='glow_arm'); m.parts['glow_arm'] = Part(j3.p, euler(j3.R), 'mv_arm_3'); ga.add(loop_lathe([(.104, .196), (.132, .196), (.132, .204), (.104, .204)], 64, .002), 'glow_lamp')
j3.add(lathe([(0, .155), (.03, .155), (.03, .17), (.022, .185), (.02, .175), (0, .172)], 24, .003), 'gun')
W.mark('arm_pose', SH, yaw=yaw, a1=a1, a2=a2, az=A0, l1=L1, l2=L2)

# ---- cables overhead, sagging to each mount
for p in (55, 121, -55, -121, 152, -150): a = az(p, .7, 3.22); b = az(p + g.uniform(-8, 8), 1.86, 2.62); m.add(tube(hang(a, b, g.uniform(.05, .16)), .013, 8, 0), 'rubber'); m.add(tube(hang(a + [.05, 0, .03], b + [.05, 0, 0], g.uniform(.05, .13)), .009, 7, 0), 'rubber')
for p in (152, -152): s = seg(p, 1.93); s.add(prism(octo(.36, 1.0, .06), .14, .018, 3), 'pale', (0, 1.5, -.16)); s.panel(.24, .5, (0, 1.62, -.09), mat='graphite', inset=.04, amber=.3); s.add(prism(LOW, .5, .016, 3), 'graphite', R=SIDE); s.panel(.36, .2, (0, .4, .001), mat='pale')

# ---- lamps, lights, markers
def lamp(p, n, e=1.0): m.lamp(az(p, 1.535, .155), p, n, e)
lamp(-33, 1); lamp(148, 2, .8); lamp(104, 3, .55)
aim(m, 'spot_key', az(0, .15, 3.0), P(0, 1.25, .3), energy=3.4, range=5, angle=34, color='#ffdcb4', fog=1.2); q = az(12, RR - .02, 2.94); hd = F(m, q, R=look(np.array([.05, .3, -3.9]) - q)); hd.add(lathe([(0, -.10), (.045, -.10), (.075, -.03), (.088, .05), (.070, .05), (.055, .0), (0, -.01)], 28, .004), 'graphite'); F(m, q, R=hd.R, part='glow_room').add(disc(.055, .008, 24), 'glow_lamp'); m.add(rail([q - hd.R @ [0, .08, 0], az(12, RR, 3.03)], .03, .03, .006, 0), 'steel'); aim(m, 'spot_room', q + hd.R @ [0, .05, 0], (.05, .3, -3.9), energy=3.0, range=5, angle=56, color='#ffd9ac', fog=.5)
aim(m, 'spot_body', az(-20, .5, 3.05), az(-55, 1.8, 1.3), energy=1.8, range=4, angle=30, color='#ffd2a0'); m.mark('omni_pod', P(0, 2.02, .12), energy=.30, range=1.4, color='#b9d2e8', fog=0, specular=.8)
m.mark('probe_a', C + [0, 1.7, 0], size=[5.2, 3.8, 5.4])
m.mark('eye_pod', P(0, 1.68, -.02), (0, 180, 0)); m.mark('stand_pod', (0, 0, -3.75), (0, 180, 0)); hand(m, 'hand_glass', P(-.06, 1.60, .355), (0.08, 1, .05), (0, 0, -1)); m.mark('use_release', P(0, .19, .0), (0, 180, 0)); hand(m, 'hand_release', P(-.30, 1.175, .115), (0, -.1, 1), (0, 1, 0)); m.mark('fx_frost', P(0, 1.63, .36), (0, 180, 0), kind='frost'); 
for i, q in enumerate(((-.62, .16, .30), (.62, .16, .30), (0, 2.30, .10))): m.mark(f'fx_steam_{i + 1}', P(*q), (0, 180, 0), kind='steam')
m.mark('use_room_door', (0, 0, -1.2), (0, 180, 0)); m.mark('snd_room', C + [0, 1.5, 0], cue='bed_pod', db=-4, range=9); m.mark('snd_lamp', az(-33, 1.5, .3), cue='hum_lamp', db=-14, range=3)
ways(m, 'a', [(.55, 0, -.6), az(40, 1.35), az(100, 1.35), az(140, 1.35), az(-140, 1.35), az(-90, 1.35), az(-40, 1.35)], links={6: ['way_a1'], 0: ['way_a7']}); ways(m, 'b', [az(-70, 1.45, .2), az(-72, 1.85, .84), az(-74, 1.95, 2.0), az(-74, 1.2, 3.0)], ['wall', 'wall', 'wall', 'ceiling'], [(.9, 0, -.2), (.9, .3, -.2), (.9, 0, -.2), (0, -1, 0)], links={0: ['way_a6']})
# ---- what Noah bumps into
m.mark('path', (0, 0, 0), pts=[[0, 0], [0, -1.5], [0, -4.0]]); m.solid(prism([(-.74, .05), (.74, .05), (.74, -1.7), (-.74, -1.7)], .1, 0), (0, -.05, 0), rot=(90, 0, 0)); m.solid(prism([(math.cos(a) * 1.6, math.sin(a) * 1.6) for a in np.linspace(0, tau, 28, endpoint=False)], .1, 0), C - [0, .05, 0], rot=(90, 0, 0))
for p in range(33, 330, 12): s = seg(p, 1.50); m.solid(rbox(.36, 2.6, .06, 0), s(0, 1.3, -.03), R=s.R)
for s in (-1, 1): m.solid(rbox(.06, 2.6, 1.7, 0), (s * .755, 1.3, -.83))
chunk(m, 2.8); m.save()
