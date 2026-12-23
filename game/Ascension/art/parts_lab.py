"""
The lab's own pieces: the round table that carries a world, its jars, lenses, cradles and glass stores.
Everything about the table is built round its own middle. Azimuth 0 is the side nearest the working eye (+X); it grows to the right as seen from there.
"""
from parts_port import *

def pa(r, a, y=0.):
    """A place on the table: distance from the middle, azimuth in degrees, height."""
    t = math.radians(a); return np.array([r * math.cos(t), y, -r * math.sin(t)])
def outd(a): return pa(1, a)
def rightd(a): t = math.radians(a); return np.array([-math.sin(t), 0, -math.cos(t)])
R0, R1, Y0, Y1 = .885, 1.165, .985, .905                                         # the working slope: inner and outer edge
PHI = math.atan2(Y0 - Y1, R1 - R0)
def ys(r): return Y0 - (r - R0) * math.tan(PHI)
def slope(a):
    """Turns a flat piece (x right, y away, z up) so that it lies on the slope at azimuth a."""
    o = outd(a); return np.column_stack([rightd(a), -o * math.cos(PHI) + Y * math.sin(PHI), o * math.sin(PHI) + Y * math.cos(PHI)])
def ons(r, a, h=0.): return pa(r, a, ys(r)) + slope(a)[:, 2] * h

def sector(r0, r1, a0, a1, t, b=.004, step=2.2, gap=0.0):
    """A curved plate lying on the slope between two radii and two azimuths, its edges rounded."""
    n = max(3, int(abs(a1 - a0) / step) + 1); A = np.linspace(a0 + gap, a1 - gap, n); poly = [(r1, a) for a in A] + [(r0, a) for a in A[::-1]]; k = len(poly)
    P2 = np.array([(r * math.cos(math.radians(a)), r * math.sin(math.radians(a))) for r, a in poly]); c = P2.mean(0); N = outw(ccw(P2)) if np.sum(P2[:, 0] * np.roll(P2[:, 1], -1) - np.roll(P2[:, 0], -1) * P2[:, 1]) > 0 else -outw(P2[::-1])[::-1]
    L = []
    for ins, h in ((0, -.004), (0, t - b), (b * .3, t - b * .3), (b, t)):
        q = P2 - N * ins; r = np.hypot(q[:, 0], q[:, 1]); a = np.degrees(np.arctan2(q[:, 1], q[:, 0])); L.append(np.array([ons(rr, aa, h) for rr, aa in zip(r, a)]))
    side = rings(L, [0, 0, 1, 0]); top = L[-1]; m = n; T = []
    for i in range(m - 1): a, b_, c_, d = i, i + 1, k - 2 - i, k - 1 - i; T += [[a, b_, c_], [a, c_, d]]
    up = slope((a0 + a1) / 2)[:, 2]; tp = Piece(top, T); tp = tp if (tp.N @ up).mean() > 0 else Piece(top, np.array(T)[:, ::-1]); sd = toward(side, top.mean(0) + up * -3); f = np.array([(v - top.mean(0)) for v in side.V]); s2 = side if (side.N * (f - up * (f @ up)[:, None])).sum(1).mean() > 0 else Piece(side.V, side.T[:, ::-1], -side.N, side.W, side.U)
    return join(s2, tp)

JARS = (-28., -14., 0., 14., 28.); LENS = (-72., -62., -52., -42.); CRAFT = (43., 54., 65., 76.); DAYS, FUEL = -92., 95.
RJ, RL, RC = 1.022, 1.022, 1.018

def foot(m):
    """The stem: a flared foot, a ribbed waist, six bent arms that carry the ring."""
    m.add(lathe([(.72, 0), (.72, .035), (.70, .055), (.60, .070), (.47, .085), (.405, .13), (.365, .22), (.350, .36), (.352, .50), (.385, .59), (.47, .665), (.62, .72), (.84, .755), (1.03, .775), (1.03, .80)], 120, .014, n=4), 'graphite')
    for r, y, h in ((.722, .018, .016), (.372, .205, .020), (.360, .545, .020)): m.add(band(r + .006, .02, h, 120, .004), 'brass', (0, y, 0))
    for i in range(24):                                                       # ribs round the waist
        a = i * 15 + 7.5; P = [pa(.385, a, .16), pa(.368, a, .24), pa(.356, a, .36), pa(.359, a, .48), pa(.378, a, .56)]; m.add(rail(P, .018, .030, .005, .1, 4), 'steel' if i % 2 else 'dark')
    for i in range(6):                                                        # the arms, with a brass pin at each end
        a = i * 60 + 30; P = [pa(.66, a, .055), pa(.545, a, .13), pa(.50, a, .30), pa(.525, a, .47), pa(.66, a, .625), pa(.93, a, .735), pa(1.06, a, .77)]
        m.add(rail(P, .085, .050, .014, .18, 7), 'gun'); m.add(rail([p + outd(a) * .026 + Y * -.004 for p in P[1:-1]], .040, .012, .004, .18, 7), 'steel')
        for p, d in ((pa(.60, a, .098), Y), (pa(.80, a, .665), outd(a) * .5 - Y)): m.add(lathe([(0, 0), (.026, 0), (.026, .010), (.018, .016), (0, .016)], 22, .003), 'brass', p + unit(d) * .018, R=look(d))
        m.bolts([pa(.665, a + s, .058) for s in (-3.2, 3.2)], Y, .012, .008)
    g = m.rng
    for i in range(12):                                                       # cables down from the ring into the floor
        a = i * 30 + 15 + g.uniform(-4, 4); r = g.uniform(.011, .019); b = a + g.uniform(-7, 7); m.add(hose([pa(.90, a, .765), pa(.80, a, .60), pa(.60, b, .42), pa(.545, b, .22), pa(.66, b, .06), pa(.76, b, .0), pa(.80, b, -.05)], r, 30, 9), ('rubber', 'rubber', 'copper', 'dark')[i % 4])
        m.add(lathe([(r * .9, 0), (r * 1.8, 0), (r * 1.8, .02), (r * .9, .03)], 14, .002), 'steel', pa(.76, b, .004))

def ring(m):
    """The ring itself: gear below, slope above, a rail to hold on to."""
    m.add(loop_lathe([(.78, .775), (1.16, .775), (1.205, .805), (1.212, .860), (1.196, .888), (R1 + .012, Y1 - .004), (R1, Y1 - .010), (R0, Y0 - .010), (R0 - .008, Y0), (.848, Y0 + .008), (.83, Y0 + .004), (.80, .93)], 180, .007, n=3), 'graphite')
    m.add(band(1.2155, .010, .012, 180, .003), 'brass', (0, .846, 0)); m.add(loop_lathe([(.822, .938), (.838, .938), (.846, .990), (.840, 1.001), (.826, 1.001), (.820, .990)], 180, .003), 'brass')
    m.part('mv_gear', (0, .748, 0)); m.add(loop_lathe([(.955, .730), (1.045, .730), (1.045, .764), (.955, .764)], 144, .004), 'steel')
    for i in range(144): a = i * 2.5; m.add(rbox(.026, .026, .0165, .003, 1), 'steel', pa(1.055, a, .747), R=np.column_stack([outd(a), Y, np.cross(outd(a), Y)]))
    m.body()
    for i, a in enumerate((22, 202)):                                         # what drives the gear
        p = pa(1.115, a, .742); m.add(lathe([(0, -.060), (.040, -.060), (.046, -.052), (.046, .010), (.036, .018), (0, .018)], 32, .005), 'pale', p - Y * .02); m.add(band(.048, .006, .010, 32, .002), 'amber', p - Y * .03); m.part(f'mv_pinion_{i + 1}', p); m.add(lathe([(0, -.012), (.030, -.012), (.030, .014), (0, .014)], 24, .002), 'brass', p + Y * .004); [m.add(rbox(.014, .024, .010, .002, 1), 'brass', p + [math.cos(t) * .034, .005, math.sin(t) * .034], rot=(0, -math.degrees(t), 0)) for t in np.arange(12) / 12 * tau]; m.body()
    # the hand rail and its brackets
    RR, RY = 1.262, .893; A = np.linspace(0, tau, 181)[:-1]; m.add(sweep(circle(.0165, 16), np.stack([np.cos(A) * RR, np.full(180, RY), np.sin(A) * RR], 1), closed=True), 'brass')
    for i in range(24):
        a = i * 15 + 7.5; m.add(tube([pa(1.198, a, .842), pa(1.236, a, .842), pa(RR, a, RY - .010)], .0085, 9, .03, 4), 'steel'); m.add(lathe([(0, 0), (.018, 0), (.018, .006), (.012, .010), (0, .010)], 16, .002), 'steel', pa(1.208, a, .842), R=look(outd(a))); m.add(lathe([(.0168, -.014), (.0205, -.014), (.0205, .014), (.0168, .014)], 16, .002), 'gun', pa(RR, a, RY), R=look(rightd(a)))
    # four grips bound in leather, where his hands go
    for a0, a1 in ((-24, 24), (156, 204), (66, 110), (-110, -66)):
        q = np.radians(np.linspace(a0, a1, int((a1 - a0) / 1.6) + 1)); m.add(sweep(circle(.0205, 14), np.stack([np.cos(q) * RR, np.full(len(q), RY), -np.sin(q) * RR], 1)), 'leather')
        for a in np.arange(a0 + 1, a1, 3.0): m.add(lathe([(.0205, -.0035), (.0222, -.002), (.0222, .002), (.0205, .0035)], 14, .001), 'leather', pa(RR, a, RY), R=look(rightd(a)))
        for a in (a0, a1): m.add(lathe([(.0168, -.008), (.0240, -.008), (.0240, .008), (.0168, .008)], 18, .002), 'brass', pa(RR, a, RY), R=look(rightd(a)))
    # the degree scale along the inner edge, a brass line and long marks every fifteen
    m.add(loop_lathe([(R0 + .036, ys(R0 + .036) + .0006), (R0 + .0385, ys(R0 + .0385) + .0006), (R0 + .0385, ys(R0 + .0385) + .0016), (R0 + .036, ys(R0 + .036) + .0016)], 240, .0002, n=1), 'brass')
    for i in range(240):
        a = i * 1.5; ln = .024 if i % 10 == 0 else .015 if i % 2 == 0 else .009; m.add(rbox(.0022 if i % 10 == 0 else .0014, ln, .0012, .0003, 1), 'brass', ons(R0 + .036 - ln / 2, a, .0009), R=slope(a), wear=.3)

def plates(m):
    """The dark plates on the slope, one for each group of things, with brass between them."""
    groups = [(-79.5, -35.5), (-34.5, 34.5), (35.5, 84.0), (85, 105), (-102, -80.5)]; rest = [(106, 141), (142, 179), (180, 217), (218, 257)]
    for a0, a1 in groups: m.add(sector(R0 + .046, R1 - .010, a0, a1, .006, .003), 'dark')
    for i, (a0, a1) in enumerate(rest): m.add(sector(R0 + .046, R1 - .010, a0, a1, .007, .003), 'graphite' if i % 2 else 'dark'); [m.bolts([ons(r, a, .006) for r in (R0 + .070, R1 - .032)], slope(a)[:, 2], .008, .005) for a in (a0 + 1.5, a1 - 1.5)]
    for a in (-80, -35, 35, 84.5): m.add(rbox(.004, R1 - R0 - .066, .005, .0012, 1), 'brass', ons((R0 + R1) / 2 + .018, a, .0065), R=slope(a))
    # the quiet far side: two covers with vents and a row of small lamps that tell the ring is awake
    for a0 in (124, 162, 199, 237):
        for j in range(5): a = a0 + (j - 2) * 3.1; m.add(rbox(.010, .085, .006, .002), 'black', ons(1.03, a, .0072), R=slope(a)); m.add(rbox(.0025, .085, .007, .001, 1), 'steel', ons(1.03, a + .38, .0085), R=slope(a))

def jar(m, i, a):
    """One of the five places: a turned cup, a dark floor, a glass bell with a brass crown."""
    p = pa(RJ, a, ys(RJ)); y = p[1]; m.add(loop_lathe([(.0600, -.034), (.0850, -.034), (.0850, .004), (.0815, .016), (.0740, .020), (.0665, .020), (.0600, .012)], 56, .004), 'gun', p); m.add(loop_lathe([(.0848, .0010), (.0868, .0010), (.0868, .0060), (.0848, .0060)], 56, .0008), 'brass', p)
    m.add(lathe([(.062, -.004), (.050, -.001), (0, .001)], 48, 0), 'screen', p + Y * .010); m.part(f'glow_jar_{i}', p + Y * .0135); m.add(loop_lathe([(.0570, .0118), (.0598, .0118), (.0598, .0142), (.0570, .0142)], 56, .0006), 'glow_amber', p); m.body()
    m.part(f'mv_jar_{i}', p + Y * .018); prof = [(.0560, .018), (.0578, .026), (.0580, .110), (.0555, .137), (.0470, .160), (.0320, .176), (.0150, .183), (.0, .185)]
    m.add(lathe(prof, 48, .010, n=4), 'glass', p); m.add(loop_lathe([(.0545, .016), (.0605, .016), (.0605, .026), (.0590, .029), (.0545, .029)], 48, .0015), 'brass', p); m.add(lathe([(0, .181), (.0120, .181), (.0135, .185), (.0100, .190), (.0050, .194), (.0060, .200), (.0095, .206), (.0070, .213), (0, .215)], 24, .0015), 'brass', p)
    m.body(); m.mark(f'jar_{i}', p + Y * .020, (0, 0, 0))

def lens(m, i, a):
    """One of the four ways of looking: a dark eye in a knurled ring."""
    S = slope(a); p = ons(RL, a, .004); Q = S @ look(Z); m.add(loop_lathe([(.052, -.006), (.075, -.006), (.075, .006), (.070, .011), (.056, .011), (.052, .007)], 52, .003), 'gun', p, R=Q)
    m.part(f'mv_lens_{i}', p); m.add(loop_lathe([(.047, .004), (.0635, .004), (.0635, .021), (.0600, .026), (.0520, .026), (.047, .020)], 52, .003), 'steel', p, R=Q)
    for k in range(30): t = k / 30 * tau; m.add(rbox(.0042, .0030, .016, .001, 1), 'steel', p + S @ [math.cos(t) * .0640, math.sin(t) * .0640, .013], R=S @ rotm(0, 0, math.degrees(t) + 90))
    m.add(loop_lathe([(.0465, .0225), (.0490, .0225), (.0490, .0275), (.0465, .0275)], 52, .0008), 'brass', p, R=Q); m.add(lathe([(.0475, .012), (.040, .0145), (.024, .0165), (0, .0172)], 40, 0), 'screen', p, R=Q); m.body()
    m.part(f'glow_lens_{i}', p); m.add(loop_lathe([(.0660, .0078), (.0685, .0078), (.0685, .0118), (.0660, .0118)], 52, .0008), 'glow_amber', p, R=Q); m.body(); m.mark(f'lens_{i}', p + S[:, 2] * .0195, euler(S))

def cradle(m, i, a):
    """Where a landing craft waits: a round pad with a lit edge and two forks."""
    S = slope(a); p = ons(RC, a, .005); Q = S @ look(Z); m.add(loop_lathe([(.0700, -.004), (.0890, -.004), (.0890, .003), (.0850, .007), (.0740, .007), (.0700, .003)], 60, .002), 'gun', p, R=Q); m.add(lathe([(.071, .0012), (0, .0012)], 60, 0), 'screen', p, R=Q)
    m.part(f'glow_craft_{i}', p); m.add(loop_lathe([(.0710, .0030), (.0732, .0030), (.0732, .0066), (.0710, .0066)], 60, .0006), 'glow_amber', p, R=Q); m.body()
    for s in (-1, 1): m.add(rail([p + S @ [s * .022, -.058, .0], p + S @ [s * .022, -.054, .014], p + S @ [s * .022, .046, .017], p + S @ [s * .022, .056, .0]], .0065, .0075, .002, .012, 3), 'brass')
    for k in range(3): t = math.radians(90 + 120 * k); m.bolts([p + S @ [math.cos(t) * .0815, math.sin(t) * .0815, .006]], S[:, 2], .005, .003)
    m.mark(f'cradle_{i}', p + S[:, 2] * .018, euler(S))

COL_H = .50
def column(m, name, a):
    """A tall glass store on the rim. What is in it is drawn by the game, from the foot (its pivot) upwards."""
    p = pa(1.022, a, ys(1.022) - .006); m.add(lathe([(0, -.03), (.080, -.03), (.080, .006), (.074, .014), (.060, .018), (.054, .030), (.054, .044), (.047, .050), (0, .050)], 52, .004), 'gun', p); m.add(band(.0815, .006, .008, 52, .0015), 'brass', p + Y * .002); m.add(band(.0555, .006, .007, 44, .0015), 'brass', p + Y * .037)
    b = p + Y * .050; m.part(f'glass_{name}', b); m.add(lathe([(.0405, 0), (.0405, COL_H)], 48, 0), 'glass', b); m.add(lathe([(.0365, 0), (.0365, COL_H)][::-1], 48, 0), 'glass', b); m.body()
    m.part(f'mv_{name}', b); m.add(lathe([(0, 0), (.0350, 0), (.0350, COL_H), (0, COL_H)], 40, 0), 'store', b); m.body()
    t = b + Y * COL_H; m.add(lathe([(0, -.004), (.047, -.004), (.054, .004), (.054, .018), (.048, .026), (.030, .034), (.018, .050), (.010, .054), (0, .054)], 48, .004), 'gun', t); m.add(band(.0555, .006, .007, 44, .0015), 'brass', t + Y * .010)
    o = outd(a)
    for s in (-1, 1):                                                         # two thin rods hold the cap; one carries the scale
        q = p + o * -.0 + rightd(a) * s * .0; n_ = unit(rightd(a) * s * .8 - o * .6); r0 = b + n_ * .050; m.add(tube([r0 - Y * .008, r0 + Y * (COL_H + .010)], .0036, 9, 0), 'brass')
        for k in range(41): h = COL_H * k / 40; w = .013 if k % 10 == 0 else .009 if k % 5 == 0 else .0055; m.add(rbox(w, .0016, .0024, .0004, 1), 'brass', b + n_ * (.0465 - 0 * w) + Y * h + np.cross(n_, Y) * 0, R=np.column_stack([np.cross(Y, n_), Y, n_]), wear=.2)
    m.mark(f'store_{name}', b, (0, 0, 0), h=COL_H, r=.035)

def star_arm(m, bead=(.8480, 2.205)):
    """A thin arm from the back of the ring that holds the little star. It swings round the table's own middle."""
    a1 = 56.5; m.part('mv_star', (0, 0, 0)); P = [pa(1.150, 122, .925), pa(1.205, 121, 1.02), pa(1.262, 116, 1.30), pa(1.262, 104, 1.66), pa(1.205, 88, 1.98), pa(1.110, 71, 2.165), pa(1.040, 60, 2.203)]; C = curve(P, 60); n = len(C)
    m.add(sweep(circle(1, 12), C, prof_w=None), 'brass') if False else None
    d, nn, ss = frames(C); rr = np.linspace(.0135, .0048, n); q = circle(1, 12); V = np.stack([C[i] + ss[i] * q[:, :1] * rr[i] + nn[i] * q[:, 1:] * rr[i] for i in range(n)]); m.add(grid(V, False, True, flip=True), 'brass')
    c0 = P[0]; m.add(lathe([(0, -.025), (.046, -.025), (.046, .004), (.038, .012), (.024, .018), (.020, .040), (0, .040)], 40, .004), 'gun', c0); m.add(band(.0475, .006, .008, 40, .0015), 'brass', c0 - Y * .006); m.add(ball(.030, 28, 16), 'steel', P[1] - (P[1] - P[0]) * .35)
    for k in (14, 30, 44): m.add(lathe([(rr[k], -.010), (rr[k] * 1.7, -.010), (rr[k] * 1.7, .010), (rr[k], .010)], 18, .002), 'steel', C[k], R=look(d[k]))
    e = C[-1]; b = pa(1.017, a1, 2.205); m.add(lathe([(0, 0), (.0052, 0), (.0105, .010), (.0150, .017), (.0160, .023), (.0140, .023), (.0090, .017), (0, .015)], 22, .0015), 'steel', e, R=look(b - e)); m.part('glow_star', b, parent='mv_star'); m.add(ball(.0155, 26, 16), 'glow_star', b); m.body(); m.mark('star', b)

def well(m):
    """The dark glass the world is mirrored in, and the eye beneath it."""
    m.part('mv_mirror', (0, .955, 0)); m.add(lathe([(.834, .9585), (.60, .9570), (.30, .9555), (.0, .9550)], 144, 0), 'mirror'); m.body()
    for r, w, h in ((.236, .020, .016), (.420, .006, .004), (.640, .006, .004)): m.add(loop_lathe([(r - w / 2, .950), (r + w / 2, .950), (r + w / 2, .957 + h * .5), (r + w * .3, .957 + h), (r - w * .3, .957 + h), (r - w / 2, .957 + h * .5)], 120, .0016), 'brass')
    m.add(loop_lathe([(.150, .950), (.226, .950), (.226, .966), (.160, .974), (.150, .968)], 96, .003), 'gun'); m.part('glow_well', (0, .97, 0)); m.add(loop_lathe([(.1395, .958), (.1495, .958), (.1495, .9695), (.1395, .9695)], 96, .001), 'glow_white'); m.body(); m.add(lathe([(.138, .962), (.10, .974), (.05, .981), (0, .983)], 64, 0), 'screen')
    for k in range(12): a = k * 30; m.add(rbox(.050, .004, .010, .0015, 1), 'brass', pa(.192, a, .9715), rot=(0, a, 0)); m.add(lathe([(0, 0), (.0055, 0), (.0040, .0035), (0, .0035)], 12, .0008), 'steel', pa(.214, a + 15, .967))

def table(m):
    foot(m); ring(m); plates(m); well(m); [jar(m, i + 1, a) for i, a in enumerate(JARS)]; [lens(m, i + 1, a) for i, a in enumerate(LENS)]; [cradle(m, i + 1, a) for i, a in enumerate(CRAFT)]; column(m, 'days', DAYS); column(m, 'fuel', FUEL); star_arm(m); m.mark('globe', (0, 1.73, 0), r=.65)
