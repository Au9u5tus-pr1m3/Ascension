"""Junctions, the glazed crossings between the hulls, the grated crossings over the core, and the short approach to the bridge."""
from kit import *; from dress import *; from parts_lead import *
import sys
which = sys.argv[1:] or ['node', 'hull_bridge', 'core_bridge', 'approach']
Y = np.array([0, 1., 0])

def node():
    m = Mod('node', 4, 21); g = m.rng; H = 2.55
    m.add(lathe([(0, -.05), (1.38, -.05), (1.38, -.012), (0, -.012)], 64, .006), 'deck', (0, 0, 0)); m.add(band(1.50, .10, .05, 72, .008), 'steel', (0, -.028, 0)); m.add(band(1.36, .02, .006, 72, .002), 'amber', (0, -.010, 0)); m.add(lathe([(0, -.012), (.42, -.012), (.42, .0), (.36, .004), (0, .004)], 48, .004), 'gun'); m.bolts([(math.sin(a) * 1.25, -.012, math.cos(a) * 1.25) for a in np.linspace(0, tau, 16, endpoint=False)], Y, .016, .006); m.bolts([(math.sin(a) * .39, .002, math.cos(a) * .39) for a in np.linspace(0, tau, 8, endpoint=False)], Y, .011, .005)
    for k in range(4):                                     # four throats and four corner columns
        R = rotm(0, k * 90, 0); put = lambda v: R @ np.asarray(v, float)
        m.add(plate(1.44, .60, .04, .03, .006), 'deck_rib' if k % 2 else 'deck', put((0, -.02, 1.70)), R=R @ rotm(-90, 0, 0)); [m.add(rail([put((s * .74, -.03, 1.42)), put((s * .74, -.03, 2.0))], .05, .07, .012, 0), 'steel') for s in (-1, 1)]
        P = [(.80, -.1), (.80, 1.5), (.72, 2.05), (.40, H - .1), (.40, H + .5), (2.0, H + .5), (2.0, -.1)]; C = R @ rotm(0, 45, 0)
        Q = [(-.86, 0), (.86, 0), (.70, .34), (-.70, .34)]; m.add(prism([(x, -z) for x, z in [(-.80, 0), (.80, 0), (1.5, .75), (-1.5, .75)]][::-1], .36, .02, 3), 'graphite', C @ np.array([0, .12, 1.52]), R=C @ rotm(-90, 0, 0)); m.add(prism([(x, -z) for x, z in [(-.72, .07), (.72, .07), (1.4, .75), (-1.4, .75)]][::-1], 1.75, .03, 3), 'pale' if k % 2 else 'graphite', C @ np.array([0, 1.2, 1.52]), R=C @ rotm(-90, 0, 0)); m.add(prism([(x, -z) for x, z in [(-.80, -.05), (.80, -.05), (1.5, .75), (-1.5, .75)]][::-1], .62, .03, 3), 'graphite', C @ np.array([0, 2.42, 1.50]), R=C @ rotm(-90, 0, 0))
        f = lambda x, y, d=0: C @ np.array([x, y, 1.59 - d]); F = C @ rotm(0, 180, 0)
        m.panel(1.05, .74, f(0, .82), R=F, mat='pale' if not k % 2 else 'graphite', inset=.06, amber=.35 if k == 0 else 0, t=.025); m.panel(.62, .60, f(.24 if k % 2 else -.24, 1.62), R=F, mat='graphite', t=.02, c=.08); m.vent(.34, .42, f(-.38 if k % 2 else .38, 1.62), R=F); m.pipe([f(-.66, .3, .06), f(-.66, 1.3, .06), f(-.6, 1.5, .06), f(-.6, 2.15, .06)], .022, 'brass', .06, 3); m.pipe([f(.67, .3, .05), f(.67, 2.15, .05)], .018, 'steel', 0, 3); m.lamp(f(0, .17, .02) , k * 90 + 45)
        m.add(rail([put(v) for v in ((-.92, -.05, 1.94), (-.92, 1.55, 1.94), (-.62, 2.2, 1.94), (.62, 2.2, 1.94), (.92, 1.55, 1.94), (.92, -.05, 1.94))], .12, .15, .018, .1, 4), 'steel'); m.add(rail([put(v) for v in ((-1.05, -.05, 1.90), (-1.05, 1.6, 1.90), (-.7, 2.36, 1.90), (.7, 2.36, 1.90), (1.05, 1.6, 1.90), (1.05, -.05, 1.90))], .16, .2, .02, .1, 4), 'graphite')
        m.solid(rbox(1.7, 3, .5, 0), C @ np.array([0, 1.5, 1.72]), R=C)
        # fillers for the sides that lead nowhere: a machine face, or a thick round window
        n = 'nesw'[[2, 1, 0, 3][k]] if False else 'sewn'[[0, 1, 3, 2][k]]
        n = {0: 's', 1: 'e', 2: 'n', 3: 'w'}[k]
        m.part(f'mv_blank_{n}', put((0, 0, 1.9))); m.add(plate(1.75, 2.35, .3, .3, .03, 3), 'graphite', put((0, 1.1, 1.95)), R=R); m.panel(1.2, .9, put((0, .75, 1.79)), R=R @ rotm(0, 180, 0), mat='pale', inset=.08, amber=.3, t=.035); m.panel(1.2, .72, put((0, 1.62, 1.79)), R=R @ rotm(0, 180, 0), mat='graphite', inset=.06, t=.03); m.add(lathe([(.20, 0), (.24, 0), (.24, .05), (.20, .06)], 40, .008), 'brass', put((0, 1.62, 1.75)), R=look(put((0, 0, -1)))); m.add(lathe([(0, .0), (.2, .0), (.17, .03), (0, .035)], 40, .004), 'gun', put((0, 1.62, 1.755)), R=look(put((0, 0, -1)))); m.body()
        m.part(f'mv_window_{n}', put((0, 0, 1.9))); W = look(put((0, 0, -1)))
        m.add(loop_lathe([(.62, -.2), (1.7, -.2), (1.7, .06), (.86, .06), (.80, .14), (.66, .14), (.62, .10)], 64, .014), 'graphite', put((0, 1.28, 1.95)), R=W); m.add(loop_lathe([(.60, -.16), (.66, -.16), (.66, .17), (.60, .17)], 64, .012), 'steel', put((0, 1.28, 1.95)), R=W); m.add(band(.75, .05, .03, 64, .008), 'brass', put((0, 1.28, 1.80)), R=W); m.add(disc(.61), 'glass', put((0, 1.28, 1.93)), R=W); m.add(disc(.61), 'glass', put((0, 1.28, 2.05)), R=W); m.bolts([put((math.cos(a) * .725, 1.28 + math.sin(a) * .725, 1.81)) for a in np.linspace(0, tau, 12, endpoint=False)], put((0, 0, -1)), .017, .012); m.body()
        m.solid(rbox(1.5, 3, .2, 0), put((0, 1.5, 1.95)), R=R)
        s_ = m.parts.pop('walls-colonly'); b_ = s_.by['black'].pop(); m.parts['walls-colonly'] = s_; m.parts.setdefault(f'stop_{n}-colonly', Part()).by.setdefault('black', []).append(b_)
    m.solid(Piece([(-2, 0, -2), (2, 0, -2), (2, 0, 2), (-2, 0, 2)], [(0, 1, 2), (0, 2, 3), (0, 2, 1), (0, 3, 2)]))
    m.add(band(1.75, .30, .22, 64, .02), 'graphite', (0, H + .15, 0)); m.add(band(1.42, .05, .08, 64, .012), 'steel', (0, H + .06, 0)); m.add(lathe([(0, 0), (.30, 0), (.34, .05), (.34, .3), (0, .3)], 40, .012), 'gun', (0, H + .02, 0)); m.add(lathe([(0, 0), (.22, 0), (.22, .012), (0, .012)], 40, .003), 'glow_white', (0, H + .012, 0)); m.add(plate(4.2, 4.2, .1, .1, .01), 'dark', (0, H + .55, 0), rot=(90, 0, 0))
    for k in range(7): a = g.uniform(0, tau); m.add(tube(hang((math.cos(a) * .3, H + .2, math.sin(a) * .3), (math.cos(a) * 1.6, H + .3, math.sin(a) * 1.6), .12), .02, 9, 0), g.choice(['rubber', 'brass', 'steel']))
    m.add(rbox(4.2, .1, 4.2, .01, 1), 'black', (0, -.6, 0)); m.mark('spot_up', (0, H - .02, 0), (-90, 0, 0), energy=2.4, range=4, angle=62, color='#ffe4c4'); m.mark('probe_a', (0, 1.4, 0), size=[4.4, 3.4, 4.4]); m.save()

def hull_bridge():
    m = Mod('hull_bridge', 22, 31); r = Route(m, [(0, 0), (0, 22)], 1.5); g = m.rng; r.floor('rib', under=False)
    for q in np.arange(0, 22.01, 2.2):
        P = [(-1.30, -.35), (-1.45, .55), (-1.30, 1.95), (-.72, 2.62), (.72, 2.62), (1.30, 1.95), (1.45, .55), (1.30, -.35)]; z = min(max(q, .1), 21.9); m.add(rail([(x, y, z) for x, y in P], .15, .20, .022, .08, 4), 'graphite'); m.add(rail([(x * .945, y * .96 + .02, z) for x, y in P], .05, .05, .01, .08, 4), 'steel'); m.bolts([(s * 1.33, y, z - .09) for s in (-1, 1) for y in (.7, 1.2, 1.7)], (0, 0, -1), .013, .009)
        if q < 21.5:
            for s in (-1, 1):
                m.add(tube([(s * 1.43, .52, q + .1), (s * 1.31, 1.93, q + 2.1)] if (int(q / 2.2) + (s > 0)) % 2 else [(s * 1.31, 1.93, q + .1), (s * 1.43, .52, q + 2.1)], .020, 10, 0), 'steel'); m.add(pane([(s * 1.44, .55, q), (s * 1.30, 1.95, q), (s * 1.30, 1.95, q + 2.2), (s * 1.44, .55, q + 2.2)]), 'glass'); m.add(pane([(s * 1.30, 1.95, q), (s * .72, 2.62, q), (s * .72, 2.62, q + 2.2), (s * 1.30, 1.95, q + 2.2)]), 'glass')
                m.add(prism([(0, -.35), (0, .24), (.06, .38), (.30, .44), (.48, .52), (.60, .52), (.56, -.35)], 2.14, .016, 3), 'pale' if (int(q / 2.2) + (s > 0)) % 3 == 0 else 'graphite', (s * .84, 0, q + 1.1), scale=(s, 1, 1)); m.panel(1.5, .26, (s * .838, .08, q + 1.1), rot=(0, -90 * s, 0), mat=g.choice(['pale', 'graphite', 'gun']), t=.014, c=.04, amber=.5 if g.random() < .25 else 0)
                m.pipe([(s * 1.12, .50, q + .12), (s * 1.12, .50, q + 2.08)], .022, 'brass', 0, 2); m.pipe([(s * 1.22, .50, q + .12), (s * 1.22, .50, q + 2.08)], .03, 'steel', 0, 1)
            m.add(plate(1.5, 2.12, .10, .05, .014), 'graphite', (0, 2.66, q + 1.1), rot=(90, 0, 0)); m.panel(1.0, 1.5, (0, 2.60, q + 1.1), rot=(90, 0, 0), mat='pale' if int(q / 2.2) % 3 == 1 else 'graphite', t=.02, inset=.08)
    for x in (-.45, .45): m.add(tube([(x, 2.52, 0), (x, 2.52, 22)], .035, 12, 0), 'brass' if x < 0 else 'steel')
    m.add(tube([(.2, 2.54, 0), (.2, 2.54, 22)], .06, 14, 0), 'foil'); [m.add(rail([(s * 1.45, .55, 0), (s * 1.45, .55, 22)], .10, .10, .016, 0), 'steel') for s in (-1, 1)]; [m.add(rail([(s * 1.30, 1.95, 0), (s * 1.30, 1.95, 22)], .09, .09, .014, 0), 'steel') for s in (-1, 1)]
    m.add(rbox(3.0, .12, 22, .03), 'graphite', (0, -.42, 11)); [m.add(rail([(s * 1.3, -.38, 0), (s * 1.3, -.38, 22)], .2, .24, .03, 0), 'graphite') for s in (-1, 1)]
    for i, z in enumerate(np.arange(1.8, 21, 3.6)): m.lamp(((-1) ** i * .835, .17 + .0, z), 90 * (-1) ** i)
    m.mark('probe_a', (0, 1.3, 11), size=[4, 4, 23]); m.mark('spot_a', (0, 2.5, 5.5), (-90, 0, 0), energy=1.4, range=4, angle=60); m.mark('spot_b', (0, 2.5, 16.5), (-90, 0, 0), energy=1.4, range=4, angle=60); m.add(lathe([(0, 0), (.10, 0), (.12, .03), (.12, .08), (0, .08)], 28, .006), 'gun', (0, 2.49, 5.5)); m.add(lathe([(0, 0), (.10, 0), (.12, .03), (.12, .08), (0, .08)], 28, .006), 'gun', (0, 2.49, 16.5)); m.save()

def core_bridge():
    m = Mod('core_bridge', 22, 41); r = Route(m, [(0, 0), (0, 22)], 1.5); g = m.rng
    for q in np.arange(.0, 22, 1.1):                         # open grating over a deep machine shaft
        for x in np.linspace(-.70, .70, 15): m.add(rbox(.012, .035, 1.08, .003, 1), 'steel', (x, -.02, q + .55))
        for z in np.linspace(.09, 1.01, 7): m.add(rbox(1.42, .026, .010, .003, 1), 'gun', (0, -.022, q + z))
        m.add(rbox(1.56, .09, .07, .014), 'graphite', (0, -.05, q))
    for s in (-1, 1):
        m.add(rail([(s * .76, -.03, 0), (s * .76, -.03, 22)], .06, .10, .012, 0), 'steel'); m.add(tube([(s * .82, 1.02, 0), (s * .82, 1.02, 22)], .024, 14, 0), 'steel'); m.add(tube([(s * .82, .55, 0), (s * .82, .55, 22)], .014, 10, 0), 'gun')
        for z in np.arange(.55, 22, 1.65): m.add(rail([(s * .80, -.12, z), (s * .82, .5, z), (s * .82, 1.02, z)], .04, .055, .008, 0), 'graphite'); m.add(lathe([(0, -.03), (.036, -.03), (.036, .03), (0, .03)], 16, .005), 'brass', (s * .82, 1.02, z), rot=(90, 0, 0))
        for i, z in enumerate(np.arange(2.2 if s > 0 else 4.0, 21, 3.6)): m.lamp((s * .80, .17, z), 90 * s, w=.15)
    for i in range(26):
        a = (-1) ** i; x, z = a * g.uniform(1.9, 5.2), g.uniform(.6, 21.4); rr = g.uniform(.18, .75) if abs(x) > 2.6 else g.uniform(.12, .3); mt = g.choice(['graphite', 'pale', 'dark', 'steel', 'foil', 'winding']); p = lathe([(rr, -7.5), (rr, 5.2)], 40, 0); m.add(p, mt, (x, 0, z)); [m.add(band(rr * 1.10, rr * .12 + .02, .12, 40, .014), g.choice(['steel', 'brass', 'graphite']), (x, y, z)) for y in np.arange(-6.5 + g.uniform(0, 1), 5, g.uniform(1.0, 2.2))]
    for k in range(4):                                       # slow pumps below the walk
        z = 3.2 + k * 5.2; s = (-1) ** k; m.add(lathe([(0, -5), (.62, -5), (.62, -2.5), (.7, -2.4), (.7, -2.2), (.2, -2.1), (0, -2.1)], 48, .02), 'pale' if k % 2 else 'graphite', (s * 1.55, 0, z)); m.part(f'mv_pump_{k + 1}', (s * 1.55, -2.1, z)); m.add(lathe([(0, 0), (.13, 0), (.13, 1.1), (.24, 1.14), (.24, 1.3), (0, 1.34)], 32, .01), 'steel', (s * 1.55, -2.1, z)); m.add(rbox(.9, .14, .18, .03), 'brass', (s * 1.55, -.92, z)); m.body()
    for k in range(14): y = g.uniform(-5.5, 4.2); x0 = g.uniform(-4.5, 4.5); y = y if not -.4 < y < 2.4 else y - 3 if y < 1 else y + 2; m.add(tube([(x0, y, 0), (x0, y, 22)], g.choice([.05, .09, .16, .26]), 18, 0), g.choice(['graphite', 'steel', 'brass', 'foil', 'dark']))
    for q in np.arange(1.1, 22, 4.4): m.add(rail([(-3.2, -3.4, q), (-3.0, 2.3, q), (-1.4, 3.5, q), (1.4, 3.5, q), (3.0, 2.3, q), (3.2, -3.4, q)], .3, .34, .04, .2, 4), 'graphite')
    for s in (-1, 1): [m.add(plate(2.05, 14, .12, .1, .02), 'dark', (s * 5.9, -1.4, z), rot=(0, -90 * s, 0)) for z in np.arange(1, 22, 2)]
    m.add(rbox(12, .1, 22, .02, 1), 'black', (0, -7.8, 11)); m.add(rbox(12, .1, 22, .02, 1), 'dark', (0, 5.1, 11)); [m.mark(f'omni_deep{i}', (s * 2.6, -4.2, z), energy=2.2, range=6.5, color='#ff9a4a') for i, (s, z) in enumerate([(1, 4), (-1, 11), (1, 18)])]; aim(m, 'spot_a', (0, 4.6, 5), (.8, -2, 8), energy=3, range=11, angle=40); aim(m, 'spot_b', (0, 4.6, 17), (-.8, -2, 14), energy=3, range=11, angle=40); m.mark('probe_a', (0, 0, 11), size=[12, 13, 22]); m.save()

def approach():
    m = Mod('approach', 6, 51); r = Route(m, [(0, 0), (0, 6)], 1.7); g = m.rng; r.keepout(-1, 1.6, 4.4); r.floor(); r.skirt(1); r.skirt(-1, 0, 1.6); r.skirt(-1, 4.4, 6); r.wall(1); r.wall(-1, 0, 1.6); r.wall(-1, 4.4, 6); r.lamps([(1, 1.2), (1, 4.6), (-1, 5.2)])
    c = np.array([-1.75, 0, 3.0])                            # the lift: a round pad in a glass tube
    m.part('mv_lift', c); m.add(lathe([(0, -.10), (.60, -.10), (.64, -.06), (.64, .0), (0, .0)], 56, .01), 'gun', c); m.add(band(.60, .03, .008, 56, .002), 'glow_amber', c + Y * .003); m.add(lathe([(0, 0), (.45, 0), (.45, .004), (0, .004)], 48, .001), 'deck_rib', c + Y * .002); m.add(lathe([(0, -1.6), (.16, -1.6), (.16, -.1), (0, -.1)], 32, .01), 'steel', c); m.body()
    for y in (.0, 2.25, 3.6, 5.2): m.add(loop_lathe([(.70, -.06), (.84, -.06), (.84, .06), (.70, .06)], 64, .012), 'steel', c + Y * y)
    m.add(lathe([(.72, 2.3), (.72, 5.2)], 56, 0), 'glass', c); [m.add(tube([c + [math.sin(a) * .77, -.05, math.cos(a) * .77], c + [math.sin(a) * .77, 5.2, math.cos(a) * .77]], .028, 12, 0), 'steel') for a in np.radians([-150, -90, -30, 150, 30 + 180])]
    m.add(lathe([(.86, -.3), (.95, -.3), (.95, 3.4), (.86, 3.4)], 40, .02, 200), 'graphite', c, rot=(0, 170, 0)); m.solid(lathe([(.86, 0), (.86, 3)], 20, 0, 230), c, rot=(0, 155, 0)); [m.solid(rbox(.3, 3, .3, 0), c + [.75, 1.5, s * .95]) for s in (-1, 1)]; m.solid(lathe([(0, 0), (.8, 0)], 24, 0), c + Y * .001)
    for s in (-1, 1): m.part(f'mv_door_{"r" if s > 0 else "l"}', (s * .45, 0, .16)); m.add(prism([(0, 0), (.86 * s, 0), (.86 * s, 1.9), (.55 * s, 2.3), (0, 2.3)][::s], .10, .018, 3), 'pale', (0, 0, .16)); m.panel(.56, .8, (s * .43, .7, .215), mat='pale', inset=.06, t=.02, amber=.3 if s > 0 else 0); m.panel(.5, .7, (s * .40, 1.6, .215), mat='graphite', inset=.05, t=.02); m.panel(.56, .8, (s * .43, .7, .105), rot=(0, 180, 0), mat='pale', inset=.06, t=.02); m.panel(.5, .7, (s * .40, 1.6, .105), rot=(0, 180, 0), mat='graphite', inset=.05, t=.02); m.add(rbox(.03, 1.9, .14, .01), 'rubber', (s * .016, 1.05, .16)); m.body()
    m.add(rail([(-1.0, -.05, .30), (-1.0, 1.95, .30), (-.62, 2.42, .30), (.62, 2.42, .30), (1.0, 1.95, .30), (1.0, -.05, .30)], .18, .24, .024, .1, 4), 'graphite'); r.frames(2.6, 1.0) if False else None; r.overhead(n=5)
    for z in np.arange(.5, 6, 1): m.add(plate(1.02, 6, .1, .06, .012), 'dark', (-3.1, 1.6, z), rot=(0, 90, 0)); 
    m.mark('use_lift', (-.55, 0, 3.0), (0, 90, 0)); m.mark('lift_pad', c); m.mark('spot_a', (-1.75, 3.4, 3.0), (-90, 0, 0), energy=3, range=5, angle=40); m.mark('probe_a', (-.5, 1.5, 3), size=[5, 4, 6.4]); m.save()
for w in which: globals()[w]()
