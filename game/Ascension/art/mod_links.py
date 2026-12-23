"""Junctions, and the short approach to the bridge. The crossings are built by mod_crossings.py."""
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

def approach():
    """The short way to the bridge: machinery to starboard, the glass lift to port, and the doors to the glass ahead."""
    L = 6; m = Mod('approach', L, 51); r = Route(m, [(0, 0), (0, L)], 1.7); g = m.rng; c = np.array([-1.75, 0, 3.0]); UP = np.array([0, 1., 0]); r.floor(); r.skirt(1); r.skirt(-1, 0, 1.75); r.skirt(-1, 4.25, L); lining(r, 1, .50, L - .1, order=[0, 5, 1, 3]); lining(r, -1, .50, 1.78, order=[2]); lining(r, -1, 4.24, L - .1, order=[4]); r.lamps([(1, 1.5), (1, 4.5), (-1, 5.1), (-1, 1.2)], y=.16)
    # ---- closed all round, but for the ways through and the lift's shaft
    burn(m, 15); hull(m, L, 4.2, -2.46, 4.92, z0=.44, seed=61, shaft=(-2.86, -.64, 1.90, 4.10)); tidy(m, L, both=(False, True)); gap = [(-1.30, 1.30, -.10, 2.62)]
    for a, b, d, e in ((-4.24, -1.30, -2.50, 4.98), (1.30, 4.24, -2.50, 4.98), (-1.30, 1.30, 2.62, 4.98), (-1.30, 1.30, -2.50, -.10)): m.add(rbox(b - a, e - d, .04, .002, 1), 'dark', ((a + b) / 2, (d + e) / 2, .42), rnd=.4)
    plating(m, -4.2, 4.2, -2.46, 4.92, (0, 0, .44), seed=62, holes=gap); plating(m, -4.2, 4.2, -2.46, 4.92, (0, 0, .40), rotm(0, 180, 0), seed=63, holes=gap, size=(1.0, 1.5), t=(.03, .07), mats=(('graphite', .5), ('dark', .3), ('pale', .2)))
    portal(m, L, -1); r.overhead(s0=.5, s1=L - .1, n=4)
    for z in (1.98, 4.02): m.add(prism([(-.10, -.1), (.10, -.1), (.10, 4.9), (-.10, 4.9)], .26, .014, 3), 'graphite', (-.985, 0, z)); f = F(m, (-.88, 0, z), rot=(0, 90, 0)); f.panel(.18, .80, (0, .82, .002), mat='pale', c=.03, t=.014, amber=.35 if z > 3 else 0); f.panel(.18, .52, (0, 1.62, .002), mat='graphite', c=.03, t=.014); display(f, .115, .080, 'rows', (0, 2.02, .004), 'gun'); [f.add(_head(.014), 'steel', (0, y, .002), R=LZ) for y in (.34, 1.30, 2.16)]
    m.add(rail([(-.94, 2.40, 1.95), (-.94, 2.40, 4.05)], .24, .22, .018, 0), 'graphite'); hd = F(m, (-.815, 2.40, 3.0), rot=(0, 90, 0)); hd.panel(1.30, .13, (0, 0, .002), mat='pale', c=.03, t=.014); display(hd, .34, .042, 'level', (0, 0, .018), 'gun')
    # ---- the lift: a round pad in a lined shaft, with its winding gear. All of it is in parts_lift.py
    import parts_lift; parts_lift.low(m, c); parts_lift.way_in(m, c)
    m.solid(lathe([(.86, 0), (.86, 3)], 20, 0, 230), c, rot=(0, 155, 0)); m.solid(parts_lift.flip(lathe([(.86, 0), (.86, 3)], 20, 0, 230)), c, rot=(0, 155, 0)); [m.solid(rbox(.3, 3, .3, 0), c + [.75, 1.5, s * .95]) for s in (-1, 1)]; m.solid(lathe([(.8, 0), (0, 0)], 24, 0), c + UP * .001)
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
    import parts_shell as ps
    for mt, l in m.parts['body'].by.items():                 # what runs under the deck stops at the bulkhead, and the black sheet under the floor is not needed behind a hull
        l[:] = [(q, r_, w_) for p_, r_, w_ in l for q in [ps.clip(p_, .41, 1) if p_.V[:, 1].max() < -.02 and p_.V[:, 2].min() < .38 and p_.V[:, 2].max() > .45 else p_] if q is not None and not (mt == 'black' and np.ptp(p_.V[:, 0]) > 5)]
    m.mark('use_lift', (-.55, 0, 3.0), (0, 90, 0)); m.mark('lift_pad', c); aim(m, 'spot_a', (-2.40, 4.78, 3.42), (-1.66, .0, 2.94), energy=3.2, range=6.2, angle=26); aim(m, 'spot_b', (.0, 3.1, 2.2), (0, .9, .2), energy=1.6, range=4.2, angle=40, color='#ffdcb4', fog=.3); m.mark('probe_a', (-.5, 1.5, 3), size=[5, 4, 6.4]); finish(hush(indoors(m), lambda c, d: c[1] > 2.45 or c[1] < -.05 or abs(c[0]) > 1.6), 3.0)
for w in which: globals()[w]()
