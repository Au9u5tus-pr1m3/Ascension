"""Junctions, the glazed crossings between the hulls, the grated crossings over the core, and the short approach to the bridge."""
from parts_bow import *
from parts_bow import _head, _scr
import sys
which = sys.argv[1:] or ['node', 'approach']          # hull_bridge and core_bridge are built by mod_crossings.py now
Y = np.array([0, 1., 0])

def node():
    """A round turntable where the paths meet. Eight ribs rise from the floor to a lamp overhead; behind each pair stands a different piece of the ship."""
    m = Mod('node', 4, 21); g = m.rng; H = 2.62; at = lambda r, a, y=0: np.array([math.sin(a) * r, y, math.cos(a) * r])
    # ---- floor: a turntable of eight plates in a bearing ring
    m.add(lathe([(1.40, -.06), (0, -.06)], 48, 0), 'black'); m.add(hoop(1.50, .085, .05, 96, .008), 'graphite', (0, -.026, 0)); m.add(hoop(1.412, .022, .03, 96, .004), 'steel', (0, -.018, 0)); m.add(hoop(1.386, .008, .008, 96, .002), 'glow_amber', (0, -.012, 0))
    for i in range(8):
        a = i * 45 + 22.5; pl = prism(sector(.46, 1.368, a - 22.1, a + 22.1, 12), .030, .005, 2); m.add(pl, 'deck' if i % 2 else 'deck_rib' if i % 4 == 0 else 'deck', (0, -.017, 0), rot=(-90, 0, 0)); [m.add(_head(.013), 'steel', at(r, math.radians(a + d), -.002)) for r in (.52, 1.30) for d in ((-13, 13) if r < 1 else (-19, 19))]
        if i % 2 == 0: m.add(rbox(.030, .003, .15, .001, 1), 'amber', at(1.12, math.radians(a - 22.5 + 22.5), -.0015), rot=(0, a, 0))
    m.add(lathe([(.455, -.03), (.455, .0), (.440, .006), (.400, .006), (.385, -.004), (.30, -.004), (.285, .008), (.10, .012), (.08, .020), (0, .020)], 64, .003), 'gun'); m.add(hoop(.342, .020, .006, 64, .001), 'steel', (0, -.001, 0)); [m.add(_head(.014), 'steel', at(.42, a, .006)) for a in np.linspace(0, tau, 12, endpoint=False)]; [m.add(rbox(.030, .010, .165, .003), 'steel', at(.195, a, .010), rot=(0, math.degrees(a), 0)) for a in np.linspace(0, tau, 8, endpoint=False)]
    # ---- ceiling: a coffered dome round a ring of light
    m.add(lathe([(.62, 3.0), (.62, 2.74), (1.05, 2.62), (1.62, 2.30), (2.05, 2.16)], 64, .01), 'graphite')
    for i in range(16):
        a = (i + .5) * 22.5; c = math.radians(a)
        if abs((a % 90) - 45) < 12: continue
        th = math.degrees(math.atan2(.32, .57)); f = F(m, at(1.32, c, 2.462), R=rotm(0, a, 0) @ rotm(90 + th * 1.0, 0, 0)); f.panel(.34, .42, (0, 0, .002), mat='graphite' if i % 2 else 'pale', t=.014, c=.05, inset=.03)
    m.add(loop_lathe([(.44, -.02), (.70, -.02), (.72, .02), (.72, .18), (.44, .18)], 80, .012), 'graphite', (0, H, 0)); m.add(hoop(.655, .03, .02, 80, .004), 'steel', (0, H - .024, 0)); m.add(loop_lathe([(.375, .02), (.445, .02), (.445, .09), (.375, .09)], 72, .02), 'winding', (0, H, 0)); m.add(hoop(.365, .055, .012, 72, .003), 'glow_lamp', (0, H + .035, 0)); m.add(hoop(.375, .010, .05, 72, .003), 'brass', (0, H + .012, 0)); m.add(hoop(.305, .012, .05, 72, .003), 'brass', (0, H + .012, 0))
    m.add(lathe([(.30, .10), (.295, .015), (.25, -.030), (.14, -.055), (.13, -.075), (.06, -.085), (0, -.085)][::-1], 56, .006), 'gun', (0, H, 0)); m.add(lens(.055, .5), 'glass_warm', (0, H - .080, 0), rot=(180, 0, 0)); [m.add(_head(.014), 'steel', at(.575, a, H - .021), rot=(180, 0, 0)) for a in np.linspace(0, tau, 16, endpoint=False)]; [m.add(rbox(.020, .035, .20, .005), 'gun', at(.40, a, H + .012), rot=(0, math.degrees(a), 0)) for a in np.linspace(0, tau, 8, endpoint=False)]
    # ---- eight ribs, a pair to each corner
    rib = [(1.545, -.05), (1.545, 1.62), (1.47, 2.02), (1.22, 2.36), (.86, 2.55), (.66, 2.60)]
    def riser(a, k):
        P = [at(r, a, y) for r, y in rib]; m.add(rail(P, .095, .15, .016, .22, 7), 'graphite'); n = at(1, a); Q = [at(r - .080, a, y - (.02 if y > 1.7 else 0)) for r, y in rib]; m.add(rail(Q, .050, .026, .006, .20, 7), 'steel'); s = np.cross(UP, n)
        for y in (.14, .62, 1.10, 1.56): m.add(_head(.014), 'brass', at(1.545 - .094, a, y), R=look(-n))
        m.add(prism(octo(.17, .15, .035), .20, .010, 3), 'pale' if k % 2 else 'graphite', at(1.545, a, .06), rot=(0, math.degrees(a), 0)); m.add(tube([at(r - .02, a, y) + s * .066 * (1 if k % 2 else -1) for r, y in rib], .011, 8, .22, 6), 'brass' if k % 4 < 2 else 'copper')
    UP = np.array([0, 1., 0]); [riser(math.radians(45 + 90 * k + d), 2 * k + (d > 0)) for k in range(4) for d in (-19.5, 19.5)]
    for k in range(4):
        R = rotm(0, k * 90, 0); put = lambda v: R @ np.asarray(v, float); C = R @ rotm(0, 45, 0); c45 = math.radians(k * 90 + 45); n = {0: 's', 1: 'e', 2: 'n', 3: 'w'}[k]
        # ---- the corner: a curved cabinet with sloped instruments, and something at work above it
        m.add(lathe([(2.45, .98), (1.74, .98), (1.585, .80), (1.570, .30), (1.605, .26), (1.605, .07), (1.565, .03), (1.565, -.05)], 12, .010, arc=37, n=3), 'graphite' if k % 2 else 'pale', rot=(0, k * 90 + 45 - 18.5, 0))
        th = math.degrees(math.atan2(.18, .155)); sl = F(m, C @ [0, .892, 1.658], R=C @ rotm(0, 180, 0) @ rotm(-(90 - th), 0, 0)); t = tray(sl, .74, .175, (0, 0, .001), c=.016)
        if k % 2 == 0: display(t, .20, .10, 'wave' if k else 'bars', (-.22, -.006, .006), 'gun'); [dial(t, .034, (-.055 + i * .088, -.004, .006)) for i in range(3)]; keys(t, 4, 3, (.262, -.008, .006), .024, .021)
        else: scope(t, .055, 'orbit' if k == 1 else 'radar', (-.26, -.006, .006), ticks=False); [bigknob(t, .017, .024, (-.12 + i * .070, .014, .006), g.uniform(-120, 120), 'chrome' if i % 2 else 'brass', ring=False) for i in range(3)]; [toggle(t, (-.13 + i * .030, -.052, .006), g.random() < .6) for i in range(6)]; display(t, .19, .09, 'rows', (.245, -.006, .006), 'gun')
        face_ = lambda d, r: F(m, at(r, c45 + math.radians(d)), rot=(0, k * 90 + 45 + d + 180, 0)); fr = face_(6.6, 1.559); fr.panel(.38, .36, (0, .54, 0), mat='pale' if k % 2 else 'graphite', inset=.04, t=.016, c=.05, amber=.32 if k == 0 else 0); fr = face_(-9.2, 1.567); fr.vent(.17, .28, (0, .54, .004)); [face_(d, 1.568).add(_head(.011), 'steel', (0, y, 0), R=LZ) for d in (-15.8, 15.8) for y in (.40, .70)]
        FR = Frame(m, C @ [0, 0, 1.50], k * 90 + 225); BANKS[(0, 5, 1, 2)[k]](FR, .92); m.add(plate(1.9, 2.3, .06, .05, .01), 'dark', C @ [0, 2.0, 2.42], R=C); m.add(rail([C @ [x, 2.06, 1.86 + abs(x) * .1] for x in (-.62, .62)], .14, .10, .014, 0), 'graphite'); FR.add(prism(octo(.60, .15, .03), .07, .010), 'pale' if k % 2 == 0 else 'graphite', (0, 2.06, -.27)); [FR.add(_head(.013), 'steel', (x, 2.06, -.234), rot=(90, 0, 0)) for x in (-.24, .24)]; display(F(m, C @ [0, 2.06, 1.733], R=C @ rotm(0, 180, 0)), .22, .040, 'level', (0, 0, .002), 'gun')
        for e in (-1, 1): m.add(tube([C @ [e * .56, -.05, 1.72], C @ [e * .56, 2.2, 1.72], C @ [e * .40, 2.5, 1.5]], .035, 12, .15), 'steel' if e > 0 else 'foil'); m.add(tube([C @ [e * .63, -.05, 1.68], C @ [e * .63, 2.3, 1.68]], .018, 9, 0), 'rubber')
        m.lamp(C @ np.array([0, .165, 1.585]), k * 90 + 45, w=.15); m.mark(f'omni_niche{k + 1}', C @ [0, 1.74, 1.52], energy=.26, range=1.2, color='#ffc68a')
        # ---- the throat: a rounded arch, a lintel, and the floor running on
        [m.add(plate(.62, 3.2, .05, .04, .008), 'dark', put((s * .885, 1.5, 1.74)), R=R @ rotm(0, 90, 0)) for s in (-1, 1)]; m.add(plate(1.44, .55, .034, .03, .006), 'deck_rib' if k % 2 else 'deck', put((0, -.018, 1.735)), R=R @ rotm(-90, 0, 0)); [m.add(rail([put((s * .745, -.03, 1.48)), put((s * .745, -.03, 2.0))], .05, .07, .012, 0), 'steel') for s in (-1, 1)]; [m.add(_head(.012), 'steel', put((x, -.001, z))) for x in (-.62, .62) for z in (1.56, 1.92)]
        A = [(-.80, -.05), (-.80, 1.70), (-.50, 2.17), (.50, 2.17), (.80, 1.70), (.80, -.05)]; m.add(rail([put((x, y, 1.80)) for x, y in A], .36, .075, .014, .22, 6), 'pale'); m.add(rail([put((x * 1.125, y + (.10 if y > 1 else 0), 1.86)) for x, y in A], .27, .15, .020, .24, 6), 'graphite'); m.add(rail([put((x * .952, y - (.045 if y > 1 else 0), 1.635)) for x, y in A], .018, .018, .004, .20, 6), 'chrome'); m.add(rail([put((x * 1.02, y + (.012 if y > 1 else 0), 1.622)) for x, y in A], .010, .012, .002, .20, 6), 'steel')
        li = F(m, put((0, 2.335, 1.705)), R=R @ rotm(0, 180, 0)); li.add(prism([(-.60, -.10), (.60, -.10), (.48, .13), (-.48, .13)], .16, .014, 3), 'graphite', (0, 0, -.02)); li.panel(.62, .13, (0, .012, .060), mat='pale', c=.03, t=.012); li.add(rbox(.22, .012, .006, .002, 1), 'glow_amber', (0, .012, .074)); [li.add(_head(.011), 'steel', (x, .012, .072), R=LZ) for x in (-.25, .25)]
        for s in (-1, 1): jamb = F(m, put((s * .762, 0, 1.80)), R=R @ rotm(0, -90 * s, 0)); jamb.panel(.20, .52, (0, 1.12, .000), mat='graphite', t=.010, c=.03, amber=.4 if s > 0 else 0); jamb.panel(.20, .30, (0, .56, .000), mat='graphite', t=.010, c=.03)
        m.solid(rbox(1.7, 3, .5, 0), C @ np.array([0, 1.5, 1.72]), R=C)
        # ---- a side that leads nowhere: a sealed machine face, or a thick round window
        m.part(f'mv_blank_{n}', put((0, 0, 1.9))); b = F(m, put((0, 1.12, 1.90)), R=R @ rotm(0, 180, 0)); b.add(plate(1.72, 2.42, .16, .30, .02, 3), 'graphite', (0, 0, -.02)); b.add(loop_lathe([(.50, 0), (.68, 0), (.68, .07), (.63, .10), (.55, .10), (.50, .07)], 80, .010), 'pale', (0, .08, .06), R=LZ); b.add(lathe([(.50, .05), (.44, .05), (.40, .10), (.24, .15), (.20, .20), (.11, .22), (0, .22)][::-1], 72, .008), 'gun', (0, .08, .05), R=LZ); b.add(hoop(.475, .02, .03, 72, .004), 'brass', (0, .08, .115), R=LZ); sb.wheel(b.sub((0, .08, .27)), .15, 'steel', 6, 0)
        for i in range(8): a = math.radians(i * 45 + 22.5); q = np.array([math.cos(a), math.sin(a)]); b.add(prism(octo(.17, .085, .02), .06, .008), 'steel', (q[0] * .555, .08 + q[1] * .555, .175), rot=(0, 0, math.degrees(a))); b.add(_head(.017), 'gun', (q[0] * .590, .08 + q[1] * .590, .205), R=LZ); b.add(rbox(.20, .030, .022, .006), 'graphite', (q[0] * .33, .08 + q[1] * .33, .175), rot=(0, 0, math.degrees(a)))
        for s in (-1, 1): b.panel(.38, .26, (s * .46, -.92, .06), mat='pale' if s > 0 else 'graphite', t=.014, c=.05, amber=.35 if s < 0 else 0); dial(b, .055, (s * .60, .86, .07), rim='brass'); b.pipe([(s * .76, -1.05, .10), (s * .76, .62, .10), (s * .60, .76, .10)], .018, 'copper' if s > 0 else 'brass', .08, 3)
        b.add(rail([(-.36, .92, .07), (.36, .92, .07)], .05, .10, .010, 0), 'gun'); display(b, .30, .055, 'level', (0, .92, .098), 'gun'); m.body()
        m.part(f'mv_window_{n}', put((0, 0, 1.9))); w = F(m, put((0, 1.28, 1.95)), R=R @ rotm(0, 180, 0))
        w.add(loop_lathe([(.60, -.22), (1.62, -.22), (1.62, .04), (1.0, .06), (.88, .14), (.82, .17), (.68, .17), (.60, .12)], 88, .014), 'graphite', R=LZ); w.add(loop_lathe([(.585, -.16), (.645, -.16), (.645, .185), (.625, .20), (.585, .19)], 88, .008), 'chrome', R=LZ); w.add(hoop(.80, .05, .022, 88, .006), 'brass', (0, 0, .172), R=LZ); w.add(hoop(.665, .010, .010, 88, .002), 'glow_amber', (0, 0, .176), R=LZ); w.add(scale_uv(disc(.60), 1, 1), 'glass', (0, 0, .03), R=LZ); w.add(disc(.60), 'glass', (0, 0, -.11), R=LZ); [w.add(_head(.019), 'steel', (math.cos(a) * .735, math.sin(a) * .735, .170), R=LZ) for a in np.linspace(0, tau, 16, endpoint=False)]
        for a in (20, 160, 200, 340): a = math.radians(a); w.add(prism(octo(.20, .13, .03), .07, .010), 'pale', (math.cos(a) * .90, math.sin(a) * .90, .135), rot=(0, 0, math.degrees(a))); w.add(_head(.022), 'gun', (math.cos(a) * .90, math.sin(a) * .90, .170), R=LZ)
        w.add(tube([(-.34, -.74, .15), (-.34, -.74, .24), (.34, -.74, .24), (.34, -.74, .15)], .014, 12, .05), 'chrome'); w.panel(.70, .22, (0, -1.02, .03), mat='pale', c=.05, amber=.35); m.body()
        m.solid(rbox(1.5, 3, .2, 0), put((0, 1.5, 1.95)), R=R)
        s_ = m.parts.pop('walls-colonly'); b_ = s_.by['black'].pop(); m.parts['walls-colonly'] = s_; m.parts.setdefault(f'stop_{n}-colonly', Part()).by.setdefault('black', []).append(b_)
    m.solid(Piece([(-2, 0, -2), (2, 0, -2), (2, 0, 2), (-2, 0, 2)], [(0, 1, 2), (0, 2, 3), (0, 2, 1), (0, 3, 2)]))
    m.add(plate(4.16, 4.16, .08, .1, .01), 'dark', (0, 3.08, 0), rot=(90, 0, 0)); m.add(rbox(4.16, .1, 4.16, .01, 1), 'black', (0, -.6, 0));
    # ---- the hull round it: a sole plate under the whole floor, and walls behind the machines with ribs on them, open only where the ways go through
    m.add(plate(4.10, 4.10, .036, .02, .006), 'deck_rib', (0, -.076, 0), rot=(-90, 0, 0), rnd=.3)
    for k in range(4):
        R = rotm(0, k * 90, 0); put = lambda v: R @ np.asarray(v, float)
        for s in (-1, 1): m.add(plate(1.27, 3.62, .030, .02, .006), 'dark', put((s * 1.455, 1.24, 2.052)), R=R, rnd=.4); [m.add(rbox(.05, 3.5, .06, .008, 1), 'graphite', put((s * x, 1.24, 2.02)), R=R, rnd=.5) for x in (1.36, 1.80)]; m.add(rbox(.10, 2.9, .10, .012), 'graphite', put((s * .905, 1.36, 1.405)), R=R, rnd=.5)
        m.add(plate(1.72, .90, .030, .02, .006), 'dark', put((0, 2.63, 2.052)), R=R, rnd=.4)
    m.mark('spot_up', (0, H - .10, 0), (-90, 0, 0), energy=2.4, range=4, angle=62, color='#ffe4c4'); m.mark('probe_a', (0, 1.4, 0), size=[4.4, 3.4, 4.4]); fine(hush(indoors(m), lambda c, d: (math.hypot(c[0], c[2]) > 1.60 and c[1] > .92) or c[1] > 2.3 or c[1] < -.01)).save()          # niches and dome: lit from inside, no shadows needed

def ell(th, a=1.45, b=1.63, y0=1.05): t = math.radians(th); return np.array([a * math.cos(t), y0 + b * math.sin(t)])
def hull_bridge():
    """A walk through open space: a tube of curved glass on slim polished ribs, low consoles at the foot of it, one dark spine overhead."""
    L = 22; m = Mod('hull_bridge', L, 31); r = Route(m, [(0, 0), (0, L)], 1.5); g = m.rng; r.floor('rib', under=False); T0, T1 = -18, 77
    # ---- glass: two long curved sheets
    m.part('mv_glass_tube'); th = np.linspace(T0, T1, 22)
    for s in (-1, 1):
        P = np.array([ell(t) for t in th]); N = np.array([unit([math.cos(math.radians(t)) / 1.45, math.sin(math.radians(t)) / 1.63, 0]) for t in th]); zz = np.arange(0, L + .01, 2.2)
        for z0, z1 in zip(zz, zz[1:]):
            V = np.vstack([np.column_stack([P[:, 0] * s, P[:, 1], np.full(len(P), z)]) for z in (z0, z1)]); k = len(P); m.add(Piece(V, [q for i in range(k - 1) for q in ((i, i + 1, i + k + 1), (i, i + k + 1, i + k))], np.vstack([N * [s, 1, 1]] * 2)), 'glass')
    m.body(); arch = [np.array([-x, y, 0]) for x, y in (ell(t) for t in np.linspace(T0, 90, 30))] + [np.array([x, y, 0]) for x, y in (ell(t) for t in np.linspace(90, T0, 30))][1:]
    # ---- ribs: slim polished ones every bay, a heavy one at the ends and in the middle
    slim = barprof(.92)
    for q in np.arange(0, L + .01, 2.2):
        big = q in (0,) or abs(q - 11) < .1 or abs(q - 22) < .1; z = min(max(q, .16), L - .16); m.add(sweep(slim, [p + [0, 0, z] for p in arch]), 'chrome')
        if big:
            m.add(rail([p * [1.02, 1.0, 1] + [0, (p[1] - 1.05) * .03, z] for p in arch], .20, .13, .018, 0), 'graphite'); [m.add(rail([p * [.975, 1, 1] - [0, (p[1] - 1.05) * .035, 0] + [0, 0, z + d] for p in arch], .035, .05, .008, 0), 'gun') for d in (-.075, .075)]
            for t in np.linspace(T0 + 9, 180 - T0 - 9, 15): c = ell(t); n = -unit([math.cos(math.radians(t)), math.sin(math.radians(t)), 0]); m.add(_head(.014), 'steel', np.array([c[0] * .995, c[1], z + .104]), R=look((0, 0, 1)))
        for s in (-1, 1):                                       # feet of the ribs, clasped to the sill
            f = F(m, (s * 1.395, .60, z), rot=(0, -90 * s, 0)); f.add(prism(octo(.13 if not big else .30, .15, .03), .08, .010, 3), 'pale' if big else 'gun'); f.add(_head(.016), 'chrome', (0, .0, .040), R=LZ)
    for t in (33,):
        for s in (-1, 1): c = ell(t); n = -unit([math.cos(math.radians(t)) / 1.45 * s, math.sin(math.radians(t)) / 1.63, 0]); m.add(extrude(barprof(.62), (c[0] * s, c[1], .16), (c[0] * s, c[1], L - .16), n), 'chrome')
    # ---- the spine overhead: ducts, a rack of cable, and a line of soft light
    for z0 in np.arange(.02, L - .1, 2.2):
        z = z0 + 1.1; mt = 'pale' if int(z0 / 2.2) % 3 == 1 else 'graphite'; m.add(prism([(-.20, 2.475), (.20, 2.475), (.33, 2.56), (.36, 2.66), (.30, 2.80), (-.30, 2.80), (-.36, 2.66), (-.33, 2.56)], 2.17, .014, 3), 'graphite', (0, 0, z)); m.add(rail([(0, 2.472, z - .95), (0, 2.472, z + .95)], .17, .014, .004, 0), 'dark')
        for s in (-1, 1): f = F(m, (s * .345, 2.60, z), R=rotm(0, 90 * s, 0) @ rotm(24, 0, 0)); f.panel(1.10, .10, (-.35, .0, .002), mat=mt, t=.010, c=.02); f.vent(.44, .07, (.62, 0, .004), n=4)
        for s in (-1, 1): m.add(rail([(s * .125, 2.470, z - .98), (s * .125, 2.470, z + .98)], .012, .008, .002, 0), 'steel')
        [m.add(_head(.010), 'steel', (s * .165, 2.474, z + d), rot=(180, 0, 0)) for s in (-1, 1) for d in (-.95, 0, .95)]
        u = F(m, (0, 2.462, z), R=rotm(90, 0, 0)); u.panel(.15, .62, (0, .55, 0), mat=mt, t=.010, c=.02); u.add(quad(.10, .30), 'scr_level', (0, -.30, .010), rot=(0, 0, 90)) if int(z0 / 2.2) % 3 == 0 else u.panel(.15, .62, (0, -.55, 0), mat='graphite', t=.010, c=.02)
    for x, rr, mt in ((-.42, .024, 'brass'), (.42, .024, 'copper'), (-.475, .014, 'rubber'), (.475, .016, 'steel')): y = ell(math.degrees(math.acos(min(1, abs(x) / 1.45))))[1] - .055; m.add(tube([(x, y, .1), (x, y, L - .1)], rr, 12, 0), mt); [m.add(rbox(.07, .014, .035, .004, 1), 'gun', (x, y - rr * .2, z)) for z in np.arange(1.1, L, 2.2)]
    # ---- the sills: low consoles along both sides, with a polished handrail
    for s in (-1, 1):
        for i, z0 in enumerate(np.arange(.02, L - .1, 2.2)):
            z = z0 + 1.09; mt = 'pale' if (i + (s > 0)) % 4 == 0 else 'graphite'; m.add(prism([(0, -.35), (0, .13), (.030, .17), (.030, .27), (.012, .30), (.030, .40), (.16, .475), (.44, .555), (.60, .555), (.60, -.35)], 2.155, .012, 3), mt, (s * .815, 0, z), scale=(s, 1, 1)); m.add(rail([(s * .836, .150, z - 1.0), (s * .836, .150, z + 1.0)], .010, .008, .002, 0), 'glow_amber'); m.add(rail([(s * .834, .285, z - 1.05), (s * .834, .285, z + 1.05)], .020, .022, .004, 0), 'steel')
            f = F(m, (s * .848, .345, z), R=rotm(0, -90 * s, 0) @ rotm(-3, 0, 0)); f.panel(.92, .085, (-.46 * s, .006, -.006), mat='graphite' if mt == 'pale' else 'pale', t=.010, c=.018, amber=.5 if g.random() < .3 else 0); f.vent(.60, .070, (.50 * s, .006, -.004), n=4); lo = F(m, (s * .815, .02, z), R=rotm(0, -90 * s, 0)); lo.panel(1.5, .14, (0, .02, .001), mat='graphite', t=.008, c=.03)
            tp = F(m, (s * 1.115, .519, z), R=rotm(0, -90 * s, 0) @ rotm(-90 + 15.9, 0, 0))
            if (i + (s > 0) * 2) % 3 == 0:
                t = tray(tp, .92, .235, (0, 0, .001), c=.02); display(t, .25, .135, ('wave', 'bars', 'rows')[i % 3], (-.28, -.012, .006), 'gun', hood=.018); [dial(t, .040, (-.07 + j * .105, .025, .006)) for j in range(3)]; [jewel(t, (-.09 + j * .040, -.065, .006), .0062, g.random() < .7) for j in range(6)]; keys(t, 5, 4, (.335, -.012, .006), .024, .022)
            else: tp.panel(.80, .20, (-.42, 0, .001), mat='graphite' if mt == 'pale' else 'pale', t=.012, c=.04, inset=.03); tp.pipe([(.05, -.05, .022), (.35, -.05, .022), (.46, .05, .022), (1.0, .05, .022)], .014, 'brass', .06, 2); tp.pipe([(.05, .00, .022), (.32, .00, .022), (.42, .09, .022), (1.0, .09, .022)], .011, 'copper', .06, 2)
        for z in np.arange(1.1, L, 2.2): m.add(lathe([(0, 0), (.032, 0), (.034, .008), (.018, .018), (.013, .030), (.0105, .42), (.015, .43), (.015, .455), (0, .455)], 18, .0015), 'gun', (s * .895, .475, z)); m.add(lathe([(.019, -.022), (.026, -.018), (.026, .018), (.019, .022)], 20, .001), 'brass', (s * .895, .945, z), R=LZ)
        m.add(tube([(s * .895, .50, .30), (s * .895, .945, .42), (s * .895, .945, L - .42), (s * .895, .50, L - .30)], .0185, 16, .10), 'chrome')
    # ---- belly, and the collars where the tube meets the ship
    m.add(rbox(3.0, .12, L, .03), 'graphite', (0, -.42, L / 2)); [m.add(rail([(s * 1.38, -.10, .02), (s * 1.38, -.10, L - .02)], .12, .62, .03, 0), 'graphite') for s in (-1, 1)]; [m.add(rail([(s * 1.445, .52, .02), (s * 1.445, .52, L - .02)], .05, .06, .010, 0), 'chrome') for s in (-1, 1)]
    for z, d in ((.05, 1), (L - .05, -1)):
        for s in (-1, 1):
            o = [(s * c[0] * 1.09, c[1] + (c[1] - 1.05) * .07) for c in (ell(t) for t in np.linspace(-18, 90, 18))]; i_ = [(0, 2.19), (s * .50, 2.19), (s * .815, 1.71), (s * .815, .1), (s * .815, -.5), (s * 1.5, -.5)]; Q = [(a, b) for a, b in o + i_]; ar = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(Q, Q[1:] + Q[:1])); m.add(prism(Q if ar > 0 else Q[::-1], .10, .012, 2), 'graphite', (0, 0, z))
            f = F(m, (0, 0, z + d * .05), rot=(0, 0 if d > 0 else 180, 0)); q = s * d; f.panel(.26, .62, (q * 1.04, 1.18, 0), mat='pale', c=.05, t=.016, amber=.35); dial(f, .050, (q * 1.02, 1.62, .004)); f.pipe([(q * .90, .62, .02), (q * .90, 1.76, .02), (q * .56, 2.30, .02), (0, 2.34, .02)], .014, 'brass', .12, 3); [f.add(_head(.016), 'steel', (q * a, b, 0), R=LZ) for a, b in ((1.24, .84), (1.27, 1.40), (1.14, 1.90), (.80, 2.30), (.36, 2.42))]
        m.add(rail([(-.835, -.05, z + d * .06), (-.835, 1.715, z + d * .06), (-.51, 2.205, z + d * .06), (.51, 2.205, z + d * .06), (.835, 1.715, z + d * .06), (.835, -.05, z + d * .06)], .05, .035, .008, .18, 6), 'steel')
    for i, z in enumerate(np.arange(1.1, 21.5, 3.3)): m.lamp(((-1) ** i * .822, .215, z), 90 * (-1) ** i, w=.15, h=.060)
    for z in (5.5, 16.5): m.add(lathe([(0, 0), (.060, 0), (.072, .012), (.072, .05), (0, .05)][::1], 28, .004), 'gun', (0, 2.44, z)); m.add(lathe([(.05, .0), (0, -.004)], 28, 0), 'glow_lamp', (0, 2.438, z), rot=(0, 0, 0)); m.mark('spot_' + 'ab'[z > 9], (0, 2.42, z), (-90, 0, 0), energy=1.6, range=4, angle=62, color='#ffe2c0', fog=.2)
    m.mark('probe_a', (0, 1.3, 11), size=[4, 4, 23]); finish(hush(m, lambda c, d: c[1] < .02 or c[1] > 2.2 or (d[0] < .10 and c[1] < .62)), 4.4)

def core_bridge():
    """A grating hung through the ship's core. Great rings carry it; machines stand in the dark on both sides, and far below a barrel of light turns the shaft amber."""
    L = 22; m = Mod('core_bridge', L, 41); r = Route(m, [(0, 0), (0, L)], 1.5); g = m.rng; bar_ = rbox(.011, .034, 1.085, .003, 1); rod = rbox(1.42, .024, .009, .002, 1); UP = np.array([0, 1., 0])
    for q in np.arange(.0, L, 1.1):                          # open grating
        for x in np.linspace(-.70, .70, 17): m.add(bar_, 'steel', (x, -.02, q + .55))
        for z in np.linspace(.09, 1.01, 8): m.add(rod, 'gun', (0, -.022, q + z))
        m.add(rbox(1.54, .075, .060, .012), 'graphite', (0, -.045, q)); [m.add(_head(.012), 'steel', (s * .735, .0, q)) for s in (-1, 1)]
    for s in (-1, 1):                                        # the trough it lies in, a truss below, and the rail
        m.add(rail([(s * .765, -.035, 0), (s * .765, -.035, L)], .050, .12, .010, 0), 'graphite'); m.add(rail([(s * .765, .030, 0), (s * .765, .030, L)], .022, .012, .003, 0), 'chrome'); m.add(rail([(s * .70, -.46, 0), (s * .70, -.46, L)], .07, .07, .010, 0), 'graphite')
        zz = np.arange(0, L + .01, 1.1); [m.add(tube([(s * .74, -.09, zz[i]), (s * .70, -.44, zz[i + 1])] if i % 2 else [(s * .70, -.44, zz[i]), (s * .74, -.09, zz[i + 1])], .017, 9, 0), 'gun') for i in range(len(zz) - 1)]
        m.add(tube([(s * .84, .10, .24), (s * .84, 1.02, .34), (s * .84, 1.02, L - .34), (s * .84, .10, L - .24)], .0205, 14, .10), 'steel'); m.add(tube([(s * .84, .56, .32), (s * .84, .56, L - .32)], .010, 9, 0), 'gun'); m.add(rail([(s * .82, .075, .3), (s * .82, .075, L - .3)], .008, .10, .002, 0), 'gun')
        for z in np.arange(1.1, L, 2.2):
            m.add(prism([(0, -.30), (.030, -.30), (.055, .0), (.034, .30), (.022, .86), (-.022, .86), (-.022, .30), (-.030, .0)], .030, .006, 2), 'graphite', (s * .815, .16, z), scale=(s, 1, 1)); m.add(lathe([(.0205, -.030), (.029, -.026), (.029, .026), (.0205, .030)], 20, .001), 'brass', (s * .84, 1.02, z), R=LZ); m.add(lathe([(0, 0), (.020, 0), (.020, .010), (0, .012)], 16, .001), 'brass', (s * .855, .56, z), R=look((s, 0, 0))); [m.add(_head(.012), 'steel', (s * .800, y, z), R=look((-s, 0, 0))) for y in (.02, .10)]
        for i, z in enumerate(np.arange(2.2 if s > 0 else 4.4, 21, 4.4)): m.add(prism(octo(.24, .17, .03), .05, .008), 'gun', (s * .812, .17, z), rot=(0, 90, 0)); m.lamp((s * .795, .17, z), 90 * s, w=.14, h=.07)
    R0 = 3.42; CY = .62                                      # five great rings, one inside the next as you look along
    for k, z in enumerate((3.62, 7.1, 11.0, 14.9, 18.38)):
        c = np.array([0, CY, z]); (m.mark(f'omni_ring{k + 1}', (0, 3.05, z), energy=.75, range=5.2, color='#ffc892') if k % 2 == 0 else None); lf = F(m, (0, CY + R0 - .20, z), R=rotm(90, 0, 0)); lf.add(plate(.46, .16, .04, .03, .008), 'gun'); lf.add(rbox(.34, .05, .012, .003, 1), 'glow_lamp', (0, 0, .020)); m.add(loop_lathe([(R0 - .15, -.17), (R0 + .20, -.17), (R0 + .20, .17), (R0 - .15, .17)], 88, .024, n=1), 'graphite', c, R=LZ); m.add(loop_lathe([(R0 - .20, -.075), (R0 - .14, -.075), (R0 - .14, .075), (R0 - .20, .075)], 88, .012, n=1), 'steel', c, R=LZ); [m.add(hoop(R0 - .135, .016, .020, 88), 'brass', c + [0, 0, d], R=LZ) for d in (-.125, .125)]
        for i in range(24):
            a = (i + .5) / 24 * tau; u = np.array([math.cos(a), math.sin(a), 0]); Rf = np.column_stack([np.cross(UP * 0 + [0, 0, 1.], -u), [0, 0, 1.], -u])
            if i % 3 == 1: m.add(prism(octo(.30, .30, .05), .05, .010), 'pale' if i % 2 else 'graphite', c + u * (R0 - .155), R=Rf); [m.add(_head(.017), 'steel', c + u * (R0 - .182) + Rf @ [x, y, 0], R=look(-u)) for x in (-.10, .10) for y in (-.10, .10)]
            else: [m.add(_head(.014), 'steel', c + u * (R0 - .15) + [0, 0, d], R=look(-u)) for d in (-.11, .11)]
        for s in (-1, 1): m.add(rail([c + [s * 3.18, -1.10 - CY + .62, 0], (s * 1.6, -.62, z), (s * .74, -.50, z)], .10, .14, .016, .30, 6), 'graphite'); m.piston((s * 2.95, -1.75, z), (s * .95, -.60, z), .060, rod='chrome')
        m.add(rail([(-.86, -.50, z), (.86, -.50, z)], .12, .12, .014, 0), 'graphite')
    def column(x, z, kind, R):
        o = np.array([x, 0, z]); A = lambda p, mt, n=40, b=.010, y=0: m.add(lathe(p, n, b, n=1), mt, o + UP * y); flange = lambda y, rr, mt='gun': (A([(rr * .8, -.05), (rr, -.05), (rr, .05), (rr * .8, .05)], mt, 36, .008, y), [m.add(_head(.024), 'steel', o + [math.cos(a) * rr * .91, y + .05, math.sin(a) * rr * .91]) for a in np.linspace(0, tau, 8, endpoint=False)] if y < 3 else None)
        A([(R * .72, -7.6), (R * .72, 5.1)], 'dark', 32, 0)
        if kind == 'coil':
            for y0 in (-5.6, -2.9, .15, 2.75): P = [(R * .80, 0)] + [q for i in range(12) for q in ((R * .99, .05 + i * .160), (R * 1.0, .09 + i * .160), (R * .965, .110 + i * .160))] + [(R * .80, 2.10)]; m.add(lathe(P, 34, 0), 'winding', o + UP * y0); flange(y0 - .05, R * 1.14); flange(y0 + 2.15, R * 1.14); m.add(hoop(R * .78, .02, .30, 48, 0), 'glow_amber', o + UP * (y0 + 2.36))
            [m.add(rail([o + [math.cos(a) * R * 1.10, -7, math.sin(a) * R * 1.10], o + [math.cos(a) * R * 1.10, 5, math.sin(a) * R * 1.10]], .06, .06, .010, 0), 'steel') for a in np.radians([20, 110, 200, 290])]
        elif kind == 'tank':
            for y0, h in ((-6.2, 3.2), (-2.2, 4.4), (2.9, 2.0)): A([(R * .5, 0), (R * .82, .05), (R * .97, .18), (R, .36), (R, h - .36), (R * .97, h - .18), (R * .82, h - .05), (R * .5, h)], 'pale' if y0 < 0 else 'graphite', 48, .02, y0); [m.add(hoop(R + .022, .028, .10, 48, .006), 'steel', o + UP * (y0 + q)) for q in np.arange(.45, h - .3, .85)]
            f = F(m, o + [0, 1.35, 0], rot=(0, -90 if x > 0 else 90, 0)); f.panel(.52, .66, (0, 0, R - .055), mat='graphite', t=.05, c=.06, inset=.05); display(f, .26, .13, 'bars', (0, .14, R + .012), 'gun', hood=.03); [dial(f, .050, (q * .13, -.10, R + .012)) for q in (-1, 1)]; [f.pipe([(q * .34, -3.2, R + .05), (q * .34, 1.6, R + .05), (q * .34, 1.9, R * .6)], .030, 'brass' if q > 0 else 'copper', .15, 5) for q in (-1, 1)]
        elif kind == 'fins':
            fin = lathe([(R * .70, -.010), (R * 1.0, -.007), (R * 1.0, .007), (R * .70, .010)], 30, 0)
            for y0 in (-5.8, -2.3, 1.15): [m.add(fin, 'steel' if i % 6 else 'gun', o + UP * (y0 + i * .117)) for i in range(24)]; flange(y0 - .12, R * 1.10); flange(y0 + 2.90, R * 1.10)
            [m.add(tube([o + [math.cos(a) * R * .88, -6.4, math.sin(a) * R * .88], o + [math.cos(a) * R * .88, 4.6, math.sin(a) * R * .88]], .032, 10, 0), 'copper') for a in np.linspace(0, tau, 7, endpoint=False)]
        else:                                                # a column with light behind its slats
            m.add(lathe([(R * .80, -7), (R * .80, 4.9)], 28, 0), 'glow_amber', o); n = 14
            for i in range(n): a = (i + .5) / n * tau; m.add(rbox(.11, 11.9, tau * R * .92 / n * .84, .014), 'graphite', o + [math.cos(a) * R * .92, -1.05, math.sin(a) * R * .92], rot=(0, -math.degrees(a), 0))
            for y in np.arange(-6.4, 4.8, 1.60): flange(y, R * 1.12, 'gun' if int(y * 3) % 2 else 'steel')
    for x, z, kind, R in ((2.45, 5.35, 'tank', .52), (-2.45, 5.35, 'coil', .46), (2.45, 9.05, 'glow', .42), (-2.45, 9.05, 'fins', .54), (2.45, 12.95, 'fins', .54), (-2.45, 12.95, 'glow', .42), (2.45, 16.65, 'coil', .46), (-2.45, 16.65, 'tank', .52)): column(x, z, kind, R)
    for i in range(30):                                      # the crowd behind them
        s = (-1) ** i; x, z = s * g.uniform(3.9, 5.4), g.uniform(.5, 21.5); rr = g.choice([.08, .13, .20, .30, .42], p=[.25, .25, .2, .2, .1]); mt = g.choice(['graphite', 'dark', 'steel', 'foil', 'gun', 'brass'], p=[.3, .25, .15, .1, .1, .1]); m.add(lathe([(rr, -7.6), (rr, 5.1)], 24, 0), mt, (x, 0, z)); [m.add(hoop(rr * 1.12 + .012, rr * .12 + .02, .10, 20), g.choice(['steel', 'graphite', 'gun']), (x, y, z)) for y in np.arange(-6.6 + g.uniform(0, 1), 5, g.uniform(1.6, 2.8))]
    for x0, y, rr, mt in ((-1.55, 2.95, .10, 'foil'), (-1.22, 3.12, .045, 'brass'), (-1.05, 3.16, .03, 'copper'), (1.50, 3.02, .13, 'graphite'), (1.18, 3.16, .05, 'steel'), (.5, 3.55, .16, 'dark'), (-.4, 3.60, .10, 'steel'), (-1.9, -1.3, .16, 'graphite'), (1.95, -1.5, .12, 'foil'), (1.65, -1.05, .05, 'brass'), (-1.60, -.95, .04, 'copper')): m.add(tube([(x0, y, .1), (x0, y, L - .1)], rr, 18, 0), mt); [m.add(hoop(rr + .022, .03, .07, 22, .006), 'gun', (x0, y, z), R=LZ) for z in np.arange(1.2, L, 2.2)]
    for i, (z, s) in enumerate(((4.4, -1), (8.0, 1), (10.1, -1), (13.9, 1), (17.6, -1))): y = (3.0, -1.6)[i % 2]; m.pipe([(s * 1.5, y, z), (s * 2.3, y, z), (s * 2.3, y + (1.2 if i % 2 == 0 else -2.2), z), (s * 4.6, y + (1.2 if i % 2 == 0 else -2.2), z)], .075, 'steel' if i % 2 else 'copper', .22, 2, sides=18); m.flange((s * 1.95, y, z), (1, 0, 0), .075, 'gun')
    for k in range(4):                                       # slow pumps below the walk
        z = 4.9 + k * 4.07; s = (-1) ** k; x = s * 1.42; m.add(lathe([(0, -7), (.44, -7), (.44, -3.1), (.52, -3.0), (.52, -2.86), (.30, -2.78), (.30, -2.62), (.16, -2.58), (0, -2.58)], 48, .016), 'pale' if k % 2 else 'graphite', (x, 0, z)); [m.add(hoop(.465, .03, .07, 48, .006), 'brass', (x, y, z)) for y in (-3.5, -4.4, -5.3)]; [m.add(_head(.022), 'steel', (x + math.cos(a) * .41, -2.86 + .0, z + math.sin(a) * .41)) for a in np.linspace(0, tau, 12, endpoint=False)]
        for d in (-.36, .36): m.add(tube([(x, -2.9, z + d), (x, -.72, z + d)], .026, 14, 0), 'chrome'); m.add(rbox(.12, .10, .12, .016), 'gun', (x, -.70, z + d))
        m.part(f'mv_pump_{k + 1}', (x, -2.1, z)); m.add(lathe([(0, -.55), (.115, -.55), (.115, 1.0), (0, 1.0)], 32, .004), 'chrome', (x, -2.1, z)); m.add(prism([(-.44, -.06), (.44, -.06), (.44, .06), (.20, .13), (-.20, .13), (-.44, .06)], .22, .020, 3), 'brass', (x, -1.06, z), rot=(0, 90, 0)); [m.add(lathe([(0, -.09), (.055, -.09), (.055, .09), (0, .09)], 24, .006), 'steel', (x, -1.05, z + d)) for d in (-.36, .36)]; m.add(lathe([(0, 0), (.09, 0), (.09, .05), (.05, .08), (0, .08)], 28, .005), 'gun', (x, -.94, z)); m.body()
    for z0, z1, e in ((.22, 3.46, 0), (18.54, 21.78, 1)):    # the way in: a throat of machinery that opens on the shaft
        zc = (z0 + z1) / 2; ln = z1 - z0
        for s in (-1, 1):
            m.add(plate(ln, 7.5, .08, .05, .01), 'dark', (s * 1.95, 1.2, zc), rot=(0, -90 * s, 0)); fr = Frame(m, (s * 1.28, 0, 0), -90 * s); X_ = lambda z: (z if s > 0 else -z)
            for z in (z0 + .12, zc, z1 - .12): m.add(rail([(s * 1.62, -2.5, z), (s * 1.62, 2.35, z), (s * 1.30, 2.86, z), (s * .60, 3.10, z), (0, 3.10, z)], .22, .17, .018, .25, 5), 'graphite'); m.add(rail([(s * 1.525, -2.5, z), (s * 1.525, 2.33, z), (s * 1.24, 2.77, z), (s * .58, 3.005, z), (0, 3.005, z)], .07, .03, .006, .22, 5), 'steel'); [m.add(_head(.016), 'brass', (s * 1.508, y, z), R=look((-s, 0, 0))) for y in (-.6, .3, 1.2, 2.1)]
            for j, z in enumerate((z0 + .12 + (ln / 2 - .12) / 2, zc + (ln / 2 - .12) / 2)):
                BANKS[(4, 2, 3, 2, 2, 3, 5, 3)[(e * 4 + (s > 0) * 2 + j) % 8]](Frame(m, (s * 1.22, .02, z), -90 * s), 1.18); f = F(m, (s * 1.60, 0, z), rot=(0, -90 * s, 0)); f.add(prism([(-.62, -.9), (.62, -.9), (.62, .82), (.52, .96), (-.52, .96), (-.62, .82)], .34, .016, 3), 'graphite' if (j + e) % 2 else 'pale', (0, 0, -.10)); f.panel(.74, .52, (-.14, .46, .072), mat='pale' if (j + e) % 2 else 'graphite', inset=.05, t=.016, c=.06, amber=.35 if j else 0); f.vent(.22, .40, (.42, .46, .075)); f.add(tube([(-.62, -.2, .10), (.62, -.2, .10)], .035, 14, 0), 'brass'); f.add(tube([(-.62, -.34, .12), (.62, -.34, .12)], .05, 14, 0), 'foil'); f.panel(.90, .26, (0, 2.52 - .1, -.06), rot=(34, 0, 0), mat='graphite', t=.014, c=.05, inset=.03)
        m.add(plate(3.9, ln, .06, .05, .01), 'dark', (0, 3.30, zc), rot=(90, 0, 0))
    # ---- far below: a long barrel whose ribs stand against the light inside it
    m.add(lathe([(1.02, 0), (1.02, L)], 48, 0), 'glow_amber', (0, -6.1, 0), R=LZ); rb = loop_lathe([(1.0, -.13), (1.22, -.13), (1.22, .13), (1.0, .13)], 36, 0); [m.add(rb, 'graphite' if i % 5 else 'gun', (0, -6.1, .25 + i * .5), R=LZ) for i in range(44)]; [m.add(rail([(math.cos(a) * 1.24, -6.1 + math.sin(a) * 1.24, 0), (math.cos(a) * 1.24, -6.1 + math.sin(a) * 1.24, L)], .12, .10, .014, 0), 'steel') for a in np.radians([25, 65, 115, 155])]
    for s in (-1, 1): [m.add(plate(2.02, 13.4, .12, .1, .02), 'dark', (s * 5.9, -1.2, z), rot=(0, -90 * s, 0)) for z in np.arange(1, L, 2)]
    for z, d in ((.05, 1), (L - .05, -1)):                   # closed ends with the way through
        for a, b, e, h in ((-5.9, -1.24, -7.8, 5.1), (1.24, 5.9, -7.8, 5.1), (-1.24, 1.24, 2.66, 5.1), (-1.24, 1.24, -7.8, -.30)): m.add(plate(b - a, h - e, .06, .02, .008), 'dark', ((a + b) / 2, (e + h) / 2, z))
    portal(m, 0, 1); portal(m, L, -1)
    m.add(rbox(12, .1, L, .02, 1), 'black', (0, -7.8, L / 2)); m.add(rbox(12, .1, L, .02, 1), 'dark', (0, 5.1, L / 2)); [m.mark(f'omni_deep{i}', (s * 1.7, -4.0, z), energy=2.4, range=6.5, color='#ff9a4a') for i, (s, z) in enumerate([(1, 4), (-1, 11), (1, 18)])]
    for n_, at_, to in (('spot_a', (0, 4.4, 5.4), (.9, -2, 8.4)), ('spot_b', (0, 4.4, 16.6), (-.9, -2, 13.6))): aim(m, n_, at_, to, energy=3, range=11, angle=42, shadow=1 if n_ == 'spot_a' else 0); d = unit(np.subtract(to, at_)); m.add(lathe([(0, -.14), (.05, -.14), (.06, -.12), (.06, -.03), (.085, .02), (.085, .05), (.075, .05), (.07, .015), (0, .015)], 32, .004), 'gun', at_, R=look(d)); m.add(lathe([(.066, 0), (0, .004)], 28, 0), 'glow_lamp', np.asarray(at_) + d * .022, R=look(d))
    m.mark('probe_a', (0, 0, 11), size=[12, 13, 22]); finish(hush(indoors(m), lambda c, d: abs(c[0]) > 1.75 or c[1] < -.7 or c[1] > 2.9), 4.4)          # the shaft stays without shadows: only the walk throws them

def approach():
    """The short way to the bridge: machinery to starboard, the glass lift to port, and the doors to the glass ahead."""
    L = 6; m = Mod('approach', L, 51); r = Route(m, [(0, 0), (0, L)], 1.7); g = m.rng; c = np.array([-1.75, 0, 3.0]); UP = np.array([0, 1., 0]); r.floor(); r.skirt(1); r.skirt(-1, 0, 1.75); r.skirt(-1, 4.25, L); lining(r, 1, .50, L - .1, order=[0, 5, 1, 3]); lining(r, -1, .50, 1.78, order=[2]); lining(r, -1, 4.24, L - .1, order=[4]); r.lamps([(1, 1.5), (1, 4.5), (-1, 5.1), (-1, 1.2)], y=.16)
    # ---- closed all round, but for the ways through and the lift's shaft
    for s in (-1, 1): m.add(rbox(.06, 7.4, L, .002, 1), 'black', (s * 4.2, 1.24, L / 2))
    m.add(rbox(8.4, .06, L, .002, 1), 'black', (0, -2.46, L / 2))
    for x0, x1, z0, z1 in ((-4.2, -2.8, 0, L), (-.70, 4.2, 0, L), (-2.8, -.70, 0, 1.95), (-2.8, -.70, 4.05, L)): m.add(rbox(x1 - x0, .06, z1 - z0, .002, 1), 'black', ((x0 + x1) / 2, 4.94, (z0 + z1) / 2))
    for z in (.42, L - .02):
        for a, b, d, e in ((-4.2, -1.30, -2.46, 4.94), (1.30, 4.2, -2.46, 4.94), (-1.30, 1.30, 2.62, 4.94), (-1.30, 1.30, -2.46, -.10)): m.add(rbox(b - a, e - d, .04, .002, 1), 'black', ((a + b) / 2, (d + e) / 2, z))
    portal(m, L, -1); r.overhead(s0=.5, s1=L - .1, n=4)
    for z in (1.98, 4.02): m.add(prism([(-.10, -.1), (.10, -.1), (.10, 4.9), (-.10, 4.9)], .26, .014, 3), 'graphite', (-.985, 0, z)); f = F(m, (-.88, 0, z), rot=(0, 90, 0)); f.panel(.18, .80, (0, .82, .002), mat='pale', c=.03, t=.014, amber=.35 if z > 3 else 0); f.panel(.18, .52, (0, 1.62, .002), mat='graphite', c=.03, t=.014); display(f, .115, .080, 'rows', (0, 2.02, .004), 'gun'); [f.add(_head(.014), 'steel', (0, y, .002), R=LZ) for y in (.34, 1.30, 2.16)]
    m.add(rail([(-.94, 2.40, 1.95), (-.94, 2.40, 4.05)], .24, .22, .018, 0), 'graphite'); hd = F(m, (-.815, 2.40, 3.0), rot=(0, 90, 0)); hd.panel(1.30, .13, (0, 0, .002), mat='pale', c=.03, t=.014); display(hd, .34, .042, 'level', (0, 0, .018), 'gun')
    # ---- the lift: a round pad in a tube of glass, on two polished rails
    m.part('mv_lift', c); m.add(lathe([(0, -.10), (.60, -.10), (.64, -.06), (.64, -.004), (.60, .0), (0, .0)], 72, .008), 'gun', c); m.add(hoop(.615, .012, .006, 72, .001), 'glow_amber', c + UP * .002); m.add(hoop(.590, .030, .006, 72, .0015), 'steel', c + UP * .001); [m.add(prism(sector(.12, .545, a + 1, a + 59, 9), .006, .0015, 1), 'deck_rib' if i % 2 else 'deck', c + UP * .001, rot=(-90, 0, 0)) for i, a in enumerate(range(0, 360, 60))]; m.add(lathe([(.11, 0), (.11, .006), (.08, .010), (0, .010)], 40, .001), 'steel', c); m.add(lathe([(.16, -.1), (.16, -1.6), (0, -1.6)][::-1], 32, .01), 'steel', c); [m.add(_head(.012), 'steel', c + [math.sin(a) * .57, .003, math.cos(a) * .57]) for a in np.linspace(0, tau, 12, endpoint=False)]
    pc = c + [-.44, 0, 0]; m.add(lathe([(0, 0), (.046, 0), (.046, .008), (.024, .022), (.020, .05), (.016, .86), (.022, .88), (.022, .92), (0, .92)], 28, .002), 'gun', pc); k = F(m, pc + [.0, .955, 0], R=rotm(0, 90, 0) @ rotm(-50, 0, 0)); k.add(plate(.17, .13, .03, .02, .006), 'graphite'); dial(k, .034, (-.036, .008, .016)); [jewel(k, (.040, .030 - i * .030, .016), .0075, True, 'glow_amber' if i else 'glow_white') for i in range(3)]; m.body()
    for y in (.0, 2.27, 3.6, 5.14): m.add(loop_lathe([(.70, -.06), (.86, -.06), (.86, .06), (.70, .06)], 72, .010), 'gun' if y else 'steel', c + UP * y); m.add(hoop(.872, .012, .02, 72, .003), 'chrome', c + UP * y) if y else None; m.add(hoop(.712, .010, .010, 72, .002), 'glow_amber', c + UP * (y + .066)) if y in (2.27, 3.6) else None
    m.part('mv_glass_lift'); m.add(lathe([(.745, 2.33), (.745, 5.10)], 64, 0), 'glass', c); m.body(); [m.add(tube([c + [math.sin(a) * .79, -.05, math.cos(a) * .79], c + [math.sin(a) * .79, 5.14, math.cos(a) * .79]], .018, 12, 0), 'chrome') for a in np.radians([-150, -30, 150, 30])]
    for s in (-1, 1): p = c + [-.735, 0, s * .20]; m.add(rail([p + [0, -.1, 0], p + [0, 5.1, 0]], .05, .06, .008, 0), 'steel'); m.add(rail([p + [.034, -.1, 0], p + [.034, 5.1, 0]], .016, .022, .003, 0), 'chrome')
    for y in np.arange(.1, 5.0, .085): m.add(rbox(.020, .030, .10, .004, 1), 'gun', c + [-.735, y, 0])
    m.add(lathe([(.99, 5.0), (.90, 5.0), (.90, -.3), (.99, -.3)], 40, .008, 230), 'graphite', c, rot=(0, 155, 0)); 
    for i, a in enumerate((178, 206, 334, 362)): a = math.radians(a); o = np.array([math.sin(a), 0, math.cos(a)]); f = F(m, c + o * .898, rot=(0, math.degrees(a) + 180, 0)); f.panel(.34, .92, (0, .85, .000), mat='graphite' if i % 2 else 'pale', t=.012, c=.05, inset=.03); f.panel(.34, .62, (0, 1.72, .000), mat='graphite', t=.012, c=.05); f.panel(.34, 1.1, (0, 2.95, .000), mat='graphite' if i % 2 else 'dark', t=.012, c=.05)
    m.solid(lathe([(.86, 0), (.86, 3)], 20, 0, 230), c, rot=(0, 155, 0)); [m.solid(rbox(.3, 3, .3, 0), c + [.75, 1.5, s * .95]) for s in (-1, 1)]; m.solid(lathe([(0, 0), (.8, 0)], 24, 0), c + UP * .001)
    # ---- the doors to the glass: two leaves that close on a round lock, with tall slots to see through
    for s in (-1, 1):
        m.part(f'mv_door_{"r" if s > 0 else "l"}', (s * .45, 0, .16)); O = [(0, 0), (.86, 0), (.86, 1.90), (.55, 2.30), (0, 2.30)]; hx0, hx1, hy0, hy1 = .47, .60, .52, 1.78
        put = lambda P: [(x * s, y) for x, y in (P if s > 0 else P[::-1])]                       # the leaf is built round its window
        for P in ([(0, 0), (.86, 0), (.86, hy0), (0, hy0)], [(0, hy0), (hx0, hy0), (hx0, hy1), (0, hy1)], [(hx1, hy0), (.86, hy0), (.86, hy1), (hx1, hy1)], [(0, hy1), (.86, hy1), (.86, 1.90), (.55, 2.30), (0, 2.30)]): m.add(prism(put(P), .09, .006, 2), 'pale', (0, 0, .16))
        m.add(pane([(s * hx0, hy0, .16), (s * hx1, hy0, .16), (s * hx1, hy1, .16), (s * hx0, hy1, .16)]), 'glass')
        for d in (1, -1):
            f = F(m, (0, 0, .16 + d * .045), rot=(0, 0 if d > 0 else 180, 0)); q = s * d; rim = [(q * hx0, hy0), (q * hx1, hy0), (q * hx1, hy1), (q * hx0, hy1)]; RP, _ = fillet(rim, .03, 4, True); f.add(rail(np.column_stack([RP, np.zeros(len(RP))]), .022, .018, .004, 0, closed=True), 'chrome'); f.panel(.36, .34, (q * .235, .28, 0), mat='graphite', t=.012, c=.05, inset=.03); f.panel(.20, .34, (q * .70, .28, 0), mat='graphite', t=.012, c=.04); f.panel(.36, .36, (q * .235, 1.98, 0), mat='graphite', t=.012, c=.05, inset=.03, amber=.3 if s > 0 else 0); f.panel(.20, .92, (q * .73, 1.18, 0), mat='graphite', t=.012, c=.04)
            f.add(prism([(.0, -.62), (.085, -.62), (.20, -.36), (.20, .36), (.085, .62), (0, .62)] if q > 0 else [(0, .62), (-.085, .62), (-.20, .36), (-.20, -.36), (-.085, -.62), (0, -.62)], .030, .008, 2), 'graphite', (0, 1.15, .010))
            lk = lathe([(.0, .06), (.05, .06), (.06, .045), (.10, .045), (.105, .065), (.150, .065), (.158, .05), (.165, .0)][::-1], 24, .003, arc=180); f.add(lk, 'steel', (0, 1.15, .020), R=rotm(0, 0, 0 if q > 0 else 180) @ rotm(90, 0, 0)); f.add(lathe([(.120, .072), (.136, .072)][::-1], 24, 0, arc=180), 'glow_amber', (0, 1.15, .0205), R=rotm(0, 0, 0 if q > 0 else 180) @ rotm(90, 0, 0)); [f.add(_head(.011), 'gun', (q * math.cos(a) * .080, 1.15 + math.sin(a) * .080, .064), R=LZ) for a in np.radians([-60, 0, 60])]
            f.add(tube([(q * .30, .82, .0), (q * .30, .82, .055), (q * .30, 1.48, .055), (q * .30, 1.48, .0)], .012, 12, .03), 'chrome')
        m.add(rbox(.024, 2.26, .10, .008), 'rubber', (s * .012, 1.14, .16)); m.body()
    P = [(-1.0, -.05, .30), (-1.0, 1.95, .30), (-.62, 2.42, .30), (.62, 2.42, .30), (1.0, 1.95, .30), (1.0, -.05, .30)]; m.add(rail(P, .16, .24, .022, .1, 4), 'graphite'); m.add(rail([(x * .895, y - (.10 if y > 1 else 0), .385) for x, y, z in P], .05, .03, .008, .09, 4), 'steel'); m.add(rail([(x * .925, y - (.07 if y > 1 else 0), .392) for x, y, z in P], .010, .010, .002, .09, 4), 'glow_amber'); m.add(rail([(x * 1.14, y + (.10 if y > 1 else 0), .34) for x, y, z in P], .24, .10, .014, .1, 4), 'dark')
    for s in (-1, 1): f = F(m, (s * 1.0, 0, .382)); f.panel(.15, .50, (0, 1.32, 0), mat='pale', c=.03); f.panel(.15, .34, (0, .70, 0), mat='graphite', c=.03); [f.add(_head(.014), 'steel', (0, y, 0), R=LZ) for y in (.42, .96, 1.68)]
    m.mark('use_lift', (-.55, 0, 3.0), (0, 90, 0)); m.mark('lift_pad', c); m.mark('spot_a', (-1.75, 3.4, 3.0), (-90, 0, 0), energy=3, range=5, angle=40); aim(m, 'spot_b', (.0, 3.1, 2.2), (0, .9, .2), energy=1.6, range=4.2, angle=40, color='#ffdcb4', fog=.3); m.mark('probe_a', (-.5, 1.5, 3), size=[5, 4, 6.4]); finish(hush(indoors(m), lambda c, d: c[1] > 2.45 or c[1] < -.05 or abs(c[0]) > 1.6), 3.0)
for w in which: globals()[w]()
