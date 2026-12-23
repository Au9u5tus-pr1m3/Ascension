"""
The lab's own pieces: the round table that carries a world, its jars, lenses, cradles and glass stores.
Everything about the table is built round its own middle. Azimuth 0 is the side nearest the working eye (+X); it grows to the right as seen from there.
"""
from parts_port import *
from parts_shell import ends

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
    e = C[-1]; b = pa(1.017, a1, 2.205); m.add(lathe([(0, 0), (.0052, 0), (.0105, .010), (.0150, .017), (.0160, .023), (.0140, .023), (.0090, .017), (0, .015)], 22, .0015), 'black', e, R=look(b - e)); m.part('glow_star', b, parent='mv_star'); m.add(ball(.0155, 26, 16), 'glow_star', b); m.body(); m.mark('star', b)

def well(m):
    """The dark glass the world is mirrored in, and the eye beneath it."""
    m.part('mv_mirror', (0, .955, 0)); m.add(lathe([(.834, .9585), (.60, .9570), (.30, .9555), (.0, .9550)], 144, 0), 'mirror'); m.body()
    for r, w, h in ((.236, .020, .016), (.420, .006, .004), (.640, .006, .004)): m.add(loop_lathe([(r - w / 2, .950), (r + w / 2, .950), (r + w / 2, .957 + h * .5), (r + w * .3, .957 + h), (r - w * .3, .957 + h), (r - w / 2, .957 + h * .5)], 120, .0016), 'brass')
    m.add(loop_lathe([(.150, .950), (.226, .950), (.226, .966), (.160, .974), (.150, .968)], 96, .003), 'gun'); m.part('glow_well', (0, .97, 0)); m.add(loop_lathe([(.1395, .958), (.1495, .958), (.1495, .9695), (.1395, .9695)], 96, .001), 'glow_white'); m.body(); m.add(lathe([(.138, .962), (.10, .974), (.05, .981), (0, .983)], 64, 0), 'screen')
    for k in range(12): a = k * 30; m.add(rbox(.050, .004, .010, .0015, 1), 'brass', pa(.192, a, .9715), rot=(0, a, 0)); m.add(lathe([(0, 0), (.0055, 0), (.0040, .0035), (0, .0035)], 12, .0008), 'steel', pa(.214, a + 15, .967))

def table(m):
    foot(m); ring(m); plates(m); well(m); [jar(m, i + 1, a) for i, a in enumerate(JARS)]; [lens(m, i + 1, a) for i, a in enumerate(LENS)]; [cradle(m, i + 1, a) for i, a in enumerate(CRAFT)]; column(m, 'days', DAYS); column(m, 'fuel', FUEL); star_arm(m); m.mark('globe', (0, 1.73, 0), r=.65); regroup(m, (), (), (), small=.11, whole=99)

# ================================================================ the hall that stands round it
"""
The hall is one long wall, unrolled: u metres along it (0 in the middle of the windows, + towards the bow, as seen from inside to the right),
s metres up its curve from the floor, d metres into the room. W3 bends that into a half round of windows with a vaulted nave.
"""
CX, CZ, RH = -4.3, 7.9, 5.1; UA = RH * math.pi / 2; C0 = np.array([CX, 0, CZ])
_q = curve([(5.1, -.6, 0), (5.1, 0, 0), (5.1, 1.0, 0), (5.1, 1.95, 0), (5.0, 2.65, 0), (4.72, 3.28, 0), (4.25, 3.85, 0), (3.6, 4.3, 0), (2.8, 4.6, 0), (1.85, 4.78, 0), (.9, 4.87, 0), (0, 4.90, 0)], 660)[:, :2]; _q = _q[_q[:, 1] >= -1e-6]; _q[_q[:, 1] < 1.95, 0] = 5.1
_s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(_q, axis=0), axis=1))]); SM = float(_s[-1]); _t = np.gradient(_q, axis=0); _t /= np.linalg.norm(_t, axis=1, keepdims=True)
def rho(s): return np.interp(s, _s, _q[:, 0])
def hy(s): return np.interp(s, _s, _q[:, 1])
def sof(y): return float(np.interp(y, _q[:, 1], _s))
def W3(V):
    V = np.asarray(V, float); u, s, d = V[:, 0], V[:, 1], V[:, 2]; r, y = rho(s), np.where(s < 0, s, hy(s)); t0, t1 = np.interp(s, _s, _t[:, 0]), np.interp(s, _s, _t[:, 1]); r = np.where(s > SM, SM - s, r) - t1 * d; y = y + t0 * d; th = -u / RH; ap = np.abs(u) <= UA
    return np.stack([np.where(ap, CX - r * np.cos(th), CX + np.abs(u) - UA), y, np.where(ap, CZ + r * np.sin(th), CZ - np.sign(u) * r)], 1)
def pt(u, s, d=0): return W3([[u, s, d]])[0]
def line3(P, r_, k=10, bend=.08):
    """A pipe that follows the wall: points in (u, s, d)."""
    P = np.asarray(P, float); Q, _ = fillet(P, bend, 5) if bend and len(P) > 2 else (P, 0); D = [Q[0]]; [D.extend(a + (b - a) * (i + 1) / n for i in range(n)) for a, b in zip(Q, Q[1:]) for n in [max(1, int(np.linalg.norm(b - a) / .16))]]; return sweep(circle(r_, k), W3(np.array(D)))
def sit(u, s):
    """How a flat piece (x right, y up, z into the room) is turned at this place on the wall."""
    th = -np.clip(u, -UA, UA) / RH; rt = np.array([-math.sin(th), 0, -math.cos(th)]); o = np.array([-math.cos(th), 0, math.sin(th)]); t0, t1 = float(np.interp(s, _s, _t[:, 0])), float(np.interp(s, _s, _t[:, 1])); return np.column_stack([rt, o * t0 + Y * t1, -o * t1 + Y * t0])
def bent(p): return warp(p, W3)
def dense(Q, step=.28):
    Q = np.asarray(Q, float); o = []
    for a, b in zip(Q, np.roll(Q, -1, 0)): n = max(1, int(math.ceil(np.linalg.norm(b - a) / step))); o += [a + (b - a) * i / n for i in range(n)]
    return np.array(o)
def big(Q, t=.03, b=.008, step=.28, z=0., fill=(.72, .45, .2, .001)):
    """A plate of any outline with enough points to be bent. Front at z + t."""
    Q = ccw(dense(Q, step)); N = outw(Q); c = Q.mean(0); at = lambda q, h: np.column_stack([q, np.full(len(q), z + h)]); I = Q - N * b
    return rings([at(Q, -.004), at(Q, t - b), at(Q - N * b * .3, t - b * .3), at(I, t)] + [at(c + (I - c) * f, t) for f in fill], [0, 0, 1, 0] + [0] * len(fill))
def off(Q, d): Q = ccw(Q); return Q + outw(Q) * d
def oriented(p):
    """The same closed thing with its skin facing out."""
    a, b, c = (p.V[p.T[:, k]].astype(float) for k in range(3)); o = p.V.mean(0); return p if np.einsum('ij,ij->i', a - o, np.cross(b - o, c - o)).sum() > 0 else Piece(p.V, p.T[:, ::-1], -p.N, p.W, p.U)
def loft(rows, w=None, caps=True):
    """Skin over a row of equal outlines (rows, points, 3), closed at both ends."""
    R = np.asarray(rows, float); k = R.shape[1]; W = None if w is None else np.repeat(np.asarray(w, float)[None], len(R), 0); p = grid(R, False, True, W)
    if caps: p = join(p, *[Piece(np.vstack([E, E.mean(0)]), [[k, i, (i + 1) % k] if e else [k, (i + 1) % k, i] for i in range(k)]) for e, E in ((0, R[0]), (1, R[-1]))])
    a, b, c = (p.V[p.T[:, q]].astype(float) for q in range(3)); o = p.V.mean(0); v = np.einsum('ij,ij->i', a - o, np.cross(b - o, c - o)).sum(); return p if v > 0 else Piece(p.V, p.T[:, ::-1], -p.N, p.W, p.U)
def up_rib(sec, u, s0, s1, b=.012, step=.15, thin=lambda s: (1, 1), caps=True, n=1):
    """A rib: a section of (across, into the room) run up the wall."""
    Q, w = fillet(ccw(sec), b, n, True); S = np.linspace(s0, s1, max(2, int((s1 - s0) / step) + 1)); return bent(loft([np.column_stack([u + Q[:, 0] * thin(s)[0], np.full(len(Q), s), Q[:, 1] * thin(s)[1]]) for s in S], w * .9, caps))
def along(sec, u0, u1, b=.012, step=.20, caps=True, n=1):
    """A ledge or a cornice: a section of (up the wall, into the room) run along it."""
    Q, w = fillet(sec, b, n, True); U = np.linspace(u0, u1, max(2, int(abs(u1 - u0) / step) + 1)); return bent(loft([np.column_stack([np.full(len(Q), u), Q]) for u in U], w * .9, caps))
def arch(w, y0, y1, rb, rt, k=128):
    """A tall opening: small corners below, wide ones above."""
    h = w / 2; P = []
    for cx, cy, r, a0 in ((h - rb, y0 + rb, rb, -90), (h - rt, y1 - rt, rt, 0), (-h + rt, y1 - rt, rt, 90), (-h + rb, y0 + rb, rb, 180)): P += [(cx + r * math.cos(t), cy + r * math.sin(t)) for t in np.radians(np.linspace(a0, a0 + 90, 12))]
    return resample(np.array(P), k)
def rimmed(inner, outer, z=0., n=7, c=None, face_=None):
    """The wall between an opening and the edge of its bay, bent, facing the room."""
    c = np.mean(inner, 0) if c is None else np.asarray(c, float); cs = [math.atan2(y, x) for x, y in np.asarray(outer) - c]; I, _ = polar(inner, len(inner), c, cs); O, _ = polar(outer, len(inner), c, cs); p = rings([np.column_stack([I + (O - I) * t, np.full(len(I), z)]) for t in np.linspace(0, 1, n)]); p = bent(p); return p
class turned:
    """with turned(m, R, t): whatever is added in here is turned and moved as one."""
    def __init__(s, m, R, t): s.m, s.R, s.t = m, np.asarray(R, float), np.asarray(t, float)
    def __enter__(s):
        m = s.m; s.old = m.add, m.part, m.mark, m.solid; A, P, K, S = s.old
        def add(piece, mat, at=(0, 0, 0), rot=None, R=None, **k): Q = rotm(*rot) if rot is not None else np.eye(3) if R is None else np.asarray(R, float); return A(piece, mat, s.R @ np.asarray(at, float) + s.t, R=s.R @ Q, **k)
        def part(name, pivot=(0, 0, 0), rot=(0, 0, 0), parent=None): return P(name, s.R @ np.asarray(pivot, float) + s.t, rot, parent)
        def mark(name, at, rot=(0, 0, 0), **k): return K(name, s.R @ np.asarray(at, float) + s.t, euler(s.R @ rotm(*rot)), **k)
        def solid(piece, at=(0, 0, 0), rot=None, R=None): Q = rotm(*rot) if rot is not None else np.eye(3) if R is None else np.asarray(R, float); return S(piece, s.R @ np.asarray(at, float) + s.t, R=s.R @ Q)
        m.add, m.part, m.mark, m.solid = add, part, mark, solid; return m
    def __exit__(s, *_):
        for n in ('add', 'part', 'mark', 'solid'): s.m.__dict__.pop(n, None)

# ================================================================ what throws a shadow, and what is near what
class fine:
    """with fine(m): what is added here is small or lies flat on something bigger. It throws no shadow, and is drawn as its own piece."""
    SET = set()
    def __init__(s, m): s.m = m
    def __enter__(s): s.n = {(n, k): len(l) for n, p in s.m.parts.items() for k, l in p.by.items()}; return s
    def __exit__(s, *_):
        for n, p in s.m.parts.items():
            for k, l in p.by.items(): fine.SET.update(id(t[0]) for t in l[s.n.get((n, k), 0):])
def regroup(m, cuts_x=(-6.3, -.95), cuts_y=(3.55,), cuts_z=(5.35, 10.45), small=.42, whole=7.5):
    """Split the one big body into neighbourhoods, so that only what is in the picture is drawn, and into what throws a shadow and what does not."""
    body = m.parts.pop('body'); new = {}; count = [0, 0]
    for mt, lst in body.by.items():
        for t in lst:
            p = t[0]; lo, hi = p.V.min(0), p.V.max(0); sz = hi - lo; c = (lo + hi) / 2; f = id(p) in fine.SET or float(np.sort(sz)[-1]) < small or mt.startswith(('glass', 'glow', 'scr', 'screen')); count[f] += len(p.T)
            key = 'all' if sz.max() > whole else ''.join(str(int(np.searchsorted(k, v))) for k, v in ((cuts_x, c[0]), (cuts_y, c[1]), (cuts_z, c[2]))); new.setdefault(('f_' if f else 'c_') + key, {}).setdefault(mt, []).append(t)
    old = dict(m.parts); m.parts.clear(); m.parts['body'] = Part()
    for k in sorted(new): m.parts[k] = Part(); m.parts[k].by = new[k]
    m.parts.update(old); print(f'  {count[0]:,} triangles throw a shadow, {count[1]:,} do not, in {len(new)} pieces')

# ================================================================ the four craft, as pieces to be picked up
def turtle(m, mat, low='graphite', L=.128, Wd=.092, h=.040, y=.040):
    """The landing craft's hull, made simple: a smooth shell on a dark keel, two nozzles astern (+z)."""
    def ring_(t):                                                           # t from the bow (0) to the stern (1)
        z = (t - .5) * L; f = (1 - abs(2 * t - .92) ** 2.7) ** .62 if abs(2 * t - .92) < 1 else 0.; f = max(f, .30 if t > .9 else .02); return z, Wd / 2 * f, h * max(f, .25) ** .8
    T = np.linspace(.0, 1, 26); a = np.linspace(0, math.pi, 25); V = []
    for t in T: z, w, hh = ring_(t); V.append(np.stack([np.cos(a) * w, y + np.sin(a) ** .86 * hh, np.full(25, z)], 1))
    m.add(toward(grid(np.array(V), W=np.repeat([[.0]], 26, 0) * np.ones((1, 25)) + np.array([[.9 if i in (0, 24) else 0. for i in range(25)]])), (0, 9, 0)), mat)
    V = []
    for t in T: z, w, hh = ring_(t); V.append(np.stack([np.cos(a) * w * .97, y - .0015 - np.sin(a) * hh * .42, np.full(25, z)], 1))
    m.add(toward(grid(np.array(V)), (0, -9, 0)), low); Q = np.array([[ring_(t)[1] * s, y - .0008, ring_(t)[0]] for s, S in ((1, T), (-1, T[::-1])) for t in S]); m.add(sweep(circle(.0019, 8), resample(Q, 90), closed=True), 'brass')
    for x in (-.0165, .0165): m.add(lathe([(.0060, 0), (.0100, -.002), (.0112, .010), (.0100, .017), (.0080, .017), (.0068, .004)], 26, .001), 'gun', (x, y + .010, L / 2 - .010), R=look(Z)); m.add(band(.0116, .0022, .0032, 26, .0006), 'brass', (x, y + .010, L / 2 + .001), R=look(Z))
    return lambda t: ring_(t)
def legs(m, y=.040, spread=1.0, mat='steel'):
    for sx in (-1, 1):
        for z in (-.034, .036): a, b = np.array([sx * .026, y - .008, z]), np.array([sx * .046 * spread, .0045, z * 1.18]); m.add(tube([a, b], .0026, 8, 0), mat); m.add(tube([a + [0, .002, z * .10], (a + b) / 2 + [sx * .004, .002, 0]], .0016, 7, 0), 'brass'); m.add(lathe([(0, 0), (.0088, 0), (.0088, .0022), (.0050, .0050), (0, .0056)], 20, .0006), 'gun', b * [1, 0, 1])
def pods(m, mat='pale', y=.040):
    for sx in (-1, 1):
        for z in (-.012, .022): p = np.array([sx * .0575, y - .013, z]); m.add(lathe([(0, 0), (.0080, 0), (.0092, .003), (.0104, .008), (.0110, .018), (.0100, .029), (.0070, .034), (0, .035)], 24, .0010), mat, p); m.add(band(.0114, .0020, .0032, 24, .0006), 'brass', p + Y * .014); m.add(lathe([(.0060, -.0050), (.0084, -.0050), (.0084, .0006), (.0060, .0006)], 20, .0006), 'gun', p)
        m.add(rail([(sx * .038, y + .004, .005), (sx * .055, y + .002, .005)], .030, .0055, .001, 0), 'graphite')
def craft_all_round(m):
    """The plain one: pale shell, a dish, four legs. A little of everything."""
    turtle(m, 'pale'); legs(m); pods(m); c = np.array([.006, .0795, .020]); m.add(tube([c - Y * .010, c + Y * .008], .0018, 8, 0), 'steel'); m.add(lathe([(.0015, 0), (.0090, .0022), (.0145, .0066), (.0138, .0070), (.0085, .0032), (0, .0014)], 28, .0004), 'pale', c + Y * .008, R=look(unit([.35, .8, -.5]))); m.add(tube([c + Y * .009, c + unit([.35, .8, -.5]) * .013 + Y * .009], .0008, 6, 0), 'brass')
    m.add(plate(.022, .030, .0016, .006, .0005), 'screen', (0, .0705, -.034), rot=(-90 + 26, 0, 0)); [m.add(rbox(.0022, .0016, .046, .0005, 1), 'graphite', (sx * .017, .0772, .010)) for sx in (-1, 1)]
def craft_armoured(m):
    """The armoured one: a low dark beetle. A great shield lies over it from nose to stern and comes down past its sides."""
    turtle(m, 'dark'); [m.add(lathe([(0, 0), (.0100, 0), (.0100, .003), (.0060, .010), (0, .010)], 18, .0008), 'gun', (sx * .040, 0, z)) for sx in (-1, 1) for z in (-.036, .040)]; [m.add(tube([(sx * .040, .006, z), (sx * .034, .034, z)], .0040, 8, 0), 'gun') for sx in (-1, 1) for z in (-.036, .040)]
    n = 7; seams = np.linspace(-.080, .072, n + 1)
    for i in range(n):                                                      # seven heavy bands that overlap like a woodlouse
        z0, z1 = seams[i], seams[i + 1] + .006; zz = (z0 + z1) / 2; f = max(.16, 1 - abs((zz + .004) / .098) ** 2.6); w, hh = .066 * f ** .55, .056 * f ** .7; a = np.linspace(-.10, math.pi + .10, 25); lift = .0016 * (i % 2)
        L_ = [np.stack([np.cos(a) * (w + o), .030 + np.sin(a) * (hh + o) + (0 if o else 0), np.full(25, z)], 1) for z, o in ((z0, lift - .0030), (z0, lift + .0010), (z0 + .0016, lift + .0026), (z1 - .0016, lift + .0014), (z1, lift), (z1, lift - .0040))]
        m.add(toward(grid(np.array(L_), W=np.repeat(np.array([[0.], [1], [.6], [.6], [1], [0]]), 25, 1)), (0, 9, zz)), 'graphite' if i % 2 else 'gun'); m.add(toward(grid(np.array([l * [.97, 1, 1] - [0, .002, 0] for l in (L_[0], L_[5])])), (0, -9, zz)), 'dark')
        if i in (1, 2, 3, 4, 5): [m.add(bolt(.0024, .0016), 'brass', (math.cos(q) * (w + lift + .001), .030 + math.sin(q) * (hh + lift + .001), z0 + .0085), R=look((math.cos(q), math.sin(q), 0))) for q in (.35, .95, math.pi - .95, math.pi - .35)]
    for z, dz, s_ in ((-.0762, -1, .97), (.0700, 1, .95)):
        zz = -.0702 if dz < 0 else .0645; f = max(.16, 1 - abs((zz + .004) / .098) ** 2.6); w, hh = .066 * f ** .55 * s_, .056 * f ** .7 * s_; a = np.linspace(-.10, math.pi + .10, 25); Q = np.stack([np.cos(a) * w, .030 + np.sin(a) * hh], 1); m.add(prism(ccw(Q), .004, .001, 1), 'gun', (0, 0, z)); m.add(rbox(w * 1.10, .0060, .0030, .0010, 1), 'screen', (0, .030 + hh * .46, z + dz * .0022)); m.add(rbox(w * .80, .0022, .0032, .0006, 1), 'amber', (0, .030 + hh * .16, z + dz * .0022))
def craft_deep(m):
    """The deep one: a tower of brass over the hull, and a long screw that goes down through the middle of it."""
    turtle(m, 'graphite', h=.030); legs(m, spread=1.25); top = .172
    for sx in (-1, 1):
        for sz in (-1, 1): m.add(tube([(sx * .030, .050, sz * .032), (sx * .0085, top, sz * .0085)], .0023, 8, 0), 'brass')
    for y in (.088, .118, .146): k = (top - y) / (top - .050); q = [(sx * (.0085 + .0215 * k), y, sz * (.0085 + .0235 * k)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; m.add(tube(q, .0015, 7, 0, closed=True), 'brass'); [m.add(tube([q[i], np.array(q[(i + 1) % 4]) * [.86, 1, .86] + [0, .024, 0]], .0009, 6, 0), 'steel') for i in range(4)]
    m.add(lathe([(0, .168), (.0150, .168), (.0165, .172), (.0165, .184), (.0120, .190), (0, .190)], 28, .0012), 'gun', (0, 0, 0)); m.add(band(.0170, .0018, .0034, 28, .0006), 'brass', (0, .178, 0)); m.add(lathe([(0, .190), (.0040, .190), (.0040, .202), (0, .204)], 14, .0008), 'steel', (0, 0, 0))
    m.add(tube([(0, .020, 0), (0, .186, 0)], .0036, 12, 0), 'steel'); H_ = np.linspace(0, 1, 260); a = H_ * tau * 9; V = np.stack([np.stack([np.cos(a) * r_, .022 + H_ * .128 + o, np.sin(a) * r_], 1) for r_, o in ((.0032, -.0010), (.0108, .0), (.0032, .0012))], 1); m.add(grid(V), 'steel'); m.add(grid(V[:, ::-1]), 'steel'); m.add(lathe([(0, .002), (.0020, .005), (.0056, .018), (.0056, .024), (0, .026)], 16, .0006), 'brass', (0, 0, 0))
def craft_long_stay(m):
    """The one that can stay: four white tanks on its back and two long wings that drink the light."""
    turtle(m, 'pale', h=.032); legs(m); 
    for sx in (-1, 1):
        for z in (-.018, .022): p = np.array([sx * .0195, .0885, z]); m.add(ball(.0185, 26, 16), 'ceramic', p); m.add(band(.0192, .0016, .0034, 28, .0006), 'brass', p); m.add(tube([p - Y * .017, p - Y * .026], .0034, 8, 0), 'steel')
        r0, r1 = np.array([sx * .040, .056, .004]), np.array([sx * .052, .078, .004]); m.add(tube([r0, r1], .0022, 8, 0), 'steel'); T = rotm(0, 0, sx * 34)
        for k in range(2): c = r1 + T @ [sx * (.0165 + k * .0300), 0, 0]; m.add(rbox(.0285, .0016, .066, .0006, 1), 'screen', c, R=T); m.add(rail([c + T @ v for v in ((-.0142, 0, -.033), (.0142, 0, -.033), (.0142, 0, .033), (-.0142, 0, .033))], .0018, .0026, .0004, 0, closed=True), 'brass'); [m.add(rbox(.0008, .0022, .064, .0002, 1), 'copper', c + T @ [q, 0, 0], R=T) for q in (-.007, 0, .007)]; m.add(rbox(.027, .0021, .0008, .0002, 1), 'copper', c, R=T)
        m.add(tube([r1 + T @ [0, -.0012, 0], r1 + T @ [sx * .062, -.0012, 0]], .0016, 7, 0), 'steel')
CRAFTS = (('standard', craft_all_round), ('armoured', craft_armoured), ('deep', craft_deep), ('long', craft_long_stay))
