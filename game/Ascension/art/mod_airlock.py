"""The airlock: one great cut-corner hatch with a round eye in it, looking down on the hull. A line on a reel, two boots in clamps."""
from parts_port import *
L = 14; m = Mod('airlock', L, 57); r = Way(m, [(0, 0), (.22, 2.0), (.62, 4.6), (.62, 9.4), (.2, 12.0), (0, 14)], gaps=[(-1, 5.3, 8.7)]); g = m.rng
H = np.array([-2.02, 1.40, 7.0]); F = facing(X); hp = lambda a, b, c=0: H + F @ np.array([a, b, c], float)      # a right (towards the bow), b up, c into the room
r.floor(); r.keepout(-1, 4.4, 9.6, -.1, 9); r.skirt(-1, 0, r.z_to_s(4.55)); r.skirt(-1, r.z_to_s(9.45)); r.skirt(1); r.wall(-1, 0, 4.4); r.wall(-1, 9.6); r.wall(1); r.frames(3.4, 1.7, 4.2); r.frames(3.4, 10.4); r.overhead(n=7)

# ---------------------------------------------------------------- the hatch wall
OP, LF = oct_soft(1.94, 2.10, .54, .05, 96), oct_soft(1.86, 2.02, .52, .05, 96); wall = holed(octo(3.36, 3.3, .3), OP, .16, .02, 96); m.add(wall, 'graphite', hp(0, .10, -.16), R=F)
m.add(framed(OP, [(-.02, -.40), (.10, -.40), (.10, .035), (.055, .075), (.02, .075), (-.02, .03)], .012), 'steel', hp(0, 0), R=F); m.add(framed(OP, [(-.055, -.10), (.0, -.10), (.0, -.045), (-.055, -.045)], .012), 'rubber', hp(0, 0), R=F); m.add(framed(OP, [(.10, .0), (.20, .0), (.20, .022), (.10, .03)], .008), 'dark', hp(0, 0), R=F)
for i in range(28): p = polar(OP, 28)[0][i]; n = p / np.linalg.norm(p); m.bolts([hp(*(p + n * .075), .062)], X, .017, .012)
def cover(P, at, t=.05, mat='pale', amber=None, inset=True, br=.013, part=None):
    """A pale cut-corner shield with its own shadow gap and an amber edge where a worker might catch a sleeve."""
    P = ccw(np.array(P, float)); c = P.mean(0); m.add(prism(c + (P - c) * 1.035, .02, .004, 1), 'dark', hp(*at), R=F, part=part); m.add(prism(P, t, .014, 3), mat, hp(at[0], at[1], at[2] + t / 2), R=F, part=part)
    if inset: q = c + (P - c) * .80; m.add(prism(q, .012, .004), mat, hp(at[0], at[1], at[2] + t + .003), R=F, part=part)
    for p in P: q = p + (c - p) * (.055 / max(.06, np.linalg.norm(c - p))) * 1.3; m.bolts([hp(at[0] + q[0], at[1] + q[1], at[2] + t)], X, br, br * .7, part=part)
    if amber:
        a, b = P[amber[0]], P[amber[1]]; mid, d = (a + b) / 2, b - a; ln = np.linalg.norm(d); an = math.degrees(math.atan2(d[1], d[0])); nn = np.array([d[1], -d[0]]) / ln; mid = mid - nn * .022; m.add(rbox(ln * .86, .034, .004, .001, 1), 'amber', hp(at[0] + mid[0], at[1] + mid[1], at[2] + t + .001), R=F @ rotm(0, 0, an), part=part)
cover([(-.16, -.62), (.16, -.50), (.16, .50), (-.16, .62)], (1.36, .05, .0), amber=(3, 0)); cover([(-.17, -.50), (.17, -.62), (.17, .62), (-.17, .50)], (-1.37, .05, .0))
for s in (-1, 1): cover([(-.40, -.10), (.40, -.10), (.28, .11), (-.40, .11)] if s > 0 else [(-.40, -.10), (.40, -.10), (.40, .11), (-.28, .11)], (s * .52, 1.36, .0), amber=None if s > 0 else (0, 1)); cover([(-.42, -.09), (.42, -.09), (.42, .09), (-.42, .09)], (s * .50, -1.24, .0), mat='graphite')
for k, (a, mt, rr) in enumerate(((1.60, 'brass', .024), (1.655, 'steel', .018), (-1.60, 'brass', .02), (-1.65, 'steel', .026))): m.pipe([hp(a, -1.4, .05), hp(a, -.2, .05), hp(a, .9, .05), hp(a, 1.85, .05)], rr, mt, .05, 4)

# ---------------------------------------------------------------- the leaf
HX = -1.045; m.part('mv_hatch', hp(HX, 0, .10))
IN, IN2 = oct_soft(1.40, 1.46, .41, .04, 96), oct_soft(1.26, 1.32, .37, .04, 96)
m.add(holed(LF, IN, .17, .018, 96), 'graphite', hp(0, 0, -.05), R=F); m.add(framed(LF, [(-.05, -.30), (-.002, -.30), (-.002, -.04), (-.05, -.04)], .01), 'steel', hp(0, 0), R=F)
m.add(rings([np.column_stack([q, np.full(96, z)]) for q, z in ((IN + outw(IN) * .004, .112), (IN - outw(IN) * .008, .108), (IN2 + outw(IN2) * .012, .012), (IN2, .0), (IN2 - outw(IN2) * .03, -.004))], [0, 1, 0, 1, 0]), 'steel', hp(0, 0), R=F)
m.add(holed(IN2 * 1.02, circle(.40, 64), .05, .008, 96), 'steel', hp(0, .06, -.05), R=F) if False else m.add(holed(IN2 * 1.02, circle(.415, 64), .05, .008, 96), 'gun', hp(0, 0, -.05), R=F)
WR = .315; port(m, hp(0, 0, .0), X, WR, .36, .06, 'steel', 'graphite', 12, part='mv_hatch'); m.add(loop_lathe([(WR * 1.50, -.03), (WR * 1.66, -.03), (WR * 1.66, .018), (WR * 1.50, .026)], 72, .007), 'gun', hp(0, 0), R=look(X))
for i in range(8): a = (i + .5) / 8 * tau; q = polar(IN2 * .90, 8, (0, 0))[0]; m.add(lathe([(0, 0), (.028, 0), (.028, .008), (.021, .014), (0, .014)], 20, .003), 'steel', hp(math.cos(a) * .585, math.sin(a) * .60), R=look(X)); m.bolts([hp(math.cos(a) * .585, math.sin(a) * .60, .012)], X, .013, .009)
cover([(-.115, -.42), (.115, -.55), (.115, .42), (-.115, .30)], (.815, .06, .12), .04, amber=(1, 2), part='mv_hatch'); cover([(-.115, -.30), (.115, -.42), (.115, .55), (-.115, .42)], (-.815, .10, .12), .04, part='mv_hatch') if False else None
cover([(-.20, -.20), (.02, -.20), (.20, -.02), (.20, .10), (-.20, .10)][::1], (-.70, .80, .12), .035, amber=(1, 2), part='mv_hatch', br=.011) if False else None
# corner shields that follow the cut corners, as if they had been riveted on after someone was hurt
for sx, sy in ((-1, -1), (1, 1), (1, -1), (-1, 1)):
    Pq = np.array([(sx * .895, sy * .28), (sx * .895, sy * .485), (sx * .415, sy * .975), (sx * .20, sy * .975), (sx * .20, sy * .80), (sx * .36, sy * .80), (sx * .745, sy * .42), (sx * .745, sy * .28)])
    m.add(prism(ccw(Pq), .036, .012, 3), 'pale' if (sx, sy) in ((-1, -1), (1, 1)) else 'graphite', hp(0, 0, .138), R=F); m.bolts([hp(sx * a, sy * b, .156) for a, b in ((.82, .33), (.82, .47), (.40, .885), (.25, .885), (.61, .68))], X, .013, .009)
    if (sx, sy) in ((-1, -1), (1, 1)): m.add(rbox(.62, .03, .004, .001, 1), 'amber', hp(sx * .635, sy * .71, .1565), R=F @ rotm(0, 0, -45 * sx * sy))
# the wheel, its gearbox, and four rods that drive the dogs
WC = (0, -.775); m.add(prism(octo(.40, .23, .05), .09, .014, 3), 'graphite', hp(WC[0], WC[1], .15), R=F); m.add(lathe([(0, 0), (.075, 0), (.075, .05), (.055, .07), (.055, .12), (0, .12)], 36, .006), 'brass', hp(WC[0], WC[1], .19), R=look(X))
for k, (a, b) in enumerate((((.20, WC[1]), (.90, WC[1] + .33)), ((-.20, WC[1]), (-.90, WC[1] + .33)))): m.add(tube([hp(a[0], a[1], .165), hp(b[0] * .62, a[1], .165), hp(b[0] * .97, b[1], .175)], .019, 14, .06), 'steel')
m.part('mv_hatch_wheel', hp(WC[0], WC[1], .30), parent='mv_hatch'); R0 = .205; c = hp(WC[0], WC[1], .32); m.add(sweep(circle(.0165, 12), [c + F @ [math.cos(a) * R0, math.sin(a) * R0, 0] for a in np.linspace(0, tau, 56, endpoint=False)], True), 'steel', wear=1); m.add(lathe([(0, -.03), (.045, -.03), (.05, -.02), (.05, .02), (.038, .032), (0, .032)], 32, .005), 'brass', c, R=look(X)); m.bolts([c + X * .03], X, .018, .012)
for i in range(4): a = i / 4 * tau + .4; m.add(rail([c + F @ [math.cos(a) * .04, math.sin(a) * .04, -.005], c + F @ [math.cos(a) * .12, math.sin(a) * .12, .0], c + F @ [math.cos(a) * R0, math.sin(a) * R0, 0]], .022, .012, .004, .03), 'graphite')
for i in range(8): a = i / 8 * tau; q = c + F @ [math.cos(a) * R0, math.sin(a) * R0, 0]; t = F @ [-math.sin(a), math.cos(a), 0]; m.add(lathe([(.0168, -.026), (.0205, -.022), (.0205, .022), (.0168, .026)], 12, .002), 'rubber', q, R=look(t))
m.part('mv_hatch_latch', hp(1.0, .10, .20), parent='mv_hatch'); D = [hp(1.02, -.27, .10), hp(1.02, -.27, .20), hp(1.02, .30, .20), hp(1.02, .30, .10)]
m.body()
# the latch post on the wall, and the hinges
la = 1.105
m.add(prism([(-.05, -.40), (.075, -.31), (.075, .31), (-.05, .40), (-.05, .33), (.028, .26), (.028, -.26), (-.05, -.33)], .06, .012, 3), 'pale', hp(la + .045, .10, .15), R=F); m.add(tube([hp(la, -.36, .15), hp(la, .36, .15)], .017, 14, 0), 'steel')
for b in (-.26, .26): m.add(lathe([(.016, -.045), (.034, -.045), (.034, .045), (.016, .045)], 20, .005), 'gun', hp(la, .10 + b, .15), R=look(Y))
m.add(rbox(.11, .12, .09, .014, 3), 'brass', hp(la - .06, .10, .15), R=F); m.add(prism(octo(.17, .26, .03), .11, .014, 3), 'pale', hp(la - .19, .10, .19), R=F, part='mv_hatch'); m.bolts([hp(la - .19, .10 + b, .247) for b in (-.09, .09)], X, .013, .009, part='mv_hatch')
for b in (-.58, .58):
    m.add(prism(octo(.20, .30, .035), .13, .016, 3), 'pale', hp(HX - .19, b, .13), R=F); m.bolts([hp(HX - .22, b + e, .195) for e in (-.10, .10)], X, .015, .010); m.add(prism(octo(.17, .28, .03), .10, .014, 3), 'pale', hp(HX + .18, b, .17), R=F, part='mv_hatch'); m.bolts([hp(HX + .20, b + e, .22) for e in (-.09, .09)], X, .014, .010, part='mv_hatch')
    m.add(lathe([(0, -.17), (.026, -.17), (.026, .17), (0, .17)], 24, .004), 'brass', hp(HX, b, .13), R=look(Y))
    for k, e in enumerate((-.115, 0, .115)): m.add(lathe([(.027, -.05), (.052, -.05), (.052, .05), (.027, .05)], 28, .007), 'gun' if k % 2 == 0 else 'brass', hp(HX, b + e, .13), R=look(Y), part=None if k % 2 == 0 else 'mv_hatch'); m.add(rbox(.12, .085, .055, .01), 'gun' if k % 2 == 0 else 'steel', hp(HX + (-.075 if k % 2 == 0 else .075), b + e, .13), R=F, part=None if k % 2 == 0 else 'mv_hatch')

# ---------------------------------------------------------------- the bay round it
XF = 0.62 - .725                                          # path edge at the bay
m.add(rbox(1.92, .06, 3.52, .01), 'deck_rib', (-1.10, -.032, 7.0)); m.add(rail([(-2.0, .012, 5.32), (XF - .10, .012, 5.32), (XF - .10, .012, 8.68), (-2.0, .012, 8.68)], .05, .03, .008, .04), 'steel'); m.add(rbox(.045, .004, 3.1, .001, 1), 'amber', (-1.80, .001, 7.0)); m.add(rbox(2.2, .16, 3.6, .02), 'dark', (-1.1, -.16, 7))
ground(m, -1.98, XF + .1, 5.38, 8.62); wallrun(m, [(XF + .02, 5.36), (-1.52, 5.36), (-1.70, 5.6), (-1.70, 8.4), (-1.52, 8.64), (XF + .02, 8.64)])
SB = facing(Z); zb = 5.26; sb = lambda a, b, c=0: np.array([-1.02, 0, zb]) + SB @ np.array([a, b, c], float)               # bow-side wall of the bay: faces +z. a runs towards starboard
m.add(holed([(-1.05, .02), (.98, .02), (.98, 3.0), (-1.05, 3.0)], np.array(oct_soft(.80, .60, .10, .03)) + [.02, .62], .12, .014, 96, (.02, .62)), 'graphite', sb(0, 0, -.12), R=SB); m.add(rbox(.95, .75, .02, .004, 1), 'dark', sb(.02, .62, -.26), R=SB); m.add(framed(oct_soft(.80, .60, .10, .03), [(-.012, -.26), (.03, -.26), (.03, .016), (-.012, .016)], .008), 'steel', sb(.02, .62), R=SB)
def boot(at):
    """Sole towards you: tread blocks, a pale welt, the dark upper going away into the clamp."""
    s = np.array([(-.046, -.145), (.044, -.145), (.057, -.10), (.050, -.02), (.062, .06), (.056, .125), (.018, .162), (-.026, .158), (-.054, .115), (-.056, .05), (-.044, -.02), (-.054, -.10)]); S_, _ = fillet(s, .03, 3, True); p = lambda a, b, c: at + SB @ np.array([a, b, c], float)
    m.add(prism(S_ * 1.10, .030, .009, 3), 'pale', p(0, 0, -.012), R=SB); m.add(prism(S_, .03, .006, 2), 'rubber', p(0, 0, .010), R=SB)
    for y in np.arange(-.125, .14, .0265):
        half = np.interp(y, [-.145, -.10, -.02, .06, .125, .16], [.040, .049, .042, .053, .048, .015])
        for sx in (-1, 1): m.add(prism([(0, -.007), (half * .92, -.0005), (half * .92, .0105), (0, .004)], .014, .0025, 1), 'rubber', p(sx * .004, y, .029), R=SB, scale=(sx, 1, 1))
    m.add(prism(S_ * .52 + [0, .055], .012, .003), 'dark', p(0, -.055, .031), R=SB) if False else None
    up = [np.column_stack([S_ * k + [0, dy], np.full(len(S_), z)]) for z, k, dy in ((-.02, 1.02, 0), (-.05, 1.08, 0), (-.10, 1.05, -.01), (-.15, .92, -.03), (-.24, .86, -.05))]; m.add(rings(up[::-1], None), 'leather', p(0, 0, 0), R=SB)
for a in (-.155, .175):
    c = sb(.02 + a, .63, -.02); boot(c); m.add(rail([c + SB @ [-.105, -.02, -.10], c + SB @ [-.095, -.02, .045], c + SB @ [.095, -.02, .045], c + SB @ [.105, -.02, -.10]], .010, .044, .003, .03), 'steel'); m.add(rbox(.04, .065, .03, .006, 3), 'brass', c + SB @ [.098, -.02, .035], R=SB); m.bolts([c + SB @ [.098, -.02 + e, .05] for e in (-.02, .02)], Z, .007, .005)
    m.add(prism([(-.11, -.035), (.11, -.035), (.09, .035), (-.09, .035)], .12, .012, 3), 'graphite', c + SB @ [0, -.19, -.02], R=SB)
m.panel(.84, .10, sb(.02, .235), R=SB, t=.02, mat='pale', c=.02, amber=.5); m.panel(.30, .42, sb(.78, .62), R=SB, t=.02, mat='graphite', c=.05); m.panel(.34, .5, sb(-.78, .66), R=SB, t=.024, mat='pale', c=.07, inset=.04); m.panel(.5, .62, sb(-.66, 1.50), R=SB, t=.03, mat='graphite', c=.09, inset=.05, amber=.3)
# the reel: its drum turns about x, so from the hatch you see the line, and from the path you see the wheel
rc = sb(.20, 1.63, .30); m.add(prism([(-.23, -.34), (.12, -.34), (.27, -.18), (.27, .18), (.12, .34), (-.23, .34)], .12, .018, 3), 'pale', rc + [-.255, 0, -.04], R=facing(X)); m.bolts([rc + [-.19, a, b - .04] for a, b in ((-.27, .14), (.27, .14), (-.27, -.12), (.27, -.12))], X, .016, .011); m.add(prism(octo(.62, .16, .04), .26, .016, 3), 'graphite', rc + [0, -.36, -.18], R=SB); m.add(prism(octo(.62, .12, .03), .2, .014, 3), 'graphite', rc + [0, .37, -.2], R=SB); m.add(rbox(.62, .78, .08, .014), 'dark', rc + [0, 0, -.27], R=SB)
m.add(lathe([(0, 0), (.05, 0), (.05, .10), (.07, .12), (.07, .17), (0, .17)], 32, .008), 'steel', rc + X * .20, R=look(X)); m.add(prism([(-.07, -.36), (.07, -.36), (.05, .06), (-.05, .06)], .05, .012, 3), 'pale', rc + [.34, 0, 0], R=facing(X)); m.bolts([rc + [.366, y, 0] for y in (-.30, -.18)], X, .014, .010)
m.part('mv_reel', rc); m.add(lathe([(0, -.20), (.13, -.20), (.13, .19), (0, .19)], 40, .006), 'gun', rc, R=look(X))
for x, k in ((-.185, .27), (.185, .275)): m.add(loop_lathe([(.10, -.012), (k - .02, -.012), (k, -.02), (k + .008, 0), (k, .02), (k - .02, .012), (.10, .012)], 64, .005), 'gun' if x > 0 else 'steel', rc + X * x, R=look(X)); m.add(band(k + .010, .022, .036, 64, .004), 'brass', rc + X * x, R=look(X)) if x > 0 else None
for i in range(6): a = i / 6 * tau; m.add(lathe([(.0, 0), (.022, 0), (.022, .008), (0, .008)], 18, .003), 'gun', rc + [.196, math.cos(a) * .19, math.sin(a) * .19], R=look(X)); m.add(rbox(.007, .05, .012, .003), 'dark', rc + [.198, math.cos(a + .5) * .235, math.sin(a + .5) * .235], R=facing(X) @ rotm(0, 0, 0))
m.add(wound(.158, .0275, 6.0, .285, 1, 12, 42, .004), 'foil', rc, R=look(X)); m.add(wound(.206, .0275, 3.2, .15, 1, 12, 42, .004, 3), 'foil', rc + [-.055, 0, 0], R=look(X)); m.add(band(.243, .012, .05, 48, .004), 'rubber', rc + X * -.10, R=look(X)); m.body()
# hook and swivel hanging from the reel's lip
hk = rc + [.30, .10, .20]; m.add(tube([rc + [.13, .10, .19], rc + [.22, .16, .24], hk + [0, .02, 0]], .02, 12, .06), 'foil'); m.add(coil(.024, .006, 1.0, 0, 8), 'steel', hk + [0, .0, 0]) if False else None
def ring3(c, a, b, rr, th, mat): c = np.asarray(c, float); A, B = unit(a), unit(b); m.add(sweep(circle(th, 10), [c + A * math.cos(t) * rr[0] + B * math.sin(t) * rr[1] for t in np.linspace(0, tau, 40, endpoint=False)], True), mat)
ring3(hk - Y * .03, X, Y, (.034, .040), .0085, 'brass'); m.add(lathe([(0, 0), (.012, 0), (.014, .01), (.014, .05), (0, .05)], 16, .003), 'steel', hk - Y * .125); m.add(prism(octo(.062, .115, .014), .05, .008, 3), 'pale', hk - Y * .185, R=SB); m.bolts([hk + [0, -.185, .026]], Z, .009, .006)
for k in range(3): ring3(hk - Y * (.262 + k * .036), (X, Z, X)[k], Y, (.013, .024), .005, 'steel')
m.add(lathe([(0, 0), (.011, 0), (.013, .008), (.013, .04), (0, .04)], 14, .002), 'brass', hk - Y * .40); ring3(hk - Y * .478, X, Y, (.032, .074), .0082, 'steel')
# stern-side wall of the bay: gauges, valves, hoses, two patch bottles
SA = facing(-Z); za = 8.74; sa = lambda a, b, c=0: np.array([-1.02, 0, za]) + SA @ np.array([a, b, c], float)           # a runs towards port
m.add(prism([(-.98, .02), (1.05, .02), (1.05, 3.0), (-.98, 3.0)], .12, .014), 'graphite', sa(0, 0, -.06), R=SA)
m.panel(.92, .60, sa(.02, 1.62), R=SA, t=.035, mat='pale', c=.10, inset=.05); m.panel(.40, .80, sa(-.62, .72), R=SA, t=.03, mat='graphite', c=.07, amber=.3); m.panel(1.1, .16, sa(.22, .20), R=SA, t=.03, mat='graphite', c=.03)
for k, (a, b, rr) in enumerate(((-.22, 1.72, .085), (.04, 1.72, .085), (.26, 1.72, .055))):
    m.add(lathe([(0, 0), (rr, 0), (rr * 1.1, .008), (rr * 1.1, .035), (rr * .97, .045), (rr * .92, .03), (0, .03)], 40, .004), 'steel', sa(a, b, .045), R=look(-Z)); m.add(face(rr * .9, 40), 'screen', sa(a, b, .0765), R=look(-Z)); m.add(lathe([(0, .0), (rr * .93, 0)], 40, 0), 'glass', sa(a, b, .086), R=look(-Z))
    for j in range(13): t = math.radians(-130 + j * 260 / 12); m.add(rbox(.003, .014 if j % 3 else .02, .002, .0005, 1), 'pale' if j < 10 else 'amber', sa(a + math.sin(t) * rr * .76, b + math.cos(t) * rr * .76, .078), R=SA @ rotm(0, 0, -math.degrees(t)))
    m.part(f'mv_needle_{k + 1}', sa(a, b, .081), euler(SA)); m.add(rbox(.004, rr * .82, .002, .0006, 1), 'glow_amber', sa(a, b + rr * .28, .081), R=SA); m.body(); m.add(lathe([(0, 0), (.009, 0), (.009, .005), (0, .005)], 14, .001), 'brass', sa(a, b, .08), R=look(-Z))
for k in range(3):
    a = -.26 + k * .24; m.pipe([sa(a, 1.40, .03), sa(a, 1.40, .10), sa(a, 1.12, .10), sa(a + .12, .95, .06)], .018, ('brass', 'copper', 'steel')[k], .05, 1); m.add(lathe([(0, 0), (.026, 0), (.026, .05), (0, .05)], 20, .004), 'brass', sa(a, 1.27, .10), R=look(-Z)); m.add(rbox(.105, .018, .012, .004), 'amber' if k == 1 else 'steel', sa(a, 1.27, .158), R=SA @ rotm(0, 0, (18, 90, -12)[k]))
for k in range(2):
    c = sa(.16 + k * .30, .36, .17); m.add(lathe([(0, 0), (.10, 0), (.115, .015), (.115, .44), (.09, .52), (.045, .55), (.045, .59), (0, .59)], 36, .008), ('pale', 'graphite')[k], c); m.add(lathe([(.0, .59), (.032, .59), (.032, .63), (.018, .65), (.018, .69), (0, .69)], 20, .004), 'brass', c); m.add(rail([c + SA @ [-.14, .30, -.14], c + SA @ [-.125, .30, .06], c + SA @ [0, .30, .122], c + SA @ [.125, .30, .06], c + SA @ [.14, .30, -.14]], .01, .045, .003, .06), 'steel'); m.add(rbox(.13, .025, .004, .001, 1), 'amber', c + SA @ [0, .40, .114], R=SA)
m.add(hose([sa(.16, 1.06, .17), sa(.20, 1.22, .22), sa(.36, 1.18, .24), sa(.52, .95, .2), sa(.62, 1.1, .12), sa(.60, 1.34, .06)], .014, 60), 'rubber')
# roof of the bay, bottles, a turning beacon
m.add(prism([(-2.2, 2.62), (-.2, 2.62), (.25, 2.95), (.25, 3.3), (-2.2, 3.3)], 3.6, .03), 'graphite', (0, 0, 7)); m.add(rbox(1.6, .03, 3.2, .008), 'dark', (-1.2, 2.61, 7))
for z in (5.75, 6.15, 7.85, 8.25): m.add(lathe([(0, -.42), (.06, -.42), (.12, -.36), (.125, -.3), (.125, .3), (.12, .36), (.06, .42), (0, .42)], 28, .01), 'pale' if z in (5.75, 8.25) else 'dark', (-.62, 2.50, z), R=look(X)); [m.add(band(.134, .014, .045, 28, .004), 'steel', (-.62 + x, 2.50, z), R=look(X)) for x in (-.2, .2)]; m.add(tube([(-1.03, 2.5, z), (-1.15, 2.5, z), (-1.2, 2.62, z)], .02, 10, .05), 'brass')
bp = np.array([-1.35, 2.47, 7.0]); m.add(lathe([(0, .13), (.085, .13), (.085, .10), (.06, .09), (0, .09)], 28, .005), 'graphite', bp); m.add(lathe([(.05, -.05), (.055, .09)], 24, 0), 'glass_warm', bp); m.add(lathe([(0, -.062), (.05, -.062), (.055, -.05), (.05, -.042), (0, -.042)], 24, .003), 'steel', bp); m.part('mv_beacon', bp); m.add(prism([(-.028, -.035), (.028, -.035), (.028, .08), (-.028, .08)], .006, .002), 'steel', bp); m.body(); m.part('glow_beacon', bp); m.add(ball(.017, 14, 8), 'glow_amber', bp + [0, .02, .02]); m.body()

# ---------------------------------------------------------------- outside: the porch, the apron, the booms
hx = -2.42; m.add(holed([(-1.75, -1.75), (1.75, -1.75), (1.75, 1.75), (-1.75, 1.75)], OP * 1.06, .08, .01, 96, back=True), 'hull', hp(0, 0, -.42), R=F); shaft(m, hp(0, 0, 0), X, .40, 1.62, 2.05, 2.45, 'hull')
AP = lambda x, z: np.array([x, -.62 - (-4.6 - x) * .10 - .0065 * (-4.6 - x) ** 2, z]); nx, nz = 12, 11; g2 = np.random.default_rng(8)
for i in range(nx):
    for j in range(nz):
        x0 = -4.55 - i * .92 - (.3 if j % 2 else 0); z0 = .3 + j * 1.22; c = AP(x0 - .45, z0 + .6); a = math.degrees(math.atan2(.10 + .013 * (-4.6 - c[0]), 1)); Rp = rotm(0, 0, a) @ rotm(-90, 0, 0); h = g2.choice([0, 0, .02, .05]); m.add(prism(octo(.90, 1.19, g2.choice([.02, .06, .14])), .10 + h, .014, 2), g2.choice(['hull', 'hull', 'hull_pale', 'graphite']), c + Rp @ [0, 0, -.05], R=Rp)
        if g2.random() < .5: m.bolts([c + Rp @ [sx * .38, sy * .52, h] for sx in (-1, 1) for sy in (-1, 1)], Rp @ Z, .022, .014)
        if g2.random() < .16: m.panel(.5, .7, c + Rp @ [0, 0, h], R=Rp, t=.05, mat='hull_pale', amber=.4, inset=.06)
        if g2.random() < .10: m.vent(.5, .5, c + Rp @ [0, 0, h + .02], R=Rp)
m.add(rbox(11.2, .1, 13.6, .02, 1), 'dark', (-10.1, -1.75, 7), rot=(0, 0, 9.5))
for z in (3.6, 9.4):       # rails for the crawlers' feet
    q = [AP(x, z) + Y * .14 for x in np.arange(-4.7, -15, -.7)]; m.add(tube(q, .028, 12, 0), 'steel'); [m.add(tube([p, p - Y * .16], .018, 8, 0), 'graphite') for p in q[::2]]
def truss(a, b, w=.5, n=9, r0=.035):
    a, b = np.asarray(a, float), np.asarray(b, float); R = look(b - a); C = [R @ [math.cos(t) * w, 0, math.sin(t) * w] for t in (0, tau / 3, 2 * tau / 3)]; P = [a + (b - a) * i / n for i in range(n + 1)]
    for c in C: m.add(tube([a + c, b + c], r0, 10, 0), 'hull_pale')
    for i in range(n):
        for k in range(3): m.add(tube([P[i] + C[k], P[i + 1] + C[(k + 1) % 3]], r0 * .5, 6, 0), 'hull'); m.add(tube([P[i] + C[k], P[i] + C[(k + 1) % 3]], r0 * .6, 6, 0), 'hull')
truss((-6.4, -1.2, 1.2), (-17.5, 3.0, 5.0), .42, 12); truss((-14.5, -2.4, 11.8), (-13.4, 5.2, 5.6), .32, 9); m.add(lathe([(0, 0), (.5, .05), (.95, .22), (1.2, .46), (1.18, .48), (.92, .26), (.48, .10), (0, .06)], 48, .01), 'hull_pale', (-17.5, 3.4, 5.0), R=look((-.35, .55, .75)))
m.add(tube([AP(-8.4, 10.8), AP(-8.4, 10.8) + Y * 1.0], .05, 12, 0), 'hull_pale'); m.add(prism(octo(.34, .24, .05), .22, .02), 'hull_pale', AP(-8.4, 10.8) + Y * 1.12, R=facing((-.8, .1, -.6))); [m.add(rail([AP(x, z) + Y * .06 for z in np.arange(.6, 13.6, .8)], .16, .20, .03, 0), 'hull') for x in (-6.9, -9.7, -12.5)]
for k in range(3): m.mark(f'weld_hull_{k + 1}', AP((-6.4, -8.6, -7.4)[k], (5.2, 7.4, 9.0)[k]) + Y * .06, (0, 90, 0))
m.part('mv_crawl_lid', AP(-5.35, 6.0) + [0, .10, -.30]); a = 12; m.add(prism(octo(.62, .62, .12), .06, .014, 3), 'pale', AP(-5.35, 6.0) + Y * .10, rot=(-90, 0, 0)); m.add(handle(.2, .05, .012), 'steel', AP(-5.35, 6.0) + [0, .13, .15], rot=(-90, 0, 0)); m.body(); m.add(framed(oct_soft(.66, .66, .13), [(0, -.12), (.08, -.12), (.08, .05), (0, .05)], .01), 'steel', AP(-5.35, 6.0) + Y * .05, rot=(-90, 0, 0))
crawlways(m, [(*(AP(x, z) + Y * .06), 'floor') for x, z in ((-5.35, 6.0), (-6.0, 5.4), (-6.8, 5.6), (-7.6, 6.4), (-8.4, 7.2), (-8.2, 8.4), (-7.2, 9.0), (-6.2, 8.4), (-5.8, 7.2))], 'way_hull_')

# ---------------------------------------------------------------- close the shell, light, markers
sealwall(m, 1, 0, L, 4.7); sealwall(m, -1, 0, L, 4.75, holes=[(7.0, H[1], 2.05)]); lid(m, 0, L, 4.2)
for s in (-1, 1): m.add(rbox(2.8, 5.6, .12, .02), 'dark', (-1.95 - .75, .9, 7 + s * 1.80 + s * .3)); m.add(rbox(.28, 3.0, .34, .03, 3), 'graphite', (XF - .20, 1.42, 7 + s * 1.92)); m.panel(.20, .9, (XF - .055, 1.05, 7 + s * 1.92), R=facing(X), t=.018, mat='pale', c=.05, amber=.5 if s > 0 else 0)
m.lamp((-.62, .19, 5.335), 180); m.lamp((-.62, .19, 8.665), 0); r.lamps([(1, 2.3), (-1, 3.4), (1, 7.4), (-1, 11.4)])
aim(m, 'spot_a', (-.75, 2.40, 6.2), hp(.15, -.35), energy=1.5, range=4.2, angle=46, color='#ffd9b0'); aim(m, 'spot_b', (-.25, 2.42, 7.6), sb(.25, 1.30, .2), energy=1.7, range=4, angle=34, color='#ffdcb8'); aim(m, 'spot_hull', (-4.95, 1.9, 9.6), (-9.2, -1.2, 6.2), energy=9, range=14, angle=46, color='#e6ebf2', fog=0); aim(m, 'spot_boom', (-8.4, .4, 10.8), (-15.5, 2.6, 5.2), energy=14, range=16, angle=30, color='#ffe9cf', fog=0)
for p in ((-.75, 2.43, 6.2), (-.25, 2.45, 7.6)): m.add(lathe([(0, .06), (.05, .06), (.06, .0), (.05, .0), (.04, .02), (0, .02)], 24, .004), 'graphite', p); m.add(face(.04), 'glow_lamp', np.array(p) + Y * .012, R=look(-Y))
m.mark('probe_a', (-.6, 1.7, 7), size=[8, 6, 14]); m.mark('snd_lock', hp(-.3, .6, .3), cue='hum_tanks', db=-12, range=9)
m.mark('use_airlock', (-.72, 0, 7.0), (0, 90, 0), label='Look outside'); m.mark('view_airlock', hp(0, .05, .52), (-13, 90, 0)); m.mark('hand_airlock', hp(.30, -.30, .06), (18, 90, 0)); m.mark('hand_wheel', hp(.17, WC[1] + .12, .34), (0, 90, 0))
P = lambda z, side, y, x=0: r.at(r.z_to_s(z), side * (r.w / 2 + x), y)
crawlways(m, [(*P(z, 1, .36, .12), 'wall') for z in (1.0, 3.2, 5.4, 7.6, 9.8, 12.6)]); crawlways(m, [(-1.9, .02, 5.6, 'floor'), (-1.9, 1.0, 5.45, 'wall'), (-1.6, 2.55, 6.0, 'ceiling'), (-1.2, 2.58, 7.6, 'ceiling')])
m.save()
