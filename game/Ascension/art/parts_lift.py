"""
The lift between the approach and the crown. low() goes into the approach, top() into the crown; Bow.cs moves the parts.

What moves (all heights in metres above the approach's floor, the crown lies RISE higher):
  mv_lift          the pad with its drum, from 0 to RISE
  mv_lift_s1 s2 s3 three stages of four posts, a third of the way each; s3 carries the ring of rail that comes up round him, RAIL high
  mv_lift_lid      the floor that fills the hole when the pad has gone: waits at LID, comes up to 0
  mv_lift_weight   the counterweight: goes down as he goes up, WEIGHT of his way
  mv_lift_wheel, mv_lift_pinion   the winding gear behind the slots, seen as he passes. Turn about x
  glow_shaft_NN    rings of light in the wall of the shaft, one part each, so that light can run up with him
  mv_iris_N        ten blades in the crown's floor. Turn about y round their pivots by IRIS degrees to shut
  mv_gate          the piece of rail that shuts the way to the open shaft. Turns about y round the shaft by GATE degrees to open
"""
from parts_bow import *
from parts_bow import _head
from kit import Part
RISE, PAD, WALL, RAIL, LID, WEIGHT = 5.2, .64, .90, .96, -.47, .80
BLADES, IRIS, GATE, R_IN, R_OUT, PIVOT = 10, 46., 105., .672, .990, .860
UP = np.array([0, 1., 0])
def on(c, a, r, y=0): a = math.radians(a); return np.asarray(c, float) + [math.sin(a) * r, y, math.cos(a) * r]
def ring_arc(r0, r1, y0, y1, a0, a1, b=.004, seg=None): return loop_lathe([(r0, y0), (r1, y0), (r1, y1), (r0, y1)], seg or max(4, int(abs(a1 - a0) / 4)), b, a1 - a0), (0, a0, 0)
def face(a, tilt=0): return rotm(0, a + 180, 0) @ rotm(tilt, 0, 0)                      # +z looks at the middle of the shaft

# ---------------------------------------------------------------- cutting a round way through what is already there
def cut(p, c, r, y0, y1, n=32):
    """What is left of a piece outside an upright round hole. None when nothing is."""
    q = p.V - np.asarray(c, float)[None]; t = q[p.T]; lo, hi = t.min(1), t.max(1); near = (lo[:, 0] < r) & (hi[:, 0] > -r) & (lo[:, 2] < r) & (hi[:, 2] > -r) & (lo[:, 1] < y1) & (hi[:, 1] > y0)
    if not near.any(): return p
    a = (np.arange(n) + .5) / n * tau; planes = [(np.array([math.cos(k), 0, math.sin(k)]), r * math.cos(tau / 2 / n)) for k in a] + [(np.array([0, 1., 0]), y1), (np.array([0, -1., 0]), -y0)]; data = np.concatenate([p.V, p.N, p.W[:, None], p.U], 1).astype(float); new = []; keep = ~near; off = np.asarray(c, float)
    for i in np.where(near)[0]:
        rem = [data[k] for k in p.T[i]]; out = []
        for nn, d in planes:
            s = [(v[:3] - off) @ nn - d for v in rem]; A, B = [], []
            for k in range(len(rem)):
                u, v, su, sv = rem[k], rem[(k + 1) % len(rem)], s[k], s[(k + 1) % len(rem)]
                (A if su > 0 else B).append(u)
                if (su > 0) != (sv > 0): w = u + (v - u) * (su / (su - sv)); A.append(w); B.append(w)
            if len(A) > 2: out.append(A)
            rem = B
            if len(rem) < 3: break
        if len(rem) < 3: keep[i] = True; continue                         # it only came close
        for poly in out:
            for k in range(1, len(poly) - 1): new += [poly[0], poly[k], poly[k + 1]]
    if keep.all(): return p
    m = len(p.V); T = p.T[keep]
    if new: nv = np.array(new); data = np.concatenate([data, nv]); T = np.concatenate([T, m + np.arange(len(nv)).reshape(-1, 3)])
    if not len(T): return None
    used, inv = np.unique(T, return_inverse=True); d = data[used]; return Piece(d[:, :3], inv.reshape(-1, 3), d[:, 3:6], d[:, 6], d[:, 7:9])
def clear(m, c, r, y0, y1):
    """Take everything that stands still out of an upright round hole."""
    hit = 0
    for n, pt in m.parts.items():
        if n.startswith(('mv_', 'glow_lamp')) or n.endswith('-colonly'): continue
        for mt, l in pt.by.items():
            k = []
            for p, rn, w in l:
                q = cut(p, c, r, y0, y1); hit += q is not p
                if q is not None: k.append((q, rn, w))
            l[:] = k
    return hit

# ---------------------------------------------------------------- the pad, seen and touched from close by
def pad(m, c):
    m.part('mv_lift', c); add = lambda p, mt, at=(0, 0, 0), **k: m.add(p, mt, c + np.asarray(at, float), **k)
    add(lathe([(0, -.10), (.600, -.10), (.640, -.062), (.640, -.003), (.637, 0), (.606, 0), (.606, -.032), (.545, -.032), (.545, 0), (0, 0)], 96, .002, n=1), 'gun'); add(hoop(.628, .008, .003, 96), 'glow_amber', UP * .0012)
    for i in range(6): add(prism(sector(.135, .532, i * 60 + .8, i * 60 + 59.2, 9), .007, .002, 1), 'deck_rib' if i % 2 else 'deck', UP * .001, rot=(-90, 0, 0)); a = i * 60; [add(_head(.0085), 'steel', on((0, 0, 0), a + d, .502, .0035)) for d in (-25, 25)]; add(rbox(.050, .002, .008, .0008, 1), 'amber', on((0, 0, 0), a, .505, .0050), rot=(0, a, 0)) if i % 2 == 0 else None
    add(lathe([(.124, 0), (.124, .006), (.096, .010), (.090, .006), (.050, .006), (.044, .010), (0, .010)], 48, .0015), 'steel'); add(hoop(.114, .006, .003, 48), 'glow_amber', UP * .0078)
    for i in range(48): a = i * 7.5; add(rbox(.005, .003, .016, .001, 1), 'steel', on((0, 0, 0), a, .5755, -.0315), rot=(0, a, 0), rnd=.4)                                   # what lies in the groove when the rail has gone up
    # ---- the drum underneath: what the rail sinks into, and the gear that climbs the rack
    add(lathe([(0, -.42), (.42, -.42), (.46, -.405), (.46, -.400), (.585, -.400), (.612, -.38), (.612, -.10), (0, -.10)], 80, .006), 'graphite'); add(hoop(.617, .010, .018, 80, .002), 'steel', UP * -.130); add(hoop(.617, .010, .018, 80, .002), 'steel', UP * -.362); add(hoop(.6145, .006, .007, 80), 'glow_amber', UP * -.238)
    for i in range(18): a = i * 20 + 10; add(rbox(.030, .080, .020, .004), 'gun' if i % 3 else 'pale', on((0, 0, 0), a, .616, -.186), rot=(0, a, 0)); add(rbox(.030, .080, .020, .004), 'gun', on((0, 0, 0), a, .616, -.298), rot=(0, a, 0))
    for s in (-1, 1): add(rbox(.17, .20, .085, .010), 'gun', (-.660, -.235, s * .20)); add(rbox(.05, .23, .10, .008), 'steel', (-.735, -.235, s * .20)); [add(lathe([(0, -.012), (.026, -.012), (.026, .012), (0, .012)], 22, .003), 'chrome', (-.752, -.235 + d, s * .20), R=look((0, 0, 1))) for d in (-.080, .080)]
    add(rbox(.18, .22, .17, .014), 'graphite', (-.640, -.235, 0)); add(lathe([(0, -.040), (.050, -.040), (.050, .040), (0, .040)], 14, .004), 'brass', (-.735, -.235, 0), R=look((0, 0, 1)))
    # ---- the little desk at his back: a lamp-lit dial that shows how high he is
    q = c + [-.455, 0, 0]; m.add(lathe([(0, 0), (.040, 0), (.040, .008), (.022, .020), (.018, .05), (.015, .86), (.022, .88), (.022, .92), (0, .92)], 28, .002), 'gun', q); k = F(m, q + [.0, .955, 0], R=rotm(0, 90, 0) @ rotm(-50, 0, 0)); k.add(plate(.17, .13, .03, .02, .006), 'graphite'); dial(k, .034, (-.036, .008, .016)); [jewel(k, (.040, .030 - i * .030, .016), .0075, True, 'glow_amber' if i else 'glow_white') for i in range(3)]
    # ---- three stages of posts, and the ring of rail that lies flush in the floor until it is wanted
    for i, (r, h) in enumerate(((.0165, .345), (.0130, .350), (.0095, .355))):
        m.part(f'mv_lift_s{i + 1}', c, parent='mv_lift')
        for a in (45, 135, 225, 315):
            p = on(c, a, .5755, -.034 - .002 * i); m.add(tube([p - UP * h, p], r, 18, 0), ('gun', 'steel', 'chrome')[i])
            if i < 2: m.add(lathe([(r * .72, -.010), (r * 1.12, -.010), (r * 1.12, 0), (r * .72, 0)], 18, .0015), 'brass', p, wear=.5)
    m.add(loop_lathe([(.5530, -.031), (.5980, -.031), (.5980, -.0005), (.5530, -.0005)], 96, .010, n=4), 'chrome', c); m.add(loop_lathe([(.5600, -.0012), (.5910, -.0012), (.5910, .0006), (.5600, .0006)], 96, .0004, n=1), 'leather', c); m.add(hoop(.5545, .0035, .0045, 96), 'glow_amber', c + UP * -.0235)
    for a in (45, 135, 225, 315): m.add(lathe([(.009, -.052), (.017, -.052), (.022, -.034), (.022, -.029), (.009, -.029)], 20, .002), 'gun', on(c, a, .5755))
    m.body()

def floor_lid(m, c):
    """Comes up behind him, so that there is never a hole in the floor."""
    m.part('mv_lift_lid', c); m.add(lathe([(0, -.030), (.630, -.030), (.648, -.018), (.648, -.002), (.645, 0), (0, 0)], 88, .002, n=1), 'gun', c); m.add(hoop(.634, .008, .003, 88), 'glow_amber', c + UP * .0012)
    for i in range(6): m.add(prism(sector(.10, .605, i * 60 + .7, i * 60 + 59.3, 9), .006, .002, 1), 'deck' if i % 2 else 'deck_rib', c + UP * .001, rot=(-90, 0, 0)); [m.add(_head(.0085), 'steel', on(c, i * 60 + d, .575, .0035)) for d in (-26, 26)]
    m.add(lathe([(.088, 0), (.088, .005), (.066, .008), (0, .008)], 40, .001), 'steel', c)
    for a in (0, 120, 240): m.add(tube([on(c, a, .48, -.48), on(c, a, .48, -.02)], .014, 16, 0), 'chrome'); m.add(lathe([(.014, -.06), (.030, -.06), (.040, -.030), (.014, -.030)], 20, .003), 'gun', on(c, a, .48))
    m.body()

# ---------------------------------------------------------------- the shaft
SLOTS = [(a, y0, y1) for y0, y1 in ((2.62, 3.44), (3.88, 4.72)) for a in (62, 90, 118)]; SLOT = 15.
def wall_(m, c):
    """A lined shaft with three tall slots on the side he looks out of, low and high. Below 2.36 it is open to the approach."""
    m.add(ring_arc(.90, .97, -.02, 5.07, 154, 386, .006)[0], 'graphite', c, rot=(0, 154, 0)); m.add(ring_arc(.90, .97, 2.36, 5.07, 24, 41, .004)[0], 'graphite', c, rot=(0, 24, 0)); m.add(ring_arc(.90, .97, 2.36, 5.07, 139, 156, .004)[0], 'graphite', c, rot=(0, 139, 0)); cols = [(41, 62 - SLOT / 2)] + [(62 + SLOT / 2, 90 - SLOT / 2), (90 + SLOT / 2, 118 - SLOT / 2), (118 + SLOT / 2, 139)]
    for a0, a1 in cols: p, r = ring_arc(.90, .97, 2.36, 5.07, a0, a1, .004); m.add(p, 'graphite', c, rot=r)
    for a in (62, 90, 118):
        for y0, y1 in ((2.36, 2.62), (3.44, 3.88), (4.72, 5.07)): p, r = ring_arc(.90, .97, y0, y1, a - SLOT / 2, a + SLOT / 2, .004); m.add(p, 'graphite', c, rot=r)
    for a, y0, y1 in SLOTS:                                                     # frames and glass
        h = SLOT / 2; P = [on(c, a - h, .902, y0), on(c, a + h, .902, y0), on(c, a + h, .902, y1), on(c, a - h, .902, y1)]
        for i in range(4):
            q0, q1 = P[i], P[(i + 1) % 4]; L = [q0, q1] if i % 2 else [on(c, a + (d if i == 0 else -d), .898, y0 if i == 0 else y1) for d in np.linspace(-h, h, 5)]; m.add(rail(L, .026, .022, .005, 0), 'steel')
        [m.add(_head(.008), 'gun', on(c, a + d * (h + 1.6), .899, y), R=face(a)) for d in (-1, 1) for y in (y0 + .06, y1 - .06)]
    m.part('mv_glass_lift'); [m.add(lathe([(.935, y0 - .005), (.935, y1 + .005)], 5, 0, SLOT), 'glass', c, rot=(0, a - SLOT / 2, 0)) for a, y0, y1 in SLOTS]; m.body()
    # ---- rings: where he stands, the lip over his head, and light let into the wall every half metre
    m.add(loop_lathe([(.6535, -.05), (.86, -.05), (.86, .0), (.6535, .0)], 96, .005), 'steel', c); m.add(hoop(.664, .008, .006, 96, .001), 'rubber', c + UP * -.001); m.add(hoop(.760, .010, .003, 96), 'amber', c + UP * .001); m.add(ring_arc(.86, 1.0, -.05, -.002, 154, 386)[0], 'gun', c, rot=(0, 154, 0))
    p, r = ring_arc(.735, .99, 2.29, 2.37, 26, 154, .008); m.add(p, 'gun', c, rot=r); p, r = ring_arc(.742, .752, 2.284, 2.292, 28, 152, 0); m.add(p, 'glow_amber', c, rot=r); p, r = ring_arc(.728, .738, 2.31, 2.35, 27, 153, .002); m.add(p, 'chrome', c, rot=r)
    for i, y in enumerate(np.arange(.42, 5.0, .46)):
        a0, a1 = (156, 384) if y < 2.4 else (0, 360); m.add(loop_lathe([(.888, y - .022), (.902, y - .022), (.902, y + .022), (.888, y + .022)], 72, .003, a1 - a0), 'dark', c, rot=(0, a0, 0)); m.part(f'glow_shaft_{i:02d}', c + UP * y); m.add(loop_lathe([(.8855, y - .0045), (.892, y - .0045), (.892, y + .0045), (.8855, y + .0045)], 72, 0, a1 - a0), 'glow_amber', c, rot=(0, a0, 0)); m.body()
    # ---- ribs and covers
    for a in (156.5, 183, 209, 331, 357, 383.5): m.add(rail([on(c, a, .880, .02), on(c, a, .880, 5.05)], .050, .036, .007, 0), 'gun'); [m.add(_head(.0095), 'steel', on(c, a, .861, y), R=face(a)) for y in np.arange(.22, 5.0, .46)]
    for a in (42, 76, 104, 138): m.add(rail([on(c, a, .880, 2.40), on(c, a, .880, 5.05)], .044, .036, .007, 0), 'gun'); [m.add(_head(.0085), 'steel', on(c, a, .861, y), R=face(a)) for y in np.arange(2.52, 5.0, .46)]
    k = 0
    for a in (170, 196, 344, 370):
        for y in np.arange(.65, 4.9, .46): k += 1; f = F(m, on(c, a, .897, y), R=face(a)); mt = ('pale', 'graphite', 'graphite', 'dark')[(k * 7 + int(y * 3)) % 4]; f.panel(.262, .350, (0, 0, 0), mat=mt, t=.012, c=.035, inset=.026 if k % 3 == 0 else 0, amber=.35 if k % 7 == 3 else 0)
    # ---- what he can read on the way: a strip of small lamps and dials by the rack
    for i, y in enumerate((1.34, 2.72, 3.64, 4.56)): f = F(m, on(c, 312, .885, y), R=face(312)); f.panel(.20, .30, (0, 0, 0), mat='graphite', t=.016, c=.03); dial(f, .040, (0, .066, .018), rim='brass'); display(f, .125, .046, ('rows', 'level', 'bars', 'wave')[i], (0, -.024, .017), 'gun'); [jewel(f, (-.045 + j * .030, -.090, .018), .0060, j != i % 4, 'glow_amber' if j else 'glow_white') for j in range(4)]
    for dy in (.0,): m.pipe([on(c, 322, .870, .10), on(c, 322, .870, 4.98)], .016, 'copper', clamps=9, ends=False); m.pipe([on(c, 326, .872, .10), on(c, 326, .872, 4.98)], .011, 'rubber', clamps=9, ends=False)
    # ---- rack and rails, and the rods of the counterweight
    for s in (-1, 1): p = c + [-.800, 0, s * .20]; m.add(rail([p + [0, -.86, 0], p + [0, 4.90, 0]], .050, .060, .008, 0), 'steel'); m.add(rail([p + [.031, -.86, 0], p + [.031, 4.90, 0]], .016, .022, .003, 0), 'chrome')
    m.add(rail([c + [-.822, -.86, 0], c + [-.822, 4.90, 0]], .11, .030, .006, 0), 'graphite')
    for y in np.arange(-.80, 4.88, .068): m.add(prism([(-.017, -.024), (.017, -.013), (.017, .013), (-.017, .024)], .070, .003, 1), 'gun', c + [-.792, y, 0], rnd=.4)
    for d in (-5.6, 5.6): m.add(tube([on(c, 238 + d, .852, .04), on(c, 238 + d, .852, 4.96)], .0085, 12, 0), 'chrome'); m.add(tube([on(c, 238 + d * 1.75, .862, .04), on(c, 238 + d * 1.75, .862, 4.96)], .0055, 8, 0), 'rubber')
    w = on(c, 238, .820, 4.44); R = face(238); m.part('mv_lift_weight', w); put = lambda p, mt, at=(0, 0, 0), RR=None: m.add(p, mt, w + R @ np.asarray(at, float), R=R if RR is None else R @ RR)
    put(plate(.250, .600, .050, .035, .007), 'gun'); [put(plate(.226, .118, .030, .018, .005), 'pale' if i % 2 else 'graphite', (0, -.215 + i * .1435, .028)) for i in range(4)]; put(rbox(.030, .540, .014, .003), 'steel', (0, 0, .046)); [put(_head(.011), 'steel', (0, y, .052), RR=LZ) for y in (-.24, 0, .24)]
    [put(rbox(.050, .050, .044, .006), 'steel', (s * .083, y, -.020)) for s in (-1, 1) for y in (-.325, .325)]; put(prism([(-.060, -.03), (.060, -.03), (.020, .05), (-.020, .05)], .026, .004), 'gun', (0, .33, 0)); put(plate(.040, .018, .003, .004, .001), 'amber', (.075, .215, .0445)); m.body()

def teeth(m, g, r, n, h, w0, w1, t, mat):
    """A ring of teeth in the plane across x."""
    p = prism([(-w0 / 2, -.004), (w0 / 2, -.004), (w1 / 2, h), (-w1 / 2, h)], t, .0018, 1)
    for k in range(n): a = k * tau / n; d = np.array([0, math.sin(a), math.cos(a)]); e = np.array([0, math.cos(a), -math.sin(a)]); m.add(p, mat, g + d * r, R=np.column_stack([e, d, np.cross(e, d)]), rnd=.5)
def works(m, c):
    """Behind the slots: the winding gear low down, and a nest of lit fibre above it. Each in a casing that closes on the wall of the shaft."""
    xa, x0, x1, z = c[0] + .58, c[0] + .985, c[0] + 1.62, c[2]; xm = (xa + x1) / 2
    for y0, y1 in ((2.50, 3.52), (3.80, 4.80)):                              # casing: back, two sides, floor and roof
        ym = (y0 + y1) / 2; m.add(rbox(.03, y1 - y0, 1.62, .008), 'graphite', (x1, ym, z))
        for p, at in [(rbox(x1 - xa, y1 - y0, .03, .008), (xm, ym, z + s * .81)) for s in (-1, 1)] + [(rbox(x1 - xa, .03, 1.62, .008), (xm, y, z)) for y in (y0, y1)]: m.add(cut(p.moved(at), c, .955, 0, 9), 'graphite')
        f = F(m, (x1 + .015, ym, z), rot=(0, 90, 0)); [f.panel(.72, y1 - y0 - .16, (s * .39, 0, 0), mat='pale' if (s > 0) == (y0 < 3) else 'graphite', t=.02, c=.08, inset=.05, amber=.12 if s > 0 else 0) for s in (-1, 1)]
    f = F(m, (x1 - .33, 2.484, z), rot=(90, 0, 0)); f.panel(.50, 1.30, (0, 0, 0), mat='graphite', t=.018, c=.07, inset=.05)
    # ---- the winding gear
    g = np.array([x0 + .30, 3.02, z - .06]); m.part('mv_lift_wheel', g); A = look((1, 0, 0))
    m.add(loop_lathe([(.345, -.026), (.4085, -.026), (.4085, .026), (.345, .026)], 90, .004), 'steel', g, R=A); teeth(m, g, .4085, 60, .036, .025, .013, .052, 'steel'); m.add(loop_lathe([(.328, -.018), (.352, -.034), (.366, -.034), (.366, .034), (.352, .034), (.328, .018)], 80, .004), 'gun', g, R=A); m.add(lathe([(0, -.05), (.085, -.05), (.10, -.03), (.10, .03), (.085, .05), (0, .05)], 40, .006), 'brass', g, R=A); m.add(hoop(.338, .006, .005, 80), 'glow_amber', g + [-.036, 0, 0], R=A)
    for i in range(6): a = i * tau / 6; d = np.array([0, math.sin(a), math.cos(a)]); m.add(rail([g + d * .08, g + d * .345], .030, .052, .007, 0), 'pale' if i % 3 == 0 else 'gun'); m.add(_head(.011), 'steel', g + d * .359 + [-.034, 0, 0], R=look((-1, 0, 0)))
    [m.add(_head(.012), 'steel', g + [-.05, math.sin(a) * .062, math.cos(a) * .062], R=look((-1, 0, 0))) for a in np.linspace(0, tau, 6, endpoint=False)]
    q = g + [0, .110, .541]; m.part('mv_lift_pinion', q); m.add(lathe([(0, -.034), (.104, -.034), (.104, .034), (0, .034)], 34, .004), 'brass', q, R=A); teeth(m, q, .104, 17, .034, .024, .013, .068, 'brass'); m.add(lathe([(0, -.060), (.040, -.060), (.040, .060), (0, .060)], 24, .004), 'steel', q, R=A); m.add(rbox(.010, .020, .110, .003, 1), 'gun', q + [-.062, 0, 0]); m.body()
    m.add(lathe([(0, 0), (.16, 0), (.16, .20), (.13, .235), (0, .235)], 44, .008), 'pale', q + [.055, 0, 0], R=A); [m.add(hoop(.165, .012, .014, 44, .003), 'gun', q + [.09 + i * .042, 0, 0], R=A) for i in range(4)]; m.add(tube([g + [-.02, 0, 0], g + [.30, 0, 0]], .045, 20, 0), 'steel'); m.add(lathe([(.045, 0), (.11, 0), (.11, .05), (.045, .07)], 30, .005), 'graphite', g + [.31, 0, 0], R=look((-1, 0, 0)))
    for s in (-1, 1): m.pipe([(x1 - .05, 2.54, z + s * .68), (x1 - .05, 3.30, z + s * .68), (x1 - .05, 3.44, z + s * .30)], .020, 'copper' if s > 0 else 'brass', .10, 2)
    m.add(rbox(.012, .030, .90, .003, 1), 'glow_lamp', (x0 + .10, 3.475, z)); m.add(rail([(x0 + .10, 3.492, z - .48), (x0 + .10, 3.492, z + .48)], .05, .020, .005, 0), 'gun'); m.mark('omni_lift_gear', (x0 + .12, 3.36, z), energy=.5, range=1.5, color='#ffc68c', fog=0)
    # ---- the nest of fibre
    r = np.random.default_rng(5)
    for i in range(9): zz = z - .66 + i * .165; f = F(m, (x1 - .018, 4.30, zz), rot=(0, -90, 0)); f.panel(.145, .84, (0, 0, 0), mat='graphite' if i % 3 else 'pale', t=.014, c=.02); [jewel(f, (-.045 + (j % 4) * .030, -.34 + (j // 4) * .062, .016), .0055, r.random() < .8, 'glow_amber' if r.random() < .8 else 'glow_white') for j in range(48)]
    for i in range(26):
        z0, z1 = z + r.uniform(-.62, .62), z + r.uniform(-.62, .62); xa, xb = x0 + r.uniform(.10, .42), x0 + r.uniform(.10, .42); P = np.array([(xa, 3.83, z0), (xa + r.uniform(-.05, .05), 4.08, z0 + r.uniform(-.06, .06)), ((xa + xb) / 2, 4.30, (z0 + z1) / 2 + r.uniform(-.12, .12)), (xb, 4.55, z1 + r.uniform(-.06, .06)), (xb, 4.79, z1)]); m.add(tube(P, r.uniform(.0035, .0065), 7, .16, 6), 'glow_fibre' if i % 3 else 'copper')
    for y in (3.845, 4.755): m.add(rbox(.42, .035, 1.36, .006), 'gun', (x0 + .27, y, z)); [m.add(rbox(.016, .012, .060, .002, 1), 'brass', (x0 + .07, y + (.022 if y < 4 else -.022), zz)) for zz in np.arange(z - .6, z + .61, .10)]

def way_in(m, c):
    """The invisible wall along the path would hold him off the pad: open it over 1.6 m, and lay a floor under the step between path and pad."""
    w = m.parts.get('walls-colonly')
    for mt, l in (w.by.items() if w else ()):
        k = [(cut(p, c + [.95, 0, 0], .82, .002, 3.2), r, q) for p, r, q in l]; l[:] = [t for t in k if t[0] is not None]
    m.solid(Piece([(c[0] - .1, 0, c[2] - .97), (c[0] - .1, 0, c[2] + .97), (c[0] + 1.25, 0, c[2] + .97), (c[0] + 1.25, 0, c[2] - .97)], [(0, 1, 2), (0, 2, 3)]))
def low(m, c):
    """Everything of the lift that belongs to the approach."""
    c = np.asarray(c, float); n = clear(m, c, .80, -1.12, -.02) + clear(m, c, 1.02, 2.27, 5.30) + clear(m, c + [1.11, 0, 0], .97, 2.47, 4.83)
    # ---- the well
    m.add(loop_lathe([(.72, -1.08), (.78, -1.08), (.78, -.045), (.72, -.045)], 64, .004), 'dark', c); m.add(lathe([(0, -1.09), (.77, -1.09), (.77, -1.06), (0, -1.06)], 48, .004), 'dark', c); [m.add(hoop(.724, .022, .030, 64, .004), 'gun', c + UP * y) for y in (-.28, -.54, -.80)]; m.add(hoop(.716, .006, .007, 64), 'glow_amber', c + UP * -.115)
    m.solid(flip(lathe([(.88, 2.34), (.88, 5.12)], 24, 0)), c)                 # so that a camera behind him stays in the shaft
    pad(m, c); floor_lid(m, c); wall_(m, c); works(m, c); return n

# ---------------------------------------------------------------- the crown's floor
def holed(P, c, r, t, n=48):
    """A flat plate t thick, its top at y = 0: the outline P (x, z) with a round hole at c."""
    P = [np.asarray(p, float) for p in P]; ar = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(P, P[1:] + P[:1])); P = P if ar > 0 else P[::-1]; H = [np.array([c[0] + math.cos(-a) * r, c[1] + math.sin(-a) * r]) for a in np.linspace(0, tau, n, endpoint=False)]; i, j = min(((i, j) for i in range(len(P)) for j in range(len(H))), key=lambda k: np.linalg.norm(P[k[0]] - H[k[1]])); Q = P[:i + 1] + H[j:] + H[:j + 1] + P[i:]
    V, T = np.array(Q), []; ix = list(range(len(Q)))                       # ears, one after another
    cr = lambda a, b, d: (b[0] - a[0]) * (d[1] - a[1]) - (b[1] - a[1]) * (d[0] - a[0])
    while len(ix) > 3:
        for k in range(len(ix)):
            a, b, d = ix[k - 1], ix[k], ix[(k + 1) % len(ix)]
            if cr(V[a], V[b], V[d]) <= 1e-10: continue
            o = [q for q in ix if q not in (a, b, d) and min(np.abs(V[q] - V[a]).max(), np.abs(V[q] - V[b]).max(), np.abs(V[q] - V[d]).max()) > 1e-9]; w = V[o]
            if len(o) and ((((V[b][0] - V[a][0]) * (w[:, 1] - V[a][1]) - (V[b][1] - V[a][1]) * (w[:, 0] - V[a][0])) >= -1e-12) & (((V[d][0] - V[b][0]) * (w[:, 1] - V[b][1]) - (V[d][1] - V[b][1]) * (w[:, 0] - V[b][0])) >= -1e-12) & (((V[a][0] - V[d][0]) * (w[:, 1] - V[d][1]) - (V[a][1] - V[d][1]) * (w[:, 0] - V[d][0])) >= -1e-12)).any(): continue
            T.append((a, b, d)); ix.pop(k); break
        else: break
    if len(ix) == 3: T.append(tuple(ix))
    T = np.array(T); m = len(V); top = np.stack([V[:, 0], np.zeros(m), V[:, 1]], 1); low_ = top - [0, t, 0]; side = []; k = len(P); out = [Piece(top, T[:, ::-1], np.repeat([[0, 1., 0]], m, 0)), Piece(low_, T, np.repeat([[0, -1., 0]], m, 0))]
    for L in (P, H):
        for a, b in zip(L, L[1:] + L[:1]): d = np.array([b[1] - a[1], 0, a[0] - b[0]]); out.append(Piece([(a[0], 0, a[1]), (b[0], 0, b[1]), (b[0], -t, b[1]), (a[0], -t, a[1])], [(0, 1, 2), (0, 2, 3)], np.repeat(unit(d)[None], 4, 0)))
    p = join(*out); e = p.V[p.T]; f = np.cross(e[:, 1] - e[:, 0], e[:, 2] - e[:, 0]); bad = (f * p.N[p.T[:, 0]]).sum(1) < 0; p.T[bad] = p.T[bad][:, ::-1]; return p
def blade():
    """One blade as it lies when the way is open, its pivot at angle 0: (x, z) outline."""
    A = np.radians(np.linspace(-9, 104, 34)); w = np.clip((np.degrees(A) - 88) / 16, 0, 1); out = [(math.sin(a) * (R_OUT - .20 * k ** 2), math.cos(a) * (R_OUT - .20 * k ** 2)) for a, k in zip(A, w)]; inn = [(math.sin(a) * R_IN, math.cos(a) * R_IN) for a in A[::-1]]; return out + inn
def top(m, c, sector_, gap, LA):
    """The hole in the crown's floor, the iris that shuts it, and the rail round it. Heights are the crown's own."""
    c = np.asarray(c, float); xz = (c[0], c[2]); P = [(math.sin(LA + a) * r, math.cos(LA + a) * r) for r, s in ((2.45, 1), (1.08, -1)) for a in np.linspace(-gap, gap, 15)[::s]]
    m.add(holed([(math.sin(a) * 2.9, math.cos(a) * 2.9) for a in np.linspace(0, tau, 72, endpoint=False)], xz, .86, .18), 'dark', (0, -.12, 0)); m.add(holed(P, xz, .80, .018), 'deck'); m.bolts([on(c, a, .90, 0) for a in range(15, 375, 30)], UP, .010, .003)
    m.add(loop_lathe([(.80, -.38), (.86, -.38), (.90, -.20), (.90, -.105), (.845, -.105), (.845, -.19)], 72, .004), 'dark', c); m.add(loop_lathe([(.80, -.105), (1.05, -.105), (1.05, -.074), (.80, -.074)], 72, .003), 'gun', c)
    m.add(loop_lathe([(.6535, -.019), (.806, -.019), (.806, .003), (.790, .006), (.6535, .006)], 96, .0025), 'steel', c); m.add(hoop(.664, .008, .006, 96, .001), 'rubber', c + UP * .003); m.add(hoop(.735, .010, .003, 96), 'amber', c + UP * .0065); m.add(hoop(.700, .006, .003, 96), 'glow_amber', c + UP * .0065)
    B = blade(); area = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(B, B[1:] + B[:1])); bl = prism([(x, -z) for x, z in (B if area < 0 else B[::-1])], .0032, .0008, 1)
    for i in range(BLADES):
        a = i * 360 / BLADES; y = -.0255 - i * .0043; m.part(f'mv_iris_{i}', on(c, a, PIVOT, y)); R = rotm(0, a, 0); m.add(bl, 'steel' if i % 2 else 'gun', c + UP * y, R=R @ rotm(-90, 0, 0), rnd=.2 + .06 * i); m.add(lathe([(0, -.0025), (.020, -.0025), (.020, .0025), (0, .0025)], 20, .0005), 'chrome', on(c, a, PIVOT, y)); m.body()
    for y in (.52, 1.0): m.add(tube([on(c, a, .82, y) for a in np.linspace(143, 397, 44)], .018, 14, 0), 'steel')
    w = lathe([(.82, 0), (.82, 1.1)], 24, 0, 254); m.solid(w, c, rot=(0, 143, 0)); m.solid(flip(w), c, rot=(0, 143, 0))
    for a in np.linspace(143, 397, 7): m.add(lathe([(.030, 0), (.030, .006), (.018, .014), (.017, 1.0), (0, 1.012)], 18, .002), 'graphite', on(c, a, .82))
    m.part('mv_gate', c); [m.add(tube([on(c, a, .868, y) for a in np.linspace(37, 143, 26)], .015, 14, 0), 'chrome' if y > .9 else 'steel') for y in (.52, 1.0)]; [m.add(lathe([(0, .02), (.014, .02), (.014, 1.0), (0, 1.010)], 16, .003), 'gun', on(c, a, .868)) for a in (37, 72.3, 107.6, 143)]; [m.add(rbox(.030, .050, .020, .004), 'brass', on(c, a, .868, y), rot=(0, a, 0)) for a in (90,) for y in (1.0,)]; m.body()
